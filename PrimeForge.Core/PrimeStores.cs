namespace PrimeForge.Core;

/// <summary>A sink for the ascending prime stream. Each call's batch is globally greater than the last.</summary>
public interface IPrimeStore : IAsyncDisposable
{
    long BytesWritten { get; }
    long Count { get; }
    ulong Largest { get; }
    ValueTask WriteAsync(ReadOnlyMemory<ulong> ascending, CancellationToken ct);
    ValueTask FlushAsync(CancellationToken ct);
}

/// <summary>
/// The bulk store: writes each prime as a LEB128 varint of its gap from the previous prime.
/// Near 10^10 the average gap is ~25, so almost every prime costs a single byte — the densest
/// practical encoding for an arbitrary (non-formulaic) prime list.
/// </summary>
public sealed class BinaryGapPrimeStore : IPrimeStore
{
    private readonly FileStream _fs;
    private readonly byte[] _buf;
    private int _bufLen;
    private ulong _prev;
    private long _count;
    private ulong _largest;
    private long _bytes;

    public BinaryGapPrimeStore(string path, int bufferSize = 1 << 26)  // 64 MB — reduces disk ops per second
    {
        _fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize, FileOptions.None);
        _buf = new byte[bufferSize];
    }

    public long BytesWritten => _bytes;
    public long Count => _count;
    public ulong Largest => _largest;

    public ValueTask WriteAsync(ReadOnlyMemory<ulong> ascending, CancellationToken ct)
    {
        var span = ascending.Span;
        for (int i = 0; i < span.Length; i++)
        {
            ulong p = span[i];
            WriteVarint(p - _prev);
            _prev = p;
            _count++;
        }
        if (span.Length > 0) _largest = span[^1];
        return ValueTask.CompletedTask;
    }

    private void WriteVarint(ulong v)
    {
        if (_bufLen + 10 > _buf.Length) FlushBuffer();
        do
        {
            byte bb = (byte)(v & 0x7F);
            v >>= 7;
            if (v != 0) bb |= 0x80;
            _buf[_bufLen++] = bb;
            _bytes++;
        } while (v != 0);
    }

    private void FlushBuffer()
    {
        if (_bufLen > 0) { _fs.Write(_buf, 0, _bufLen); _bufLen = 0; }
    }

    public ValueTask FlushAsync(CancellationToken ct)
    {
        FlushBuffer();
        _fs.Flush();
        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        FlushBuffer();
        await _fs.FlushAsync().ConfigureAwait(false);
        await _fs.DisposeAsync().ConfigureAwait(false);
    }

    /// <summary>Streams the primes back out of a gap file (for export / verification).</summary>
    public static IEnumerable<ulong> Decode(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, FileOptions.SequentialScan);
        var buf = new byte[1 << 20];
        ulong prev = 0, cur = 0;
        int shift = 0, read;
        while ((read = fs.Read(buf, 0, buf.Length)) > 0)
        {
            for (int i = 0; i < read; i++)
            {
                byte bb = buf[i];
                cur |= (ulong)(bb & 0x7F) << shift;
                if ((bb & 0x80) == 0)
                {
                    prev += cur;
                    yield return prev;
                    cur = 0; shift = 0;
                }
                else shift += 7;
            }
        }
    }

    /// <summary>Streams primes with their byte offset and ordinal — used to build a seek index.</summary>
    public static IEnumerable<(long byteOffset, long ordinal, ulong prime)> DecodeWithOffsets(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, FileOptions.SequentialScan);
        var buf = new byte[1 << 20];
        ulong prev = 0, cur = 0;
        int shift = 0, read;
        long bufBase = 0;
        long varintStart = 0;
        long ordinal = 0;
        while ((read = fs.Read(buf, 0, buf.Length)) > 0)
        {
            for (int i = 0; i < read; i++)
            {
                if (shift == 0) varintStart = bufBase + i;
                byte bb = buf[i];
                cur |= (ulong)(bb & 0x7F) << shift;
                if ((bb & 0x80) == 0)
                {
                    prev += cur;
                    yield return (varintStart, ordinal++, prev);
                    cur = 0; shift = 0;
                }
                else shift += 7;
            }
            bufBase += read;
        }
    }
}

/// <summary>The nostalgia store: one decimal prime per line. Human-readable, ~10–11 bytes/prime.</summary>
public sealed class TextPrimeStore : IPrimeStore
{
    private readonly FileStream _fs;
    private readonly StreamWriter _w;
    private readonly bool _withLength;
    private long _count;
    private ulong _largest;
    private long _bytes;

    public TextPrimeStore(string path, bool withLength = false)
    {
        _fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read, 1 << 20, FileOptions.SequentialScan);
        _w = new StreamWriter(_fs) { AutoFlush = false };
        _withLength = withLength;
    }

    public long BytesWritten => _bytes;
    public long Count => _count;
    public ulong Largest => _largest;

    public ValueTask WriteAsync(ReadOnlyMemory<ulong> ascending, CancellationToken ct)
    {
        var span = ascending.Span;
        for (int i = 0; i < span.Length; i++)
        {
            ulong p = span[i];
            int dg = Digits(p);
            if (_withLength) { _w.Write(dg); _w.Write(' '); _bytes += Digits((ulong)dg) + 1; } // "<len> <prime>"
            _w.Write(p);
            _w.Write('\n');
            _bytes += dg + 1;
            _count++;
        }
        if (span.Length > 0) _largest = span[^1];
        return ValueTask.CompletedTask;
    }

    public ValueTask FlushAsync(CancellationToken ct)
    {
        _w.Flush();
        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        await _w.FlushAsync().ConfigureAwait(false);
        await _w.DisposeAsync().ConfigureAwait(false);
        await _fs.DisposeAsync().ConfigureAwait(false);
    }

    private static int Digits(ulong v)
    {
        int d = 1;
        while (v >= 10) { v /= 10; d++; }
        return d;
    }
}

/// <summary>In-memory store for API range queries. Captures up to <c>max</c> primes then stops.</summary>
public sealed class CollectingPrimeStore : IPrimeStore
{
    private readonly List<ulong> _primes;
    private readonly int _max;
    private long _bytes;

    public CollectingPrimeStore(int max = 1_000) { _max = max; _primes = new(Math.Min(max, 256)); }

    public long BytesWritten => _bytes;
    public long Count => _primes.Count;
    public ulong Largest => _primes.Count > 0 ? _primes[^1] : 0;
    public IReadOnlyList<ulong> Primes => _primes;

    public ValueTask WriteAsync(ReadOnlyMemory<ulong> ascending, CancellationToken ct)
    {
        var span = ascending.Span;
        int take = Math.Min(span.Length, _max - _primes.Count);
        for (int i = 0; i < take; i++) { _primes.Add(span[i]); _bytes += 8; }
        return ValueTask.CompletedTask;
    }

    public ValueTask FlushAsync(CancellationToken ct) => ValueTask.CompletedTask;
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

/// <summary>No file — just counts. Used by verify/bench to measure pure engine throughput.</summary>
public sealed class CountingPrimeStore : IPrimeStore
{
    private long _count;
    private ulong _largest;
    private long _bytes;

    public long BytesWritten => _bytes;
    public long Count => _count;
    public ulong Largest => _largest;

    public ValueTask WriteAsync(ReadOnlyMemory<ulong> ascending, CancellationToken ct)
    {
        var span = ascending.Span;
        _count += span.Length;
        _bytes += span.Length; // ~1 byte/prime, so byte caps still behave during bench
        if (span.Length > 0) _largest = span[^1];
        return ValueTask.CompletedTask;
    }

    public ValueTask FlushAsync(CancellationToken ct) => ValueTask.CompletedTask;
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

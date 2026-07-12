using System.Diagnostics;
using System.Threading.Channels;

namespace PrimeForge.Core;

/// <summary>Everything a single run needs: an engine, a store, a coordinator, and the caps.</summary>
public sealed class RunOptions
{
    public required IPrimeEngine Engine { get; init; }
    public required IPrimeStore Store { get; init; }
    public ICoordinator Coordinator { get; init; } = new NullCoordinator();
    public EngineOptions EngineOptions { get; init; } = new();
    public long SoftCapBytes { get; init; } = 3L * 1024 * 1024 * 1024;
    public long HardCapBytes { get; init; } = 4L * 1024 * 1024 * 1024;
    public TimeSpan? MaxDuration { get; init; }
    public int ChannelCapacity { get; init; } = 256;
    public Action<RunStatus>? OnProgress { get; init; }
    public double ProgressIntervalMs { get; init; } = 250;
}

public sealed record RunResult(
    string Engine, long Count, ulong Largest, int LargestDigits,
    long Bytes, double ElapsedSec, double PrimesPerSec, bool CapReached,
    long[] DigitHistogram);

/// <summary>
/// The harness. Producers (the engine's workers) push batches into a BOUNDED channel; a single
/// consumer re-orders them by sequence and writes a globally sorted stream to the store. The
/// bounded channel is the backpressure that makes the 2010 out-of-memory hang impossible: when the
/// writer falls behind, producers block instead of buffering the whole run in RAM.
/// </summary>
public sealed class PrimeRun
{
    public async Task<RunResult> ExecuteAsync(RunOptions o, CancellationToken ct)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var token = cts.Token;

        // Hard time budget (bench): cancel even if a slow producer window is mid-flight.
        if (o.MaxDuration is { } budget) cts.CancelAfter(budget);

        var channel = Channel.CreateBounded<PrimeBatch>(new BoundedChannelOptions(o.ChannelCapacity)
        {
            SingleReader = true,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.Wait
        });

        await o.Coordinator.InitAsync(o.Engine.Name, o.SoftCapBytes, token).ConfigureAwait(false);
        var sw = Stopwatch.StartNew();

        var producer = Task.Run(async () =>
        {
            try { await o.Engine.ProduceAsync(channel.Writer, o.EngineOptions, token).ConfigureAwait(false); }
            catch (OperationCanceledException) { }
            finally { channel.Writer.TryComplete(); }
        }, CancellationToken.None);

        var pending = new Dictionary<long, ulong[]>();
        var digitHist = new long[21]; // index = digit count; what the owner actually wants
        long nextSeq = 0;
        double lastProgressMs = -1e9;
        double lastFlushMs = 0;
        bool capReached = false;

        try
        {
            await foreach (var batch in channel.Reader.ReadAllAsync(token).ConfigureAwait(false))
            {
                pending[batch.Sequence] = batch.Primes;

                while (pending.Remove(nextSeq, out var arr))
                {
                    if (arr.Length > 0)
                    {
                        await o.Store.WriteAsync(arr, CancellationToken.None).ConfigureAwait(false);
                        Tally(digitHist, arr);
                    }
                    nextSeq++;

                    long bytes = o.Store.BytesWritten;
                    if (bytes >= o.SoftCapBytes || bytes >= o.HardCapBytes)
                    {
                        capReached = true;
                        cts.Cancel();
                    }
                    if (o.MaxDuration is { } md && sw.Elapsed >= md)
                        cts.Cancel();

                    double ms = sw.Elapsed.TotalMilliseconds;
                    if (ms - lastProgressMs >= o.ProgressIntervalMs)
                    {
                        lastProgressMs = ms;
                        await EmitAsync(o, sw, "running").ConfigureAwait(false);
                    }
                    if (ms - lastFlushMs >= 5000) // periodic flush: a crash loses seconds, not the run
                    {
                        lastFlushMs = ms;
                        await o.Store.FlushAsync(CancellationToken.None).ConfigureAwait(false);
                    }
                }

                if (token.IsCancellationRequested) break;
            }
        }
        catch (OperationCanceledException) { }

        // Write any remaining contiguous batches that already arrived.
        while (pending.Remove(nextSeq, out var arr))
        {
            if (arr.Length > 0)
            {
                await o.Store.WriteAsync(arr, CancellationToken.None).ConfigureAwait(false);
                Tally(digitHist, arr);
            }
            nextSeq++;
        }

        await o.Store.FlushAsync(CancellationToken.None).ConfigureAwait(false);
        try { await producer.ConfigureAwait(false); } catch { /* already accounted for */ }
        sw.Stop();

        var result = new RunResult(
            o.Engine.Name, o.Store.Count, o.Store.Largest, Digits(o.Store.Largest),
            o.Store.BytesWritten, sw.Elapsed.TotalSeconds,
            o.Store.Count / Math.Max(0.001, sw.Elapsed.TotalSeconds), capReached, digitHist);

        await o.Coordinator.CompleteAsync(
            new RunStatus(o.Engine.Name, "done", result.Count, result.Largest, result.LargestDigits,
                result.Bytes, o.SoftCapBytes, result.PrimesPerSec, result.ElapsedSec,
                double.NaN, o.EngineOptions.Workers),
            CancellationToken.None).ConfigureAwait(false);

        return result;
    }

    private static async Task EmitAsync(RunOptions o, Stopwatch sw, string state)
    {
        long count = o.Store.Count;
        ulong largest = o.Store.Largest;
        double elapsed = sw.Elapsed.TotalSeconds;
        double temp = double.NaN;
        int active = o.EngineOptions.Workers;
        var status = new RunStatus(
            o.Engine.Name, state, count, largest, Digits(largest),
            o.Store.BytesWritten, o.SoftCapBytes, count / Math.Max(0.001, elapsed), elapsed, temp, active);

        o.OnProgress?.Invoke(status);
        await o.Coordinator.UpdateAsync(status, CancellationToken.None).ConfigureAwait(false);
    }

    private static int Digits(ulong v)
    {
        int d = 1;
        while (v >= 10) { v /= 10; d++; }
        return d;
    }

    /// <summary>
    /// Bucket a batch by digit-length. Batches are narrow ascending ranges, so nearly every batch
    /// is a single digit-length (O(1)); only the few batches straddling a power-of-10 are counted
    /// per-prime. This is "how long were they" without re-scanning the whole output.
    /// </summary>
    private static void Tally(long[] hist, ulong[] arr)
    {
        if (arr.Length == 0) return;
        int dlo = Digits(arr[0]);
        int dhi = Digits(arr[^1]);
        if (dlo == dhi) { hist[dlo] += arr.Length; return; }
        for (int i = 0; i < arr.Length; i++) hist[Digits(arr[i])]++;
    }
}

using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace PrimeForge.Core;

/// <summary>A snapshot of run state — what any attached client (console, web, Python) reads.</summary>
public readonly record struct RunStatus(
    string Engine,
    string State,
    long Count,
    ulong Largest,
    int LargestDigits,
    long Bytes,
    long CapBytes,
    double PrimesPerSec,
    double ElapsedSec,
    double TempC = double.NaN,
    int ActiveWorkers = 0);

/// <summary>
/// The coordination point. The bulk primes go to <see cref="IPrimeStore"/>; this holds the live
/// headline so a separate process can attach and watch (or later resume) a run.
/// </summary>
public interface ICoordinator : IAsyncDisposable
{
    Task InitAsync(string engine, long capBytes, CancellationToken ct);
    Task UpdateAsync(in RunStatus status, CancellationToken ct);
    Task CompleteAsync(in RunStatus status, CancellationToken ct);
}

/// <summary>SQLite (WAL) coordinator — concurrent readers can attach while a run writes.</summary>
public sealed class SqliteCoordinator : ICoordinator
{
    private readonly SqliteConnection _conn;

    public SqliteCoordinator(string dbPath)
    {
        _conn = new SqliteConnection($"Data Source={dbPath}");
        _conn.Open();
        Exec("PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL;");
        Exec("""
            CREATE TABLE IF NOT EXISTS status(
                id INTEGER PRIMARY KEY CHECK(id = 1),
                engine TEXT, state TEXT, count INTEGER, largest TEXT, largest_digits INTEGER,
                bytes INTEGER, cap_bytes INTEGER, primes_per_sec REAL, elapsed_sec REAL, updated_utc TEXT);
            """);
    }

    public Task InitAsync(string engine, long capBytes, CancellationToken ct)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO status(id,engine,state,count,largest,largest_digits,bytes,cap_bytes,primes_per_sec,elapsed_sec,updated_utc)
            VALUES(1,$e,'starting',0,'0',1,0,$cap,0,0,$t)
            ON CONFLICT(id) DO UPDATE SET
                engine=$e, state='starting', count=0, largest='0', largest_digits=1,
                bytes=0, cap_bytes=$cap, primes_per_sec=0, elapsed_sec=0, updated_utc=$t;
            """;
        cmd.Parameters.AddWithValue("$e", engine);
        cmd.Parameters.AddWithValue("$cap", capBytes);
        cmd.Parameters.AddWithValue("$t", DateTime.UtcNow.ToString("o"));
        cmd.ExecuteNonQuery();
        return Task.CompletedTask;
    }

    public Task UpdateAsync(in RunStatus status, CancellationToken ct) => Write(status);
    public Task CompleteAsync(in RunStatus status, CancellationToken ct) => Write(status);

    private Task Write(in RunStatus s)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = """
            UPDATE status SET engine=$e, state=$st, count=$c, largest=$l, largest_digits=$ld,
                bytes=$b, cap_bytes=$cap, primes_per_sec=$pps, elapsed_sec=$el, updated_utc=$t
            WHERE id = 1;
            """;
        cmd.Parameters.AddWithValue("$e", s.Engine);
        cmd.Parameters.AddWithValue("$st", s.State);
        cmd.Parameters.AddWithValue("$c", s.Count);
        cmd.Parameters.AddWithValue("$l", s.Largest.ToString());
        cmd.Parameters.AddWithValue("$ld", s.LargestDigits);
        cmd.Parameters.AddWithValue("$b", s.Bytes);
        cmd.Parameters.AddWithValue("$cap", s.CapBytes);
        cmd.Parameters.AddWithValue("$pps", s.PrimesPerSec);
        cmd.Parameters.AddWithValue("$el", s.ElapsedSec);
        cmd.Parameters.AddWithValue("$t", DateTime.UtcNow.ToString("o"));
        cmd.ExecuteNonQuery();
        return Task.CompletedTask;
    }

    private void Exec(string sql)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    public async ValueTask DisposeAsync() => await _conn.DisposeAsync().ConfigureAwait(false);
}

/// <summary>Dependency-free coordinator — writes a small JSON status file any language can read.</summary>
public sealed class JsonCoordinator : ICoordinator
{
    private readonly string _path;

    public JsonCoordinator(string path) => _path = path;

    public Task InitAsync(string engine, long capBytes, CancellationToken ct) => Task.CompletedTask;
    public Task UpdateAsync(in RunStatus status, CancellationToken ct) => WriteAtomic(status);
    public Task CompleteAsync(in RunStatus status, CancellationToken ct) => WriteAtomic(status);

    private Task WriteAtomic(in RunStatus s)
    {
        var payload = new
        {
            s.Engine,
            s.State,
            s.Count,
            Largest = s.Largest.ToString(),
            s.LargestDigits,
            s.Bytes,
            s.CapBytes,
            s.PrimesPerSec,
            s.ElapsedSec,
            UpdatedUtc = DateTime.UtcNow
        };
        var tmp = _path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(payload));
        File.Move(tmp, _path, overwrite: true);
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

/// <summary>No-op coordinator (for verify/bench/--coord none).</summary>
public sealed class NullCoordinator : ICoordinator
{
    public Task InitAsync(string engine, long capBytes, CancellationToken ct) => Task.CompletedTask;
    public Task UpdateAsync(in RunStatus status, CancellationToken ct) => Task.CompletedTask;
    public Task CompleteAsync(in RunStatus status, CancellationToken ct) => Task.CompletedTask;
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using PrimeForge.Core;

var builder = WebApplication.CreateBuilder(args);

// Trust Cloudflare / nginx X-Forwarded-For so rate limiting keys on real client IP
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownProxies.Clear();
    o.KnownIPNetworks.Clear();
});

// 60 requests / minute per client IP
builder.Services.AddRateLimiter(o =>
{
    o.AddPolicy("per_ip", ctx =>
        RateLimitPartition.GetFixedWindowLimiter(
            ctx.Request.Headers["CF-Connecting-IP"].FirstOrDefault()
            ?? ctx.Connection.RemoteIpAddress?.ToString()
            ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 60,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            }));
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

// Public API — allow any origin
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

var app = builder.Build();
app.UseForwardedHeaders();
app.UseRateLimiter();
app.UseCors();

// ── Health (no rate limit — used by load balancer) ───────────────────
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

// ── Verified stats from the π(10¹²) run ─────────────────────────────
app.MapGet("/stats", () => Results.Ok(new
{
    verifiedAt    = "2026-07-12",
    engine        = "SegmentedSieve / 12 workers",
    rig           = "AMD Ryzen 9 5900XT (16C/32T, 12 workers used), 32 GB RAM",
    ceiling       = 1_000_000_000_000UL,
    totalPrimes   = 37_607_912_018L,
    largestPrime  = 999_999_999_989UL,
    // Two runs of the same workload on the same machine. The in-memory run isolates
    // compute throughput; the on-disk run is the full end-to-end time including the
    // ~36 GB gap-encoded write. The ~209 s difference is the disk-I/O cost.
    runs          = new[]
    {
        new { mode = "in-memory", wroteToDisk = false, elapsedSec = 504.49, primesPerSec = 74_534_209L, outputMB =      0.0 },
        new { mode = "on-disk",   wroteToDisk = true,  elapsedSec = 713.84, primesPerSec = 52_684_216L, outputMB = 36_042.2 },
    },
    note          = "Same machine (Ryzen 9 5900XT) and identical workload; the two runs differ only in whether the ~36 GB output was written to a consumer drive. See README.md.",
    digitCounts   = new[]
    {
        new { digits =  1, count =            4L },
        new { digits =  2, count =           21L },
        new { digits =  3, count =          143L },
        new { digits =  4, count =        1_061L },
        new { digits =  5, count =        8_363L },
        new { digits =  6, count =       68_906L },
        new { digits =  7, count =      586_081L },
        new { digits =  8, count =    5_096_876L },
        new { digits =  9, count =   45_086_079L },
        new { digits = 10, count =  404_204_977L },
        new { digits = 11, count = 3_663_002_302L },
        new { digits = 12, count = 33_489_857_205L },
    }
})).RequireRateLimiting("per_ip");

// ── Is N prime? ───────────────────────────────────────────────────────
// GET /prime/is?n=999999999989
app.MapGet("/prime/is", async (ulong n, CancellationToken ct) =>
{
    if (n < 2) return Results.Ok(new { n, isPrime = false });
    using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
    cts.CancelAfter(TimeSpan.FromSeconds(5));
    var found = await PrimeQuery.RangeAsync(n, n + 1, 1, cts.Token);
    return Results.Ok(new { n, isPrime = found.Length > 0 });
}).RequireRateLimiting("per_ip");

// ── Next N primes at or after a starting number ───────────────────────
// GET /prime/next?n=999999999900&count=10
app.MapGet("/prime/next", async (ulong n, int count = 1, CancellationToken ct = default) =>
{
    count = Math.Clamp(count, 1, 1_000);
    if (n < 2) n = 2;
    using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
    cts.CancelAfter(TimeSpan.FromSeconds(10));

    ulong window = (ulong)Math.Max(count * 40, 4096); // density near 10^12 ~1/27; 40x gives margin
    var primes = await PrimeQuery.RangeAsync(n, n + window, count, cts.Token);

    // Expand window if we didn't find enough (very rare — handles huge prime gaps)
    while (primes.Length < count && !cts.IsCancellationRequested)
    {
        ulong lo = n + window;
        window *= 2;
        var more = await PrimeQuery.RangeAsync(lo, lo + window, count - primes.Length, cts.Token);
        primes = [..primes, ..more];
        if (more.Length == 0) break;
    }

    return Results.Ok(new { from = n, count = primes.Length, primes });
}).RequireRateLimiting("per_ip");

// ── Largest prime at or before N ─────────────────────────────────────
// GET /prime/prev?n=999999999990
app.MapGet("/prime/prev", async (ulong n, CancellationToken ct) =>
{
    if (n < 2) return Results.BadRequest(new { error = "n must be >= 2" });
    using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
    cts.CancelAfter(TimeSpan.FromSeconds(5));

    ulong window = 2048;
    ulong hi = n + 1; // exclusive upper bound
    ulong lo = hi > window ? hi - window : 2;

    ulong[] found = [];
    while (found.Length == 0 && !cts.IsCancellationRequested)
    {
        found = await PrimeQuery.RangeAsync(lo, hi, 10_000, cts.Token);
        if (lo <= 2) break;
        hi = lo;
        lo = hi > window ? hi - window : 2;
        window *= 2;
    }

    ulong? prev = found.Length > 0 ? found[^1] : null;
    return Results.Ok(new { from = n, prime = prev });
}).RequireRateLimiting("per_ip");

// ── All primes in a window [lo, hi) ─────────────────────────────────
// GET /prime/range?lo=999999990000&hi=1000000000000&size=100
app.MapGet("/prime/range", async (ulong lo, ulong hi, int size = 100, CancellationToken ct = default) =>
{
    size = Math.Clamp(size, 1, 1_000);
    if (hi <= lo) return Results.BadRequest(new { error = "hi must be greater than lo" });
    if (hi - lo > 100_000_000) return Results.BadRequest(new { error = "span must be <= 100,000,000 candidates" });

    using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
    cts.CancelAfter(TimeSpan.FromSeconds(15));

    var primes = await PrimeQuery.RangeAsync(lo, hi, size, cts.Token);
    return Results.Ok(new { lo, hi, count = primes.Length, truncated = primes.Length >= size, primes });
}).RequireRateLimiting("per_ip");

// ── Gap before and after a prime ─────────────────────────────────────
// GET /prime/gap?n=999999999989
app.MapGet("/prime/gap", async (ulong n, CancellationToken ct) =>
{
    if (n < 2) return Results.BadRequest(new { error = "n must be a prime >= 2" });
    using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
    cts.CancelAfter(TimeSpan.FromSeconds(10));

    var check = await PrimeQuery.RangeAsync(n, n + 1, 1, cts.Token);
    if (check.Length == 0)
        return Results.BadRequest(new { error = $"{n} is not prime" });

    ulong? next = null;
    if (!cts.IsCancellationRequested)
    {
        var arr = await PrimeQuery.RangeAsync(n + 1, n + 2048, 1, cts.Token);
        if (arr.Length > 0) next = arr[0];
    }

    ulong? prev = null;
    if (n > 2 && !cts.IsCancellationRequested)
    {
        ulong lo = n > 2048 ? n - 2048 : 2;
        var arr = await PrimeQuery.RangeAsync(lo, n, 10_000, cts.Token);
        if (arr.Length > 0) prev = arr[^1];
    }

    return Results.Ok(new
    {
        n,
        isPrime    = true,
        prevPrime  = prev,
        nextPrime  = next,
        gapBefore  = prev.HasValue ? n - prev.Value : (ulong?)null,
        gapAfter   = next.HasValue ? next.Value - n : (ulong?)null,
    });
}).RequireRateLimiting("per_ip");

app.Run();

// ── Sieve helper — the engine behind every endpoint ──────────────────
static class PrimeQuery
{
    /// <summary>
    /// Sieve the half-open range [lo, hi) and return up to maxResults primes.
    /// Runs in ~1ms for a 100k-candidate window near 10^12.
    /// </summary>
    public static async Task<ulong[]> RangeAsync(
        ulong lo, ulong hi, int maxResults, CancellationToken ct = default)
    {
        if (lo < 2) lo = 2;
        if (hi <= lo || maxResults <= 0) return [];

        await using var store = new CollectingPrimeStore(maxResults);
        var opts = new RunOptions
        {
            Engine = new SegmentedSieveEngine(),
            Store  = store,
            EngineOptions = new EngineOptions
            {
                LoInclusive  = lo,
                MaxExclusive = hi,
                Workers      = 1,
                SegmentSize  = 1 << 16, // 64K window — fits L1, fast for short API ranges
            },
            SoftCapBytes = (long)maxResults * 8,
            HardCapBytes = (long)maxResults * 8 + 64,
        };
        try { await new PrimeRun().ExecuteAsync(opts, ct); }
        catch (OperationCanceledException) { }
        return [..store.Primes];
    }
}

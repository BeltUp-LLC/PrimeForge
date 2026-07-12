using System.Threading.Channels;

namespace PrimeForge.Core;

/// <summary>A contiguous, ascending run of primes produced by an engine.</summary>
/// <remarks>
/// <see cref="Sequence"/> is a globally increasing index assigned in range order, so the
/// harness can re-order batches that finish out of order on worker threads and still persist
/// a globally sorted stream (gap encoding depends on ascending order).
/// </remarks>
public readonly struct PrimeBatch(long sequence, ulong[] primes)
{
    public long Sequence { get; } = sequence;
    public ulong[] Primes { get; } = primes;
}

/// <summary>Knobs shared by every engine. The runner fills these from the CLI.</summary>
public sealed class EngineOptions
{
    /// <summary>Exclusive upper bound on candidates. The byte cap usually stops the run first.</summary>
    public ulong MaxExclusive { get; init; } = 1_000_000_000_000UL; // 10^12

    /// <summary>Numbers per segment / candidate window. Tuned to stay resident in cache.</summary>
    public int SegmentSize { get; init; } = 1 << 18; // 262,144

    /// <summary>Producer threads. Default is (logical cores - 1); the runner overrides.</summary>
    public int Workers { get; init; } = Math.Max(1, Environment.ProcessorCount - 1);

    /// <summary>Trial-division only: stop dividing at sqrt(n) (correct) or n/2 (the 2010 way).</summary>
    public DivisorCeiling Ceiling { get; init; } = DivisorCeiling.Sqrt;

    /// <summary>Inclusive lower bound for the sieve range. Default 2 (full run from the start). Used by API range queries.</summary>
    public ulong LoInclusive { get; init; } = 2;
}

/// <summary>Where trial division stops looking for a divisor.</summary>
public enum DivisorCeiling
{
    /// <summary>Up to sqrt(n) — the mathematically minimal bound.</summary>
    Sqrt,
    /// <summary>Up to n/2 — the original 2010 "50%" rule, kept for the benchmark.</summary>
    Half
}

/// <summary>Produces ascending primes into a channel until exhausted or cancelled.</summary>
public interface IPrimeEngine
{
    string Name { get; }

    /// <summary>
    /// Streams ascending primes in <see cref="PrimeBatch"/> chunks, each tagged with a monotonic
    /// <see cref="PrimeBatch.Sequence"/>, into <paramref name="output"/>. Runs until the range is
    /// exhausted or <paramref name="ct"/> is cancelled (the harness cancels at the storage cap).
    /// The engine must NOT complete the channel writer — the harness owns that.
    /// </summary>
    Task ProduceAsync(ChannelWriter<PrimeBatch> output, EngineOptions options, CancellationToken ct);
}

using System.Threading.Channels;

namespace PrimeForge.Core;

/// <summary>
/// The faithful re-creation of the 2010 method: test each candidate by dividing it by the
/// KNOWN PRIMES only, smallest first, stopping at the ceiling — sqrt(n) (correct) or n/2 (the
/// original "only test 50%" rule). Candidates are processed in ascending windows, parallel within
/// a window. The known-primes list is seeded complete up to sqrt(max) and grows as primes are
/// found, so every divisor a candidate needs is always present.
/// </summary>
public sealed class TrialDivisionEngine : IPrimeEngine
{
    public string Name => "trial";

    public async Task ProduceAsync(ChannelWriter<PrimeBatch> output, EngineOptions options, CancellationToken ct)
    {
        ulong max = options.MaxExclusive;
        if (max <= 2) return;

        // Seed: every prime up to a small bound, so the known list starts COMPLETE up to the frontier.
        // It then grows by appending every prime found, staying complete — so a window clamped to
        // w <= frontier always has every divisor (sqrt or n/2) it needs. This keeps the run faithful:
        // the engine trial-divides essentially from scratch instead of getting a big sieve head start.
        uint b = max > 1000UL ? 1000u : (uint)Math.Max(2UL, max - 1);
        uint[] seedAll = SmallPrimes.Upto(b);
        uint[] seed = max > b ? seedAll : Array.FindAll(seedAll, p => p < max);

        ulong[] known = new ulong[Math.Max(seed.Length * 2, 1024)];
        int knownCount = seed.Length;
        for (int i = 0; i < seed.Length; i++) known[i] = seed[i];

        long seq = 0;
        var seedBatch = new ulong[seed.Length];
        for (int i = 0; i < seed.Length; i++) seedBatch[i] = seed[i];
        await output.WriteAsync(new PrimeBatch(seq++, seedBatch), ct).ConfigureAwait(false);

        ulong frontier = (ulong)b + 1;
        int window = Math.Max(2048, options.SegmentSize);
        int workers = Math.Max(1, options.Workers);
        var po = new ParallelOptions { MaxDegreeOfParallelism = workers, CancellationToken = ct };

        while (frontier < max && !ct.IsCancellationRequested)
        {
            ulong lo = frontier;
            // Clamp the window so that n/2 < lo for every n in it: keeps the known prefix complete
            // enough for the half-ceiling mode regardless of how small the run is.
            int w = (int)Math.Min((ulong)window, lo);
            ulong hi = Math.Min(lo + (ulong)w, max);
            int count = (int)(hi - lo);
            if (count <= 0) break;

            var isPrime = new bool[count];
            int snap = knownCount; // stable read horizon for the parallel testers

            try
            {
                Parallel.For(0, count, po, k =>
                {
                    ulong n = lo + (ulong)k;
                    if ((n & 1UL) == 0UL) { isPrime[k] = false; return; } // evens are out; 2 shipped in the seed
                    isPrime[k] = IsPrimeByList(n, known, snap, options.Ceiling);
                });
            }
            catch (OperationCanceledException) { break; }

            var found = new List<ulong>(count / 8 + 1);
            for (int k = 0; k < count; k++)
                if (isPrime[k]) found.Add(lo + (ulong)k);

            if (found.Count > 0)
            {
                EnsureCapacity(ref known, knownCount + found.Count);
                for (int i = 0; i < found.Count; i++) known[knownCount++] = found[i];
                await output.WriteAsync(new PrimeBatch(seq++, found.ToArray()), ct).ConfigureAwait(false);
            }

            frontier = hi;
        }
    }

    private static bool IsPrimeByList(ulong n, ulong[] known, int knownCount, DivisorCeiling ceiling)
    {
        ulong limit = ceiling == DivisorCeiling.Sqrt ? (ulong)Math.Sqrt(n) : n >> 1;
        for (int i = 0; i < knownCount; i++)
        {
            ulong p = known[i];
            if (p > limit) break;
            if (n % p == 0UL) return false;
        }
        return true;
    }

    private static void EnsureCapacity(ref ulong[] arr, int needed)
    {
        if (arr.Length >= needed) return;
        int n = arr.Length;
        while (n < needed) n <<= 1;
        Array.Resize(ref arr, n);
    }
}

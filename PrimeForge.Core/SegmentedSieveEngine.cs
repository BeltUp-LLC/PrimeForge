// Copyright (c) 2026 BeltUp LLC
// SPDX-License-Identifier: Apache-2.0

using System.Buffers;
using System.Threading.Channels;

namespace PrimeForge.Core;

/// <summary>
/// The modern engine. Computes base primes up to sqrt(max) once, then hands each worker an
/// independent segment of the number line to sieve. Embarrassingly parallel, no shared mutable
/// state, no inter-segment races â€” the race-free form of the 2010 "each worker owns a chunk" idea.
/// </summary>
public sealed class SegmentedSieveEngine : IPrimeEngine
{
    public string Name => "sieve";

    public async Task ProduceAsync(ChannelWriter<PrimeBatch> output, EngineOptions options, CancellationToken ct)
    {
        ulong max = options.MaxExclusive;
        ulong rangeStart = Math.Max(2UL, options.LoInclusive);
        if (max <= 2 || rangeStart >= max) return;

        uint sqrt = (uint)Math.Sqrt(max) + 1;
        uint[] basePrimes = SmallPrimes.Upto(sqrt);

        int segSize = Math.Max(1024, options.SegmentSize);
        long totalSegments = (long)((max - rangeStart + (ulong)segSize - 1) / (ulong)segSize);

        long nextSeg = -1;
        int workerCount = Math.Max(1, options.Workers);
        var workers = new Task[workerCount];

        for (int w = 0; w < workerCount; w++)
        {
            workers[w] = Task.Run(async () =>
            {
                while (!ct.IsCancellationRequested)
                {
                    long seg = Interlocked.Increment(ref nextSeg);
                    if (seg >= totalSegments) break;

                    ulong lo = rangeStart + (ulong)seg * (ulong)segSize;
                    if (lo >= max) break;
                    ulong hi = Math.Min(lo + (ulong)segSize, max);

                    ulong[] primes = SieveSegment(lo, hi, basePrimes);
                    await output.WriteAsync(new PrimeBatch(seg, primes), ct).ConfigureAwait(false);
                }
            }, CancellationToken.None);
        }

        await Task.WhenAll(workers).ConfigureAwait(false);
    }

    /// <summary>Sieve the half-open range [lo, hi) and return the primes it contains, ascending.</summary>
    private static ulong[] SieveSegment(ulong lo, ulong hi, uint[] basePrimes)
    {
        int len = (int)(hi - lo);
        var pool = ArrayPool<bool>.Shared;
        bool[] composite = pool.Rent(len);
        try
        {
            Array.Clear(composite, 0, len);

            foreach (uint p in basePrimes)
            {
                ulong p2 = (ulong)p * p;
                if (p2 >= hi) break; // p > sqrt(hi): cannot be the smallest factor of anything in this segment

                // First multiple of p to mark: the larger of p*p and the first multiple >= lo.
                // (Multiples below p*p are already covered by a smaller prime; this also avoids marking p itself.)
                ulong start = p2 >= lo ? p2 : ((lo + p - 1) / p) * p;
                for (ulong j = start; j < hi; j += p)
                    composite[(int)(j - lo)] = true;
            }

            var list = new List<ulong>(EstimateCount(lo, hi));
            for (int i = 0; i < len; i++)
                if (!composite[i])
                    list.Add(lo + (ulong)i);

            return list.ToArray();
        }
        finally
        {
            pool.Return(composite);
        }
    }

    private static int EstimateCount(ulong lo, ulong hi)
    {
        double span = hi - lo;
        double ln = Math.Log(Math.Max(3.0, hi));
        return Math.Max(16, (int)(span / ln) + 16);
    }
}

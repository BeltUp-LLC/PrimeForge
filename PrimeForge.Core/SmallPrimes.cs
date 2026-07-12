namespace PrimeForge.Core;

/// <summary>
/// Plain (non-segmented) Sieve of Eratosthenes used to build the "base primes" up to
/// sqrt(max). Those base primes are all a segmented sieve — or a trial-division pass —
/// ever needs to mark/test every composite below max.
/// </summary>
public static class SmallPrimes
{
    /// <summary>All primes &lt;= <paramref name="limit"/>, ascending.</summary>
    public static uint[] Upto(uint limit)
    {
        if (limit < 2) return [];

        var composite = new bool[limit + 1];
        var primes = new List<uint>((int)(limit / (Math.Log(Math.Max(3, limit)) - 1)) + 16);

        for (uint i = 2; i <= limit; i++)
        {
            if (composite[i]) continue;
            primes.Add(i);
            for (ulong j = (ulong)i * i; j <= limit; j += i)
                composite[j] = true;
        }
        return primes.ToArray();
    }
}

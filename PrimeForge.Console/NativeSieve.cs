// Copyright (c) 2026 BeltUp LLC
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace PrimeForge.Console;

/// <summary>P/Invoke bridge to PrimeForge.Native.dll (C++ AVX2 + optional CUDA sieve).</summary>
internal static class NativeSieve
{
    private const string Dll = "PrimeForge.Native";

    [DllImport(Dll, EntryPoint = "pf_sieve_count", SetLastError = false)]
    private static extern long PfSieveCount(ulong maxExclusive, int workers);

    [DllImport(Dll, EntryPoint = "pf_cuda_count", SetLastError = false)]
    private static extern long PfCudaCount(ulong maxExclusive, int workers);

    [DllImport(Dll, EntryPoint = "pf_engine_info", SetLastError = false)]
    private static extern IntPtr PfEngineInfo();

    // â”€â”€ Public surface â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    /// <summary>False when PrimeForge.Native.dll is not present â€” run build.ps1 first.</summary>
    public static bool IsAvailable { get; } = TryProbe();

    public static string EngineInfo()
    {
        try { return Marshal.PtrToStringAnsi(PfEngineInfo()) ?? "unavailable"; }
        catch { return "unavailable"; }
    }

    /// <summary>Count all primes in [2, maxExclusive) using the C++ AVX2 segmented sieve.</summary>
    public static (long count, TimeSpan elapsed) Count(ulong maxExclusive, int workers = 0)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        long n = PfSieveCount(maxExclusive, workers);
        sw.Stop();
        return (n, sw.Elapsed);
    }

    /// <summary>
    /// Count all primes in [2, maxExclusive) on the GPU.
    /// Returns (-2, zero) when CUDA is not compiled in or no GPU is present.
    /// </summary>
    public static (long count, TimeSpan elapsed) CountCuda(ulong maxExclusive, int workers = 0)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        long n = PfCudaCount(maxExclusive, workers);
        sw.Stop();
        return (n, sw.Elapsed);
    }

    private static bool TryProbe()
    {
        try { PfSieveCount(10, 1); return true; }
        catch (DllNotFoundException) { return false; }
    }
}

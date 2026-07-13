// Copyright (c) 2026 BeltUp LLC
// SPDX-License-Identifier: Apache-2.0

using LibreHardwareMonitor.Hardware;

namespace PrimeForge.Core;

/// <summary>Reads a current CPU temperature in Â°C, or null if the platform won't give one up.</summary>
public interface ITemperatureSource : IDisposable
{
    bool Available { get; }
    double? ReadCpuTempC();
}

public sealed class ThermalOptions
{
    /// <summary>Shed workers at or above this temperature.</summary>
    public double TargetMaxC { get; init; } = 95;
    /// <summary>Add a worker back only once we cool to or below this (hysteresis).</summary>
    public double ResumeBelowC { get; init; } = 90;
    public int MinWorkers { get; init; } = 1;
    public int MaxWorkers { get; init; } = Math.Max(1, Environment.ProcessorCount - 1);
    public int PollMs { get; init; } = 750;
}

/// <summary>
/// Holds the CPU under a temperature ceiling by changing how many sieve workers are allowed to run.
/// Workers call <see cref="GateAsync"/> before each segment; any worker whose index is at or above the
/// current allowance parks until it cools off. Over the ceiling we shed fast (4 at a time if &gt;2Â°C over);
/// below the resume line we add one back at a time. The 2010 mistake â€” full all-core load with no
/// feedback â€” is replaced by a closed loop on real silicon temperature.
/// </summary>
public sealed class ThermalGovernor : IAsyncDisposable
{
    private readonly ITemperatureSource _src;
    private readonly ThermalOptions _o;
    private int _active;
    private double _lastTemp = double.NaN;
    private CancellationTokenSource? _cts;
    private Task? _loop;

    public ThermalGovernor(ITemperatureSource src, ThermalOptions o)
    {
        _src = src;
        _o = o;
        _active = o.MaxWorkers; // start wide open; the loop backs off if it's hot
    }

    public bool TempAvailable => _src.Available;
    public int ActiveWorkers => Volatile.Read(ref _active);
    public double LastTempC => Volatile.Read(ref _lastTemp);

    public void Start(CancellationToken ct)
    {
        if (!_src.Available) return; // nothing to govern on; caller falls back to a fixed worker cap
        _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        _loop = Task.Run(() => LoopAsync(_cts.Token), CancellationToken.None);
    }

    private async Task LoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            if (_src.ReadCpuTempC() is { } t)
            {
                Volatile.Write(ref _lastTemp, t);
                int a = Volatile.Read(ref _active);
                if (t >= _o.TargetMaxC)
                    a = Math.Max(_o.MinWorkers, a - (t >= _o.TargetMaxC + 2 ? 4 : 1));
                else if (t <= _o.ResumeBelowC)
                    a = Math.Min(_o.MaxWorkers, a + 1);
                Volatile.Write(ref _active, a);
            }
            try { await Task.Delay(_o.PollMs, ct).ConfigureAwait(false); }
            catch (OperationCanceledException) { break; }
        }
    }

    /// <summary>Park worker <paramref name="index"/> while it exceeds the current allowance.</summary>
    public async Task GateAsync(int index, CancellationToken ct)
    {
        while (index >= Volatile.Read(ref _active))
            await Task.Delay(150, ct).ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            _cts?.Cancel();
            if (_loop is not null) await _loop.ConfigureAwait(false);
        }
        catch { /* shutting down */ }
        _cts?.Dispose();
        _src.Dispose();
    }
}

/// <summary>CPU temperature via LibreHardwareMonitor. Needs the console to run elevated (kernel driver).</summary>
public sealed class LhmTemperatureSource : ITemperatureSource
{
    private readonly Computer? _computer;
    private readonly IHardware? _cpu;
    private readonly bool _ok;

    public LhmTemperatureSource()
    {
        try
        {
            _computer = new Computer { IsCpuEnabled = true };
            _computer.Open();
            _cpu = _computer.Hardware.FirstOrDefault(h => h.HardwareType == HardwareType.Cpu);
            _ok = _cpu is not null && TryRead(out _);
        }
        catch { _ok = false; }
    }

    public bool Available => _ok;

    public double? ReadCpuTempC() => TryRead(out var t) ? t : null;

    private bool TryRead(out double temp)
    {
        temp = double.NaN;
        if (_cpu is null) return false;
        try
        {
            _cpu.Update();
            double best = double.NaN;
            foreach (var s in _cpu.Sensors)
            {
                if (s.SensorType != SensorType.Temperature || s.Value is not float v) continue;
                if (v is <= 1f or > 155f) continue; // bogus 0.0 = driver isn't feeding data (needs elevation); never trust it
                string n = s.Name ?? "";
                // Prefer the package / Tctl / Tdie reading; otherwise fall back to the hottest core.
                if (n.Contains("Package", StringComparison.OrdinalIgnoreCase) ||
                    n.Contains("Tctl", StringComparison.OrdinalIgnoreCase) ||
                    n.Contains("Tdie", StringComparison.OrdinalIgnoreCase))
                {
                    temp = v;
                    return true;
                }
                if (double.IsNaN(best) || v > best) best = v;
            }
            if (!double.IsNaN(best)) { temp = best; return true; }
        }
        catch { /* sensor hiccup */ }
        return false;
    }

    public void Dispose()
    {
        try { _computer?.Close(); } catch { }
    }
}

/// <summary>Deterministic temperature source for testing the governor's control logic.</summary>
public sealed class FakeTemperatureSource(Func<double> read) : ITemperatureSource
{
    public bool Available => true;
    public double? ReadCpuTempC() => read();
    public void Dispose() { }
}

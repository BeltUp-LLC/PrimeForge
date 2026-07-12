using System.Globalization;
using PrimeForge.Console;
using PrimeForge.Core;

var (verb, opt) = ParseArgs(args);

int code;
try
{
    switch (verb)
    {
        case "run": code = await RunAsync(opt); break;
        case "verify": code = await VerifyAsync(); break;
        case "bench": code = await BenchAsync(opt); break;
        case "nbench": code = NativeBenchCmd(opt); break;
        case "export": code = ExportCmd(opt); break;
        case "index": code = IndexCmd(opt); break;
        case "help" or "--help" or "-h": code = Usage(); break;
        default: Console.Error.WriteLine($"Unknown command: {verb}"); code = Usage(); break;
    }
}
catch (Exception ex)
{
    Console.Error.WriteLine($"ERROR: {ex.Message}");
    code = 1;
}
return code;

// ───────────────────────────── commands ─────────────────────────────

static async Task<int> RunAsync(Dictionary<string, string> opt)
{
    string engineName = Get(opt, "engine", "sieve");
    string ceiling = Get(opt, "ceiling", "sqrt");
    string format = Get(opt, "format", "binary");
    bool withLength = Get(opt, "with-length", "false").Equals("true", StringComparison.OrdinalIgnoreCase);
    string outPath = Get(opt, "out", format == "text" ? "primes.txt" : "primes.bin");
    long capMb = GetL(opt, "cap-mb", 3072);
    long hardMb = GetL(opt, "hard-mb", 4096);
    ulong max = (ulong)GetL(opt, "max", 1_000_000_000_000);
    int workers = (int)GetL(opt, "workers", Math.Max(1, Environment.ProcessorCount - 1));
    int seg = (int)GetL(opt, "seg", 1 << 18);
    string coordKind = Get(opt, "coord", "sqlite");
    string dbPath = Get(opt, "db", "primeforge.db");
    long minutes = GetL(opt, "minutes", 0);
    long seconds = GetL(opt, "seconds", 0);
    TimeSpan? maxDuration = (minutes > 0 || seconds > 0) ? TimeSpan.FromSeconds(minutes * 60 + seconds) : null;
    var engine = MakeEngine(engineName);
    var engineOpts = new EngineOptions
    {
        MaxExclusive = max,
        SegmentSize = seg,
        Workers = workers,
        Ceiling = ceiling.Equals("half", StringComparison.OrdinalIgnoreCase) ? DivisorCeiling.Half : DivisorCeiling.Sqrt,
    };

    await using var store = MakeStore(format, outPath, withLength);
    await using var coord = MakeCoord(coordKind, dbPath);

    Console.WriteLine($"PrimeForge  engine={engine.Name}  ceiling={ceiling}  format={format}  workers={workers}  cap={capMb:N0}MB");
    Console.WriteLine($"            out={outPath}  coord={coordKind}{(coordKind == "none" ? "" : $" ({(coordKind == "json" ? Path.ChangeExtension(dbPath, ".json") : dbPath)})")}");
    if (maxDuration is { } cap) Console.WriteLine($"            time cap={cap.TotalMinutes:N0} min");
    Console.WriteLine();

    var runOpts = new RunOptions
    {
        Engine = engine,
        Store = store,
        Coordinator = coord,
        EngineOptions = engineOpts,
        SoftCapBytes = capMb * 1024 * 1024,
        HardCapBytes = hardMb * 1024 * 1024,
        MaxDuration = maxDuration,
        OnProgress = PrintProgress
    };

    var result = await new PrimeRun().ExecuteAsync(runOpts, CancellationToken.None);
    Console.WriteLine();
    Console.WriteLine();
    PrintResult(result, outPath);
    return 0;
}

static async Task<int> VerifyAsync()
{
    Console.WriteLine("Verifying against known prime counts (π) ...");
    bool ok = true;

    foreach (var (max, expected) in new (ulong, long)[] { (1_000_000UL, 78_498), (10_000_000UL, 664_579) })
    {
        var res = await CountAsync(new SegmentedSieveEngine(), max, DivisorCeiling.Sqrt);
        bool pass = res.Count == expected;
        ok &= pass;
        Console.WriteLine($"  sieve  π({max,12:N0}) = {res.Count,10:N0}  expected {expected,10:N0}  largest {res.Largest,10:N0}  {(pass ? "PASS" : "FAIL")}");
    }

    var t = await CountAsync(new TrialDivisionEngine(), 1_000_000UL, DivisorCeiling.Sqrt);
    bool tpass = t.Count == 78_498;
    ok &= tpass;
    Console.WriteLine($"  trial  π({1_000_000,12:N0}) = {t.Count,10:N0}  expected {78_498,10:N0}  largest {t.Largest,10:N0}  {(tpass ? "PASS" : "FAIL")}");

    Console.WriteLine();
    Console.WriteLine(ok ? "VERIFY: ALL PASS" : "VERIFY: FAILURES");
    return ok ? 0 : 2;
}

static async Task<int> BenchAsync(Dictionary<string, string> opt)
{
    double seconds = GetL(opt, "seconds", 5);
    ulong max = (ulong)GetL(opt, "max", 1_000_000_000_000);
    int workers = (int)GetL(opt, "workers", Math.Max(1, Environment.ProcessorCount - 1));

    Console.WriteLine($"Benchmark — {seconds:N0}s per engine, {workers} workers, {Environment.ProcessorCount} logical cores");
    Console.WriteLine($"  {"engine",-20} {"primes",15} {"largest",18} {"primes/sec",16}");
    Console.WriteLine($"  {new string('-', 20)} {new string('-', 15)} {new string('-', 18)} {new string('-', 16)}");

    var lineups = new (string name, Func<IPrimeEngine> make, DivisorCeiling ceil)[]
    {
        ("sieve",             () => new SegmentedSieveEngine(), DivisorCeiling.Sqrt),
        ("trial (sqrt)",      () => new TrialDivisionEngine(),  DivisorCeiling.Sqrt),
        ("trial (half/2010)", () => new TrialDivisionEngine(),  DivisorCeiling.Half),
    };

    foreach (var (name, make, ceil) in lineups)
    {
        var res = await CountAsync(make(), max, ceil, workers, TimeSpan.FromSeconds(seconds));
        Console.WriteLine($"  {name,-20} {res.Count,15:N0} {res.Largest,18:N0} {res.PrimesPerSec,16:N0}");
    }
    return 0;
}

static int NativeBenchCmd(Dictionary<string, string> opt)
{
    if (!NativeSieve.IsAvailable)
    {
        System.Console.Error.WriteLine("PrimeForge.Native.dll not found.");
        System.Console.Error.WriteLine("  Build it: cd PrimeForge.Native && .\\build.ps1");
        return 1;
    }

    ulong max     = (ulong)GetL(opt, "max", 1_000_000_000_000);
    int   workers = (int)GetL(opt, "workers", Math.Max(1, Environment.ProcessorCount - 1));

    System.Console.WriteLine($"Native bench — max={max:N0}  workers={workers}");
    System.Console.WriteLine($"  {NativeSieve.EngineInfo()}");
    System.Console.WriteLine();
    System.Console.WriteLine($"  {"engine",-26} {"primes",15} {"elapsed",10} {"primes/sec",16}");
    System.Console.WriteLine($"  {new string('-', 26)} {new string('-', 15)} {new string('-', 10)} {new string('-', 16)}");

    // C++ AVX2 sieve
    var (count, elapsed) = NativeSieve.Count(max, workers);
    double pps = count / Math.Max(0.001, elapsed.TotalSeconds);
    System.Console.WriteLine($"  {"native/avx2",-26} {count,15:N0} {elapsed.TotalSeconds,9:N2}s {pps,16:N0}");

    // CUDA (if available)
    var (cudaCount, cudaElapsed) = NativeSieve.CountCuda(max, workers);
    if (cudaCount == -2)
        System.Console.WriteLine($"  {"cuda/gpu",-26} (not available — install CUDA Toolkit 12.x, then re-run build.ps1)");
    else
    {
        double cpps = cudaCount / Math.Max(0.001, cudaElapsed.TotalSeconds);
        System.Console.WriteLine($"  {"cuda/gpu",-26} {cudaCount,15:N0} {cudaElapsed.TotalSeconds,9:N2}s {cpps,16:N0}");
    }

    System.Console.WriteLine();
    return 0;
}

static int ExportCmd(Dictionary<string, string> opt)
{
    string inPath = Get(opt, "in", "primes.bin");
    int tail = (int)GetL(opt, "tail", 0);
    int head = (int)GetL(opt, "head", 0);

    if (!File.Exists(inPath)) { Console.Error.WriteLine($"not found: {inPath}"); return 1; }

    if (head > 0)
    {
        int n = 0;
        foreach (var p in BinaryGapPrimeStore.Decode(inPath)) { Console.WriteLine(p); if (++n >= head) break; }
    }
    if (tail > 0)
    {
        var q = new Queue<ulong>(tail + 1);
        foreach (var p in BinaryGapPrimeStore.Decode(inPath)) { if (q.Count == tail) q.Dequeue(); q.Enqueue(p); }
        foreach (var p in q) Console.WriteLine(p);
    }
    if (head == 0 && tail == 0)
    {
        long c = 0; ulong last = 0;
        foreach (var p in BinaryGapPrimeStore.Decode(inPath)) { c++; last = p; }
        Console.WriteLine($"count = {c:N0}   largest = {last:N0}  ({Digits(last)} digits)");
    }
    return 0;
}

static int IndexCmd(Dictionary<string, string> opt)
{
    string inPath = Get(opt, "in", "primes.bin");
    string outPath = Get(opt, "out", "primes.idx");
    long interval = GetL(opt, "interval", 1_000_000);

    if (!File.Exists(inPath)) { Console.Error.WriteLine($"not found: {inPath}"); return 1; }

    Console.WriteLine($"Building index  in={inPath}  out={outPath}  interval={interval:N0}");

    using var fs = new FileStream(outPath, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16);
    using var bw = new BinaryWriter(fs);
    long entries = 0;

    foreach (var (byteOffset, ordinal, prime) in BinaryGapPrimeStore.DecodeWithOffsets(inPath))
    {
        if (ordinal % interval == 0)
        {
            bw.Write(ordinal);    // 8 bytes: prime ordinal (0-based)
            bw.Write(byteOffset); // 8 bytes: byte offset in primes.bin
            bw.Write(prime);      // 8 bytes: prime value at this waypoint
            entries++;
            if (entries % 1000 == 0)
                Console.Write($"\r  {entries:N0} entries  prime={prime:N0}    ");
        }
    }

    Console.WriteLine();
    Console.WriteLine($"  Done. {entries:N0} waypoints  index size={new FileInfo(outPath).Length / 1024.0:N1} KB");
    return 0;
}

// ───────────────────────────── helpers ─────────────────────────────

static async Task<RunResult> CountAsync(IPrimeEngine engine, ulong max, DivisorCeiling ceiling,
    int? workers = null, TimeSpan? maxDuration = null)
{
    var store = new CountingPrimeStore();
    var runOpts = new RunOptions
    {
        Engine = engine,
        Store = store,
        EngineOptions = new EngineOptions
        {
            MaxExclusive = max,
            Workers = workers ?? Math.Max(1, Environment.ProcessorCount - 1),
            Ceiling = ceiling
        },
        SoftCapBytes = long.MaxValue,
        HardCapBytes = long.MaxValue,
        MaxDuration = maxDuration
    };
    return await new PrimeRun().ExecuteAsync(runOpts, CancellationToken.None);
}

static void PrintProgress(RunStatus s)
{
    Console.Write(
        $"\r  {s.Count,15:N0} primes | largest {s.Largest,18:N0} ({s.LargestDigits}d) | " +
        $"{Mb(s.Bytes),8:N1}/{Mb(s.CapBytes),0:N0} MB | {s.PrimesPerSec,13:N0}/s | {s.ElapsedSec,6:N1}s   ");
}

static void PrintResult(RunResult r, string outPath)
{
    Console.WriteLine("  ──────────────────────────────────────────────");
    Console.WriteLine($"   engine         : {r.Engine}");
    Console.WriteLine($"   primes found   : {r.Count:N0}");
    Console.WriteLine($"   largest prime  : {r.Largest:N0}  ({r.LargestDigits} digits)");
    Console.WriteLine($"   file size      : {Mb(r.Bytes):N1} MB   ({outPath})");
    Console.WriteLine($"   elapsed        : {r.ElapsedSec:N2} s");
    Console.WriteLine($"   throughput     : {r.PrimesPerSec:N0} primes/s");
    Console.WriteLine($"   cap reached    : {r.CapReached}");
    Console.WriteLine();
    Console.WriteLine("   how long were they?  (digit-length distribution)");
    Console.WriteLine($"     {"digits",6}  {"count",16}");
    for (int d = 1; d < r.DigitHistogram.Length; d++)
        if (r.DigitHistogram[d] > 0)
            Console.WriteLine($"     {d,6}  {r.DigitHistogram[d],16:N0}");
}

static double Mb(long bytes) => bytes / 1024.0 / 1024.0;

static int Digits(ulong v) { int d = 1; while (v >= 10) { v /= 10; d++; } return d; }

static IPrimeEngine MakeEngine(string name) =>
    name.Equals("trial", StringComparison.OrdinalIgnoreCase) ? new TrialDivisionEngine() : new SegmentedSieveEngine();

static IPrimeStore MakeStore(string fmt, string path, bool withLength) => fmt.ToLowerInvariant() switch
{
    "text" => new TextPrimeStore(path, withLength),
    "count" or "none" => new CountingPrimeStore(), // diskless: just largest + count + digit histogram
    _ => new BinaryGapPrimeStore(path)
};

static ICoordinator MakeCoord(string kind, string db) => kind.ToLowerInvariant() switch
{
    "none" => new NullCoordinator(),
    "json" => new JsonCoordinator(Path.ChangeExtension(db, ".json")),
    _ => new SqliteCoordinator(db)
};

static (string verb, Dictionary<string, string> opt) ParseArgs(string[] a)
{
    var opt = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    int i = 0;
    string verb = "run";
    if (a.Length > 0 && !a[0].StartsWith("--")) { verb = a[0].ToLowerInvariant(); i = 1; }
    for (; i < a.Length; i++)
    {
        if (!a[i].StartsWith("--")) continue;
        string key = a[i][2..];
        string val = (i + 1 < a.Length && !a[i + 1].StartsWith("--")) ? a[++i] : "true";
        opt[key] = val;
    }
    return (verb, opt);
}

static string Get(Dictionary<string, string> o, string k, string d) => o.TryGetValue(k, out var v) ? v : d;

static long GetL(Dictionary<string, string> o, string k, long d) =>
    o.TryGetValue(k, out var v) && long.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out var n) ? n : d;

static int Usage()
{
    Console.WriteLine("""
        PrimeForge — parallel prime generator

        run      generate primes until the storage cap is hit
          --engine sieve|trial     (default sieve)
          --ceiling sqrt|half      trial only; half = the 2010 "50%" rule (default sqrt)
          --format binary|text     binary = gap-encoded, text = one per line (default binary)
          --out PATH               output file (default primes.bin / primes.txt)
          --cap-mb N               soft cap, stop near this size (default 3072)
          --hard-mb N              hard cap safety stop (default 4096)
          --max N                  candidate ceiling (default 1e12; cap usually stops first)
          --workers N              producer threads (default cores-1)
          --seg N                  segment / window size (default 262144)
          --coord sqlite|json|none status sink for attaching clients (default sqlite)
          --db PATH                coordinator path (default primeforge.db)
          --minutes N / --seconds N  time cap (run self-stops)

        verify   prove correctness against known π values
        bench    race sieve vs trial(sqrt) vs trial(half) for N seconds
          --seconds N (default 5)  --max N  --workers N
        export   read a binary gap file back
          --in PATH  --head N  --tail N   (no flags = count + largest)
        index    build a seek index over a binary gap file
          --in PATH  --out PATH  --interval N  (default interval=1,000,000 primes)
        thermal  show live CPU temperature (needs Administrator)
        nbench   benchmark the native C++ / CUDA engine
          --max N      candidate ceiling (default 1e12)
          --workers N  CPU threads (default cores-1; CUDA ignores this)
        """);
    return 1;
}

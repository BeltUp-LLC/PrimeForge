# PrimeForge

**A modern prime number engine — and the last chapter of a three-part story.**

Built and maintained by **BeltUp LLC** — [beltup.net](https://beltup.net)

The complete engine — including the fast segmented sieve and the CUDA kernel — is
published here under the Apache License 2.0 (initially released under MIT on
2026-07-12; relicensed to Apache 2.0 going forward — the MIT grant remains valid
for that earlier snapshot; see [NOTICE](NOTICE)).

---

## The Story

This is the third part of a trilogy:

1. **[PrimeNumberGenerator2010](https://github.com/BeltUp-LLC/PrimeNumberGenerator2010)** —
   in 2010, a brute-force trial-division prime generator was written from scratch as a
   personal project. The original source was lost to a drive failure. In 2026 it was
   rebuilt from memory as faithfully as possible, including its original inefficiency
   (dividing by every candidate up to `n/2` instead of `sqrt(n)`). That version ran for
   roughly **a year of wall-clock compute** to reach meaningful depth.
2. **[prime-data](https://github.com/BeltUp-LLC/prime-data)** — the verified dataset
   produced by these engines: every prime below one trillion, plus derived statistics
   (digit-length distribution, gap records, and more).
3. **PrimeForge** (this repo) — the 2026 rewrite. A parallel, segmented sieve, written
   in C++ for the hot path with a .NET orchestration layer around it, that generates
   **every prime below one trillion (37,607,912,018 of them) in well under 12 minutes**
   on a 12-core desktop CPU — millions of times faster than the 2010 approach, mostly
   from one change: dividing by `sqrt(n)` instead of `n/2`, plus segmenting the sieve to
   fit in cache and running it across all cores.

### Verified run

| | |
|---|---|
| Primes found (below 10¹²) | 37,607,912,018 — matches the documented value of π(10¹²) exactly (independent correctness check) |
| Largest prime found | 999,999,999,989 (the largest prime below one trillion — also independently verifiable) |
| Elapsed — end-to-end (writing 36 GB to disk) | 713.84 s (~11.9 minutes) |
| Elapsed — in-memory (no disk write) | 504.49 s (~8.4 minutes) |
| Throughput — end-to-end | ~52,684,216 primes/sec, including disk I/O |
| Throughput — in-memory | ~74,534,209 primes/sec, compute only |
| Output written | 36,042.2 MB (binary format) |
| Engine | segmented sieve, 12 workers, cap not reached |
| Rig | AMD Ryzen 9 5900XT, 16 cores @ 3.50 GHz base (run used 12 of 16 cores), 32 GB RAM, output written to a secondary consumer multi-TB drive |

Digit-length distribution (sealed, verified to 10¹²):

| Digits | Count |
|---|---:|
| 1 | 4 |
| … | … |
| 12 | 33,489,857,205 |
| **Total** | **37,607,912,018** |

> **Note on this table:** the two elapsed/throughput figures are the *same workload on the
> same machine* (Ryzen 9 5900XT), differing only in whether the ~36 GB gap-encoded output
> was written to disk. The in-memory run (504.49 s) isolates raw compute throughput; the
> end-to-end run (713.84 s) includes writing the full file to a consumer drive — the
> ~209 s difference is the disk-I/O cost. These figures were supplied as owner-verified
> terminal output and reproduced as given; they were not independently re-run as part of
> this documentation pass. The `/stats` API endpoint reports both runs.

### The CUDA experiment (and why the CPU won)

Alongside the CPU engine, this project includes a CUDA GPU kernel that sieves the same
ranges, run on an NVIDIA GeForce RTX 3060 Ti (8 GB) against the 12-core CPU run above.
**The GPU lost.** A segmented Sieve of Eratosthenes is memory-bound, not
compute-bound: each candidate needs one cheap bit-flip, and the bottleneck is how fast
you can stream a segment through cache. A modern desktop CPU's cache hierarchy is
already close to ideal for that access pattern. Moving the same work to a GPU adds
host-to-device transfer overhead and a less cache-friendly memory model for a workload
that was never compute-limited in the first place — so the GPU kernel measured
consistently *slower* than the AVX2 CPU path at every range size we tested. We kept the
CUDA code and are publishing the result because a documented negative result is still a
real result: it tells you *not* to reach for a GPU the next time someone hands you a
memory-bound bit-sieve.

---

## NOT FOR CRYPTOGRAPHIC USE

**Do not use output from this project as cryptographic key material.**

PrimeForge enumerates primes deterministically, in ascending order, starting from a
fixed point (2). That is the *opposite* of what cryptography needs: primes selected for
RSA, Diffie-Hellman, or any other cryptosystem must be large, sampled unpredictably from
a huge search space, and generated with a cryptographically secure random source and a
primality test appropriate for that use (e.g. Baillie-PSW or Miller-Rabin with enough
rounds) — never read off an enumerated, publicly reproducible list.

If you need primes for cryptography, use your platform's vetted crypto library
(e.g. `System.Security.Cryptography`, OpenSSL, libsodium) and never hand-roll prime
generation or selection for key material.

---

## Quick Start

Requires the [.NET 10 SDK](https://dot.net/download).

```bash
git clone https://github.com/BeltUpLLC/PrimeForge
cd PrimeForge

dotnet build PrimeForge.slnx -c Release
```

Generate primes with the default segmented-sieve engine:

```bash
# Count primes under 10,000,000 and print stats — completes in well under a second
dotnet run --project PrimeForge.Console -c Release -- run --format count --max 10000000

# Generate primes to a text file, capped by time instead of ceiling
dotnet run --project PrimeForge.Console -c Release -- run --format text --out primes.txt --seconds 30
```

**Never run without `--max`, `--seconds`, or `--minutes` bounding the work** — the
default ceiling is 10^12 and the default cap is 3 GB of output; an unbounded run will
use all of that before stopping.

### Verified against known values

`PrimeForge.Console` includes a `verify` command that checks the engine's prime counts
against known values of π(10ⁿ) (the prime-counting function) up to whatever ceiling you
give it — the same check used to confirm the π(10¹²) = 37,607,912,018 result described
above.

```bash
dotnet run --project PrimeForge.Console -c Release -- verify --max 100000000
```

---

## Projects in this repository

| Project | What it is |
|---|---|
| `PrimeForge.Core` | Shared engine contracts, run coordinator, SQLite-backed progress store, the segmented sieve, the plain sieve, the 2010-style trial-division engine, and a thermal governor |
| `PrimeForge.Console` | CLI: `run`, `verify`, `bench`, `nbench`, `export`, `index` |
| `PrimeForge.Api` | Minimal ASP.NET Core API serving prime queries (`/prime/is`, `/prime/next`, `/prime/prev`, `/prime/range`, `/prime/gap`, `/stats`) by sieving small windows on demand |
| `PrimeForge.Native` | C++ AVX2 segmented sieve + optional CUDA GPU kernel, exposed to .NET via P/Invoke (used by the `nbench` command) |

---

## The trilogy, and the output format

This repository is one of three:

- **[BeltUp-LLC/PrimeNumberGenerator2010](https://github.com/BeltUp-LLC/PrimeNumberGenerator2010)** —
  the original: the 2010 trial-division generator, reconstructed from memory in 2026,
  preserved warts and all as a historical baseline.
- **[BeltUp-LLC/prime-data](https://github.com/BeltUp-LLC/prime-data)** — the published
  dataset: every prime below one trillion as produced by this engine, plus derived
  statistics. Its Python decoder parses this engine's gap-encoded binary output
  directly, and the repo hosts the download link for the published ~36 GB dataset.
- **PrimeForge** (this repo) — the 2026 engine that generates it all.

**Why gap encoding?** Storing 37.6 billion primes as raw 8-byte integers would take
~300 GB. PrimeForge's binary format instead stores each prime as a LEB128 varint of its
*gap* from the previous prime — gaps below 10¹² are tiny (average ~27), so almost every
prime costs a single byte. That keeps the full 1-trillion output at ~36 GB, small
enough to publish, and the `export` and `index` commands (and prime-data's decoder)
reconstruct exact primes from it losslessly.

---

## Build instructions

### `PrimeForge.Core`, `PrimeForge.Console`, `PrimeForge.Api` (.NET)

- **Prerequisite:** [.NET 10 SDK](https://dot.net/download).
- `dotnet build PrimeForge.slnx -c Release` builds all three projects.

### `PrimeForge.Native` (C++ / CUDA)

- **Prerequisites:** CMake 3.20+, Ninja, an MSVC (Windows) or GCC/Clang (Linux/macOS)
  toolchain with AVX2 support, and — optionally — the
  [NVIDIA CUDA Toolkit 12.x](https://developer.nvidia.com/cuda-downloads) if you want
  the GPU kernel (the CPU path builds and runs fine without it; CMake detects CUDA
  automatically and skips the GPU kernel if it isn't present).
- On Windows with Visual Studio installed: `./build.ps1` from `PrimeForge.Native/`.
- Manually: `cmake -S . -B build -G Ninja -DCMAKE_BUILD_TYPE=Release && cmake --build build`
- `build.ps1` copies the resulting `PrimeForge.Native.dll` next to the Console build
  output so `nbench` can find it.

---

## Support This Project

PrimeForge is free and open source. If you find it useful:

- **Star the repo** — helps others find it
- **[GitHub Sponsors](https://github.com/sponsors/BeltUpLLC)** — supports ongoing development
- **Open an issue** — bugs, questions, ideas all welcome

---

## License

Apache License 2.0 — see [LICENSE](LICENSE) and [NOTICE](NOTICE)

Versions at and before commit `233f47b` (2026-07-12) were released under the
MIT License; that grant remains valid for those versions.

Copyright © 2026 BeltUp LLC

---

## About BeltUp LLC

BeltUp LLC builds software tools focused on data, performance, and reliability.
PrimeForge is our open-source contribution to the mathematics and developer community.

[beltup.net](https://beltup.net) | [GitHub](https://github.com/BeltUpLLC)

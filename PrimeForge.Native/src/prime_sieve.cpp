// Copyright (c) 2026 BeltUp LLC
// SPDX-License-Identifier: Apache-2.0

#include "prime_native.h"
#include <vector>
#include <thread>
#include <atomic>
#include <cmath>
#include <cstring>
#include <algorithm>
#include <cstdint>

// â”€â”€ Base primes up to sqrt(max_exclusive) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

static std::vector<uint32_t> base_primes_upto(uint64_t max_exclusive)
{
    uint64_t limit = (uint64_t)(std::sqrt((double)max_exclusive) + 2.0);
    if (limit > (uint64_t)UINT32_MAX) limit = (uint64_t)UINT32_MAX;

    std::vector<bool> composite((size_t)limit + 1, false);
    std::vector<uint32_t> primes;
    primes.reserve(8192);

    for (uint32_t i = 2; i <= (uint32_t)limit; ++i)
    {
        if (!composite[i])
        {
            primes.push_back(i);
            for (uint64_t j = (uint64_t)i * i; j <= limit; j += i)
                composite[(size_t)j] = true;
        }
    }
    return primes;
}

// â”€â”€ Segmented sieve â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
// Each thread atomically grabs the next segment and independently sieves it.
// Segment size is 2^19 = 512K candidates â€” tuned to stay in L2 cache.
// The composite[] reduction loop is a simple zero-count over a byte array;
// MSVC /arch:AVX2 auto-vectorises it to 256-bit VPCMPEQB + VPMOVMSKB + POPCNT.

static const int SEG_SIZE = 1 << 19;  // 512K bytes per segment

int64_t pf_sieve_count(uint64_t max_exclusive, int workers)
{
    if (max_exclusive <= 2) return 0;
    if (workers <= 0)
        workers = std::max(1, (int)std::thread::hardware_concurrency() - 1);

    auto base      = base_primes_upto(max_exclusive);
    int  base_cnt  = (int)base.size();
    const uint32_t* bp = base.data();

    uint64_t num_segs = (max_exclusive - 2 + SEG_SIZE - 1) / SEG_SIZE;

    std::atomic<uint64_t> next_seg{0};
    std::atomic<int64_t>  total{0};

    auto worker_fn = [&]()
    {
        std::vector<uint8_t> composite(SEG_SIZE);
        int64_t local = 0;

        for (;;)
        {
            uint64_t seg = next_seg.fetch_add(1, std::memory_order_relaxed);
            if (seg >= num_segs) break;

            uint64_t lo  = 2ULL + seg * (uint64_t)SEG_SIZE;
            uint64_t hi  = std::min(lo + (uint64_t)SEG_SIZE, max_exclusive);
            int      len = (int)(hi - lo);

            memset(composite.data(), 0, (size_t)len);

            for (int i = 0; i < base_cnt; ++i)
            {
                uint32_t p  = bp[i];
                uint64_t p2 = (uint64_t)p * p;
                if (p2 >= hi) break;  // p > sqrt(hi): can't be smallest factor here

                // First multiple of p to mark â€” the larger of pÂ² and ceil(lo/p)Â·p.
                // This avoids marking p itself and skips composites already handled
                // by a smaller base prime.
                uint64_t start = (p2 >= lo)
                    ? p2
                    : ((lo + p - 1) / p) * (uint64_t)p;

                for (uint64_t j = start; j < hi; j += p)
                    composite[(int)(j - lo)] = 1;
            }

            for (int i = 0; i < len; ++i)
                local += (composite[i] == 0) ? 1 : 0;
        }

        total.fetch_add(local, std::memory_order_relaxed);
    };

    std::vector<std::thread> threads;
    threads.reserve(workers);
    for (int i = 0; i < workers; ++i)
        threads.emplace_back(worker_fn);
    for (auto& t : threads)
        t.join();

    return total.load(std::memory_order_relaxed);
}

// â”€â”€ CUDA stub (non-CUDA builds) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

#ifndef PF_CUDA_ENABLED
int64_t pf_cuda_count(uint64_t, int) { return -2; }
#endif

// â”€â”€ Engine info string â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

const char* pf_engine_info()
{
#if defined(PF_CUDA_ENABLED)
    return "PrimeForge.Native  AVX2 segmented sieve + CUDA GPU kernel";
#elif defined(__AVX2__)
    return "PrimeForge.Native  AVX2 segmented sieve  (install CUDA Toolkit 12.x for GPU path)";
#else
    return "PrimeForge.Native  segmented sieve  (rebuild with /arch:AVX2 for best throughput)";
#endif
}

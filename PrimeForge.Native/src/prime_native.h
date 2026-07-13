// Copyright (c) 2026 BeltUp LLC
// SPDX-License-Identifier: Apache-2.0

#pragma once
#include <stdint.h>

#ifdef _WIN32
  #define PF_API __declspec(dllexport)
#else
  #define PF_API __attribute__((visibility("default")))
#endif

#ifdef __cplusplus
extern "C" {
#endif

// Count all primes in [2, max_exclusive) using a multi-threaded AVX2-optimized segmented sieve.
// workers=0 â†’ hardware_concurrency()-1.
PF_API int64_t pf_sieve_count(uint64_t max_exclusive, int workers);

// Count all primes in [2, max_exclusive) on the GPU via CUDA.
// Returns -2 if CUDA is not compiled in or no GPU is present.
PF_API int64_t pf_cuda_count(uint64_t max_exclusive, int workers);

// Null-terminated ASCII string describing engine capabilities. Do NOT free.
PF_API const char* pf_engine_info();

#ifdef __cplusplus
}
#endif

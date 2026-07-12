cmake_minimum_required(VERSION 3.20)
project(PrimeForge_Native CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

# ── Core DLL (always built) ───────────────────────────────────────────────────
add_library(PrimeForge.Native SHARED
    src/prime_sieve.cpp
)
target_include_directories(PrimeForge.Native PUBLIC src)

# Scope compiler flags by language — nvcc rejects MSVC flags if passed globally.
if(MSVC)
    target_compile_options(PrimeForge.Native PRIVATE
        $<$<COMPILE_LANGUAGE:CXX>:/O2 /arch:AVX2 /W3>
        $<$<COMPILE_LANGUAGE:CUDA>:-O3>
    )
else()
    target_compile_options(PrimeForge.Native PRIVATE
        $<$<COMPILE_LANGUAGE:CXX>:-O3 -mavx2 -march=native -fvisibility=hidden>
        $<$<COMPILE_LANGUAGE:CUDA>:-O3>
    )
endif()
set_target_properties(PrimeForge.Native PROPERTIES
    RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}"
    LIBRARY_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}"
    OUTPUT_NAME "PrimeForge.Native"
)

# ── Optional CUDA path ────────────────────────────────────────────────────────
# Requires CUDA Toolkit 12.x — install from developer.nvidia.com/cuda-downloads
# then re-run build.ps1 to compile prime_sieve_cuda.cu.
find_package(CUDAToolkit QUIET)
if(CUDAToolkit_FOUND)
    message(STATUS "CUDA ${CUDAToolkit_VERSION} found — GPU sieve enabled (arch 86 89 90)")
    enable_language(CUDA)
    target_sources(PrimeForge.Native PRIVATE src/prime_sieve_cuda.cu)
    target_compile_definitions(PrimeForge.Native PRIVATE PF_CUDA_ENABLED)
    target_link_libraries(PrimeForge.Native PRIVATE CUDA::cudart)
    set_property(TARGET PrimeForge.Native PROPERTY CUDA_ARCHITECTURES 86 89 90)
else()
    message(STATUS "CUDA not found — GPU sieve disabled (pf_cuda_count returns -2)")
    message(STATUS "  Install CUDA Toolkit 12.x from developer.nvidia.com to enable GPU path")
endif()

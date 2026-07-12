# PrimeForge.Native -- native engine build script
# Builds PrimeForge.Native.dll via MSVC + Ninja using VS-bundled CMake.
# Re-run after any source change, or after installing CUDA Toolkit 12.x.

$ErrorActionPreference = "Stop"

# Find VS install
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
if (Test-Path $vswhere) {
    $vs_root = & $vswhere -latest -property installationPath
} else {
    $vs_root = "N:\Program Files\Microsoft Visual Studio\18\Community"
}

$vsdev  = "$vs_root\Common7\Tools\VsDevCmd.bat"
$cmake  = "$vs_root\Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin\cmake.exe"
$ninja  = "$vs_root\Common7\IDE\CommonExtensions\Microsoft\CMake\Ninja\ninja.exe"

foreach ($f in @($vsdev, $cmake, $ninja)) {
    if (-not (Test-Path $f)) { throw "Not found: $f" }
}

$src_dir   = $PSScriptRoot
$build_dir = "$src_dir\build"

Write-Host ""
Write-Host "PrimeForge.Native build" -ForegroundColor Cyan
Write-Host "  VS  : $vs_root"
Write-Host "  src : $src_dir"
Write-Host "  out : $build_dir"
Write-Host ""

# Configure
Write-Host "Configuring..." -ForegroundColor Yellow
cmd /c "`"$vsdev`" -arch=x64 -no_logo && `"$cmake`" -S `"$src_dir`" -B `"$build_dir`" -G Ninja -DCMAKE_BUILD_TYPE=Release -DCMAKE_MAKE_PROGRAM=`"$ninja`""
if ($LASTEXITCODE -ne 0) { throw "CMake configure failed (exit $LASTEXITCODE)" }

# Build
Write-Host ""
Write-Host "Building..." -ForegroundColor Yellow
cmd /c "`"$vsdev`" -arch=x64 -no_logo && `"$cmake`" --build `"$build_dir`""
if ($LASTEXITCODE -ne 0) { throw "CMake build failed (exit $LASTEXITCODE)" }

# Copy DLL to Console output directories
$dll = "$build_dir\PrimeForge.Native.dll"
if (-not (Test-Path $dll)) { throw "DLL not found at $dll -- check build output above" }

$targets = @(
    "$src_dir\..\PrimeForge.Console\bin\Release\net10.0",
    "$src_dir\..\PrimeForge.Console\bin\Debug\net10.0"
)
foreach ($t in $targets) {
    if (Test-Path $t) {
        Copy-Item $dll $t -Force
        Write-Host "  Copied -> $t" -ForegroundColor Green
    }
}

$kb = [int]((Get-Item $dll).Length / 1024)
Write-Host ""
Write-Host "Done! PrimeForge.Native.dll ($kb KB)" -ForegroundColor Green
Write-Host ""
Write-Host "To benchmark, run from the PrimeForge root:" -ForegroundColor Cyan
Write-Host "  dotnet run --project PrimeForge.Console -c Release -- nbench"
Write-Host "  dotnet run --project PrimeForge.Console -c Release -- nbench --max 10000000000"

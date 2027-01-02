param(
  [Parameter(Mandatory = $true)]
  [string]$AndroidPlayerPath
)

$ErrorActionPreference = "Stop"
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..\..\..")).Path
$ndkPath = Join-Path $AndroidPlayerPath "NDK"
$toolchainFile = Join-Path $ndkPath "build\cmake\android.toolchain.cmake"
$ninjaPath = Get-ChildItem (Join-Path $AndroidPlayerPath "SDK\cmake") -Recurse -Filter "ninja.exe" |
  Select-Object -First 1 -ExpandProperty FullName
$fetchContentPath = Join-Path $env:TEMP "whisper-unity-fetch"
$pluginRoot = Join-Path $projectRoot "Assets\Plugins\Android"

if (-not (Test-Path $toolchainFile)) {
  throw "No se encontró el toolchain del NDK: $toolchainFile"
}
if (-not $ninjaPath) {
  throw "No se encontró ninja.exe dentro de $AndroidPlayerPath\SDK\cmake."
}

$cmakePath = Join-Path (Split-Path $ninjaPath) "cmake.exe"
if (-not (Test-Path $cmakePath)) {
  throw "No se encontró CMake y Ninja dentro de $AndroidPlayerPath\SDK\cmake."
}

foreach ($abi in @("arm64-v8a", "armeabi-v7a")) {
  $buildPath = Join-Path $env:TEMP "whisper-unity-ninja-$abi"
  & $cmakePath `
    -S $PSScriptRoot `
    -B $buildPath `
    -G Ninja `
    -DCMAKE_MAKE_PROGRAM="$ninjaPath" `
    -DCMAKE_TOOLCHAIN_FILE="$toolchainFile" `
    -DFETCHCONTENT_BASE_DIR="$fetchContentPath" `
    -DANDROID_ABI="$abi" `
    -DANDROID_PLATFORM=android-26 `
    -DANDROID_STL=c++_shared `
    -DCMAKE_BUILD_TYPE=Release

  if ($LASTEXITCODE -ne 0) {
    throw "Falló la configuración de CMake para $abi."
  }

  & $cmakePath --build $buildPath --config Release --target whisper_unity --parallel
  if ($LASTEXITCODE -ne 0) {
    throw "Falló la compilación del plugin Whisper para $abi."
  }

  $library = Get-ChildItem $buildPath -Recurse -Filter "libwhisper_unity.so" |
    Select-Object -First 1
  if ($null -eq $library) {
    throw "CMake terminó, pero no se encontró libwhisper_unity.so para $abi."
  }

  $destination = Join-Path (Join-Path $pluginRoot $abi) "libwhisper_unity.so"
  New-Item -ItemType Directory -Force -Path (Split-Path $destination) | Out-Null
  Copy-Item $library.FullName $destination -Force

  $stlAbiPath = if ($abi -eq "arm64-v8a") { "aarch64-linux-android" } else { "arm-linux-androideabi" }
  $cppRuntimePath = Join-Path $ndkPath "toolchains\llvm\prebuilt\windows-x86_64\sysroot\usr\lib\$stlAbiPath\libc++_shared.so"
  if (-not (Test-Path $cppRuntimePath)) {
    throw "No se encontró libc++_shared.so para ${abi}: $cppRuntimePath"
  }
  Copy-Item $cppRuntimePath (Join-Path (Split-Path $destination) "libc++_shared.so") -Force
  Write-Host "Plugin $abi copiado en $destination"
}

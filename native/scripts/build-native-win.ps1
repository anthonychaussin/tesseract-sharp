param(
    [string]$OutDir = "$(Join-Path $PSScriptRoot '..\artifacts\win-x64')",
    [string]$TesseractRef = $env:TESSERACT_REF,
    [string]$LeptonicaVersion = $env:LEPTONICA_VERSION,
    [string]$TesseractRepo = $env:TESSERACT_REPO
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($TesseractRef)) { $TesseractRef = '5.5.5' }
if ([string]::IsNullOrWhiteSpace($LeptonicaVersion)) { $LeptonicaVersion = '1.87.0' }
if ([string]::IsNullOrWhiteSpace($TesseractRepo)) { $TesseractRepo = 'https://github.com/tesseract-ocr/tesseract' }

function Write-Step
{
    param([string]$Message)
    Write-Host ("[{0:yyyy-MM-dd HH:mm:ss}] {1}" -f (Get-Date), $Message)
}

function Resolve-TesseractRef
{
    param(
        [Parameter(Mandatory = $true)][string]$Repo,
        [Parameter(Mandatory = $true)][string]$RequestedRef
    )

    & git ls-remote --exit-code --heads --tags $Repo $RequestedRef *> $null
    if ($LASTEXITCODE -eq 0)
    {
        return $RequestedRef
    }

    $prefixed = "v$RequestedRef"
    & git ls-remote --exit-code --heads --tags $Repo $prefixed *> $null
    if ($LASTEXITCODE -eq 0)
    {
        return $prefixed
    }

    return "main"
}

function Assert-LastExitCode
{
    param([string]$Step)
    if ($LASTEXITCODE -ne 0)
    {
        throw "$Step failed with exit code $LASTEXITCODE"
    }
}

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$OutDirFull = [System.IO.Path]::GetFullPath($OutDir)
$rid = Split-Path $OutDirFull -Leaf
if ([string]::IsNullOrWhiteSpace($rid)) { $rid = 'win-x64' }

$triplet = if ($rid -match 'arm64') { 'arm64-windows' } else { 'x64-windows' }

$buildRoot = Join-Path $repoRoot "native\_build\$rid"
$srcDir = Join-Path $buildRoot 'src'
$installDir = Join-Path $buildRoot 'install'
$vcpkgRoot = Join-Path $buildRoot 'vcpkg'

New-Item -ItemType Directory -Force -Path $srcDir, $installDir, $OutDirFull | Out-Null
$OutDir = $OutDirFull

if (-not (Test-Path $vcpkgRoot))
{
    Write-Step "Cloning vcpkg"
    git clone https://github.com/microsoft/vcpkg $vcpkgRoot
}

Write-Step "Bootstrapping vcpkg"
& "$vcpkgRoot\bootstrap-vcpkg.bat"
Assert-LastExitCode "vcpkg bootstrap"

$deps = @('zlib', 'libpng', 'libjpeg-turbo', 'tiff', 'giflib', 'libwebp', 'openjpeg', 'leptonica')
Write-Step "Installing vcpkg dependencies ($triplet): $($deps -join ', ')"
$env:VCPKG_BUILD_TYPE = 'release'
& "$vcpkgRoot\vcpkg.exe" install @deps --triplet $triplet --clean-after-build
Assert-LastExitCode "vcpkg install"

$toolchain = Join-Path $vcpkgRoot 'scripts\buildsystems\vcpkg.cmake'
$vcpkgInstall = Join-Path $vcpkgRoot "installed\$triplet"
$vcpkgBin = Join-Path $vcpkgInstall 'bin'

Set-Location $srcDir

$tessArchive = "tesseract-$TesseractRef.tar.gz"
$resolvedTesseractRef = Resolve-TesseractRef -Repo $TesseractRepo -RequestedRef $TesseractRef
Write-Step "Using Tesseract ref: $resolvedTesseractRef (requested: $TesseractRef)"

Remove-Item -Recurse -Force -ErrorAction SilentlyContinue "tesseract"

if (-not (Test-Path "tesseract"))
{
    Write-Step "Cloning Tesseract repo at ref $resolvedTesseractRef"
    git clone --depth 1 --branch $resolvedTesseractRef $TesseractRepo tesseract
}
else
{
    Write-Step "Updating existing Tesseract repo to ref $resolvedTesseractRef"
    git -C tesseract remote set-url origin $TesseractRepo
    git -C tesseract fetch --depth 1 origin $resolvedTesseractRef
    git -C tesseract checkout -f $resolvedTesseractRef
}

if ($triplet -eq 'arm64-windows' -and $resolvedTesseractRef -eq '5.5.5')
{
    # Backport of tesseract-ocr/tesseract#4805 (released in 5.5.6). MSVC for
    # ARM64 defines __ARM_ARCH_ISA_A64 but the NEON sources are not built, so
    # linking fails with 8 unresolved externals. Drop this when upgrading.
    Write-Step "Applying upstream fix for Windows ARM64 linking (tesseract#4805)"
    $simdDetect = Join-Path $srcDir 'tesseract\src\arch\simddetect.cpp'
    $guard = '#if defined(FAST_FLOAT) && defined(__ARM_ARCH_ISA_A64)'
    $source = [System.IO.File]::ReadAllText($simdDetect)
    $pattern = [regex]::Escape($guard) + '(?=\r?\n)'
    if ([regex]::Matches($source, $pattern).Count -ne 2)
    {
        throw "Cannot apply tesseract#4805: expected 2 NEON guards in $simdDetect"
    }
    $source = [regex]::Replace($source, $pattern, "$guard && (defined(HAVE_NEON) || defined(__aarch64__))")
    [System.IO.File]::WriteAllText($simdDetect, $source)
}

$tessBuild = Join-Path $buildRoot 'tesseract'

$cmakeArch = if ($triplet -eq 'arm64-windows') { 'ARM64' } else { 'x64' }
$tessCmakeArgs = @(
    '-S', 'tesseract',
    '-B', $tessBuild,
    '-A', $cmakeArch,
    '-DCMAKE_BUILD_TYPE=Release',
    "-DCMAKE_TOOLCHAIN_FILE=$toolchain",
    "-DCMAKE_INSTALL_PREFIX=$installDir",
    "-DCMAKE_PREFIX_PATH=$installDir;$vcpkgInstall",
    '-DBUILD_TRAINING_TOOLS=OFF',
    '-DBUILD_TRAINING=OFF',
    '-DSW_BUILD=OFF',
    '-DGRAPHICS_DISABLED=ON',
    '-DBUILD_TESTS=OFF',
    '-DBUILD_SHARED_LIBS=ON'
)
& cmake @tessCmakeArgs
Assert-LastExitCode "Configure Tesseract"

Write-Step "Building/installing Tesseract"
& cmake --build $tessBuild --config Release --target install -- /m
Assert-LastExitCode "Build/install Tesseract"

Write-Step "Collecting built DLLs"
$dlls = Get-ChildItem -Path "$installDir\bin\*.dll" -ErrorAction SilentlyContinue
$vcpkgDlls = Get-ChildItem -Path "$vcpkgBin\*.dll" -ErrorAction SilentlyContinue
if (-not $dlls -and -not $vcpkgDlls)
{
    throw "No DLLs found in $installDir\bin or $vcpkgBin. Native build likely failed earlier."
}
$dlls | Copy-Item -Destination $OutDir -Force
$vcpkgDlls | Copy-Item -Destination $OutDir -Force





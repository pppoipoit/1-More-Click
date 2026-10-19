Write-Host "=== STEP 1: Clean build artifacts ==="
# Clean obj, bin, net48 directories
$dirsToClean = @(
    "E:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\obj",
    "E:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\bin",
    "E:\Project\1 More Click\1 More Click v0.5\src\OneMoreClick.Core\obj",
    "E:\Project\1 More Click\1 More Click v0.5\src\OneMoreClick.Core\bin"
)
foreach ($dir in $dirsToClean) {
    if (Test-Path $dir) {
        Remove-Item -Recurse -Force $dir
        Write-Host "  Removed: $dir"
    } else {
        Write-Host "  Not found (skip): $dir"
    }
}

Write-Host ""
Write-Host "=== STEP 2: Build project (Debug) ==="
$msbuild = "C:\Program Files (x86)\Microsoft Visual Studio\18\BuildTools\MSBuild\Current\Bin\MSBuild.exe"
if (-not (Test-Path $msbuild)) {
    Write-Host "MSBuild not found at: $msbuild"
    Write-Host "Trying to find via vswhere..."
    $vswhere = "C:\Program Files (x86)\Microsoft Visual Studio\Installer\vswhere.exe"
    if (Test-Path $vswhere) {
        $vsPath = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -property installationPath 2>&1
        if ($vsPath) {
            $msbuild = Join-Path $vsPath "MSBuild\Current\Bin\MSBuild.exe"
            Write-Host "Found MSBuild via vswhere: $msbuild"
        }
    }
}

if (Test-Path $msbuild) {
    Write-Host "Using MSBuild: $msbuild"
    & $msbuild "E:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\1MoreClick.App.csproj" /p:Configuration=Debug /m 2>&1
    Write-Host "Build exit code: $LASTEXITCODE"
} else {
    Write-Host "MSBuild not found!"
}

Write-Host "=== Done ==="
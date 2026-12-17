param(
    [string]$SourceDir = "src\1MoreClick.App\bin\Release\net48\net48",
    [string]$Dest1 = "Portable",
    [string]$Dest2 = "OUTPUT_READY\Portable"
)
$ErrorActionPreference = "Stop"
$scriptDir = Split-Path -Parent $PSCommandPath
$repoRoot = Split-Path -Parent $scriptDir
$source = Join-Path $repoRoot $SourceDir
$d1 = Join-Path $repoRoot $Dest1
$d2 = Join-Path $repoRoot $Dest2
$versionJson = Join-Path $repoRoot "version.json"

Write-Host "Deploy parity check"
Write-Host "  Source (bin/Release output): $source"
Write-Host "  Destination 1: $d1"
Write-Host "  Destination 2: $d2"

if (-not (Test-Path -LiteralPath $source)) { Write-Error "Source directory not found: $source"; exit 1 }
if (-not (Test-Path -LiteralPath $d1)) { Write-Error "Destination 1 not found: $d1"; exit 1 }
if (-not (Test-Path -LiteralPath $d2)) { Write-Error "Destination 2 not found: $d2"; exit 1 }

# Build the expected deployed file set from the build output (enumerate, no hardcoded whitelist):
# every *.dll, *.exe, *.exe.config in the Release output dir, plus version.json at repo root.
$expected = New-Object System.Collections.Generic.List[object]
Get-ChildItem -LiteralPath $source -File | Where-Object { $_.Extension -in @(".dll",".exe",".config") } | ForEach-Object {
    $expected.Add([pscustomobject]@{ Name = $_.Name; Source = $_.FullName })
}
if (Test-Path -LiteralPath $versionJson) {
    $expected.Add([pscustomobject]@{ Name = "version.json"; Source = $versionJson })
}

# t2_map csv files: expected next to the exe at BOTH destinations (Portable\env\t2_map\ and OUTPUT_READY\Portable\env\t2_map\).
# T1: t2_map source of truth relocated to src\1MoreClick.App\Data\t2_map\;
# destination layout (Portable\env\t2_map\ and OUTPUT_READY\Portable\env\t2_map\) unchanged.
$t2MapSourceDir = Join-Path $repoRoot "src\\1MoreClick.App\\Data\\t2_map"
if (Test-Path -LiteralPath $t2MapSourceDir) {
    Get-ChildItem -LiteralPath $t2MapSourceDir -File -Filter "*.csv" | ForEach-Object {
        $expected.Add([pscustomobject]@{ Name = "env\\t2_map\\" + $_.Name; Source = $_.FullName })
    }
} else {
    Write-Host "[WARN] t2_map source directory not found: $t2MapSourceDir" -ForegroundColor Yellow
}

# Silent-switch library data files: expected next to the exe at BOTH destinations (Portable\\ and OUTPUT_READY\\Portable\).
$dataDir = Join-Path $repoRoot "src\\1MoreClick.App\\Data"
$flatDbNames = @("SilentSwitchDB.json","LocalLearned.json","ChocolateySwitchDB.json")
if (Test-Path -LiteralPath $dataDir) {
    Get-ChildItem -LiteralPath $dataDir -File -Filter "*.json" | ForEach-Object {
        $expected.Add([pscustomobject]@{ Name = "Data\" + $_.Name; Source = $_.FullName })
    }
} else {
    Write-Host "[WARN] Data directory not found: $dataDir" -ForegroundColor Yellow
}

$errors = New-Object System.Collections.Generic.List[string]
$checked = 0

function Check-File([object]$item, [string]$destDir) {
    $dest = Join-Path -Path $destDir -ChildPath $item.Name
    $script:checked++
    if (-not (Test-Path -LiteralPath $dest)) {
        $script:errors.Add("MISSING in $destDir : $($item.Name)")
        return
    }
    $srcHash = (Get-FileHash -LiteralPath $item.Source -Algorithm SHA256).Hash
    $dstHash = (Get-FileHash -LiteralPath $dest -Algorithm SHA256).Hash
    if ($srcHash -ne $dstHash) {
        $script:errors.Add("HASH MISMATCH in $destDir : $($item.Name)  source=$srcHash  deployed=$dstHash")
    }
}

$itemCount = $expected.Count
foreach ($item in $expected) {
    Check-File $item $d1
    Check-File $item $d2
}

# --- Regression guard: no flat switch-DB JSON at either Portable root ---------------------------
# Any flat copy (Portable\<json> or OUTPUT_READY\Portable\<json>) is a redeployment of the old
# buggy location and must fail the gate. The 3 JSONs belong under Data\ only.
$flatDbGuardErrors = New-Object System.Collections.Generic.List[string]
foreach ($destDir in @($d1, $d2)) {
    foreach ($name in $flatDbNames) {
        $flatPath = Join-Path -Path $destDir -ChildPath $name
        if (Test-Path -LiteralPath $flatPath) {
            $flatDbGuardErrors.Add('FLAT COPY FORBIDDEN in ' + $destDir + ' : ' + $name + '  (expected under Data\, not at the Portable root)')
        }
    }
}
if ($flatDbGuardErrors.Count -gt 0) {
    $script:errors.AddRange($flatDbGuardErrors)
}

Write-Host "Checked $itemCount expected deployed file(s) x 2 destinations = $checked checks."
if ($errors.Count -gt 0) {
    Write-Host "Deploy parity FAILED with $($errors.Count) error(s):" -ForegroundColor Red
    foreach ($e in $errors) { Write-Host "  - $e" -ForegroundColor Red }
    exit 1
}
Write-Host "Deploy parity PASSED: all expected deployed files match bin/Release in both destinations." -ForegroundColor Green
exit 0

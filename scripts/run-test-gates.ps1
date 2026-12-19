# ============================================================================
# scripts/run-test-gates.ps1 - 1MoreClick test gate (L-close)
# VERIFIES and RUNS only - does NOT build. Builds remain an explicit prior step.
# ============================================================================
param(
    [string]$LogFile = ""
)
$ErrorActionPreference = "Stop"

# V1. Resolve repo root from $PSScriptRoot\.. (matches check-*.ps1 convention)
$scriptDir = Split-Path -Parent $PSCommandPath
$repoRoot  = Split-Path -Parent $scriptDir

$timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
if ([string]::IsNullOrWhiteSpace($LogFile)) {
    $LogFile = Join-Path $env:TEMP ("1MoreClick_test-gates_" + $timestamp + ".log")
}

$reasons = New-Object System.Collections.Generic.List[string]
$logLines = New-Object System.Collections.Generic.List[string]
$suiteResults = New-Object System.Collections.Generic.List[object]

function Write-Tee {
    param([string]$Message = "")
    Write-Host $Message
    $script:logLines.Add($Message)
}

function Save-Log {
    $out = $script:logLines -join "`r`n"
    [System.IO.File]::WriteAllText($script:LogFile, $out)
    Write-Tee ""
    Write-Tee ("Log written to: {0}" -f $script:LogFile)
}

# ============================================================================
# V2. Core.dll hash agreement - identical SHA256 at all five locations
# ============================================================================
Write-Tee ""
Write-Tee "V2. Core.dll hash agreement"
$coreLocations = @(
    @{ Label = "tests\unit\bin\Release\net48"; Path = Join-Path $repoRoot "tests\unit\bin\Release\net48\OneMoreClick.Core.dll" }
    @{ Label = "Core bin\Release\net48";        Path = Join-Path $repoRoot "src\OneMoreClick.Core\bin\Release\net48\OneMoreClick.Core.dll" }
    @{ Label = "App bin\Release\net48\net48";   Path = Join-Path $repoRoot "src\1MoreClick.App\bin\Release\net48\net48\OneMoreClick.Core.dll" }
    @{ Label = "Portable";                      Path = Join-Path $repoRoot "Portable\OneMoreClick.Core.dll" }
    @{ Label = "OUTPUT_READY\Portable";         Path = Join-Path $repoRoot "OUTPUT_READY\Portable\OneMoreClick.Core.dll" }
)

Write-Tee ("{0} | {1} | {2} | {3}" -f ("Path").PadRight(44), ("SHA256").PadRight(64), ("Bytes").PadRight(8), "LastWriteTime")
$coreHashes = New-Object System.Collections.Generic.List[string]
$v2Ok = $true
foreach ($loc in $coreLocations) {
    if (-not (Test-Path -LiteralPath $loc.Path)) {
        Write-Tee ("{0} | MISSING" -f $loc.Path)
        $reasons.Add("V2: OneMoreClick.Core.dll missing at " + $loc.Path)
        $v2Ok = $false
        continue
    }
    $item = Get-Item -LiteralPath $loc.Path
    $hash = (Get-FileHash -LiteralPath $loc.Path -Algorithm SHA256).Hash
    $coreHashes.Add($hash)
    Write-Tee ("{0} | {1} | {2} | {3}" -f $loc.Path, $hash, $item.Length, $item.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"))
}
if ($coreHashes.Count -gt 0) {
    $firstHash = $coreHashes[0]
    foreach ($h in $coreHashes) { if ($h -ne $firstHash) { $v2Ok = $false } }
    if ($v2Ok) { Write-Tee "V2: PASS - all Core.dll hashes identical" }
    else       { $reasons.Add("V2: OneMoreClick.Core.dll hash disagreement across locations"); Write-Tee "V2: FAIL - Core.dll hash disagreement" }
} else {
    $v2Ok = $false
    $reasons.Add("V2: no OneMoreClick.Core.dll found at any location")
    Write-Tee "V2: FAIL - no OneMoreClick.Core.dll found at any location"
}

# ============================================================================
# V3. Stale-EXE guard - no test EXE older than the newest relevant .cs source
# ============================================================================
Write-Tee ""
Write-Tee "V3. Stale-EXE guard"
$exeDir   = Join-Path $repoRoot "tests\unit\bin\Release\net48"
$testExes = @("SwitchResolverTests.exe", "ColumnLayoutTests.exe", "InstallerSafetyTests.exe", "LayoutStoreTests.exe", "D2LearnLoopTests.exe", "SwitchDbManagerTests.exe")
$sourceRoots = @(
    Join-Path $repoRoot "tests\unit"
    Join-Path $repoRoot "src\OneMoreClick.Core"
)
$newestCs = [DateTime]::MinValue
$newestCsFile = $null
foreach ($root in $sourceRoots) {
    if (-not (Test-Path -LiteralPath $root)) { continue }
    Get-ChildItem -LiteralPath $root -Recurse -File -Filter *.cs | Where-Object {
        ($_.FullName -notlike '*\obj\*') -and ($_.FullName -notlike '*\bin\*')
    } | ForEach-Object {
        if ($_.LastWriteTime -gt $newestCs) { $newestCs = $_.LastWriteTime; $newestCsFile = $_.FullName }
    }
}
Write-Tee ("Newest .cs under tests\unit + src\OneMoreClick.Core (excluding \obj\ and \bin\): {0}  ({1})" -f $newestCs.ToString("yyyy-MM-dd HH:mm:ss"), $newestCsFile)
$v3Ok = $true
foreach ($exeName in $testExes) {
    $exePath = Join-Path $exeDir $exeName
    if (-not (Test-Path -LiteralPath $exePath)) {
        Write-Tee ("{0} | MISSING" -f $exePath)
        $reasons.Add("V3: test EXE missing: " + $exeName)
        $v3Ok = $false
        continue
    }
    $exeItem = Get-Item -LiteralPath $exePath
    $stale = $exeItem.LastWriteTime -lt $newestCs
    if ($stale) {
        Write-Tee ("{0} | STALE - LastWriteTime older than source {1}" -f $exeName, $newestCsFile)
        $reasons.Add("V3: stale EXE " + $exeName + " (older than source " + $newestCsFile + ")")
        $v3Ok = $false
    } else {
        Write-Tee ("{0} | OK" -f $exeName)
    }
}
if ($v3Ok) { Write-Tee "V3: PASS - no stale test EXEs" }


# ============================================================================
# V4. Run all 6 net48 test suites directly (no dotnet, no Start-Sleep polling)
# ============================================================================
Write-Tee ""
Write-Tee "V4. Run all 6 net48 test suites directly"
$v4Ok = $true
foreach ($exeName in $testExes) {
    $suiteName = [System.IO.Path]::GetFileNameWithoutExtension($exeName)
    $exePath   = Join-Path $exeDir $exeName
    $tmpOut    = Join-Path $env:TEMP ("gate_stdout_" + $suiteName + "_" + $timestamp + ".txt")
    $tmpErr    = Join-Path $env:TEMP ("gate_stderr_" + $suiteName + "_" + $timestamp + ".txt")

    Write-Tee ("--- running {0} ---" -f $exeName)
    $exitCode = -1
    $stdout = ""
    $stderr = ""
    try {
        $p = Start-Process -FilePath $exePath -NoNewWindow -Wait -PassThru -RedirectStandardOutput $tmpOut -RedirectStandardError $tmpErr
        $exitCode = $p.ExitCode
    } catch {
        $stderr = $_.Exception.Message
    }
    if (Test-Path -LiteralPath $tmpOut) { $stdout = Get-Content -LiteralPath $tmpOut -Raw -ErrorAction SilentlyContinue }
    if (Test-Path -LiteralPath $tmpErr) { $stderr = Get-Content -LiteralPath $tmpErr -Raw -ErrorAction SilentlyContinue }
    Remove-Item -LiteralPath $tmpOut -Force -ErrorAction SilentlyContinue | Out-Null
    Remove-Item -LiteralPath $tmpErr -Force -ErrorAction SilentlyContinue | Out-Null

    # Detect [PASS]/[FAIL] counts from stdout
    $passCount = 0; $failCount = 0
    foreach ($line in ($stdout -split "`n")) {
        if ($line -match '^\[PASS\]')  { $passCount++ }
        elseif ($line -match '^\[FAIL\]') { $failCount++ }
    }
    $countText = if ($passCount -gt 0 -or $failCount -gt 0) { "PASS={0} FAIL={1}" -f $passCount, $failCount } else { "(no [PASS]/[FAIL] lines detected)" }

    # D2LearnLoopTests per-class summaries
    $d2ClassText = ""
    if ($suiteName -eq "D2LearnLoopTests") {
        foreach ($c in @("SwitchHashCacheTests", "PureBinaryFamilyDetectorTests", "LearnedDbWriterTests", "D2LookupOrderTests")) {
            $m = $stdout | Select-String -Pattern ([regex]::Escape($c) + ": (ALL PASS|(\d+) FAILURES)")
            if ($m) { $d2ClassText += " " + $c + "=" + $m.Matches[0].Groups[1].Value }
        }
    }

    $suiteOK = ($exitCode -eq 0)
    if (-not $suiteOK) {
        $v4Ok = $false
        $reasons.Add("V4: " + $suiteName + " exit code " + $exitCode)
    }
    $suiteResults.Add([pscustomobject]@{ Suite = $suiteName; ExitCode = $exitCode; OK = $suiteOK; Counts = $countText; D2 = $d2ClassText; Stdout = $stdout; Stderr = $stderr })

    Write-Tee ("{0} | ExitCode={1} | {2}{3}" -f $suiteName, $exitCode, $countText, $d2ClassText)
    if ($stderr -and [string]::IsNullOrWhiteSpace($stderr) -eq $false) {
        $stderrLines = ($stderr -split "`n") | Select-Object -First 3
        foreach ($l in $stderrLines) { Write-Tee ("    stderr: " + $l) }
    }
}

# ============================================================================
# V4 summary table
# ============================================================================
Write-Tee ""
Write-Tee "V4 summary table - Suite | ExitCode | Counts"
Write-Tee ("{0} | {1} | {2}" -f "Suite".PadRight(24), "ExitCode".PadRight(8), "Counts")
foreach ($r in $suiteResults) {
    Write-Tee ("{0} | {1} | {2}{3}" -f $r.Suite.PadRight(24), $r.ExitCode.ToString().PadRight(8), $r.Counts, $r.D2)
}


# ============================================================================
# V5. Verdict
# ============================================================================
Write-Tee ""
if (($reasons.Count -eq 0) -and $v2Ok -and $v3Ok -and $v4Ok) {
    Write-Tee "TEST GATES: PASSED"
    $exit = 0
} else {
    Write-Tee ("TEST GATES: FAILED (" + ($reasons -join "; ") + ")")
    $exit = 1
}
Save-Log
exit $exit


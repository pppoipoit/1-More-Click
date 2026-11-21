# Build family-union x86 api-ms-win-core-* forwarder DLLs using link.exe
# Reads pre-made dump files from forwarder_build\
$ErrorActionPreference = "Continue"
$linkExe = "C:\Program Files\Microsoft Visual Studio\18\Enterprise\VC\Tools\MSVC\14.44.35207\bin\Hostx86\x86\link.exe"
$dumpbinExe = "C:\Program Files\Microsoft Visual Studio\18\Enterprise\VC\Tools\MSVC\14.44.35207\bin\Hostx86\x86\dumpbin.exe"
$downlevelDir = "C:\Windows\SysWOW64\downlevel"
$repoRoot = Split-Path -Parent (Split-Path -Parent $PSCommandPath)
$portableDir = Join-Path $repoRoot "Portable"
$outputReadyDir = Join-Path $repoRoot "OUTPUT_READY\Portable"
$workDir = Join-Path $repoRoot "forwarder_build"
$oldForwardersDir = Join-Path $repoRoot "_old_forwarders"
if (-not (Test-Path $linkExe)) { Write-Error "link.exe not found: $linkExe"; exit 1 }
if (-not (Test-Path $dumpbinExe)) { Write-Error "dumpbin.exe not found: $dumpbinExe"; exit 1 }
if (-not (Test-Path $downlevelDir)) { Write-Error "downlevel dir not found: $downlevelDir"; exit 1 }
if (-not (Test-Path $oldForwardersDir)) { New-Item -ItemType Directory -Path $oldForwardersDir -Force | Out-Null; Write-Host "Created _old_forwarders\ (empty)" } else { Write-Host "_old_forwarders\ already exists, preserving as-is." }
if (-not (Test-Path $workDir)) { New-Item -ItemType Directory -Path $workDir -Force | Out-Null }
$targetFiles = Get-ChildItem -Path $portableDir -Filter "api-ms-win-core-*.dll" -File | Select-Object -ExpandProperty Name
Write-Host ("Target count from Portable\: {0}" -f $targetFiles.Count)
function Get-FamilyName {
    param([string]$dllName)
    $name = $dllName -replace '\.dll$', ''
    if ($name -match '^api-ms-win-core-(.+)$') { $name = $matches[1] }
    elseif ($name -match '^API-MS-WIN-CORE-(.+)$') { $name = $matches[1] }
    $name = $name -replace '-l\d+-\d+-\d+$', ''
    return $name
}
Write-Host "Parsing dump files..."
$downlevelDlls = Get-ChildItem -Path $downlevelDir -Filter "api-ms-win-core-*.dll" -File
$exportCache = @{}
$dumpFiles = Get-ChildItem -Path $workDir -Filter "dump_*.txt" -File
Write-Host ("Found {0} dump files" -f $dumpFiles.Count)
foreach ($dumpFile in $dumpFiles) {
    $dllName = $dumpFile.Name -replace '^dump_', '' -replace '\.txt$', ''
    $dllNameLower = $dllName.ToLower()
    $exports = New-Object System.Collections.Generic.List[object]
    $content = Get-Content $dumpFile.FullName -ErrorAction SilentlyContinue
    if ($content) {
        foreach ($line in $content) {
            if ($line -match '(\S+)\s*\(forwarded to\s+(\S+)\)') {
                $exports.Add([pscustomobject]@{ Function = $matches[1]; ForwarderTarget = $matches[2] })
            } elseif ($line -match '^\s+\d+\s+[0-9A-Fa-f]+\s+[0-9A-Fa-f]+\s+(\S+)\s*$') {
                $exports.Add([pscustomobject]@{ Function = $matches[1]; ForwarderTarget = $null })
            }
        }
    }
    $exportCache[$dllNameLower] = $exports
    Write-Host ("  {0}: {1} exports" -f $dllName, $exports.Count)
}
Write-Host ""
Write-Host "Building union forwarders..."
$built = @{}
$failed = @()
$skipped = @()
foreach ($targetName in $targetFiles) {
    $family = Get-FamilyName $targetName
    $targetBase = $targetName -replace '\.dll$', ''
    $variants = @()
    foreach ($dll in $downlevelDlls) {
        $dllFamily = Get-FamilyName $dll.Name
        if ($dllFamily -eq $family) { $variants += $dll.Name }
    }
    if ($variants.Count -eq 0) {
        Write-Warning ("  SKIP {0}: no downlevel variants for family '{1}'" -f $targetName, $family)
        $skipped += $targetName
        continue
    }
    $union = New-Object System.Collections.Generic.List[object]
    $seenFunctions = New-Object System.Collections.Generic.HashSet[string]
    foreach ($variant in ($variants | Sort-Object)) {
        $key = $variant.ToLower()
        if ($exportCache.ContainsKey($key)) {
            foreach ($exp in $exportCache[$key]) {
                if (-not $seenFunctions.Contains($exp.Function)) {
                    $seenFunctions.Add($exp.Function) | Out-Null
                    $union.Add($exp)
                }
            }
        }
    }
    $defFile = Join-Path $workDir ($targetBase + ".def")
    $defContent = "LIBRARY " + $targetBase + "`r`nEXPORTS`r`n"
    foreach ($exp in $union) {
        if ($exp.ForwarderTarget) {
            $defContent += "    " + $exp.Function + " = " + $exp.ForwarderTarget + "`r`n"
        } else {
            $defContent += "    " + $exp.Function + "`r`n"
        }
    }
    [System.IO.File]::WriteAllText($defFile, $defContent)
    $outDll = Join-Path $workDir $targetName
    Write-Host ("  BUILD {0} ({1} exports from {2} variants)" -f $targetName, $union.Count, $variants.Count)
    $linkOutput = & $linkExe /dll /noentry /machine:x86 /def:$defFile /out:$outDll 2>&1
    if ($LASTEXITCODE -ne 0) {
        Write-Warning ("  link.exe failed for {0}: {1}" -f $targetName, $linkOutput)
        $failed += $targetName
        continue
    }
    $peCheck = & $dumpbinExe /headers $outDll 2>&1 | Select-String "machine (x86)" -SimpleMatch
    if (-not $peCheck) {
        Write-Warning ("  PE machine check failed for {0}" -f $targetName)
        $failed += $targetName
        continue
    }
    $built[$targetName] = $union.Count
}
Write-Host ""
Write-Host ("=== Copying {0} built DLLs ===" -f $built.Count)
foreach ($name in $built.Keys) {
    $src = Join-Path $workDir $name
    $dstPortable = Join-Path $portableDir $name
    $dstOutputReady = Join-Path $outputReadyDir $name
    Copy-Item -Path $src -Destination $dstPortable -Force
    Write-Host ("  REPLACED: {0}" -f $dstPortable)
    Copy-Item -Path $src -Destination $dstOutputReady -Force
    Write-Host ("  REPLACED: {0}" -f $dstOutputReady)
}
Write-Host ""
Write-Host "=== BUILD SUMMARY ==="
Write-Host ("Built: {0}" -f $built.Count)
Write-Host ("Failed: {0}" -f $failed.Count)
foreach ($f in $failed) { Write-Host ("  FAILED: {0}" -f $f) }
Write-Host ("Skipped: {0}" -f $skipped.Count)
foreach ($s in $skipped) { Write-Host ("  SKIPPED: {0}" -f $s) }
Write-Host ""
Write-Host "Build complete."
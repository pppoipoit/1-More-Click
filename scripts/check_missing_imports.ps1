# Missing-import scan: verify every ucrtbase.dll import is covered by shipped forwarders
$ErrorActionPreference = "Continue"
$dumpbinExe = "C:\Program Files\Microsoft Visual Studio\18\Enterprise\VC\Tools\MSVC\14.44.35207\bin\Hostx86\x86\dumpbin.exe"

# Get all imports from ucrtbase.dll
$imports = @{}
$currentDll = $null
Get-Content 'ucrtbase_imports_full.txt' | ForEach-Object {
    if ($_ -match '^\s*(api-ms-win-core-[^\s]+)\.dll\s*$') { $currentDll = $matches[1]; $imports[$currentDll] = @() }
    elseif ($currentDll -and $_ -match '^\s+\d+\s+(\S+)\s*$') { $imports[$currentDll] += $matches[1] }
}

Write-Host ("ucrtbase imports {0} DLLs" -f $imports.Count)
$totalFuncs = 0; foreach ($v in $imports.Values) { $totalFuncs += $v.Count }
Write-Host ("Total functions: {0}" -f $totalFuncs)

# Get all exports from shipped forwarders
$shipped = @{}
Get-ChildItem 'Portable\api-ms-win-core-*.dll' | ForEach-Object {
    $dllName = $_.BaseName
    $exports = @()
    & $dumpbinExe /exports $_.FullName 2>$null | ForEach-Object {
        if ($_ -match '^\s*\d+\s+[0-9A-Fa-f]+\s+[0-9A-Fa-f]+\s+(\S+)\s+\(forwarded to') { $exports += $matches[1] }
        elseif ($_ -match '^\s*\d+\s+[0-9A-Fa-f]+\s+[0-9A-Fa-f]+\s+(\S+)\s*$') { $exports += $matches[1] }
    }
    $shipped[$dllName] = $exports
}

# Check missing imports
$missing = @()
foreach ($dll in $imports.Keys) {
    foreach ($func in $imports[$dll]) {
        if (-not $shipped.ContainsKey($dll)) {
            $missing += "$dll.$func (no forwarder)"
        } elseif ($shipped[$dll] -notcontains $func) {
            $missing += "$dll.$func (not exported)"
        }
    }
}

Write-Host ("Missing imports count: {0}" -f $missing.Count)
if ($missing.Count -gt 0) { $missing | ForEach-Object { Write-Host "  $_" } } else { Write-Host "NONE - all imports covered!" }
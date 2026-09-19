# B1c/B2 docs + version bookkeeping. ASCII-only script: all Thai text is read from
# scripts/fix_docs/*.md as UTF-8 (PS 5.1 would mangle non-ASCII literals in this file).
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$docs = Join-Path $PSScriptRoot 'fix_docs'

$BOM    = New-Object System.Text.UTF8Encoding($true)
$NOBOM  = New-Object System.Text.UTF8Encoding($false)

function ReadText([string]$p) { return [System.IO.File]::ReadAllText($p) }
function Lines([string]$p) { return (ReadText $p) -split "`r`n" }
function Payload([string]$p) { return (ReadText $p).TrimEnd("`r", "`n") -split "`r`n" }
function WriteLines([string]$p, $arr, $enc) {
    [System.IO.File]::WriteAllText($p, (($arr) -join "`r`n"), $enc)
    Write-Output ("  wrote " + $p + " (" + $arr.Count + " lines)")
}
function FindUniqueIdx($arr, [string]$needle) {
    $hit = @()
    for ($i = 0; $i -lt $arr.Count; $i++) { if ($arr[$i].Contains($needle)) { $hit += $i } }
    if ($hit.Count -ne 1) { throw ("anchor not unique (count=" + $hit.Count + "): " + $needle) }
    return $hit[0]
}

# ---------------- 1) version.json x3 -> 1.6.9 / b89 ----------------
$VERSION = '1.6.9'
$BUILD   = 89
$targets = @(
    (Join-Path $root 'version.json'),
    (Join-Path $root 'Portable\version.json'),
    (Join-Path $root 'OUTPUT_READY\Portable\version.json')
)
Write-Output "== version.json =="
$vj = @(
    '{',
    ('    "version":  "' + $VERSION + '",'),
    ('    "build_number":  ' + $BUILD),
    '}'
)
foreach ($t in $targets) {
    WriteLines $t $vj $NOBOM
    Write-Output ("    " + (ReadText $t).Replace("`r`n", " | "))
}

# ---------------- 2) CHANGELOG.md (UTF-8 + BOM) ----------------
Write-Output "== CHANGELOG.md =="
$clPath = Join-Path $root 'CHANGELOG.md'
$cl = @(Lines $clPath)
if ($cl[0] -notlike '# CHANGELOG*') { throw ("unexpected CHANGELOG header: " + $cl[0]) }
if (($cl -join "`n").Contains('### [1.6.9] (B1c + B2')) { throw 'CHANGELOG already contains the 1.6.9 entry' }
$clNew = @($cl[0..1]) + (Payload (Join-Path $docs 'changelog_entry.md')) + @('') + @($cl[2..($cl.Count - 1)])
WriteLines $clPath $clNew $BOM
Write-Output ("    line3 = " + $clNew[2])

# ---------------- 3) TODO.md (UTF-8 + BOM) ----------------
Write-Output "== TODO.md =="
$tdPath = Join-Path $root 'TODO.md'
$td = @(Lines $tdPath)
if ($td[0] -notlike 'TODO*') { throw ("unexpected TODO header: " + $td[0]) }
if (($td -join "`n").Contains('**FIX B1c + B2')) { throw 'TODO already contains the B1c+B2 entry' }
$tdNew = @($td[0..1]) + (Payload (Join-Path $docs 'todo_entry.md')) + @('', '') + @($td[2..($td.Count - 1)])
WriteLines $tdPath $tdNew $BOM
Write-Output ("    line3 = " + $tdNew[2])

# ---------------- 4) .clinerules/00_project_map.md (UTF-8 no BOM) ----------------
Write-Output "== 00_project_map.md =="
$pmPath = Join-Path $root '.clinerules\00_project_map.md'
$pm = @(Lines $pmPath)
$i1c = FindUniqueIdx $pm '| 1c   | actctr_off (Security & Maintenance Notification)'
$pm[$i1c] = (Payload (Join-Path $docs 'pmap_1c.md'))[0]
$i2 = FindUniqueIdx $pm '| 2    | Windows Update category items'
$pm[$i2] = (Payload (Join-Path $docs 'pmap_2.md'))[0]
WriteLines $pmPath $pm $NOBOM
Write-Output ("    1c row = " + $pm[$i1c])
Write-Output ("    2  row = " + $pm[$i2])

# ---------------- 5) .clinerules/08_notification_toggle_spec.md (UTF-8 no BOM) ----------------
Write-Output "== 08_notification_toggle_spec.md =="
$spPath = Join-Path $root '.clinerules\08_notification_toggle_spec.md'
$sp = @(Lines $spPath)
if (($sp -join "`n").Contains('SUPERSEDED')) { throw 'spec 08 already marked SUPERSEDED' }
$spNew = @($sp[0]) + (Payload (Join-Path $docs 'spec08_note.md')) + @('') + @($sp[1..($sp.Count - 1)])
WriteLines $spPath $spNew $NOBOM
Write-Output ("    line2 = " + $spNew[1])

Write-Output "ALL DOC/VERSION UPDATES DONE"
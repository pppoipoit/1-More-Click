# B1c/B2 docs part 2: .clinerules project map + spec 08 (both UTF-8 WITHOUT BOM).
# ASCII-only script: Thai text comes from scripts/fix_docs/*.md read as UTF-8.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$docs = Join-Path $PSScriptRoot 'fix_docs'
$NOBOM = New-Object System.Text.UTF8Encoding($false)

function ReadLines([string]$p) {
    $text = [System.IO.File]::ReadAllText($p)
    return , ($text -split "`r?`n")
}
function Payload([string]$p) {
    $text = ([System.IO.File]::ReadAllText($p)).TrimEnd("`r", "`n")
    return , ($text -split "`r?`n")
}
function WriteOut([string]$p, $arr) {
    [System.IO.File]::WriteAllText($p, (($arr) -join "`r`n"), $NOBOM)
    Write-Output ("  wrote " + $p + " (" + $arr.Count + " elements)")
}
function FindIdx([string[]]$arr, [string]$needle) {
    $hit = @()
    for ($i = 0; $i -lt $arr.Length; $i++) { if ([string]$arr[$i] -like ('*' + $needle + '*')) { $hit += $i } }
    if ($hit.Count -ne 1) { throw ("anchor not unique (count=" + $hit.Count + "): " + $needle) }
    return $hit[0]
}

# ---------------- 4) .clinerules/00_project_map.md ----------------
Write-Output "== 00_project_map.md =="
$pmPath = Join-Path $root '.clinerules\00_project_map.md'
$pm = ReadLines $pmPath
Write-Output ("  kept-lines = " + $pm.Length + " | head = " + $pm[0])
$i1c = FindIdx $pm '| 1c   | actctr_off (Security & Maintenance Notification)'
if ($pm[$i1c] -like '*HideSCAHealth*') { throw '1c row already updated' }
$pm[$i1c] = (Payload (Join-Path $docs 'pmap_1c.md'))[0]
$i2 = FindIdx $pm '| 2    | Windows Update category items'
if ($pm[$i2] -like '*MicrosoftDefault=null*') { throw '2 row already updated' }
$pm[$i2] = (Payload (Join-Path $docs 'pmap_2.md'))[0]
WriteOut $pmPath $pm
Write-Output ("  1c row -> " + $pm[$i1c])
Write-Output ("  2  row -> " + $pm[$i2])

# ---------------- 5) .clinerules/08_notification_toggle_spec.md ----------------
Write-Output "== 08_notification_toggle_spec.md =="
$spPath = Join-Path $root '.clinerules\08_notification_toggle_spec.md'
$sp = ReadLines $spPath
if (($sp -join "`n") -like '*SUPERSEDED*') { throw 'spec 08 already marked SUPERSEDED' }
$note = Payload (Join-Path $docs 'spec08_note.md')
$tail = @()
if ($sp.Length -gt 1) { $tail = @($sp[1..($sp.Length - 1)]) }
$spNew = @($sp[0]) + $note + @('') + $tail
WriteOut $spPath $spNew
Write-Output ("  line2 -> " + $spNew[1])

Write-Output "DOC PART 2 DONE"
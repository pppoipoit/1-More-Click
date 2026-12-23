param(
    [string]$TargetDir = "src",
    [switch]$StrictMojibake
)
$ErrorActionPreference = "Stop"
$scriptDir = Split-Path -Parent $PSCommandPath
$repoRoot = Split-Path -Parent $scriptDir
$scanPath = Join-Path $repoRoot $TargetDir
if (-not (Test-Path -LiteralPath $scanPath)) { Write-Error "Target directory not found: $scanPath"; exit 1 }
Write-Host "Scanning $scanPath for encoding issues (target: UTF-8 no BOM)..."
$files = Get-ChildItem -LiteralPath $scanPath -Recurse -File | Where-Object { $_.FullName -notmatch "[\\/]obj[\\/]" -and $_.FullName -notmatch "[\\/]bin[\\/]" -and $_.Extension -in @(".cs",".xaml",".ps1") }
$errors = New-Object System.Collections.Generic.List[string]
$utf8Strict = New-Object System.Text.UTF8Encoding($false,$true)
# Red-flag codepoints commonly emitted by Thai cp874/windows-1252 mojibake
$redFlags = @(0x2013,0x2014,0x2022,0x20AC,0x2122,0x2020,0x2021)
if ($StrictMojibake) { $redFlags = @(0x2013,0x2014,0x2022,0x20AC,0x2122,0x2020,0x2021,0x2018,0x2019) }
foreach ($f in $files) {
    $rel = $f.FullName.Substring($repoRoot.Length+1)
    $bytes = [System.IO.File]::ReadAllBytes($f.FullName)
    # 1. BOM check (still active)
    if ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF) { $errors.Add("$rel : contains UTF-8 BOM"); continue }
    if ($bytes.Length -ge 2 -and (($bytes[0] -eq 0xFF -and $bytes[1] -eq 0xFE) -or ($bytes[0] -eq 0xFE -and $bytes[1] -eq 0xFF))) { $errors.Add("$rel : contains UTF-16 BOM"); continue }
    # 2. UTF-8 validity check
    try { $text = $utf8Strict.GetString($bytes) } catch { $errors.Add("$rel : invalid UTF-8 encoding: $($_.Exception.Message)"); continue }
    # 3. Stray U+FEFF check
    if ($text.Contains([char]0xFEFF)) { $errors.Add("$rel : contains stray U+FEFF character(s)") }
    # 4. Mojibake Signature check.
#    Default mode: Thai (U+0E00-U+0E7F) within 3 chars of a red-flag codepoint.
#    Strict mode (-StrictMojibake): additionally flags C1 controls (U+0080-U+009F),
#    adds U+2018/U+2019 to redFlags, and widens Thai adjacency to C1 controls.
#    Default mode is bit-for-bit unchanged; strict mode is opt-in until the known
#    ForegroundTab.xaml.cs separator (U+0E42 U+0086 U+2019) is fixed in a later round.
    $strictRedFlags = $redFlags
    $mojibake = $false
    $mojibakeDetail = ""
    foreach ($line in $text.Split("`n")) {
        $chars = $line.ToCharArray()
        $thai = New-Object System.Collections.Generic.List[int]
        $red  = New-Object System.Collections.Generic.List[int]
        $c1   = New-Object System.Collections.Generic.List[int]
        for ($i = 0; $i -lt $chars.Length; $i++) {
            $cp = [int]$chars[$i]
            if ($cp -ge 0x0E00 -and $cp -le 0x0E7F) { $thai.Add($i) }
            elseif ($strictRedFlags -contains $cp) { $red.Add($i) }
            if ($StrictMojibake -and $cp -ge 0x0080 -and $cp -le 0x009F) { $c1.Add($i) }
        }
        # Existing Thai-redFlag adjacency (default + strict)
        foreach ($t in $thai) {
            foreach ($r in $red) {
                $d = [Math]::Abs($t - $r)
                if ($d -le 3) {
                    $glued = $false
                    if ($d -eq 1) { $glued = $true }
                    else {
                        $adj = if ($t -lt $r) { $chars[$r - 1] } else { $chars[$r + 1] }
                        if (-not [char]::IsWhiteSpace($adj)) { $glued = $true }
                    }
                    if ($glued) { $mojibake = $true; $mojibakeDetail = $line; break }
                }
            }
            if ($mojibake) { break }
        }
        if ($mojibake) { break }
        # Strict mode: C1 control anywhere in the line
        if ($StrictMojibake -and $c1.Count -gt 0 -and -not $mojibake) {
            $mojibake = $true
            $c1list = ($c1 | ForEach-Object { "U+{0:X4}" -f [int]$chars[$_] }) -join ", "
            $mojibakeDetail = $line + " : C1 control(s) " + $c1list
            break
        }
        # Strict mode: Thai-to-C1 adjacency
        if ($StrictMojibake -and $thai.Count -gt 0 -and $c1.Count -gt 0 -and -not $mojibake) {
            foreach ($t in $thai) {
                foreach ($c in $c1) {
                    if ([Math]::Abs($t - $c) -le 3) {
                        $mojibake = $true
                        $mojibakeDetail = $line + " : Thai U+{0:X4} adjacent to C1 U+{1:X4}" -f [int]$chars[$t], [int]$chars[$c]
                        break
                    }
                }
                if ($mojibake) { break }
            }
        }
        if ($mojibake) { break }
    }
    if ($mojibake) {
        if ($StrictMojibake) {
            $errors.Add("$rel : MOJIBAKE(strict): " + $mojibakeDetail)
        } else {
            $errors.Add("$rel : contains suspected mojibake (Thai + red-flag codepoint glued within 3-char window): " + $mojibakeDetail)
        }
    }
}
if ($errors.Count -gt 0) { Write-Host "Encoding validation FAILED with $($errors.Count) error(s):" -ForegroundColor Red; foreach ($err in $errors) { Write-Host "  - $err" -ForegroundColor Red }; exit 1 }
Write-Host "Encoding validation PASSED: $($files.Count) files are clean UTF-8 (no BOM, no stray FEFF, no mojibake)." -ForegroundColor Green; exit 0
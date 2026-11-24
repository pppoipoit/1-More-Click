param(
    [string]$TargetDir = "src"
)

$ErrorActionPreference = "Stop"
$scriptDir = Split-Path -Parent $PSCommandPath
$repoRoot = Split-Path -Parent $scriptDir

$scanPath = Join-Path $repoRoot $TargetDir
if (-not (Test-Path -LiteralPath $scanPath)) {
    Write-Error "Target directory not found: $scanPath"
    exit 1
}

Write-Host "Scanning $scanPath for encoding issues (target: UTF-8 no BOM)..."

$files = Get-ChildItem -LiteralPath $scanPath -Recurse -File | Where-Object {
    $_.FullName -notmatch "[\\/]obj[\\/]" -and 
    $_.FullName -notmatch "[\\/]bin[\\/]" -and
    $_.Extension -in @(".cs", ".xaml")
}

$errors = [System.Collections.Generic.List[string]]::new()
$utf8Strict = [System.Text.UTF8Encoding]::new($false, $true)

$mojibakePattern1 = "$([char]0x0E40)$([char]0x0E18)" # เธ
$mojibakePattern2 = "$([char]0x0E42)$([char]0x2014)" # โ€”
$mojibakePattern3 = "เน€เธ"

foreach ($f in $files) {
    $rel = $f.FullName.Substring($repoRoot.Length + 1)
    $bytes = [System.IO.File]::ReadAllBytes($f.FullName)
    
    # 1. BOM check
    if ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF) {
        $errors.Add("$rel : contains UTF-8 BOM")
        continue
    }
    if ($bytes.Length -ge 2 -and (($bytes[0] -eq 0xFF -and $bytes[1] -eq 0xFE) -or ($bytes[0] -eq 0xFE -and $bytes[1] -eq 0xFF))) {
        $errors.Add("$rel : contains UTF-16 BOM")
        continue
    }
    
    # 2. UTF-8 validity check
    try {
        $text = $utf8Strict.GetString($bytes)
    } catch {
        $errors.Add("$rel : invalid UTF-8 encoding: $($_.Exception.Message)")
        continue
    }
    
    # 3. Stray U+FEFF check
    if ($text.Contains("$([char]0xFEFF)")) {
        $errors.Add("$rel : contains stray U+FEFF character(s)")
    }
    
    # 4. Mojibake pattern check
    if ($text.Contains($mojibakePattern1) -or $text.Contains($mojibakePattern2) -or $text.Contains($mojibakePattern3)) {
        $errors.Add("$rel : contains suspected mojibake string")
    }
}

if ($errors.Count -gt 0) {
    Write-Host "Encoding validation FAILED with $($errors.Count) error(s):" -ForegroundColor Red
    foreach ($err in $errors) {
        Write-Host "  - $err" -ForegroundColor Red
    }
    exit 1
}

Write-Host "Encoding validation PASSED: $($files.Count) files are clean UTF-8 (no BOM, no stray FEFF, no mojibake)." -ForegroundColor Green
exit 0

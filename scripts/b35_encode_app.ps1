# B35: write patched App.xaml.cs back as UTF-16 LE (BOM) + backup original first
$ErrorActionPreference = 'Stop'
$src = "src\1MoreClick.App\App.xaml.cs"
$stamp = Get-Date -Format "yyyyMMdd_HHmm"
Copy-Item $src "backups\App_xaml_cs_$stamp.bak" -Force
Write-Output "backup: backups\App_xaml_cs_$stamp.bak"

$lines = [System.IO.File]::ReadAllLines("scripts\_b35_app_utf8.cs")  # UTF-8 decoded content
[System.IO.File]::WriteAllLines($src, $lines, [System.Text.Encoding]::Unicode)
Write-Output ("App.xaml.cs written: " + $lines.Count + " lines (UTF-16 LE BOM)")

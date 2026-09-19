# Rule 02 - per-file .bak before editing (filename_YYYYMMDD_HHMM.bak).
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$stamp = Get-Date -Format 'yyyyMMdd_HHmm'

$targets = @(
    @{ src = 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs'; tag = 'pre_b1c' },
    @{ src = 'src\1MoreClick.App\Models\RegistryCatalog.cs';          tag = 'pre_b2'  }
)

foreach ($t in $targets) {
    $s = Join-Path $root $t.src
    $name = [System.IO.Path]::GetFileName($s)
    $d = Join-Path $root ('backups\' + $name + '_' + $stamp + '_' + $t.tag + '.bak')
    Copy-Item -LiteralPath $s -Destination $d -Force
    $len = (Get-Item -LiteralPath $d).Length
    Write-Output ("BAK: " + $d + "  (" + $len + " bytes)")
}
$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Models/RegistryCatalog.cs'
$content = Get-Content -Encoding UTF8 $path
$lines = $content -split "`n"
$patterns = 'explorer|show_hidden|show_ext|show_sysfiles|lnk_arrow|ctx_classic|new RegistryEntry|Category.*=.*explorer'
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match $patterns) {
        Write-Host (($i+1).ToString().PadLeft(4) + ': ' + $lines[$i].Trim())
    }
}

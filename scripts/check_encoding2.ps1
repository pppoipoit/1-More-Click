$files = @(
    'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs',
    'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Apply.System.cs',
    'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Handlers.cs',
    'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Core/RegistryHelper.cs',
    'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/1MoreClick.App.csproj',
    'e:/Project/1 More Click/1 More Click v0.5/CHANGELOG.md',
    'e:/Project/1 More Click/1 More Click v0.5/TODO.md'
)

foreach ($f in $files) {
    $bytes = [System.IO.File]::ReadAllBytes($f)
    $bom = $bytes[0..3] -join ','
    $encoding = if ($bytes[0] -eq 0xFF -and $bytes[1] -eq 0xFE) { "UTF-16 LE BOM" }
                elseif ($bytes[0] -eq 0xFE -and $bytes[1] -eq 0xFF) { "UTF-16 BE BOM" }
                elseif ($bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF) { "UTF-8 BOM" }
                else { "No BOM (likely UTF-8)" }
    Write-Host ("$f -> $encoding (first 4 bytes: $bom)")
}

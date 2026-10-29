$content = [IO.File]::ReadAllText('e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
$idx = $content.IndexOf('private void ApplyActctrToggle')
Write-Host "Index: $idx"
if ($idx -ge 0) {
    $snippet = $content.Substring($idx, [Math]::Min(5500, $content.Length - $idx))
    [IO.File]::WriteAllText('e:\Project\1 More Click\1 More Click v0.5\apply_snippet.txt', $snippet, [System.Text.Encoding]::UTF8)
}
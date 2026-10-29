$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
# Find the exact location
$idx = $content.IndexOf('UseAclBypass = IsWuServiceItem(item) || item.RequiresAclBypass || item.Category == "security"')
if ($idx -ge 0) {
    Write-Host "Found at index $idx"
    $snippet = $content.Substring($idx, 150)
    Write-Host $snippet
    Write-Host "---"
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($snippet)
    for ($i = 0; $i -lt $bytes.Length; $i++) {
        Write-Host ("{0:X2} " -f $bytes[$i]) -NoNewline
    }
    Write-Host ""
}
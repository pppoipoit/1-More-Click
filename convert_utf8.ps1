$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', [System.Text.Encoding]::Unicode)
[IO.File]::WriteAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $content, [System.Text.Encoding]::UTF8)
Write-Host "Converted to UTF-8"
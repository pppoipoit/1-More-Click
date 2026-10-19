Write-Host "=== B2 full ==="
$u = [IO.File]::ReadAllText("src\1MoreClick.App\Views\UtilitiesTab.xaml")
$i = 0
foreach($l in ($u -split "`r`n")){ $i++; if($l -match "ScrollViewer|ScrollBar|ItemsControl|UniformGrid|VerticalScroll"){ Write-Host "$i : $($l.Trim())" } }
Write-Host "=== C2 full ==="
$b = [IO.File]::ReadAllText("src\1MoreClick.App\Views\BackgroundCfgTab.xaml")
$i = 0
foreach($l in ($b -split "`r`n")){ $i++; if($l -match "ScrollViewer|ScrollBar"){ Write-Host "$i : $($l.Trim())" } }
Write-Host DONE2

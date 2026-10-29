$f = 'E:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\ForegroundTab.xaml.cs'
$i = 0
foreach($line in [IO.File]::ReadAllLines($f)){
  $i++
  if($line -match 'SourceTree|BreadcrumbText|Header|GetDirectories|GetFileSystemEntries'){
    Write-Host ($i.ToString() + ': ' + $line.Trim())
  }
}
Write-Host "GREP_DONE"

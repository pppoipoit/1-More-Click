Set-Location 'E:\Project\1 More Click\1 More Click v0.5'
$raw = Get-Content 'src\1MoreClick.App\Views\ForegroundTab.xaml' -Raw
try { [xml]$doc = $raw; Write-Host "XML_OK" } catch { Write-Host ("XML_FAIL: " + $_.Exception.Message) }

$names = @('EmptyBrowseBtn','BuilderHeaderButtons','CreatePlistBtn','ExportPlistBtn','ImportPlistBtn',
           'MainCard','EmptyStateCard','BuilderCardContent','BreadcrumbText','SourceTree',
           'SourceFileList','PlistFileList','EmptyStartBtn','BuilderFooterButtons',
           'AddBtn','RemoveBtn','SaveBtn','RabbitRunBtn','SnailTurboBtn',
           'ExportLogBtn','LogScroll','LogText','HintCardText')
foreach($n in $names){
  $c = ([regex]::Matches($raw, [regex]::Escape('x:Name="' + $n + '"'))).Count
  if($c -ne 1){ Write-Host ("NAME_ISSUE: $n = $c") }
}
Write-Host "name check done"

$handlers = @('Browse_Click','CreatePlist_Click','ExportPlist_Click','ImportPlist_Click',
              'Add_Click','Remove_Click','Save_Click','RabbitRun_Click','SnailTurbo_Click',
              'Start_Click','ExportLog_Click','SourceTree_SelectedItemChanged')
foreach($h in $handlers){
  $pat = ('(Click|Changed)="' + $h + '"')
  $c = ([regex]::Matches($raw, $pat)).Count
  if($c -lt 1){ Write-Host ("HANDLER_MISSING: $h") }
}
Write-Host "handler check done"
Write-Host ("lines=" + (Get-Content 'src\1MoreClick.App\Views\ForegroundTab.xaml').Count)
Write-Host ("TH_char_present=" + ($raw.Contains('คำแนะนำ')))
Write-Host "VALIDATE_DONE"

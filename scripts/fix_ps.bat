@echo off
set "SRC=e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs"
set "TMP=e:\temp\fixed.cs"

chcp 65001 >nul

powershell -Command ^
  "$c = [IO.File]::ReadAllText('%SRC%', [Text.Encoding]::Unicode); ^
  $c = $c -replace 'var line = \\$\\\"\\{DateTime\\.Now:yyyy-MM-dd HH:mm:ss\\.fff\\} \\{message\\}\\\"', 'var line = $\"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}\"'; ^
  $c = $c -replace 'DebugActctrLog\\(\\$\\\"GRP3 blob \\{entryId\\} \\(\\{entry\\.Label\\}\\): \\{\\(turnOn \\? \\\\\\\"CHECKED\\\\\\\" : \\\\\\\"UNCHECKED\\\\\\\"\\)\\} ok=\\{okBlob\\} verified=\\{verifiedBlob\\} blobLen=\\{blob\\.Length\\}\\\"\\)', 'DebugActctrLog($\"GRP3 blob {entryId} ({entry.Label}): {(turnOn ? \"CHECKED\" : \"UNCHECKED\")} ok={okBlob} verified={verifiedBlob} blobLen={blob.Length}\")'; ^
  $c = $c -replace 'DebugActctrLog\\(\\$\\\"GRP4 HideSCAHealth: desired=\\{desiredHide\\} ok=\\{okHide\\} verify=\\{verifyHideStr\\} verified=\\{verifiedHide\\}\\\"\\)', 'DebugActctrLog($\"GRP4 HideSCAHealth: desired={desiredHide} ok={okHide} verify={verifyHideStr} verified={verifiedHide}\")'; ^
  $c = $c -replace 'Log\\(\\$\\\">> OK: actctr_off set to \\{\\(turnOn \\? \\\\\\\"ON\\\\\\\" : \\\\\\\"OFF\\\\\\\"\\)\\} \\(all 4 groups verified\\)\\\"\\)', 'Log($\">> OK: actctr_off set to {(turnOn ? \"ON\" : \"OFF\")} (all 4 groups verified)\")'; ^
  $c = $c -replace 'DebugActctrLog\\(\\$\\\"BLOCKED: \\{string\\.Join\\(\\\\\\\"\\\\; \\\\\\\"\\, failures\\)\\}\\\"\\)', 'DebugActctrLog($\"BLOCKED: {string.Join(\\\"; \\\", failures)}\")'; ^
  $c = $c -replace 'DebugActctrLog\\(\\$\\\"Requested state: \\{\\(turnOn \\? \\\"ON/enabled\\\" : \\\"OFF/disabled\\\"\\)\\}\\\"\\);', ''; ^
  [IO.File]::WriteAllText('%TMP%', $c, [Text.Encoding]::Unicode); ^
  Write-Host 'Temp written'"
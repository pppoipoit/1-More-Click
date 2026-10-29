@echo off
setlocal enabledelayedexpansion
set "SRC=e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs"
set "DST=e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs.fixed"

chcp 65001 >nul

powershell -Command ^
  "$bytes = [IO.File]::ReadAllBytes('%SRC%'); ^
  $text = [System.Text.Encoding]::Unicode.GetString($bytes); ^
  $text = $text -replace 'DebugActctrLog\\(\\$\\\"GRP3 blob \\{entryId\\} \\(\\{entry\\.Label\\}\\): \\{\\(turnOn \\? \\\\\\\"CHECKED\\\\\\\" : \\\\\\\"UNCHECKED\\\\\\\"\\)\\} ok=\\{okBlob\\} verified=\\{verifiedBlob\\} blobLen=\\{blob\\.Length\\}\\\"\\)', 'DebugActctrLog($\"GRP3 blob {entryId} ({entry.Label}): {(turnOn ? \"CHECKED\" : \"UNCHECKED\")} ok={okBlob} verified={verifiedBlob} blobLen={blob.Length}\")'; ^
  $text = $text -replace 'DebugActctrLog\\(\\$\\\"GRP4 HideSCAHealth: desired=\\{desiredHide\\} ok=\\{okHide\\} verify=\\{verifyHideStr\\} verified=\\{verifiedHide\\}\\\"\\)', 'DebugActctrLog($\"GRP4 HideSCAHealth: desired={desiredHide} ok={okHide} verify={verifyHideStr} verified={verifiedHide}\")'; ^
  $text = $text -replace 'Log\\(\\$\\\">> OK: actctr_off set to \\{\\(turnOn \\? \\\\\\\"ON\\\\\\\" : \\\\\\\"OFF\\\\\\\"\\)\\} \\(all 4 groups verified\\)\\\"\\)', 'Log($\">> OK: actctr_off set to {(turnOn ? \"ON\" : \"OFF\")} (all 4 groups verified)\")'; ^
  $text = $text -replace 'DebugActctrLog\\(\\$\\\"BLOCKED: \\{string\\.Join\\(\\\\\\\"\\\\; \\\\\\\"\\, failures\\)\\}\\\"\\)', 'DebugActctrLog($\"BLOCKED: {string.Join(\\\"; \\\", failures)}\")'; ^
  $text = $text -replace 'DebugActctrLog\\(\\$\\\"Requested state: \\{\\(turnOn \\? \\\\\\\"ON/enabled\\\\\\\" : \\\\\\\"OFF/disabled\\\\\\\"\\)\\}\\\"\\);', ''; ^
  $text = $text -replace 'var line = \\$\\\"\\{DateTime\\.Now:yyyy-MM-dd HH:mm:ss\\.fff\\} \\{message\\}\\\"', 'var line = $\"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}\"'; ^
  $bytesOut = [System.Text.Encoding]::Unicode.GetBytes($text); ^
  [IO.File]::WriteAllBytes('%DST%', $bytesOut); ^
  Write-Host 'Done'"
$content = Get-Content 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs' -Raw

# Remove the corrupted method body after the first ApplyActctrToggle (lines 751-805)
# Find the first "DebugActctrLog("--- ApplyActctrToggle END ---");" after the method
# Then find the next "private void DebugActctrLog" and remove everything in between

$firstEndIdx = $content.IndexOf('DebugActctrLog("--- ApplyActctrToggle END ---");')
if ($firstEndIdx -ge 0) {
    # Find the closing brace of the first method
    $firstBraceIdx = $content.IndexOf('}', $firstEndIdx)
    if ($firstBraceIdx -ge 0) {
        $afterFirstMethod = $firstBraceIdx + 1
        
        # Find the next "private void DebugActctrLog" 
        $debugLogIdx = $content.IndexOf('private void DebugActctrLog(string message)', $afterFirstMethod)
        if ($debugLogIdx -ge 0) {
            # Remove everything between the first method end and DebugActctrLog
            $content = $content.Substring(0, $afterFirstMethod) + $content.Substring($debugLogIdx)
            Write-Host "Removed corrupted method body after first ApplyActctrToggle"
        }
    }
}

# Now remove the second duplicate ApplyActctrToggle method (with escaped quotes)
$secondMethodStart = $content.IndexOf('private void ApplyActctrToggle(CfgItemVm item, bool turnOn)', $content.IndexOf('private void ApplyActctrToggle(CfgItemVm item, bool turnOn)') + 1)
if ($secondMethodStart -ge 0) {
    $secondEndMarker = 'DebugActctrLog(\"--- ApplyActctrToggle END ---\");'
    $secondEndIdx = $content.IndexOf($secondEndMarker, $secondMethodStart)
    if ($secondEndIdx -ge 0) {
        $secondBraceIdx = $content.IndexOf('}', $secondEndIdx)
        if ($secondBraceIdx -ge 0) {
            $afterSecondMethod = $secondBraceIdx + 1
            # Find the DebugActctrLog method after the second method
            $debugLogIdx2 = $content.IndexOf('private void DebugActctrLog(string message)', $afterSecondMethod)
            if ($debugLogIdx2 -ge 0) {
                $content = $content.Substring(0, $secondMethodStart) + $content.Substring($debugLogIdx2)
                Write-Host "Removed second duplicate ApplyActctrToggle method"
            }
        }
    }
}

# Write back
[IO.File]::WriteAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $content, [System.Text.Encoding]::UTF8)
Write-Host "Cleanup completed"
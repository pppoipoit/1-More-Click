$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')

# Find key markers
$loadActctr1 = $content.IndexOf('private void LoadActctrState')
$loadActctr2 = $content.IndexOf('private void LoadActctrState', $loadActctr1 + 1)
$capture1 = $content.IndexOf('private List<ReviveItemSpec> CaptureReviveSpecs')
$capture2 = $content.IndexOf('private List<ReviveItemSpec> CaptureReviveSpecs', $capture1 + 1)

Write-Host "First LoadActctrState: $loadActctr1"
Write-Host "Second LoadActctrState: $loadActctr2"
Write-Host "First CaptureReviveSpecs: $capture1"
Write-Host "Second CaptureReviveSpecs: $capture2"

# Find end of second CaptureReviveSpecs (start of unique methods)
# Look for AttemptReviveAsync which is a unique method after second CaptureReviveSpecs
$attemptRevive = $content.IndexOf('private Task<(bool ok, string error)> AttemptReviveAsync')
Write-Host "AttemptReviveAsync: $attemptRevive"

# The duplicate section is from second LoadActctrState to just before AttemptReviveAsync
# But we want to keep the first CaptureReviveSpecs and the unique methods
# So we remove from second LoadActctrState to second CaptureReviveSpecs end
# Actually, the second CaptureReviveSpecs ends just before AttemptReviveAsync

if ($loadActctr2 -gt 0 -and $capture2 -gt 0 -and $attemptRevive -gt $capture2) {
    # Remove from second LoadActctrState to just before AttemptReviveAsync
    # This removes: second copy of methods + second CaptureReviveSpecs
    $newContent = $content.Substring(0, $loadActctr2) + $content.Substring($attemptRevive)
    [IO.File]::WriteAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $newContent, [System.Text.Encoding]::UTF8)
    Write-Host "Removed duplicate section from $loadActctr2 to $attemptRevive"
    Write-Host "New file length: $($newContent.Length)"
} else {
    Write-Host "Could not find all markers"
}
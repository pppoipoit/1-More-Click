$path = 'd:/Project/1 More Click/1 More Click v0.5/scripts/_tmp_prev_code.ps1'
# Read the previous commit's Apply.Security.cs
$output = git show 818353d:src/1MoreClick.App/Views/BackgroundCfgTab.Apply.Security.cs 2>&1
$lines = $output -split "`n"
$start = -1
$end = -1
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match 'private void ApplyActctrToggle') { $start = $i }
    if ($start -ge 0 -and $lines[$i] -match '^\s*private void DebugActctrLog') { $end = $i; break }
}
if ($start -ge 0) {
    Write-Host "=== ApplyActctrToggle in commit 818353d (lines $($start+1)-$end) ==="
    for ($i = $start; $i -lt $end; $i++) {
        Write-Host "$($i+1): $($lines[$i])"
    }
} else {
    Write-Host 'Method not found in previous commit'
}
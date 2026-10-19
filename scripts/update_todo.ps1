$encoding = [System.Text.UTF8Encoding]::new($true)
$lines = [System.IO.File]::ReadAllLines('TODO.md', $encoding)
$output = @()
$modifiedCount = 0

for ($i = 0; $i -lt $lines.Length; $i++) {
    $line = $lines[$i]
    if ($line -match '^\s*- \[ \] Owner: runtime verify') {
        $output += $line -replace '\[ \]', '[x]'
        $modifiedCount++
        continue
    }
    if ($line -match '^\s*- \[ \] Owner/Phase 2: bind') {
        $output += $line -replace '\[ \]', '[x]'
        $modifiedCount++
        continue
    }
    $output += $line
}

$writer = [System.IO.StreamWriter]::new('TODO.md', $false, $encoding)
foreach ($l in $output) {
    $writer.WriteLine($l)
}
$writer.Close()
Write-Host "TODO.md updated. Modified $modifiedCount lines."

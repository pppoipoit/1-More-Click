$encoding = [System.Text.UTF8Encoding]::new($true)
$content = [System.IO.File]::ReadAllText('CHANGELOG.md', $encoding)

# Find and replace the first [UNRELEASED] block
$lines = [System.IO.File]::ReadAllLines('CHANGELOG.md', $encoding)
$output = @()
$skip = $false
$inFirstUnreleased = $false
$firstUnreleasedEnded = $false

for ($i = 0; $i -lt $lines.Length; $i++) {
    $line = $lines[$i]
    if (-not $firstUnreleasedEnded -and $line -match '^### \[UNRELEASED\]') {
        $inFirstUnreleased = $true
        # Emit the new v1.6.10 release block
        $output += '### [v1.6.10 / b90] - 2026-09-20'
        $output += ''
        $output += '### Added'
        $output += '- **Win7 Safe-Mode UI support** (Phases 1-3): OSCapabilityService, global DWM guard, toggle gating, Win7RegistryAdapter'
        $output += '- **T8 margin/padding polish** on StartupTab theme cards'
        $output += '- **Banner Artwork verified** by Owner (T6g complete)'
        $output += ''
        $output += '### Changed'
        $output += '- Renamed tabs: `iamgroot` -> `i_am_groot`, `autopilot` -> `auto_pilot`'
        $output += ''
        $output += '### Fixed'
        $output += '- Bug 1c (actctr_off): Security & Maintenance toggle now works via `HideSCAHealth` key'
        $output += '- Bug 2: Windows Update toggles work with Win11 support and proper null defaults'
        # Skip lines until we hit a blank line followed by another ### block or end
        $j = $i + 1
        while ($j -lt $lines.Length) {
            if ($lines[$j] -eq '' -and ($j + 1 -lt $lines.Length) -and $lines[$j+1] -match '^### \[') {
                $firstUnreleasedEnded = $true
                $output += ''
                $i = $j  # will be incremented to $j+1 by loop
                break
            }
            $j++
        }
        if (-not $firstUnreleasedEnded) {
            $i = $lines.Length - 1  # reached end
        }
        continue
    }
    $output += $line
}

# Write back with UTF-8 BOM
$utf8Bom = [System.Text.UTF8Encoding]::new($true)
$writer = [System.IO.StreamWriter]::new('CHANGELOG.md', $false, $utf8Bom)
foreach ($l in $output) {
    $writer.WriteLine($l)
}
$writer.Close()
Write-Host 'CHANGELOG.md updated successfully'

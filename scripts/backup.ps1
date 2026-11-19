param(
    [switch]$Force
)

# ============================================================================
# Path-agnostic backup script for 1MoreClick
# Resolves repo root from $PSScriptRoot (script lives in <repo>\scripts\).
# NEVER hardcodes a drive letter — works on any drive (E:, D:, etc.).
# ============================================================================

# Resolve repo root from script location: <repo>\scripts\backup.ps1 -> <repo>
$scriptPath = $PSCommandPath
$scriptDir = Split-Path -Parent $scriptPath
$repoRoot = Split-Path -Parent $scriptDir

Write-Host ("Repo root resolved to: {0}" -f $repoRoot)

# Define source paths relative to repo root
$srcDir       = Join-Path $repoRoot "src"
$clinerulesDir= Join-Path $repoRoot ".clinerules"
$scriptsDir   = Join-Path $repoRoot "scripts"
$docsDir      = Join-Path $repoRoot "docs"
$versionJson  = Join-Path $repoRoot "version.json"
$changelog    = Join-Path $repoRoot "CHANGELOG.md"
$todo         = Join-Path $repoRoot "TODO.md"
$handoff      = Join-Path $repoRoot "HANDOFF.md"
$csprojFiles  = Get-ChildItem -Path $repoRoot -Filter "*.csproj" -Recurse -ErrorAction SilentlyContinue | Select-Object -ExpandProperty FullName
$slnFiles     = Get-ChildItem -Path $repoRoot -Filter "*.sln" -ErrorAction SilentlyContinue | Select-Object -ExpandProperty FullName
$appManifest  = Join-Path $repoRoot "src\1MoreClick.App\app.manifest"

# Collect all items to back up
$backupItems = New-Object System.Collections.Generic.List[string]

function Add-ItemIfExists([string]$path) {
    if (Test-Path $path) {
        $backupItems.Add($path)
    }
}

Add-ItemIfExists $srcDir
Add-ItemIfExists $clinerulesDir
Add-ItemIfExists $scriptsDir
Add-ItemIfExists $docsDir
Add-ItemIfExists $versionJson
Add-ItemIfExists $changelog
Add-ItemIfExists $todo
Add-ItemIfExists $handoff
foreach ($f in $csprojFiles) { Add-ItemIfExists $f }
foreach ($f in $slnFiles)    { Add-ItemIfExists $f }
Add-ItemIfExists $appManifest

if ($backupItems.Count -eq 0) {
    Write-Error "No backup items found. Aborting."
    exit 1
}

Write-Host ("Backup items: {0}" -f $backupItems.Count)

# Output directory: <repo>\backups\vYYYYMMDD_HHMM\
$timestamp = Get-Date -Format "yyyyMMdd_HHmm"
$backupFolder = Join-Path (Join-Path $repoRoot "backups") ("v" + $timestamp)
$zipFile = Join-Path $backupFolder "src_snapshot.zip"

# Create backup folder
if (-not (Test-Path $backupFolder)) {
    New-Item -ItemType Directory -Path $backupFolder -Force | Out-Null
}

# Remove existing zip if Force specified (for re-runs)
if ($Force -and (Test-Path $zipFile)) {
    Remove-Item -Path $zipFile -Force
}

# Stage items into a temp folder, then zip the whole staging folder
$stagingRoot = [System.IO.Path]::GetTempPath()
$stagingDir = Join-Path $stagingRoot ("1MoreClick_backup_stage_" + $timestamp)

if (Test-Path $stagingDir) {
    Remove-Item -Path $stagingDir -Recurse -Force -ErrorAction SilentlyContinue
}
New-Item -ItemType Directory -Path $stagingDir -Force | Out-Null

try {
    foreach ($item in $backupItems) {
        $itemName = Split-Path -Leaf $item
        $dest = Join-Path $stagingDir $itemName
        
        if ($itemName -eq "src") {
            # Copy src but exclude bin/ and obj/
            Get-ChildItem -Path $item -Recurse -File -ErrorAction SilentlyContinue | Where-Object {
                $_.DirectoryName -notmatch '\\bin\\' -and $_.DirectoryName -notmatch '\\obj\\'
            } | ForEach-Object {
                $relPath = $_.FullName.Substring($item.Length + 1)
                $destFile = Join-Path $stagingDir $relPath
                $destDir = Split-Path -Parent $destFile
                if (-not (Test-Path $destDir)) {
                    New-Item -ItemType Directory -Path $destDir -Force | Out-Null
                }
                Copy-Item -Path $_.FullName -Destination $destFile -Force
            }
        } else {
            Copy-Item -Path $item -Destination $dest -Recurse -Force
        }
    }

    Compress-Archive -Path $stagingDir -DestinationPath $zipFile -Force
} catch {
    Write-Error "Backup staging/zip failed: $($_.Exception.Message)"
    exit 1
} finally {
    # Cleanup staging
    if (Test-Path $stagingDir) {
        Remove-Item -Path $stagingDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

# Verify output
if (-not (Test-Path $zipFile)) {
    Write-Error "Backup zip was not created: $zipFile"
    exit 1
}

$zipInfo = Get-Item $zipFile
$zipSize = $zipInfo.Length

# Count entries
$zipEntries = 0
try {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zipArchive = [System.IO.Compression.ZipFile]::OpenRead($zipFile)
    $zipEntries = $zipArchive.Entries.Count
    $zipArchive.Dispose()
} catch {
    Write-Warning "Could not count zip entries: $($_.Exception.Message)"
}

if ($zipSize -eq 0) {
    Write-Error "Backup zip is empty (0 bytes). Aborting."
    exit 1
}

Write-Host ""
Write-Host "=== Backup completed successfully ==="
Write-Host ("Zip file: {0}" -f $zipFile)
Write-Host ("Size: {0} bytes ({1:N2} MB)" -f $zipSize, ($zipSize / 1MB))
Write-Host ("Entries: {0}" -f $zipEntries)
Write-Host ("Timestamp: {0}" -f $timestamp)

if ($zipEntries -eq 0) {
    Write-Error "Backup zip contains 0 entries. Aborting."
    exit 1
}

exit 0
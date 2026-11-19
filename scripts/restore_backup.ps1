param(
    [string]$Backup,
    [switch]$Force
)

# ============================================================================
# Path-agnostic restore script for 1MoreClick backups
# Default = non-destructive preview: extract to a NEW temp folder.
# -Force required to overwrite the working tree (creates safety backup first).
# NEVER touches .git, backups\, Portable\, OUTPUT_READY\.
# ============================================================================

$ErrorActionPreference = "Stop"

# Resolve repo root from script location: <repo>\scripts\restore_backup.ps1 -> <repo>
$scriptPath = $PSCommandPath
$scriptDir = Split-Path -Parent $scriptPath
$repoRoot = Split-Path -Parent $scriptDir

Write-Host ("Repo root resolved to: {0}" -f $repoRoot)

# Determine backup zip to restore
$backupsDir = Join-Path $repoRoot "backups"

if (-not (Test-Path $backupsDir)) {
    Write-Error "Backups directory not found: $backupsDir"
    exit 1
}

if (-not $Backup) {
    # Default: find the newest zip under backups\
    $zips = Get-ChildItem -Path $backupsDir -Filter "src_snapshot.zip" -Recurse -ErrorAction SilentlyContinue | Sort-Object CreationTime -Descending
    if (-not $zips -or $zips.Count -eq 0) {
        Write-Error "No backup zips found under $backupsDir"
        exit 1
    }
    $Backup = $zips[0].FullName
    Write-Host ("Using newest backup: {0}" -f $Backup)
} else {
    if (-not (Test-Path $Backup)) {
        Write-Error "Backup zip not found: $Backup"
        exit 1
    }
}

# Verify it's a valid zip
if (-not (Test-Path $Backup -PathType Leaf)) {
    Write-Error "Backup path is not a file: $Backup"
    exit 1
}

try {
    [System.Reflection.Assembly]::LoadWithPartialName("System.IO.Compression.FileSystem") | Out-Null
    $zipArchive = [System.IO.Compression.ZipFile]::OpenRead($Backup)
    $entryCount = $zipArchive.Entries.Count
    $zipArchive.Dispose()
} catch {
    Write-Error "Invalid zip file: $Backup — $($_.Exception.Message)"
    exit 1
}

Write-Host ("Backup entries: {0}" -f $entryCount)
Write-Host ("Backup file: {0}" -f $Backup)

if (-not $Force) {
    # NON-DESTRUCTIVE PREVIEW MODE
    $tempRoot = [System.IO.Path]::GetTempPath()
    $tempExtractDir = Join-Path $tempRoot ("1MoreClick_restore_" + (Get-Date -Format "yyyyMMdd_HHmmss"))

    Write-Host ""
    Write-Host "=== PREVIEW MODE (no -Force) ==="
    Write-Host ("Would extract to: {0}" -f $tempExtractDir)
    Write-Host ("Entries to restore: {0}" -f $entryCount)
    Write-Host ""
    Write-Host "Working tree is UNCHANGED."
    Write-Host ("To actually restore, run with -Force: .\scripts\restore_backup.ps1 -Backup '{0}' -Force" -f $Backup)

    # Actually extract to temp to prove the zip is valid
    try {
        [System.IO.Compression.ZipFile]::ExtractToDirectory($Backup, $tempExtractDir)
        Write-Host ("Preview extraction succeeded: {0}" -f $tempExtractDir)
        Write-Host ("Files extracted: {0}" -f (Get-ChildItem -Path $tempExtractDir -Recurse -File | Measure-Object).Count)
    } catch {
        Write-Error "Preview extraction failed: $($_.Exception.Message)"
        exit 1
    }

    exit 0
}

# ============================================================================
# FORCE MODE — destructive restore to working tree
# ============================================================================

Write-Host ""
Write-Host "=== FORCE MODE — will overwrite working tree ==="
Write-Host ("Backup: {0}" -f $Backup)
Write-Host ("Entries: {0}" -f $entryCount)

# Step 1: Create a safety backup FIRST
Write-Host ""
Write-Host "Creating safety backup before overwrite..."
$backupScript = Join-Path $repoRoot "scripts" "backup.ps1"
if (Test-Path $backupScript) {
    & powershell -ExecutionPolicy Bypass -File $backupScript -Force
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Safety backup failed. Aborting restore."
        exit 1
    }
    Write-Host "Safety backup created successfully."
} else {
    Write-Warning "backup.ps1 not found — skipping safety backup."
}

# Step 2: Extract to temp folder first
$tempRoot = [System.IO.Path]::GetTempPath()
$tempExtractDir = Join-Path $tempRoot ("1MoreClick_restore_force_" + (Get-Date -Format "yyyyMMdd_HHmmss"))

try {
    [System.IO.Compression.ZipFile]::ExtractToDirectory($Backup, $tempExtractDir)
} catch {
    Write-Error "Extraction to temp failed: $($_.Exception.Message)"
    exit 1
}

# Step 3: Copy extracted contents to repo root (excluding protected dirs)
$protected = @(".git", "backups", "Portable", "OUTPUT_READY")
$copied = 0
$skipped = 0

Get-ChildItem -Path $tempExtractDir | ForEach-Object {
    $itemName = $_.Name
    if ($protected -contains $itemName) {
        Write-Host ("SKIP (protected): {0}" -f $itemName)
        $skipped++
        return
    }

    $dest = Join-Path $repoRoot $itemName
    try {
        if ($_.PSIsContainer) {
            # Copy directory contents recursively, overwriting
            Copy-Item -Path $_.FullName -Destination $dest -Recurse -Force
        } else {
            Copy-Item -Path $_.FullName -Destination $dest -Force
        }
        $copied++
        Write-Host ("RESTORED: {0}" -f $itemName)
    } catch {
        Write-Warning ("Failed to restore {0}: {1}" -f $itemName, $_.Exception.Message)
    }
}

# Cleanup temp folder
try {
    Remove-Item -Path $tempExtractDir -Recurse -Force -ErrorAction SilentlyContinue
} catch {
    Write-Warning "Could not clean up temp folder: $tempExtractDir"
}

Write-Host ""
Write-Host ("=== Restore complete ===")
Write-Host ("Restored: {0} items" -f $copied)
Write-Host ("Skipped (protected): {0} items" -f $skipped)

exit 0
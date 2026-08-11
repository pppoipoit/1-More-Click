param(
    [string]$SourceDir = "src",
    [string]$BackupRoot = "backups"
)

# Ensure backup root exists
if (-not (Test-Path $BackupRoot)) {
    New-Item -ItemType Directory -Path $BackupRoot -Force | Out-Null
}

# Generate timestamp: vYYYYMMDD_HHMM
$timestamp = Get-Date -Format "yyyyMMdd_HHmm"
$backupFolder = Join-Path $BackupRoot "v$timestamp"
$zipFile = Join-Path $backupFolder "src_snapshot.zip"

# Create backup folder
New-Item -ItemType Directory -Path $backupFolder -Force | Out-Null

# Zip the src folder
if (Test-Path $SourceDir) {
    Compress-Archive -Path $SourceDir -DestinationPath $zipFile -Force
    
    $size = (Get-Item $zipFile).Length / 1MB
    $sizeFormatted = "{0:N2} MB" -f $size
    
    Write-Host "Backup completed successfully."
    Write-Host "File: $zipFile"
    Write-Host "Size: $sizeFormatted"
}
else {
    Write-Error "Source directory '$SourceDir' not found."
    exit 1
}
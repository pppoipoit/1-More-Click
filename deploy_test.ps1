# Kill existing 1MoreClick processes
Write-Host "=== Killing existing 1MoreClick processes ==="
$procs = Get-Process -Name "1MoreClick" -ErrorAction SilentlyContinue
foreach ($p in $procs) {
    Write-Host "Killing PID $($p.Id)"
    Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue
}
Start-Sleep -Seconds 2
$remaining = Get-Process -Name "1MoreClick" -ErrorAction SilentlyContinue
if ($remaining) {
    Write-Host "Still running: $($remaining.Count)"
} else {
    Write-Host "All processes killed"
}

# Copy built test binary to Portable
Write-Host ""
Write-Host "=== Copying built binary ==="
$src = "src\1MoreClick.App\bin\Debug\net48\net48\1MoreClick.exe"
$dst = "Portable\1MoreClick.exe"
if (Test-Path $src) {
    Copy-Item $src $dst -Force
    Write-Host "Copied $src -> $dst"
    Write-Host "Size: $((Get-Item $dst).Length) bytes"
} else {
    Write-Host "Source binary not found: $src"
}

# Ensure external manifest exists
$manifest = "Portable\1MoreClick.exe.manifest"
if (-not (Test-Path $manifest)) {
    Write-Host "Creating manifest..."
    @'
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<assembly xmlns="urn:schemas-microsoft-com:asm.v1" manifestVersion="1.0">
  <assemblyIdentity version="1.0.0.0" name="1MoreClick" type="win32" />
  <description>1MoreClick - Windows utility tool</description>
  <trustInfo xmlns="urn:schemas-microsoft-com:asm.v2">
    <security>
      <requestedPrivileges xmlns="urn:schemas-microsoft-com:asm.v3">
        <requestedExecutionLevel level="asInvoker" uiAccess="false" />
      </requestedPrivileges>
    </security>
  </trustInfo>
</assembly>
'@ | Set-Content $manifest
}
Write-Host "Manifest exists: $(Test-Path $manifest)"

Write-Host ""
Write-Host "=== Ready to start app ==="
# Rule 03: Force Clean - remove all bin/obj under src before build
$dirs = Get-ChildItem -Path "src" -Recurse -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -eq 'bin' -or $_.Name -eq 'obj' }
foreach ($d in $dirs) {
    Remove-Item $d.FullName -Recurse -Force
    Write-Output ("removed: " + $d.FullName)
}
Write-Output ("cleaned " + $dirs.Count + " folder(s)")

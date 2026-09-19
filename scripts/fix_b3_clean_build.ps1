# Rule 03 - force clean, then Release build. 0 errors required.
$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $PSScriptRoot
$log = Join-Path $root 'fix_build.log'

# ---- force clean every temp build folder under src (obj/bin/build/dist/__pycache__) ----
$junk = Get-ChildItem -Path (Join-Path $root 'src') -Recurse -Directory -Force -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -in @('obj', 'bin', 'build', 'dist', '__pycache__') }
foreach ($d in $junk) {
    try { Remove-Item -LiteralPath $d.FullName -Recurse -Force -ErrorAction Stop; Write-Output ("CLEANED: " + $d.FullName) }
    catch { Write-Output ("SKIP (locked): " + $d.FullName) }
}
Write-Output ("cleaned folders = " + $junk.Count)

# ---- Release build ----
$proj = Join-Path $root 'src\1MoreClick.App\1MoreClick.App.csproj'
Push-Location $root
& dotnet build $proj -c Release --nologo 2>&1 | Tee-Object -FilePath $log | Out-Null
Pop-Location

Write-Output "---- BUILD TAIL ----"
Get-Content -LiteralPath $log -Tail 25 | ForEach-Object { Write-Output $_ }

$err = (Select-String -LiteralPath $log -Pattern 'error ' -AllMatches).Count
$warn = (Select-String -LiteralPath $log -Pattern 'warning ' -AllMatches).Count
Write-Output ("ERROR-LINES   = " + $err)
Write-Output ("WARNING-LINES = " + $warn)
Write-Output ("---- ERROR LINES ----")
Select-String -LiteralPath $log -Pattern 'error ' | ForEach-Object { Write-Output $_.Line.Trim() }
Write-Output ("---- WARNING LINES ----")
Select-String -LiteralPath $log -Pattern 'warning ' | ForEach-Object { Write-Output $_.Line.Trim() }
Write-Host "Checking for .NET Framework..."
$paths = @(
    "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
    "C:\Windows\Microsoft.NET\Framework64\v4.0.30319",
    "C:\Program Files\Microsoft Visual Studio",
    "C:\Program Files (x86)\Microsoft Visual Studio"
)
foreach ($p in $paths) {
    Write-Host "$p : $(Test-Path $p)"
}
Write-Host "Checking dotnet SDKs..."
Get-ChildItem "C:\Program Files\dotnet\sdk" -Directory -ErrorAction SilentlyContinue | ForEach-Object { Write-Host $_.Name }
Write-Host "Done"
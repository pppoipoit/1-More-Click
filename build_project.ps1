$msbuild = "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"
if (Test-Path $msbuild) {
    Set-Location "E:\Project\1 More Click\1 More Click v0.5"
    & $msbuild "src\1MoreClick.App\1MoreClick.App.csproj" /p:Configuration=Release 2>&1 | Tee-Object -FilePath build.log
} else {
    "MSBuild not found at $msbuild"
    exit 1
}
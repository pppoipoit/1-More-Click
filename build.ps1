$msbuild = "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"
$project = "e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\1MoreClick.App.csproj"
& $msbuild $project /p:Configuration=Release /v:q
Write-Host "Exit code: $LASTEXITCODE"
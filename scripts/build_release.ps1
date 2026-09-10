$project = 'e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\1MoreClick.App.csproj'
$logFile = 'e:\Project\1 More Click\1 More Click v0.5\build_log.txt'
dotnet build $project -c Release --nologo *>&1 | Tee-Object -FilePath $logFile
Write-Host "Build completed. Log saved to $logFile"
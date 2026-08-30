@echo off
echo START > "C:\Users\Admin\AppData\Local\Temp\b33_build4.txt"
cd /d "e:\Project\1 More Click\1 More Click v0.5" >> "C:\Users\Admin\AppData\Local\Temp\b33_build4.txt" 2>&1
dotnet build src\1MoreClick.App\1MoreClick.App.csproj -c Debug -m:1 -nodeReuse:false >> "C:\Users\Admin\AppData\Local\Temp\b33_build4.txt" 2>&1
echo EXITCODE=%ERRORLEVEL% >> "C:\Users\Admin\AppData\Local\Temp\b33_build4.txt"

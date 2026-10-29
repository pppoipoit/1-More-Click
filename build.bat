@echo off
set MSBUILD_PATH="C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"
if not exist %MSBUILD_PATH% (
    echo MSBuild not found at %MSBUILD_PATH%
    exit /b 1
)
%MSBUILD_PATH% src\1MoreClick.App\1MoreClick.App.csproj /p:Configuration=Release
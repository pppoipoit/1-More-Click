@echo off
set MSBUILD="C:\Program Files (x86)\Microsoft Visual Studio\18\BuildTools\MSBuild\Current\Bin\MSBuild.exe"
set PROJ=src\1MoreClick.App\1MoreClick.App.csproj
%MSBUILD% %PROJ% /p:Configuration=Debug /p:Platform=x64 /t:Clean,Build /fl /flp:logfile=build_output.txt;verbosity=normal 2>&1
exit /b %ERRORLEVEL%
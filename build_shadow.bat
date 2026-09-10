@echo off
cd /d "e:\Project\1 More Click\1 More Click v0.5"
echo Cleaning obj/bin...
rmdir /s /q src\1MoreClick.App\obj 2>nul
rmdir /s /q src\1MoreClick.App\bin 2>nul
rmdir /s /q src\OneMoreClick.Core\obj 2>nul
rmdir /s /q src\OneMoreClick.Core\bin 2>nul
echo CLEAN_DONE
echo Building Release...
dotnet build src\1MoreClick.App\1MoreClick.App.csproj -c Release > build_shadow.log 2>&1
if %ERRORLEVEL% EQU 0 (
    echo BUILD_SUCCESS
) else (
    echo BUILD_FAILED
    type build_shadow.log
)
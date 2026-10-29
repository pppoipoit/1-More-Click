@echo off
chcp 65001 >nul
echo.
echo ============================================================
echo   1MoreClick Build Script
echo   Force-clean + Build Release + Deploy
echo ============================================================
echo.

cd /d "E:\Project\1 More Click\1 More Click v0.5"

echo [1/5] Force-clean obj/ and bin/ (กฎ 03)
if exist "src\1MoreClick.App\obj" rmdir /s /q "src\1MoreClick.App\obj"
if exist "src\1MoreClick.App\bin" rmdir /s /q "src\1MoreClick.App\bin"
echo    Done.
echo.

echo [2/5] Building Release with MSBuild...
"C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe" "src\1MoreClick.App\1MoreClick.App.csproj" /p:Configuration=Release /verbosity:minimal
if %errorlevel% neq 0 (
    echo.
    echo    [ERROR] Build failed!
    echo.
    pause
    exit /b 1
)
echo    Build succeeded.
echo.

echo [3/5] Deploying to Portable/
copy /y "src\1MoreClick.App\bin\Release\1MoreClick.exe" "Portable\" >nul
copy /y "version.json" "Portable\" >nul
echo    Done.
echo.

echo [4/5] Deploying to OUTPUT_READY/Portable/
copy /y "Portable\1MoreClick.exe" "OUTPUT_READY\Portable\" >nul
copy /y "Portable\version.json" "OUTPUT_READY\Portable\" >nul
echo    Done.
echo.

echo [5/5] Verifying file sizes
for %%A in ("Portable\1MoreClick.exe") do set SIZE1=%%~zA
for %%A in ("OUTPUT_READY\Portable\1MoreClick.exe") do set SIZE2=%%~zA
if "%SIZE1%"=="%SIZE2%" (
    echo    [OK] Both exes are identical (%SIZE1% bytes)
) else (
    echo    [WARNING] Size mismatch! Portable=%SIZE1%, OUTPUT_READY=%SIZE2%
)
echo.

echo ============================================================
echo   Build complete!
echo   Ready to test: Portable\1MoreClick.exe
echo ============================================================
echo.
pause
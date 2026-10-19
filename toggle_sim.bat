@echo off
REM actctr_off behavior diagnosis script
REM Simulates what the app does when toggling actctr_off

echo ==========================================
echo actctr_off Behavior Diagnosis
echo ==========================================
echo.

echo --- STEP 1: Capture BEFORE state (current) ---
echo [HideSCAHealth]
reg query HKCU\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer /v HideSCAHealth 2>&1
echo.
echo [Windows.SystemToast.SecurityAndMaintenance]
reg query HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance 2>&1
echo.
reg query HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndManagement /s 2>&1 | findstr /i "Enabled"
echo.

echo --- STEP 2: Simulate TOGGLE ON (actctr_off = ON = notifications enabled) ---
echo Writing HideSCAHealth=0 (ON)
reg add HKCU\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer /v HideSCAHealth /t REG_DWORD /d 0 /f 2>&1
echo.
echo [After TOGGLE ON: HideSCAHealth]
reg query HKCU\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer /v HideSCAHealth 2>&1
echo.
echo [After TOGGLE ON: Windows.SystemToast.SecurityAndMaintenance top-level Enabled]
reg query HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance 2>&1
echo.

echo --- STEP 3: Simulate TOGGLE OFF (actctr_off = OFF = notifications hidden) ---
echo Writing HideSCAHealth=1 (OFF)
reg add HKCU\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer /v HideSCAHealth /t REG_DWORD /d 1 /f 2>&1
echo.
echo [After TOGGLE OFF: HideSCAHealth]
reg query HKCU\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer /v HideSCAHealth 2>&1
echo.
echo [After TOGGLE OFF: Windows.SystemToast.SecurityAndMaintenance top-level Enabled]
reg query HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndManagement 2>&1
echo.
echo [After TOGGLE OFF: All SecurityAndMaintenance sub-channels Enabled]
reg query HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance /s 2>&1 | findstr /i "Enabled"
echo.

echo --- STEP 4: Check Action Center health flag state ---
echo [Security and Maintenance Checks key]
reg query HKCU\Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks 2>&1
echo.

echo ==========================================
echo STEP 1-4 COMPLETE
echo Run reg_diag.ps1 to check AFTER explorer restart
echo ==========================================

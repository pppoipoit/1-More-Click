@echo off
cd /d "%~dp0\.."
echo PWD: %CD%
echo ---LISTING MODELS---
dir src\1MoreClick.App\Models\
echo ---RUNNING BACKUP---
powershell -ExecutionPolicy Bypass -File scripts\backup.ps1
echo ---FINDING REGISTRYCATALOG---
dir /s /b src\*\RegistryCatalog.cs

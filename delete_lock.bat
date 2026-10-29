@echo off 
takeown /f .git\index.lock /a 
icacls .git\index.lock /grant Administrators:F 
del /f /q .git\index.lock 

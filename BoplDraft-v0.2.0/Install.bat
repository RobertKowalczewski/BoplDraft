@echo off
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0BuildAndInstall.ps1"
if errorlevel 1 (echo Build or installation failed. See build\BuildReport.txt.) else (echo Build and installation finished.)
pause

@echo off
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0StartupRepair.ps1"
if errorlevel 1 (echo Startup repair failed.) else (echo Startup repair complete.)
pause

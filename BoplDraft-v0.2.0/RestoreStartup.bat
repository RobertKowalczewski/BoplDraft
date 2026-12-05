@echo off
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0StartupRepair.ps1" -Restore
if errorlevel 1 (echo Restore failed.) else (echo Restore complete.)
pause

@echo off
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0BuildAndInstall.ps1" -BuildOnly
if errorlevel 1 (echo Test or build failed.) else (echo Core logic tests and plugin compilation passed.)
pause

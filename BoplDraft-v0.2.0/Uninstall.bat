@echo off
set /p GAME=Enter your Bopl Battle folder (without quotes): 
if not exist "%GAME%\BoplBattle.exe" (echo Game not found. & pause & exit /b 1)
if exist "%GAME%\BepInEx\plugins\BoplDraft\BoplDraft.dll" del "%GAME%\BepInEx\plugins\BoplDraft\BoplDraft.dll"
echo Bopl Draft DLL removed; other mods and game files untouched.
pause

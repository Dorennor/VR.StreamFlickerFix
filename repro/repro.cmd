@echo off
rem Shows the bug and the workaround in about 12 seconds. Run build.cmd first, or put the .exe files next to this script.
rem A fullscreen window with black/white blocks appears twice. Don't touch the mouse or keyboard meanwhile.
rem usage: repro.cmd [monitor: 0 = primary, 1.. = others] [wgc or dda]
setlocal
cd /d "%~dp0"
if exist obj\game.exe cd obj
set "MONITOR=%~1"
if "%MONITOR%"=="" set "MONITOR=0"
set "API=%~2"
if "%API%"=="" set "API=wgc"

echo === 1. Fullscreen game, screen captured with %API% ===
start "" /b game.exe 4 240 0 3 %MONITOR% >nul
ping -n 3 127.0.0.1 >nul
capture.exe %API% 2 2 0 %MONITOR%
ping -n 3 127.0.0.1 >nul

echo.
echo === 2. The same with a 4x4 px topmost window above the game (primary monitor only) ===
start "" /b game.exe 4 240 0 3 %MONITOR% >nul
start "" /b cover.exe 5
ping -n 3 127.0.0.1 >nul
capture.exe %API% 2 2 0 %MONITOR%
echo.
echo In the last line of each part: . = new frame, x = a frame OLDER than one already captured.
pause

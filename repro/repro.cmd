@echo off
rem Shows the bug and the workaround in about 15 seconds. Run build.cmd first, or put the .exe files next to this script.
rem A fullscreen window with black/white blocks appears twice. Don't touch the mouse or keyboard meanwhile.
rem Nothing may appear above the test window, because that hides the bug. With Auto HDR on, Windows shows a notification
rem when the window opens: turn on "Do not disturb" first.
rem usage: repro.cmd [monitor: 0 = primary, 1.. = others] [dda or wgc] [swap chain buffers: 2 to 8]
setlocal
cd /d "%~dp0"
if exist obj\game.exe cd obj
set "MONITOR=%~1"
if "%MONITOR%"=="" set "MONITOR=0"
set "API=%~2"
if "%API%"=="" set "API=dda"
set "BUFFERS=%~3"
if "%BUFFERS%"=="" set "BUFFERS=3"

echo === 1. Fullscreen window with %BUFFERS% buffers, screen captured with %API% ===
start "" /b .\game.exe 4 240 0 %BUFFERS% %MONITOR% >nul
ping -n 3 127.0.0.1 >nul
.\capture.exe %API% 2 2 0 %MONITOR% %BUFFERS%
ping -n 3 127.0.0.1 >nul

echo.
echo === 2. The same with a 4x4 px topmost window above it (primary monitor only) ===
start "" /b .\game.exe 4 240 0 %BUFFERS% %MONITOR% >nul
start "" /b .\cover.exe 5
ping -n 3 127.0.0.1 >nul
.\capture.exe %API% 2 2 0 %MONITOR% %BUFFERS%
echo.
echo In the last line of each part: . = new frame, x = a frame OLDER than one already captured.
pause

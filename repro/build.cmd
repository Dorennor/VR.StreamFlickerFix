@echo off
rem Builds game.exe, capture.exe and cover.exe into obj\. Needs Visual Studio with the C++ workload.
for /f "usebackq delims=" %%i in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -property installationPath`) do set "VS=%%i"
call "%VS%\VC\Auxiliary\Build\vcvars64.bat" >nul
cd /d "%~dp0"
if not exist obj mkdir obj
for %%n in (game capture cover) do cl /nologo /std:c++20 /O2 /EHsc /MT %%n.cpp /Fo:obj\ /Fe:obj\%%n.exe || exit /b 1

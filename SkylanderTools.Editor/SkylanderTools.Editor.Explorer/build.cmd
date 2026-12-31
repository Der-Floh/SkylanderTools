@echo off
rem build.cmd <x64|arm64> <library> <version>
rem Compiles the library with the C++ tools of Visual Studio, which Native AOT needs as well and finds in the same way. Ends with 2 if they are missing.
setlocal

set "TOOLS=x86.x64"
set "ENVIRONMENT=x64"
if /i "%~1"=="arm64" set "TOOLS=ARM64"
if /i "%~1"=="arm64" set "ENVIRONMENT=x64_arm64"
if /i "%PROCESSOR_ARCHITECTURE%"=="ARM64" set "ENVIRONMENT=arm64_%~1"
if /i "%PROCESSOR_ARCHITECTURE%-%~1"=="ARM64-arm64" set "ENVIRONMENT=arm64"

set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if not exist "%VSWHERE%" exit /b 2
for /f "usebackq delims=" %%p in (`call "%VSWHERE%" -latest -prerelease -products * -requires Microsoft.VisualStudio.Component.VC.Tools.%TOOLS% -property installationPath`) do set "VISUAL_STUDIO=%%p"
if not defined VISUAL_STUDIO exit /b 2
call "%VISUAL_STUDIO%\VC\Auxiliary\Build\vcvarsall.bat" %ENVIRONMENT% > nul || exit /b 1

for /f "delims=-+" %%v in ("%~3") do set "NUMBERS=%%v"
rc /nologo /d VERSION=%~3 /d VERSION_NUMBERS=%NUMBERS:.=,% /fo "%~dpn2.res" "%~dp0FigureFiles.rc" || exit /b 1
cl /nologo /std:c11 /W4 /WX /wd4100 /O1 /MT /guard:cf /LD /Fo"%~dpn2.obj" /Fe"%~2" "%~dp0FigureFiles.c" "%~dpn2.res" ^
    /link /def:"%~dp0FigureFiles.def" /implib:"%~dpn2.lib" /guard:cf uuid.lib gdi32.lib advapi32.lib user32.lib || exit /b 1

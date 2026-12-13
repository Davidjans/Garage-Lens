@echo off
setlocal
cd /d "%~dp0"
if not defined VSCMD_VER call "%ProgramFiles(x86)%\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat" >nul
set common=/nologo /utf-8 /O2 /std:c++20 /EHsc /MT /DNOMINMAX /DWIN32_LEAN_AND_MEAN /I. /D_SILENCE_CXX17_CODECVT_HEADER_DEPRECATION_WARNING /DUNICODE /D_UNICODE windowsapp.lib user32.lib gdi32.lib gdiplus.lib ole32.lib
if "%1"=="test" (
 cl %common% test.cpp /Fe:test.exe
) else (
 cl %common% /LD plugin.cpp /link /OUT:..\plugins\GarageLens.asi /IMPLIB:GarageLens.lib /INCREMENTAL:NO
)
exit /b %errorlevel%

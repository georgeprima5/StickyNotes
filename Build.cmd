@echo off
rem Build StickyNotes.exe with the C# compiler that ships with Windows.
rem No Visual Studio or SDK needed.
setlocal

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [ERROR] C# compiler not found. Is .NET Framework 4.x installed?
    pause
    exit /b 1
)

if not exist "%~dp0app.ico" (
    echo Generating app.ico ...
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0src\make-icon.ps1"
)

echo Compiling ...
rem /codepage:65001 so the sources still compile if someone saves them as UTF-8 without a BOM
"%CSC%" /nologo /utf8output /codepage:65001 /target:winexe /optimize+ /platform:anycpu ^
    /out:"%~dp0StickyNotes.exe" ^
    /win32icon:"%~dp0app.ico" ^
    /reference:System.dll ^
    /reference:System.Core.dll ^
    /reference:System.Drawing.dll ^
    /reference:System.Windows.Forms.dll ^
    /reference:System.Web.Extensions.dll ^
    "%~dp0src\*.cs"

if errorlevel 1 (
    echo.
    echo [FAILED] compile errors above.
    pause
    exit /b 1
)

echo.
echo [OK] %~dp0StickyNotes.exe
endlocal

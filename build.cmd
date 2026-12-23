@echo off
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" (
    echo Nu gasesc compilatorul C# la "%CSC%".
    exit /b 1
)

"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /utf8output ^
    /out:"%~dp0CursorSelector.exe" ^
    /win32icon:"%~dp0app.ico" ^
    /win32manifest:"%~dp0app.manifest" ^
    /reference:System.dll ^
    /reference:System.Core.dll ^
    /reference:System.IO.Compression.dll ^
    /reference:System.IO.Compression.FileSystem.dll ^
    /reference:System.Drawing.dll ^
    /reference:System.Windows.Forms.dll ^
    /reference:System.Web.Extensions.dll ^
    /reference:Microsoft.VisualBasic.dll ^
    /resource:"%~dp0whatsnew.txt",whatsnew.txt ^
    /resource:"%~dp0WhatsNew\1.4.jpg",WhatsNew.1.4.jpg ^
    /resource:"%~dp0WhatsNew\1.5.jpg",WhatsNew.1.5.jpg ^
    /resource:"%~dp0WhatsNew\m09.jpg",WhatsNew.m09.jpg ^
    /resource:"%~dp0WhatsNew\m10.jpg",WhatsNew.m10.jpg ^
    "%~dp0src\CursorSelector.cs"

if errorlevel 1 (
    echo.
    echo BUILD ESUAT
    exit /b 1
)
rem Signs with the studio's certificate; a checkout without the tools folder beside it builds unsigned.
if exist "%~dp0..\tools\sign.ps1" powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0..\tools\sign.ps1" "%~dp0CursorSelector.exe" || exit /b 1
echo Gata: %~dp0CursorSelector.exe

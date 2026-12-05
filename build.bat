@echo off
setlocal
cd /d "%~dp0"
title Build WiFi Reset - KingSyah

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [ERROR] csc.exe tidak ditemukan. Pastikan .NET Framework 4.x terpasang.
    pause
    exit /b 1
)

if not exist dist mkdir dist
echo Compiling...
"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 ^
    /out:dist\WifiReset.exe /win32manifest:app.manifest /win32icon:app.ico ^
    /reference:System.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll ^
    src\*.cs
if errorlevel 1 (
    echo.
    echo [GAGAL] Build error, periksa pesan di atas.
    pause
    exit /b 1
)
echo.
echo [OK] Selesai: dist\WifiReset.exe
pause

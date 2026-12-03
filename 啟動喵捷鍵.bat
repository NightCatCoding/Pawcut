@echo off
chcp 65001 >nul
title 喵捷鍵
cd /d "%~dp0"

if not exist "src\Program.cs" goto not_unzipped
if exist "src\Pawcut.cs" del "src\Pawcut.cs"

echo.
echo   A羅喵準備中，請稍候…

taskkill /im Pawcut.exe /f >nul 2>&1 && timeout /t 1 /nobreak >nul

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" goto no_dotnet

"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 /out:Pawcut.exe /win32icon:src\assets\icon.ico /resource:src\assets\cat.png,cat.png /resource:src\assets\paws.png,paws.png /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll /recurse:src\*.cs > "%TEMP%\Pawcut-build.log" 2>&1
if errorlevel 1 goto build_failed

start "" "Pawcut.exe"
exit /b

:not_unzipped
echo.
echo   請先把整個壓縮檔「解壓縮」，
echo   再到解壓縮出來的資料夾裡，點兩下「啟動喵捷鍵.bat」。
echo.
pause
exit /b

:no_dotnet
echo.
echo   這台電腦找不到 Windows 內建的 .NET Framework 4，喵捷鍵無法啟動。
echo   喵捷鍵需要 Windows 10 或 Windows 11，請先執行 Windows Update 後再試一次。
echo.
pause
exit /b

:build_failed
echo.
echo   啟動失敗。請把這個視窗截圖，傳給提供喵捷鍵給你的人：
echo.
type "%TEMP%\Pawcut-build.log"
echo.
pause
exit /b

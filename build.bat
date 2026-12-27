@echo off
rem Tu bien dich lai app bang trinh bien dich co san trong Windows, khong can cai gi.
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 /win32icon:src\meo.ico /win32manifest:src\app.manifest /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:MeoTheoChuot.exe src\Meo.cs src\Ve.cs src\App.cs
if errorlevel 1 (echo. & echo CO LOI, xem dong phia tren.) else (echo Xong: MeoTheoChuot.exe)
pause

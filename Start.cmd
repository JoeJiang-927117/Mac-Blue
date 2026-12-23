@echo off
setlocal
set "script=%~dp0Setup.ps1"
set "mode="
if /i "%~1"=="windowed" set "mode=-Windowed"
cd /d "%SystemRoot%\System32"
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoLogo -NoProfile -ExecutionPolicy RemoteSigned -File "%script%" %mode%
set "result=%errorlevel%"
echo.
pause
exit /b %result%

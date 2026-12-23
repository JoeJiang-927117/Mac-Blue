@echo off
setlocal
set "script=%~dp0TryGPU.ps1"
cd /d "%SystemRoot%\System32"
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoLogo -NoProfile -ExecutionPolicy RemoteSigned -File "%script%"
set "result=%errorlevel%"
echo.
pause
exit /b %result%

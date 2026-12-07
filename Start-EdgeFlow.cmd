@echo off
setlocal
cd /d "%~dp0"
call "%~dp0Build-EdgeFlow.cmd"
if errorlevel 1 (
  echo Build failed. Please copy the error above.
  pause
  exit /b 1
)
start "" "%~dp0EdgeFlow-v1.1.2-desktop.exe" --settings

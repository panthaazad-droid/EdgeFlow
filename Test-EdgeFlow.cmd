@echo off
setlocal
cd /d "%~dp0"
call "%~dp0Build-EdgeFlow.cmd"
if errorlevel 1 (
  echo Build failed. Please copy the error above.
  pause
  exit /b 1
)
if exist "self-test-results.txt" del "self-test-results.txt"
start "" /wait "%~dp0EdgeFlow-v1.1.2-desktop.exe" --self-test
set "RESULT=%ERRORLEVEL%"
if exist "self-test-results.txt" type "self-test-results.txt"
if not exist "self-test-results.txt" echo No test report was created.
echo.
echo Test exit code: %RESULT%
echo This checks internal logic only, not real touch input.
pause
exit /b %RESULT%

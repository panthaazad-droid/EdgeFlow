@echo off
setlocal
cd /d "%~dp0"
set "FX=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FX%\csc.exe" set "FX=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
if not exist "%FX%\csc.exe" (
  echo Windows .NET Framework C# compiler was not found.
  exit /b 1
)
set "WPF=%FX%\WPF"
if not exist "%WPF%\UIAutomationClient.dll" set "WPF=%FX%"
if not exist "%WPF%\UIAutomationClient.dll" (
  echo Windows UI Automation assemblies were not found. Repair .NET Framework 4.x or build with Visual Studio.
  exit /b 1
)
if not exist "EdgeFlow-v1.1.2-desktop.exe" (
  echo Building EdgeFlow 1.1.2 Automatic Recovery Beta locally...
  "%FX%\csc.exe" /nologo /codepage:65001 /target:winexe /platform:anycpu /optimize+ /win32icon:EdgeFlow.ico /out:EdgeFlow-v1.1.2-desktop.exe /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:"%WPF%\UIAutomationClient.dll" /reference:"%WPF%\UIAutomationTypes.dll" /reference:"%WPF%\WindowsBase.dll" EdgeFlow.cs
  if errorlevel 1 (
    echo Build failed. Please copy the compiler error for troubleshooting.
      exit /b 1
  )
)
exit /b 0

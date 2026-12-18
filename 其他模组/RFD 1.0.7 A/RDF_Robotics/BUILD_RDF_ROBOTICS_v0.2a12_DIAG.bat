@echo off
setlocal
cd /d "%~dp0"
echo RDF Robotics v0.2a12-DIAG - animation selector diagnostic build
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0BUILD_RDF_ROBOTICS_v0.2a12_DIAG.ps1"
if errorlevel 1 (
  echo.
  echo BUILD FAILED. Please send this window's error text back into ChatGPT.
  pause
  exit /b 1
)
echo.
echo BUILD COMPLETE. Start RimWorld and run the two requested interaction tests.
pause

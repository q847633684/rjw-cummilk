@echo off
setlocal
cd /d "%~dp0"
echo RDF Robotics v0.2a11 - BodyType animation fix build
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0BUILD_RDF_ROBOTICS_v0.2a11.ps1"
if errorlevel 1 (
  echo.
  echo BUILD FAILED. Please copy this window's error text back into ChatGPT.
  pause
  exit /b 1
)
echo.
echo BUILD COMPLETE. You can now start RimWorld and test the Comfort Drone.
pause

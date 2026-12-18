@echo off
setlocal
cd /d "%~dp0"
title RDF Sperm Systems v0.1a16 - Full Rebrand

echo ============================================================
echo   RDF Sperm Systems v0.1a16 - FULL REBRAND
echo ============================================================
echo.
echo This launcher writes BUILD_LOG.txt and stays open.
echo Press any key to start.
pause >nul

echo Starting compiler... > BUILD_LOG.txt
call BUILD_CORE.bat >> BUILD_LOG.txt 2>&1
set "RC=%ERRORLEVEL%"

echo.
echo ==================== BUILD LOG ====================
type BUILD_LOG.txt
echo ===================================================
echo.
if "%RC%"=="0" (
  echo BUILD SUCCESSFUL.
) else (
  echo BUILD FAILED with exit code %RC%.
  echo Send BUILD_LOG.txt or a screenshot of this window.
)
echo.
pause
exit /b %RC%

@echo off
setlocal
cd /d "%~dp0"
title RDF Biomes Compiler

echo ============================================================
echo RDF BIOMES - COMPILER
echo ============================================================
echo.

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Build_RDF_Biomes.ps1"
set "RDF_EXIT=%ERRORLEVEL%"

echo.
if "%RDF_EXIT%"=="0" (
    echo ============================================================
    echo BUILD SUCCESSFUL
    echo ============================================================
) else (
    echo ============================================================
    echo BUILD FAILED - EXIT CODE %RDF_EXIT%
    echo ============================================================
)
echo.
echo The compiler window will stay open.
echo Send RDF_Biomes_BUILD_OUTPUT.log back for checking if needed.
echo.
pause
exit /b %RDF_EXIT%

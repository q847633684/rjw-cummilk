@echo off
setlocal
cd /d "%~dp0"
title RDF Genes - Compile

echo ============================================================
echo  RDF Genes - Apparel Hoarding Fix compiler
echo  RimWorld 1.6
echo ============================================================
echo.
echo Compiling RDFGenes.dll...
echo.

powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Compile.ps1"
set "EXITCODE=%ERRORLEVEL%"
echo.
if not "%EXITCODE%"=="0" (
  echo ============================================================
  echo  COMPILATION FAILED
  echo ============================================================
  echo.
  echo Please send Compile.log from this folder to ChatGPT.
) else (
  echo ============================================================
  echo  SUCCESS - RDFGenes.dll compiled successfully
  echo ============================================================
  echo.
  echo The new DLL is already in:
  echo Modules\Genes\Base\Assemblies\RDFGenes.dll
)
echo.
pause
exit /b %EXITCODE%

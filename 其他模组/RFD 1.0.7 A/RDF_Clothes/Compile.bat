@echo off
setlocal
cd /d "%~dp0"
echo ============================================================
echo  RDF Clothes - DollMaskGag compiler v3
echo ============================================================
echo.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Compile.ps1"
set "EXITCODE=%ERRORLEVEL%"
echo.
if not "%EXITCODE%"=="0" (
  echo Compilation FAILED. See Compile.log in this folder.
  echo Upload Compile.log if you want me to inspect the error.
) else (
  echo Compilation finished successfully.
  echo RDF.Clothes.dll was written to Modules\Clothes\Base\Assemblies.
)
echo.
echo This window will stay open until you press a key.
pause
exit /b %EXITCODE%

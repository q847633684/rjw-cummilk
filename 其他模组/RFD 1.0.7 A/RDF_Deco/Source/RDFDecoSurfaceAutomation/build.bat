@echo off
setlocal
cd /d "%~dp0"
echo Building RDF Deco surface automation for RimWorld 1.6...
dotnet build RDFDecoSurfaceAutomation.csproj -c Release
if errorlevel 1 (
  echo.
  echo BUILD FAILED.
  echo If RimWorld is installed somewhere else, run:
  echo dotnet build RDFDecoSurfaceAutomation.csproj -c Release -p:RimWorldManagedDir="D:\Your\RimWorld\RimWorldWin64_Data\Managed"
  pause
  exit /b 1
)
echo.
echo BUILD OK. RDFDecoSurfaceAutomation.dll was copied into ..\..\1.6\Assemblies
pause

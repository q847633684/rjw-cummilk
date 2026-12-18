@echo off
setlocal EnableExtensions EnableDelayedExpansion
cd /d "%~dp0"
title RDF Furniture - Vacuum Bed Render Crash Fix

echo ============================================================
echo   RDF Furniture - Vacuum Bed Render Crash Fix
echo   RimWorld 1.6 safe sleeper-render rebuild
echo ============================================================
echo.
echo IMPORTANT: Close RimWorld before compiling.
echo.

set "GAME="
if exist "C:\Program Files (x86)\Steam\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll" set "GAME=C:\Program Files (x86)\Steam\steamapps\common\RimWorld"
if not defined GAME if exist "C:\Program Files\Steam\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll" set "GAME=C:\Program Files\Steam\steamapps\common\RimWorld"
if defined GAME goto FOUND_GAME

echo RimWorld was not found in the default Steam location.
echo Example: D:\SteamLibrary\steamapps\common\RimWorld
set /p "GAME=RimWorld folder: "

:FOUND_GAME
set "MANAGED=!GAME!\RimWorldWin64_Data\Managed"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "!CSC!" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
set "NETSTANDARD=!MANAGED!\netstandard.dll"
if not exist "!NETSTANDARD!" if exist "!MANAGED!\Facades\netstandard.dll" set "NETSTANDARD=!MANAGED!\Facades\netstandard.dll"

if not exist "!CSC!" goto CSC_ERROR
if not exist "!MANAGED!\Assembly-CSharp.dll" goto GAME_ERROR
if not exist "!MANAGED!\UnityEngine.dll" goto GAME_ERROR
if not exist "!MANAGED!\UnityEngine.CoreModule.dll" goto GAME_ERROR
if not exist "!MANAGED!\UnityEngine.IMGUIModule.dll" goto GAME_ERROR
if not exist "!MANAGED!\UnityEngine.TextRenderingModule.dll" goto GAME_ERROR
if not exist "!MANAGED!\Unity.Mathematics.dll" goto GAME_ERROR
if not exist "!NETSTANDARD!" goto GAME_ERROR
if not exist "Source\Furniture\VacuumBedV2.cs" goto SOURCE_ERROR

set "OUT=Modules\Furniture\Base\Assemblies\RDFFurniture.dll"
set "NEW=Modules\Furniture\Base\Assemblies\RDFFurniture.NEW.dll"
set "BAK=Modules\Furniture\Base\Assemblies\RDFFurniture.PRE_VACUUMBED_RENDER_FIX.dll"

if not exist "Modules\Furniture\Base\Assemblies" mkdir "Modules\Furniture\Base\Assemblies"
if exist "!NEW!" del /q "!NEW!"
if exist "!OUT!" copy /y "!OUT!" "!BAK!" >nul

echo RimWorld : !GAME!
echo Compiler : !CSC!
echo Output   : !OUT!
echo.
echo Compiling fixed base Furniture DLL...
echo.

"!CSC!" /nologo /target:library /optimize+ ^
 /out:"!NEW!" ^
 /reference:"!NETSTANDARD!" ^
 /reference:"!MANAGED!\Assembly-CSharp.dll" ^
 /reference:"!MANAGED!\UnityEngine.dll" ^
 /reference:"!MANAGED!\UnityEngine.CoreModule.dll" ^
 /reference:"!MANAGED!\UnityEngine.IMGUIModule.dll" ^
 /reference:"!MANAGED!\UnityEngine.TextRenderingModule.dll" ^
 /reference:"!MANAGED!\Unity.Mathematics.dll" ^
 "Source\Furniture\VacuumBedV2.cs" ^
 "Source\Furniture\CompVacuumMembrane.cs" ^
 "Source\Furniture\VacuumMoodSystem.cs" ^
 "Source\Furniture\VacuumRenderNormalization.cs" ^
 "Source\Furniture\VacuumPawnOverlay.cs" ^
 "Source\Furniture\VacuumCube.cs" ^
 "Source\Furniture\LatexPool.cs" ^
 "Source\Furniture\LatexHotTub.cs" ^
 "Source\Furniture\DisplayPod.cs" ^
 "Source\Furniture\LatexCoating.cs" ^
 "Source\Furniture\LatexCoatingMood.cs" ^
 "Source\Furniture\LatexCoatingRender.cs" ^
 "Source\Furniture\CoatingDeconGate.cs" ^
 "Source\Furniture\BindingRubberRender.cs" ^
 "Source\Furniture\CaptureSinkhole.cs" ^
 "Source\Furniture\ConstrainingDollCoating.cs" ^
 "Source\Furniture\RDFTurrets.cs" ^
 "Source\Furniture\DollSealingTrap.cs"

if errorlevel 1 goto BUILD_ERROR
if not exist "!NEW!" goto BUILD_ERROR

move /y "!NEW!" "!OUT!" >nul
if errorlevel 1 goto BUILD_ERROR

echo.
echo ============================================================
echo BUILD SUCCESSFUL
echo ============================================================
echo Updated:
echo   !OUT!
echo Backup:
echo   !BAK!
echo.
echo Fix active:
echo   - Vanilla renders sleepers exactly once.
echo   - Vacuum bed no longer recursively calls pawn rendering.
echo   - RDF taut membrane remains enabled.
echo.
pause
exit /b 0

:CSC_ERROR
echo ERROR: Windows C# compiler csc.exe was not found.
goto FAIL
:GAME_ERROR
echo ERROR: RimWorld managed assemblies were not found in:
echo !MANAGED!
goto FAIL
:SOURCE_ERROR
echo ERROR: Source\Furniture\VacuumBedV2.cs was not found.
goto FAIL
:BUILD_ERROR
if exist "!NEW!" del /q "!NEW!"
echo ERROR: Compilation failed. Active runtime DLL was not replaced.
echo Backup (if present): !BAK!
:FAIL
echo.
echo BUILD FAILED
pause
exit /b 1

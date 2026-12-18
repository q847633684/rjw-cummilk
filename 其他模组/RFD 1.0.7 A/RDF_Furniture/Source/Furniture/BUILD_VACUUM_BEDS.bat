@echo off
setlocal EnableExtensions EnableDelayedExpansion
cd /d "%~dp0"

title RDF Furniture v1.0 RC1 p11

echo ============================================================
echo   Rubber Doll Factory - Furniture
echo   Furniture compiler v1.0 RC1 p11
echo ============================================================
echo.
echo This window will stay open so you can see any errors.
echo.
pause

set "GAME="

if exist "C:\Program Files (x86)\Steam\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll" set "GAME=C:\Program Files (x86)\Steam\steamapps\common\RimWorld"
if not defined GAME if exist "C:\Program Files\Steam\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll" set "GAME=C:\Program Files\Steam\steamapps\common\RimWorld"

if defined GAME goto FOUND_GAME

echo RimWorld was not found in the default Steam location.
echo.
echo Paste your RimWorld installation folder below.
echo Example:
echo D:\SteamLibrary\steamapps\common\RimWorld
echo.
set /p "GAME=RimWorld folder: "

:FOUND_GAME
set "MANAGED=!GAME!\RimWorldWin64_Data\Managed"
set "LOCALMODS=!GAME!\Mods"
set "WORKSHOP=!GAME!\..\..\workshop\content\294100"

echo.
echo Using RimWorld:
echo !GAME!
echo.

if not exist "!MANAGED!\Assembly-CSharp.dll" goto GAME_ERROR
if not exist "!MANAGED!\UnityEngine.dll" goto GAME_ERROR
if not exist "!MANAGED!\UnityEngine.CoreModule.dll" goto GAME_ERROR
if not exist "!MANAGED!\UnityEngine.IMGUIModule.dll" goto IMGUI_ERROR
if not exist "!MANAGED!\UnityEngine.TextRenderingModule.dll" goto TEXTRENDERING_ERROR
if not exist "!MANAGED!\Unity.Mathematics.dll" goto MATHEMATICS_ERROR

set "NETSTANDARD=!MANAGED!\netstandard.dll"
if not exist "!NETSTANDARD!" if exist "!MANAGED!\Facades\netstandard.dll" set "NETSTANDARD=!MANAGED!\Facades\netstandard.dll"
if not exist "!NETSTANDARD!" goto NETSTANDARD_ERROR

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "!CSC!" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "!CSC!" goto CSC_ERROR

if not exist "..\Assemblies" mkdir "..\Assemblies"
if not exist "..\1.6\Integrations\RJW\Assemblies" mkdir "..\1.6\Integrations\RJW\Assemblies"
if not exist "..\1.6\Integrations\Onahole\Assemblies" mkdir "..\1.6\Integrations\Onahole\Assemblies"
if not exist "..\1.6\Integrations\SizedApparel\Assemblies" mkdir "..\1.6\Integrations\SizedApparel\Assemblies"
if not exist "..\1.6\Integrations\DBH\Assemblies" mkdir "..\1.6\Integrations\DBH\Assemblies"

rem Never leave old conditional DLLs behind after a failed rebuild.
if exist "..\1.6\Integrations\RJW\Assemblies\RDFFurniture_RJW.dll" del /q "..\1.6\Integrations\RJW\Assemblies\RDFFurniture_RJW.dll"
if exist "..\1.6\Integrations\Onahole\Assemblies\RDFFurniture_Onahole.dll" del /q "..\1.6\Integrations\Onahole\Assemblies\RDFFurniture_Onahole.dll"
if exist "..\1.6\Integrations\SizedApparel\Assemblies\RDFFurniture_SizedApparel.dll" del /q "..\1.6\Integrations\SizedApparel\Assemblies\RDFFurniture_SizedApparel.dll"
if exist "..\1.6\Integrations\DBH\Assemblies\RDFFurniture_DBH.dll" del /q "..\1.6\Integrations\DBH\Assemblies\RDFFurniture_DBH.dll"

echo Compiler:
echo !CSC!
echo.
echo netstandard reference:
echo !NETSTANDARD!
echo.
echo Compiling RDFFurniture.dll...
echo.

"!CSC!" /nologo /target:library /optimize+ ^
 /out:"..\Assemblies\RDFFurniture.dll" ^
 /reference:"!NETSTANDARD!" ^
 /reference:"!MANAGED!\Assembly-CSharp.dll" ^
 /reference:"!MANAGED!\UnityEngine.dll" ^
 /reference:"!MANAGED!\UnityEngine.CoreModule.dll" ^
 /reference:"!MANAGED!\UnityEngine.IMGUIModule.dll" ^
 /reference:"!MANAGED!\UnityEngine.TextRenderingModule.dll" ^
 /reference:"!MANAGED!\Unity.Mathematics.dll" ^
 "VacuumBedV2.cs" "CompVacuumMembrane.cs" "VacuumMoodSystem.cs" "VacuumRenderNormalization.cs" "VacuumPawnOverlay.cs" "VacuumCube.cs" "LatexPool.cs" "LatexHotTub.cs" "DisplayPod.cs" "LatexCoating.cs" "LatexCoatingMood.cs" "LatexCoatingRender.cs" "CoatingDeconGate.cs" "BindingRubberRender.cs" "CaptureSinkhole.cs" "ConstrainingDollCoating.cs" "RDFTurrets.cs" "DollSealingTrap.cs"

if errorlevel 1 goto BUILD_ERROR
if not exist "..\Assemblies\RDFFurniture.dll" goto BUILD_ERROR

echo.
echo Base Furniture DLL compiled successfully.
echo Searching installed mods for RJW / Onahole / Harmony references...
echo.

set "RJW_DLL="
set "ONAHOLE_DLL="
set "HARMONY_DLL="
set "SIZEDAPPAREL_DLL="
set "DBH_DLL="

rem Find actual installed assembly references, not copies buried in Source/bin/obj.
rem Prefer a RimWorld 1.6 Assemblies path when one exists, then any Assemblies
rem path, then a clean non-source fallback.
call :FIND_REFERENCE "RJW.dll" RJW_DLL
call :FIND_REFERENCE "RJW_Onahole.dll" ONAHOLE_DLL
call :FIND_REFERENCE "0Harmony.dll" HARMONY_DLL
call :FIND_REFERENCE "SizedApparelforRJW.dll" SIZEDAPPAREL_DLL
call :FIND_REFERENCE "BadHygiene.dll" DBH_DLL

if not defined RJW_DLL goto RJW_REFERENCE_ERROR
if not defined ONAHOLE_DLL goto ONAHOLE_REFERENCE_ERROR
if not defined HARMONY_DLL goto HARMONY_REFERENCE_ERROR

echo RJW:
echo !RJW_DLL!
echo.
echo Onahole:
echo !ONAHOLE_DLL!
echo.
echo Harmony:
echo !HARMONY_DLL!
echo.
if defined SIZEDAPPAREL_DLL (
  echo Sized Apparel:
  echo !SIZEDAPPAREL_DLL!
) else (
  echo Sized Apparel: not found - anatomy coating bridge will be skipped.
)
if defined DBH_DLL (
  echo DBH:
  echo !DBH_DLL!
) else (
  echo DBH: not found - normal shower coating rinse bridge will be skipped.
)
echo.
echo Compiling conditional RDF RJW coating immunity integration...
echo.

"!CSC!" /nologo /target:library /optimize+ ^
 /out:"..\1.6\Integrations\RJW\Assemblies\RDFFurniture_RJW.dll" ^
 /reference:"!NETSTANDARD!" ^
 /reference:"!MANAGED!\Assembly-CSharp.dll" ^
 /reference:"!MANAGED!\UnityEngine.dll" ^
 /reference:"!MANAGED!\UnityEngine.CoreModule.dll" ^
 /reference:"..\Assemblies\RDFFurniture.dll" ^
 /reference:"!HARMONY_DLL!" ^
 "RJWCoatingIntegration.cs"

if errorlevel 1 goto BUILD_ERROR
if not exist "..\1.6\Integrations\RJW\Assemblies\RDFFurniture_RJW.dll" goto BUILD_ERROR

echo.
echo RJW coating immunity integration compiled successfully.
echo.
if not defined SIZEDAPPAREL_DLL goto SKIP_SIZEDAPPAREL

echo Compiling optional Sized Apparel coating anatomy integration...
echo.

"!CSC!" /nologo /target:library /optimize+ ^
 /out:"..\1.6\Integrations\SizedApparel\Assemblies\RDFFurniture_SizedApparel.dll" ^
 /reference:"!NETSTANDARD!" ^
 /reference:"!MANAGED!\Assembly-CSharp.dll" ^
 /reference:"!MANAGED!\UnityEngine.dll" ^
 /reference:"!MANAGED!\UnityEngine.CoreModule.dll" ^
 /reference:"..\Assemblies\RDFFurniture.dll" ^
 /reference:"!RJW_DLL!" ^
 /reference:"!HARMONY_DLL!" ^
 /reference:"!SIZEDAPPAREL_DLL!" ^
 "SizedApparelCoatingIntegration.cs"

if errorlevel 1 goto BUILD_ERROR
if not exist "..\1.6\Integrations\SizedApparel\Assemblies\RDFFurniture_SizedApparel.dll" goto BUILD_ERROR

echo Sized Apparel coating anatomy integration compiled successfully.

:SKIP_SIZEDAPPAREL
echo.
if not defined DBH_DLL goto SKIP_DBH
echo Compiling optional Dubs Bad Hygiene normal-shower coating rinse integration...
echo.

"!CSC!" /nologo /target:library /optimize+ ^
 /out:"..\1.6\Integrations\DBH\Assemblies\RDFFurniture_DBH.dll" ^
 /reference:"!NETSTANDARD!" ^
 /reference:"!MANAGED!\Assembly-CSharp.dll" ^
 /reference:"!MANAGED!\UnityEngine.dll" ^
 /reference:"!MANAGED!\UnityEngine.CoreModule.dll" ^
 /reference:"..\Assemblies\RDFFurniture.dll" ^
 /reference:"!HARMONY_DLL!" ^
 /reference:"!DBH_DLL!" ^
 "DBHCoatingIntegration.cs"

if errorlevel 1 goto BUILD_ERROR
if not exist "..\1.6\Integrations\DBH\Assemblies\RDFFurniture_DBH.dll" goto BUILD_ERROR
echo DBH shower coating-rinse integration compiled successfully.

:SKIP_DBH
echo.
echo Coating face compatibility uses a self-contained head-texture cutout.
echo No Facial Animation assembly or render-node patch is linked.
echo.
echo Compiling conditional RDF Onahole integration...
echo.

"!CSC!" /nologo /target:library /optimize+ ^
 /out:"..\1.6\Integrations\Onahole\Assemblies\RDFFurniture_Onahole.dll" ^
 /reference:"!NETSTANDARD!" ^
 /reference:"!MANAGED!\Assembly-CSharp.dll" ^
 /reference:"!MANAGED!\UnityEngine.dll" ^
 /reference:"!MANAGED!\UnityEngine.CoreModule.dll" ^
 /reference:"!MANAGED!\UnityEngine.IMGUIModule.dll" ^
 /reference:"!MANAGED!\UnityEngine.TextRenderingModule.dll" ^
 /reference:"!MANAGED!\Unity.Mathematics.dll" ^
 /reference:"..\Assemblies\RDFFurniture.dll" ^
 /reference:"!RJW_DLL!" ^
 /reference:"!ONAHOLE_DLL!" ^
 /reference:"!HARMONY_DLL!" ^
 "OnaholeIntegration.cs"

if errorlevel 1 goto BUILD_ERROR
if not exist "..\1.6\Integrations\Onahole\Assemblies\RDFFurniture_Onahole.dll" goto BUILD_ERROR

echo.
echo Verified conditional integration DLL exists and will be loaded from the v1.6 Onahole folder.
echo.
echo ============================================================
echo BUILD SUCCESSFUL
echo ============================================================
echo.
echo Created:
echo %~dp0..\Assemblies\RDFFurniture.dll
echo %~dp0..\1.6\Integrations\RJW\Assemblies\RDFFurniture_RJW.dll
echo %~dp0..\1.6\Integrations\Onahole\Assemblies\RDFFurniture_Onahole.dll
if defined SIZEDAPPAREL_DLL echo %~dp0..\1.6\Integrations\SizedApparel\Assemblies\RDFFurniture_SizedApparel.dll
if defined DBH_DLL echo %~dp0..\1.6\Integrations\DBH\Assemblies\RDFFurniture_DBH.dll
echo.
echo RDF Furniture v1.0 RC1 p11 compiled successfully.
echo Core furniture, recreation, production, security, RDF research, and Latex construction integration are included.
echo Optional RJW, Onahole, Sized Apparel, and DBH integration DLLs are built only when their dependencies are found.
echo.
pause
exit /b 0

:FIND_REFERENCE
set "FIND_NAME=%~1"
set "FIND_PREFERRED="
set "FIND_ASSEMBLIES="
set "FIND_FALLBACK="

for %%R in ("!LOCALMODS!" "!WORKSHOP!") do (
  if exist "%%~R" (
    for /f "delims=" %%F in ('dir /s /b /a:-d "%%~R\!FIND_NAME!" 2^>nul') do (
      set "CAND=%%~fF"
      set "BAD_CAND="
      if /I not "!CAND:\Source\=!"=="!CAND!" set "BAD_CAND=1"
      if /I not "!CAND:\bin\=!"=="!CAND!" set "BAD_CAND=1"
      if /I not "!CAND:\obj\=!"=="!CAND!" set "BAD_CAND=1"

      if not defined BAD_CAND (
        if not defined FIND_FALLBACK set "FIND_FALLBACK=!CAND!"
        if /I not "!CAND:\Assemblies\=!"=="!CAND!" if not defined FIND_ASSEMBLIES set "FIND_ASSEMBLIES=!CAND!"
        if /I not "!CAND:\1.6\=!"=="!CAND!" if /I not "!CAND:\Assemblies\=!"=="!CAND!" if not defined FIND_PREFERRED set "FIND_PREFERRED=!CAND!"
      )
    )
  )
)

if defined FIND_PREFERRED (
  set "%~2=!FIND_PREFERRED!"
) else if defined FIND_ASSEMBLIES (
  set "%~2=!FIND_ASSEMBLIES!"
) else if defined FIND_FALLBACK (
  set "%~2=!FIND_FALLBACK!"
)
exit /b 0

:RJW_REFERENCE_ERROR
echo.
echo ============================================================
echo ERROR: RJW.dll was not found in your installed mods.
echo ============================================================
echo RDF Furniture source build uses installed RimJobWorld for its optional RJW/Onahole integrations.
echo Searched:
echo !LOCALMODS!
echo !WORKSHOP!
echo.
pause
exit /b 1

:ONAHOLE_REFERENCE_ERROR
echo.
echo ============================================================
echo ERROR: RJW_Onahole.dll was not found in your installed mods.
echo ============================================================
echo RDF Furniture source build uses installed RimJobWorld - Onahole Extension for its optional Onahole integration.
echo Searched:
echo !LOCALMODS!
echo !WORKSHOP!
echo.
pause
exit /b 1

:HARMONY_REFERENCE_ERROR
echo.
echo ============================================================
echo ERROR: 0Harmony.dll was not found in your installed mods.
echo ============================================================
echo Harmony is already a dependency of RJW/Onahole, but the compiler must locate its DLL.
echo Searched:
echo !LOCALMODS!
echo !WORKSHOP!
echo.
pause
exit /b 1

:GAME_ERROR
echo.
echo ============================================================
echo ERROR: RimWorld assemblies were not found.
echo ============================================================
echo Expected folder:
echo !MANAGED!
echo.
pause
exit /b 1

:NETSTANDARD_ERROR
echo.
echo ============================================================
echo ERROR: netstandard.dll was not found.
echo ============================================================
echo Looked for:
echo !MANAGED!\netstandard.dll
echo !MANAGED!\Facades\netstandard.dll
echo.
pause
exit /b 1

:IMGUI_ERROR
echo.
echo ============================================================
echo ERROR: UnityEngine.IMGUIModule.dll was not found.
echo ============================================================
echo Expected file:
echo !MANAGED!\UnityEngine.IMGUIModule.dll
echo.
pause
exit /b 1

:TEXTRENDERING_ERROR
echo.
echo ============================================================
echo ERROR: UnityEngine.TextRenderingModule.dll was not found.
echo ============================================================
echo Expected file:
echo !MANAGED!\UnityEngine.TextRenderingModule.dll
echo.
pause
exit /b 1

:MATHEMATICS_ERROR
echo.
echo ============================================================
echo ERROR: Unity.Mathematics.dll was not found.
echo ============================================================
echo Expected file:
echo !MANAGED!\Unity.Mathematics.dll
echo.
pause
exit /b 1

:CSC_ERROR
echo.
echo ============================================================
echo ERROR: Windows C# compiler was not found.
echo ============================================================
echo.
pause
exit /b 1

:BUILD_ERROR
echo.
echo ============================================================
echo BUILD FAILED
echo ============================================================
echo.
echo Please send me a screenshot of ALL compiler errors above.
echo.
pause
exit /b 1

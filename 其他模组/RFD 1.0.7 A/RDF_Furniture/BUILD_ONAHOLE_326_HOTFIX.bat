@echo off
setlocal EnableExtensions EnableDelayedExpansion
cd /d "%~dp0"
title RDF Furniture - Onahole 3.2.6 Hotfix Builder

echo ============================================================
echo   RDF Furniture - RJW Onahole 3.2.6 Hotfix Builder
echo ============================================================
echo.

set "GAME="
if exist "C:\Program Files (x86)\Steam\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll" set "GAME=C:\Program Files (x86)\Steam\steamapps\common\RimWorld"
if not defined GAME if exist "C:\Program Files\Steam\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll" set "GAME=C:\Program Files\Steam\steamapps\common\RimWorld"
if defined GAME goto FOUND_GAME

echo RimWorld was not found in the default Steam location.
set /p "GAME=Paste your RimWorld installation folder: "

:FOUND_GAME
set "MANAGED=!GAME!\RimWorldWin64_Data\Managed"
set "LOCALMODS=!GAME!\Mods"
set "WORKSHOP=!GAME!\..\..\workshop\content\294100"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "!CSC!" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
set "NETSTANDARD=!MANAGED!\netstandard.dll"
if not exist "!NETSTANDARD!" if exist "!MANAGED!\Facades\netstandard.dll" set "NETSTANDARD=!MANAGED!\Facades\netstandard.dll"

if not exist "!CSC!" goto CSC_ERROR
if not exist "!MANAGED!\Assembly-CSharp.dll" goto GAME_ERROR
if not exist "!NETSTANDARD!" goto GAME_ERROR
if not exist "Modules\Furniture\Base\Assemblies\RDFFurniture.dll" goto BASE_ERROR
if not exist "Source\Furniture\OnaholeIntegration.cs" goto SOURCE_ERROR

set "RJW_DLL="
set "ONAHOLE_DLL="
set "HARMONY_DLL="
call :FIND_REFERENCE "RJW.dll" RJW_DLL
call :FIND_REFERENCE "RJW_Onahole.dll" ONAHOLE_DLL
call :FIND_REFERENCE "0Harmony.dll" HARMONY_DLL

if not defined RJW_DLL goto RJW_ERROR
if not defined ONAHOLE_DLL goto ONAHOLE_ERROR
if not defined HARMONY_DLL goto HARMONY_ERROR

echo RimWorld : !GAME!
echo RJW      : !RJW_DLL!
echo Onahole  : !ONAHOLE_DLL!
echo Harmony  : !HARMONY_DLL!
echo.
echo IMPORTANT: The hotfix targets RJW Onahole 3.2.6. Remove duplicate/older

echo RJW_Onahole.dll copies from active Mods before testing.
echo.

for %%D in ("Modules\Furniture\Integrations\Onahole\Assemblies\RDFFurniture_Onahole.dll") do if not exist "%%~dpD" mkdir "%%~dpD"
if exist "Modules\Furniture\Integrations\Onahole\Assemblies\RDFFurniture_Onahole.dll" copy /y "Modules\Furniture\Integrations\Onahole\Assemblies\RDFFurniture_Onahole.dll" "Modules\Furniture\Integrations\Onahole\Assemblies\RDFFurniture_Onahole.dll.pre_326_hotfix.bak" >nul

echo Compiling hotfix bridge...
"!CSC!" /nologo /target:library /optimize+ ^
 /out:"Modules\Furniture\Integrations\Onahole\Assemblies\RDFFurniture_Onahole.dll" ^
 /reference:"!NETSTANDARD!" ^
 /reference:"!MANAGED!\Assembly-CSharp.dll" ^
 /reference:"!MANAGED!\UnityEngine.dll" ^
 /reference:"!MANAGED!\UnityEngine.CoreModule.dll" ^
 /reference:"!MANAGED!\UnityEngine.IMGUIModule.dll" ^
 /reference:"!MANAGED!\UnityEngine.TextRenderingModule.dll" ^
 /reference:"!MANAGED!\Unity.Mathematics.dll" ^
 /reference:"Modules\Furniture\Base\Assemblies\RDFFurniture.dll" ^
 /reference:"!RJW_DLL!" ^
 /reference:"!ONAHOLE_DLL!" ^
 /reference:"!HARMONY_DLL!" ^
 "Source\Furniture\OnaholeIntegration.cs"

if errorlevel 1 goto BUILD_ERROR
if not exist "Modules\Furniture\Integrations\Onahole\Assemblies\RDFFurniture_Onahole.dll" goto BUILD_ERROR

echo.
echo ============================================================
echo BUILD SUCCESSFUL

echo Updated: Modules\Furniture\Integrations\Onahole\Assemblies\RDFFurniture_Onahole.dll
echo ============================================================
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
        if /I not "!CAND:\1.6\Assemblies\=!"=="!CAND!" if not defined FIND_PREFERRED set "FIND_PREFERRED=!CAND!"
        if /I not "!CAND:\Versions\1.6\Assemblies\=!"=="!CAND!" set "FIND_PREFERRED=!CAND!"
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


:GAME_ERROR
echo ERROR: RimWorld managed assemblies were not found in !MANAGED!.
goto FAIL
:CSC_ERROR
echo ERROR: Windows C# compiler csc.exe was not found.
goto FAIL
:BASE_ERROR
echo ERROR: Required RDF base DLL missing: Modules\Furniture\Base\Assemblies\RDFFurniture.dll
goto FAIL
:SOURCE_ERROR
echo ERROR: Hotfix source missing: Source\Furniture\OnaholeIntegration.cs
goto FAIL
:RJW_ERROR
echo ERROR: RJW.dll was not found in active local/workshop mods.
goto FAIL
:ONAHOLE_ERROR
echo ERROR: RJW_Onahole.dll was not found in active local/workshop mods.
goto FAIL
:HARMONY_ERROR
echo ERROR: 0Harmony.dll was not found in active local/workshop mods.
goto FAIL
:BUILD_ERROR
echo ERROR: Compilation failed. The previous DLL backup is still beside the target as .pre_326_hotfix.bak.
:FAIL
echo.
echo BUILD FAILED
pause
exit /b 1

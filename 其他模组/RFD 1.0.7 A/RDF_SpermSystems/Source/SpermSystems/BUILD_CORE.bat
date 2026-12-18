@echo off
setlocal EnableExtensions EnableDelayedExpansion
cd /d "%~dp0"

echo ============================================================
echo   Rubber Doll Factory - Sperm Systems TEST v0.1a16
echo   full terminology / resource rebrand
echo ============================================================
echo.

set "GAME="
if exist "C:\Program Files (x86)\Steam\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll" set "GAME=C:\Program Files (x86)\Steam\steamapps\common\RimWorld"
if not defined GAME if exist "C:\Program Files\Steam\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll" set "GAME=C:\Program Files\Steam\steamapps\common\RimWorld"
if defined GAME goto FOUND_GAME

echo RimWorld was not found in the default Steam location.
echo Paste your RimWorld installation folder below.
echo Example: D:\SteamLibrary\steamapps\common\RimWorld
set /p "GAME=RimWorld folder: "

:FOUND_GAME
set "MANAGED=!GAME!\RimWorldWin64_Data\Managed"
set "LOCALMODS=!GAME!\Mods"
set "WORKSHOP=!GAME!\..\..\workshop\content\294100"

if not exist "!MANAGED!\Assembly-CSharp.dll" goto GAME_ERROR
if not exist "!MANAGED!\UnityEngine.dll" goto GAME_ERROR
if not exist "!MANAGED!\UnityEngine.CoreModule.dll" goto GAME_ERROR
if not exist "!MANAGED!\UnityEngine.IMGUIModule.dll" goto GAME_ERROR
if not exist "!MANAGED!\UnityEngine.TextRenderingModule.dll" goto GAME_ERROR
if not exist "!MANAGED!\Unity.Mathematics.dll" goto MATH_ERROR

set "NETSTANDARD=!MANAGED!\netstandard.dll"
if not exist "!NETSTANDARD!" if exist "!MANAGED!\Facades\netstandard.dll" set "NETSTANDARD=!MANAGED!\Facades\netstandard.dll"
if not exist "!NETSTANDARD!" goto NETSTANDARD_ERROR

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "!CSC!" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "!CSC!" goto CSC_ERROR

if not exist "..\Assemblies" mkdir "..\Assemblies"
if not exist "..\1.6\Integrations\Autofeed\Assemblies" mkdir "..\1.6\Integrations\Autofeed\Assemblies"
if not exist "..\1.6\Integrations\Shower\Assemblies" mkdir "..\1.6\Integrations\Shower\Assemblies"
if not exist "..\1.6\Integrations\RJW\Assemblies" mkdir "..\1.6\Integrations\RJW\Assemblies"
if not exist "..\1.6\Integrations\NLFacial\Assemblies" mkdir "..\1.6\Integrations\NLFacial\Assemblies"

rem Remove both the old Cream DLL names and the new Sperm DLL names.
for %%F in (
 "..\Assemblies\RDFCreamSystems.dll"
 "..\Assemblies\RDFSpermSystems.dll"
 "..\1.6\Integrations\Autofeed\Assemblies\RDFCreamSystems_Autofeed.dll"
 "..\1.6\Integrations\Autofeed\Assemblies\RDFSpermSystems_Autofeed.dll"
 "..\1.6\Integrations\Shower\Assemblies\RDFCreamSystems_Shower.dll"
 "..\1.6\Integrations\Shower\Assemblies\RDFSpermSystems_Shower.dll"
 "..\1.6\Integrations\RJW\Assemblies\RDFCreamSystems_RJW.dll"
 "..\1.6\Integrations\RJW\Assemblies\RDFSpermSystems_RJW.dll"
 "..\1.6\Integrations\NLFacial\Assemblies\RDFCreamSystems_NLFacial.dll"
 "..\1.6\Integrations\NLFacial\Assemblies\RDFSpermSystems_NLFacial.dll"
) do if exist "%%~F" del /q "%%~F"

echo Using RimWorld: !GAME!
echo Compiler: !CSC!
echo.
echo Compiling RDFSpermSystems.dll...
echo.

"!CSC!" /nologo /target:library /optimize+ ^
 /out:"..\Assemblies\RDFSpermSystems.dll" ^
 /reference:"!NETSTANDARD!" ^
 /reference:"!MANAGED!\Assembly-CSharp.dll" ^
 /reference:"!MANAGED!\UnityEngine.dll" ^
 /reference:"!MANAGED!\UnityEngine.CoreModule.dll" ^
 /reference:"!MANAGED!\UnityEngine.IMGUIModule.dll" ^
 /reference:"!MANAGED!\UnityEngine.TextRenderingModule.dll" ^
 /reference:"!MANAGED!\Unity.Mathematics.dll" ^
 "RDFSpermSystems.cs"

if errorlevel 1 goto BUILD_ERROR
if not exist "..\Assemblies\RDFSpermSystems.dll" goto BUILD_ERROR

echo.
echo Base Sperm Systems DLL compiled successfully.
echo Searching installed mods for Harmony...
echo.

set "HARMONY_DLL="
call :FIND_REFERENCE "0Harmony.dll" HARMONY_DLL
if not defined HARMONY_DLL goto HARMONY_ERROR

echo Harmony:
echo !HARMONY_DLL!

echo.
echo Compiling targeted feeding-machine autofeed integration...
echo.

"!CSC!" /nologo /target:library /optimize+ ^
 /out:"..\1.6\Integrations\Autofeed\Assemblies\RDFSpermSystems_Autofeed.dll" ^
 /reference:"!NETSTANDARD!" ^
 /reference:"!MANAGED!\Assembly-CSharp.dll" ^
 /reference:"!MANAGED!\UnityEngine.dll" ^
 /reference:"!MANAGED!\UnityEngine.CoreModule.dll" ^
 /reference:"..\Assemblies\RDFSpermSystems.dll" ^
 /reference:"!HARMONY_DLL!" ^
 "SpermAutoFeedingIntegration.cs"

if errorlevel 1 goto BUILD_ERROR
if not exist "..\1.6\Integrations\Autofeed\Assemblies\RDFSpermSystems_Autofeed.dll" goto BUILD_ERROR

echo Autofeed integration DLL compiled successfully.

echo.
echo Compiling targeted shower integration...
echo.

"!CSC!" /nologo /target:library /optimize+ ^
 /out:"..\1.6\Integrations\Shower\Assemblies\RDFSpermSystems_Shower.dll" ^
 /reference:"!NETSTANDARD!" ^
 /reference:"!MANAGED!\Assembly-CSharp.dll" ^
 /reference:"!MANAGED!\UnityEngine.dll" ^
 /reference:"!MANAGED!\UnityEngine.CoreModule.dll" ^
 /reference:"!MANAGED!\Unity.Mathematics.dll" ^
 /reference:"..\Assemblies\RDFSpermSystems.dll" ^
 /reference:"!HARMONY_DLL!" ^
 "ShowerSpermIntegration.cs"

if errorlevel 1 goto BUILD_ERROR
if not exist "..\1.6\Integrations\Shower\Assemblies\RDFSpermSystems_Shower.dll" goto BUILD_ERROR

echo Shower integration DLL compiled successfully.

echo.
echo Compiling optional NL Facial Animation bridge...
echo.

"!CSC!" /nologo /target:library /optimize+ ^
 /out:"..\1.6\Integrations\NLFacial\Assemblies\RDFSpermSystems_NLFacial.dll" ^
 /reference:"!NETSTANDARD!" ^
 /reference:"!MANAGED!\Assembly-CSharp.dll" ^
 /reference:"!MANAGED!\UnityEngine.dll" ^
 /reference:"!MANAGED!\UnityEngine.CoreModule.dll" ^
 /reference:"..\Assemblies\RDFSpermSystems.dll" ^
 /reference:"!HARMONY_DLL!" ^
 "SpermNLFacialAnimationIntegration.cs"

if errorlevel 1 goto BUILD_ERROR
if not exist "..\1.6\Integrations\NLFacial\Assemblies\RDFSpermSystems_NLFacial.dll" goto BUILD_ERROR

echo NL Facial Animation integration DLL compiled successfully.

echo.
echo Compiling optional RJW completed-interaction production bridge...
echo.

"!CSC!" /nologo /target:library /optimize+ ^
 /out:"..\1.6\Integrations\RJW\Assemblies\RDFSpermSystems_RJW.dll" ^
 /reference:"!NETSTANDARD!" ^
 /reference:"!MANAGED!\Assembly-CSharp.dll" ^
 /reference:"!MANAGED!\UnityEngine.dll" ^
 /reference:"!MANAGED!\UnityEngine.CoreModule.dll" ^
 /reference:"!MANAGED!\Unity.Mathematics.dll" ^
 /reference:"..\Assemblies\RDFSpermSystems.dll" ^
 /reference:"!HARMONY_DLL!" ^
 "RJWSpermProduction.cs"

if errorlevel 1 goto BUILD_ERROR
if not exist "..\1.6\Integrations\RJW\Assemblies\RDFSpermSystems_RJW.dll" goto BUILD_ERROR

echo RJW integration DLL compiled successfully.
goto BUILD_OK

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

:BUILD_OK
echo.
echo ============================================================
echo BUILD SUCCESSFUL
echo ============================================================
echo Created core: %~dp0..\Assemblies\RDFSpermSystems.dll
echo Created autofeed: %~dp0..\1.6\Integrations\Autofeed\Assemblies\RDFSpermSystems_Autofeed.dll
echo Created shower: %~dp0..\1.6\Integrations\Shower\Assemblies\RDFSpermSystems_Shower.dll
echo Created NL Facial: %~dp0..\1.6\Integrations\NLFacial\Assemblies\RDFSpermSystems_NLFacial.dll
echo Created RJW: %~dp0..\1.6\Integrations\RJW\Assemblies\RDFSpermSystems_RJW.dll
exit /b 0

:GAME_ERROR
echo ERROR: Required RimWorld Managed assemblies were not found under: !MANAGED!
exit /b 11
:MATH_ERROR
echo ERROR: Unity.Mathematics.dll was not found in RimWorld Managed.
exit /b 12
:NETSTANDARD_ERROR
echo ERROR: netstandard.dll was not found in RimWorld Managed.
exit /b 13
:CSC_ERROR
echo ERROR: Windows C# compiler csc.exe was not found.
exit /b 14
:HARMONY_ERROR
echo ERROR: 0Harmony.dll was not found in installed Mods/Workshop.
exit /b 15
:BUILD_ERROR
echo.
echo ============================================================
echo BUILD FAILED
echo ============================================================
exit /b 20

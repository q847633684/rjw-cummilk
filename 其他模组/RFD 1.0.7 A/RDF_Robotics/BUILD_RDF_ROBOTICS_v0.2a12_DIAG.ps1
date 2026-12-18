param(
    [string]$RimWorldPath = "C:\Program Files (x86)\Steam\steamapps\common\RimWorld"
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
$Source = Join-Path $Root "Source\RDFRobotics\RDFRoboticsRJW.cs"
$Output = Join-Path $Root "Modules\Robotics\Base\Assemblies\RDFRobotics.dll"
$Managed = Join-Path $RimWorldPath "RimWorldWin64_Data\Managed"
$Mods = Join-Path $RimWorldPath "Mods"

Write-Host "RDF Robotics v0.2a12-DIAG build (BUILD3 reference mode)" -ForegroundColor Cyan
Write-Host "RimWorld: $RimWorldPath"

if (!(Test-Path $Source)) { throw "Source not found: $Source" }
if (!(Test-Path $Managed)) { throw "RimWorld Managed folder not found: $Managed" }
if (!(Test-Path $Mods)) { throw "RimWorld Mods folder not found: $Mods" }

$cscCandidates = @(
    "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
    "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
)
$csc = $cscCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (!$csc) { throw "C# compiler csc.exe not found in .NET Framework folders." }

$harmony = Get-ChildItem -Path $Mods -Filter "0Harmony.dll" -File -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
$rjw = Get-ChildItem -Path $Mods -Filter "RJW.dll" -File -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
if (!$rjw) {
    $rjw = Get-ChildItem -Path $Mods -Filter "rjw.dll" -File -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
}
if (!$harmony) { throw "0Harmony.dll was not found anywhere below $Mods" }
if (!$rjw) { throw "RJW.dll was not found anywhere below $Mods" }

Write-Host "Harmony: $($harmony.FullName)"
Write-Host "RJW:     $($rjw.FullName)"
Write-Host "Compiler: $csc"
Write-Host "C# language version: 5"
Write-Host "Reference mode: /noconfig + /nostdlib using RimWorld's own Managed assemblies"

$buildDir = Join-Path $env:TEMP "RDFRobotics_v0.2a12_diag_build"
New-Item -ItemType Directory -Path $buildDir -Force | Out-Null
$rsp = Join-Path $buildDir "refs.rsp"
$tmpDll = Join-Path $buildDir "RDFRobotics.dll"
if (Test-Path $tmpDll) { Remove-Item $tmpDll -Force }

# IMPORTANT:
# Legacy .NET csc.exe normally loads its own csc.rsp/framework references automatically.
# RimWorld ships another matching set of System.* / mscorlib assemblies in Managed.
# Mixing both sets causes CS1703 duplicate-assembly errors. /noconfig and /nostdlib
# suppress the compiler's framework defaults so that this build uses one coherent
# reference universe: RimWorld/Unity Managed + Harmony + RJW.
$refs = Get-ChildItem -Path $Managed -Filter "*.dll" -File | ForEach-Object { $_.FullName }
$refs += $harmony.FullName
$refs += $rjw.FullName
$refs = $refs | Sort-Object -Unique
$refs | ForEach-Object { '/reference:"' + $_ + '"' } | Set-Content -Path $rsp -Encoding ASCII

& $csc /nologo /noconfig /nostdlib+ /target:library /optimize+ /langversion:5 /out:"$tmpDll" "@$rsp" "$Source"
if ($LASTEXITCODE -ne 0 -or !(Test-Path $tmpDll)) { throw "Compilation failed. Exit code: $LASTEXITCODE" }

$OutputDir = Split-Path -Parent $Output
if (!(Test-Path $OutputDir)) { New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null }
Copy-Item $tmpDll $Output -Force

Write-Host ""
Write-Host "SUCCESS: RDFRobotics.dll rebuilt with v0.2a12-DIAG animation probes." -ForegroundColor Green
Write-Host "Output: $Output"
Write-Host "Expected RimWorld log line:" -ForegroundColor Yellow
Write-Host "[RDF Robotics] v0.2a12-DIAG RDF Drone animation bridge active: Human/humanlike race alias + safe BodyType bypass + diagnostic probes."
Write-Host "Expected diagnostic installer line:" -ForegroundColor Yellow
Write-Host "[RDF Robotics DIAG v0.2a12] Installed PawnTest probes=..."

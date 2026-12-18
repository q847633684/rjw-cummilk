$ErrorActionPreference = 'Stop'
$ModRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$LogFile = Join-Path $ModRoot 'Compile.log'
"RDF Genes Apparel Hoarding Fix compile log - $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')" | Set-Content -Path $LogFile -Encoding UTF8

function Log([string]$Text = '') {
    Write-Host $Text
    $Text | Add-Content -Path $LogFile -Encoding UTF8
}

function Fail([string]$Text, [int]$Code = 1) {
    Log ''
    Log "[ERROR] $Text"
    Log ''
    Log "Mod folder: $ModRoot"
    Log "Log file  : $LogFile"
    exit $Code
}

function Contains-AsciiString([string]$Path, [string]$Needle) {
    try {
        $Bytes = [System.IO.File]::ReadAllBytes($Path)
        $Text = [System.Text.Encoding]::ASCII.GetString($Bytes)
        return $Text.Contains($Needle)
    }
    catch { return $false }
}

try {
    Log '============================================================'
    Log ' RDF Genes - Apparel Hoarding Fix compiler'
    Log ' RimWorld 1.6'
    Log '============================================================'
    Log ''

    # Expected layout: ...\RimWorld\Mods\RDF Genes\Compile.ps1
    $ModsDir = Split-Path -Parent $ModRoot
    $RimWorld = Split-Path -Parent $ModsDir
    $Managed = Join-Path $RimWorld 'RimWorldWin64_Data\Managed'
    $AssemblyCSharp = Join-Path $Managed 'Assembly-CSharp.dll'
    if (-not (Test-Path $AssemblyCSharp)) {
        Fail "Could not find Assembly-CSharp.dll at '$AssemblyCSharp'. Put the folder 'RDF Genes' directly inside RimWorld\Mods before compiling."
    }

    # Use the same Windows C# compiler workflow that already worked for this mod.
    $Candidates = @(
        "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
        "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
    )
    $CSC = $Candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $CSC) {
        $Cmd = Get-Command csc.exe -ErrorAction SilentlyContinue
        if ($Cmd) { $CSC = $Cmd.Source }
    }
    if (-not $CSC) { Fail 'csc.exe was not found.' }

    # Prefer the actual Harmony mod, then fall back to any installed 0Harmony.dll.
    $HarmonyCandidates = @(
        (Join-Path $ModsDir 'Harmony\Current\Assemblies\0Harmony.dll'),
        (Join-Path $ModsDir 'Harmony\1.6\Assemblies\0Harmony.dll'),
        (Join-Path $ModsDir 'brrainz.harmony\Current\Assemblies\0Harmony.dll'),
        (Join-Path $ModsDir 'brrainz.harmony\1.6\Assemblies\0Harmony.dll')
    )
    $Harmony = $HarmonyCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $Harmony) {
        $Harmony = Get-ChildItem -Path $ModsDir -Filter '0Harmony.dll' -File -Recurse -ErrorAction SilentlyContinue |
            Select-Object -First 1 -ExpandProperty FullName
    }
    if (-not $Harmony) { Fail "Could not find 0Harmony.dll anywhere below '$ModsDir'. Make sure Harmony is installed." }

    $SourceDir = Join-Path $ModRoot 'Source\RDFGenes'
    $Sources = Get-ChildItem -Path $SourceDir -Filter '*.cs' -File -Recurse | Select-Object -ExpandProperty FullName
    if (-not $Sources) { Fail "No C# source files were found below '$SourceDir'." }

    $OutDir = Join-Path $ModRoot 'Modules\Genes\Base\Assemblies'
    New-Item -ItemType Directory -Path $OutDir -Force | Out-Null
    $Output = Join-Path $OutDir 'RDFGenes.dll'
    $TempOutput = Join-Path $OutDir 'RDFGenes.building.dll'
    if (Test-Path $TempOutput) { Remove-Item $TempOutput -Force }

    $References = @($AssemblyCSharp, $Harmony)

    $NetStandardCandidates = @(
        (Join-Path $Managed 'netstandard.dll'),
        (Join-Path $Managed 'Facades\netstandard.dll'),
        (Join-Path $RimWorld 'MonoBleedingEdge\lib\mono\4.5\Facades\netstandard.dll'),
        (Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\Facades\netstandard.dll'),
        (Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\Facades\netstandard.dll')
    )
    $NetStandard = $NetStandardCandidates | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
    if (-not $NetStandard) {
        $NetStandard = Get-ChildItem -Path $RimWorld -Filter 'netstandard.dll' -File -Recurse -ErrorAction SilentlyContinue |
            Select-Object -First 1 -ExpandProperty FullName
    }
    if (-not $NetStandard) { Fail 'Could not find netstandard.dll.' }
    $References += $NetStandard

    $UnityCore = Join-Path $Managed 'UnityEngine.CoreModule.dll'
    if (Test-Path $UnityCore) { $References += $UnityCore }

    $UnityLegacy = Join-Path $Managed 'UnityEngine.dll'
    if (Test-Path $UnityLegacy) { $References += $UnityLegacy }

    $UnityMathematics = Join-Path $Managed 'Unity.Mathematics.dll'
    if (-not (Test-Path $UnityMathematics)) {
        $UnityMathematics = Get-ChildItem -Path $RimWorld -Filter 'Unity.Mathematics.dll' -File -Recurse -ErrorAction SilentlyContinue |
            Select-Object -First 1 -ExpandProperty FullName
    }
    if (-not $UnityMathematics) { Fail 'Could not find Unity.Mathematics.dll.' }
    $References += $UnityMathematics

    Log "RimWorld : $RimWorld"
    Log "Compiler : $CSC"
    Log "Harmony  : $Harmony"
    Log "Sources  : $($Sources.Count) file(s)"
    Log "Output   : $Output"
    Log ''

    $Args = @('/nologo', '/target:library', '/optimize+', "/out:$TempOutput")
    foreach ($Ref in $References) { $Args += "/reference:$Ref" }
    foreach ($S in $Sources) { $Args += $S }

    Log 'Compiler output:'
    Log '----------------'
    $CompilerOutput = & $CSC $Args 2>&1
    $ExitCode = $LASTEXITCODE
    foreach ($Line in $CompilerOutput) { Log ([string]$Line) }
    Log '----------------'

    if ($ExitCode -ne 0) {
        if (Test-Path $TempOutput) { Remove-Item $TempOutput -Force -ErrorAction SilentlyContinue }
        Fail "Compilation failed with compiler exit code $ExitCode." $ExitCode
    }
    if (-not (Test-Path $TempOutput)) {
        Fail 'Compiler returned success but the temporary RDFGenes.dll was not created.'
    }

    # Do not replace the live DLL unless the new hoarding-fix methods really made it in.
    if (-not (Contains-AsciiString $TempOutput 'HasFullBodyApparelRestriction') -or
        -not (Contains-AsciiString $TempOutput 'RDFHasPartsToWearPostfix')) {
        Remove-Item $TempOutput -Force -ErrorAction SilentlyContinue
        Fail 'The DLL compiled, but the RDF apparel-hoarding fix methods were not found. Existing DLL was NOT replaced.'
    }

    # Only replace the working DLL after a successful compile.
    if (Test-Path $Output) {
        $Backup = Join-Path $OutDir 'RDFGenes.dll.before_compile.bak'
        Copy-Item $Output $Backup -Force
        Log "Backup   : $Backup"
    }
    Move-Item $TempOutput $Output -Force

    Log ''
    Log '[OK] RDFGenes.dll compiled successfully.'
    Log '[OK] RDF humanoid-body apparel + special-body anti-hoarding fix is now built into the mod DLL.'
    Log ''
    Log "DLL: $Output"
    exit 0
}
catch {
    Log ''
    Log '[UNEXPECTED ERROR]'
    Log $_.Exception.ToString()
    Log ''
    Log 'Send Compile.log to ChatGPT if this fails.'
    exit 99
}

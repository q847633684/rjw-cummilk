$ErrorActionPreference = 'Stop'

$ModRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$LogFile = Join-Path $ModRoot 'Compile.log'

"RDF Clothes DollMaskGag compile log v3 - $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')" |
    Set-Content -Path $LogFile -Encoding UTF8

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

function Is-BadBuildPath([string]$Path) {
    if ([string]::IsNullOrWhiteSpace($Path)) { return $true }
    return ($Path -match '\\Source\\' -or
            $Path -match '\\bin\\' -or
            $Path -match '\\obj\\' -or
            $Path -match '\\Integrations\\SizedApparel\\Assemblies\\RDF')
}

function Contains-AsciiString([string]$Path, [string]$Needle) {
    try {
        $bytes = [System.IO.File]::ReadAllBytes($Path)
        $text = [System.Text.Encoding]::ASCII.GetString($bytes)
        return $text.Contains($Needle)
    }
    catch {
        return $false
    }
}

try {
    Log '============================================================'
    Log ' RDF Clothes - DollMaskGag functional build compiler v3'
    Log ' RimWorld 1.6 local compile'
    Log '============================================================'
    Log ''

    $ModsDir = Split-Path -Parent $ModRoot
    $RimWorld = Split-Path -Parent $ModsDir
    $Managed = Join-Path $RimWorld 'RimWorldWin64_Data\Managed'
    $AssemblyCSharp = Join-Path $Managed 'Assembly-CSharp.dll'

    if (-not (Test-Path $AssemblyCSharp)) {
        Fail "Could not find Assembly-CSharp.dll at '$AssemblyCSharp'. Put RDF_Clothes directly inside RimWorld\Mods before compiling."
    }

    $Candidates = @(
        "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
        "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
    )
    $CSC = $Candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $CSC) {
        $Cmd = Get-Command csc.exe -ErrorAction SilentlyContinue
        if ($Cmd) { $CSC = $Cmd.Source }
    }
    if (-not $CSC) {
        Fail 'csc.exe was not found.'
    }

    $HarmonyCandidates = Get-ChildItem -Path $ModsDir -Filter '0Harmony.dll' -File -Recurse -ErrorAction SilentlyContinue |
        Where-Object { -not (Is-BadBuildPath $_.FullName) }

    $Harmony = $HarmonyCandidates |
        Sort-Object `
            @{Expression={ if ($_.FullName -match 'brrainz|\\Harmony\\') {0} else {1} }}, `
            @{Expression={ $_.FullName.Length }} |
        Select-Object -First 1 -ExpandProperty FullName

    if (-not $Harmony) {
        Fail "Could not find a usable 0Harmony.dll below '$ModsDir'. Make sure Harmony is installed."
    }

    $SizedCandidates = @()
    $SizedCandidates += Get-ChildItem -Path $ModsDir -Filter 'SizedApparelforRJW.dll' -File -Recurse -ErrorAction SilentlyContinue |
        Where-Object { -not (Is-BadBuildPath $_.FullName) }

    if (-not $SizedCandidates -or $SizedCandidates.Count -eq 0) {
        $AllSized = Get-ChildItem -Path $ModsDir -Filter '*SizedApparel*.dll' -File -Recurse -ErrorAction SilentlyContinue |
            Where-Object {
                -not (Is-BadBuildPath $_.FullName) -and
                $_.Name -notmatch '^RDF' -and
                $_.Name -notmatch '^RDFFurniture'
            }

        foreach ($dll in $AllSized) {
            if (Contains-AsciiString $dll.FullName 'SizedApparelApparelRenderNode') {
                $SizedCandidates += $dll
            }
        }
    }

    $SizedApparel = $SizedCandidates |
        Sort-Object `
            @{Expression={ if ($_.Name -ieq 'SizedApparelforRJW.dll') {0} else {1} }}, `
            @{Expression={ $_.FullName.Length }} |
        Select-Object -First 1 -ExpandProperty FullName

    if (-not $SizedApparel) {
        Fail "Could not find the real Sized Apparel runtime assembly."
    }

    if ($SizedApparel -match 'RDFFurniture_SizedApparel\.dll$' -or
        -not (Contains-AsciiString $SizedApparel 'SizedApparelApparelRenderNode')) {
        Fail "The selected Sized Apparel reference is not the real runtime assembly: '$SizedApparel'."
    }

    # Unity.Mathematics is required by InflatableSystem.cs through RimWorld 1.6 APIs.
    $UnityMathematicsCandidates = @(
        (Join-Path $Managed 'Unity.Mathematics.dll'),
        (Join-Path $RimWorld 'RimWorldWin64_Data\Managed\Unity.Mathematics.dll')
    )

    $UnityMathematics = $UnityMathematicsCandidates |
        Where-Object { Test-Path $_ } |
        Select-Object -First 1

    if (-not $UnityMathematics) {
        $UnityMathematics = Get-ChildItem -Path $RimWorld -Filter 'Unity.Mathematics.dll' -File -Recurse -ErrorAction SilentlyContinue |
            Select-Object -First 1 -ExpandProperty FullName
    }

    if (-not $UnityMathematics) {
        Fail "Could not find Unity.Mathematics.dll in the RimWorld installation."
    }

    $SourceRoot = Join-Path $ModRoot 'Source\RDF.Clothes'
    $Sources = Get-ChildItem -Path $SourceRoot -Filter '*.cs' -File -Recurse -ErrorAction SilentlyContinue |
        Select-Object -ExpandProperty FullName

    if (-not $Sources) {
        Fail "No C# source files were found below '$SourceRoot'."
    }

    $DollMaskSource = Join-Path $SourceRoot 'DollMaskGagSystem.cs'
    if (-not (Test-Path $DollMaskSource)) {
        Fail "DollMaskGagSystem.cs is missing."
    }

    $OutDir = Join-Path $ModRoot 'Modules\Clothes\Base\Assemblies'
    New-Item -ItemType Directory -Path $OutDir -Force | Out-Null
    $Output = Join-Path $OutDir 'RDF.Clothes.dll'
    $TempOutput = Join-Path $OutDir 'RDF.Clothes.NEW.dll'

    if (Test-Path $TempOutput) {
        Remove-Item $TempOutput -Force
    }

    $References = @(
        $AssemblyCSharp,
        $Harmony,
        $SizedApparel,
        $UnityMathematics
    )

    $NetStandardCandidates = @(
        (Join-Path $Managed 'netstandard.dll'),
        (Join-Path $Managed 'Facades\netstandard.dll'),
        (Join-Path $RimWorld 'MonoBleedingEdge\lib\mono\4.5\Facades\netstandard.dll'),
        (Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\Facades\netstandard.dll'),
        (Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\Facades\netstandard.dll')
    )
    $NetStandard = $NetStandardCandidates |
        Where-Object { $_ -and (Test-Path $_) } |
        Select-Object -First 1
    if (-not $NetStandard) {
        $NetStandard = Get-ChildItem -Path $RimWorld -Filter 'netstandard.dll' -File -Recurse -ErrorAction SilentlyContinue |
            Select-Object -First 1 -ExpandProperty FullName
    }
    if (-not $NetStandard) {
        Fail 'Could not find netstandard.dll.'
    }
    $References += $NetStandard

    foreach ($UnityName in @(
        'UnityEngine.CoreModule.dll',
        'UnityEngine.dll',
        'UnityEngine.IMGUIModule.dll'
    )) {
        $UnityPath = Join-Path $Managed $UnityName
        if (Test-Path $UnityPath) { $References += $UnityPath }
    }

    Log "RimWorld          : $RimWorld"
    Log "Compiler          : $CSC"
    Log "Harmony           : $Harmony"
    Log "Sized Apparel     : $SizedApparel"
    Log "Unity.Mathematics : $UnityMathematics"
    Log "Source files      : $($Sources.Count)"
    Log "Temp output       : $TempOutput"
    Log "Final output      : $Output"
    Log ''

    $Args = @(
        '/nologo',
        '/target:library',
        '/optimize+',
        "/out:$TempOutput"
    )

    foreach ($Ref in $References) {
        $Args += "/reference:$Ref"
    }
    foreach ($Source in $Sources) {
        $Args += $Source
    }

    Log 'Compiler output:'
    Log '----------------'
    $CompilerOutput = & $CSC $Args 2>&1
    $ExitCode = $LASTEXITCODE

    foreach ($Line in $CompilerOutput) {
        Log ([string]$Line)
    }
    Log '----------------'

    if ($ExitCode -ne 0) {
        if (Test-Path $TempOutput) { Remove-Item $TempOutput -Force }
        Fail "Compilation failed with compiler exit code $ExitCode." $ExitCode
    }

    if (-not (Test-Path $TempOutput)) {
        Fail 'Compiler returned success but RDF.Clothes.NEW.dll was not created.'
    }

    if (-not (Contains-AsciiString $TempOutput 'CompProperties_RDFDollMaskGagControl') -or
        -not (Contains-AsciiString $TempOutput 'ThoughtWorker_RDFDollMaskGagInflatable')) {
        Remove-Item $TempOutput -Force
        Fail 'New DLL compiled, but the DollMaskGag classes were not found in it. Existing DLL was NOT replaced.'
    }

    if (Test-Path $Output) {
        $Backup = Join-Path $OutDir 'RDF.Clothes.PRE_DOLLMASKGAG.dll'
        Copy-Item $Output $Backup -Force
        Log "Backup            : $Backup"
    }

    Move-Item $TempOutput $Output -Force

    $DllInfo = Get-Item $Output
    Log ''
    Log '[OK] RDF.Clothes.dll compiled successfully.'
    Log "DLL size          : $($DllInfo.Length) bytes"
    Log "DLL time          : $($DllInfo.LastWriteTime)"
    Log ''
    Log 'DollMaskGag classes verified in the new DLL.'
    Log 'You can now start RimWorld.'
    Log ''
    Log "DLL: $Output"
    exit 0
}
catch {
    Log ''
    Log '[UNEXPECTED ERROR]'
    Log $_.Exception.ToString()
    Log ''
    Log 'Upload Compile.log to ChatGPT if this fails.'
    exit 99
}

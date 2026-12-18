$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$project = Join-Path $root "Source\RDF.Biomes\RDF.Biomes.csproj"
$dll = Join-Path $root "Modules\Biomes\Base\Assemblies\RDF.Biomes.dll"
$log = Join-Path $root "RDF_Biomes_BUILD_OUTPUT.log"
$status = Join-Path $root "RDF_Biomes_BUILD_STATUS.txt"

Set-Content -Path $log -Value ("RDF Biomes build started: " + (Get-Date -Format "yyyy-MM-dd HH:mm:ss"))
Set-Content -Path $status -Value "BUILD IN PROGRESS"

function Log-Line([string]$text) {
    $text | Tee-Object -FilePath $log -Append | Write-Host
}

function Fail-Build([string]$message, [int]$code = 1) {
    Log-Line ""
    Log-Line ("ERROR: " + $message)
    Log-Line "BUILD FAILED"
    Set-Content -Path $status -Value ("FAILED`r`n" + $message + "`r`n" + (Get-Date -Format "yyyy-MM-dd HH:mm:ss"))
    exit $code
}

try {
    Log-Line ""
    Log-Line "============================================================"
    Log-Line "RDF BIOMES - BUILD"
    Log-Line "============================================================"
    Log-Line ("Project: " + $project)
    Log-Line ("Output : " + $dll)
    Log-Line ""

    $dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
    if (-not $dotnet) {
        Fail-Build ".NET SDK was not found. Install a current Microsoft .NET SDK, then run Build_RDF_Biomes.bat again." 2
    }

    Log-Line "Detected .NET SDK:"
    (& dotnet --version 2>&1) | Tee-Object -FilePath $log -Append | ForEach-Object { Write-Host $_ }
    if ($LASTEXITCODE -ne 0) { Fail-Build "dotnet --version failed." 3 }

    Log-Line ""
    Log-Line "Restoring compile-reference packages..."
    (& dotnet restore $project 2>&1) | Tee-Object -FilePath $log -Append | ForEach-Object { Write-Host $_ }
    if ($LASTEXITCODE -ne 0) { Fail-Build "dotnet restore failed. See RDF_Biomes_BUILD_OUTPUT.log." 4 }

    Log-Line ""
    Log-Line "Building RDF.Biomes.dll (Release)..."
    (& dotnet build $project -c Release --no-restore 2>&1) | Tee-Object -FilePath $log -Append | ForEach-Object { Write-Host $_ }
    if ($LASTEXITCODE -ne 0) { Fail-Build "dotnet build failed. See RDF_Biomes_BUILD_OUTPUT.log." 5 }

    if (-not (Test-Path $dll)) {
        Fail-Build "Build returned success but RDF.Biomes.dll was not produced at the expected output path." 6
    }

    $dllInfo = Get-Item $dll
    Log-Line ""
    Log-Line "============================================================"
    Log-Line "BUILD SUCCESSFUL"
    Log-Line "============================================================"
    Log-Line ("DLL: " + $dllInfo.FullName)
    Log-Line ("Size: " + $dllInfo.Length + " bytes")
    Log-Line ("Written: " + $dllInfo.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"))
    Log-Line ("Finished: " + (Get-Date -Format "yyyy-MM-dd HH:mm:ss"))
    Set-Content -Path $status -Value ("SUCCESS`r`n" + $dllInfo.FullName + "`r`n" + (Get-Date -Format "yyyy-MM-dd HH:mm:ss"))
    exit 0
}
catch {
    Fail-Build $_.Exception.Message 10
}

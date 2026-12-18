param(
    [switch]$NoBackup
)

$ErrorActionPreference = "Stop"
$ModRoot = $PSScriptRoot
$Base = Join-Path $ModRoot "Modules\Clothes\Base\Textures\SizedApparel\ApparelBodyParts"

$Targets = @(
    "RDF_Underwear",
    "RDF_Hotpants",
    "RDF_Leggings",
    "RDF_LatexPants"
)

# Complete anatomy families found in the audit.
$Prefixes = @(
    "Penis",
    "HorsePenis",
    "DragonPenis",
    "DogPenis",
    "DemonPenis",
    "CatPenis",
    "OrcPenis",
    "BionicPenis",
    "ArchotechPenis",
    "HydraulicPenis",
    "OvipositorM",
    "SlimeTentacles"
)

if (-not (Test-Path $Base)) {
    Write-Host ""
    Write-Host "[ERROR] SizedApparel ApparelBodyParts folder was not found:" -ForegroundColor Red
    Write-Host "        $Base"
    Write-Host ""
    Write-Host "Place this cleanup inside your RDF_Clothes folder and run it again."
    Read-Host "Press Enter to close"
    exit 1
}

$stamp = Get-Date -Format "yyyyMMdd_HHmmss"
$BackupRoot = Join-Path (Split-Path $ModRoot -Parent) ("RDF_Clothes_GenitalTextureBackup_" + $stamp)
$LogPath = Join-Path $ModRoot ("GenitalTextureCleanup_" + $stamp + ".log")

$removed = 0
$folderCounts = @{}

"RDF Clothes genital texture cleanup - $stamp" | Out-File $LogPath -Encoding UTF8
"Mod root: $ModRoot" | Out-File $LogPath -Append -Encoding UTF8
"Backup: $BackupRoot" | Out-File $LogPath -Append -Encoding UTF8
"" | Out-File $LogPath -Append -Encoding UTF8

foreach ($target in $Targets) {
    $dir = Join-Path $Base $target
    $count = 0

    if (-not (Test-Path $dir)) {
        "[WARN] Missing folder: $dir" | Out-File $LogPath -Append -Encoding UTF8
        $folderCounts[$target] = 0
        continue
    }

    foreach ($prefix in $Prefixes) {
        $files = Get-ChildItem -Path $dir -File -Filter ($prefix + "_*.png") -ErrorAction SilentlyContinue
        foreach ($file in $files) {
            if (-not $NoBackup) {
                $rel = $file.FullName.Substring($ModRoot.Length).TrimStart('\')
                $dest = Join-Path $BackupRoot $rel
                $destDir = Split-Path $dest -Parent
                New-Item -ItemType Directory -Path $destDir -Force | Out-Null
                Move-Item -LiteralPath $file.FullName -Destination $dest -Force
            }
            else {
                Remove-Item -LiteralPath $file.FullName -Force
            }

            "[REMOVED] $($file.FullName)" | Out-File $LogPath -Append -Encoding UTF8
            $count++
            $removed++
        }
    }

    $folderCounts[$target] = $count
}

# Verify that no targeted genital files remain.
$remaining = @()
foreach ($target in $Targets) {
    $dir = Join-Path $Base $target
    if (-not (Test-Path $dir)) { continue }

    foreach ($prefix in $Prefixes) {
        $remaining += Get-ChildItem -Path $dir -File -Filter ($prefix + "_*.png") -ErrorAction SilentlyContinue
    }
}

"" | Out-File $LogPath -Append -Encoding UTF8
"Removed total: $removed" | Out-File $LogPath -Append -Encoding UTF8
foreach ($target in $Targets) {
    "$target : $($folderCounts[$target])" | Out-File $LogPath -Append -Encoding UTF8
}
"Remaining targeted files: $($remaining.Count)" | Out-File $LogPath -Append -Encoding UTF8

Write-Host ""
Write-Host "RDF Clothes genital-texture cleanup finished." -ForegroundColor Green
Write-Host ""
Write-Host "Removed/moved files: $removed"
foreach ($target in $Targets) {
    Write-Host ("  {0}: {1}" -f $target, $folderCounts[$target])
}
Write-Host ""
Write-Host "Remaining targeted genital files: $($remaining.Count)"
Write-Host "Dollsuit was NOT touched."
Write-Host "Breasts_* / Belly_* / Base_* were NOT touched."

if (-not $NoBackup) {
    Write-Host ""
    Write-Host "Backup was moved outside the mod folder to:"
    Write-Host "  $BackupRoot"
}

Write-Host ""
Write-Host "Log:"
Write-Host "  $LogPath"
Write-Host ""

if ($remaining.Count -gt 0) {
    Write-Host "[WARNING] Some targeted files still remain. Send me the cleanup log." -ForegroundColor Yellow
}
else {
    Write-Host "[OK] All unintended genital texture families were removed from normal RDF clothes." -ForegroundColor Green
}

Read-Host "Press Enter to close"

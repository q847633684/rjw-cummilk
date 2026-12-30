#Requires -Version 5.1
<#
.SYNOPSIS
  推送前预检：1.7 全解决方案编译、单元测试、Keyed 中英对齐、XML 可解析、无 Versions/Assemblies 幽灵目录。
  日常默认沿用本机 RJW 1.6 程序集回退；仅在探路时显式传入 -RequireRjw17。
#>
param(
    [switch]$RequireRjw17
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
$failed = $false

function Fail([string]$msg) {
    Write-Host "[FAIL] $msg" -ForegroundColor Red
    $script:failed = $true
}

$buildArgs = @("$root\Source\BodyFluid.sln", '-c', '1.7', '-m:1', '--nologo')
if ($RequireRjw17) {
    $buildArgs += '-p:RequireRjw17=true'
}
Write-Host ("== dotnet build " + ($buildArgs -join ' ') + " ==") -ForegroundColor Cyan
dotnet build @buildArgs
if ($LASTEXITCODE -ne 0) { Fail 'dotnet build failed' }

Write-Host '== dotnet test Source\BodyFluid.Tests -c 1.7 ==' -ForegroundColor Cyan
dotnet test "$root\Source\BodyFluid.Tests\BodyFluid.Tests.csproj" -c 1.7 --nologo --no-build
if ($LASTEXITCODE -ne 0) {
    # 若 no-build 找不到测试程序集（如首次），再带 build 跑一次
    dotnet test "$root\Source\BodyFluid.Tests\BodyFluid.Tests.csproj" -c 1.7 --nologo
}
if ($LASTEXITCODE -ne 0) { Fail 'dotnet test failed' }

Write-Host '== Keyed EN/CN keys 1:1 (DOM + duplicate check) ==' -ForegroundColor Cyan
function Read-KeyedScopeKeys([string]$dirPath, [string]$scopeLabel) {
    $keys = New-Object System.Collections.Generic.List[string]
    $seen = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::Ordinal)
    $dups = New-Object System.Collections.Generic.List[string]
    $files = @(Get-ChildItem -LiteralPath $dirPath -Filter *.xml -File | Sort-Object Name)
    foreach ($file in $files) {
        try {
            [xml]$doc = Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8
        } catch {
            Fail "Keyed XML parse ($scopeLabel): $($file.FullName) :: $($_.Exception.Message)"
            continue
        }
        if ($null -eq $doc.DocumentElement -or $doc.DocumentElement.Name -ne 'LanguageData') {
            Fail "Keyed root must be <LanguageData> ($scopeLabel): $($file.FullName)"
            continue
        }
        foreach ($node in $doc.DocumentElement.ChildNodes) {
            if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
            $k = $node.Name
            $keys.Add($k)
            if (-not $seen.Add($k) -and -not $dups.Contains($k)) {
                $dups.Add($k)
            }
        }
    }
    if ($dups.Count -gt 0) {
        Fail ("Duplicate Keyed keys in ${scopeLabel}: " + ($dups -join ', '))
    }
    return @($seen)
}

function Test-KeyedParity([string]$scopeName, [string]$enDir, [string]$cnDir) {
    $hasEn = Test-Path -LiteralPath $enDir
    $hasCn = Test-Path -LiteralPath $cnDir
    if (-not $hasEn -and -not $hasCn) { return }
    if (-not $hasEn) { Fail "${scopeName}: missing English Keyed dir ($enDir)"; return }
    if (-not $hasCn) { Fail "${scopeName}: missing ChineseSimplified Keyed dir ($cnDir)"; return }

    $en = @(Read-KeyedScopeKeys $enDir "$scopeName/English")
    $cn = @(Read-KeyedScopeKeys $cnDir "$scopeName/ChineseSimplified")

    $enSet = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::Ordinal)
    foreach ($k in $en) { [void]$enSet.Add($k) }
    $cnSet = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::Ordinal)
    foreach ($k in $cn) { [void]$cnSet.Add($k) }

    $onlyEn = @($en | Where-Object { -not $cnSet.Contains($_) } | Sort-Object)
    $onlyCn = @($cn | Where-Object { -not $enSet.Contains($_) } | Sort-Object)
    if ($onlyEn.Count -gt 0) { Fail ("$scopeName Keyed only in English: " + ($onlyEn -join ', ')) }
    if ($onlyCn.Count -gt 0) { Fail ("$scopeName Keyed only in ChineseSimplified: " + ($onlyCn -join ', ')) }
    if ($onlyEn.Count -eq 0 -and $onlyCn.Count -eq 0) {
        Write-Host "$scopeName Keyed OK ($($en.Count) keys)"
    }
}

Test-KeyedParity 'Main' "$root\Languages\English\Keyed" "$root\Languages\ChineseSimplified\Keyed"
if (Test-Path -LiteralPath "$root\Integrations") {
    Get-ChildItem -LiteralPath "$root\Integrations" -Directory | Sort-Object Name | ForEach-Object {
        Test-KeyedParity ("Integrations/$($_.Name)") (Join-Path $_.FullName 'Languages\English\Keyed') (Join-Path $_.FullName 'Languages\ChineseSimplified\Keyed')
    }
}

Write-Host '== XML parse ==' -ForegroundColor Cyan
Get-ChildItem -Path $root -Recurse -Filter *.xml |
    Where-Object { $_.FullName -notmatch '\\Build\\|\\obj\\|\\\.git\\' } |
    ForEach-Object {
        try {
            [xml]$null = Get-Content -LiteralPath $_.FullName -Raw -Encoding UTF8
        } catch {
            Fail "XML parse: $($_.FullName) :: $($_.Exception.Message)"
        }
    }

Write-Host '== no Versions/Assemblies ghost ==' -ForegroundColor Cyan
if (Test-Path "$root\Versions\Assemblies") {
    Fail 'Versions/Assemblies/ exists — build without default Configuration leaked here'
} else {
    Write-Host 'OK: no Versions/Assemblies/'
}

if ($failed) {
    Write-Host 'PrePushCheck FAILED' -ForegroundColor Red
    exit 1
}
Write-Host 'PrePushCheck OK' -ForegroundColor Green
exit 0

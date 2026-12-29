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

Write-Host '== Keyed EN/CN keys 1:1 ==' -ForegroundColor Cyan
$en = Select-String -Path "$root\Languages\English\Keyed\*.xml" -Pattern '<([^/>\s]+)>' -AllMatches |
    ForEach-Object { $_.Matches } | ForEach-Object { $_.Groups[1].Value } |
    Where-Object { $_ -notin @('LanguageData', '?xml') } | Sort-Object -Unique
$cn = Select-String -Path "$root\Languages\ChineseSimplified\Keyed\*.xml" -Pattern '<([^/>\s]+)>' -AllMatches |
    ForEach-Object { $_.Matches } | ForEach-Object { $_.Groups[1].Value } |
    Where-Object { $_ -notin @('LanguageData', '?xml') } | Sort-Object -Unique
$onlyEn = Compare-Object $en $cn | Where-Object SideIndicator -eq '<=' | ForEach-Object InputObject
$onlyCn = Compare-Object $en $cn | Where-Object SideIndicator -eq '=>' | ForEach-Object InputObject
if ($onlyEn) { Fail ("Keyed only in English: " + ($onlyEn -join ', ')) }
if ($onlyCn) { Fail ("Keyed only in ChineseSimplified: " + ($onlyCn -join ', ')) }
if (-not $onlyEn -and -not $onlyCn) { Write-Host "Keyed OK ($($en.Count) keys)" }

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

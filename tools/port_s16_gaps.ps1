# One-shot port of S16 visible gaps into Integrations/S16 (run from repo root).
$ErrorActionPreference = 'Stop'
$S16 = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Mods\s16-extentions-1.5\Common'
$Dst = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Mods\rjw-cummilk-main\Integrations\S16'

$textureDirs = @(
    'Textures\Things\Apparel\Dress',
    'Textures\Things\Apparel\Vibrators',
    'Textures\Things\Apparel\Nipple',
    'Textures\Things\Apparel\Bondage',
    'Textures\Things\Apparel\Armor',
    'Textures\Things\Food'
)
foreach ($rel in $textureDirs) {
    $src = Join-Path $S16 $rel
    $target = Join-Path $Dst $rel
    if (Test-Path $src) {
        New-Item -ItemType Directory -Force -Path $target | Out-Null
        robocopy $src $target /E /NFL /NDL /NJH /NJS /NC /NS | Out-Null
    }
}

function Convert-S16Xml([string]$text) {
    $text = $text -replace 's16_extension\.CompProperties_HediffApparel', 'BodyFluid.Gear.CompProperties_HediffApparel'
    $text = $text -replace 's16_extension\.HediffCompProperties_ResetSeverity', 'BodyFluid.Lactation.HediffCompProperties_ResetSeverity'
    $text = $text -replace 's16_extension\.HediffCompProperties_ItemSpawner', 'BodyFluid.Lactation.HediffCompProperties_ItemSpawner'
    $text = $text -replace 's16_extension\.HediffCompProperties_SexNeed', 'BodyFluid.Lactation.HediffCompProperties_SexNeed'
    $text = $text -replace '<thingToSpawn>S16GirlCum</thingToSpawn>', '<thingToSpawn>BodyFluid_GirlCum</thingToSpawn>'
    $text = $text -replace '<li>S16_CraftingSpot</li>', @'
<li>CraftingSpot</li>
                <li>HandTailoringBench</li>
                <li>ElectricTailoringBench</li>
                <li>TableMachining</li>
                <li>ElectricSmithy</li>
'@
    $text = $text -replace '<li>S16_Underwear</li>', '<li>BodyFluid_Underwear</li>'
    $recipeUsersArmor = @'
<li>FabricationBench</li>
                <li>TableMachining</li>
'@
    $text = $text -replace '(?s)<recipeUsers Inherit="False">\s*<li>CraftingSpot</li>.*?</recipeUsers>', "<recipeUsers Inherit=`"False`">$recipeUsersArmor</recipeUsers>"
    return $text
}

function Copy-DefFile([string]$srcRel, [string]$dstRel) {
    $srcPath = Join-Path $S16 $srcRel
    $dstPath = Join-Path $Dst $dstRel
    New-Item -ItemType Directory -Force -Path (Split-Path $dstPath) | Out-Null
    $content = Get-Content -LiteralPath $srcPath -Raw -Encoding UTF8
    $content = Convert-S16Xml $content
    [System.IO.File]::WriteAllText($dstPath, $content, [System.Text.UTF8Encoding]::new($false))
}

$defCopies = @{
    'Defs\Apparel\Apparel_Dress.xml' = 'Defs\Apparel\Apparel_Dress.xml'
    'Defs\Apparel\Apparel_Vibrators.xml' = 'Defs\Apparel\Apparel_Vibrators.xml'
    'Defs\Apparel\Apparel_NippleStickers.xml' = 'Defs\Apparel\Apparel_NippleStickers.xml'
    'Defs\Apparel\Apparel_Bondage.xml' = 'Defs\Apparel\Apparel_Bondage.xml'
    'Defs\Apparel\Apparel_Armor.xml' = 'Defs\Apparel\Apparel_Armor.xml'
    'Defs\HediffDefs\Apparel\Hediffs_Dress.xml' = 'Defs\HediffDefs\Hediffs_Dress.xml'
    'Defs\HediffDefs\Apparel\Hediffs_Vibrators.xml' = 'Defs\HediffDefs\Hediffs_Vibrators.xml'
    'Defs\HediffDefs\Apparel\Hediffs_NippleStickers.xml' = 'Defs\HediffDefs\Hediffs_NippleStickers.xml'
    'Defs\HediffDefs\Apparel\Hediffs_Bondage.xml' = 'Defs\HediffDefs\Hediffs_Bondage.xml'
    'Defs\HediffDefs\Apparel\Hediffs_Armor.xml' = 'Defs\HediffDefs\Hediffs_Armor.xml'
    'Defs\Items\Items_FoodCum.xml' = 'Defs\ThingDefs\Items_FoodCum.xml'
    'Defs\RecipeDefs\Recipes_Meals.xml' = 'Defs\RecipeDefs\Recipes_Meals.xml'
    'Defs\RecipeDefs\Recipes_ChangeVibratorMode.xml' = 'Defs\RecipeDefs\Recipes_ChangeVibratorMode.xml'
    'Defs\Effects\Effecter_Vibrator.xml' = 'Defs\Effects\Effecter_Vibrator.xml'
    'Defs\ApparelLayerDefs\ApparelLayerDefs.xml' = 'Defs\ApparelLayerDefs\ApparelLayerDefs.xml'
}

foreach ($kv in $defCopies.GetEnumerator()) {
    Copy-DefFile $kv.Key $kv.Value
}

# Nipple piercing: drop duplicate jewelry (bodyfluid already has ring/barbell).
$npSrc = Join-Path $S16 'Defs\Apparel\Apparel_NipplePiercing.xml'
$npDst = Join-Path $Dst 'Defs\Apparel\Apparel_NipplePiercing.xml'
$np = Get-Content -LiteralPath $npSrc -Raw -Encoding UTF8
$skipNames = @('S16_NippleRings', 'S16_NippleBarbells')
foreach ($name in $skipNames) {
    $np = [regex]::Replace($np, "(?s)\s*<ThingDef[^>]*Name=`"$name`"[^>]*>.*?</ThingDef>\s*", "`n")
    $np = [regex]::Replace($np, "(?s)\s*<ThingDef[^>]*>\s*<defName>$name</defName>.*?</ThingDef>\s*", "`n")
}
$np = Convert-S16Xml $np
[System.IO.File]::WriteAllText($npDst, $np, [System.Text.UTF8Encoding]::new($false))

$hpSrc = Join-Path $S16 'Defs\HediffDefs\Apparel\Hediffs_NipplePiercing.xml'
$hpDst = Join-Path $Dst 'Defs\HediffDefs\Hediffs_NipplePiercing.xml'
$hp = Get-Content -LiteralPath $hpSrc -Raw -Encoding UTF8
foreach ($hed in @('S16NippleRingsHed', 'S16SimpleAHed')) {
    $hp = [regex]::Replace($hp, "(?s)\s*<HediffDef[^>]*>\s*<defName>$hed</defName>.*?</HediffDef>\s*", "`n")
}
$hp = Convert-S16Xml $hp
[System.IO.File]::WriteAllText($hpDst, $hp, [System.Text.UTF8Encoding]::new($false))

# Food hediffs: cookie/nectar only
$hfSrc = Join-Path $S16 'Defs\HediffDefs\Food&Drugs\Hediffs_ThoughtsFood.xml'
$hfDst = Join-Path $Dst 'Defs\HediffDefs\Hediffs_Food.xml'
$hf = Get-Content -LiteralPath $hfSrc -Raw -Encoding UTF8
$hf = [regex]::Replace($hf, '(?s)\s*<HediffDef[^>]*>\s*<defName>S16AteGirlCumRaw</defName>.*?</HediffDef>\s*', "`n")
$hf = Convert-S16Xml $hf
[System.IO.File]::WriteAllText($hfDst, $hf, [System.Text.UTF8Encoding]::new($false))

$thoughtFiles = @(
    @('Defs\ThoughtDefs\Food\Thoughts_CumFoodCookie.xml', 'Defs\ThoughtDefs\Thoughts_CumFoodCookie.xml'),
    @('Defs\ThoughtDefs\Food\Thoughts_CumFoodNectar.xml', 'Defs\ThoughtDefs\Thoughts_CumFoodNectar.xml'),
    @('Defs\ThoughtDefs\Apparel\Thoughts_Dress.xml', 'Defs\ThoughtDefs\Thoughts_Dress.xml'),
    @('Defs\ThoughtDefs\Apparel\Thoughts_Vibrators.xml', 'Defs\ThoughtDefs\Thoughts_Vibrators.xml'),
    @('Defs\ThoughtDefs\Apparel\Thoughts_Bondage.xml', 'Defs\ThoughtDefs\Thoughts_Bondage.xml'),
    @('Defs\ThoughtDefs\Apparel\Thoughts_Armor.xml', 'Defs\ThoughtDefs\Thoughts_Armor.xml'),
    @('Defs\ThoughtDefs\Apparel\Thoughts_NippleStickers.xml', 'Defs\ThoughtDefs\Thoughts_NippleStickers.xml'),
    @('Defs\ThoughtDefs\Apparel\Thoughts_NipplePiercing.xml', 'Defs\ThoughtDefs\Thoughts_NipplePiercing.xml')
)
foreach ($pair in $thoughtFiles) {
    Copy-DefFile $pair[0] $pair[1]
}

Write-Host 'S16 gap port script finished.'
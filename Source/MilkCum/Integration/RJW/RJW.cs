using HarmonyLib;
using Verse;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using rjw;
using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Lactation.Comps;
using MilkCum.Fluids.Lactation.Helpers;
using MilkCum.Harmony;

namespace MilkCum.RJW;

// 只处理本命名空间内的 patch 类，避免 PatchAll 扫描整个程序集
// 若你修改了本文件，请务必重新编译并将新 MilkCum.dll 复制到 Mod 的 Assemblies 与 Versions/1.6/Assemblies。
[StaticConstructorOnStartup]
internal static class ApplyPatches
{
    private static readonly HarmonyLib.Harmony Harmony;

    static ApplyPatches()
    {
        if (MilkCum.Core.MilkCumSafeBoot.Enabled)
        {
            Harmony = null;
            return;
        }
        Harmony = new HarmonyLib.Harmony("com.akaster.rimworld.mod.equalmilking.rjw");
        Log.Message("[MilkCum]: RJW Loaded, Patching...");
        if (AccessTools.TypeByName("SexFluidDef") == null)
        {
            Log.Warning("[MilkCum]: RJW version too old, aborting.");
            return;
        }
        // 只处理本命名空间内的 patch 类
        new PatchClassProcessor(Harmony, typeof(CompAssignableToPawn_Box_Patch)).Patch();
        new PatchClassProcessor(Harmony, typeof(Hediff_BasePregnancy_Patch)).Patch();
        new PatchClassProcessor(Harmony, typeof(JobDriver_Sex_OrgasmMilk_Patch)).Patch();
    }
}
[HarmonyPatch(typeof(PawnMilkPoolExtensions))]
public static class CompAssignableToPawn_Box_Patch
{
    [HarmonyPostfix]
    [HarmonyPatch(nameof(PawnMilkPoolExtensions.MilkAmount))]
    public static void GetMilkAmount_Postfix(Pawn pawn, ref float __result)
    {
        IEnumerable<ISexPartHediff> breasts = pawn.GetBreasts();
        if (!breasts.EnumerableNullOrEmpty())
        {
            // Multiplier
            float multiplier = breasts.Select(b => b.GetPartComp().FluidMultiplier).Sum();
            if (multiplier == 0)
            {
                Alert_FluidMultiplier.Culprits.Add(pawn);
            }
            else
            {
                Alert_FluidMultiplier.Culprits.Remove(pawn);
            }
            __result *= multiplier;
        }
    }
    [HarmonyPrefix]
    [HarmonyPatch(nameof(PawnMilkPoolExtensions.MilkDef))]
    public static bool GetMilkProductDef_Prefix(Pawn pawn, ref ThingDef __result)
    {
        __result = null;
        IEnumerable<ISexPartHediff> breasts = pawn.GetBreasts();
        if (!breasts.EnumerableNullOrEmpty())
        {
            foreach (ISexPartHediff breast in breasts)
            {
                if (breast.GetPartComp()?.Fluid?.consumable is ThingDef consumable && consumable.defName != "Milk")
                {
                    __result = consumable;
                    return false;
                }
            }
        }
        return true;
    }
}
[HarmonyPatch(typeof(Hediff_BasePregnancy))]
public static class Hediff_BasePregnancy_Patch
{
    /// <summary>RJW 分娩后追加：优先尊重 RJW/原版已完成的分娩与泌乳状态，再执行本 mod 的乳池初始化与附加效果。</summary>
    [HarmonyPostfix]
    [HarmonyPatch(nameof(Hediff_BasePregnancy.PostBirth))]
    public static void PostBirth_Postfix(Pawn mother, Pawn baby)
    {
        if (mother == null || !mother.IsMilkable()) return;
        Hediff lactating = mother.health?.hediffSet?.GetFirstHediffOfDef(HediffDefOf.Lactating);
        if (lactating == null)
        {
            // Prefer RJW/original flow; only use this as a compatibility fallback.
            lactating = mother.health?.GetOrAddHediff(HediffDefOf.Lactating, mother.GetBreastOrChestPart());
            if (lactating == null) return;
        }

        lactating.Severity = Mathf.Max(lactating.Severity, 0.9999f);
        PoolModelBirthHelper.ApplyBirthPoolValues(mother);
        RjwExtendedCouplings.TryPostBirthInflowBurst(mother);
        MilkCumSettings.LactationLog($"RJW PostBirth lactation: {mother.Name}");
        MilkPermissionExtensions.TryGiveFirstLactationBirthMemory(mother);
    }
}

/// <summary>RJW 高潮产液（produceFluidOnOrgasm）：高潮时若该角色泌乳且乳房 Def 标记 produceFluidOnOrgasm，则向对应乳池追加少量奶量（AddMilkToKeys）。房事奶劲见 <see cref="RJWSexAndFertility.ApplyPostSexLactationBoost"/>（总闸、Δs、RJW 已加载）。</summary>
[HarmonyPatch(typeof(JobDriver_Sex), nameof(JobDriver_Sex.Orgasm))]
public static class JobDriver_Sex_OrgasmMilk_Patch
{
    /// <summary>每条虚拟储奶格（<c>_L</c>/<c>_R</c>）各追加的池单位基数；多解剖行共一颗乳房时按行数摊薄 <c>perRow</c>，每行仍对左右各加一整份 <c>perRow</c>。</summary>
    private const float PoolUnitsPerOrgasmPerBreastSide = 0.05f;

    [HarmonyPostfix]
    public static void Postfix(JobDriver_Sex __instance)
    {
        Pawn pawn = __instance?.pawn;
        if (pawn == null || pawn.Dead) return;
        if (!pawn.IsLactating()) return;
        var comp = pawn.CompEquallyMilkable();
        if (comp == null) return;
        if (!ModIntegrationGates.RjwModActive) return;
        var list = pawn.GetBreastListOrEmpty();
        if (list.Count == 0) return;
        var entries = comp.GetResolvedBreastPoolEntries();
        if (entries == null || entries.Count == 0) return;
        var sideRows = comp.GetCachedSideRowsIfValid() ?? RjwBreastPoolEconomy.GetBreastPoolSideRows(pawn);
        var toAdd = new List<(string key, float addAmount, float cap)>();
        for (int i = 0; i < list.Count; i++)
        {
            var h = list[i];
            if (h?.def is not HediffDef_SexPart def || !def.produceFluidOnOrgasm) continue;
            int nMatch = 0;
            for (int r = 0; r < sideRows.Count; r++)
            {
                if (sideRows[r].BreastHediff == h) nMatch++;
            }
            if (nMatch <= 0) continue;
            float perRow = PoolUnitsPerOrgasmPerBreastSide / nMatch;
            for (int r = 0; r < sideRows.Count; r++)
            {
                if (sideRows[r].BreastHediff != h) continue;
                RjwBreastPoolEconomy.AppendOrgasmMilkTargetsForSideRow(sideRows[r], perRow, entries, toAdd);
            }
        }
        if (toAdd.Count > 0)
        {
            comp.AddMilkToKeys(toAdd);
            comp.TriggerInflowEventBurst();
        }
    }
}

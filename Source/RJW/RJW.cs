using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.HarmonyPatches;
using RimWorld;
using rjw;
using rjw.Modules.Interactions;
using UnityEngine;
using Verse;

namespace MilkCum.RJW;

/// <summary>
/// 统一注册 <c>MilkCum.RJW</c> 命名空间内全部 [HarmonyPatch]。
/// 主入口 EqualMilking 会跳过本命名空间（防双挂），故必须在此显式 PatchClassProcessor。
/// </summary>
[StaticConstructorOnStartup]
internal static class ApplyPatches
{
    private static readonly Harmony Harmony;

    static ApplyPatches()
    {
        Harmony = new Harmony("com.akaster.rimworld.mod.equalmilking.rjw");
        Log.Message("[Equal Milking]: RJW Loaded, Patching...");
        if (AccessTools.TypeByName("SexFluidDef") == null)
        {
            Log.Warning("[Equal Milking]: RJW version too old, aborting.");
            return;
        }

        int ok = 0;
        Type[] types;
        try
        {
            types = typeof(ApplyPatches).Assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException rtle)
        {
            types = rtle.Types ?? Array.Empty<Type>();
        }

        foreach (Type type in types)
        {
            if (type == null) continue;
            string ns = type.Namespace ?? "";
            if (ns != "MilkCum.RJW" && !ns.StartsWith("MilkCum.RJW."))
                continue;
            bool hasPatch;
            try
            {
                hasPatch = type.GetCustomAttributes(typeof(HarmonyPatch), false).Length > 0;
            }
            catch (AmbiguousMatchException)
            {
                hasPatch = true;
            }
            if (!hasPatch) continue;
            try
            {
                new PatchClassProcessor(Harmony, type).Patch();
                ok++;
                Log.Message($"[Equal Milking]: RJW patched {type.Name}");
            }
            catch (Exception ex)
            {
                Log.Warning($"[Equal Milking]: RJW patch skipped {type.Name}: {ex.Message}");
            }
        }
        Log.Message($"[Equal Milking]: RJW patches applied: {ok}");
    }
}
[HarmonyPatch(typeof(ExtensionHelper))]
public static class CompAssignableToPawn_Box_Patch
{
    [HarmonyPostfix]
    [HarmonyPatch(nameof(ExtensionHelper.MilkAmount))]
    public static void GetMilkAmount_Postfix(Pawn pawn, ref float __result)
    {
        IEnumerable<ISexPartHediff> breasts = BreastsOf(pawn);
        if (!breasts.EnumerableNullOrEmpty())
        {
            // Multiplier
            float multiplier = breasts.Sum(b => b?.GetPartComp()?.FluidMultiplier ?? 0f);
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
    [HarmonyPatch(nameof(ExtensionHelper.MilkDef))]
    public static bool GetMilkProductDef_Prefix(Pawn pawn, ref ThingDef __result)
    {
        __result = null;
        IEnumerable<ISexPartHediff> breasts = BreastsOf(pawn);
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

    static IEnumerable<ISexPartHediff> BreastsOf(Pawn pawn)
    {
        var breasts = pawn?.GetLewdParts()?.Breasts;
        if (breasts == null) yield break;
        foreach (var breast in breasts)
            if (breast?.SexPart != null) yield return breast.SexPart;
    }
}
[HarmonyPatch(typeof(Hediff_BasePregnancy))]
public static class Hediff_BasePregnancy_Patch
{
    /// <summary>RJW 分娩：与原版 DoBirthSpawn 一致，为母亲加 Lactating 并统一调用 ApplyBirthPoolValues（设计原则 2：分娩入口统一）。</summary>
    [HarmonyPrefix]
    [HarmonyPatch(nameof(Hediff_BasePregnancy.PostBirth))]
    public static void PostBirth_Prefix(Pawn mother, Pawn baby)
    {
        if (mother.IsMilkable())
        {
            Hediff lactating = mother.health.GetOrAddHediff(HediffDefOf.Lactating, mother.GetBreastOrChestPart());
            if (lactating != null)
            {
                lactating.Severity = Mathf.Max(lactating.Severity, 0.9999f);
            }
            PoolModelBirthHelper.ApplyBirthPoolValues(mother);
            ExtensionHelper.TryGiveFirstLactationBirthMemory(mother);
        }
        if (mother.IsInLactatingState() && mother.CompEquallyMilkable() is CompEquallyMilkable comp && mother.CanBreastfeedEver(baby))
        {
            // 谁可以使用我的奶：名单默认预填子女+伴侣
        }
    }
}

using System.Reflection;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>启用奶质量时，带 CompShowProducer.milkQuality 的产物市价 × (0.5+0.5×q)。</summary>
[HarmonyPatch]
public static class MilkQualityMarketPatch
{
    /// <summary>1.7：仅 GetStatValue(Thing, StatDef, bool, int) 这一重载。</summary>
    static MethodBase TargetMethod()
    {
        return AccessTools.Method(typeof(StatExtension), nameof(StatExtension.GetStatValue),
            new[] { typeof(Thing), typeof(StatDef), typeof(bool), typeof(int) });
    }

    /// <summary>目标重载不存在（未来版本变动）时静默跳过补丁。</summary>
    static bool Prepare() => TargetMethod() != null;

    [HarmonyPostfix]
    public static void Postfix(Thing thing, StatDef stat, bool applyPostProcess, int cacheStaleAfterTicks, ref float __result)
    {
        if (stat != StatDefOf.MarketValue)
            return;
        if (!MilkCumSettings.enableMilkQuality || thing == null)
            return;
        var show = thing.TryGetComp<CompShowProducer>();
        if (show == null || show.milkQuality < 0f)
            return;
        __result *= 0.5f + 0.5f * Mathf.Clamp01(show.milkQuality);
        __result *= MilkCum.Milk.Helpers.EcoSocialHelper.GetCelebrityMarketMult(thing);
    }
}

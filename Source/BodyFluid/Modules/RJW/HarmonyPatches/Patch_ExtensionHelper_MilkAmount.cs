using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using BodyFluid.Core;
using rjw;
using rjw.Modules.Interactions;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.RJW;

/// <summary>
/// 挤奶上限乘乳房流体分量：SoftSqrt 用 Def×partFluid（不含尺寸）；
/// FullFluidMultiplier 用完整 Comp.FluidMultiplier。Fluid.consumable 可覆盖奶 Def。
/// </summary>
[HarmonyPatch]
public static class Patch_ExtensionHelper_MilkAmount
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(PawnMilkQueryExtensions), nameof(PawnMilkQueryExtensions.MilkAmount))]
    public static void MilkAmount_Postfix(Pawn pawn, ref float __result)
    {
        IEnumerable<ISexPartHediff> breasts = BreastsOf(pawn);
        if (breasts.EnumerableNullOrEmpty()) return;

        // 关尺寸：与池 fluid=1 对齐，每对贡献 1，不吃 FM；不挂流体为零警报
        if (!BodyFluidSettings.rjwBreastSizeEnabled)
        {
            int pairs = 0;
            foreach (var b in breasts)
            {
                if (b == null) continue;
                if (b is Hediff excluded && RJWBreastTypeProfile.Get(excluded.def).ExcludeFromMilkPool) continue;
                pairs++;
            }
            if (pairs <= 0)
            {
                Alert_FluidMultiplier.Culprits.Remove(pawn);
                __result = 0f;
                return;
            }
            Alert_FluidMultiplier.Culprits.Remove(pawn);
            __result *= pairs;
            return;
        }

        float multiplier = 0f;
        float rawSum = 0f;
        int n = 0;
        bool fullFm = BodyFluidSettings.breastFlowSizeMode == BreastFlowSizeMode.FullFluidMultiplier;
        foreach (var b in breasts)
        {
            Hediff hed = b as Hediff;
            if (hed != null && RJWBreastTypeProfile.Get(hed.def).ExcludeFromMilkPool) continue;
            // SoftSqrt：未钳 Def×part（与流速基倍同源）；Full：原始 Comp.FM。Alert 看 rawSum，乘子再 Clamp 0～3。
            float m = fullFm
                ? (b?.GetPartComp()?.FluidMultiplier ?? 0f)
                : BreastPoolExtensions.GetSizeIndependentBreastFluidBaseRaw(hed);
            rawSum += float.IsFinite(m) ? m : 0f;
            multiplier += BreastPoolExtensions.ClampFluidMultiplier(m);
            n++;
        }
        if (n <= 0)
        {
            Alert_FluidMultiplier.Culprits.Remove(pawn);
            __result = 0f;
            return;
        }
        if (rawSum <= 0f)
            Alert_FluidMultiplier.Culprits.Add(pawn);
        else
            Alert_FluidMultiplier.Culprits.Remove(pawn);
        __result *= multiplier;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PawnMilkQueryExtensions), nameof(PawnMilkQueryExtensions.MilkDef))]
    public static bool MilkDef_Prefix(Pawn pawn, ref ThingDef __result)
    {
        if (pawn == null) return true;
        if (ModsConfig.AnomalyActive && pawn.IsEntity && BodyFluidDefOf.BodyFluid_AlienMilk != null)
            return true;
        if (pawn.genes?.GenesListForReading.Any(x => x.Active && x.def.defName.StartsWith(Constants.MILK_TYPE_PREFIX)) == true)
            return true;

        __result = null;
        IEnumerable<ISexPartHediff> breasts = BreastsOf(pawn);
        if (breasts.EnumerableNullOrEmpty()) return true;

        foreach (ISexPartHediff breast in breasts)
        {
            if (breast is Hediff excluded && RJWBreastTypeProfile.Get(excluded.def).ExcludeFromMilkPool) continue;
            if (breast.GetPartComp()?.Fluid?.consumable is ThingDef consumable && consumable.defName != "Milk")
            {
                __result = consumable;
                return false;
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

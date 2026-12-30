using System.Collections.Generic;
using System.Linq;
using BodyFluid.Core;
using BodyFluid.Data;
using BodyFluid.Lactation;
using rjw;
using rjw.Modules.Interactions;
using Verse;

namespace BodyFluid.RJW;

/// <summary>
/// 挤奶上限与奶 Def 的 RJW 乳房流体分量修正（原 Patch_ExtensionHelper_MilkAmount 自补丁直接内联调用）。
/// </summary>
public static class RjwMilkAmountHelper
{
    public static void ApplyMilkAmountMultiplier(Pawn pawn, ref float result)
    {
        IEnumerable<ISexPartHediff> breasts = BreastsOf(pawn);
        if (breasts.EnumerableNullOrEmpty()) return;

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
                result = 0f;
                return;
            }
            Alert_FluidMultiplier.Culprits.Remove(pawn);
            result *= pairs;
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
            result = 0f;
            return;
        }
        if (rawSum <= 0f)
            Alert_FluidMultiplier.Culprits.Add(pawn);
        else
            Alert_FluidMultiplier.Culprits.Remove(pawn);
        result *= multiplier;
    }

    public static bool TryOverrideMilkDef(Pawn pawn, out ThingDef result)
    {
        result = null;
        if (pawn == null) return false;
        if (ModsConfig.AnomalyActive && pawn.IsEntity && BodyFluidDefOf.BodyFluid_AlienMilk != null)
            return false;
        if (pawn.genes?.GenesListForReading.Any(x => x.Active && x.def.defName.StartsWith(Constants.MILK_TYPE_PREFIX)) == true)
            return false;

        IEnumerable<ISexPartHediff> breasts = BreastsOf(pawn);
        if (breasts.EnumerableNullOrEmpty()) return false;

        foreach (ISexPartHediff breast in breasts)
        {
            if (breast is Hediff excluded && RJWBreastTypeProfile.Get(excluded.def).ExcludeFromMilkPool) continue;
            if (breast.GetPartComp()?.Fluid?.consumable is ThingDef consumable && consumable.defName != "Milk")
            {
                result = consumable;
                return true;
            }
        }
        return false;
    }

    static IEnumerable<ISexPartHediff> BreastsOf(Pawn pawn)
    {
        var breasts = pawn?.GetLewdParts()?.Breasts;
        if (breasts == null) yield break;
        foreach (var breast in breasts)
            if (breast?.SexPart != null) yield return breast.SexPart;
    }
}

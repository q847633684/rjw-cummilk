using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>仅机挤、禁自手挤、长期高压满池或高耐受 → 「被当产奶牲畜」情境心情。</summary>
public class ThoughtWorker_TreatedAsMilkLivestock : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        if (p?.RaceProps?.Humanlike != true) return ThoughtState.Inactive;
        if (!p.IsLactating()) return ThoughtState.Inactive;
        if (BodyFluid.RJW.RjwBondageHelper.ForcesLivestockThought(p))
            return ThoughtState.ActiveAtStage(0);
        var comp = p.Comp_BodyFluidMilkable();
        if (comp?.MilkSettings == null) return ThoughtState.Inactive;
        if (comp.MilkSettings.allowSelfHand) return ThoughtState.Inactive;
        // 自机挤关、但他人机挤名单非空时仍算有机挤路径（狱卒押上挤奶机）
        bool hasMachinePath = comp.MilkSettings.allowSelfMachine
            || (comp.allowedMachineMilkers != null && comp.allowedMachineMilkers.Exists(x => x != null && !x.Destroyed));
        if (!hasMachinePath) return ThoughtState.Inactive;
        // 手挤名单非空则仍有人际挤奶路径
        if (comp.allowedHandMilkers != null && comp.allowedHandMilkers.Exists(x => x != null && !x.Destroyed))
            return ThoughtState.Inactive;

        bool industrial = LactationSocialHelper.IndustrialLowersLivestockThreshold(p)
            && !LactationSocialHelper.ExemptsLivestockShame(p);
        int fullTicksNeed = industrial ? 48000 : 60000;
        float fillNeed = industrial ? 0.85f : 0.9f;
        bool longFull = comp.TicksFullPool >= fullTicksNeed;
        float tol = 0f;
        var tolHediff = p.health?.hediffSet?.GetFirstHediffOfDef(BodyFluid.Core.BodyFluidDefOf.BodyFluid_Prolactin_Tolerance);
        if (tolHediff != null) tol = tolHediff.Severity;
        bool highTol = tol >= 0.55f;
        float fillRatio = comp.Fullness / Mathf.Max(0.01f, comp.maxFullness);
        if (!longFull && !highTol && fillRatio < fillNeed) return ThoughtState.Inactive;
        return ThoughtState.ActiveAtStage(0);
    }
}

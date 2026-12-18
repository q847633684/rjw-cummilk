using System.Linq;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Compat;

/// <summary>Ideology 软读 precept / 角色（无硬依赖 Issue 流程之外的 API）。</summary>
public static class IdeoCompat
{
    public static bool HasPrecept(Pawn pawn, string preceptDefName)
    {
        if (pawn?.Ideo == null || string.IsNullOrEmpty(preceptDefName)) return false;
        var def = DefDatabase<PreceptDef>.GetNamedSilentFail(preceptDefName);
        if (def == null) return false;
        return pawn.Ideo.PreceptsListForReading.Any(pr => pr?.def == def);
    }

    public static bool HasIdeoRole(Pawn pawn, string rolePreceptDefName)
    {
        if (pawn?.Ideo == null || string.IsNullOrEmpty(rolePreceptDefName)) return false;
        var role = pawn.Ideo.GetRole(pawn);
        return role?.def?.defName == rolePreceptDefName;
    }

    public static void TryMemory(Pawn pawn, string thoughtDefName)
    {
        if (pawn?.needs?.mood?.thoughts?.memories == null) return;
        var thought = DefDatabase<ThoughtDef>.GetNamedSilentFail(thoughtDefName);
        if (thought == null) return;
        pawn.needs.mood.thoughts.memories.TryGainMemory(thought);
    }

    public static void TryMemory(Pawn pawn, ThoughtDef thought)
    {
        if (pawn?.needs?.mood?.thoughts?.memories == null || thought == null) return;
        pawn.needs.mood.thoughts.memories.TryGainMemory(thought);
    }

    /// <summary>挤奶完成：神圣/牧场戒律 + 挤奶师 duty。fullnessRatioBeforeDrain 为扣池前满度比例。</summary>
    public static void NotifyMilked(Pawn producer, Pawn doer, bool allowed, float fullnessRatioBeforeDrain = -1f)
    {
        if (!ModsConfig.IdeologyActive || producer == null) return;
        if (HasPrecept(producer, "MilkCum_Milking_Sacred") && !allowed && doer != null && doer != producer)
            TryMemory(producer, "MilkCum_Ideo_ForcedMilkingSin");

        float ratio = fullnessRatioBeforeDrain;
        if (ratio < 0f)
        {
            var comp = producer.CompMilkCumMilkable();
            float maxF = UnityEngine.Mathf.Max(0.01f, comp?.maxFullness ?? 1f);
            ratio = (comp?.Fullness ?? 0f) / maxF;
        }

        if (HasPrecept(producer, "MilkCum_Milking_RanchUtility"))
        {
            if (ratio >= 0.5f || producer.health?.hediffSet?.HasHediff(MilkCumDefOf.MilkCum_BreastsEngorged) == true)
                TryMemory(producer, "MilkCum_Ideo_RanchMilkingDuty");
            if (doer != null && doer != producer && HasPrecept(doer, "MilkCum_Milking_RanchUtility"))
                TryMemory(doer, "MilkCum_Ideo_RanchMilkingDuty");
        }

        // 挤奶师：仅工单挤高满度时 duty（不做乳母）
        if (doer != null && doer != producer && HasIdeoRole(doer, "MilkCum_IdeoRole_Milker") && MilkCumDefOf.MilkCum_Ideo_MilkerDuty != null)
        {
            bool highFull = ratio >= 0.45f || producer.health?.hediffSet?.HasHediff(MilkCumDefOf.MilkCum_BreastsEngorged) == true;
            if (highFull)
                TryMemory(doer, MilkCumDefOf.MilkCum_Ideo_MilkerDuty);
        }
    }

    /// <summary>允许名单内吸奶/哺乳完成：神圣祝福；泌乳喂食方若为乳母角色得 duty（非工业挤奶）。</summary>
    public static void NotifyConsensualNursing(Pawn producer)
    {
        if (!ModsConfig.IdeologyActive || producer == null) return;
        if (HasPrecept(producer, "MilkCum_Milking_Sacred"))
            TryMemory(producer, "MilkCum_Ideo_ConsensualNursingBlessed");
        if (HasIdeoRole(producer, "MilkCum_IdeoRole_WetNurse") && MilkCumDefOf.MilkCum_Ideo_WetNurseDuty != null)
            TryMemory(producer, MilkCumDefOf.MilkCum_Ideo_WetNurseDuty);
    }

    /// <summary>食用普通人奶制品：人奶饮膳戒律（不含异形奶）。</summary>
    public static void NotifyIngestedHumanMilkProduct(Pawn ingester, Thing product)
    {
        if (!ModsConfig.IdeologyActive || ingester == null || product?.def == null) return;
        if (!IsHumanMilkish(product)) return;
        if (HasPrecept(ingester, "MilkCum_MilkDiet_Required") && MilkCumDefOf.MilkCum_Ideo_MilkDietRequired != null)
            TryMemory(ingester, MilkCumDefOf.MilkCum_Ideo_MilkDietRequired);
        if (HasPrecept(ingester, "MilkCum_MilkDiet_Forbidden") && MilkCumDefOf.MilkCum_Ideo_MilkDietForbidden != null)
            TryMemory(ingester, MilkCumDefOf.MilkCum_Ideo_MilkDietForbidden);
    }

    static bool IsHumanMilkish(Thing product)
    {
        if (product?.def == null) return false;
        if (FluidRecipeExtender.HasHumanMilk(product)) return true;
        ThingDef def = product.def;
        if (def == MilkCumDefOf.MilkCum_HumanMilk) return true;
        string n = def.defName ?? "";
        return n.StartsWith("MilkCum_HumanMilk") || n == "VCE_HumanMilkCheese";
    }
}

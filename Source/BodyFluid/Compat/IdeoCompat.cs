using System.Linq;
using BodyFluid.Core;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Compat;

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
    public static void NotifyMilked(Pawn producer, Pawn doer, bool allowed, float fullnessRatioBeforeDrain = -1f, bool machineMilking = false)
    {
        if (!ModsConfig.IdeologyActive || producer == null) return;
        NotifyMilkingMethodMood(producer, machineMilking, allowed);
        if (HasPrecept(producer, "BodyFluid_Milking_Sacred") && !allowed && doer != null && doer != producer)
            TryMemory(producer, "BodyFluid_Ideo_ForcedMilkingSin");

        float ratio = fullnessRatioBeforeDrain;
        if (ratio < 0f)
        {
            var comp = producer.Comp_BodyFluidMilkable();
            float maxF = UnityEngine.Mathf.Max(0.01f, comp?.maxFullness ?? 1f);
            ratio = (comp?.Fullness ?? 0f) / maxF;
        }

        if (HasPrecept(producer, "BodyFluid_Milking_RanchUtility"))
        {
            if (ratio >= 0.5f || producer.health?.hediffSet?.HasHediff(BodyFluidDefOf.BodyFluid_BreastsEngorged) == true)
                TryMemory(producer, "BodyFluid_Ideo_RanchMilkingDuty");
            if (doer != null && doer != producer && HasPrecept(doer, "BodyFluid_Milking_RanchUtility"))
                TryMemory(doer, "BodyFluid_Ideo_RanchMilkingDuty");
        }

        // 挤奶师：仅工单挤高满度时 duty（不做乳母）
        if (doer != null && doer != producer && HasIdeoRole(doer, "BodyFluid_IdeoRole_Milker") && BodyFluidDefOf.BodyFluid_Ideo_MilkerDuty != null)
        {
            bool highFull = ratio >= 0.45f || producer.health?.hediffSet?.HasHediff(BodyFluidDefOf.BodyFluid_BreastsEngorged) == true;
            if (highFull)
                TryMemory(doer, BodyFluidDefOf.BodyFluid_Ideo_MilkerDuty);
        }
    }

    public static bool IsFluidSacred(Pawn p) => ModsConfig.IdeologyActive && HasPrecept(p, "BodyFluid_FluidEthics_Sacred");
    public static bool IsFluidUtility(Pawn p) => ModsConfig.IdeologyActive && (HasPrecept(p, "BodyFluid_FluidEthics_Utility") || HasPrecept(p, "BodyFluid_Milking_RanchUtility"));
    public static bool IsFluidHedonistic(Pawn p) => ModsConfig.IdeologyActive && HasPrecept(p, "BodyFluid_FluidEthics_Hedonistic");
    public static bool IsFluidTaboo(Pawn p) => ModsConfig.IdeologyActive && HasPrecept(p, "BodyFluid_FluidEthics_Taboo");

    public static float MilkerSpeedMultiplier(Pawn doer)
        => ModsConfig.IdeologyActive && HasIdeoRole(doer, "BodyFluid_IdeoRole_Milker") ? 1.25f : 1f;

    public static float MilkerInflammationMultiplier(Pawn doer)
        => ModsConfig.IdeologyActive && HasIdeoRole(doer, "BodyFluid_IdeoRole_Milker") ? 0.65f : 1f;

    public static float WetNurseSpeedMultiplier(Pawn feeder)
        => ModsConfig.IdeologyActive && HasIdeoRole(feeder, "BodyFluid_IdeoRole_WetNurse") ? 1.25f : 1f;

    /// <summary>饮用精液/潮吹液的 Ideology 体液伦理反馈。</summary>
    public static void NotifyBodyFluidIngested(Pawn ingester, Pawn producer, bool isPartner)
    {
        if (!ModsConfig.IdeologyActive || ingester == null) return;
        if (IsFluidHedonistic(ingester))
            TryMemory(ingester, "BodyFluid_Ideo_FluidHedonisticThrill");
        else if (IsFluidTaboo(ingester))
            TryMemory(ingester, "BodyFluid_Ideo_FluidTabooDisgust");
        else if (IsFluidSacred(ingester) && isPartner)
            TryMemory(ingester, "BodyFluid_Ideo_FluidSacredBlessed");
        if (producer != null && producer != ingester && isPartner && IsFluidSacred(producer))
            TryMemory(producer, "BodyFluid_Ideo_FluidSacredBlessed");
    }

    /// <summary>便携生殖器泵触发真实高潮的 Ideology 体液伦理反馈。</summary>
    public static void NotifyGenitalPumpOrgasm(Pawn wearer, bool forcedActive)
    {
        if (!ModsConfig.IdeologyActive || wearer == null) return;
        if (forcedActive)
        {
            if (IsFluidHedonistic(wearer))
                TryMemory(wearer, "BodyFluid_Ideo_FluidHedonisticThrill");
            else if (IsFluidSacred(wearer))
                TryMemory(wearer, "BodyFluid_Ideo_FluidSacredViolation");
            else if (IsFluidTaboo(wearer))
                TryMemory(wearer, "BodyFluid_Ideo_FluidTabooDisgust");
        }
        else if (IsFluidTaboo(wearer))
        {
            TryMemory(wearer, "BodyFluid_Ideo_FluidTabooDisgust");
        }
    }

    /// <summary>精液灌注注射的 Ideology 体液伦理反馈。</summary>
    public static void NotifySemenInfusion(Pawn recipient, Pawn donor)
    {
        if (!ModsConfig.IdeologyActive || recipient == null) return;
        bool isPartner = donor != null && LovePartnerRelationUtility.LovePartnerRelationExists(recipient, donor);
        if (IsFluidHedonistic(recipient))
            TryMemory(recipient, "BodyFluid_Ideo_FluidHedonisticThrill");
        else if (IsFluidTaboo(recipient))
            TryMemory(recipient, "BodyFluid_Ideo_FluidTabooDisgust");
        else if (isPartner && IsFluidSacred(recipient))
            TryMemory(recipient, "BodyFluid_Ideo_FluidSacredBlessed");
    }

    /// <summary>允许名单内吸奶/哺乳完成：神圣祝福；乳母角色履职并安抚被哺乳者。</summary>
    public static void NotifyConsensualNursing(Pawn producer, Pawn recipient = null)
    {
        if (!ModsConfig.IdeologyActive || producer == null) return;
        if (HasPrecept(producer, "BodyFluid_Milking_Sacred"))
            TryMemory(producer, "BodyFluid_Ideo_ConsensualNursingBlessed");
        if (HasIdeoRole(producer, "BodyFluid_IdeoRole_WetNurse"))
        {
            if (BodyFluidDefOf.BodyFluid_Ideo_WetNurseDuty != null)
                TryMemory(producer, BodyFluidDefOf.BodyFluid_Ideo_WetNurseDuty);
            if (recipient != null && recipient != producer)
                TryMemory(recipient, "BodyFluid_Ideo_WetNurseSoothed");
        }
    }

    /// <summary>
    /// 挤奶伦理 × 手挤/机挤：给被挤者按戒律档位与挤奶方式加心情记忆。
    /// 神圣挤奶：自愿/允许的手挤 +2（非自愿手挤不给），机挤 -3；牧场式挤奶：手挤 +1，机挤 +3；挤奶禁忌：手挤 -2，机挤 -4。
    /// </summary>
    public static void NotifyMilkingMethodMood(Pawn producer, bool machineMilking, bool allowed = true)
    {
        if (!ModsConfig.IdeologyActive || producer?.RaceProps?.Humanlike != true) return;
        string thought = null;
        if (HasPrecept(producer, "BodyFluid_Milking_Sacred"))
            // 非自愿的手挤已由「被迫挤奶」负心情处理，不再给神圣手挤的正面心情
            thought = machineMilking ? "BodyFluid_Ideo_SacredMachineMilked" : (allowed ? "BodyFluid_Ideo_SacredHandMilked" : null);
        else if (HasPrecept(producer, "BodyFluid_Milking_RanchUtility"))
            thought = machineMilking ? "BodyFluid_Ideo_RanchMachineMilked" : "BodyFluid_Ideo_RanchHandMilked";
        else if (HasPrecept(producer, "BodyFluid_Milking_Taboo"))
            thought = machineMilking ? "BodyFluid_Ideo_TabooMachineMilked" : "BodyFluid_Ideo_TabooHandMilked";
        if (thought != null)
            TryMemory(producer, thought);
    }

    /// <summary>
    /// 判定一次工单挤奶算机挤还是手挤，沿用现有手挤/机挤权限的区分：
    /// 自挤上机格（job 的 TargetB 是挤奶台）算机挤，自挤无台算手挤；
    /// 他人挤奶时，执行者只在机挤名单算机挤，只在手挤名单算手挤；
    /// 两边都在或都不在（持钥强行等）时，沿用选台规则：job 带了挤奶台即按机挤。
    /// </summary>
    public static bool IsMachineMilkingSession(Pawn producer, Pawn doer, Building_Milking spot)
    {
        if (producer == null) return false;
        if (doer == null || doer == producer) return spot != null;
        bool hand = MilkPermissionExtensions.IsAllowedHandMilker(producer, doer);
        bool machine = MilkPermissionExtensions.IsAllowedMachineMilker(producer, doer);
        if (machine && !hand) return true;
        if (hand && !machine) return false;
        return spot != null;
    }

    /// <summary>人奶供给戒律：消费者按其信仰对供奶的产主产生好感或反感（社交记忆）。</summary>
    public static void NotifyMilkProvided(Pawn consumer, Pawn producer)
    {
        if (!ModsConfig.IdeologyActive || consumer == null || producer == null || producer == consumer) return;
        if (consumer.RaceProps?.Humanlike != true || producer.RaceProps?.Humanlike != true) return;
        if (consumer.needs?.mood?.thoughts?.memories == null) return;
        string thought = null;
        if (HasPrecept(consumer, "BodyFluid_MilkProvision_Respected"))
            thought = "BodyFluid_Ideo_MilkProviderRespected";
        else if (HasPrecept(consumer, "BodyFluid_MilkProvision_Despised"))
            thought = "BodyFluid_Ideo_MilkProviderDespised";
        if (thought == null) return;
        var def = DefDatabase<ThoughtDef>.GetNamedSilentFail(thought);
        if (def == null) return;
        consumer.needs.mood.thoughts.memories.TryGainMemory(def, producer);
    }

    /// <summary>食用人奶制品时，按制品上的产主盖章结算供给端戒律。多人混合来源不结算。</summary>
    public static void NotifyMilkProductProvided(Pawn consumer, Thing product)
    {
        if (!ModsConfig.IdeologyActive || consumer == null || product?.def == null) return;
        if (!IsHumanMilkish(product)) return;
        var show = product.TryGetComp<BodyFluid.Gear.Comp_ShowProducer>();
        if (show == null || show.mixedProducer || show.producer == null) return;
        NotifyMilkProvided(consumer, show.producer);
    }

    /// <summary>食用普通人奶制品：人奶饮膳戒律（不含异形奶）。</summary>
    public static void NotifyIngestedHumanMilkProduct(Pawn ingester, Thing product)
    {
        if (!ModsConfig.IdeologyActive || ingester == null || product?.def == null) return;
        if (!IsHumanMilkish(product)) return;
        if (HasPrecept(ingester, "BodyFluid_MilkDiet_Required") && BodyFluidDefOf.BodyFluid_Ideo_MilkDietRequired != null)
            TryMemory(ingester, BodyFluidDefOf.BodyFluid_Ideo_MilkDietRequired);
        if (HasPrecept(ingester, "BodyFluid_MilkDiet_Forbidden") && BodyFluidDefOf.BodyFluid_Ideo_MilkDietForbidden != null)
            TryMemory(ingester, BodyFluidDefOf.BodyFluid_Ideo_MilkDietForbidden);
    }

    static bool IsHumanMilkish(Thing product)
    {
        if (product?.def == null) return false;
        if (FluidRecipeExtender.HasHumanMilk(product)) return true;
        ThingDef def = product.def;
        if (def == BodyFluidDefOf.BodyFluid_HumanMilk) return true;
        string n = def.defName ?? "";
        return n.StartsWith("BodyFluid_HumanMilk") || n == "VCE_HumanMilkCheese";
    }
}

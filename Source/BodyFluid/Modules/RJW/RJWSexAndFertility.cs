using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using BodyFluid.Compat;
using BodyFluid.Core;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.RJW;

/// <summary>哺乳后性爱额外满足 Need_Sex；泌乳期怀孕概率乘数；性互动中泌乳状态（Thought）。P2a：按 sexType 分型。</summary>
public static class RJWSexAndFertility
{
    static readonly List<BreastPoolEntry> SexFertilityPoolScratch = new(8);

    private const float SexSatisfactionBonusAfterNursing = 0.06f;
    private const float SexStretchReliefQuirkSexNeed = 0.05f;
    private const float SexStretchReliefQuirkBreastSexNeed = 0.08f;
    private const float BreastContactQuirkLetdownMult = 1.3f;

    /// <summary>3.2：性交后为泌乳者增加少量回乳储备 U（若设置开启）。不抬 Severity，默认关。</summary>
    public static void ApplyPostSexLactationBoost(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null || !BodyFluidSettings.rjwSexAddsLactationBoost
            || BodyFluidSettings.rjwSexLactationBoostDeltaS <= 0f) return;
        var comp = pawn.LactatingHediffComp();
        if (comp == null) return;
        float deltaS = BodyFluidSettings.rjwSexLactationBoostDeltaS * BodyFluidSettings.GetRaceDrugDeltaSMultiplier(pawn);
        comp.AddReserveDays(deltaS / 0.5f);
    }

    /// <summary>性交后抬喷乳 R。胸部接触只抬更满侧；其它行为轻抬全侧。</summary>
    public static void ApplyPostSexLetdownBoost(Pawn pawn, bool breastContact, float stimulusMult = 1f)
    {
        if (pawn?.health?.hediffSet == null || !BodyFluidSettings.rjwSexBoostLetdown
            || !BodyFluidSettings.enableLetdownReflex) return;
        var comp = pawn.LactatingHediffComp();
        if (comp == null) return;
        pawn.GetBreastPoolEntries(SexFertilityPoolScratch);
        var entries = SexFertilityPoolScratch;
        if (entries == null || entries.Count == 0) return;
        float quirkBoost = breastContact && QuirksCompat.HasLactationQuirk(pawn)
            ? BreastContactQuirkLetdownMult
            : 1f;
        if (!breastContact)
        {
            foreach (var e in entries)
                comp.AddLetdownReflexStimulus(e.Key, stimulusMult * 0.65f * quirkBoost);
            return;
        }
        var milk = pawn.Comp_BodyFluidMilkable();
        string best = null;
        float bestF = -1f;
        for (int i = 0; i < entries.Count; i++)
        {
            float f = milk?.GetFullnessForKey(entries[i].Key) ?? 0f;
            if (f > bestF) { bestF = f; best = entries[i].Key; }
        }
        if (!string.IsNullOrEmpty(best))
            comp.AddLetdownReflexStimulus(best, stimulusMult * quirkBoost);
        RjwClimaxCompat.NotifyLactationOrLatexClimax(pawn, isLatexOverload: false);
        for (int i = 0; i < entries.Count; i++)
        {
            string key = entries[i].Key;
            if (key == best) continue;
            float f = milk?.GetFullnessForKey(key) ?? 0f;
            if (Mathf.Abs(f - bestF) <= 0.05f)
                comp.AddLetdownReflexStimulus(key, stimulusMult * 0.75f * quirkBoost);
        }
    }

    public static void GiveSexSatisfactionAfterNursing(Pawn pawn)
    {
        if (pawn?.needs == null || !BodyFluidSettings.rjwSexSatisfactionAfterNursingEnabled) return;
        if (!RJWLustIntegration.WasRecentlyNursed(pawn)) return;
        RJWLustIntegration.AddSexNeed(pawn, SexSatisfactionBonusAfterNursing);
    }

    /// <summary>性爱按侧泄撑大余量；锁胸不排；不算完整排空；抬被扣侧 R。</summary>
    public static void TrySexStretchRelief(Pawn pawn, bool breastContact)
    {
        if (pawn == null || !BodyFluidSettings.enableSexStretchMilkRelief) return;
        if (!pawn.IsInLactatingState()) return;
        if (RjwBondageHelper.IsBreastChastityLocked(pawn))
            return;
        var milk = pawn.TryGetComp<Comp_BodyFluidMilkable>();
        if (milk == null) return;
        var drainedKeys = new List<string>(4);
        // 胸部接触：只泄更满侧（及近满同档）；其它行为才泄全侧撑大
        List<string> onlyKeys = null;
        if (breastContact)
            onlyKeys = CollectBreastContactSideKeys(pawn, milk);
        bool demon = HasDemonBreasts(pawn);
        float plugMult = BodyFluid.Lactation.PlugEngorgementHelper.GetSexReliefDrainMult(pawn);
        // 一次扣量：塞子/恶魔放大可切入基础容量（勿二次 Drain，撑大余量已空）
        float amountMult = plugMult;
        if (demon && breastContact)
            amountMult *= 1.15f;
        float drained = milk.DrainStretchOverflowOnly(drainedKeys, onlyKeys, amountMult);
        if (drained <= 1e-4f) return;
        float letdownMult = breastContact ? (demon ? 1.7f : 1.35f) : 1f;
        letdownMult *= Mathf.Lerp(1f, plugMult, 0.5f);
        if (breastContact && QuirksCompat.HasLactationQuirk(pawn))
            letdownMult *= BreastContactQuirkLetdownMult;
        if (BodyFluidSettings.enableLetdownReflex && drainedKeys.Count > 0)
            pawn.LactatingHediffWithComps()?.OnGatheredLetdownByKeys(drainedKeys, letdownMult);
        if (QuirksCompat.HasLactationQuirk(pawn))
        {
            float sexNeed = breastContact ? SexStretchReliefQuirkBreastSexNeed : SexStretchReliefQuirkSexNeed;
            RJWLustIntegration.AddSexNeed(pawn, sexNeed);
        }
        // Demon 乳交：短暂抬奶质（盖章用 lastSuckle 口径旁路）
        if (demon && breastContact && drained > 1e-4f && BodyFluidSettings.enableMilkQuality)
            milk.demonClimaxQualityBoostUntilTick = Find.TickManager.TicksGame + 2500;
    }

    static List<string> CollectBreastContactSideKeys(Pawn pawn, Comp_BodyFluidMilkable milk)
    {
        pawn.GetBreastPoolEntries(SexFertilityPoolScratch);
        var entries = SexFertilityPoolScratch;
        var keys = new List<string>(2);
        if (entries == null || entries.Count == 0) return keys;
        string best = null;
        float bestF = -1f;
        for (int i = 0; i < entries.Count; i++)
        {
            float f = milk.GetFullnessForKey(entries[i].Key);
            if (f > bestF) { bestF = f; best = entries[i].Key; }
        }
        if (!string.IsNullOrEmpty(best))
            keys.Add(best);
        for (int i = 0; i < entries.Count; i++)
        {
            string key = entries[i].Key;
            if (key == best) continue;
            float f = milk.GetFullnessForKey(key);
            if (Mathf.Abs(f - bestF) <= 0.05f)
                keys.Add(key);
        }
        return keys;
    }

    static bool HasDemonBreasts(Pawn pawn)
    {
        if (RJWSexPartExtensions.IsDemonPawn(pawn)) return true;
        List<BreastPoolEntry> entries = null;
        if (pawn != null)
        {
            pawn.GetBreastPoolEntries(SexFertilityPoolScratch);
            entries = SexFertilityPoolScratch;
        }
        if (entries == null) return false;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].LustCatalystMult >= 1.55f)
                return true;
        }
        return false;
    }

    static void TryGainLactatingSexMemory(Pawn pawn)
    {
        if (pawn?.needs?.mood?.thoughts?.memories == null || !pawn.IsInLactatingState()) return;
        if (BodyFluidDefOf.BodyFluid_HadSexWhileLactating == null) return;
        Thought_Memory mem = (Thought_Memory)ThoughtMaker.MakeThought(BodyFluidDefOf.BodyFluid_HadSexWhileLactating);
        mem.moodPowerFactor = QuirksCompat.MoodFactor(pawn, positive: true);
        pawn.needs.mood.thoughts.memories.TryGainMemory(mem);
    }

    /// <summary>胸部接触：Boobjob + 枚举名含 Breast/Boob + SexProps 交互键提示。</summary>
    public static bool IsBreastContactSex(xxx.rjwSextype sexType, object sexProps = null)
    {
        if (sexType == xxx.rjwSextype.Boobjob)
            return true;
        string n = sexType.ToString();
        if (n.IndexOf("Boob", StringComparison.OrdinalIgnoreCase) >= 0
            || n.IndexOf("Breast", StringComparison.OrdinalIgnoreCase) >= 0)
            return true;
        return SexPropsHintsBreastContact(sexProps);
    }

    /// <summary>胸部接触刺激倍率：Boobjob / 明确乳交类 1.5；其它胸部提示 1.35。</summary>
    public static float GetBreastContactStimulusMult(xxx.rjwSextype sexType, object sexProps = null)
    {
        if (!IsBreastContactSex(sexType, sexProps)) return 1f;
        if (sexType == xxx.rjwSextype.Boobjob)
            return 1.5f;
        string n = sexType.ToString();
        if (n.IndexOf("Boob", StringComparison.OrdinalIgnoreCase) >= 0
            || n.IndexOf("Breast", StringComparison.OrdinalIgnoreCase) >= 0)
            return 1.5f;
        return 1.35f;
    }

    static FieldInfo _dictKeyField;
    static FieldInfo _rulePackField;
    static PropertyInfo _dictKeyProp;
    static PropertyInfo _rulePackProp;
    static Type _cachedPropsTypeForHints;

    static bool SexPropsHintsBreastContact(object sexProps)
    {
        if (sexProps == null) return false;
        Type t = sexProps.GetType();
        if (t != _cachedPropsTypeForHints)
        {
            _cachedPropsTypeForHints = t;
            _dictKeyField = AccessTools.Field(t, "dictionaryKey") ?? AccessTools.Field(t, "DictionaryKey");
            _rulePackField = AccessTools.Field(t, "rulePack") ?? AccessTools.Field(t, "RulePack");
            _dictKeyProp = AccessTools.Property(t, "dictionaryKey") ?? AccessTools.Property(t, "DictionaryKey");
            _rulePackProp = AccessTools.Property(t, "rulePack") ?? AccessTools.Property(t, "RulePack");
        }
        return StringHintsBreast(_dictKeyField?.GetValue(sexProps) ?? _dictKeyProp?.GetValue(sexProps))
            || StringHintsBreast(_rulePackField?.GetValue(sexProps) ?? _rulePackProp?.GetValue(sexProps));
    }

    static bool StringHintsBreast(object raw)
    {
        if (raw == null) return false;
        string s = raw as string ?? (raw as Def)?.defName;
        if (string.IsNullOrEmpty(s))
            s = raw.ToString();
        if (string.IsNullOrEmpty(s)) return false;
        return s.IndexOf("Boob", StringComparison.OrdinalIgnoreCase) >= 0
            || s.IndexOf("Breast", StringComparison.OrdinalIgnoreCase) >= 0
            || s.IndexOf("Tit", StringComparison.OrdinalIgnoreCase) >= 0
            || s.IndexOf("乳", StringComparison.Ordinal) >= 0;
    }

    internal static void ApplyForPair(Pawn initiator, Pawn partner, xxx.rjwSextype sexType = xxx.rjwSextype.None, object sexProps = null)
    {
        if (initiator == null) return;
        if (SiblingExclusivityHelper.IsOutsiderBlocked(initiator, partner, SiblingExclusivityHelper.BlockContext.SexInteraction))
        {
            SiblingBondAdultExtrasHelper.NotifyOutsiderMeddle(initiator, partner);
            if (initiator.IsColonistPlayerControlled)
                Messages.Message("BodyFluid.SiblingBond.RejectSexOnlyYou".Translate(), initiator, MessageTypeDefOf.RejectInput);
            return;
        }
        if (SiblingExclusivityHelper.IsOutsiderBlocked(partner, initiator, SiblingExclusivityHelper.BlockContext.SexInteraction))
        {
            SiblingBondAdultExtrasHelper.NotifyOutsiderMeddle(partner, initiator);
            return;
        }
        bool breast = IsBreastContactSex(sexType, sexProps);
        float letdownMult = GetBreastContactStimulusMult(sexType, sexProps);
        GiveSexSatisfactionAfterNursing(initiator);
        if (partner != null) GiveSexSatisfactionAfterNursing(partner);
        ApplyPostSexLactationBoost(initiator);
        if (partner != null) ApplyPostSexLactationBoost(partner);
        ApplyPostSexLetdownBoost(initiator, breast, letdownMult);
        if (partner != null) ApplyPostSexLetdownBoost(partner, breast, letdownMult);
        TrySexStretchRelief(initiator, breast);
        if (partner != null) TrySexStretchRelief(partner, breast);
        // 床后小口吸：白名单且未锁；非完整 RJW 性行为
        TryPostSexWhitelistNibble(initiator, partner);
        TryPostSexWhitelistNibble(partner, initiator);
        if (partner != null)
            LatexDualResonanceHelper.OnIntimateInteraction(initiator, partner);
        if (sexType == xxx.rjwSextype.Vaginal || sexType == xxx.rjwSextype.DoublePenetration)
        {
            initiator.GetAnatomyComp()?.BreakHymen(fromSex: true);
            partner?.GetAnatomyComp()?.BreakHymen(fromSex: true);
        }
        if (BodyFluidSettings.rjwLactatingInSexDescriptionEnabled)
        {
            TryGainLactatingSexMemory(initiator);
            if (partner != null) TryGainLactatingSexMemory(partner);
        }
        if (partner != null)
            SiblingPhysiologyHelper.OnIntimateInteraction(initiator, partner);
    }

    /// <summary>性爱结束后：吸吮方在产主白名单且产主未锁胸时，轻扣一点奶抬 R。</summary>
    static void TryPostSexWhitelistNibble(Pawn sucker, Pawn feeder)
    {
        if (sucker == null || feeder == null || sucker == feeder) return;
        if (!feeder.IsInLactatingState()) return;
        if (RjwBondageHelper.IsBreastChastityLocked(feeder)) return;
        if (feeder.Comp_BodyFluidMilkable()?.allowedSucklers?.Contains(sucker) != true) return;
        var milk = feeder.Comp_BodyFluidMilkable();
        if (milk == null || milk.TotalPoolEquivalent() < 0.15f) return;
        var keys = new List<string>(2);
        float take = milk.DrainDualStore(0.08f, keys, wantIsNutrition: false,
            sideOptions: DrainSideOptions.PreferHealthySides());
        if (take <= 1e-4f) return;
        if (BodyFluidSettings.enableLetdownReflex && keys.Count > 0)
            feeder.LactatingHediffWithComps()?.OnGatheredLetdownByKeys(keys, 0.55f);
        if (BodyFluidSettings.enableInflammationModel)
            LactationSocialHelper.NotifyInflamedSideContact(feeder, keys);
    }

    internal static MethodBase FindAftersexMethod()
    {
        var sexProps = AccessTools.TypeByName("rjw.SexProps");
        var sexUtility = AccessTools.TypeByName("rjw.SexUtility");
        if (sexUtility == null) return null;
        if (sexProps != null)
        {
            var m = AccessTools.Method(sexUtility, "Aftersex", new[] { sexProps });
            if (m != null) return m;
        }
        return AccessTools.Method(sexUtility, "Aftersex");
    }

    internal static MethodBase FindSexEndFallbackMethod()
    {
        var t = AccessTools.TypeByName("rjw.JobDriver_SexBaseInitiator");
        return t == null ? null : AccessTools.Method(t, "End");
    }

    /// <summary>自慰/泵高潮用的 SexProps。必须带 Masturbation InteractionDef，否则 RJWSexperience 读 sexType 会空引用。</summary>
    public static SexProps MakeSelfMasturbationProps(Pawn pawn)
    {
        var props = new SexProps(pawn, pawn)
        {
            orgasms = 1,
            isCoreLovin = false,
            isRape = false
        };
        props.dictionaryKey = PickMasturbationInteraction(pawn);
        return props;
    }

    static InteractionDef PickMasturbationInteraction(Pawn pawn)
    {
        InteractionDef named(string defName) => DefDatabase<InteractionDef>.GetNamedSilentFail(defName);
        try
        {
            if (pawn != null && (Genital_Helper.has_penis_fertile(pawn) || Genital_Helper.has_penis_infertile(pawn)))
                return named("Masturbation_HandjobP") ?? named("Masturbation_HandjobV") ?? named("Masturbation_Breastjob");
            if (pawn != null && Genital_Helper.has_vagina(pawn))
                return named("Masturbation_HandjobV") ?? named("Masturbation_HandjobP") ?? named("Masturbation_Breastjob");
        }
        catch { }
        return named("Masturbation_HandjobP") ?? named("Masturbation_HandjobV") ?? named("Masturbation_Breastjob");
    }
}

/// <summary>优先挂静态 SexUtility.Aftersex(SexProps)；勿在静态目标上声明 __instance。</summary>
[HarmonyPatch]
public static class SexAftersex_Patch
{
    static bool Prepare() => RJWSexAndFertility.FindAftersexMethod() != null;

    static MethodBase TargetMethod() => RJWSexAndFertility.FindAftersexMethod();

    static Type _propsType;
    static FieldInfo _pawnField;
    static FieldInfo _partnerField;
    static FieldInfo _sexTypeField;
    static PropertyInfo _pawnProp;
    static PropertyInfo _partnerProp;
    static PropertyInfo _sexTypeProp;

    static void CachePropsAccess(Type t)
    {
        if (t == _propsType) return;
        _propsType = t;
        _pawnField = AccessTools.Field(t, "pawn");
        _partnerField = AccessTools.Field(t, "partner");
        _sexTypeField = AccessTools.Field(t, "sexType");
        _pawnProp = AccessTools.Property(t, "pawn");
        _partnerProp = AccessTools.Property(t, "partner");
        _sexTypeProp = AccessTools.Property(t, "sexType");
    }

    [HarmonyPostfix]
    static void Postfix(object __0)
    {
        if (__0 == null) return;
        var t = __0.GetType();
        CachePropsAccess(t);
        var initiator = _pawnField?.GetValue(__0) as Pawn
            ?? _pawnProp?.GetValue(__0) as Pawn;
        var partner = _partnerField?.GetValue(__0) as Pawn
            ?? _partnerProp?.GetValue(__0) as Pawn;
        xxx.rjwSextype sexType = xxx.rjwSextype.None;
        var sexTypeObj = _sexTypeField?.GetValue(__0)
            ?? _sexTypeProp?.GetValue(__0);
        if (sexTypeObj is xxx.rjwSextype st)
            sexType = st;
        RJWSexAndFertility.ApplyForPair(initiator, partner, sexType, __0);
    }
}

/// <summary>无 Aftersex 时回退实例方法 End()；只用 __instance，勿声明 __0。</summary>
[HarmonyPatch]
public static class SexEnd_Fallback_Patch
{
    static bool Prepare()
        => RJWSexAndFertility.FindAftersexMethod() == null
           && RJWSexAndFertility.FindSexEndFallbackMethod() != null;

    static MethodBase TargetMethod() => RJWSexAndFertility.FindSexEndFallbackMethod();

    static Type _endType;
    static PropertyInfo _partnerProp;

    [HarmonyPostfix]
    static void Postfix(JobDriver __instance)
    {
        if (__instance == null) return;
        var initiator = __instance.pawn;
        Type t = __instance.GetType();
        if (t != _endType)
        {
            _endType = t;
            _partnerProp = AccessTools.Property(t, "Partner");
        }
        var partner = _partnerProp?.GetValue(__instance) as Pawn;
        RJWSexAndFertility.ApplyForPair(initiator, partner);
    }
}

[HarmonyPatch]
public static class PawnCapacityWorker_Fertility_Lactating_Patch
{
    static MethodBase TargetMethod()
    {
        return AccessTools.Method(AccessTools.TypeByName("rjw.PawnCapacityWorker_Fertility"), "CalculateCapacityLevel");
    }

    /// <summary>RJW 未加载或 CalculateCapacityLevel 不存在时静默跳过补丁。</summary>
    static bool Prepare() => TargetMethod() != null;

    [HarmonyPostfix]
    static void Postfix(HediffSet diffSet, ref float __result)
    {
        Pawn pawn = diffSet?.pawn;
        if (pawn == null || __result <= 0f) return;

        // 原版怀孕开启时，RJW 已读取含 StatPart_BodyFluidGonadFertility 的 Fertility，这里不能再乘性腺倍率。
        bool vanillaFertilityAlreadyApplied =
            RJWPregnancySettings.UseVanillaPregnancy && pawn.RaceProps.Humanlike;
        if (!vanillaFertilityAlreadyApplied)
            __result *= BodyFluid.Lactation.PawnAnatomyUtility.GetGonadFertilityScale(pawn);

        if (__result <= 0f) return;
        if (!pawn.IsInLactatingState()) return;
        __result *= LactationPhysiologyHelper.GetRjwLactationFertilityMultiplier(pawn, vanillaFertilityAlreadyApplied);
        __result *= BodyFluid.Fluids.FluidPhysiologyUtility.GetFertilityFactor(pawn);
    }
}

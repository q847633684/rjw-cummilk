using System.Collections.Generic;
using Cumpilation.Cumflation;
using BodyFluid.Compat;
using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>
/// 初乳 / 温和退奶 / 饮食塑质 / 战乱应激 / Cum×Milk。挂接现有 Comp 与质量/流速，见 记忆库/逻辑.md §12.14。
/// </summary>
public static class LactationPhysiologyHelper
{
    static readonly List<BreastPoolEntry> PhysiologyPoolScratch = new(8);

    static IReadOnlyList<BreastPoolEntry> PoolEntriesFor(Pawn p, IReadOnlyList<BreastPoolEntry> entries)
    {
        if (entries != null) return entries;
        if (p == null) return null;
        p.GetBreastPoolEntries(PhysiologyPoolScratch);
        return PhysiologyPoolScratch;
    }

    public const int ColostrumDurationTicks = 3 * 60000;
    public const float ColostrumQualityFloor = 0.85f;
    public const int ColostrumImmunityDays = 3;

    static readonly string[] DepressantHediffNames =
    {
        "AlcoholHigh", "Hangover", "SmokeleafHigh", "PsychiteWithdrawal", "GoJuiceHigh"
    };

    static List<HediffDef> _depressantDefs;
    static bool _depressantsResolved;
    static HediffDef _cumstuffedDef;
    static bool _cumstuffedResolved;
    static ThoughtDef _ateLavishMeal;
    static bool _ateLavishResolved;

    public static bool IsInColostrumPeriod(Comp_BodyFluidMilkable milk)
    {
        if (milk == null || milk.lactationBirthTick < 0) return false;
        return Find.TickManager.TicksGame - milk.lactationBirthTick < ColostrumDurationTicks;
    }

    /// <summary>孕晚期约末 2 日：低强度挂泌乳并略积奶；不写 lactationBirthTick，不套产后流速。</summary>
    public static void TryPrenatalColostrumWarmup(Pawn mother)
    {
        if (mother?.health?.hediffSet == null || !mother.RaceProps.Humanlike) return;
        Hediff pregnant = mother.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.PregnantHuman);
        if (pregnant == null || pregnant.Severity < 0.89f) return;
        BodyPartRecord part = mother.GetBreastOrChestPart();
        Hediff lact = mother.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Lactating);
        if (lact == null)
        {
            lact = mother.health.GetOrAddHediff(HediffDefOf.Lactating, part);
            lact.Severity = 0.25f;
        }
        else if (lact.Severity < 0.25f)
            lact.Severity = 0.25f;
        // BUG-09：热身期写短储备并标记，分娩时重置为出生储备（不再叠 7 天全额）。
        lact.TryGetComp<HediffComp_BodyFluidLactating>()?.MarkPrenatalWarmup();
        var milk = mother.Comp_BodyFluidMilkable();
        if (milk == null) return;
        milk.EnsureMaxFullnessFromEntries();
        float target = Mathf.Min(milk.maxFullness * 0.12f, 0.35f);
        if (target > 0.05f && milk.Fullness < target)
            milk.SetFullness(target);
    }

    public static void NotifyBirthLactation(Pawn mother, int babiesThisBirth = 1)
    {
        var milk = mother?.Comp_BodyFluidMilkable();
        if (milk == null) return;
        milk.lactationBirthTick = Find.TickManager.TicksGame;
        milk.lactationParity = Mathf.Max(0, milk.lactationParity) + 1;
        milk.lactationMultiplexYieldMult = LactationPhysiologyMath.MultiplexYieldMult(Mathf.Max(1, babiesThisBirth));
        milk.ResetSideWeaning();
    }

    /// <summary>流速外乘：退奶衰减 × 应激抑制 ×（可选）Cum 促泌乳 × 便携泵空吸促泌。</summary>
    public static float GetFlowMultiplier(Pawn pawn, Comp_BodyFluidMilkable milk)
    {
        if (pawn == null || milk == null) return 1f;
        float m = Mathf.Clamp(milk.weaningFactor, 0.05f, 1f);
        m *= StressFlowMult(milk);
        m *= PostpartumFlowMult(milk);
        m *= CircadianFlowMult(pawn);
        m *= BloodLossFlowMult(pawn);
        if (BodyFluidSettings.enableCumMilkPhysiologyLoop)
            m *= CumflationFlowMult(pawn);
        m *= EcoSocialHelper.GetWeatherFlowMult(pawn);
        m *= LactationPhysiologyMath.DepressantFlowMult(HasDepressantEffect(pawn));
        m *= MalnutritionFlowMult(pawn);
        m *= LactationPhysiologyMath.ParityFlowMult(milk.lactationParity);
        m *= milk.lactationMultiplexYieldMult;
        m *= ApparelFluidHelper.GetLactationStimFlowMult(pawn);
        float metScale = RjwOrificeMath.ComputeMetabolismScale(RJWSexPartExtensions.GetMetabolismLevel(pawn));
        m *= Mathf.Lerp(1f, metScale, 0.5f);
        if (BodyFluidSettings.enableCumMilkPhysiologyLoop && RJWSexPartExtensions.IsDemonPawn(pawn))
            m *= Mathf.Lerp(1f, RjwOrificeMath.ComputeRaceSexDriveMult(RJWSexPartExtensions.GetRaceSexDrive(pawn)), 0.4f);
        float latexBreastMult = LatexAssimilationSystem.GetBreastYieldMultiplier(pawn);
        m *= latexBreastMult;
        m = Mathf.Clamp(m, 0.05f, Mathf.Max(1.8f, 1.8f * latexBreastMult));
        // 泵开着空吸：在钳制后再乘，结果不超过 2（叠加乳胶同化上限）
        if (milk.PortablePumpStimActive)
            m = Mathf.Min(Mathf.Max(2f, 2f * latexBreastMult), m * Comp_PortableBreastPump.EmptySuckFlowMult);
        return m;
    }

    /// <summary>
    /// 实际进水共用的环境倍率：生理外乘（退奶/应激/Cum/泵/产后曲线/昼夜/失血）× 口渴（Dubs）。
    /// 进水、悬停流速、额外饥饿必须同调，避免「看着慢了但耗粮不降」。
    /// </summary>
    public static float GetEffectiveEnvironmentFlowMultiplier(Pawn pawn, Comp_BodyFluidMilkable milk)
        => GetFlowMultiplier(pawn, milk) * DubsBadHygieneCompat.GetThirstFlowMultiplier(pawn);

    public static float PostpartumFlowMult(Comp_BodyFluidMilkable milk)
    {
        if (milk == null || Find.TickManager == null) return 1f;
        return LactationPhysiologyMath.PostpartumFlowMult(milk.lactationBirthTick, Find.TickManager.TicksGame);
    }

    public static float CircadianFlowMult(Pawn pawn)
    {
        if (pawn == null) return 1f;
        int hour = pawn.MapHeld != null || pawn.Map != null || pawn.Tile.Valid
            ? GenLocalDate.HourOfDay(pawn)
            : 12;
        return LactationPhysiologyMath.CircadianFlowMult(pawn.Awake(), hour);
    }

    public static float BloodLossFlowMult(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null || HediffDefOf.BloodLoss == null) return 1f;
        Hediff loss = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.BloodLoss);
        return LactationPhysiologyMath.BloodLossFlowMult(loss?.Severity ?? 0f);
    }

    static float FertilityRemainingRatio(Pawn pawn, out bool maintained)
    {
        var lact = pawn?.LactatingHediffComp();
        if (lact == null)
        {
            maintained = false;
            return 0f;
        }
        // 只读储备。GetCurStage 会在给药或分娩写入前被调用，这里不能初始化 U。
        if (!lact.ReserveInitialized)
        {
            maintained = true;
            return 1f;
        }
        maintained = lact.IsMaintained;
        return LactationPhysiologyMath.RemainingRatio(lact.WeaningReserveDays, BodyFluidSettings.baselineMilkDurationDays);
    }

    /// <summary>泌乳期生育系数。维持窗口内压低，停排后按回乳储备逐渐恢复。</summary>
    public static float GetLactationFertilityFactor(Pawn pawn)
    {
        float t = FertilityRemainingRatio(pawn, out bool maintained);
        return LactationPhysiologyMath.LactationFertilityFactor(
            BodyFluidSettings.LactationFertilityUsesVanillaFactor,
            maintained,
            t,
            BodyFluidSettings.VanillaLactationFertilityFactor);
    }

    /// <summary>RJW 生育再乘的系数。阶段系数已进入生育时，写实不再乘，简单和牧场只乘滑块。</summary>
    public static float GetRjwLactationFertilityMultiplier(Pawn pawn, bool stageAlreadyApplied)
    {
        bool realistic = BodyFluidSettings.LactationFertilityUsesVanillaFactor;
        float t = FertilityRemainingRatio(pawn, out bool maintained);
        float stage = pawn != null && !pawn.IsMilkable() && pawn.RaceProps.Humanlike
            ? 0.05f
            : GetLactationFertilityFactor(pawn);
        return LactationPhysiologyMath.RjwLactationFertilityMultiplier(
            realistic,
            stageAlreadyApplied,
            maintained,
            t,
            BodyFluidSettings.rjwLactationFertilityFactor,
            stage,
            BodyFluidSettings.VanillaLactationFertilityFactor);
    }

    public static void ApplyNursingOxytocin(Pawn pawn)
    {
        if (pawn == null) return;
        var milk = pawn.Comp_BodyFluidMilkable();
        if (milk != null)
            milk.combatStress = Mathf.Max(0f, milk.combatStress - 0.06f);
        if (pawn.health?.hediffSet == null) return;
        RelievePostpartum(pawn, "PostpartumExhaustion");
        RelievePostpartum(pawn, "PostpartumExhaustionRJWMR");
        RelievePostpartum(pawn, "PostpartumExhaustionAnimalRJWMR");
    }

    static void RelievePostpartum(Pawn pawn, string defName)
    {
        HediffDef postpartum = DefDatabase<HediffDef>.GetNamedSilentFail(defName);
        if (postpartum == null) return;
        Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(postpartum);
        if (h == null) return;
        h.Severity = LactationPhysiologyMath.PostpartumSeverityAfterRelief(h.Severity);
        HediffComp_Disappears disappears = h.TryGetComp<HediffComp_Disappears>();
        if (disappears == null) return;
        disappears.ticksToDisappear -= 1500;
        if (LactationPhysiologyMath.ShouldRemovePostpartum(disappears.ticksToDisappear))
            pawn.health.RemoveHediff(h);
    }

    /// <summary>温暖舒适房间（26–40°C）缓慢缓解轻中度乳腺炎（按 250-tick 周期调用，约 0.60/日）。</summary>
    public static void TryWarmRoomMastitisRelief(Pawn pawn)
    {
        if (!BodyFluidSettings.enableWeatherLactationMods) return;
        if (pawn == null || !pawn.Spawned || BodyFluidDefOf.BodyFluid_Mastitis == null || pawn.health?.hediffSet == null) return;
        if (!pawn.health.hediffSet.HasHediff(BodyFluidDefOf.BodyFluid_Mastitis)) return;
        float temp = pawn.AmbientTemperature;
        if (temp < 26f || temp > 40f) return;

        var hediffs = pawn.health.hediffSet.hediffs;
        bool changed = false;
        for (int i = hediffs.Count - 1; i >= 0; i--)
        {
            Hediff m = hediffs[i];
            if (m?.def != BodyFluidDefOf.BodyFluid_Mastitis) continue;
            if (m.Severity <= 0f || m.Severity >= 0.7f) continue;
            m.Severity = Mathf.Max(0f, m.Severity - 0.0025f);
            if (m.Severity <= 0.001f) pawn.health.RemoveHediff(m);
            changed = true;
        }
        if (changed)
            pawn.Comp_BodyFluidMilkable()?.PruneMastitisInflamedSides();
    }

    /// <summary>喷乳刺激外乘：应激压低、Cum 抬高。</summary>
    public static float GetLetdownStimulusMultiplier(Pawn pawn, Comp_BodyFluidMilkable milk)
    {
        float m = 1f;
        if (milk != null)
            m *= StressLetdownMult(milk);
        if (milk != null && milk.InPostDrugWithdrawalWindow)
            m *= 0.55f; // 停药大池期喷乳变慢
        if (BodyFluidSettings.enableCumMilkPhysiologyLoop && pawn != null)
            m *= CumflationLetdownMult(pawn);
        if (pawn != null)
        {
            m *= ApparelFluidHelper.GetLactationStimLetdownMult(pawn);
            m *= Mathf.Lerp(1f, RjwOrificeMath.ComputeRaceSexDriveMult(RJWSexPartExtensions.GetRaceSexDrive(pawn)), 0.5f);
            float sexLevel = RJWSexPartExtensions.GetNeedSexLevel(pawn);
            if (sexLevel >= 0f && sexLevel < 0.25f)
                m *= 1.15f;
            if (BodyFluidSettings.enableWeatherLactationMods && pawn.Spawned)
            {
                string jobName = pawn.CurJobDef?.defName ?? "";
                bool inWarmBath = jobName.IndexOf("Bath", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || jobName.IndexOf("HotTub", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || jobName.IndexOf("Shower", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || jobName.IndexOf("Sauna", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || jobName.IndexOf("HotSpring", System.StringComparison.OrdinalIgnoreCase) >= 0;
                m *= LactationPhysiologyMath.AmbientTempLetdownMult(pawn.AmbientTemperature, inWarmBath);
            }
        }
        return Mathf.Clamp(m, 0.25f, 1.75f);
    }

    /// <summary>质量加法修正（再 Clamp01）；初乳保底在盖章侧处理。</summary>
    public static float GetQualityOffset(Pawn pawn)
    {
        if (pawn == null) return 0f;
        float o = 0f;
        float mood = pawn.needs?.mood?.CurLevelPercentage ?? 0.5f;
        float rest = pawn.needs?.rest?.CurLevelPercentage ?? 0.5f;
        if (mood >= 0.7f && rest >= 0.55f)
            o += 0.08f;
        else if (mood < 0.25f)
            o -= 0.1f;
        var memories = pawn.needs?.mood?.thoughts?.memories;
        var lavish = AteLavishMealDef();
        if (memories != null && lavish != null && memories.GetFirstMemoryOfDef(lavish) != null)
            o += 0.05f;
        if (HasDepressantEffect(pawn))
            o -= 0.12f;
        if (RJWSexPartExtensions.HasGlowingBreast(pawn)
            && pawn.Spawned && pawn.Map?.glowGrid != null
            && pawn.Position.InBounds(pawn.Map)
            && pawn.Map.glowGrid.GroundGlowAt(pawn.Position) < 0.30f)
            o += 0.04f;
        return o;
    }

    /// <param name="force">缓冲期已采到初乳时跨窗产出仍盖章；品质保底仍不抬劣质。</param>
    public static void ApplyColostrumStamp(Comp_ShowProducer show, Comp_BodyFluidMilkable milk, bool force = false)
    {
        if (show == null || milk == null) return;
        if (!force && !IsInColostrumPeriod(milk)) return;
        show.isColostrum = true;
        if (!BodyFluidSettings.enableMilkQuality) return;
        // 乳腺炎等劣质不得被抬成优质初乳
        if (show.milkQuality >= 0f && MilkQualityHelper.IsPoor(show.milkQuality)) return;
        show.milkQuality = Mathf.Max(show.milkQuality < 0f ? ColostrumQualityFloor : show.milkQuality, ColostrumQualityFloor);
    }

    /// <param name="fromColostrum">真·初乳；假=高质冻奶等轻量免疫（较短）。</param>
    public static void TryGiveColostrumImmunity(Pawn consumer, bool fromColostrum)
    {
        if (consumer?.health?.hediffSet == null) return;
        if (!consumer.IsBabyForNursing()) return;
        if (BodyFluidDefOf.BodyFluid_ColostrumImmunity == null) return;
        var h = consumer.health.GetOrAddHediff(BodyFluidDefOf.BodyFluid_ColostrumImmunity);
        if (h == null) return;
        h.Severity = fromColostrum ? 1f : Mathf.Max(h.Severity, 0.55f);
        var disappears = h.TryGetComp<HediffComp_Disappears>();
        if (disappears != null)
        {
            int want = (fromColostrum ? ColostrumImmunityDays : ColostrumImmunityDays / 2) * 60000;
            if (disappears.ticksToDisappear < want)
                disappears.ticksToDisappear = want;
        }
    }

    /// <summary>每池更新步进调用（约 60 tick）。</summary>
    /// <param name="entries">OPT-02：调用方已取的乳池条目透传，避免 60-tick 链内重复 GetBreastPoolEntries() 分配；传 null 时按需回退。</param>
    public static void Tick(Comp_BodyFluidMilkable milk, int deltaTicks, IReadOnlyList<BreastPoolEntry> entries = null)
    {
        if (milk?.parent is not Pawn p || deltaTicks <= 0) return;
        float days = deltaTicks / 60000f;
        UpdateStress(milk, p, days, entries);
        UpdateWeaningAndEngorge(milk, p, days, entries);
        if (BodyFluidSettings.enableCumMilkPhysiologyLoop)
            TickHighPressureLust(milk, p, days, entries);
    }

    public static void NotifyGatherIntensity(Comp_BodyFluidMilkable milk, MilkingIntensityMode mode, float drainedRatio)
    {
        if (milk == null) return;
        Dictionary<string, float> drained = milk.sessionDrainAmounts;
        if (drained != null && drained.Count > 0)
        {
            bool gentle = mode == MilkingIntensityMode.Gentle;
            foreach (var kv in drained)
            {
                if (string.IsNullOrEmpty(kv.Key) || kv.Value <= 0f) continue;
                milk.SetSideLastGatherGentle(kv.Key, gentle);
            }
        }
        bool withdrawal = milk.InPostDrugWithdrawalWindow;
        if (LactationPhysiologyMath.SessionReachedEmptying(drainedRatio, withdrawal) && drained != null && drained.Count > 0)
        {
            bool gentle = mode == MilkingIntensityMode.Gentle;
            foreach (var kv in drained)
            {
                if (string.IsNullOrEmpty(kv.Key) || kv.Value <= 0f) continue;
                milk.SetSideUndrained(kv.Key, Mathf.Max(0f, milk.GetSideUndrained(kv.Key) - 1.5f));
                milk.SetSideHardEngorge(kv.Key, 0f);
                if (!gentle)
                    milk.SetSideWeaningFactor(kv.Key, LactationPhysiologyMath.WeaningFactorAfterRecovery(milk.GetSideWeaningFactor(kv.Key), gentle));
            }
            milk.RefreshAverageWeaning(milk.parent is Pawn p ? PoolEntriesFor(p, null) : null);
            ClearSessionDrain(milk);
        }
        else if (LactationPhysiologyMath.SessionReachedEmptying(drainedRatio, withdrawal))
            ClearSessionDrain(milk);
        else if (withdrawal && drained != null && drained.Count > 0)
        {
            // 停药大池：排不净 → 各侧淤积加速累积
            foreach (var kv in drained)
            {
                if (string.IsNullOrEmpty(kv.Key) || kv.Value <= 0f) continue;
                milk.SetSideUndrained(kv.Key, milk.GetSideUndrained(kv.Key) + 0.35f);
            }
        }
    }

    /// <summary>开始一段会按侧结算的排空。清掉上一段留下的会话扣量。</summary>
    public static void BeginSessionDrain(Comp_BodyFluidMilkable milk)
    {
        ClearSessionDrain(milk);
        if (milk?.parent is Pawn p)
            milk.SnapshotForemilkHindmilkSession(PoolEntriesFor(p, null));
    }

    /// <summary>结束一段排空。需要按侧结算时，先调用 NotifyGatherIntensity。</summary>
    public static void EndSessionDrain(Comp_BodyFluidMilkable milk) => ClearSessionDrain(milk);

    /// <summary>清掉当前会话扣量。新代码走 BeginSessionDrain 或 EndSessionDrain。</summary>
    public static void ClearSessionDrain(Comp_BodyFluidMilkable milk)
    {
        milk?.sessionDrainAmounts?.Clear();
        milk?.ClearForemilkHindmilkSession();
    }

    static void UpdateStress(Comp_BodyFluidMilkable milk, Pawn p, float days, IReadOnlyList<BreastPoolEntry> entries)
    {
        bool stressed = false;
        if (p.Drafted && p.IsFighting()) stressed = true;
        float mood = p.needs?.mood?.CurLevelPercentage ?? 0.5f;
        if (mood < 0.2f) stressed = true;
        if (p.MentalState != null) stressed = true;
        if (p.health?.hediffSet != null && p.health.hediffSet.PainTotal >= 0.4f) stressed = true;

        if (stressed)
            milk.combatStress = Mathf.Min(1f, milk.combatStress + days * 2.5f);
        else
        {
            bool comfort = p.InBed() || (p.GetRoom()?.PsychologicallyOutdoors == false && mood >= 0.45f);
            float decay = comfort ? 1.8f : 0.6f;
            Pawn partner = p.relations?.GetFirstDirectRelationPawn(PawnRelationDefOf.Spouse)
                ?? p.relations?.GetFirstDirectRelationPawn(PawnRelationDefOf.Lover);
            if (partner != null && p.Map != null && partner.Map == p.Map)
                decay += 0.4f;
            var memories = p.needs?.mood?.thoughts?.memories;
            if (memories != null && ThoughtDefOf.GotSomeLovin != null
                && memories.GetFirstMemoryOfDef(ThoughtDefOf.GotSomeLovin) != null)
                decay += 1.2f;
            if (BodyFluidSettings.enableLetdownReflex)
            {
                var lact = p.LactatingHediffComp();
                var es = PoolEntriesFor(p, entries);
                if (lact != null && es != null && es.Count > 0)
                {
                    float sumR = 0f;
                    for (int i = 0; i < es.Count; i++)
                        sumR += lact.GetLetdownReflexForSide(es[i].Key);
                    if (sumR / es.Count >= 0.6f)
                        decay += 0.4f;
                }
            }
            milk.combatStress = Mathf.Max(0f, milk.combatStress - days * decay);
        }
    }

    static void UpdateWeaningAndEngorge(Comp_BodyFluidMilkable milk, Pawn p, float days, IReadOnlyList<BreastPoolEntry> entries)
    {
        entries = PoolEntriesFor(p, entries);
        if (entries == null || entries.Count == 0) return;
        float adaptMult = milk.GetAdaptationCapacityMultiplier();
        bool binding = TissueAdaptationExternalMods.WearingBreastBinding(p);
        float suckS = p.LactatingHediffComp()?.SuckStimulusLevel ?? 0f;
        bool recover = milk.PortablePumpStimActive || suckS >= 0.5f;
        bool pulsed = false;

        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (string.IsNullOrEmpty(e.Key)) continue;
            float cap = Mathf.Max(0.001f, e.Capacity * adaptMult);
            float fill = milk.GetFullnessForKey(e.Key) / cap;
            float undrained = milk.GetSideUndrained(e.Key);
            float gentle = milk.GetSideGentleRelief(e.Key);
            float hard = milk.GetSideHardEngorge(e.Key);
            float factor = milk.GetSideWeaningFactor(e.Key);

            bool gentlePath = binding || milk.GetSideLastGatherGentle(e.Key);
            if (fill >= 0.85f)
            {
                undrained += days;
                if (gentlePath)
                {
                    gentle += days;
                    hard = Mathf.Max(0f, hard - days);
                    if (undrained >= 1f)
                        factor = Mathf.Max(0.05f, factor - days * 0.2f);
                }
                else
                {
                    hard += days;
                    gentle = Mathf.Max(0f, gentle - days * 0.5f);
                    if (!pulsed && hard >= 0.5f && hard <= 2f && BodyFluidSettings.enableInflammationModel)
                    {
                        p.LactatingHediffComp()?.AddInflammationPulse(0.008f * days);
                        pulsed = true;
                    }
                    if (undrained >= 1f)
                        factor = Mathf.Max(0.05f, factor - days * 0.12f);
                }
            }
            else if (fill < 0.5f)
            {
                undrained = Mathf.Max(0f, undrained - days * 2f);
                hard = Mathf.Max(0f, hard - days * 2f);
            }

            if (recover && fill < 0.85f)
                factor = Mathf.Min(1f, factor + days * 0.15f);

            milk.SetSideUndrained(e.Key, undrained);
            milk.SetSideGentleRelief(e.Key, gentle);
            milk.SetSideHardEngorge(e.Key, hard);
            milk.SetSideWeaningFactor(e.Key, factor);
        }
        milk.RefreshAverageWeaning(entries);
    }

    static void TickHighPressureLust(Comp_BodyFluidMilkable milk, Pawn p, float days, IReadOnlyList<BreastPoolEntry> entries)
    {
        // 胀满 → 加剧发情（降低 Need_Sex）；与哺乳满足（+）分开
        if (!BodyFluidSettings.rjwLustFromNursingEnabled) return;
        float stretch = Mathf.Max(0.01f, milk.GetStretchTotalCapacity());
        float pFill = milk.Fullness / stretch;
        float decayPerDay = LactationPhysiologyMath.HighPressureLustDecayPerDay(pFill);
        if (decayPerDay <= 0f) return;
        float lustMult = BodyFluid.RJW.RJWBreastTypeProfile.AggregateLustCatalystMult(PoolEntriesFor(p, entries));
        RJWLustIntegration.AddSexNeed(p, -decayPerDay * days * Mathf.Max(0f, lustMult));
    }

    static float StressFlowMult(Comp_BodyFluidMilkable milk) => Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(milk.combatStress));
    static float StressLetdownMult(Comp_BodyFluidMilkable milk) => Mathf.Lerp(1f, 0.4f, Mathf.Clamp01(milk.combatStress));

    static Hediff GetExistingCumflation(Pawn p)
    {
        if (p == null) return null;
        try { return CumflationUtility.TryGetCumflationHediff(p); }
        catch { return null; }
    }

    static HediffDef CumstuffedDef()
    {
        if (!_cumstuffedResolved)
        {
            _cumstuffedResolved = true;
            _cumstuffedDef = DefDatabase<HediffDef>.GetNamedSilentFail("Cumpilation_Cumstuffed");
        }
        return _cumstuffedDef;
    }

    static ThoughtDef AteLavishMealDef()
    {
        if (!_ateLavishResolved)
        {
            _ateLavishResolved = true;
            _ateLavishMeal = DefDatabase<ThoughtDef>.GetNamedSilentFail("AteLavishMeal");
        }
        return _ateLavishMeal;
    }

    static float CumAbsorptionSeverity(Pawn p)
    {
        float s = 0f;
        var cumflation = GetExistingCumflation(p);
        if (cumflation != null) s = Mathf.Max(s, cumflation.Severity);
        var stuffedDef = CumstuffedDef();
        if (stuffedDef != null && p?.health?.hediffSet != null)
        {
            var stuffed = p.health.hediffSet.GetFirstHediffOfDef(stuffedDef);
            if (stuffed != null) s = Mathf.Max(s, stuffed.Severity);
        }
        return s;
    }

    static float CumflationFlowMult(Pawn p)
    {
        float s = CumAbsorptionSeverity(p);
        if (s < 0.05f) return 1f;
        return 1f + Mathf.Clamp01(s) * 0.2f;
    }

    static float CumflationLetdownMult(Pawn p)
    {
        float s = CumAbsorptionSeverity(p);
        if (s < 0.05f) return 1f;
        return 1f + Mathf.Clamp01(s) * 0.25f;
    }

    public static float MalnutritionFlowMult(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null || HediffDefOf.Malnutrition == null) return 1f;
        var h = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Malnutrition);
        return LactationPhysiologyMath.MalnutritionFlowMult(h?.Severity ?? 0f);
    }

    static bool HasDepressantEffect(Pawn p)
    {
        EnsureDepressants();
        if (_depressantDefs == null || p?.health?.hediffSet == null) return false;
        for (int i = 0; i < _depressantDefs.Count; i++)
        {
            if (_depressantDefs[i] != null && p.health.hediffSet.HasHediff(_depressantDefs[i]))
                return true;
        }
        return false;
    }

    static void EnsureDepressants()
    {
        if (_depressantsResolved) return;
        _depressantsResolved = true;
        _depressantDefs = new List<HediffDef>();
        for (int i = 0; i < DepressantHediffNames.Length; i++)
        {
            var d = DefDatabase<HediffDef>.GetNamedSilentFail(DepressantHediffNames[i]);
            if (d != null) _depressantDefs.Add(d);
        }
    }
}

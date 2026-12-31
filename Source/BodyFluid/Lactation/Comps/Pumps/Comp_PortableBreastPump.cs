using Verse;
using System.Collections.Generic;
using System.Text;
using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using UnityEngine;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>便携吸奶器属性。见 记忆库/逻辑.md §12.10。</summary>
public class CompProperties_PortableBreastPump : CompProperties
{
    /// <summary>每游戏时抽取的池单位（默认 0.4 ≈ 2.5 时出 1 件）。</summary>
    public float unitsPerHour = 0.4f;

    /// <summary>池满度低于此值不抽。</summary>
    public float minFullness = 0.05f;

    /// <summary>喷乳反射刺激倍率。</summary>
    public float letdownMult = 1.15f;

    /// <summary>炎症 I 脉冲（负值疏通）；仅 enableInflammationModel 时生效。</summary>
    public float inflammationPulse = -0.005f;

    public CompProperties_PortableBreastPump()
    {
        compClass = typeof(Comp_PortableBreastPump);
    }
}

/// <summary>
/// 便携吸奶泵（BeltsOnSkinBondage，与乳饰/泵互斥；衬衫可盖）。无锁自管；带锁仅 Holokey 开关。
/// 开=按侧抽/空吸促泌，满 1 按侧分瓶盖章；关/带锁关见密封语义。见 记忆库/逻辑.md §12.10。
/// </summary>
public class Comp_PortableBreastPump : ThingComp
{
    static readonly List<BreastPoolEntry> PortablePumpPoolScratch = new(8);
    /// <summary>空吸时相对基础流速的促泌倍率。</summary>
    public const float EmptySuckFlowMult = 1.25f;

    CompProperties_PortableBreastPump Props => (CompProperties_PortableBreastPump)props;

    bool autoPump = true;
    PumpIntensityTier intensity = PumpIntensityTier.Basic;
    /// <summary>各侧本次抽出是否处于初乳期，仅用于本次出瓶时的品质标记（不存档、不留液）。</summary>
    readonly Dictionary<string, bool> colostrumBySide = new();

    readonly List<string> drainedKeys = new();
    readonly Dictionary<string, float> drainedAmounts = new();
    readonly List<string> qualityKeyScratch = new(1);
    readonly List<string> pendingMilkKeysScratch = new(4);

    public bool AutoPump => autoPump;
    public bool IsLockedPump => IsLockedPumpDef();
    public PumpIntensityTier Intensity => intensity;
    public bool ForcedMode => PumpIntensityMath.IsStrongTier(intensity);

    internal void SetIntensityTier(PumpIntensityTier tier, bool byKeyholder = true)
    {
        if (IsLockedPump && !byKeyholder) return;
        if (intensity == tier) return;
        intensity = tier;
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged((parent as Apparel)?.Wearer);
    }

    internal void SetForcedMode(bool on) => SetForcedMode(on, byKeyholder: true);

    internal void SetForcedMode(bool on, bool byKeyholder)
        => SetIntensityTier(on ? PumpIntensityTier.Strong : PumpIntensityTier.Basic, byKeyholder);

    /// <summary>14.2 统一停机回待机（关泵且退出强榨，保留独立字段）。</summary>
    internal void ResetToStandby()
    {
        intensity = PumpIntensityTier.Basic;
        SetAutoPump(false);
    }

    public float EffectiveUnitsPerHour =>
        parent.TryGetComp<Comp_LockableApparel>()?.GetEffectiveUnitsPerHour(Props.unitsPerHour) ?? Props.unitsPerHour;

    public float EffectiveLetdownMult =>
        parent.TryGetComp<Comp_LockableApparel>()?.GetEffectiveLetdownMult(Props.letdownMult) ?? Props.letdownMult;

    float EffectiveInflammationPulse =>
        parent.TryGetComp<Comp_LockableApparel>()?.GetEffectiveInflammationPulse(Props.inflammationPulse) ?? Props.inflammationPulse;

    internal void SetAutoPump(bool on) => SetAutoPump(on, byKeyholder: true);

    internal void SetAutoPump(bool on, bool byKeyholder)
    {
        if (IsLockedPump && !byKeyholder) return;
        if (autoPump == on) return;
        autoPump = on;
        if (on && parent is Apparel apOn && apOn.Wearer != null)
            BreastPoolExtensions.DiscoverBreasts(apOn.Wearer);
        if (!on && parent is Apparel apparel)
        {
            ClearPumpStim(apparel.Wearer);
            if (apparel.Wearer != null)
                LactationPhysiologyHelper.EndSessionDrain(apparel.Wearer.Comp_BodyFluidMilkable());
        }
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged((parent as Apparel)?.Wearer);
    }

    /// <summary>穿戴中的便携吸奶泵（无锁或带锁）。</summary>
    public static Apparel GetWornBreastPump(Pawn p)
    {
        if (p?.apparel?.WornApparel == null) return null;
        Apparel nano = null;
        for (int i = 0; i < p.apparel.WornApparel.Count; i++)
        {
            Apparel a = p.apparel.WornApparel[i];
            if (a?.TryGetComp<Comp_PortableBreastPump>() == null) continue;
            if (BodyFluid.Latex.NanoBodysuitUtility.IsNanoSuit(a))
            {
                nano ??= a;
                continue;
            }
            return a;
        }
        if (nano != null && BodyFluid.Latex.NanoBodysuitUtility.NanoPumpShouldRun(nano, breast: true))
            return nano;
        return null;
    }

    /// <summary>
    /// 嘴吸/亲喂前须能关泵以免并行抽池。无锁：任何人可关；带锁开着：须配对 Holokey（不必机挤名单）。
    /// 泵已关或未穿泵 → true。
    /// </summary>
    public static bool CanActorStopPumpForAccess(Pawn wearer, Pawn actor)
    {
        Apparel pump = GetWornBreastPump(wearer);
        if (pump == null) return true;
        Comp_PortableBreastPump comp = pump.TryGetComp<Comp_PortableBreastPump>();
        if (comp == null || !comp.autoPump) return true;
        if (!comp.IsLockedPumpDef()) return true;
        return !AccessGate.IsGearLocked(pump) || AccessGate.HoldsLockedGearKey(actor, pump);
    }

    /// <summary>临时关泵（清空吸促泌）。wasOn=关前是否开着，结束访问后应 TryResumePumpAfterAccess。</summary>
    public static bool TryStopPumpForAccess(Pawn wearer, Pawn actor, out bool wasOn)
    {
        wasOn = false;
        if (!CanActorStopPumpForAccess(wearer, actor)) return false;
        Apparel pump = GetWornBreastPump(wearer);
        if (pump == null) return true;
        Comp_PortableBreastPump comp = pump.TryGetComp<Comp_PortableBreastPump>();
        if (comp == null || !comp.autoPump) return true;
        wasOn = true;
        comp.autoPump = false;
        ClearPumpStim(wearer);
        LactationPhysiologyHelper.EndSessionDrain(wearer?.Comp_BodyFluidMilkable());
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged(wearer);
        return true;
    }

    /// <summary>访问结束：仅当本次为让路而关、且仍穿着同一泵时恢复开启。</summary>
    public static void TryResumePumpAfterAccess(Pawn wearer, bool wasOn)
    {
        if (!wasOn || wearer == null) return;
        Apparel pump = GetWornBreastPump(wearer);
        if (pump != null && BodyFluid.Latex.NanoBodysuitUtility.IsNanoSuit(pump)
            && !BodyFluid.Latex.NanoBodysuitUtility.NanoPumpShouldRun(pump, breast: true))
            return;
        Comp_PortableBreastPump comp = pump?.TryGetComp<Comp_PortableBreastPump>();
        if (comp == null || comp.autoPump) return;
        comp.autoPump = true;
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged(wearer);
    }

    private Dictionary<string, float> pendingMilk = new Dictionary<string, float>();

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Collections.Look(ref pendingMilk, "BodyFluid.PendingMilk", LookMode.Value, LookMode.Value);
        pendingMilk ??= new Dictionary<string, float>();
        Scribe_Values.Look(ref autoPump, "BodyFluid.PortablePumpAuto", true);
        Scribe_Values.Look(ref intensity, "BodyFluid.PortablePumpTier", PumpIntensityTier.Basic);
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (parent is not Apparel apparel) return;
        if (!BodyFluid.Latex.NanoBodysuitUtility.NanoPumpShouldRun(apparel, breast: true)) return;
        Pawn wearer = apparel.Wearer;
        if (wearer == null || wearer.Dead || !wearer.Spawned) return;
        pendingMilk ??= new Dictionary<string, float>();
        pendingMilkKeysScratch.Clear();
        foreach (string side in pendingMilk.Keys)
            pendingMilkKeysScratch.Add(side);
        for (int i = 0; i < pendingMilkKeysScratch.Count; i++)
        {
            string side = pendingMilkKeysScratch[i];
            float amount = pendingMilk[side];
            pendingMilk.Remove(side);
            EmitSide(wearer, side, amount);
        }
        if (pendingMilk.Count > 0) return;
        if (!wearer.IsLactating()) return;

        if (!autoPump)
        {
            Comp_BodyFluidMilkable idle = wearer.Comp_BodyFluidMilkable();
            if (idle != null && Find.TickManager != null && idle.portablePumpStimUntilTick > Find.TickManager.TicksGame)
                idle.portablePumpStimUntilTick = 0;
            return;
        }

        Comp_BodyFluidMilkable eq = wearer.Comp_BodyFluidMilkable();
        if (eq == null) return;

        if (PumpExternalConnectionUtility.IsConnectedBagBlocked(wearer, wearer, out float bagRoom))
            return;
        eq.FlushBreastContainmentIntoPump(this);

        float hours = GenTicks.TickRareInterval / (float)GenDate.TicksPerHour;
        float health = Mathf.Clamp(wearer.HealthScale, 0.25f, 1f);
        float decompress = StretchDecompressMult(eq);
        float bedVacuumMult = BodyFluid.Latex.Building_LatexBed.GetVacuumPumpRateMultiplier(wearer);
        bool forcedActive = ForcedMode;
        float tierFlowMult = PumpIntensityMath.BreastFlowMultiplier(intensity);
        // 深度睡眠+通电床边：一律 skim（可为 0），勿回落到全速；醒着躺床边不加速
        float want;
        if (TryBedsideSleepSkimWant(wearer, eq, hours, out float skimWant))
            want = skimWant * bedVacuumMult * tierFlowMult;
        else
            want = Mathf.Max(0f, EffectiveUnitsPerHour) * hours * health * decompress * bedVacuumMult * tierFlowMult;

        want = Mathf.Min(want, bagRoom / PortablePumpBedDrainHelper.FluidPerBottledItem);
        // 高挂无菌袋时泵不存液：保持泵运行与增益，但跳过抽液/出瓶/漏地，让乳汁留在乳房内
        bool highHangBlocked = CatheterUtility.IsFlowPathActive(wearer, out var hangPos)
            && hangPos == BagHangPosition.HighInfuse;

        drainedKeys.Clear();
        drainedAmounts.Clear();
        float drained = 0f;
        if (!highHangBlocked && want > 0f && eq.TotalPoolEquivalent() >= Props.minFullness)
        {
            drained = eq.DrainDualStore(
                want, drainedKeys, ignoreBreastLock: false, drainedAmounts, wantIsNutrition: false,
                sideOptions: DrainSideOptions.PreferHealthySides());
        }

        ApplyRunningStimulus(wearer, eq, drained);
        // 12.8 / 12.9 #3：未愈合乳头穿孔 + 关口开泵提示愈合暂停（限频避免刷屏）
        if (KcdPiercingFluidAccessHelper.HasUnhealedBreastPiercing(wearer) && wearer.IsHashIntervalTick(15000, GenTicks.TickRareInterval))
        {
            Messages.Message("BodyFluid.PiercingHealPausedByPump".Translate(wearer.LabelShort), wearer, MessageTypeDefOf.CautionInput, false);
        }
        float tierInflam = PumpIntensityMath.BreastExtraInflammationPulse(intensity);
        if (BodyFluidSettings.enableInflammationModel && !Mathf.Approximately(tierInflam, 0f))
            wearer.LactatingHediffWithComps()?.TryGetComp<HediffComp_BodyFluidLactating>()?.AddInflammationPulse(tierInflam);
        if (forcedActive)
        {
            var lactComp = wearer.LactatingHediffWithComps()?.TryGetComp<HediffComp_BodyFluidLactating>();
            if (wearer.needs?.rest != null)
                wearer.needs.rest.CurLevel = Mathf.Max(0f, wearer.needs.rest.CurLevel - 0.005f);
            if (wearer.needs?.food != null)
                wearer.needs.food.CurLevel = Mathf.Max(0f, wearer.needs.food.CurLevel - 0.004f * BodyFluid.Compat.RjwGenesCompat.HungerCostFactor(wearer));

            // 双池玩法 4：低水位强榨触发「追奶 Power Pumping」（不白嫖奶量，刺激适应与储备，略抬乳腺炎风险）
            var pumpEntries = eq.OpBreastPoolEntries();
            if (pumpEntries != null && pumpEntries.Count > 0 && lactComp != null)
            {
                float adaptAvg = eq.GetAdaptationCapacityMultiplier();
                bool anyPowerPumping = false;
                for (int i = 0; i < pumpEntries.Count; i++)
                {
                    var e = pumpEntries[i];
                    if (string.IsNullOrEmpty(e.Key) || e.Capacity <= 1e-4f) continue;
                    float sideCap = e.Capacity * eq.GetSideAdaptationMultiplier(e.Key, e.Capacity, adaptAvg);
                    if (eq.GetFullnessForKey(e.Key) / sideCap < 0.15f)
                    {
                        eq.AddSideCapacityAdaptation(e.Key, 0.002f * hours);
                        anyPowerPumping = true;
                    }
                }
                if (anyPowerPumping)
                {
                    lactComp.NotifySuckStimulus(0.05f * hours);
                    lactComp.AddLactationBias(0.02f * hours);
                    if (BodyFluidSettings.enableInflammationModel)
                        lactComp.AddInflammationPulse(0.012f * hours);
                }
            }
        }
        if (drained > 0f)
        {
            eq.MarkGatheredNow(drainedKeys: drainedKeys);
            // 便携泵属机挤：挤奶伦理按机挤结算心情
            BodyFluid.Compat.IdeoCompat.NotifyMilkingMethodMood(wearer, machineMilking: true);
            BodyFluidVisualHelper.PulseActivity(wearer, milk: 0.1f);
            MilkingSprayVisualHelper.Burst(wearer, drained);
        }

        if (drained <= 0f || drainedAmounts.Count == 0) return;

        bool colostrumNow = LactationPhysiologyHelper.IsInColostrumPeriod(eq);
        float drainRatioVsPool = eq.SessionDrainTotal() / Mathf.Max(0.01f, eq.maxFullness);
        LactationPhysiologyHelper.NotifyGatherIntensity(eq, MilkingIntensityMode.Gentle, drainRatioVsPool);

        float pulse = EffectiveInflammationPulse;
        if (BodyFluidSettings.enableInflammationModel && !Mathf.Approximately(pulse, 0f))
            wearer.LactatingHediffWithComps()?.TryGetComp<HediffComp_BodyFluidLactating>()?.AddInflammationPulse(pulse);

        colostrumBySide.Clear();
        foreach (var kv in drainedAmounts)
        {
            string sideKey = kv.Key;
            float take = kv.Value;
            if (string.IsNullOrEmpty(sideKey) || take <= 0f) continue;

            if (colostrumNow)
                colostrumBySide[sideKey] = true;

            // 便携泵不存液：抽出量当场送出
            EmitSide(wearer, sideKey, take);
        }
    }

    /// <summary>接入集液袋或互绑对连（液体去处不以件计）时，把本侧待送出量即时送出，不等满 1 瓶。</summary>
    bool TryStreamSide(Pawn wearer, ref float buf)
    {
        PumpExternalConnection state = PumpExternalConnectionUtility.Resolve(wearer, out _, out _);
        if (state != PumpExternalConnection.SterileBag && state != PumpExternalConnection.Interconnect)
            return false;
        if (buf <= 1e-4f) return true;

        ThingDef milkDef = wearer.MilkDef();
        float unitNutrition = milkDef?.GetStatValueAbstract(StatDefOf.Nutrition) ?? 0f;
        const float perItem = PortablePumpBedDrainHelper.FluidPerBottledItem;
        float amount = buf * perItem;
        if (!PumpExternalConnectionUtility.TryRouteFluid(wearer, InfusedFluidKind.Milk, amount, wearer, null, out float unrouted))
            return false; // 袋里是别种液体等：按原瓶装路线处理
        buf = Mathf.Clamp(unrouted / perItem, 0f, buf);
        if (buf <= 1e-4f) buf = 0f;
        float sentUnits = amount / perItem - buf;
        if (unitNutrition > 0f && sentUnits > 1e-4f)
            GameComponent_LatexResonancePool.Current?.DepositFluidNutrition(wearer, unitNutrition * 0.25f * sentUnits);
        return true;
    }

    /// <summary>把本侧本次抽出量立即送出：集液袋/对连直送；接入通电床边站时整瓶入站、余量入站；
    /// 未外接任何容器时不自动装瓶落地，直接漏成地面污渍。泵上不保留任何缓冲。</summary>
    void EmitSide(Pawn wearer, string sideKey, float buf)
    {
        if (buf <= 1e-4f) return;
        if (TryStreamSide(wearer, ref buf))
        {
            if (buf > 1e-4f)
            {
                pendingMilk ??= new Dictionary<string, float>();
                pendingMilk.TryGetValue(sideKey, out float previous);
                pendingMilk[sideKey] = previous + buf;
            }
            return;
        }
        if (PortablePumpBedDrainHelper.HasActiveBedsideStation(wearer))
        {
            while (buf >= 1f - 1e-4f)
            {
                buf -= 1f;
                if (buf < 0f) buf = 0f;
                TryEmitOneUnitToBedside(wearer, sideKey);
            }
        }
        if (buf > 1e-4f)
            FlushRemainderOut(wearer, sideKey, buf);
    }

    /// <summary>深度睡眠 + 通电床边站：只抽超 85% 满度；适用时返回 true（want 可为 0）。</summary>
    static bool TryBedsideSleepSkimWant(Pawn wearer, Comp_BodyFluidMilkable eq, float hours, out float want)
    {
        want = 0f;
        if (eq == null || wearer?.CurrentBed() == null) return false;
        if (!PortablePumpBedDrainHelper.HasActiveBedsideStation(wearer)) return false;
        if (!PortablePumpBedDrainHelper.IsDeepSleeping(wearer)) return false;
        float comfort = eq.maxFullness * 0.85f;
        float excess = eq.TotalPoolEquivalent() - comfort;
        if (excess > 0.05f)
        {
            float mult = PortablePumpBedDrainHelper.GetBedsideFlowMult(wearer);
            want = Mathf.Min(excess, 0.12f * hours * mult);
        }
        return true;
    }

    /// <summary>Slime/Resin：平时基础抽速更慢；超过基础容量后减压档 1.75×。</summary>
    static float StretchDecompressMult(Comp_BodyFluidMilkable eq)
    {
        Pawn p = eq?.parent as Pawn;
        if (p == null) return 1f;
        p.GetBreastPoolEntries(PortablePumpPoolScratch);
        var entries = PortablePumpPoolScratch;
        if (entries == null || entries.Count == 0) return 1f;
        float maxStretch = 1f;
        float baseCap = 0f;
        bool slimeOrResin = false;
        for (int i = 0; i < entries.Count; i++)
        {
            maxStretch = Mathf.Max(maxStretch, entries[i].StretchCapFactor);
            baseCap += entries[i].Capacity;
            if (entries[i].StretchCapFactor >= 1.34f)
                slimeOrResin = true;
        }
        if (!slimeOrResin) return 1f;
        float adaptMult = eq.GetAdaptationCapacityMultiplier(baseCap);
        float baseMax = baseCap * adaptMult;
        if (baseMax <= 0.01f) return 1f;
        // 平时更慢；超基础容量后减压加速
        if (eq.Fullness <= baseMax + 0.01f)
            return 0.72f;
        return 1.75f;
    }

    static void ClearPumpStim(Pawn wearer)
    {
        Comp_BodyFluidMilkable eq = wearer?.Comp_BodyFluidMilkable();
        if (eq != null && Find.TickManager != null && eq.portablePumpStimUntilTick > Find.TickManager.TicksGame)
            eq.portablePumpStimUntilTick = 0;
    }

    void ApplyRunningStimulus(Pawn wearer, Comp_BodyFluidMilkable eq, float drained)
    {
        eq.portablePumpStimUntilTick = Find.TickManager.TicksGame + GenTicks.TickRareInterval + 30;
        var lact = wearer.LactatingHediffWithComps();
        if (lact == null) return;
        var lactComp = lact.TryGetComp<HediffComp_BodyFluidLactating>();
        // 饥饿停产不抬 S；抽奶强于空吸
        if (PawnUtility.BodyResourceGrowthSpeed(wearer) > 0f)
            lactComp?.NotifySuckStimulus(drained > 0f ? 0.06f : 0.03f);

        float letdown = EffectiveLetdownMult * PumpIntensityMath.BreastLetdownMultiplier(intensity);
        if (drained > 0f && drainedKeys.Count > 0)
        {
            lact.OnGatheredLetdownByKeys(drainedKeys, letdown);
            return;
        }

        wearer.GetBreastPoolEntries(PortablePumpPoolScratch);
        var entries = PortablePumpPoolScratch;
        if (entries == null || entries.Count == 0) return;
        var keys = new List<string>(entries.Count);
        for (int i = 0; i < entries.Count; i++)
            keys.Add(entries[i].Key);
        lact.OnGatheredLetdownByKeys(keys, letdown * 0.55f);
    }

    /// <summary>关泵期间罩内暂存奶开泵后按侧立即送出（泵本身不留液）。</summary>
    public void IngestContainedHarnessMilk(Pawn wearer, float amount)
    {
        if (wearer == null || amount <= 1e-4f) return;
        wearer.GetBreastPoolEntries(PortablePumpPoolScratch);
        var entries = PortablePumpPoolScratch;
        if (entries == null || entries.Count == 0)
            return;
        float per = amount / entries.Count;
        for (int i = 0; i < entries.Count; i++)
        {
            string sideKey = entries[i].Key;
            if (string.IsNullOrEmpty(sideKey)) continue;
            EmitSide(wearer, sideKey, per);
        }
    }

    /// <summary>把不足 1 瓶的零头立即送出泵：通电床边站（站上记零头）优先，否则在穿戴者脚边落地成污渍。</summary>
    void FlushRemainderOut(Pawn wearer, string sideKey, float units)
    {
        if (wearer == null || units <= 1e-4f) return;
        const float perItem = PortablePumpBedDrainHelper.FluidPerBottledItem;
        Thing station = PortablePumpBedDrainHelper.GetActiveBedsideStation(wearer);
        if (station != null)
        {
            float accepted = PortablePumpBedDrainHelper.TryAcceptFluid(station, InfusedFluidKind.Milk, units * perItem, wearer);
            if (accepted >= units * perItem - 1e-4f) return;
        }
        if (wearer.MapHeld != null)
        {
            ThingDef filth = BodyFluidDefOf.BodyFluid_HumanMilkFilth ?? ThingDefOf.Filth_Dirt;
            try { FilthMaker.TryMakeFilth(wearer.PositionHeld, wearer.MapHeld, filth, 1); } catch { }
        }
    }

    /// <summary>仅接入通电床边集液站时产出盖章整瓶入站；未接容器时绝不落地出瓶，改为地面污渍。</summary>
    void TryEmitOneUnitToBedside(Pawn wearer, string sideKey)
    {
        ThingDef milkDef = wearer.MilkDef();
        if (milkDef == null) return;

        float unitNutrition = milkDef.GetStatValueAbstract(StatDefOf.Nutrition);
        Thing thing = ThingMaker.MakeThing(milkDef);
        thing.stackCount = 1;
        StampProducer(wearer, thing, sideKey);

        if (PortablePumpBedDrainHelper.TryRouteFromBed(wearer, thing))
        {
            if (unitNutrition > 0f)
                GameComponent_LatexResonancePool.Current?.DepositFluidNutrition(wearer, unitNutrition * 0.25f);
            return;
        }

        if (!thing.Destroyed) thing.Destroy();
        FlushRemainderOut(wearer, sideKey, 1f);
    }

    void StampProducer(Pawn pawn, Thing thing, string sideKey)
    {
        if (thing.TryGetComp<Comp_ShowProducer>() is not Comp_ShowProducer show) return;
        if (pawn.RaceProps.Humanlike)
        {
            show.producer = pawn;
            show.producerKind = pawn.kindDef;
        }
        var milk = pawn.Comp_BodyFluidMilkable();
        if (milk != null && !string.IsNullOrEmpty(sideKey))
        {
            qualityKeyScratch.Clear();
            qualityKeyScratch.Add(sideKey);
            if (pawn.IsAdult())
            {
                float depth = milk.TakeNextAdultDrainDepth01(sideKey);
                show.milkQuality = MilkQualityHelper.QualityForAdultDrainStamp(pawn, qualityKeyScratch, depth);
            }
            else
                show.milkQuality = MilkQualityHelper.QualityForGather(pawn, qualityKeyScratch);
        }
        if (colostrumBySide.TryGetValue(sideKey, out bool colo) && colo)
            LactationPhysiologyHelper.ApplyColostrumStamp(show, pawn.Comp_BodyFluidMilkable(), force: true);
    }

    /// <summary>瓶液位贴图：便携泵不存液，始终为 0（保留接口供罩杯/瓶液位贴图调用）。</summary>
    public float MaxSideStoredUnits() => 0f;

    public override string CompInspectStringExtra()
    {
        string state = autoPump ? "BodyFluid.PortablePumpOn".Translate() : "BodyFluid.PortablePumpOff".Translate();
        if (autoPump)
            state += " (" + Comp_NanoBodysuit.PumpTierLabel(intensity) + ")";
        string s = state;
        if (parent is Apparel ap && ap.Wearer != null)
        {
            if (IsLockedPumpDef() && RjwBondageHelper.IsLockedPumpSealed(ap.Wearer))
            {
                s += "\n" + "BodyFluid.PortablePumpLockedOffSeal".Translate();
                string keyName = ResolveLockKeyholderShort(ap);
                float fullPct = 0f;
                if (ap.Wearer.Comp_BodyFluidMilkable() is Comp_BodyFluidMilkable mc && mc.maxFullness > 0.01f)
                    fullPct = Mathf.Clamp01(mc.Fullness / mc.maxFullness);
                s += "\n" + "BodyFluid.ChestLockInspect".Translate(keyName, fullPct.ToStringPercent());
            }
            else if (!autoPump)
                s += "\n" + "BodyFluid.PortablePumpOffConsequence".Translate();
            else if (ap.Wearer.Comp_BodyFluidMilkable() is Comp_BodyFluidMilkable eq
                && eq.TotalPoolEquivalent() < Props.minFullness)
                s += "\n" + "BodyFluid.PortablePumpEmptySuck".Translate();
            else if (TryBedsideSleepSkimWant(ap.Wearer, ap.Wearer.Comp_BodyFluidMilkable(), 0f, out _))
                s += "\n" + "BodyFluid.PortablePumpBedsideSkim".Translate();

            bool highHangInfuse = CatheterUtility.IsFlowPathActive(ap.Wearer, out var hangPos)
                && hangPos == BagHangPosition.HighInfuse;
            if (autoPump && !highHangInfuse
                && PumpExternalConnectionUtility.Resolve(ap.Wearer, out _, out _) == PumpExternalConnection.None)
            {
                s += "\n" + "BodyFluid.PumpUnattachedWarn".Translate();
            }
        }
        return s;
    }

    static string ResolveLockKeyholderShort(Apparel ap)
    {
        Pawn prod = ap?.TryGetComp<Comp_LockableApparel>()?.LockProducer ?? ap?.TryGetComp<Comp_ShowProducer>()?.producer;
        return prod != null ? prod.LabelShort : "BodyFluid.FluidAccessUnknownKeyholder".Translate();
    }

    bool IsLockedPumpDef()
        => Comp_LockableApparel.IsLockedApparel(parent as Apparel);
}

using Verse;
using System.Collections.Generic;
using System.Text;
using MilkCum.Core;
using MilkCum.Milk.Data;
using MilkCum.Milk.Fluids;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using RimWorld;
using UnityEngine;

namespace MilkCum.Milk.Comps;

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
[StaticConstructorOnStartup]
public class Comp_PortableBreastPump : ThingComp
{
    /// <summary>空吸时相对基础流速的促泌倍率。</summary>
    public const float EmptySuckFlowMult = 1.25f;

    CompProperties_PortableBreastPump Props => (CompProperties_PortableBreastPump)props;

    bool autoPump = true;
    bool forcedMode;
    /// <summary>
    /// 各池侧待送出量（方案 A：泵本身不储液）。接入集液袋/对连时随抽出即时送出；
    /// 仅在去处按件计（床边站瓶装 / 落地）时保留不足 1 瓶的零头，或对连暂停、袋只装下一部分时暂存等待重试。
    /// 旧档里的数值照常读入并在下次 tick 送出。
    /// </summary>
    Dictionary<string, float> storedBySide = new();
    /// <summary>各侧缓冲期内最差品质（&lt;0 未采样）。</summary>
    Dictionary<string, float> qualityBySide = new();
    /// <summary>各侧缓冲是否含初乳窗。</summary>
    Dictionary<string, bool> colostrumBySide = new();

    readonly List<string> drainedKeys = new();
    readonly Dictionary<string, float> drainedAmounts = new();
    readonly List<string> qualityKeyScratch = new(1);

    public bool AutoPump => autoPump;
    public bool IsLockedPump => IsLockedPumpDef();
    public bool ForcedMode => forcedMode && IsLockedPump;

    internal void SetForcedMode(bool on)
    {
        bool prev = forcedMode;
        forcedMode = on && IsLockedPump;
        if (prev != forcedMode)
            MilkCum.UI.Window_ProducerRestrictions.NotifyStateChanged((parent as Apparel)?.Wearer);
    }

    float EffectiveUnitsPerHour =>
        parent.TryGetComp<Comp_LockableApparel>()?.GetEffectiveUnitsPerHour(Props.unitsPerHour) ?? Props.unitsPerHour;

    float EffectiveLetdownMult =>
        parent.TryGetComp<Comp_LockableApparel>()?.GetEffectiveLetdownMult(Props.letdownMult) ?? Props.letdownMult;

    float EffectiveInflammationPulse =>
        parent.TryGetComp<Comp_LockableApparel>()?.GetEffectiveInflammationPulse(Props.inflammationPulse) ?? Props.inflammationPulse;

    internal void SetAutoPump(bool on)
    {
        if (autoPump == on) return;
        autoPump = on;
        if (!on && parent is Apparel apparel)
            ClearPumpStim(apparel.Wearer);
        MilkCum.UI.Window_ProducerRestrictions.NotifyStateChanged((parent as Apparel)?.Wearer);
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
            if (MilkCum.Milk.Helpers.NanoBodysuitUtility.IsNanoSuit(a))
            {
                nano ??= a;
                continue;
            }
            return a;
        }
        if (nano != null && MilkCum.Milk.Helpers.NanoBodysuitUtility.NanoPumpShouldRun(nano, breast: true))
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
        return actor != null && RjwBondageHelper.HasMatchingHolokey(actor, pump);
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
        LactationPhysiologyHelper.EndSessionDrain(wearer?.CompMilkCumMilkable());
        return true;
    }

    /// <summary>访问结束：仅当本次为让路而关、且仍穿着同一泵时恢复开启。</summary>
    public static void TryResumePumpAfterAccess(Pawn wearer, bool wasOn)
    {
        if (!wasOn || wearer == null) return;
        Apparel pump = GetWornBreastPump(wearer);
        if (pump != null && MilkCum.Milk.Helpers.NanoBodysuitUtility.IsNanoSuit(pump)
            && !MilkCum.Milk.Helpers.NanoBodysuitUtility.NanoPumpShouldRun(pump, breast: true))
            return;
        Comp_PortableBreastPump comp = pump?.TryGetComp<Comp_PortableBreastPump>();
        if (comp == null || comp.autoPump) return;
        comp.autoPump = true;
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref autoPump, "MilkCum.PortablePumpAuto", true);
        Scribe_Values.Look(ref forcedMode, "MilkCum.PortablePumpForced", false);
        Scribe_Collections.Look(ref storedBySide, "MilkCum.PortablePumpStoredBySide", LookMode.Value);
        Scribe_Collections.Look(ref qualityBySide, "MilkCum.PortablePumpQualityBySide", LookMode.Value);
        Scribe_Collections.Look(ref colostrumBySide, "MilkCum.PortablePumpColostrumBySide", LookMode.Value);
        storedBySide ??= new Dictionary<string, float>();
        qualityBySide ??= new Dictionary<string, float>();
        colostrumBySide ??= new Dictionary<string, bool>();
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (parent is not Apparel apparel) return;
        if (!MilkCum.Milk.Helpers.NanoBodysuitUtility.NanoPumpShouldRun(apparel, breast: true)) return;
        Pawn wearer = apparel.Wearer;
        if (wearer == null || wearer.Dead || wearer.Downed || !wearer.Spawned) return;
        // 之前暂存的量（对连暂停、部分入袋、旧档缓冲）每次都重试送出
        RetryStoredSides(wearer);
        if (!wearer.IsLactating()) return;

        if (!autoPump)
        {
            CompMilkCumMilkable idle = wearer.CompMilkCumMilkable();
            if (idle != null && Find.TickManager != null && idle.portablePumpStimUntilTick > Find.TickManager.TicksGame)
                idle.portablePumpStimUntilTick = 0;
            return;
        }

        CompMilkCumMilkable eq = wearer.CompMilkCumMilkable();
        if (eq == null) return;

        eq.FlushBreastContainmentIntoPump(this);

        float hours = GenTicks.TickRareInterval / (float)GenDate.TicksPerHour;
        float health = Mathf.Clamp(wearer.HealthScale, 0.25f, 1f);
        float decompress = StretchDecompressMult(eq);
        float bedVacuumMult = MilkCum.Milk.Buildings.Building_LatexBed.GetVacuumPumpRateMultiplier(wearer);
        bool forcedActive = ForcedMode;
        float forcedMult = forcedActive ? 1.6f : 1f;
        // 深度睡眠+通电床边：一律 skim（可为 0），勿回落到全速；醒着躺床边不加速
        float want;
        if (TryBedsideSleepSkimWant(wearer, eq, hours, out float skimWant))
            want = skimWant * bedVacuumMult * forcedMult;
        else
            want = Mathf.Max(0f, EffectiveUnitsPerHour) * hours * health * decompress * bedVacuumMult * forcedMult;

        drainedKeys.Clear();
        drainedAmounts.Clear();
        float drained = 0f;
        if (want > 0f && eq.TotalPoolEquivalent() >= Props.minFullness)
        {
            drained = eq.DrainDualStore(
                want, drainedKeys, ignoreBreastLock: false, drainedAmounts, wantIsNutrition: false,
                sideOptions: DrainSideOptions.PreferHealthySides());
        }

        ApplyRunningStimulus(wearer, eq, drained);
        if (forcedActive)
        {
            if (MilkCumSettings.enableInflammationModel)
                wearer.LactatingHediffWithComps()?.TryGetComp<HediffComp_MilkCumLactating>()?.AddInflammationPulse(0.008f);
            if (wearer.needs?.rest != null)
                wearer.needs.rest.CurLevel = Mathf.Max(0f, wearer.needs.rest.CurLevel - 0.005f);
            if (wearer.needs?.food != null)
                wearer.needs.food.CurLevel = Mathf.Max(0f, wearer.needs.food.CurLevel - 0.004f);
        }
        if (drained > 0f)
        {
            eq.MarkGatheredNow();
            // 便携泵属机挤：挤奶伦理按机挤结算心情
            MilkCum.Compat.IdeoCompat.NotifyMilkingMethodMood(wearer, machineMilking: true);
            BodyFluidVisualHelper.PulseActivity(wearer, milk: 0.1f);
            MilkingSprayVisualHelper.Burst(wearer, drained);
        }

        if (drained <= 0f || drainedAmounts.Count == 0) return;

        bool colostrumNow = LactationPhysiologyHelper.IsInColostrumPeriod(eq);
        float drainRatioVsPool = eq.SessionDrainTotal() / Mathf.Max(0.01f, eq.maxFullness);
        LactationPhysiologyHelper.NotifyGatherIntensity(eq, MilkingIntensityMode.Gentle, drainRatioVsPool);

        float pulse = EffectiveInflammationPulse;
        if (MilkCumSettings.enableInflammationModel && !Mathf.Approximately(pulse, 0f))
            wearer.LactatingHediffWithComps()?.TryGetComp<HediffComp_MilkCumLactating>()?.AddInflammationPulse(pulse);

        foreach (var kv in drainedAmounts)
        {
            string sideKey = kv.Key;
            float take = kv.Value;
            if (string.IsNullOrEmpty(sideKey) || take <= 0f) continue;

            storedBySide.TryGetValue(sideKey, out float buf);
            buf += take;
            storedBySide[sideKey] = buf;

            if (colostrumNow)
                colostrumBySide[sideKey] = true;

            EmitWhileFull(wearer, sideKey);
        }
    }

    void RetryStoredSides(Pawn wearer)
    {
        if (storedBySide.Count == 0) return;
        var keys = new List<string>(storedBySide.Keys);
        for (int i = 0; i < keys.Count; i++)
            EmitWhileFull(wearer, keys[i]);
    }

    /// <summary>接入集液袋或互绑对连（液体去处不以件计）时，把本侧待送出量即时送出，不等满 1 瓶。</summary>
    bool TryStreamSide(Pawn wearer, string sideKey, ref float buf)
    {
        PumpExternalConnection state = PumpExternalConnectionUtility.Resolve(wearer, out _, out _);
        if (state != PumpExternalConnection.SterileBag && state != PumpExternalConnection.Interconnect)
            return false;
        if (buf <= 1e-4f) return true;

        ThingDef milkDef = wearer.MilkDef();
        float unitNutrition = milkDef?.GetStatValueAbstract(StatDefOf.Nutrition) ?? 0f;
        if (unitNutrition > 0f && LatexDualResonanceHelper.TryDivertMutualFeeding(wearer, unitNutrition * buf))
        {
            buf = 0f;
            return true;
        }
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

    void EmitWhileFull(Pawn wearer, string sideKey)
    {
        if (!storedBySide.TryGetValue(sideKey, out float buf)) return;
        if (!TryStreamSide(wearer, sideKey, ref buf))
        {
            while (buf >= 1f - 1e-4f)
            {
                buf -= 1f;
                if (buf < 0f) buf = 0f;
                TryEmitOneUnit(wearer, sideKey);
                // 未送出的整瓶改送床边站或落地，不留在泵里
            }
        }
        // 便携泵不存液：不足 1 瓶的零头也立即送出（床边站可记零头，否则落地），泵内不保留
        if (buf > 1e-4f)
        {
            FlushRemainderOut(wearer, sideKey, buf);
            buf = 0f;
        }
        if (buf <= 1e-4f)
        {
            storedBySide.Remove(sideKey);
            colostrumBySide.Remove(sideKey);
        }
        else
            storedBySide[sideKey] = buf;
    }

    /// <summary>深度睡眠 + 通电床边站：只抽超 85% 满度；适用时返回 true（want 可为 0）。</summary>
    static bool TryBedsideSleepSkimWant(Pawn wearer, CompMilkCumMilkable eq, float hours, out float want)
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
    static float StretchDecompressMult(CompMilkCumMilkable eq)
    {
        Pawn p = eq?.parent as Pawn;
        if (p == null) return 1f;
        var entries = p.GetBreastPoolEntries();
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
        CompMilkCumMilkable eq = wearer?.CompMilkCumMilkable();
        if (eq != null && Find.TickManager != null && eq.portablePumpStimUntilTick > Find.TickManager.TicksGame)
            eq.portablePumpStimUntilTick = 0;
    }

    void ApplyRunningStimulus(Pawn wearer, CompMilkCumMilkable eq, float drained)
    {
        eq.portablePumpStimUntilTick = Find.TickManager.TicksGame + GenTicks.TickRareInterval + 30;
        var lact = wearer.LactatingHediffWithComps();
        if (lact == null) return;
        var lactComp = lact.TryGetComp<HediffComp_MilkCumLactating>();
        // 饥饿停产不抬 S；抽奶强于空吸
        if (PawnUtility.BodyResourceGrowthSpeed(wearer) > 0f)
            lactComp?.NotifySuckStimulus(drained > 0f ? 0.06f : 0.03f);

        float letdown = EffectiveLetdownMult;
        if (drained > 0f && drainedKeys.Count > 0)
        {
            lact.OnGatheredLetdownByKeys(drainedKeys, letdown);
            return;
        }

        var entries = wearer.GetBreastPoolEntries();
        if (entries == null || entries.Count == 0) return;
        var keys = new List<string>(entries.Count);
        for (int i = 0; i < entries.Count; i++)
            keys.Add(entries[i].Key);
        lact.OnGatheredLetdownByKeys(keys, letdown * 0.55f);
    }

    /// <summary>关泵期间罩内暂存奶开泵后灌入按侧缓冲并尝试出瓶。</summary>
    public void IngestContainedHarnessMilk(Pawn wearer, float amount)
    {
        if (wearer == null || amount <= 1e-4f) return;
        var entries = wearer.GetBreastPoolEntries();
        if (entries == null || entries.Count == 0)
            return;
        float per = amount / entries.Count;
        for (int i = 0; i < entries.Count; i++)
        {
            string sideKey = entries[i].Key;
            if (string.IsNullOrEmpty(sideKey)) continue;
            storedBySide.TryGetValue(sideKey, out float buf);
            storedBySide[sideKey] = buf + per;
            EmitWhileFull(wearer, sideKey);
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
            ThingDef filth = DefDatabase<ThingDef>.GetNamedSilentFail("MilkCum_HumanMilkFilth") ?? ThingDefOf.Filth_Dirt;
            try { FilthMaker.TryMakeFilth(wearer.PositionHeld, wearer.MapHeld, filth, 1); } catch { }
        }
    }

    /// <summary>返回未送出的瓶数比例（0～1）；&gt;0 表示被暂停，调用方折回缓冲。</summary>
    float TryEmitOneUnit(Pawn wearer, string sideKey)
    {
        ThingDef milkDef = wearer.MilkDef();
        if (milkDef == null) return 0f;

        float unitNutrition = milkDef.GetStatValueAbstract(StatDefOf.Nutrition);
        if (unitNutrition > 0f && LatexDualResonanceHelper.TryDivertMutualFeeding(wearer, unitNutrition))
            return 0f;
        if (unitNutrition > 0f)
            GameComponent_LatexResonancePool.Current?.DepositFluidNutrition(wearer, unitNutrition * 0.25f);

        Thing thing = ThingMaker.MakeThing(milkDef);
        thing.stackCount = 1;
        StampProducer(wearer, thing, sideKey);

        if (PumpExternalConnectionUtility.TryRouteFluid(wearer, InfusedFluidKind.Milk, 0.2f, wearer, thing, out float unrouted))
        {
            if (unrouted > 0.0001f)
            {
                // 未送出（对连暂停/部分入袋）：泵不存液，改送床边站或落地
                if (!thing.Destroyed) thing.Destroy();
                FlushRemainderOut(wearer, sideKey, Mathf.Clamp01(unrouted / 0.2f));
                return 0f;
            }
            return 0f;
        }
        if (PortablePumpBedDrainHelper.TryRouteFromBed(wearer, thing))
            return 0f;
        // 未接入：不进背包囤积
        if (wearer.Map != null)
            GenPlace.TryPlaceThing(thing, wearer.Position, wearer.Map, ThingPlaceMode.Near);
        else
            thing.Destroy();
        return 0f;
    }

    void StampProducer(Pawn pawn, Thing thing, string sideKey)
    {
        if (thing.TryGetComp<CompShowProducer>() is not CompShowProducer show) return;
        if (pawn.RaceProps.Humanlike)
        {
            show.producer = pawn;
            show.producerKind = pawn.kindDef;
        }
        var milk = pawn.CompMilkCumMilkable();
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
            LactationPhysiologyHelper.ApplyColostrumStamp(show, pawn.CompMilkCumMilkable(), force: true);
    }

    float TotalStored()
    {
        float t = 0f;
        foreach (var kv in storedBySide)
            t += kv.Value;
        return t;
    }

    /// <summary>瓶液位贴图：单侧缓冲 0~1 瓶当量的峰值。</summary>
    public float MaxSideStoredUnits()
    {
        float max = 0f;
        foreach (var kv in storedBySide)
            max = Mathf.Max(max, kv.Value);
        return max;
    }

    public override string CompInspectStringExtra()
    {
        string state = autoPump ? "MilkCum.PortablePumpOn".Translate() : "MilkCum.PortablePumpOff".Translate();
        if (autoPump && ForcedMode)
            state += " (" + "MilkCum.NanoPumpForced".Translate() + ")";
        string s = state;
        if (parent is Apparel ap && ap.Wearer != null)
        {
            if (IsLockedPumpDef() && RjwBondageHelper.IsLockedPumpSealed(ap.Wearer))
                s += "\n" + "MilkCum.PortablePumpLockedOffSeal".Translate();
            else if (!autoPump)
                s += "\n" + "MilkCum.PortablePumpOffConsequence".Translate();
            else if (ap.Wearer.CompMilkCumMilkable() is CompMilkCumMilkable eq
                && eq.Fullness < Props.minFullness)
                s += "\n" + "MilkCum.PortablePumpEmptySuck".Translate();
            else if (TryBedsideSleepSkimWant(ap.Wearer, ap.Wearer.CompMilkCumMilkable(), 0f, out _))
                s += "\n" + "MilkCum.PortablePumpBedsideSkim".Translate();
        }
        return s;
    }

    string FormatStoredBySide()
    {
        if (storedBySide.Count == 0) return null;
        var entries = (parent as Apparel)?.Wearer?.GetBreastPoolEntries();
        float left = 0f, right = 0f, other = 0f;
        foreach (var kv in storedBySide)
        {
            bool? isLeft = null;
            if (entries != null)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    if (entries[i].Key == kv.Key)
                    {
                        isLeft = entries[i].IsLeft;
                        break;
                    }
                }
            }
            if (isLeft == true) left += kv.Value;
            else if (isLeft == false) right += kv.Value;
            else other += kv.Value;
        }
        var sb = new StringBuilder();
        if (left > 1e-4f) sb.Append("MilkCum.PortablePumpSideL".Translate(left.ToString("F2")));
        if (right > 1e-4f)
        {
            if (sb.Length > 0) sb.Append(" · ");
            sb.Append("MilkCum.PortablePumpSideR".Translate(right.ToString("F2")));
        }
        if (other > 1e-4f)
        {
            if (sb.Length > 0) sb.Append(" · ");
            sb.Append(other.ToString("F2"));
        }
        return sb.Length > 0 ? sb.ToString() : null;
    }

    public override IEnumerable<Gizmo> CompGetWornGizmosExtra()
    {
        foreach (Gizmo g in base.CompGetWornGizmosExtra())
            yield return g;
        if (MilkCum.Milk.Helpers.NanoBodysuitUtility.IsNanoSuit(parent)) yield break;
        if (IsLockedPumpDef()) yield break;
        yield return MakeToggleGizmo();
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo g in base.CompGetGizmosExtra())
            yield return g;
        if (parent is Apparel { Wearer: null } && !IsLockedPumpDef())
            yield return MakeToggleGizmo();
    }

    bool IsLockedPumpDef()
        => Comp_LockableApparel.IsLockedApparel(parent as Apparel);

    static Texture2D _gizmoIcon;
    static Texture2D GizmoIcon =>
        _gizmoIcon ??= ContentFinder<Texture2D>.Get("Things/Item/Apparel/PortableBreastPump", reportFailure: false)
            ?? BaseContent.BadTex;

    Command_Toggle MakeToggleGizmo()
    {
        Pawn wearer = (parent as Apparel)?.Wearer;
        var g = new Command_Toggle
        {
            defaultLabel = autoPump ? "MilkCum.PortablePumpOn".Translate() : "MilkCum.PortablePumpOff".Translate(),
            defaultDesc = "MilkCum.PortablePumpToggleDesc".Translate(),
            icon = GizmoIcon,
            isActive = () => autoPump,
            toggleAction = () =>
            {
                autoPump = !autoPump;
                if (!autoPump && wearer != null)
                {
                    ClearPumpStim(wearer);
                    LactationPhysiologyHelper.EndSessionDrain(wearer.CompMilkCumMilkable());
                }
            }
        };
        return g;
    }
}

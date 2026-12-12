using System.Collections.Generic;
using System.Text;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;

/// <summary>
/// 便携吸奶泵（贴肤 EM_BreastSkinDevice，与罩/胸罩互斥；衬衫可盖）。无锁自管；带锁仅 Holokey 开关。
/// 开=按侧抽/空吸促泌，满 1 按侧分瓶盖章；关/带锁关见密封语义。见 记忆库/逻辑.md §12.10。
/// </summary>
[StaticConstructorOnStartup]
public class Comp_PortableBreastPump : ThingComp
{
    /// <summary>空吸时相对基础流速的促泌倍率。</summary>
    public const float EmptySuckFlowMult = 1.25f;

    CompProperties_PortableBreastPump Props => (CompProperties_PortableBreastPump)props;

    bool autoPump = true;
    /// <summary>各池侧缓冲量（满 1 → 该侧独立出瓶）。</summary>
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

    /// <summary>穿戴中的便携吸奶泵（无锁或带锁）。</summary>
    public static Apparel GetWornBreastPump(Pawn p)
    {
        if (p?.apparel?.WornApparel == null) return null;
        for (int i = 0; i < p.apparel.WornApparel.Count; i++)
        {
            Apparel a = p.apparel.WornApparel[i];
            if (a?.TryGetComp<Comp_PortableBreastPump>() != null)
                return a;
        }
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
        LactationPhysiologyHelper.ClearSessionDrain(wearer?.CompEquallyMilkable());
        return true;
    }

    /// <summary>访问结束：仅当本次为让路而关、且仍穿着同一泵时恢复开启。</summary>
    public static void TryResumePumpAfterAccess(Pawn wearer, bool wasOn)
    {
        if (!wasOn || wearer == null) return;
        Apparel pump = GetWornBreastPump(wearer);
        Comp_PortableBreastPump comp = pump?.TryGetComp<Comp_PortableBreastPump>();
        if (comp == null || comp.autoPump) return;
        comp.autoPump = true;
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref autoPump, "EM.PortablePumpAuto", true);
        Scribe_Collections.Look(ref storedBySide, "EM.PortablePumpStoredBySide", LookMode.Value);
        Scribe_Collections.Look(ref qualityBySide, "EM.PortablePumpQualityBySide", LookMode.Value);
        Scribe_Collections.Look(ref colostrumBySide, "EM.PortablePumpColostrumBySide", LookMode.Value);
        storedBySide ??= new Dictionary<string, float>();
        qualityBySide ??= new Dictionary<string, float>();
        colostrumBySide ??= new Dictionary<string, bool>();
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (parent is not Apparel apparel) return;
        Pawn wearer = apparel.Wearer;
        if (wearer == null || wearer.Dead || wearer.Downed || !wearer.Spawned) return;
        if (!wearer.IsLactating()) return;

        if (!autoPump)
        {
            CompEquallyMilkable idle = wearer.CompEquallyMilkable();
            if (idle != null && Find.TickManager != null && idle.portablePumpStimUntilTick > Find.TickManager.TicksGame)
                idle.portablePumpStimUntilTick = 0;
            return;
        }

        CompEquallyMilkable eq = wearer.CompEquallyMilkable();
        if (eq == null) return;

        float hours = GenTicks.TickRareInterval / (float)GenDate.TicksPerHour;
        float health = Mathf.Clamp(wearer.HealthScale, 0.25f, 1f);
        float stationMult = PortablePumpBedDrainHelper.HasActiveBedsideStation(wearer)
            ? PortablePumpBedDrainHelper.BedsideStationFlowMult
            : 1f;
        float want = Mathf.Max(0f, Props.unitsPerHour) * hours * health * stationMult;

        drainedKeys.Clear();
        drainedAmounts.Clear();
        float drained = 0f;
        if (want > 0f && eq.Fullness >= Props.minFullness)
            drained = eq.DrainForConsume(want, drainedKeys, ignoreBreastLock: false, drainedAmounts);

        ApplyRunningStimulus(wearer, eq, drained);
        if (drained > 0f)
            eq.MarkGatheredNow();

        if (drained <= 0f || drainedAmounts.Count == 0) return;

        bool colostrumNow = LactationPhysiologyHelper.IsInColostrumPeriod(eq);
        float sessionDrained = 0f;
        if (eq.sessionDrainAmounts != null)
        {
            foreach (var kv in eq.sessionDrainAmounts)
                sessionDrained += kv.Value;
        }
        float drainRatioVsPool = sessionDrained / Mathf.Max(0.01f, eq.maxFullness);
        LactationPhysiologyHelper.NotifyGatherIntensity(eq, MilkingIntensityMode.Gentle, drainRatioVsPool);

        if (EqualMilkingSettings.enableInflammationModel && !Mathf.Approximately(Props.inflammationPulse, 0f))
            wearer.LactatingHediffWithComps()?.TryGetComp<HediffComp_EqualMilkingLactating>()?.AddInflammationPulse(Props.inflammationPulse);

        foreach (var kv in drainedAmounts)
        {
            string sideKey = kv.Key;
            float take = kv.Value;
            if (string.IsNullOrEmpty(sideKey) || take <= 0f) continue;

            storedBySide.TryGetValue(sideKey, out float buf);
            buf += take;
            storedBySide[sideKey] = buf;

            qualityKeyScratch.Clear();
            qualityKeyScratch.Add(sideKey);
            AccumulateSideQuality(sideKey, MilkQualityHelper.QualityForGather(wearer, qualityKeyScratch));
            if (colostrumNow)
                colostrumBySide[sideKey] = true;

            EmitWhileFull(wearer, sideKey);
        }
    }

    void EmitWhileFull(Pawn wearer, string sideKey)
    {
        if (!storedBySide.TryGetValue(sideKey, out float buf)) return;
        while (buf >= 1f - 1e-4f)
        {
            buf -= 1f;
            if (buf < 0f) buf = 0f;
            TryEmitOneUnit(wearer, sideKey);
            LactationPhysiologyHelper.NotifyGatherIntensity(
                wearer.CompEquallyMilkable(), MilkingIntensityMode.Gentle, 1f);
        }
        if (buf <= 1e-4f)
        {
            storedBySide.Remove(sideKey);
            qualityBySide.Remove(sideKey);
            colostrumBySide.Remove(sideKey);
        }
        else
            storedBySide[sideKey] = buf;
    }

    static void ClearPumpStim(Pawn wearer)
    {
        CompEquallyMilkable eq = wearer?.CompEquallyMilkable();
        if (eq != null && Find.TickManager != null && eq.portablePumpStimUntilTick > Find.TickManager.TicksGame)
            eq.portablePumpStimUntilTick = 0;
    }

    void ApplyRunningStimulus(Pawn wearer, CompEquallyMilkable eq, float drained)
    {
        eq.portablePumpStimUntilTick = Find.TickManager.TicksGame + GenTicks.TickRareInterval + 30;
        var lact = wearer.LactatingHediffWithComps();
        if (lact == null) return;
        var lactComp = lact.TryGetComp<HediffComp_EqualMilkingLactating>();
        // 饥饿停产不抬 S；抽奶强于空吸
        if (PawnUtility.BodyResourceGrowthSpeed(wearer) > 0f)
            lactComp?.NotifySuckStimulus(drained > 0f ? 0.06f : 0.03f);

        if (drained > 0f && drainedKeys.Count > 0)
        {
            lact.OnGatheredLetdownByKeys(drainedKeys, Props.letdownMult);
            lactComp?.SyncChargeFromPool(triggerGathered: false);
            return;
        }

        var entries = wearer.GetBreastPoolEntries();
        if (entries == null || entries.Count == 0) return;
        var keys = new List<string>(entries.Count);
        for (int i = 0; i < entries.Count; i++)
            keys.Add(entries[i].Key);
        lact.OnGatheredLetdownByKeys(keys, Props.letdownMult * 0.55f);
        lactComp?.SyncChargeFromPool(triggerGathered: false);
    }

    void TryEmitOneUnit(Pawn wearer, string sideKey)
    {
        ThingDef milkDef = wearer.MilkDef();
        if (milkDef == null) return;

        Thing thing = ThingMaker.MakeThing(milkDef);
        thing.stackCount = 1;
        StampProducer(wearer, thing, sideKey);

        if (PortablePumpBedDrainHelper.TryRouteFromBed(wearer, thing))
            return;

        if (wearer.inventory?.innerContainer != null
            && wearer.inventory.innerContainer.TryAdd(thing, canMergeWithExistingStacks: true))
            return;

        if (wearer.Map != null)
            GenPlace.TryPlaceThing(thing, wearer.Position, wearer.Map, ThingPlaceMode.Near);
        else
            thing.Destroy();
    }

    void AccumulateSideQuality(string sideKey, float sample)
    {
        if (sample < 0f) return;
        if (!qualityBySide.TryGetValue(sideKey, out float prev) || prev < 0f)
            qualityBySide[sideKey] = sample;
        else
            qualityBySide[sideKey] = Mathf.Min(prev, sample);
    }

    void StampProducer(Pawn pawn, Thing thing, string sideKey)
    {
        if (thing.TryGetComp<CompShowProducer>() is not CompShowProducer show) return;
        if (pawn.RaceProps.Humanlike)
        {
            show.producer = pawn;
            show.producerKind = pawn.kindDef;
        }
        if (qualityBySide.TryGetValue(sideKey, out float q) && q >= 0f)
            show.milkQuality = q;
        if (colostrumBySide.TryGetValue(sideKey, out bool colo) && colo)
            LactationPhysiologyHelper.ApplyColostrumStamp(show, pawn.CompEquallyMilkable(), force: true);
    }

    float TotalStored()
    {
        float t = 0f;
        foreach (var kv in storedBySide)
            t += kv.Value;
        return t;
    }

    public override string CompInspectStringExtra()
    {
        string state = autoPump ? "EM.PortablePumpOn".Translate() : "EM.PortablePumpOff".Translate();
        string stored = "EM.PortablePumpStored".Translate(TotalStored().ToString("F2"));
        string s = state + "\n" + stored;
        string perSide = FormatStoredBySide();
        if (!perSide.NullOrEmpty())
            s += "\n" + "EM.PortablePumpStoredBySide".Translate(perSide);
        if (parent is Apparel ap && ap.Wearer != null)
        {
            if (IsLockedPumpDef() && RjwBondageHelper.IsLockedPumpSealed(ap.Wearer))
                s += "\n" + "EM.PortablePumpLockedOffSeal".Translate();
            else if (!autoPump)
                s += "\n" + "EM.PortablePumpOffConsequence".Translate();
            else if (ap.Wearer.CompEquallyMilkable() is CompEquallyMilkable eq
                && eq.Fullness < Props.minFullness)
                s += "\n" + "EM.PortablePumpEmptySuck".Translate();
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
        if (left > 1e-4f) sb.Append("EM.PortablePumpSideL".Translate(left.ToString("F2")));
        if (right > 1e-4f)
        {
            if (sb.Length > 0) sb.Append(" · ");
            sb.Append("EM.PortablePumpSideR".Translate(right.ToString("F2")));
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
        => parent?.def != null
            && EMDefOf.EM_LockedPortableBreastPump != null
            && parent.def == EMDefOf.EM_LockedPortableBreastPump;

    static Texture2D _gizmoIcon;
    static Texture2D GizmoIcon =>
        _gizmoIcon ??= ContentFinder<Texture2D>.Get("Things/Item/Apparel/PortableBreastPump", reportFailure: false)
            ?? BaseContent.BadTex;

    Command_Toggle MakeToggleGizmo()
    {
        Pawn wearer = (parent as Apparel)?.Wearer;
        bool locked = IsLockedPumpDef();
        var g = new Command_Toggle
        {
            defaultLabel = autoPump ? "EM.PortablePumpOn".Translate() : "EM.PortablePumpOff".Translate(),
            defaultDesc = locked
                ? "EM.PortablePumpLockedToggleDesc".Translate()
                : "EM.PortablePumpToggleDesc".Translate(),
            icon = GizmoIcon,
            isActive = () => autoPump,
            toggleAction = () =>
            {
                if (!TryAuthorizeToggle(wearer, out string fail))
                {
                    if (!fail.NullOrEmpty())
                        Messages.Message(fail.Translate(), wearer, MessageTypeDefOf.RejectInput, false);
                    return;
                }
                autoPump = !autoPump;
                if (!autoPump && wearer != null)
                {
                    ClearPumpStim(wearer);
                    LactationPhysiologyHelper.ClearSessionDrain(wearer.CompEquallyMilkable());
                }
            }
        };
        if (wearer != null && !TryAuthorizeToggle(wearer, out string reasonKey))
            g.Disable(reasonKey.NullOrEmpty() ? "EM.PortablePumpToggleDenied".Translate() : reasonKey.Translate());
        return g;
    }

    /// <summary>无锁自管；带锁仅当前选中或穿戴者本人且过 <see cref="BreastAccessKind.TogglePump"/>（不扫全图）。</summary>
    bool TryAuthorizeToggle(Pawn wearer, out string failKey)
    {
        failKey = null;
        if (!IsLockedPumpDef())
            return true;
        if (wearer == null)
        {
            failKey = "EM.PortablePumpToggleDenied";
            return false;
        }
        if (Find.Selector?.SelectedPawns != null)
        {
            for (int i = 0; i < Find.Selector.SelectedPawns.Count; i++)
            {
                Pawn p = Find.Selector.SelectedPawns[i];
                if (BreastAccess.Can(BreastAccessKind.TogglePump, p, wearer, out failKey))
                    return true;
            }
        }
        if (BreastAccess.Can(BreastAccessKind.TogglePump, wearer, wearer, out failKey))
            return true;
        if (failKey.NullOrEmpty())
            failKey = "EM.PortablePumpNeedKeyOperator";
        return false;
    }
}

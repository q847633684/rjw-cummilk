using System.Collections.Generic;
using Cumpilation;
using Cumpilation.Gathering;
using MilkCum.Core;
using MilkCum.Milk.HarmonyPatches;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;

/// <summary>便携生殖器泵公共属性（吸精 / 吸阴）。见 记忆库/逻辑.md §12.17。</summary>
public abstract class CompProperties_PortableGenitalPumpBase : CompProperties
{
    /// <summary>每游戏时基准抽速（再×产能缩放；默认 3 ≈ 约 8 时/瓶 @25）。</summary>
    public float fluidPerHour = 3f;

    /// <summary>可用 FluidAmount 低于此值空吸。</summary>
    public float minFluid = 1f;

    /// <summary>常规模式触发一次真实高潮所需游戏时（默认 1.0 时）。</summary>
    public float normalOrgasmIntervalHours = 1.0f;

    /// <summary>带锁强榨模式触发一次真实高潮所需游戏时（默认 0.5 时）。</summary>
    public float forcedOrgasmIntervalHours = 0.5f;

    /// <summary>常规模式自动暂停的 Cumpilation_Drained 严重度阈值（默认 0.55）。</summary>
    public float normalMaxDrainedSeverity = 0.55f;

    /// <summary>单次泵触发高潮采集的流体软上限（默认 60 = 3 份，防极多体液基因爆炸）。</summary>
    public float maxFluidPerOrgasm = 60f;
}

/// <summary>
/// 便携生殖器泵基类（贴肤 BeltsOnSkinBondage，与贞操带/笼互斥）。
/// 无锁：自管开关；带锁：仅 Holokey 改开关与强榨模式，关=封对应器官，开=刺激并触发真实 RJW 高潮采集装瓶。
/// </summary>
public abstract class Comp_PortableGenitalPumpBase : ThingComp
{
    protected CompProperties_PortableGenitalPumpBase BaseProps => (CompProperties_PortableGenitalPumpBase)props;

    bool autoPump = true;
    bool forcedMode;
    float storedFluid;
    float stimProgress;
    int lastWearerId = -1;

    public bool AutoPump => autoPump;
    public bool IsLockedPump => Comp_LockableApparel.IsLockedApparel(parent as Apparel);
    public bool ForcedMode => forcedMode && IsLockedPump;

    float EffectiveFluidPerHour =>
        parent.TryGetComp<Comp_LockableApparel>()?.GetEffectiveFluidPerHour(BaseProps.fluidPerHour) ?? BaseProps.fluidPerHour;

    internal void SetAutoPump(bool on)
    {
        if (autoPump == on) return;
        autoPump = on;
    }

    internal void SetForcedMode(bool on)
    {
        forcedMode = on && IsLockedPump;
    }

    protected abstract string AutoScribeKey { get; }
    protected abstract string StoredScribeKey { get; }
    protected abstract string KeyPrefix { get; }
    protected abstract Texture2D GizmoIcon { get; }

    /// <summary>采样穿戴者目标器官可收集流体产能（只读）。</summary>
    protected abstract float SampleFluid(Pawn wearer, out SexFluidDef fluid);

    /// <summary>穿戴中的便携生殖器泵（吸精或吸阴，无锁或带锁）。</summary>
    public static Apparel GetWornGenitalPump(Pawn p, bool lockedOnly = false)
    {
        if (p?.apparel?.WornApparel == null) return null;
        for (int i = 0; i < p.apparel.WornApparel.Count; i++)
        {
            Apparel a = p.apparel.WornApparel[i];
            Comp_PortableGenitalPumpBase comp = GetCompOn(a, p);
            if (comp == null) continue;
            if (lockedOnly && !comp.IsLockedPump) continue;
            if (MilkCum.Milk.Helpers.NanoBodysuitUtility.IsNanoSuit(a)) continue;
            return a;
        }
        for (int i = 0; i < p.apparel.WornApparel.Count; i++)
        {
            Apparel a = p.apparel.WornApparel[i];
            if (!MilkCum.Milk.Helpers.NanoBodysuitUtility.IsNanoSuit(a)) continue;
            if (!MilkCum.Milk.Helpers.NanoBodysuitUtility.NanoPumpShouldRun(a, breast: false)) continue;
            Comp_PortableGenitalPumpBase comp = GetCompOn(a, p);
            if (comp == null) continue;
            if (lockedOnly && !comp.IsLockedPump) continue;
            return a;
        }
        return null;
    }

    /// <summary>同一件衣服上若同时有吸阴/吸精组件，按器官挑选。</summary>
    public static Comp_PortableGenitalPumpBase GetCompOn(Apparel apparel, Pawn pawn)
    {
        if (apparel == null) return null;
        Comp_PortableVaginaPump vag = apparel.TryGetComp<Comp_PortableVaginaPump>();
        Comp_PortableCumPump cum = apparel.TryGetComp<Comp_PortableCumPump>();
        if (vag != null && cum != null)
        {
            if (HasVagina(pawn)) return vag;
            if (HasPenis(pawn)) return cum;
            return vag;
        }
        return apparel.TryGetComp<Comp_PortableGenitalPumpBase>();
    }

    static bool HasPenis(Pawn pawn)
    {
        if (pawn == null) return false;
        try { return Genital_Helper.has_penis_fertile(pawn) || Genital_Helper.has_penis_infertile(pawn); }
        catch { return false; }
    }

    static bool HasVagina(Pawn pawn)
    {
        if (pawn == null) return false;
        try { return Genital_Helper.has_vagina(pawn); }
        catch { return false; }
    }

    static void ForEachGenitalPump(Apparel apparel, System.Action<Comp_PortableGenitalPumpBase> fn)
    {
        if (apparel == null || fn == null) return;
        Comp_PortableVaginaPump vag = apparel.TryGetComp<Comp_PortableVaginaPump>();
        Comp_PortableCumPump cum = apparel.TryGetComp<Comp_PortableCumPump>();
        if (vag != null) fn(vag);
        if (cum != null) fn(cum);
        if (vag == null && cum == null)
        {
            Comp_PortableGenitalPumpBase only = apparel.TryGetComp<Comp_PortableGenitalPumpBase>();
            if (only != null) fn(only);
        }
    }

    /// <summary>接触前须能关泵。无锁任何人可关；带锁开着须 Holokey。</summary>
    public static bool CanActorStopGenitalPumpForAccess(Pawn wearer, Pawn actor)
    {
        Apparel pump = GetWornGenitalPump(wearer);
        if (pump == null) return true;
        bool anyOn = false;
        bool lockedOn = false;
        ForEachGenitalPump(pump, comp =>
        {
            if (comp == null || !comp.autoPump) return;
            anyOn = true;
            if (comp.IsLockedPump) lockedOn = true;
        });
        if (!anyOn) return true;
        if (!lockedOn) return true;
        return actor != null && RjwBondageHelper.HasMatchingHolokey(actor, pump);
    }

    /// <summary>临时关泵。wasOn=关前是否开着，结束访问后应 TryResumeGenitalPumpAfterAccess。</summary>
    public static bool TryStopGenitalPumpForAccess(Pawn wearer, Pawn actor, out bool wasOn)
    {
        wasOn = false;
        if (!CanActorStopGenitalPumpForAccess(wearer, actor)) return false;
        Apparel pump = GetWornGenitalPump(wearer);
        if (pump == null) return true;
        bool anyOn = false;
        ForEachGenitalPump(pump, comp =>
        {
            if (comp == null || !comp.autoPump) return;
            anyOn = true;
            comp.autoPump = false;
        });
        if (!anyOn) return true;
        wasOn = true;
        return true;
    }

    /// <summary>访问结束：仅当本次为让路而关、且仍穿着同一泵时恢复开启。</summary>
    public static void TryResumeGenitalPumpAfterAccess(Pawn wearer, bool wasOn)
    {
        if (!wasOn || wearer == null) return;
        Apparel pump = GetWornGenitalPump(wearer);
        if (pump != null && MilkCum.Milk.Helpers.NanoBodysuitUtility.IsNanoSuit(pump)
            && !MilkCum.Milk.Helpers.NanoBodysuitUtility.NanoPumpShouldRun(pump, breast: false))
            return;
        ForEachGenitalPump(pump, comp =>
        {
            if (comp != null && !comp.autoPump)
                comp.autoPump = true;
        });
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref autoPump, AutoScribeKey, true);
        Scribe_Values.Look(ref forcedMode, $"{KeyPrefix}ForcedMode", false);
        Scribe_Values.Look(ref storedFluid, StoredScribeKey, 0f);
        Scribe_Values.Look(ref stimProgress, $"{KeyPrefix}StimProgress", 0f);
        Scribe_Values.Look(ref lastWearerId, $"{KeyPrefix}LastWearerId", -1);
    }

    /// <summary>换人穿戴时重置刺激进度，避免继承前一位穿戴者进度。</summary>
    void SyncWearer(Pawn wearer)
    {
        if (wearer == null) return;
        if (wearer.thingIDNumber == lastWearerId) return;
        lastWearerId = wearer.thingIDNumber;
        stimProgress = 0f;
    }

    /// <summary>疲劳暂停钩子（子类如吸精泵在常规模式下检查 Cumpilation_Drained ≥ 阈值）。</summary>
    protected virtual bool ShouldPauseForFatigue(Pawn wearer, bool forcedActive) => false;

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (parent is not Apparel apparel) return;
        if (!MilkCum.Milk.Helpers.NanoBodysuitUtility.NanoPumpShouldRun(apparel, breast: false)) return;
        Pawn wearer = apparel.Wearer;
        if (wearer == null || wearer.Dead || wearer.Downed || !wearer.Spawned) return;

        if (!IsLockedPump && forcedMode)
            forcedMode = false;

        SyncWearer(wearer);

        if (!autoPump)
            return;

        if (RjwBondageHelper.IsOtherGenitalChastityBlocking(wearer))
            return;

        float hours = GenTicks.TickRareInterval / (float)GenDate.TicksPerHour;
        float health = Mathf.Clamp(wearer.HealthScale, 0.25f, 1f);
        float bedVacuumMult = MilkCum.Milk.Buildings.Building_LatexBed.GetVacuumPumpRateMultiplier(wearer);
        float want = Mathf.Max(0f, EffectiveFluidPerHour) * hours * health * bedVacuumMult;

        if (want > 0f)
            OnPumpRareTick(wearer, hours, health, want);

        float capacity = SampleFluid(wearer, out SexFluidDef fluid) * LatexAssimilationSystem.GetGenitalYieldMultiplier(wearer);
        if (fluid == null || capacity < BaseProps.minFluid)
            return;

        bool forcedActive = ForcedMode;
        if (ShouldPauseForFatigue(wearer, forcedActive))
            return;

        float intervalHours = Mathf.Max(0.1f, forcedActive ? BaseProps.forcedOrgasmIntervalHours : BaseProps.normalOrgasmIntervalHours);
        stimProgress += (hours * health * bedVacuumMult) / intervalHours;

        while (stimProgress >= 1f)
        {
            stimProgress -= 1f;
            float orgasmFluid = Mathf.Min(
                Mathf.Max(0f, BaseProps.maxFluidPerOrgasm),
                SampleFluid(wearer, out SexFluidDef orgasmFluidDef) * LatexAssimilationSystem.GetGenitalYieldMultiplier(wearer));

            TriggerPumpOrgasm(wearer, forcedActive);

            if (orgasmFluidDef != null && orgasmFluid > 0f)
                AccumulateAndEmit(wearer, orgasmFluidDef, orgasmFluid);

            if (ShouldPauseForFatigue(wearer, forcedActive))
            {
                stimProgress = 0f;
                break;
            }
        }
    }

    [System.ThreadStatic]
    internal static bool IsPumpOrgasmForced;

    static void TriggerPumpOrgasm(Pawn wearer, bool forcedActive)
    {
        if (wearer == null) return;
        var props = new SexProps(wearer, wearer)
        {
            orgasms = 1,
            isCoreLovin = false,
            isRape = false
        };
        Patch_SatisfyPersonal_FillFluidGatherers.SuppressFillFluidGatherers = true;
        IsPumpOrgasmForced = forcedActive;
        try
        {
            SexUtility.SatisfyPersonal(props, 0.4f);
        }
        finally
        {
            IsPumpOrgasmForced = false;
            Patch_SatisfyPersonal_FillFluidGatherers.SuppressFillFluidGatherers = false;
        }

        if (forcedActive)
        {
            if (wearer.needs?.rest != null)
                wearer.needs.rest.CurLevel = Mathf.Max(0f, wearer.needs.rest.CurLevel - 0.015f);
            if (wearer.needs?.food != null)
                wearer.needs.food.CurLevel = Mathf.Max(0f, wearer.needs.food.CurLevel - 0.01f);
        }
    }

    /// <summary>泵开着且未被其它贞操挡时，每 Rare 一次；吸阴泵用来抽 Cumflation。</summary>
    protected virtual void OnPumpRareTick(Pawn wearer, float hours, float health, float pumpWant) { }

    protected void AccumulateAndEmit(Pawn wearer, SexFluidDef fluid, ref float buffer, float gained, Pawn cumProducerStamp = null)
    {
        buffer += gained;
        TryEmitBufferedFluid(wearer, fluid, ref buffer, cumProducerStamp);
    }

    protected void TryEmitBufferedFluid(Pawn wearer, SexFluidDef fluid, ref float buffer, Pawn cumProducerStamp = null)
    {
        if (fluid == null || !GatheringUtility.TryGetItemStep(fluid, out float fluidPerItem, out ThingDef itemDef))
            return;
        while (buffer >= fluidPerItem - 1e-4f)
        {
            buffer -= fluidPerItem;
            if (buffer < 0f) buffer = 0f;
            EmitOne(wearer, itemDef, cumProducerStamp);
        }
    }

    void AccumulateAndEmit(Pawn wearer, SexFluidDef fluid, float gained)
        => AccumulateAndEmit(wearer, fluid, ref storedFluid, gained);

    void EmitOne(Pawn wearer, ThingDef itemDef, Pawn cumProducerStamp = null)
    {
        if (itemDef == null) return;
        Pawn stampProducer = cumProducerStamp ?? wearer;
        bool setHook = cumProducerStamp != null;
        if (setHook)
            CumpilationIntegration.CumProducerForNextSpawn = stampProducer;
        Thing thing;
        try
        {
            thing = ThingMaker.MakeThing(itemDef);
        }
        finally
        {
            if (setHook)
                CumpilationIntegration.CumProducerForNextSpawn = null;
        }
        thing.stackCount = 1;
        var show = thing.TryGetComp<CompShowProducer>();
        if (show != null && stampProducer != null)
        {
            show.producer = stampProducer;
            show.producerKind = stampProducer.kindDef;
        }
        var donor = thing.TryGetComp<Comp_DonorSemen>();
        if (donor != null && stampProducer != null)
        {
            donor.donor = stampProducer;
            donor.donorKind = stampProducer.kindDef;
            donor.vitality = GenitalStateSync.ComputeSpermVitality(stampProducer);
            donor.filledAtTick = Find.TickManager?.TicksGame ?? -1;
        }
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

    public override string CompInspectStringExtra()
    {
        string state = autoPump ? $"{KeyPrefix}On".Translate() : $"{KeyPrefix}Off".Translate();
        string mode = ForcedMode
            ? "MilkCum.PortableGenitalPumpModeForced".Translate()
            : "MilkCum.PortableGenitalPumpModeNormal".Translate();
        string stored = $"{KeyPrefix}Stored".Translate(storedFluid.ToString("F1"));
        string s = state + "\n" + mode + "\n" + stored;
        if (parent is Apparel ap && ap.Wearer != null)
        {
            SyncWearer(ap.Wearer);
            float capacity = SampleFluid(ap.Wearer, out SexFluidDef f) * LatexAssimilationSystem.GetGenitalYieldMultiplier(ap.Wearer);
            s += "\n" + "MilkCum.PortableGenitalPumpStimProgress".Translate(Mathf.Clamp01(stimProgress).ToStringPercent());

            if (RjwBondageHelper.IsOtherGenitalChastityBlocking(ap.Wearer))
                s += "\n" + $"{KeyPrefix}BlockedByChastity".Translate();
            if (IsLockedPump && RjwBondageHelper.IsLockedGenitalPumpSealed(ap.Wearer))
                s += "\n" + $"{KeyPrefix}LockedOffSeal".Translate();
            else if (!autoPump)
                s += "\n" + $"{KeyPrefix}OffConsequence".Translate();
            else if (ShouldPauseForFatigue(ap.Wearer, ForcedMode))
                s += "\n" + "MilkCum.PortableGenitalPumpPausedDrained".Translate();
            else if (f == null || capacity < BaseProps.minFluid)
                s += "\n" + $"{KeyPrefix}EmptySuck".Translate();
        }
        return s;
    }

    public override IEnumerable<Gizmo> CompGetWornGizmosExtra()
    {
        foreach (Gizmo g in base.CompGetWornGizmosExtra())
            yield return g;
        Apparel apparel = parent as Apparel;
        Pawn wearer = apparel?.Wearer;
        if (MilkCum.Milk.Helpers.NanoBodysuitUtility.IsNanoSuit(parent))
        {
            if (IsLockedPump && apparel != null
                && MilkCum.Milk.Helpers.NanoBodysuitUtility.NanoPumpShouldRun(apparel, breast: false)
                && GetCompOn(apparel, wearer) == this)
                yield return MakeForcedModeGizmo();
            yield break;
        }
        yield return MakeToggleGizmo();
        if (IsLockedPump)
            yield return MakeForcedModeGizmo();
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo g in base.CompGetGizmosExtra())
            yield return g;
        if (parent is Apparel { Wearer: null } && !IsLockedPump)
            yield return MakeToggleGizmo();
    }

    Command_Toggle MakeToggleGizmo()
    {
        Pawn wearer = (parent as Apparel)?.Wearer;
        bool locked = IsLockedPump;
        var g = new Command_Toggle
        {
            defaultLabel = autoPump ? $"{KeyPrefix}On".Translate() : $"{KeyPrefix}Off".Translate(),
            defaultDesc = locked
                ? $"{KeyPrefix}LockedToggleDesc".Translate()
                : $"{KeyPrefix}ToggleDesc".Translate(),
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
            }
        };
        if (wearer != null && !TryAuthorizeToggle(wearer, out string reasonKey))
            g.Disable(reasonKey.NullOrEmpty() ? $"{KeyPrefix}ToggleDenied".Translate() : reasonKey.Translate());
        return g;
    }

    Command_Toggle MakeForcedModeGizmo()
    {
        Pawn wearer = (parent as Apparel)?.Wearer;
        var g = new Command_Toggle
        {
            defaultLabel = ForcedMode
                ? "MilkCum.PortableGenitalPumpForcedOn".Translate()
                : "MilkCum.PortableGenitalPumpForcedOff".Translate(),
            defaultDesc = "MilkCum.PortableGenitalPumpForcedDesc".Translate(),
            icon = GizmoIcon,
            isActive = () => ForcedMode,
            toggleAction = () =>
            {
                if (!TryAuthorizeToggle(wearer, out string fail))
                {
                    if (!fail.NullOrEmpty())
                        Messages.Message(fail.Translate(), wearer, MessageTypeDefOf.RejectInput, false);
                    return;
                }
                bool next = !ForcedMode;
                ForEachGenitalPump(parent as Apparel, c => c.SetForcedMode(next));
            }
        };
        if (wearer != null && !TryAuthorizeToggle(wearer, out string reasonKey))
            g.Disable(reasonKey.NullOrEmpty() ? $"{KeyPrefix}ToggleDenied".Translate() : reasonKey.Translate());
        return g;
    }

    /// <summary>无锁自管；带锁仅当前选中或穿戴者本人且过 <see cref="GenitalAccessKind.TogglePump"/>。</summary>
    bool TryAuthorizeToggle(Pawn wearer, out string failKey)
    {
        failKey = null;
        if (!IsLockedPump)
            return true;
        if (wearer == null)
        {
            failKey = $"{KeyPrefix}ToggleDenied";
            return false;
        }
        if (Find.Selector?.SelectedPawns != null)
        {
            for (int i = 0; i < Find.Selector.SelectedPawns.Count; i++)
            {
                Pawn p = Find.Selector.SelectedPawns[i];
                if (GenitalAccess.Can(GenitalAccessKind.TogglePump, p, wearer, out failKey))
                    return true;
            }
        }
        if (GenitalAccess.Can(GenitalAccessKind.TogglePump, wearer, wearer, out failKey))
            return true;
        if (failKey.NullOrEmpty())
            failKey = $"{KeyPrefix}NeedKeyOperator";
        return false;
    }
}

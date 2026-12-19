using System.Collections.Generic;
using Cumpilation.Gathering;
using HarmonyLib;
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

    /// <summary>可用 FluidAmount 或库存低于此值空吸。</summary>
    public float minFluid = 1f;

    /// <summary>库存上限 = 器官 FluidAmount × 此倍率（默认 1.0 ≈ 满存 1 次完整射精/湿润量）。</summary>
    public float reservoirMultiplier = 1f;

    /// <summary>自然补满整个库存所需游戏日数（默认 1.0 日）。</summary>
    public float rechargeDays = 1f;
}

/// <summary>
/// 便携生殖器泵基类（贴肤 BeltsOnSkinBondage，与贞操带/笼互斥）。
/// 无锁：自管开关；带锁：仅 Holokey 改开关，关=封对应器官，开=从自然补满的器官库存中抽取装瓶。
/// </summary>
public abstract class Comp_PortableGenitalPumpBase : ThingComp
{
    protected CompProperties_PortableGenitalPumpBase BaseProps => (CompProperties_PortableGenitalPumpBase)props;

    bool autoPump = true;
    float storedFluid;
    float reservoir = -1f;
    int lastReservoirTick = -1;
    int lastWearerId = -1;

    public bool AutoPump => autoPump;
    public bool IsLockedPump => Comp_LockableApparel.IsLockedApparel(parent as Apparel);

    float EffectiveFluidPerHour =>
        parent.TryGetComp<Comp_LockableApparel>()?.GetEffectiveFluidPerHour(BaseProps.fluidPerHour) ?? BaseProps.fluidPerHour;

    internal void SetAutoPump(bool on)
    {
        if (autoPump == on) return;
        autoPump = on;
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
        Scribe_Values.Look(ref storedFluid, StoredScribeKey, 0f);
        Scribe_Values.Look(ref reservoir, $"{KeyPrefix}Reservoir", -1f);
        Scribe_Values.Look(ref lastReservoirTick, $"{KeyPrefix}ReservoirTick", -1);
        Scribe_Values.Look(ref lastWearerId, $"{KeyPrefix}LastWearerId", -1);
    }

    /// <summary>换人穿戴时重置库存，避免继承前一位穿戴者的空仓。</summary>
    void SyncWearer(Pawn wearer)
    {
        if (wearer == null) return;
        if (wearer.thingIDNumber == lastWearerId) return;
        lastWearerId = wearer.thingIDNumber;
        reservoir = -1f;
        lastReservoirTick = -1;
    }

    /// <summary>按时间自然补充库存（泵关闭时也恢复）；首次采样默认满仓。</summary>
    void RechargeReservoir(float capacity)
    {
        int now = Find.TickManager?.TicksGame ?? 0;
        float max = Mathf.Max(0f, capacity * Mathf.Max(0.1f, BaseProps.reservoirMultiplier));
        if (max <= 0f)
        {
            reservoir = 0f;
            lastReservoirTick = now;
            return;
        }
        if (reservoir < 0f || lastReservoirTick < 0)
        {
            reservoir = max;
            lastReservoirTick = now;
            return;
        }
        int dt = now - lastReservoirTick;
        if (dt > 0)
        {
            float days = dt / (float)GenDate.TicksPerDay;
            float recharge = max * (days / Mathf.Max(0.1f, BaseProps.rechargeDays));
            reservoir = Mathf.Min(max, reservoir + recharge);
        }
        else if (reservoir > max)
        {
            reservoir = max;
        }
        lastReservoirTick = now;
    }

    /// <summary>高潮时射出/排出，消耗当前库存。</summary>
    internal void NotifyOrgasm(int orgasms)
    {
        if (orgasms <= 0) return;
        reservoir = 0f;
        lastReservoirTick = Find.TickManager?.TicksGame ?? lastReservoirTick;
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (parent is not Apparel apparel) return;
        if (!MilkCum.Milk.Helpers.NanoBodysuitUtility.NanoPumpShouldRun(apparel, breast: false)) return;
        Pawn wearer = apparel.Wearer;
        if (wearer == null || wearer.Dead || wearer.Downed || !wearer.Spawned) return;

        SyncWearer(wearer);
        float capacity = SampleFluid(wearer, out SexFluidDef fluid) * LatexAssimilationSystem.GetGenitalYieldMultiplier(wearer);
        RechargeReservoir(capacity);

        if (!autoPump)
            return;

        if (RjwBondageHelper.IsOtherGenitalChastityBlocking(wearer))
            return;

        float hours = GenTicks.TickRareInterval / (float)GenDate.TicksPerHour;
        float health = Mathf.Clamp(wearer.HealthScale, 0.25f, 1f);
        float scale = Mathf.Clamp(capacity / 25f, 0.35f, 2.5f);
        float want = Mathf.Max(0f, EffectiveFluidPerHour) * hours * health * scale;

        if (fluid != null && capacity >= BaseProps.minFluid && reservoir >= BaseProps.minFluid)
        {
            float take = Mathf.Min(reservoir, want);
            if (take > 0f)
            {
                reservoir = Mathf.Max(0f, reservoir - take);
                OnPumpingTick(wearer, hours, health);
                AccumulateAndEmit(wearer, fluid, take);
            }
        }

        if (want > 0f)
            OnPumpRareTick(wearer, hours, health, want);
    }

    /// <summary>本轮确实在抽（已过空吸门槛）时调用；子类可做额外副作用（如 Oscillation 涨精释放）。默认无。</summary>
    protected virtual void OnPumpingTick(Pawn wearer, float hours, float health) { }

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
            donor.vitality = Mathf.Clamp(stampProducer.health?.summaryHealth?.SummaryHealthPercent ?? 0.85f, 0.45f, 1f);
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
        string stored = $"{KeyPrefix}Stored".Translate(storedFluid.ToString("F1"));
        string s = state + "\n" + stored;
        if (parent is Apparel ap && ap.Wearer != null)
        {
            SyncWearer(ap.Wearer);
            float capacity = SampleFluid(ap.Wearer, out SexFluidDef f) * LatexAssimilationSystem.GetGenitalYieldMultiplier(ap.Wearer);
            float max = Mathf.Max(0f, capacity * Mathf.Max(0.1f, BaseProps.reservoirMultiplier));
            float cur = reservoir < 0f ? max : Mathf.Min(reservoir, max);
            if (max > 0f)
                s += "\n" + "MilkCum.PortableGenitalPumpReservoir".Translate(cur.ToString("F1"), max.ToString("F1"));

            if (RjwBondageHelper.IsOtherGenitalChastityBlocking(ap.Wearer))
                s += "\n" + $"{KeyPrefix}BlockedByChastity".Translate();
            if (IsLockedPump && RjwBondageHelper.IsLockedGenitalPumpSealed(ap.Wearer))
                s += "\n" + $"{KeyPrefix}LockedOffSeal".Translate();
            else if (!autoPump)
                s += "\n" + $"{KeyPrefix}OffConsequence".Translate();
            else if (f == null || capacity < BaseProps.minFluid || cur < BaseProps.minFluid)
                s += "\n" + $"{KeyPrefix}EmptySuck".Translate();
        }
        return s;
    }

    public override IEnumerable<Gizmo> CompGetWornGizmosExtra()
    {
        foreach (Gizmo g in base.CompGetWornGizmosExtra())
            yield return g;
        if (MilkCum.Milk.Helpers.NanoBodysuitUtility.IsNanoSuit(parent)) yield break;
        yield return MakeToggleGizmo();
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

/// <summary>高潮时清空穿戴中便携生殖器泵的库存（防止泵与高潮重复产液）。</summary>
[HarmonyPatch(typeof(SexUtility), nameof(SexUtility.SatisfyPersonal))]
public static class Patch_SexUtility_SatisfyPersonal_DrainGenitalPumpReservoir
{
    public static void Postfix(SexProps props)
    {
        if (props?.pawn == null || props.orgasms <= 0) return;
        Apparel pump = Comp_PortableGenitalPumpBase.GetWornGenitalPump(props.pawn);
        if (pump == null) return;
        pump.TryGetComp<Comp_PortableVaginaPump>()?.NotifyOrgasm(props.orgasms);
        pump.TryGetComp<Comp_PortableCumPump>()?.NotifyOrgasm(props.orgasms);
        if (pump.TryGetComp<Comp_PortableVaginaPump>() == null
            && pump.TryGetComp<Comp_PortableCumPump>() == null)
            pump.TryGetComp<Comp_PortableGenitalPumpBase>()?.NotifyOrgasm(props.orgasms);
    }
}

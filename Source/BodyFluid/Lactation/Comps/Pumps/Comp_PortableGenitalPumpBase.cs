using System.Collections.Generic;
using Cumpilation;
using Cumpilation.Gathering;
using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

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
    PumpIntensityTier intensity = PumpIntensityTier.Basic;
    float stimProgress;
    int lastWearerId = -1;

    public bool AutoPump => autoPump;
    public bool IsLockedPump => Comp_LockableApparel.IsLockedApparel(parent as Apparel);
    public PumpIntensityTier Intensity => intensity;
    public bool ForcedMode => PumpIntensityMath.IsStrongTier(intensity);

    public float EffectiveFluidPerHour =>
        parent.TryGetComp<Comp_LockableApparel>()?.GetEffectiveFluidPerHour(BaseProps.fluidPerHour) ?? BaseProps.fluidPerHour;
    public float EffectiveOrgasmIntervalHours =>
        PumpIntensityMath.GenitalOrgasmIntervalHours(intensity, BaseProps.normalOrgasmIntervalHours, BaseProps.forcedOrgasmIntervalHours);

    internal void SetAutoPump(bool on) => SetAutoPump(on, byKeyholder: true);

    internal void SetAutoPump(bool on, bool byKeyholder)
    {
        if (IsLockedPump && !byKeyholder) return;
        if (autoPump == on) return;
        autoPump = on;
        if (on && parent is Apparel apOn && apOn.Wearer != null)
            RJWSexPartExtensions.DiscoverGenitals(apOn.Wearer);
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged((parent as Apparel)?.Wearer);
    }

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

    /// <summary>14.2 统一停机回待机（关泵且退出强榨，不破坏独立字段）。</summary>
    internal void ResetToStandby()
    {
        bool changed = autoPump || intensity != PumpIntensityTier.Basic;
        autoPump = false;
        intensity = PumpIntensityTier.Basic;
        if (changed)
            BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged((parent as Apparel)?.Wearer);
    }

    protected abstract string AutoScribeKey { get; }
    protected abstract string KeyPrefix { get; }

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
            if (BodyFluid.Latex.NanoBodysuitUtility.IsNanoSuit(a)) continue;
            return a;
        }
        for (int i = 0; i < p.apparel.WornApparel.Count; i++)
        {
            Apparel a = p.apparel.WornApparel[i];
            if (!BodyFluid.Latex.NanoBodysuitUtility.IsNanoSuit(a)) continue;
            if (!BodyFluid.Latex.NanoBodysuitUtility.NanoPumpShouldRun(a, breast: false)) continue;
            Comp_PortableGenitalPumpBase comp = GetCompOn(a, p);
            if (comp == null) continue;
            if (lockedOnly && !comp.IsLockedPump) continue;
            return a;
        }
        return null;
    }

    /// <summary>同一件衣服上若同时有吸阴/吸精组件，按器官挑选（兼容双性角色独立查询）。</summary>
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

    /// <summary>12.13 #2：按指定端口精准查找生殖器泵，双性角色同时有阴茎与阴道时不再被偏侧遮蔽。</summary>
    public static Comp_PortableGenitalPumpBase GetCompOnForPort(Apparel apparel, Pawn pawn, BodyFluid.Data.UnifiedBodyPort port)
    {
        if (apparel == null) return null;
        if (port.HasFlag(BodyFluid.Data.UnifiedBodyPort.Penis))
        {
            var cum = apparel.TryGetComp<Comp_PortableCumPump>();
            if (cum != null && HasPenis(pawn)) return cum;
        }
        if (port.HasFlag(BodyFluid.Data.UnifiedBodyPort.Vagina))
        {
            var vag = apparel.TryGetComp<Comp_PortableVaginaPump>();
            if (vag != null && HasVagina(pawn)) return vag;
        }
        return GetCompOn(apparel, pawn);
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
        return !AccessGate.IsGearLocked(pump) || AccessGate.HoldsLockedGearKey(actor, pump);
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
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged(wearer);
        return true;
    }

    /// <summary>访问结束：仅当本次为让路而关、且仍穿着同一泵时恢复开启。</summary>
    public static void TryResumeGenitalPumpAfterAccess(Pawn wearer, bool wasOn)
    {
        if (!wasOn || wearer == null) return;
        Apparel pump = GetWornGenitalPump(wearer);
        if (pump != null && BodyFluid.Latex.NanoBodysuitUtility.IsNanoSuit(pump)
            && !BodyFluid.Latex.NanoBodysuitUtility.NanoPumpShouldRun(pump, breast: false))
            return;
        bool resumed = false;
        ForEachGenitalPump(pump, comp =>
        {
            if (comp != null && !comp.autoPump)
            {
                comp.autoPump = true;
                resumed = true;
            }
        });
        if (resumed)
            BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged(wearer);
    }

    private List<PendingPumpFluid> pendingFluid = new List<PendingPumpFluid>();

    public class PendingPumpFluid : IExposable
    {
        public SexFluidDef fluid;
        public Pawn source;
        public float amount;
        public void ExposeData()
        {
            Scribe_Defs.Look(ref fluid, "fluid");
            Scribe_References.Look(ref source, "source");
            Scribe_Values.Look(ref amount, "amount", 0f);
        }
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref autoPump, AutoScribeKey, true);
        Scribe_Values.Look(ref intensity, $"{KeyPrefix}PumpTier", PumpIntensityTier.Basic);
        Scribe_Collections.Look(ref pendingFluid, "BodyFluid.PendingPumpFluid", LookMode.Deep);
        pendingFluid ??= new List<PendingPumpFluid>();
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
        if (!BodyFluid.Latex.NanoBodysuitUtility.NanoPumpShouldRun(apparel, breast: false)) return;
        Pawn wearer = apparel.Wearer;
        if (wearer == null || wearer.Dead || !wearer.Spawned) return;
        SyncWearer(wearer);
        if (!RetryPendingFluid(wearer)) return;
        if (PumpExternalConnectionUtility.IsConnectedBagBlocked(wearer, wearer, out _)) return;

        if (!autoPump)
            return;

        if (RjwBondageHelper.IsOtherGenitalChastityBlocking(wearer))
            return;

        float hours = GenTicks.TickRareInterval / (float)GenDate.TicksPerHour;
        float health = Mathf.Clamp(wearer.HealthScale, 0.25f, 1f);
        float bedVacuumMult = BodyFluid.Latex.Building_LatexBed.GetVacuumPumpRateMultiplier(wearer);
        float tierFlowMult = PumpIntensityMath.GenitalFlowMultiplier(intensity);
        float want = Mathf.Max(0f, EffectiveFluidPerHour) * hours * health * bedVacuumMult * tierFlowMult;

        // 高挂无菌袋时泵不存液：保持刺激/高潮与增益，跳过抽液/出瓶/漏地，液体留在对应器官
        bool highHangBlocked = CatheterUtility.IsFlowPathActive(wearer, out var hangPos)
            && hangPos == BagHangPosition.HighInfuse;

        if (!highHangBlocked && want > 0f)
            OnPumpRareTick(wearer, hours, health, want);

        float capacity = SampleFluid(wearer, out SexFluidDef fluid) * LatexAssimilationSystem.GetGenitalYieldMultiplier(wearer);
        if (fluid == null || capacity < BaseProps.minFluid)
            return;

        bool forcedActive = ForcedMode;
        if (ShouldPauseForFatigue(wearer, forcedActive))
            return;

        float intervalHours = PumpIntensityMath.GenitalOrgasmIntervalHours(intensity, BaseProps.normalOrgasmIntervalHours, BaseProps.forcedOrgasmIntervalHours);
        float rjwStimMult = BodyFluid.Data.RjwOrificeMath.ComputeGenitalPumpStimMult(
            RJWSexPartExtensions.GetRaceSexDrive(wearer),
            RJWSexPartExtensions.HasMultipleOrPrehensileGenital(wearer),
            RJWSexPartExtensions.GetNeedSexLevel(wearer));
        stimProgress += (hours * health * bedVacuumMult * rjwStimMult) / intervalHours;

        while (stimProgress >= 1f)
        {
            stimProgress -= 1f;
            float orgasmFluid = Mathf.Min(
                Mathf.Max(0f, BaseProps.maxFluidPerOrgasm),
                SampleFluid(wearer, out SexFluidDef orgasmFluidDef) * LatexAssimilationSystem.GetGenitalYieldMultiplier(wearer));

            if (!DeferOrgasmToVaginaPump(wearer))
                TriggerPumpOrgasm(wearer, forcedActive);

            if (!highHangBlocked && orgasmFluidDef != null && orgasmFluid > 0f)
                AccumulateAndEmit(wearer, orgasmFluidDef, orgasmFluid);

            if (ShouldPauseForFatigue(wearer, forcedActive))
            {
                stimProgress = 0f;
                break;
            }
        }
    }

    /// <summary>
    /// 扶她穿戴同时带吸阴/吸精组件的纳米衣时，两个组件都会 tick；高潮只由吸阴泵触发一次，吸精泵仍照常采集产出。
    /// </summary>
    bool DeferOrgasmToVaginaPump(Pawn wearer)
    {
        if (this is not Comp_PortableCumPump) return false;
        Comp_PortableVaginaPump vag = parent?.TryGetComp<Comp_PortableVaginaPump>();
        if (vag == null || !vag.AutoPump || !HasVagina(wearer)) return false;
        if (RjwBondageHelper.IsOtherGenitalChastityBlocking(wearer)) return false;
        if (vag.ShouldPauseForFatigue(wearer, vag.ForcedMode)) return false;
        float cap = vag.SampleFluid(wearer, out SexFluidDef f) * LatexAssimilationSystem.GetGenitalYieldMultiplier(wearer);
        return f != null && cap >= vag.BaseProps.minFluid;
    }

    [System.ThreadStatic]
    internal static bool IsPumpOrgasmForced;

    static void TriggerPumpOrgasm(Pawn wearer, bool forcedActive)
    {
        if (wearer == null) return;
        var props = RJWSexAndFertility.MakeSelfMasturbationProps(wearer);
        if (props.dictionaryKey == null) return;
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
                wearer.needs.food.CurLevel = Mathf.Max(0f, wearer.needs.food.CurLevel - 0.01f * BodyFluid.Compat.RjwGenesCompat.HungerCostFactor(wearer));
            if (wearer.IsPrisonerOfColony || wearer.IsSlaveOfColony || RjwBondageHelper.IsOtherGenitalChastityBlocking(wearer))
            {
                TraitDef maso = DefDatabase<TraitDef>.GetNamedSilentFail("Masochist");
                bool resists = (maso == null || wearer.story?.traits?.HasTrait(maso) != true)
                    && !Cumpilation.Common.FluidUtility.LikesCumflation(wearer)
                    && !RJWSexPartExtensions.IsDemonPawn(wearer);
                if (resists)
                    RJWSexPartExtensions.TryAddFeelingBroken(wearer, 0.015f);
            }
        }
        BodyFluid.Compat.IdeoCompat.NotifyGenitalPumpOrgasm(wearer, forcedActive);
        BodyFluid.Latex.LatexDualResonanceHelper.NotifyDualSympatheticOrgasm(wearer);
    }

    /// <summary>泵开着且未被其它贞操挡时，每 Rare 一次；吸阴泵用来抽 Cumflation。</summary>
    protected virtual void OnPumpRareTick(Pawn wearer, float hours, float health, float pumpWant) { }

    /// <summary>本次产出立即送出（泵本身不留液）。</summary>
    private bool RetryPendingFluid(Pawn wearer)
    {
        pendingFluid ??= new List<PendingPumpFluid>();
        for (int i = pendingFluid.Count - 1; i >= 0; i--)
        {
            PendingPumpFluid entry = pendingFluid[i];
            if (entry == null || entry.fluid == null || entry.amount <= 1e-4f)
            {
                pendingFluid.RemoveAt(i);
                continue;
            }
            EmitFluid(wearer, entry.fluid, ref entry.amount, entry.source);
            if (entry.amount <= 1e-4f)
                pendingFluid.RemoveAt(i);
        }
        return pendingFluid.Count == 0;
    }

    protected void EmitFluidNow(Pawn wearer, SexFluidDef fluid, float gained, Pawn cumProducerStamp = null)
    {
        if (fluid == null || gained <= 0f) return;
        float amount = gained;
        EmitFluid(wearer, fluid, ref amount, cumProducerStamp);
        if (amount > 1e-4f)
        {
            pendingFluid ??= new List<PendingPumpFluid>();
            pendingFluid.Add(new PendingPumpFluid { fluid = fluid, source = cumProducerStamp, amount = amount });
        }
    }

    /// <summary>接入集液袋或互绑对连时即时送出，不等满 1 件。返回 true 表示已按液体路线处理。</summary>
    bool TryStreamFluid(Pawn wearer, SexFluidDef fluid, float fluidPerItem, ThingDef itemDef, ref float buffer, Pawn stampProducer)
    {
        PumpExternalConnection state = PumpExternalConnectionUtility.Resolve(wearer, out _, out _);
        if (state != PumpExternalConnection.SterileBag && state != PumpExternalConnection.Interconnect)
            return false;
        if (buffer <= 1e-4f) return true;
        const float perItem = PortablePumpBedDrainHelper.FluidPerBottledItem;
        float amount = buffer / fluidPerItem * perItem;
        if (amount <= 0f) return true;
        if (!PumpExternalConnectionUtility.TryRouteFluid(wearer, KindForItem(itemDef), amount, stampProducer, null, out float unrouted))
            return false;
        buffer = Mathf.Clamp(unrouted / perItem * fluidPerItem, 0f, buffer);
        if (buffer <= 1e-4f) buffer = 0f;
        return true;
    }

    void EmitFluid(Pawn wearer, SexFluidDef fluid, ref float buffer, Pawn cumProducerStamp = null)
    {
        if (fluid == null || !GatheringUtility.TryGetItemStep(fluid, out float fluidPerItem, out ThingDef itemDef))
            return;
        if (fluidPerItem <= 0f) return;
        if (TryStreamFluid(wearer, fluid, fluidPerItem, itemDef, ref buffer, cumProducerStamp))
            return;
        while (buffer >= fluidPerItem - 1e-4f)
        {
            buffer -= fluidPerItem;
            if (buffer < 0f) buffer = 0f;
            EmitOne(wearer, itemDef, cumProducerStamp, fluid);
        }
        // 便携泵不存液：不足 1 件的零头也立即送出（床边站可记零头，否则落地），泵内不保留
        if (buffer > 1e-4f && fluidPerItem > 0f)
            FlushRemainderOut(wearer, KindForItem(itemDef), buffer / fluidPerItem * PortablePumpBedDrainHelper.FluidPerBottledItem, cumProducerStamp, fluid);
        buffer = 0f;
    }

    /// <summary>把不足 1 件的零头立即送出泵：通电床边站（站上记零头）优先，否则在穿戴者脚边落地成污渍。</summary>
    static void FlushRemainderOut(Pawn wearer, InfusedFluidKind kind, float amount, Pawn source, SexFluidDef fluid = null)
    {
        if (wearer == null || amount <= 1e-4f || kind == InfusedFluidKind.None) return;
        Thing station = PortablePumpBedDrainHelper.GetActiveBedsideStation(wearer);
        if (station != null && FluidProducerUtility.IsValidProducer(source))
        {
            float accepted = PortablePumpBedDrainHelper.TryAcceptFluid(station, kind, amount, source);
            if (accepted >= amount - 1e-4f) return;
        }
        if (wearer.MapHeld != null)
        {
            try { FilthMaker.TryMakeFilth(wearer.PositionHeld, wearer.MapHeld, fluid?.filth ?? ThingDefOf.Filth_Vomit, 1); } catch { }
        }
    }

    void AccumulateAndEmit(Pawn wearer, SexFluidDef fluid, float gained)
    {
        EmitFluidNow(wearer, fluid, gained, wearer);
    }

    /// <summary>返回未送出的比例（0～1）；&gt;0 表示对连暂停或部分入袋，调用方折回缓冲。</summary>
    float EmitOne(Pawn wearer, ThingDef itemDef, Pawn cumProducerStamp = null, SexFluidDef fluid = null)
    {
        if (itemDef == null) return 0f;
        Pawn stampProducer = cumProducerStamp;
        bool setHook = stampProducer != null;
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
        var show = thing.TryGetComp<Comp_ShowProducer>();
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
        // 外接优先级：互联-导管 > 床边站 > 集液袋 > 未接入（浸湿/漏地）
        InfusedFluidKind routeKind = KindForItem(itemDef);
        if (PumpExternalConnectionUtility.TryRouteFluid(wearer, routeKind, 0.2f, stampProducer, thing, out float unrouted))
        {
            if (unrouted > 0.0001f)
            {
                // 未送出（对连暂停/部分入袋）：泵不存液，改送床边站或落地
                if (!thing.Destroyed) thing.Destroy();
                FlushRemainderOut(wearer, routeKind, unrouted, stampProducer, fluid);
            }
            return 0f;
        }
        if (PortablePumpBedDrainHelper.TryRouteFromBed(wearer, thing))
            return 0f;
        // 未接入：不进背包长期囤积；漏地/销毁（上锁无法自关泵时浸湿效果由其它系统处理）
        if (wearer.Map != null)
        {
            try { FilthMaker.TryMakeFilth(wearer.Position, wearer.Map, fluid?.filth ?? ThingDefOf.Filth_Vomit, 1); } catch { }
            thing.Destroy();
        }
        else
            thing.Destroy();
        return 0f;
    }

    /// <summary>按收集 Def 把瓶装物对应回液体种类；对不上时默认精液。</summary>
    static InfusedFluidKind KindForItem(ThingDef itemDef)
    {
        if (itemDef == null) return InfusedFluidKind.Cum;
        foreach (Cumpilation.Gathering.FluidGatheringDef g in DefDatabase<Cumpilation.Gathering.FluidGatheringDef>.AllDefsListForReading)
        {
            if (g?.thingDef != itemDef) continue;
            string f = g.fluidDef?.defName ?? "";
            if (f.IndexOf("GirlCum", System.StringComparison.OrdinalIgnoreCase) >= 0) return InfusedFluidKind.GirlCum;
            if (f.IndexOf("Milk", System.StringComparison.OrdinalIgnoreCase) >= 0) return InfusedFluidKind.Milk;
            if (f.IndexOf("Latex", System.StringComparison.OrdinalIgnoreCase) >= 0) return InfusedFluidKind.LivingLatex;
            if (f.IndexOf("Urine", System.StringComparison.OrdinalIgnoreCase) >= 0) return InfusedFluidKind.Urine;
            return InfusedFluidKind.Cum;
        }
        string n = itemDef.defName ?? "";
        if (n.IndexOf("GirlCum", System.StringComparison.OrdinalIgnoreCase) >= 0) return InfusedFluidKind.GirlCum;
        if (n.IndexOf("Milk", System.StringComparison.OrdinalIgnoreCase) >= 0) return InfusedFluidKind.Milk;
        if (n.IndexOf("Latex", System.StringComparison.OrdinalIgnoreCase) >= 0) return InfusedFluidKind.LivingLatex;
        if (n.IndexOf("Urine", System.StringComparison.OrdinalIgnoreCase) >= 0) return InfusedFluidKind.Urine;
        return InfusedFluidKind.Cum;
    }

    public override string CompInspectStringExtra()
    {
        string state = autoPump ? $"{KeyPrefix}On".Translate() : $"{KeyPrefix}Off".Translate();
        if (autoPump)
            state += " (" + Comp_NanoBodysuit.PumpTierLabel(intensity) + ")";
        string s = state;
        if (parent is Apparel ap && ap.Wearer != null)
        {
            SyncWearer(ap.Wearer);
            float capacity = SampleFluid(ap.Wearer, out SexFluidDef f) * LatexAssimilationSystem.GetGenitalYieldMultiplier(ap.Wearer);
            s += "\n" + "BodyFluid.PortableGenitalPumpStimProgress".Translate(Mathf.Clamp01(stimProgress).ToStringPercent());

            if (RjwBondageHelper.IsOtherGenitalChastityBlocking(ap.Wearer))
                s += "\n" + $"{KeyPrefix}BlockedByChastity".Translate();
            if (IsLockedPump && RjwBondageHelper.IsLockedGenitalPumpSealed(ap.Wearer))
                s += "\n" + $"{KeyPrefix}LockedOffSeal".Translate();
            else if (!autoPump)
                s += "\n" + $"{KeyPrefix}OffConsequence".Translate();
            else if (ShouldPauseForFatigue(ap.Wearer, ForcedMode))
                s += "\n" + "BodyFluid.PortableGenitalPumpPausedDrained".Translate();
            else if (f == null || capacity < BaseProps.minFluid)
                s += "\n" + $"{KeyPrefix}EmptySuck".Translate();
        }
        return s;
    }
}

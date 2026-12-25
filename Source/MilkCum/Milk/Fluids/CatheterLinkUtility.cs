using System;
using System.Collections.Generic;
using System.Linq;
using MilkCum.Compat;
using MilkCum.Milk.Buildings;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Fluids;

/// <summary>
/// 方案 B：互绑专属导尿管对连。仅 IsMutual 触发；同床或同室内房间；
/// 交换尿液/精液/乳液；优先推出自己的液体；伴侣体液可在膀胱例外吸收。
/// </summary>
public enum CatheterLinkFlowMode : byte
{
    Balanced = 0,
    LoToHi = 1,
    HiToLo = 2,
}

public static class CatheterLinkUtility
{
    public const float ExchangeSeverityPerRare = 0.10f; // 一小时约 100%（rare=250tick，每小时10次）
    public const int ScanIntervalTicks = 45;
    public const float LatexBedBonus = 1.25f;

    static readonly Dictionary<int, int> ActiveLinks = new();
    static readonly Dictionary<long, CatheterLinkFlowMode> PairFlowModes = new();
    static readonly Dictionary<int, int> LastStretchMsgTick = new();

    static long PairKey(Pawn a, Pawn b)
        => MilkCum.Milk.SiblingBond.SiblingBondUtility.GetPairKey(a, b);

    /// <summary>返回相对 pawn 的流向：0=双向均衡，1=输出给伴侣，2=接收自伴侣。</summary>
    public static int GetFlowModeFor(Pawn pawn, Pawn partner)
    {
        if (pawn == null || partner == null) return 0;
        if (!PairFlowModes.TryGetValue(PairKey(pawn, partner), out var m)) return 0;
        if (m == CatheterLinkFlowMode.Balanced) return 0;
        bool isLo = pawn.thingIDNumber < partner.thingIDNumber;
        if (m == CatheterLinkFlowMode.LoToHi) return isLo ? 1 : 2;
        return isLo ? 2 : 1;
    }

    public static void CycleFlowMode(Pawn pawn, Pawn partner)
    {
        if (pawn == null || partner == null) return;
        int cur = GetFlowModeFor(pawn, partner);
        int next = (cur + 1) % 3;
        long key = PairKey(pawn, partner);
        bool isLo = pawn.thingIDNumber < partner.thingIDNumber;
        if (next == 0)
            PairFlowModes.Remove(key);
        else if (next == 1)
            PairFlowModes[key] = isLo ? CatheterLinkFlowMode.LoToHi : CatheterLinkFlowMode.HiToLo;
        else
            PairFlowModes[key] = isLo ? CatheterLinkFlowMode.HiToLo : CatheterLinkFlowMode.LoToHi;
    }

    public static string FlowModeLabel(Pawn pawn, Pawn partner)
    {
        int m = GetFlowModeFor(pawn, partner);
        return m switch
        {
            1 => "MilkCum.CatheterFlowPush".Translate(partner?.LabelShort ?? "?"),
            2 => "MilkCum.CatheterFlowReceive".Translate(partner?.LabelShort ?? "?"),
            _ => "MilkCum.CatheterFlowBalanced".Translate(),
        };
    }

    public static bool HasAnyActiveLinks => ActiveLinks.Count > 0;

    /// <summary>收集当前地图上的活跃对连（按 id 升序去重，避免渲染层每帧扫描 AllPawnsSpawned）。</summary>
    public static void CollectLinkedPairsOnMap(Map map, List<(Pawn a, Pawn b)> output)
    {
        output.Clear();
        if (map == null || ActiveLinks.Count == 0) return;
        foreach (var kv in ActiveLinks)
        {
            if (kv.Key >= kv.Value) continue;
            Pawn a = FindPawnById(kv.Key);
            Pawn b = FindPawnById(kv.Value);
            if (a == null || b == null || a.Dead || b.Dead || !a.Spawned || !b.Spawned) continue;
            if (a.Map != map || b.Map != map) continue;
            output.Add((a, b));
        }
    }
    static readonly HashSet<int> AutoLinkPaused = new();
    static readonly Dictionary<int, int> LinkTicksAccum = new();
    /// <summary>最近一次处于对连的游戏 tick，用于分开超过 1 天后的想念心情。</summary>
    static readonly Dictionary<int, int> LastLinkedTick = new();
    public const int MissPartnerAfterTicks = 60000;
    public const int CompanionshipAfterTicks = 1250; // 半小时
    static readonly Dictionary<int, int> LinkSessionTicks = new();
    static int _lastScanTick = -999;
    /// <summary>上一 tick 是否醒着，用于检测自然醒（不存档）。</summary>
    static readonly Dictionary<int, bool> LastAwake = new();
    static readonly Dictionary<int, int> LastWakeNudgeTick = new();
    static readonly Dictionary<int, Pawn> PawnById = new();
    static readonly Dictionary<int, int> LastLinkTick = new();
    public const float NaturalWakeRestMin = 0.9f;
    public const float WakePartnerRestMin = 0.75f;
    public const float WakePartnerChance = 0.35f;
    public const int WakeNudgeCooldownTicks = 2500;

    public static bool IsAutoLinkPaused(Pawn pawn)
        => pawn != null && AutoLinkPaused.Contains(pawn.thingIDNumber);

    public static void SetAutoLinkPaused(Pawn pawn, bool paused)
    {
        if (pawn == null) return;
        if (paused) AutoLinkPaused.Add(pawn.thingIDNumber);
        else AutoLinkPaused.Remove(pawn.thingIDNumber);
        // 手动挂袋自动暂停
        if (paused) ClearLink(pawn);
    }

    public static bool TryGetActiveLink(Pawn pawn, out Pawn partner)
    {
        partner = null;
        if (pawn == null) return false;
        if (!ActiveLinks.TryGetValue(pawn.thingIDNumber, out int otherId)) return false;
        partner = FindPawnById(otherId);
        if (partner == null || partner.Dead || !partner.Spawned)
        {
            ClearLink(pawn);
            partner = null;
            return false;
        }
        return true;
    }

    public static string LinkStatusLabel(Pawn pawn)
    {
        if (IsAutoLinkPaused(pawn))
            return "MilkCum.CatheterLinkPaused".Translate();
        if (!TryGetActiveLink(pawn, out Pawn partner) || partner == null)
            return null;
        return "MilkCum.CatheterLinkActive".Translate(partner.LabelShort);
    }

    public static float GetLinkDays(Pawn pawn)
    {
        if (pawn == null || !LinkTicksAccum.TryGetValue(pawn.thingIDNumber, out int ticks))
            return 0f;
        return ticks / 60000f;
    }

    public static void NotifyManualBagAttach(Pawn pawn)
    {
        // 手动右键挂袋 → 自动暂停对连
        SetAutoLinkPaused(pawn, true);
    }

    public static void TickScan()
    {
        if (Current.Game == null || Find.TickManager == null) return;
        int now = Find.TickManager.TicksGame;
        if (now - _lastScanTick < ScanIntervalTicks) return;
        _lastScanTick = now;
        RebuildPawnIndex();
        PruneStaleIds();
        List<Map> maps = Find.Maps;
        if (maps == null) return;
        for (int m = 0; m < maps.Count; m++)
            ScanMap(maps[m]);
    }

    public static void TickLinkedPair(Pawn pawn, int rareTicks)
    {
        if (pawn == null) return;
        int nowTick = Find.TickManager?.TicksGame ?? 0;
        if (LastLinkTick.TryGetValue(pawn.thingIDNumber, out int last) && last == nowTick) return;
        LastLinkTick[pawn.thingIDNumber] = nowTick;
        if (!TryGetActiveLink(pawn, out Pawn partner) || partner == null) return;
        if (pawn.thingIDNumber > partner.thingIDNumber) return;

        float scale = Mathf.Max(1f, rareTicks / 250f);
        float hours = rareTicks / 2500f;
        bool sameBed = BothOnLatexBed(pawn, partner);
        MilkCum.Milk.Data.AnatomyRoutingMath.ResolveHourlyRates(true, sameBed, out float transferMlPerH, out _);
        float capMl = FluidInfusionUtility.GetChamberCapacityMl(pawn, FluidInfusionChamber.Bladder);
        float rate = capMl > 0.01f ? (transferMlPerH * hours) / capMl : 0f;

        // 13.7：移除旧纯时间互绑/导管白嫖同化，一切同化推进改走物理液体吸收 1:1:1
        int flowMode = GetFlowModeFor(pawn, partner);
        if (flowMode == 1)
        {
            ExchangeBladders(pawn, partner, rate * 1.5f);
        }
        else if (flowMode == 2)
        {
            ExchangeBladders(partner, pawn, rate * 1.5f);
        }
        else
        {
            int bias = 0;
            if (MilkCum.Milk.Cultivation.BioTaijiResonanceSystem.IsEnabled
                && MilkCum.Milk.Cultivation.BioTaijiResonanceSystem.TryGetRecord(pawn, out var rp)
                && MilkCum.Milk.Cultivation.BioTaijiResonanceSystem.TryGetRecord(partner, out var rpt))
            {
                bias = MilkCum.Milk.Data.DualCultivationMath.ComputeAutoHarmonizeBias(rp.yinYang, rpt.yinYang);
            }
            ExchangeBladders(pawn, partner, bias > 0 ? rate * 1.25f : rate);
            ExchangeBladders(partner, pawn, bias < 0 ? rate * 1.25f : rate);
        }

        // 日常粘性：清醒靠近（≤4 格）且任一方在进食/娱乐时给予轻微伴随愉悦
        if (pawn.Awake() && partner.Awake() && pawn.Map == partner.Map
            && pawn.Position.DistanceToSquared(partner.Position) <= 16)
        {
            bool coActivity = IsEatingOrRecreating(pawn) || IsEatingOrRecreating(partner);
            if (coActivity)
            {
                if (pawn.needs?.joy != null)
                    pawn.needs.joy.CurLevel = Mathf.Min(pawn.needs.joy.MaxLevel, pawn.needs.joy.CurLevel + 0.002f * scale);
                if (partner.needs?.joy != null)
                    partner.needs.joy.CurLevel = Mathf.Min(partner.needs.joy.MaxLevel, partner.needs.joy.CurLevel + 0.002f * scale);
            }
        }

        int add = Mathf.RoundToInt(250f * scale);
        Accrue(pawn, add);
        Accrue(partner, add);
        int now = Find.TickManager?.TicksGame ?? 0;
        LastLinkedTick[pawn.thingIDNumber] = now;
        LastLinkedTick[partner.thingIDNumber] = now;
        LinkSessionTicks.TryGetValue(pawn.thingIDNumber, out int session);
        session += add;
        LinkSessionTicks[pawn.thingIDNumber] = session;
        LinkSessionTicks[partner.thingIDNumber] = session;
        if (session >= CompanionshipAfterTicks)
        {
            TryCompanionshipMood(pawn);
            TryCompanionshipMood(partner);
        }
        TryAlignSleepSchedule(pawn, partner);
        TryAlignSleepSchedule(partner, pawn);
        if (!BothOnVacuumLatexBed(pawn, partner))
        {
            TryAlignWakeSchedule(pawn, partner);
            TryAlignWakeSchedule(partner, pawn);
        }
        else
        {
            KeepVacuumSleep(pawn);
            KeepVacuumSleep(partner);
        }
    }

    public static bool BothOnVacuumLatexBed(Pawn a, Pawn b)
    {
        if (a == null || b == null) return false;
        if (a.CurrentBed() is not Building_LatexBed bed || b.CurrentBed() != bed) return false;
        if (!bed.IsPowered || !bed.vacuumRestraintMode) return false;
        return VacuumLocked(a) && VacuumLocked(b);
    }

    static bool VacuumLocked(Pawn pawn)
    {
        HediffDef def = MilkCum.Core.MilkCumDefOf.MilkCum_Hediff_LatexVacuumBed;
        if (def == null || pawn?.health?.hediffSet == null) return false;
        Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(def);
        return h != null && h.Severity >= 0.80f;
    }

    static void KeepVacuumSleep(Pawn pawn)
    {
        if (pawn == null || pawn.Awake() || pawn.Downed) return;
        if (pawn.needs?.rest != null && pawn.needs.rest.CurLevelPercentage >= 0.98f)
            pawn.needs.rest.CurLevel = Mathf.Min(0.97f * pawn.needs.rest.MaxLevel, pawn.needs.rest.CurLevel);
    }

    public static float WorkSiteBias(Pawn pawn, IntVec3 cell)
    {
        if (pawn == null || !TryGetActiveLink(pawn, out Pawn partner) || partner == null || !partner.Spawned)
            return 0f;
        return -cell.DistanceToSquared(partner.Position) * 0.15f;
    }

    /// <summary>
    /// 共鸣醒来：对连期间一方自然醒（休息已基本满）时，仍在睡且休息较足的另一方有小概率跟着醒。
    /// 受伤、打扰等非自然醒来（休息未满）不触发；每个被叫醒者有冷却，避免反复。
    /// </summary>
    static void TryAlignWakeSchedule(Pawn waker, Pawn sleeper)
    {
        if (waker == null || sleeper == null) return;
        int id = waker.thingIDNumber;
        bool awake = waker.Awake();
        bool known = LastAwake.TryGetValue(id, out bool prevAwake);
        LastAwake[id] = awake;
        if (!known || prevAwake || !awake) return;
        if (waker.Drafted || waker.Downed) return;
        if ((waker.needs?.rest?.CurLevelPercentage ?? 0f) < NaturalWakeRestMin) return;
        if (sleeper.Awake() || sleeper.Downed || sleeper.Dead || !sleeper.InBed()) return;
        if (sleeper.health?.hediffSet?.HasHediff(HediffDefOf.Anesthetic) == true) return;
        float rest = sleeper.needs?.rest?.CurLevelPercentage ?? 0f;
        if (rest < WakePartnerRestMin) return;
        int now = Find.TickManager?.TicksGame ?? 0;
        if (LastWakeNudgeTick.TryGetValue(sleeper.thingIDNumber, out int last) && now - last < WakeNudgeCooldownTicks) return;
        LastWakeNudgeTick[sleeper.thingIDNumber] = now;
        if (Rand.Chance(WakePartnerChance))
            RestUtility.WakeUp(sleeper);
        else if (sleeper.needs?.rest != null)
            sleeper.needs.rest.CurLevel = Mathf.Min(sleeper.needs.rest.MaxLevel, sleeper.needs.rest.CurLevel + 0.03f);
    }

    /// <summary>共鸣睡眠：对连期间一方睡着时，醒着的一方更容易困（休息需求略快下降）。</summary>
    static void TryAlignSleepSchedule(Pawn pawn, Pawn partner)
    {
        if (pawn?.needs?.rest == null || partner == null) return;
        if (pawn.Awake() && !partner.Awake() && pawn.needs.rest.CurLevelPercentage < 0.9f)
            pawn.needs.rest.CurLevel = Mathf.Max(0f, pawn.needs.rest.CurLevel - 0.004f);
    }

    /// <summary>分开超过 1 天：互绑且曾对连过的双方挂轻微想念心情。由对连扫描周期调用。</summary>
    public static void TickSeparationLonging()
    {
        if (LastLinkedTick.Count == 0 || Find.TickManager == null) return;
        int now = Find.TickManager.TicksGame;
        foreach (var kv in LastLinkedTick)
        {
            if (now - kv.Value < MissPartnerAfterTicks) continue;
            Pawn p = FindPawnById(kv.Key);
            if (p == null || p.Dead || !p.Spawned) continue;
            if (TryGetActiveLink(p, out _)) { LinkSessionTicks.Remove(kv.Key); continue; }
            LinkSessionTicks.Remove(kv.Key);
            if (!LatexDualResonanceHelper.TryGetMutualPartner(p, out Pawn partner, out _, out _) || partner == null) continue;
            var mem = p.needs?.mood?.thoughts?.memories;
            var def = MilkCum.Core.MilkCumDefOf.MilkCum_CatheterLinkMissPartner;
            if (mem == null || def == null) continue;
            if (mem.GetFirstMemoryOfDef(def) == null)
                mem.TryGainMemory(def);
        }
    }

    static void Accrue(Pawn p, int ticks)
    {
        int id = p.thingIDNumber;
        LinkTicksAccum.TryGetValue(id, out int cur);
        LinkTicksAccum[id] = cur + ticks;
    }

    static void ExchangeBladders(Pawn from, Pawn to, float amount)
    {
        if (amount <= 0f) return;
        if (CatheterUtility.IsBuiltInHiddenByOpenUrethra(from) || CatheterUtility.IsBuiltInHiddenByOpenUrethra(to)) return;
        if (!CatheterUtility.TryGetActiveCatheter(from, out bool v1, out _, out _, out var h1) || !v1 || h1 == BagHangPosition.HighInfuse) return;
        if (!CatheterUtility.TryGetActiveCatheter(to, out bool v2, out _, out Thing toBag, out var h2) || !v2 || h2 == BagHangPosition.HighInfuse) return;

        var src = FluidInfusionUtility.TryGet(from, FluidInfusionChamber.Bladder);
        if (src == null || src.TotalAmount <= 0f)
        {
            if (!DubsBadHygieneCompat.HasDrainableUrine(from)) return;
            // 原生尿：只推自己的；对方满则改存袋/床边，不漏地、不停泵
            float urine = amount * 0.5f;
            var dst = FluidInfusionUtility.TryGet(to, FluidInfusionChamber.Bladder);
            float room = dst == null ? 1f : Mathf.Max(0f, 1f - dst.TotalAmount);
            float send = Mathf.Min(urine, room);
            if (send > 0.0001f)
            {
                float added = FluidInfusionUtility.AddFluid(to, FluidInfusionChamber.Bladder, InfusedFluidKind.Urine, send, from);
                if (added > 0f)
                {
                    DubsBadHygieneCompat.TryRelieveBladder(from, added);
                    DubsBadHygieneCompat.TryAddBladderPressure(to, added * 0.5f);
                }
                urine -= added;
            }
            if (urine > 0.0001f)
                TryStoreOverflow(from, to, InfusedFluidKind.Urine, urine, from, toBag);
            return;
        }

        // 自己的液体推完后，不再推回来自对方的液体，避免来回倒
        DrainPreferOwn(src, from, to, amount, preferOwn: true, toBag);
    }

        static float DrainPreferOwn(HediffComp_FluidInfusion src, Pawn from, Pawn to, float want, bool preferOwn, Thing toBag = null)
    {
        FluidProducerUtility.PurgeProducerless(src);
        float moved = 0f;
        for (int guard = 0; guard < 8 && moved < want - 0.0001f; guard++)
        {
            int idx = -1;
            for (int i = 0; i < src.entries.Count; i++)
            {
                var e = src.entries[i];
                if (e == null || e.amount <= 0f) continue;
                bool isOwn = e.sourceProducer == from; // 无产主分项已在使用前清掉，不再当作自己的
                if (preferOwn && !isOwn) continue;
                if (!preferOwn && isOwn) continue;
                if (idx < 0 || e.amount > src.entries[idx].amount) idx = i;
            }
            if (idx < 0) break;
            var pick = src.entries[idx];
            float take = Mathf.Min(pick.amount, want - moved);
            var dst = FluidInfusionUtility.TryGet(to, FluidInfusionChamber.Bladder);
            float room = dst == null ? 1f : Mathf.Max(0f, 1f - dst.TotalAmount);
            float send = Mathf.Min(take, room);
            float overflow = take - send;
            pick.amount -= take;
            float added = 0f;
            if (send > 0.0001f)
                added = FluidInfusionUtility.AddFluid(to, FluidInfusionChamber.Bladder, pick.kind, send, pick.sourceProducer);
            float unsent = send - added + overflow;
            if (unsent > 0.0001f)
            {
                float stored = TryStoreOverflow(from, to, pick.kind, unsent, pick.sourceProducer, toBag);
                unsent -= stored;
                if (unsent > 0.0001f)
                    pick.amount += unsent; // 暂停送入：退回，不停泵、不漏地
            }
            moved += take - Mathf.Max(0f, unsent);
            if (pick.amount <= 0.0001f) src.entries.RemoveAt(idx);
            src.SyncSeverityFromEntries();
            if (unsent > 0.0001f)
                break; // 对方满且无处可存：暂停本侧送入
        }
        return moved;
    }

    /// <summary>互绑伴侣例外：对连中，或高挂了互绑伴侣的无菌袋时，该来源视作伴侣兼容。</summary>
    public static bool IsMutualPartnerSemen(Pawn pawn, Pawn source)
    {
        if (pawn == null || source == null) return false;
        if (TryGetActiveLink(pawn, out Pawn partner) && partner == source) return true;
        return IsHighHangingMutualPartnerBag(pawn, source);
    }

    static bool IsHighHangingMutualPartnerBag(Pawn pawn, Pawn source)
    {
        if (pawn == null || source == null) return false;
        if (!LatexDualResonanceHelper.TryGetMutualPartner(pawn, out Pawn mutual, out _, out _) || mutual != source)
            return false;
        if (!CatheterUtility.IsFlowPathActive(pawn, out var hang) || hang != BagHangPosition.HighInfuse)
            return false;
        if (!CatheterUtility.TryGetActiveCatheter(pawn, out _, out _, out Thing bagThing, out _))
            return false;
        Comp_SterileBag bag = bagThing?.TryGetComp<Comp_SterileBag>();
        return bag != null && !bag.IsEmpty && bag.SourceProducer == mutual;
    }

    static float TryStoreOverflow(Pawn from, Pawn to, InfusedFluidKind kind, float amount, Pawn source, Thing toBag)
    {
        if (amount <= 0.0001f) return 0f;
        float stored = 0f;
        Comp_SterileBag bag = toBag?.TryGetComp<Comp_SterileBag>();
        if (bag != null)
            stored += Mathf.Max(0f, bag.Add(kind, amount, source));
        if (stored < amount - 0.0001f)
            stored += TryStoreOverflowExternal(from, to, kind, amount - stored, source, toBag);
        return stored;
    }

    /// <summary>
    /// 对连时对方膀胱装不下的液体：改存到任一方挂着的无菌袋、背包里的无菌袋或任一方的床边集液站。
    /// 返回实际存入量；无处可存返回 0（调用方暂停送入，不漏地）。
    /// </summary>
    public static float TryStoreOverflowExternal(Pawn wearer, Pawn partner, InfusedFluidKind kind, float amount, Pawn source, Thing skipBag = null)
    {
        if (amount <= 0.0001f) return 0f;
        float stored = 0f;
        foreach (Pawn p in new[] { partner, wearer })
        {
            if (p == null || stored >= amount - 0.0001f) continue;
            if (CatheterUtility.TryGetActiveCatheter(p, out _, out _, out Thing attached, out _) && attached != null && attached != skipBag)
                stored += AddToBag(attached, kind, amount - stored, source);
            if (stored < amount - 0.0001f && p.inventory?.innerContainer != null)
            {
                foreach (Thing t in p.inventory.innerContainer)
                {
                    if (stored >= amount - 0.0001f) break;
                    if (t == null || t == skipBag) continue;
                    stored += AddToBag(t, kind, amount - stored, source);
                }
            }
        }
        foreach (Pawn p in new[] { partner, wearer })
        {
            if (p == null || stored >= amount - 0.0001f) continue;
            Thing station = MilkCum.Milk.Helpers.PortablePumpBedDrainHelper.GetActiveBedsideStation(p);
            if (station != null)
                stored += Mathf.Max(0f, MilkCum.Milk.Helpers.PortablePumpBedDrainHelper.TryAcceptFluid(station, kind, amount - stored, source));
        }
        return stored;
    }

    static float AddToBag(Thing bagThing, InfusedFluidKind kind, float amount, Pawn source)
    {
        Comp_SterileBag bag = bagThing?.TryGetComp<Comp_SterileBag>();
        if (bag == null || amount <= 0.0001f) return 0f;
        return Mathf.Max(0f, bag.Add(kind, amount, source));
    }

    public static void TickPartnerAbsorption(Pawn pawn, HediffComp_FluidInfusion bladder, int delta)
    {
        if (bladder?.entries == null) return;
        Pawn partner = null;
        bool activeLink = TryGetActiveLink(pawn, out partner) && partner != null;
        if (!activeLink)
        {
            if (!LatexDualResonanceHelper.TryGetMutualPartner(pawn, out Pawn mutual, out _, out _) || mutual == null)
                return;
            if (!IsHighHangingMutualPartnerBag(pawn, mutual)) return;
            partner = mutual;
        }
        float hours = delta / 2500f;
        bool sameBed = activeLink && BothOnLatexBed(pawn, partner);
        MilkCum.Milk.Data.AnatomyRoutingMath.ResolveHourlyRates(activeLink, sameBed, out _, out float absorbMlPerH);
        float capMl = FluidInfusionUtility.GetChamberCapacityMl(pawn, FluidInfusionChamber.Bladder);
        float rate = capMl > 0.01f ? ((absorbMlPerH * hours) / capMl) * MilkCum.Milk.Cultivation.BioTaijiResonanceSystem.GetAssimilationRateMult(pawn) : 0f;

        for (int i = bladder.entries.Count - 1; i >= 0; i--)
        {
            var e = bladder.entries[i];
            if (e == null || e.amount <= 0f) continue;
            if (e.kind == InfusedFluidKind.Urine && (e.sourceProducer == null || e.sourceProducer == pawn))
                continue;
            if (e.sourceProducer != partner && e.kind != InfusedFluidKind.LivingLatex)
                continue;

            float abs = Mathf.Min(e.amount, rate);
            if (abs <= 0f) continue;
            e.amount -= abs;
            float absorbedMl = abs * capMl;
            if (pawn.needs?.food != null)
                pawn.needs.food.CurLevel = Mathf.Min(pawn.needs.food.MaxLevel, pawn.needs.food.CurLevel + abs * 0.4f);
            TryAddThirstSafe(pawn, abs * 0.25f);
            if (e.kind == InfusedFluidKind.LivingLatex)
                FluidInfusionUtility.RefreshLatexInfusionBuffs(pawn, e.sourceProducer);
            // 1:1:1 同化推进 + 10 mL 精液/潮吹液活性催化剂
            float hpGain = ComputeFluidAssimilationHp(e.kind, absorbedMl);
            LatexAssimilationSystem.AddAssimilationHp(pawn, hpGain, MilkCum.Milk.Fluids.RjwBodyPartLookup.Bladder?.defName);
            FluidInfusionUtility.RecordFluidCatalystAbsorption(pawn, e.kind, absorbedMl);
            MilkCum.Milk.Cultivation.BioTaijiResonanceSystem.NotifyFluidAbsorbed(pawn, e.kind, absorbedMl, e.sourceProducer);
            TryQualityFluidBuff(pawn, e.kind, e.sourceProducer);
            if (e.amount <= 0.0001f) bladder.entries.RemoveAt(i);
        }
        bladder.SyncSeverityFromEntries();
    }

    /// <summary>高品质/特殊体液短时增益：来源有催乳素高效、完全乳胶体，或来源乳汁品质优良。</summary>
    static void TryQualityFluidBuff(Pawn pawn, InfusedFluidKind kind, Pawn source)
    {
        if (pawn?.health == null || source == null) return;
        var def = MilkCum.Core.MilkCumDefOf.MilkCum_CatheterLinkQualityBuff;
        if (def == null) return;
        bool special = source.health?.hediffSet?.HasHediff(MilkCum.Core.MilkCumDefOf.MilkCum_Prolactin_High) == true
            || FluidInfusionUtility.IsFullyAssimilated(source)
            || kind == InfusedFluidKind.LivingLatex;
        if (!special && kind == InfusedFluidKind.Milk)
        {
            try
            {
                float q = MilkCum.Milk.Helpers.MilkQualityHelper.QualityForGather(source, null);
                special = MilkCum.Milk.Helpers.MilkQualityHelper.IsGood(q);
            }
            catch (Exception ex)
            {
                Log.WarningOnce($"[MilkCum] CatheterLink quality check failed: {ex.Message}", 0x4D434C51);
            }
        }
        if (!special) return;
        Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(def);
        if (existing == null)
            pawn.health.AddHediff(def);
        else
            existing.TryGetComp<HediffComp_Disappears>()?.ResetElapsedTicks();
    }

    static NeedDef cachedThirstDef;
    static bool thirstDefResolved;

    static void TryAddThirstSafe(Pawn pawn, float amount)
    {
        try
        {
            if (!thirstDefResolved)
            {
                cachedThirstDef = DefDatabase<NeedDef>.GetNamedSilentFail("DBHThirst")
                    ?? DefDatabase<NeedDef>.GetNamedSilentFail("Thirst");
                thirstDefResolved = true;
            }
            NeedDef thirstDef = cachedThirstDef;
            Need need = thirstDef != null ? pawn?.needs?.TryGetNeed(thirstDef) : null;
            if (need != null)
                need.CurLevel = Mathf.Min(need.MaxLevel, need.CurLevel + amount);
        }
        catch (System.Exception ex)
        {
            Log.WarningOnce("[MilkCum] CatheterLink thirst add failed: " + ex.Message, 0x4D434C54);
        }
    }

    static float ComputeFluidAssimilationHp(InfusedFluidKind kind, float absorbedMl)
    {
        return kind switch
        {
            InfusedFluidKind.Milk => MilkCum.Milk.Data.AnatomyRoutingMath.FluidMlToAssimilationHp(
                absorbedMl, MilkCum.Milk.Data.AnatomyRoutingMath.MilkBottleMl, 0.85f),
            InfusedFluidKind.Cum => MilkCum.Milk.Data.AnatomyRoutingMath.FluidMlToAssimilationHp(
                absorbedMl, MilkCum.Milk.Data.AnatomyRoutingMath.CumUnitMl, 0.002f),
            InfusedFluidKind.GirlCum => MilkCum.Milk.Data.AnatomyRoutingMath.FluidMlToAssimilationHp(
                absorbedMl, MilkCum.Milk.Data.AnatomyRoutingMath.GirlCumUnitMl, 0.002f),
            InfusedFluidKind.LivingLatex => absorbedMl * 0.05f,
            _ => 0f
        };
    }

    public static bool TryDepositFromPump(Pawn wearer, Pawn partner, InfusedFluidKind kind, float amount, Pawn source)
    {
        if (partner == null || amount <= 0f) return false;
        float added = FluidInfusionUtility.AddFluid(partner, FluidInfusionChamber.Bladder, kind, amount, source);
        return added > 0f;
    }

    /// <summary>互绑完全乳胶体互挂对方活性乳胶袋：共鸣 ×2 + 跨房微量饱腹。</summary>
    static readonly Dictionary<int, int> LastResonanceTick = new();

    public static void TickMutualLatexBagResonance(Pawn pawn, int rareTicks)
    {
        if (pawn == null) return;
        int nowTick = Find.TickManager?.TicksGame ?? 0;
        if (LastResonanceTick.TryGetValue(pawn.thingIDNumber, out int last) && last == nowTick) return;
        LastResonanceTick[pawn.thingIDNumber] = nowTick;
        if (!LatexDualResonanceHelper.TryGetMutualPartner(pawn, out Pawn partner, out _, out _)) return;
        if (pawn.Map == null || partner.Map != pawn.Map) return;
        if (!FluidInfusionUtility.IsFullyAssimilated(pawn) || !FluidInfusionUtility.IsFullyAssimilated(partner)) return;
        if (!HangingPartnerLatexBag(pawn, partner) || !HangingPartnerLatexBag(partner, pawn)) return;

        // 13.4：互挂乳胶袋仅沉积共振/同化加速池，不再绕过物理路线重复支取饱食度
        float scale = Mathf.Max(1f, rareTicks / 250f);
        GameComponent_LatexResonancePool.Current?.DepositFluidNutrition(pawn, 0.004f * scale * 2f);
    }

    public static bool BothHangingPartnerLatexBags(Pawn pawn)
    {
        if (!LatexDualResonanceHelper.TryGetMutualPartner(pawn, out Pawn partner, out _, out _)) return false;
        return HangingPartnerLatexBag(pawn, partner) && HangingPartnerLatexBag(partner, pawn);
    }

    static bool HangingPartnerLatexBag(Pawn pawn, Pawn partner)
    {
        if (!CatheterUtility.IsFlowPathActive(pawn, out var hang) || hang != BagHangPosition.HighInfuse) return false;
        if (!CatheterUtility.TryGetActiveCatheter(pawn, out _, out _, out Thing bagThing, out _)) return false;
        Comp_SterileBag bag = bagThing?.TryGetComp<Comp_SterileBag>();
        if (bag == null || bag.IsEmpty || bag.SourceProducer != partner) return false;
        var list = bag.EntriesForProducerPurge;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null && list[i].amount > 0.0001f && list[i].kind == InfusedFluidKind.LivingLatex)
                return true;
        }
        return false;
    }

    static void ScanMap(Map map)
    {
        if (map?.mapPawns?.AllPawnsSpawned == null) return;
        List<Pawn> candidates = new();
        var spawned = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < spawned.Count; i++)
        {
            Pawn p = spawned[i];
            if (p == null || p.Dead || p.RaceProps?.Humanlike != true) continue;
            if (IsAutoLinkPaused(p)) continue;
            if (!CatheterUtility.TryGetActiveCatheter(p, out _, out _, out _, out _)) continue;
            if (LatexDualResonanceHelper.GetMutualTier(p, out Pawn partner, out _) == LatexMutualTier.None || partner == null)
                continue;
            if (p.Drafted || IsBusyCritical(p)) continue;
            candidates.Add(p);
        }

        HashSet<int> paired = new();
        for (int i = 0; i < candidates.Count; i++)
        {
            Pawn a = candidates[i];
            if (paired.Contains(a.thingIDNumber)) continue;
            if (LatexDualResonanceHelper.GetMutualTier(a, out Pawn b, out _) == LatexMutualTier.None || b == null) continue;
            if (paired.Contains(b.thingIDNumber)) continue;
            if (!candidates.Contains(b)) continue;
            if (!CanLinkTier(a, b, out _)) continue;
            if (!CanRoomLink(a, b)) continue;
            if (IsBusyCritical(b) || b.Drafted) continue;

            bool wasLinked = ActiveLinks.ContainsKey(a.thingIDNumber) || ActiveLinks.ContainsKey(b.thingIDNumber);
            PrepareForLink(a);
            PrepareForLink(b);
            ActiveLinks[a.thingIDNumber] = b.thingIDNumber;
            ActiveLinks[b.thingIDNumber] = a.thingIDNumber;
            paired.Add(a.thingIDNumber);
            paired.Add(b.thingIDNumber);
            if (!wasLinked)
                MilkCum.Milk.SiblingBond.SiblingBondCatheterHelper.NotifyLinkRestored(a, b);
        }

        List<int> drop = null;
        int nowTick = Find.TickManager?.TicksGame ?? 0;
        foreach (var kv in ActiveLinks)
        {
            Pawn p = FindPawnById(kv.Key);
            Pawn o = FindPawnById(kv.Value);
            bool sameBed = p != null && o != null && p.CurrentBed() != null && p.CurrentBed() == o.CurrentBed();
            bool urethraMastered = p != null && o != null
                && (((MilkCum.Milk.Cultivation.BioTaijiResonanceSystem.GetOrificeMastery(p)
                    | MilkCum.Milk.Cultivation.BioTaijiResonanceSystem.GetOrificeMastery(o))
                    & MilkCum.Milk.Data.OrificeMasteryFlags.Urethra) != 0);
            int maxDistSq = urethraMastered ? 324 : 100; // 18 格（尿道完满）或 10 格
            bool stretchedOut = p != null && o != null && p.Map == o.Map && !sameBed
                && p.Position.DistanceToSquared(o.Position) > maxDistSq;
            bool roomLost = p == null || o == null || p.Map != o.Map || !CanRoomLink(p, o) || stretchedOut;
            bool stillMutual = p != null && o != null && CanLinkTier(p, o, out _);
            bool bad = roomLost
                || IsAutoLinkPaused(p) || IsAutoLinkPaused(o)
                || CatheterUtility.IsBuiltInHiddenByOpenUrethra(p) || CatheterUtility.IsBuiltInHiddenByOpenUrethra(o)
                || !CatheterUtility.TryGetActiveCatheter(p, out bool v1, out _, out _, out _) || !v1
                || !CatheterUtility.TryGetActiveCatheter(o, out bool v2, out _, out _, out _) || !v2
                || !stillMutual;
            if (bad)
            {
                if (stretchedOut && p != null && o != null && !p.Drafted && !o.Drafted && kv.Key < kv.Value)
                {
                    if (!LastStretchMsgTick.TryGetValue(p.thingIDNumber, out int lm) || nowTick - lm >= 5000)
                    {
                        LastStretchMsgTick[p.thingIDNumber] = nowTick;
                        Messages.Message("MilkCum.CatheterLinkStretchDetach".Translate(p.LabelShort, o.LabelShort), p, MessageTypeDefOf.SilentInput, false);
                    }
                }
                drop ??= new List<int>();
                drop.Add(kv.Key);
            }
        }
        if (drop != null)
        {
            for (int i = 0; i < drop.Count; i++)
            {
                int id = drop[i];
                Pawn p = FindPawnById(id);
                Pawn o = ActiveLinks.TryGetValue(id, out int other) ? FindPawnById(other) : null;
                if (p != null && o != null)
                {
                    bool busy = p.Drafted || o.Drafted || IsBusyCritical(p) || IsBusyCritical(o);
                    MilkCum.Milk.SiblingBond.SiblingBondCatheterHelper.NotifyLinkEnded(p, o, busy);
                }
                if (ActiveLinks.TryGetValue(id, out other))
                    ActiveLinks.Remove(other);
                ActiveLinks.Remove(id);
            }
        }
    }

    static bool IsBusyCritical(Pawn p)
    {
        if (p?.CurJob?.def == null) return false;
        string n = p.CurJob.def.defName ?? "";
        if (n.IndexOf("BeatFire", System.StringComparison.Ordinal) >= 0
            || n.IndexOf("Extinguish", System.StringComparison.Ordinal) >= 0
            || n.IndexOf("Rescue", System.StringComparison.Ordinal) >= 0
            || n.IndexOf("TendPatient", System.StringComparison.Ordinal) >= 0
            || n.IndexOf("Attack", System.StringComparison.Ordinal) >= 0)
            return true;
        if (p.Downed && p.health?.HasHediffsNeedingTend() == true) return true;
        if (p.needs?.food != null && p.needs.food.Starving) return true;
        return false;
    }

    static bool CanRoomLink(Pawn a, Pawn b)
    {
        if (a?.Map == null || b?.Map == null || a.Map != b.Map) return false;
        // 同床：室内外都保持对连；仅不同床且有一方户外才断开
        Building_Bed bedA = a.CurrentBed();
        Building_Bed bedB = b.CurrentBed();
        if (bedA != null && bedA == bedB)
            return true;

        Room ra = a.GetRoom();
        Room rb = b.GetRoom();
        if (ra == null || rb == null || ra != rb) return false;
        if (ra.PsychologicallyOutdoors || rb.PsychologicallyOutdoors) return false;
        return true;
    }

    public static bool BothOnLatexBed(Pawn a, Pawn b)
    {
        if (a == null || b == null) return false;
        Building_Bed bed = a.CurrentBed();
        if (bed == null || bed != b.CurrentBed()) return false;
        return bed is Building_LatexBed
            || (bed.def?.defName != null && bed.def.defName.IndexOf("Latex", System.StringComparison.OrdinalIgnoreCase) >= 0);
    }

    static bool IsEatingOrRecreating(Pawn p)
    {
        JobDef d = p?.CurJobDef;
        if (d == null) return false;
        if (d == JobDefOf.Ingest) return true;
        return d.joyKind != null;
    }

    static bool CanLinkTier(Pawn a, Pawn b, out bool isNeural)
    {
        isNeural = false;
        if (LatexDualResonanceHelper.TryGetMutualPartner(a, out Pawn mp, out _, out _) && mp == b)
        {
            isNeural = true;
            return true;
        }
        // 一档（实体互绑）：仅同床时支持手动/自动对连
        Building_Bed bedA = a.CurrentBed();
        if (bedA != null && bedA == b.CurrentBed()
            && LatexDualResonanceHelper.TryGetPhysicalMutualPartner(a, out Pawn pp) && pp == b)
            return true;
        return false;
    }

    static void PrepareForLink(Pawn pawn)
    {
        Thing bag = CatheterUtility.TryDetachBag(pawn, byKeyholder: true);
        if (bag != null && !bag.Destroyed)
        {
            if (pawn.inventory?.innerContainer == null
                || !pawn.inventory.innerContainer.TryAdd(bag, canMergeWithExistingStacks: false))
            {
                if (pawn.Map != null)
                    GenPlace.TryPlaceThing(bag, pawn.Position, pawn.Map, ThingPlaceMode.Near);
                else
                    bag.Destroy();
            }
        }
        CatheterUtility.TrySetValve(pawn, open: true, byKeyholder: true);
        CatheterUtility.TrySetHang(pawn, BagHangPosition.None, byKeyholder: true);
    }


    static void TryCompanionshipMood(Pawn p)
    {
        if (p?.needs?.mood?.thoughts?.memories == null) return;
        if (MilkCum.Core.MilkCumDefOf.MilkCum_CatheterLinkCompanionship == null) return;
        p.needs.mood.thoughts.memories.TryGainMemory(MilkCum.Core.MilkCumDefOf.MilkCum_CatheterLinkCompanionship);
    }
    public static void ClearLink(Pawn pawn)
    {
        if (pawn == null) return;
        if (ActiveLinks.TryGetValue(pawn.thingIDNumber, out int other))
            ActiveLinks.Remove(other);
        ActiveLinks.Remove(pawn.thingIDNumber);
    }

    
    /// <summary>清空全部按 thingIDNumber 记录的静态对连状态。</summary>
    public static void ClearAllLinkState()
    {
        ActiveLinks.Clear();
        PairFlowModes.Clear();
        LastStretchMsgTick.Clear();
        AutoLinkPaused.Clear();
        LinkTicksAccum.Clear();
        LastLinkedTick.Clear();
        LinkSessionTicks.Clear();
        LastAwake.Clear();
        LastWakeNudgeTick.Clear();
        PawnById.Clear();
        LastLinkTick.Clear();
        LastResonanceTick.Clear();
        _lastScanTick = -999;
    }

    public static void ExposeLinkState()
    {
        // 读档时先整体清空，再按存档内容重新填入
        if (Scribe.mode == LoadSaveMode.LoadingVars)
            ClearAllLinkState();

        List<int> lastKeys = LastLinkedTick.Keys.ToList();
        List<int> lastVals = lastKeys.Select(k => LastLinkedTick[k]).ToList();
        Scribe_Collections.Look(ref lastKeys, "MilkCum.CatheterLinkLastKeys", LookMode.Value);
        Scribe_Collections.Look(ref lastVals, "MilkCum.CatheterLinkLastVals", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            LastLinkedTick.Clear();
            if (lastKeys != null && lastVals != null)
            {
                int n = Math.Min(lastKeys.Count, lastVals.Count);
                for (int i = 0; i < n; i++)
                    LastLinkedTick[lastKeys[i]] = lastVals[i];
            }
        }

        List<int> linkKeys = ActiveLinks.Keys.ToList();
        List<int> linkVals = linkKeys.Select(k => ActiveLinks[k]).ToList();
        Scribe_Collections.Look(ref linkKeys, "MilkCum.CatheterLinkKeys", LookMode.Value);
        Scribe_Collections.Look(ref linkVals, "MilkCum.CatheterLinkVals", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            ActiveLinks.Clear();
            if (linkKeys != null && linkVals != null)
            {
                int n = Math.Min(linkKeys.Count, linkVals.Count);
                for (int i = 0; i < n; i++)
                    ActiveLinks[linkKeys[i]] = linkVals[i];
            }
        }

        List<int> paused = AutoLinkPaused.ToList();
        Scribe_Collections.Look(ref paused, "MilkCum.CatheterLinkPaused", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            AutoLinkPaused.Clear();
            if (paused != null)
                for (int i = 0; i < paused.Count; i++)
                    AutoLinkPaused.Add(paused[i]);
        }

        List<long> flowKeys = PairFlowModes.Keys.ToList();
        List<int> flowVals = flowKeys.Select(k => (int)PairFlowModes[k]).ToList();
        Scribe_Collections.Look(ref flowKeys, "MilkCum.CatheterLinkFlowKeys", LookMode.Value);
        Scribe_Collections.Look(ref flowVals, "MilkCum.CatheterLinkFlowVals", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            PairFlowModes.Clear();
            if (flowKeys != null && flowVals != null)
            {
                int n = Math.Min(flowKeys.Count, flowVals.Count);
                for (int i = 0; i < n; i++)
                    PairFlowModes[flowKeys[i]] = (CatheterLinkFlowMode)flowVals[i];
            }
        }

        List<int> dayKeys = LinkTicksAccum.Keys.ToList();
        List<int> dayVals = dayKeys.Select(k => LinkTicksAccum[k]).ToList();
        Scribe_Collections.Look(ref dayKeys, "MilkCum.CatheterLinkDayKeys", LookMode.Value);
        Scribe_Collections.Look(ref dayVals, "MilkCum.CatheterLinkDayVals", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            LinkTicksAccum.Clear();
            if (dayKeys != null && dayVals != null)
            {
                int n = Math.Min(dayKeys.Count, dayVals.Count);
                for (int i = 0; i < n; i++)
                    LinkTicksAccum[dayKeys[i]] = dayVals[i];
            }
        }
    }

    static void RebuildPawnIndex()
    {
        PawnById.Clear();
        List<Map> maps = Find.Maps;
        if (maps != null)
        {
            for (int m = 0; m < maps.Count; m++)
            {
                var pawns = maps[m]?.mapPawns?.AllPawns;
                if (pawns == null) continue;
                for (int i = 0; i < pawns.Count; i++)
                {
                    Pawn p = pawns[i];
                    if (p != null) PawnById[p.thingIDNumber] = p;
                }
            }
        }
        List<Pawn> world = Find.WorldPawns?.AllPawnsAlive;
        if (world == null) return;
        for (int i = 0; i < world.Count; i++)
        {
            Pawn p = world[i];
            if (p != null) PawnById[p.thingIDNumber] = p;
        }
    }

    static void PruneStaleIds()
    {
        PruneDict(LinkTicksAccum);
        PruneDict(LastLinkedTick);
        PruneDict(LastWakeNudgeTick);
        PruneDict(LinkSessionTicks);
        PruneBoolDict(LastAwake);
        if (AutoLinkPaused.Count > 0)
        {
            List<int> drop = null;
            foreach (int id in AutoLinkPaused)
                if (!PawnById.ContainsKey(id))
                    (drop ??= new List<int>()).Add(id);
            if (drop != null)
                for (int i = 0; i < drop.Count; i++)
                    AutoLinkPaused.Remove(drop[i]);
        }
    }

    static void PruneDict(Dictionary<int, int> dict)
    {
        if (dict == null || dict.Count == 0) return;
        List<int> drop = null;
        foreach (var kv in dict)
            if (!PawnById.ContainsKey(kv.Key))
                (drop ??= new List<int>()).Add(kv.Key);
        if (drop == null) return;
        for (int i = 0; i < drop.Count; i++)
            dict.Remove(drop[i]);
    }

    static void PruneBoolDict(Dictionary<int, bool> dict)
    {
        if (dict == null || dict.Count == 0) return;
        List<int> drop = null;
        foreach (var kv in dict)
            if (!PawnById.ContainsKey(kv.Key))
                (drop ??= new List<int>()).Add(kv.Key);
        if (drop == null) return;
        for (int i = 0; i < drop.Count; i++)
            dict.Remove(drop[i]);
    }

    static Pawn FindPawnById(int id)
    {
        if (PawnById.TryGetValue(id, out Pawn cached) && cached != null && !cached.Dead)
            return cached;
        RebuildPawnIndex();
        return PawnById.TryGetValue(id, out Pawn p) ? p : null;
    }
}

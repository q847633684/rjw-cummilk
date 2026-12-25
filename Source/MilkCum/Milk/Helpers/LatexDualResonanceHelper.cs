using System;
using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.RJW;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

public enum LatexMutualTier : byte
{
    None = 0,
    PhysicalMutual = 1,
    NeuralResonance = 2,
}

public struct LatexResonanceStatus
{
    public bool HasDirect;
    public bool IsMutual;
    public Pawn Partner;
    public Apparel BoundSuit;
    public bool SameMapAlive;
    public bool InRange;
    public bool SameBed;
    public int DistCells;
}

/// <summary>
/// 互绑双修共享共鸣池（按规范化 ID 对存储，1 营养 = 1 精华，封顶 6.0 防无限囤积）。
/// </summary>
public class GameComponent_LatexResonancePool : GameComponent
{
    const float MaxPoolPerPair = 6.0f;

    Dictionary<long, float> pairPool = new();

    public GameComponent_LatexResonancePool(Game game) : base()
    {
    }

    public static GameComponent_LatexResonancePool Current
        => Verse.Current.Game?.GetComponent<GameComponent_LatexResonancePool>();

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref pairPool, "MilkCum.LatexResonancePairPool", LookMode.Value, LookMode.Value);
        pairPool ??= new Dictionary<long, float>();
    }

    static long PairKey(Pawn a, Pawn b)
    {
        int idA = a.thingIDNumber;
        int idB = b.thingIDNumber;
        int lo = idA < idB ? idA : idB;
        int hi = idA < idB ? idB : idA;
        return ((long)lo << 32) | (uint)hi;
    }

    public void DepositFluidNutrition(Pawn pawn, float nutrition)
    {
        if (pawn == null || nutrition <= 0f) return;
        if (!LatexDualResonanceHelper.TryGetMutualPartner(pawn, out Pawn partner, out _, out _)) return;
        if (!LatexDualResonanceHelper.AreSameMapAlive(pawn, partner)) return;

        long key = PairKey(pawn, partner);
        pairPool.TryGetValue(key, out float cur);
        pairPool[key] = Mathf.Min(MaxPoolPerPair, cur + nutrition);
    }

    public float TakeHalfShare(Pawn a, Pawn b, float maxBudget)
    {
        if (a == null || b == null || maxBudget <= 0f) return 0f;
        long key = PairKey(a, b);
        if (!pairPool.TryGetValue(key, out float cur) || cur <= 0.0001f) return 0f;
        float take = Mathf.Min(maxBudget, cur * 0.5f);
        if (take <= 0.0001f) return 0f;
        float rem = cur - take;
        if (rem <= 0.0001f)
            pairPool.Remove(key);
        else
            pairPool[key] = rem;
        return take;
    }
}

/// <summary>
/// 脑内持钥者 = 产主（单向）与互绑双修（双向）共鸣判定工具。
/// 严格非递归：仅检查直接穿戴的已锁活性/透明/纳米乳胶衣。
/// </summary>
public static class LatexDualResonanceHelper
{
    public const int MaxResonanceRangeCells = 12;
    const int MaxResonanceRangeSq = MaxResonanceRangeCells * MaxResonanceRangeCells;
    public const float DirectAccelMult = 1.20f;
    public const float MutualAccelMult = 1.30f;
    public const float MutualBagResonanceMult = 2.00f;
    public const float StageResonanceAccelMult = 1.15f;
    public const float MutualBedEssencePerDay = 0.85f;
    public const float MutualSexBurstEssence = 0.85f;
    public const int MutualSexCooldownTicks = 60000;
    public const int StageResonanceDurationTicks = 150000;
    public const int AfterglowDurationTicks = 30000;
    public const float MutualFeedNeedThreshold = 0.35f;
    public const float MutualFeedDonorMinFood = 0.55f;

    public static bool AreSameMapAlive(Pawn a, Pawn b)
        => a != null && b != null && a != b
            && !a.Dead && !b.Dead && !a.Destroyed && !b.Destroyed
            && a.Spawned && b.Spawned && a.Map == b.Map;

    public static bool TryGetDirectBinding(Pawn wearer, out Pawn keyholder, out Apparel boundSuit)
    {
        keyholder = null;
        boundSuit = null;
        if (wearer?.apparel?.WornApparel == null || wearer.Dead || !RjwBondageHelper.Active)
            return false;

        List<Apparel> worn = wearer.apparel.WornApparel;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap == null || ap.TryGetComp<Comp_LivingLatexSuit>() == null) continue;
            Comp_LockableApparel lockComp = ap.TryGetComp<Comp_LockableApparel>();
            if (lockComp == null || !lockComp.IsLocked) continue;

            Pawn prod = ap.TryGetComp<CompShowProducer>()?.producer;
            if (prod == null || prod == wearer || prod.Dead || prod.Destroyed) continue;
            if (!NeuralKeyringUtility.HasKey(prod, lockComp.LockKey)) continue;

            keyholder = prod;
            boundSuit = ap;
            return true;
        }
        return false;
    }

    public static bool TryGetMutualPartner(Pawn a, out Pawn b, out Apparel suitA, out Apparel suitB)
    {
        b = null;
        suitA = null;
        suitB = null;
        if (!TryGetDirectBinding(a, out Pawn holder, out suitA)) return false;
        if (!TryGetDirectBinding(holder, out Pawn back, out suitB)) return false;
        if (back != a) return false;
        b = holder;
        return true;
    }

    public static LatexResonanceStatus GetResonanceStatus(Pawn pawn)
    {
        LatexResonanceStatus status = default;
        if (!TryGetDirectBinding(pawn, out Pawn partner, out Apparel suit))
            return status;

        status.HasDirect = true;
        status.Partner = partner;
        status.BoundSuit = suit;

        if (TryGetDirectBinding(partner, out Pawn back, out _) && back == pawn)
            status.IsMutual = true;

        if (AreSameMapAlive(pawn, partner))
        {
            status.SameMapAlive = true;
            Building_Bed bedA = pawn.CurrentBed();
            status.SameBed = bedA != null && bedA == partner.CurrentBed();
            int distSq = pawn.Position.DistanceToSquared(partner.Position);
            status.DistCells = Mathf.RoundToInt(Mathf.Sqrt(distSq));
            status.InRange = status.SameBed || distSq <= MaxResonanceRangeSq;
        }
        return status;
    }

    public static string BuildInspectLine(Pawn wearer, Apparel forSuit)
    {
        if (wearer == null || forSuit == null) return null;
        LatexResonanceStatus status = GetResonanceStatus(wearer);
        if (!status.HasDirect || status.BoundSuit != forSuit || status.Partner == null)
            return null;

        string name = status.Partner.LabelShort;
        if (status.IsMutual)
        {
            if (status.SameBed)
                return "MilkCum.DualResonance.InspectMutualBed".Translate(name);
            if (status.InRange)
                return "MilkCum.DualResonance.InspectMutualActive".Translate(name, status.DistCells);
            return "MilkCum.DualResonance.InspectMutualOutOfRange".Translate(name);
        }

        if (status.InRange)
            return "MilkCum.DualResonance.InspectDirectActive".Translate(name, status.DistCells);
        return "MilkCum.DualResonance.InspectDirectOutOfRange".Translate(name);
    }

    /// <summary>
    /// 13.4 已废除直接转饱食度的「互哺导流」，所有液体一律走物理路线（导管/无菌袋灌入对方腔室 → 腔室吸收加饱食度）。
    /// 保留方法签名以便外部调用点平滑退场。
    /// </summary>
    public static bool TryDivertMutualFeeding(Pawn donor, float rawNutrition) => false;

    public static void OnIntimateInteraction(Pawn a, Pawn b)
    {
        if (!AreSameMapAlive(a, b)) return;
        if (!TryGetMutualPartner(a, out Pawn p, out Apparel suitA, out Apparel suitB) || p != b)
            return;

        bool burstA = TriggerSexBurstForOne(a, b, suitA);
        bool burstB = TriggerSexBurstForOne(b, a, suitB);
        if (burstA)
            GameComponent_LatexResonancePool.Current?.DepositFluidNutrition(a, 0.20f);
        if (burstB)
            GameComponent_LatexResonancePool.Current?.DepositFluidNutrition(b, 0.20f);
    }

    static bool TriggerSexBurstForOne(Pawn target, Pawn partner, Apparel suit)
    {
        if (target == null || partner == null || Find.TickManager == null) return false;
        LivingLatexLineage lineage = suit?.TryGetComp<Comp_LivingLatexSuit>()?.lineage ?? LivingLatexLineage.None;
        HediffComp_LatexAssimilation ctrl = LatexAssimilationSystem.GetOrCreateController(target, partner, lineage);
        if (ctrl == null) return false;

        int now = Find.TickManager.TicksGame;
        if (now - ctrl.lastMutualSexBurstTick < MutualSexCooldownTicks) return false;
        ctrl.lastMutualSexBurstTick = now;

        if (ctrl.cachedIsFullyAssimilated)
        {
            LatexCommonUtil.ApplyTimedHediff(target, MilkCumDefOf.MilkCum_LatexMutualAfterglow, AfterglowDurationTicks);
            return true;
        }

        LatexAssimilationSystem.AdvanceActiveLayer(target, ctrl, MutualSexBurstEssence, consumeFluid: null);
        LatexAssimilationSystem.RefreshControllerState(target, ctrl);
        return true;
    }

    public static void OnPartnerStageTransition(Pawn transitionedPawn)
    {
        if (transitionedPawn == null) return;
        if (!TryGetMutualPartner(transitionedPawn, out Pawn partner, out _, out _)) return;
        if (!AreSameMapAlive(transitionedPawn, partner)) return;
        LatexCommonUtil.ApplyTimedHediff(partner, MilkCumDefOf.MilkCum_LatexStageResonance, StageResonanceDurationTicks);
    }

    // === 两档互绑判定（一档：实体互持锁钥；二档：活体衣 + 神经钥匙环） ===

    public static bool TryGetPhysicalMutualPartner(Pawn a, out Pawn b)
    {
        b = null;
        if (a == null || a.Dead || a.Destroyed || a.RaceProps?.Humanlike != true) return false;
        if (!AccessGate.HasRelevantLock(a)) return false;
        var mapPawns = a.Map?.mapPawns?.AllPawnsSpawned;
        if (mapPawns == null) return false;
        for (int i = 0; i < mapPawns.Count; i++)
        {
            Pawn cand = mapPawns[i];
            if (cand == null || cand == a || cand.Dead || cand.Destroyed || cand.RaceProps?.Humanlike != true) continue;
            if (!cand.IsColonist && !cand.IsPrisonerOfColony && !cand.IsSlaveOfColony) continue;
            if (!AccessGate.HasRelevantLock(cand)) continue;
            if (AccessGate.IsKeyholderFor(a, cand) && AccessGate.IsKeyholderFor(cand, a))
            {
                b = cand;
                return true;
            }
        }
        return false;
    }

    public static LatexMutualTier GetMutualTier(Pawn pawn, out Pawn partner, out string nextStepKey)
    {
        partner = null;
        nextStepKey = null;
        if (pawn == null || pawn.Dead) return LatexMutualTier.None;
        if (TryGetMutualPartner(pawn, out partner, out _, out _) && partner != null)
            return LatexMutualTier.NeuralResonance;
        if (TryGetPhysicalMutualPartner(pawn, out partner) && partner != null)
        {
            nextStepKey = "MilkCum.MutualNextTierHint";
            return LatexMutualTier.PhysicalMutual;
        }
        return LatexMutualTier.None;
    }

    // === 互锁死锁应急维生协议 ===

    const int EmergencyOffMapTicks = 60000; // 1 游戏日
    const int EmergencyMsgCooldownTicks = 60000;
    const int DualSympatheticCooldownTicks = 600;

    static readonly Dictionary<int, int> LastPartnerSeenOnMapTick = new();
    static readonly Dictionary<int, int> LastEmergencyMsgTick = new();
    static readonly Dictionary<int, int> LastDualSympatheticTick = new();

    public static void ClearEmergencyState()
    {
        LastPartnerSeenOnMapTick.Clear();
        LastEmergencyMsgTick.Clear();
        LastDualSympatheticTick.Clear();
    }

    public static void TickMutualEmergencyLifeSupport()
    {
        if (Current.Game == null || Find.TickManager == null || Find.Maps == null) return;
        int now = Find.TickManager.TicksGame;

        for (int m = 0; m < Find.Maps.Count; m++)
        {
            var spawned = Find.Maps[m]?.mapPawns?.AllPawnsSpawned;
            if (spawned == null) continue;
            for (int i = 0; i < spawned.Count; i++)
            {
                Pawn wearer = spawned[i];
                if (wearer == null || wearer.Dead || wearer.RaceProps?.Humanlike != true) continue;
                if (wearer.apparel?.WornApparel == null) continue;

                Pawn partner = null;
                if (TryGetMutualPartner(wearer, out Pawn mp, out _, out _) && mp != null)
                    partner = mp;
                else if (TryGetDirectBinding(wearer, out Pawn dp, out _) && dp != null)
                    partner = dp;
                else if (TryGetPhysicalMutualPartner(wearer, out Pawn pp) && pp != null)
                    partner = pp;
                if (partner == null) continue;

                if (partner.Dead || partner.Destroyed)
                {
                    ApplyEmergencyPartnerDead(wearer, partner, now);
                    continue;
                }

                if (partner.Spawned && partner.Map == wearer.Map)
                {
                    LastPartnerSeenOnMapTick[wearer.thingIDNumber] = now;
                    if (!partner.Downed && (partner.health?.capacities?.CapableOf(PawnCapacityDefOf.Consciousness) ?? true))
                        continue;
                    ApplyEmergencyLifeSupport(wearer, partner, now);
                }
                else
                {
                    if (!LastPartnerSeenOnMapTick.TryGetValue(wearer.thingIDNumber, out int seenTick))
                    {
                        LastPartnerSeenOnMapTick[wearer.thingIDNumber] = now;
                        continue;
                    }
                    if (now - seenTick >= EmergencyOffMapTicks)
                        ApplyEmergencyLifeSupport(wearer, partner, now);
                }
            }
        }
    }

    static void ApplyEmergencyPartnerDead(Pawn wearer, Pawn partner, int now)
    {
        bool changed = false;
        var worn = wearer.apparel?.WornApparel;
        if (worn != null)
        {
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel ap = worn[i];
                if (ap == null) continue;
                Comp_LockableApparel lc = ap.TryGetComp<Comp_LockableApparel>();
                if (lc != null && lc.IsLocked && (lc.LockProducer == partner || ap.TryGetComp<CompShowProducer>()?.producer == partner))
                {
                    lc.UnlockAndReturnLock(wearer, usedPhysicalKey: null, dropApparel: false, allowNeuralKey: true);
                    changed = true;
                }
            }
        }
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(wearer);
        if (nano != null)
        {
            if (nano.HoodLocked || !nano.OpenMouth)
            {
                nano.SetOpenMouth(true, byKeyholder: true);
                changed = true;
            }
            if (nano.BreastPumpMode == NanoPumpMode.Forced)
            {
                nano.SetBreastPumpMode(NanoPumpMode.Off, byKeyholder: true);
                changed = true;
            }
            if (nano.GenitalPumpMode == NanoPumpMode.Forced)
            {
                nano.SetGenitalPumpMode(NanoPumpMode.Off, byKeyholder: true);
                changed = true;
            }
        }
        if (changed && CanSendEmergencyMessage(wearer, now))
            Messages.Message("MilkCum.MutualEmergencyPartnerDead".Translate(wearer.LabelShort, partner.LabelShort), wearer, MessageTypeDefOf.CautionInput, false);
    }

    static void ApplyEmergencyLifeSupport(Pawn wearer, Pawn partner, int now)
    {
        bool changed = false;
        float food01 = wearer.needs?.food?.CurLevelPercentage ?? 1f;
        float rest01 = wearer.needs?.rest?.CurLevelPercentage ?? 1f;
        bool severe = food01 < 0.25f || rest01 < 0.20f;

        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(wearer);
        if (nano != null)
        {
            if (food01 < 0.35f && !nano.OpenMouth && nano.HoodForm != NanoHoodForm.None)
            {
                nano.SetOpenMouth(true, byKeyholder: true);
                changed = true;
            }
            if (nano.BreastPumpMode == NanoPumpMode.Forced)
            {
                nano.SetBreastPumpMode(severe ? NanoPumpMode.Off : NanoPumpMode.Basic, byKeyholder: true);
                changed = true;
            }
            if (nano.GenitalPumpMode == NanoPumpMode.Forced)
            {
                nano.SetGenitalPumpMode(severe ? NanoPumpMode.Off : NanoPumpMode.Basic, byKeyholder: true);
                changed = true;
            }
        }

        if (wearer.apparel?.WornApparel != null)
        {
            for (int i = 0; i < wearer.apparel.WornApparel.Count; i++)
            {
                Apparel ap = wearer.apparel.WornApparel[i];
                if (ap == null || NanoBodysuitUtility.IsNanoSuit(ap)) continue;
                var bp = ap.TryGetComp<Comp_PortableBreastPump>();
                if (bp != null && bp.AutoPump && bp.ForcedMode)
                {
                    bp.SetForcedMode(false);
                    if (severe) bp.SetAutoPump(false);
                    changed = true;
                }
                var gp = ap.TryGetComp<Comp_PortableGenitalPumpBase>();
                if (gp != null && gp.AutoPump && gp.ForcedMode)
                {
                    gp.SetForcedMode(false);
                    if (severe) gp.SetAutoPump(false);
                    changed = true;
                }
            }
        }

        if (changed && CanSendEmergencyMessage(wearer, now))
            Messages.Message("MilkCum.MutualEmergencyLifeSupport".Translate(wearer.LabelShort, partner.LabelShort), wearer, MessageTypeDefOf.NeutralEvent, false);
    }

    static bool CanSendEmergencyMessage(Pawn wearer, int now)
    {
        if (LastEmergencyMsgTick.TryGetValue(wearer.thingIDNumber, out int last) && now - last < EmergencyMsgCooldownTicks)
            return false;
        LastEmergencyMsgTick[wearer.thingIDNumber] = now;
        return true;
    }

    // === 双人交感共鸣（喷乳 / 高潮联动） ===

    static bool TryGetSympatheticPartner(Pawn source, out Pawn partner)
    {
        partner = null;
        if (source == null || source.Dead || !source.Spawned || Find.TickManager == null) return false;
        int now = Find.TickManager.TicksGame;
        if (LastDualSympatheticTick.TryGetValue(source.thingIDNumber, out int last) && now - last < DualSympatheticCooldownTicks)
            return false;

        if (GetMutualTier(source, out partner, out _) == LatexMutualTier.None || partner == null)
            return false;
        if (!AreSameMapAlive(source, partner)) return false;

        bool linked = MilkCum.Milk.Fluids.CatheterLinkUtility.TryGetActiveLink(source, out Pawn lp) && lp == partner;
        int distSq = source.Position.DistanceToSquared(partner.Position);
        if (!linked && distSq > MaxResonanceRangeSq) return false;

        LastDualSympatheticTick[source.thingIDNumber] = now;
        return true;
    }

    public static void NotifyDualSympatheticLetdown(Pawn source, float stimulusMult)
    {
        if (!TryGetSympatheticPartner(source, out Pawn partner)) return;
        var pLact = partner.LactatingHediffComp();
        if (pLact != null)
        {
            pLact.NotifySuckStimulus(Mathf.Clamp(stimulusMult * 0.025f, 0.005f, 0.04f));
            var milk = partner.CompMilkCumMilkable();
            var entries = milk?.OpBreastPoolEntries();
            if (entries != null)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    if (!string.IsNullOrEmpty(entries[i].Key))
                        pLact.AddLetdownReflexStimulus(entries[i].Key, stimulusMult * 0.25f);
                }
            }
        }
        if (partner.needs?.joy != null)
            partner.needs.joy.CurLevel = Mathf.Min(partner.needs.joy.MaxLevel, partner.needs.joy.CurLevel + 0.02f);
        try
        {
            if (partner.Spawned && partner.Map != null)
                FleckMaker.ThrowMetaIcon(partner.Position, partner.Map, FleckDefOf.Heart);
        }
        catch { }
    }

    public static void NotifyDualSympatheticOrgasm(Pawn source)
    {
        if (!TryGetSympatheticPartner(source, out Pawn partner)) return;
        if (partner.needs?.joy != null)
            partner.needs.joy.CurLevel = Mathf.Min(partner.needs.joy.MaxLevel, partner.needs.joy.CurLevel + 0.04f);
        if (partner.health?.hediffSet != null && MilkCumDefOf.MilkCum_GenitalPenisState != null)
        {
            var penisState = partner.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_GenitalPenisState) as Hediff_MilkCumGenitalPenisState;
            if (penisState != null && penisState.refractoryUntilTick > 0)
                penisState.refractoryUntilTick = Math.Max(0, penisState.refractoryUntilTick - 600);
        }
        try
        {
            if (partner.Spawned && partner.Map != null)
                FleckMaker.ThrowMetaIcon(partner.Position, partner.Map, FleckDefOf.Heart);
        }
        catch { }
    }
}

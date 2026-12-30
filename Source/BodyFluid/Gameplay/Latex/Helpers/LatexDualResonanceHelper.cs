using System;
using System.Collections.Generic;
using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Latex;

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
        Scribe_Collections.Look(ref pairPool, "BodyFluid.LatexResonancePairPool", LookMode.Value, LookMode.Value);
        pairPool ??= new Dictionary<long, float>();
    }

    static long PairKey(Pawn a, Pawn b)
        => BodyFluid.Bond.SiblingBondUtility.GetPairKey(a, b);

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
    public const float MutualBagResonanceMult = 2.00f;
    public const float StageResonanceAccelMult = 1.15f;
    public const float MutualSexBurstEssence = 0.85f;
    public const int MutualSexCooldownTicks = 60000;
    public const int StageResonanceDurationTicks = 150000;
    public const int AfterglowDurationTicks = 30000;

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

            Pawn prod = ap.TryGetComp<Comp_ShowProducer>()?.producer;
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
                return "BodyFluid.DualResonance.InspectMutualBed".Translate(name);
            if (status.InRange)
                return "BodyFluid.DualResonance.InspectMutualActive".Translate(name, status.DistCells);
            return "BodyFluid.DualResonance.InspectMutualOutOfRange".Translate(name);
        }

        if (status.InRange)
            return "BodyFluid.DualResonance.InspectDirectActive".Translate(name, status.DistCells);
        return "BodyFluid.DualResonance.InspectDirectOutOfRange".Translate(name);
    }

    public static void OnIntimateInteraction(Pawn a, Pawn b)
    {
        // 4.6 伴侣温和互动/释放清除腺体郁结并转为舒缓增益
        a?.GetAnatomyComp()?.RelieveGlandCongestion(grantReliefEvenIfMild: false);
        b?.GetAnatomyComp()?.RelieveGlandCongestion(grantReliefEvenIfMild: false);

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
            LatexCommonUtil.ApplyTimedHediff(target, BodyFluidDefOf.BodyFluid_LatexMutualAfterglow, AfterglowDurationTicks);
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
        LatexCommonUtil.ApplyTimedHediff(partner, BodyFluidDefOf.BodyFluid_LatexStageResonance, StageResonanceDurationTicks);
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
            nextStepKey = "BodyFluid.MutualNextTierHint";
            return LatexMutualTier.PhysicalMutual;
        }
        return LatexMutualTier.None;
    }

    // === 互锁死锁应急维生协议 ===

    const int EmergencyOffMapTicks = 60000; // 1 游戏日
    const int EmergencyMsgCooldownTicks = 60000;
    const int DualSympatheticCooldownTicks = 600;

    static readonly Dictionary<long, int> LastPartnerSeenOnMapTick = new();
    static readonly Dictionary<int, int> LastEmergencyMsgTick = new();
    static readonly Dictionary<int, int> LastDualSympatheticTick = new();
    static readonly List<Pawn> EmergencyPartnersScratch = new();

    public static void ClearEmergencyState()
    {
        LastPartnerSeenOnMapTick.Clear();
        LastEmergencyMsgTick.Clear();
        LastDualSympatheticTick.Clear();
        EmergencyPartnersScratch.Clear();
    }

    static long WearerPartnerKey(Pawn wearer, Pawn partner)
        => ((long)wearer.thingIDNumber << 32) | (uint)partner.thingIDNumber;

    static void CollectEmergencyLockPartners(Pawn wearer, List<Pawn> output)
    {
        output.Clear();
        List<Apparel> worn = wearer?.apparel?.WornApparel;
        if (worn != null)
        {
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel ap = worn[i];
                if (ap == null) continue;
                Comp_LockableApparel lc = ap.TryGetComp<Comp_LockableApparel>();
                if (lc == null || !lc.IsLocked) continue;

                Pawn prod = lc.LockProducer ?? ap.TryGetComp<Comp_ShowProducer>()?.producer;
                if (prod != null && prod != wearer && !output.Contains(prod))
                    output.Add(prod);
            }
        }

        if (output.Count == 0 && TryGetPhysicalMutualPartner(wearer, out Pawn pp) && pp != null)
            output.Add(pp);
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

                CollectEmergencyLockPartners(wearer, EmergencyPartnersScratch);
                if (EmergencyPartnersScratch.Count == 0) continue;

                for (int pIdx = 0; pIdx < EmergencyPartnersScratch.Count; pIdx++)
                {
                    Pawn partner = EmergencyPartnersScratch[pIdx];
                    if (partner == null) continue;

                    long pairKey = WearerPartnerKey(wearer, partner);
                    if (partner.Dead || partner.Destroyed)
                    {
                        LastPartnerSeenOnMapTick.Remove(pairKey);
                        ApplyEmergencyPartnerDead(wearer, partner, now);
                        continue;
                    }

                    if (partner.Spawned && partner.Map == wearer.Map)
                    {
                        LastPartnerSeenOnMapTick[pairKey] = now;
                        if (!partner.Downed && (partner.health?.capacities?.CapableOf(PawnCapacityDefOf.Consciousness) ?? true))
                            continue;
                        ApplyEmergencyLifeSupport(wearer, partner, now);
                    }
                    else
                    {
                        if (!LastPartnerSeenOnMapTick.TryGetValue(pairKey, out int seenTick))
                        {
                            LastPartnerSeenOnMapTick[pairKey] = now;
                            continue;
                        }
                        if (now - seenTick >= EmergencyOffMapTicks)
                            ApplyEmergencyLifeSupport(wearer, partner, now);
                    }
                }
            }
        }
        EmergencyPartnersScratch.Clear();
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
                if (lc != null && lc.IsLocked && (lc.LockProducer == partner || ap.TryGetComp<Comp_ShowProducer>()?.producer == partner))
                {
                    lc.UnlockAndReturnLock(wearer, usedPhysicalKey: null, dropApparel: false, allowNeuralKey: true);
                    changed = true;
                }
                if (!NanoBodysuitUtility.IsNanoSuit(ap))
                {
                    var bp = ap.TryGetComp<Comp_PortableBreastPump>();
                    if (bp != null && bp.ForcedMode)
                    {
                        bp.SetForcedMode(false, byKeyholder: true);
                        changed = true;
                    }
                    var gp = ap.TryGetComp<Comp_PortableGenitalPumpBase>();
                    if (gp != null && gp.ForcedMode)
                    {
                        gp.SetForcedMode(false, byKeyholder: true);
                        changed = true;
                    }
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
            Messages.Message("BodyFluid.MutualEmergencyPartnerDead".Translate(wearer.LabelShort, partner?.LabelShort ?? "?"), wearer, MessageTypeDefOf.CautionInput, false);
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
            Messages.Message("BodyFluid.MutualEmergencyLifeSupport".Translate(wearer.LabelShort, partner.LabelShort), wearer, MessageTypeDefOf.NeutralEvent, false);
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

        bool linked = BodyFluid.Fluids.CatheterLinkUtility.TryGetActiveLink(source, out Pawn lp) && lp == partner;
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
            var milk = partner.Comp_BodyFluidMilkable();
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
        if (partner.health?.hediffSet != null && BodyFluidDefOf.BodyFluid_GenitalPenisState != null)
        {
            var penisState = partner.health.hediffSet.GetFirstHediffOfDef(BodyFluidDefOf.BodyFluid_GenitalPenisState) as Hediff_BodyFluidGenitalPenisState;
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

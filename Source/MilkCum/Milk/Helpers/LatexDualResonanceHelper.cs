using System;
using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.RJW;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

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
    /// 互绑互哺导流（严格营养守恒）：仅当捐方穿包裹态纳米衣、饱食 >55%、对方饱食 <35% 且同图近距时，
    /// 直接按对方胃部同化吸收系数回输并跳过掉落成瓶。
    /// </summary>
    public static bool TryDivertMutualFeeding(Pawn donor, float rawNutrition)
    {
        if (donor == null || rawNutrition <= 0f) return false;
        if (!NanoBodysuitUtility.IsWrapped(donor)) return false;

        Need_Food donorFood = donor.needs?.food;
        if (donorFood == null || donorFood.CurLevelPercentage <= MutualFeedDonorMinFood) return false;

        LatexResonanceStatus status = GetResonanceStatus(donor);
        if (!status.IsMutual || !status.InRange || status.Partner == null) return false;

        Need_Food partnerFood = status.Partner.needs?.food;
        if (partnerFood == null || partnerFood.CurLevelPercentage >= MutualFeedNeedThreshold) return false;

        float gained = rawNutrition * LatexAssimilationSystem.GetFluidNutritionBonusMultiplier(status.Partner);
        partnerFood.CurLevel = Mathf.Min(partnerFood.MaxLevel, partnerFood.CurLevel + gained);
        return true;
    }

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
}

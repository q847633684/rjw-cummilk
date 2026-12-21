using System.Collections.Generic;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Fluids;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.HarmonyPatches;

[HarmonyPatch(typeof(ApparelUtility), nameof(ApparelUtility.CanWearTogether))]
public static class Patch_NanoSuitExclusiveGear_CanWearTogether
{
    public static void Postfix(ThingDef A, ThingDef B, BodyDef body, ref bool __result)
    {
        if (!__result || A == null || B == null) return;
        if (ConflictsWithNanoBuiltIns(A, B) || ConflictsWithNanoBuiltIns(B, A))
            __result = false;
    }

    static bool ConflictsWithNanoBuiltIns(ThingDef nanoCandidate, ThingDef other)
    {
        if (!IsNanoBodysuitDef(nanoCandidate)) return false;
        return IsStandalonePumpOrCatheter(other);
    }

    internal static bool IsNanoBodysuitDef(ThingDef def)
        => def != null && (def == MilkCumDefOf.MilkCum_NanoBodysuit || def.defName == "MilkCum_NanoBodysuit");

    internal static bool IsStandalonePumpOrCatheter(ThingDef def)
    {
        if (def == null) return false;
        string n = def.defName;
        return n == "MilkCum_Catheter"
            || n == "MilkCum_PortableBreastPump"
            || n == "MilkCum_PortableVaginaPump"
            || n == "MilkCum_PortableCumPump";
    }
}

/// <summary>
/// 穿衣入口统一检查：
/// 1. 带产主且已上全息锁的衣服只有产主本人能穿（自己穿或给别人穿都一样）；
/// 2. 给别人穿（ForceTargetWear）时走 ForcedDress 意愿名单；
/// 3. 纳米活体衣与独立泵/导尿管冲突时，先检查全部冲突旧装备的锁权限，任一没权限就拦住穿戴，什么都不拆；
///    允许脱除时，旧装备关联的带液集液袋留在穿戴者背包或穿戴者脚边。
/// </summary>
[HarmonyPatch(typeof(Pawn_ApparelTracker), nameof(Pawn_ApparelTracker.Wear))]
public static class Patch_NanoSuitExclusiveGear_Wear
{
    public static bool Prefix(Pawn_ApparelTracker __instance, Apparel newApparel)
    {
        if (newApparel?.def == null || __instance?.pawn == null) return true;
        Pawn pawn = __instance.pawn;
        Pawn actor = ResolveWearActor(pawn, newApparel, out bool forcedDress);

        // 1. 产主 + 全息锁：只有产主本人
        if (AccessGate.IsProducerHololockedApparel(newApparel, out Pawn producer) && actor != producer)
        {
            Reject(pawn, actor, "MilkCum.WearProducerOnly".Translate(newApparel.LabelCap, producer.LabelShort));
            return false;
        }

        bool addingNano = Patch_NanoSuitExclusiveGear_CanWearTogether.IsNanoBodysuitDef(newApparel.def);
        bool addingExclusive = Patch_NanoSuitExclusiveGear_CanWearTogether.IsStandalonePumpOrCatheter(newApparel.def);

        // 2. 给别人穿：ForcedDress 名单（囚犯/奴隶绕开名单），倒地/昏迷/手术仍须持钥
        if (forcedDress && actor != null && actor != pawn)
        {
            bool genital = addingNano || IsGenitalExclusive(newApparel.def);
            if (!AccessGate.PassesForcedDressLists(actor, pawn, genital, out string listFail))
            {
                Reject(pawn, actor, (listFail ?? "MilkCum.FailNotOnMilkList").Translate(pawn.LabelShort));
                return false;
            }
        }

        var worn = __instance.WornApparel;
        if (worn == null || (!addingNano && !addingExclusive)) return true;

        // 3a. 先收集全部冲突旧装备
        var conflicts = new List<Apparel>();
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap?.def == null) continue;
            bool hasNano = Patch_NanoSuitExclusiveGear_CanWearTogether.IsNanoBodysuitDef(ap.def);
            bool hasExclusive = Patch_NanoSuitExclusiveGear_CanWearTogether.IsStandalonePumpOrCatheter(ap.def);
            if ((addingNano && hasExclusive) || (addingExclusive && hasNano))
                conflicts.Add(ap);
        }
        if (conflicts.Count == 0) return true;

        // 3b. 全部检查锁权限后再动手
        bool helpless = AccessGate.IsDownedOrSurgery(pawn);
        for (int i = 0; i < conflicts.Count; i++)
        {
            Apparel ap = conflicts[i];
            if (!AccessGate.IsGearLocked(ap)) continue;
            bool allowed = actor != null
                && (AccessGate.HoldsLockedGearKey(actor, ap)
                    || LatexAssimilationSystem.CanProducerRemoteControl(actor, pawn));
            // 穿戴者自己换装：未上锁才可自行脱；上锁须钥匙
            if (!allowed)
            {
                Reject(pawn, actor, "MilkCum.WearBlockedLockedOldGear".Translate(ap.LabelCap));
                return false;
            }
        }
        if (helpless && actor != null && actor != pawn && HasAnyLockedGear(pawn))
        {
            // 倒地/昏迷/手术中的穿戴者：身上有锁时仍须持钥
            bool key = AccessGate.IsKeyholderForPart(actor, pawn, AccessGatePart.None)
                || LatexAssimilationSystem.CanProducerRemoteControl(actor, pawn);
            if (!key)
            {
                Reject(pawn, actor, "MilkCum.WearBlockedLockedOldGear".Translate(pawn.LabelShort));
                return false;
            }
        }

        // 3c. 允许：保护集液袋后脱除旧装备
        for (int i = 0; i < conflicts.Count; i++)
        {
            Apparel ap = conflicts[i];
            KeepLinkedSterileBagWithWearer(pawn, ap);
            __instance.Remove(ap);
            if (ap.Spawned) ap.DeSpawn();
            if (pawn.MapHeld != null)
                GenPlace.TryPlaceThing(ap, pawn.PositionHeld, pawn.MapHeld, ThingPlaceMode.Near);
            else
                pawn.inventory?.innerContainer?.TryAddOrTransfer(ap);
        }
        return true;
    }

    static bool IsGenitalExclusive(ThingDef def)
    {
        string n = def?.defName;
        return n == "MilkCum_Catheter" || n == "MilkCum_PortableVaginaPump" || n == "MilkCum_PortableCumPump";
    }

    static bool HasAnyLockedGear(Pawn pawn)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return false;
        for (int i = 0; i < worn.Count; i++)
            if (AccessGate.IsGearLocked(worn[i])) return true;
        return false;
    }

    /// <summary>找出是谁在穿：本人 Wear 任务 → 本人；别人的 ForceTargetWear 指向本人和这件衣服 → 那个人；否则按本人处理。</summary>
    static Pawn ResolveWearActor(Pawn wearer, Apparel apparel, out bool forcedDress)
    {
        forcedDress = false;
        Job wj = wearer.CurJob;
        if (wj != null && wj.def == JobDefOf.Wear && wj.targetA.Thing == apparel)
            return wearer;

        Map map = wearer.MapHeld;
        if (map != null && JobDefOf.ForceTargetWear != null)
        {
            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn p = pawns[i];
                Job j = p?.CurJob;
                if (p == null || p == wearer || j == null || j.def != JobDefOf.ForceTargetWear) continue;
                if (j.targetA.Thing == wearer && (j.targetB.Thing == apparel || p.carryTracker?.CarriedThing == apparel))
                {
                    forcedDress = true;
                    return p;
                }
            }
        }
        return wearer;
    }

    /// <summary>旧装备关联的无菌集液袋：解除关联，留在穿戴者背包；背包放不下或无背包时放在穿戴者脚边。</summary>
    static void KeepLinkedSterileBagWithWearer(Pawn wearer, Apparel old)
    {
        if (wearer == null || old == null) return;
        Thing bag = null;
        Comp_Catheter cath = old.TryGetComp<Comp_Catheter>();
        if (cath?.AttachedBag != null) bag = cath.DetachBag();
        Comp_NanoBodysuit nano = old.TryGetComp<Comp_NanoBodysuit>();
        if (nano?.AttachedSterileBag != null)
        {
            Thing nb = nano.DetachSterileBag();
            bag ??= nb;
            if (nb != null && nb != bag) PlaceBagWithWearer(wearer, nb);
        }
        if (bag != null) PlaceBagWithWearer(wearer, bag);
    }

    static void PlaceBagWithWearer(Pawn wearer, Thing bag)
    {
        if (bag == null || bag.Destroyed) return;
        ThingOwner inv = wearer.inventory?.innerContainer;
        if (inv != null && inv.Contains(bag)) return;
        if (bag.Spawned) bag.DeSpawn();
        if (inv != null && bag.holdingOwner == null && inv.TryAdd(bag, false))
            return;
        if (bag.holdingOwner != null) return;
        Map map = wearer.MapHeld;
        if (map != null)
            GenPlace.TryPlaceThing(bag, wearer.PositionHeld, map, ThingPlaceMode.Near);
    }

    static void Reject(Pawn wearer, Pawn actor, string text)
    {
        if (text.NullOrEmpty()) return;
        Messages.Message(text, actor ?? wearer, MessageTypeDefOf.RejectInput, false);
    }
}

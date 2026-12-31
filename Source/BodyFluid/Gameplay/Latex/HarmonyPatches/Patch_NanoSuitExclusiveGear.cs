using System.Collections.Generic;
using HarmonyLib;
using BodyFluid.Core;
using BodyFluid.Gear;
using BodyFluid.RJW;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;

namespace BodyFluid.Latex;

/// <summary>
/// 穿衣入口统一检查：
/// 1. 带产主且已上全息锁的衣服只有产主本人能穿（自己穿或给别人穿都一样）；
/// 2. 给别人穿（ForceTargetWear / GiveBondageGear）时走 ForcedDress 意愿名单，穿戴成功后自动落锁并生成实体 Holokey；
/// 3. 纳米活体衣对应部位闭口时，禁止穿上外置便携泵 / 外置导尿管；
/// 4. 纳米活体衣与独立泵/导尿管冲突时，先检查全部冲突旧装备的锁权限，任一没权限就拦住穿戴，什么都不拆；
///    允许脱除时，旧装备关联的带液集液袋留在穿戴者背包或穿戴者脚边。
/// </summary>
[HarmonyPatch(typeof(Pawn_ApparelTracker), nameof(Pawn_ApparelTracker.Wear))]
public static class Patch_NanoSuitExclusiveGear_Wear
{
    public static bool Prefix(Pawn_ApparelTracker __instance, Apparel newApparel, out (Pawn Actor, bool ForcedDress) __state)
    {
        __state = (null, false);
        if (newApparel?.def == null || __instance?.pawn == null) return true;
        // 11.2 护栏：Recipe_UpgradeWornLockedLatex 原位升级手术内部 Wear 放行。
        if (Recipe_UpgradeWornLockedLatex.InInternalUpgradeWear) return true;
        Pawn pawn = __instance.pawn;
        Pawn actor = ResolveWearActor(pawn, newApparel, out bool forcedDress);
        __state = (actor, forcedDress);

        // 1. 产主 + 全息锁：只有产主本人
        if (AccessGate.IsProducerHololockedApparel(newApparel, out Pawn producer) && actor != producer)
        {
            Reject(pawn, actor, "BodyFluid.WearProducerOnly".Translate(newApparel.LabelCap, producer.LabelShort));
            return false;
        }

        bool addingNano = IsNanoBodysuitDef(newApparel.def);

        // 1b. 闭口拦截：纳米衣对应部位闭口时，禁止穿上外置便携泵 / 外置导尿管
        if (!addingNano && !Recipe_UpgradeWornLockedLatex.InInternalUpgradeWear)
        {
            if (newApparel.TryGetComp<Comp_PortableBreastPump>() != null)
            {
                Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornCompForPart(pawn, NanoBodysuitQueryPart.Breasts);
                if (nano != null && nano.IsBodyLayerActive && nano.HasOpeningCapability(NanoOpeningFlags.Breasts) && !nano.OpenBreasts)
                {
                    Reject(pawn, actor, "BodyFluid.WearBlockedNanoClosed".Translate("BodyFluid.FluidAccessFuncBreasts".Translate()));
                    return false;
                }
            }
            if (Comp_PortableGenitalPumpBase.GetCompOn(newApparel, pawn) != null)
            {
                Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornCompForPart(pawn, NanoBodysuitQueryPart.Genitals);
                if (nano != null && nano.IsBodyLayerActive && nano.HasOpeningCapability(NanoOpeningFlags.Genitals) && !nano.OpenGenitals)
                {
                    Reject(pawn, actor, "BodyFluid.WearBlockedNanoClosed".Translate("BodyFluid.FluidAccessFuncGenitals".Translate()));
                    return false;
                }
            }
            if (newApparel.TryGetComp<Comp_Catheter>() != null)
            {
                Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornCompForPart(pawn, NanoBodysuitQueryPart.Bladder);
                if (nano != null && nano.IsBodyLayerActive && nano.HasOpeningCapability(NanoOpeningFlags.Urethra) && !nano.OpenUrethra)
                {
                    Reject(pawn, actor, "BodyFluid.WearBlockedNanoClosed".Translate("BodyFluid.FluidAccessFuncBladder".Translate()));
                    return false;
                }
            }
        }

        // 2. 给别人穿：ForcedDress 名单（囚犯/奴隶绕开名单），倒地/昏迷/手术仍须持钥
        if (forcedDress && actor != null && actor != pawn)
        {
            bool genital = addingNano || IsBodyPartExclusive(newApparel.def);
            if (!AccessGate.PassesForcedDressLists(actor, pawn, genital, out string listFail))
            {
                Reject(pawn, actor, (listFail ?? "BodyFluid.FailNotOnMilkList").Translate(pawn.LabelShort));
                return false;
            }
        }

        var worn = __instance.WornApparel;
        if (worn == null) return true;
        bool stripConflicts = addingNano || IsBodyPartExclusive(newApparel.def);
        if (!stripConflicts) return true;

        // 3a. 先收集全部冲突旧装备（RJW 部位组 + 层互斥）
        var conflicts = new List<Apparel>();
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap?.def == null || ap == newApparel) continue;
            if (!ApparelUtility.CanWearTogether(newApparel.def, ap.def, pawn.RaceProps.body))
                conflicts.Add(ap);
        }
        if (conflicts.Count == 0) return true;

        // 3b. 11.3 修复：剥离冲突锁具仅认物理钥匙（不接受脑波钥匙/远程或未知来源 actor == null），并受兄妹互锁约束。
        bool helpless = AccessGate.IsDownedOrSurgery(pawn);
        for (int i = 0; i < conflicts.Count; i++)
        {
            Apparel ap = conflicts[i];
            if (!AccessGate.IsGearLocked(ap)) continue;
            if (BodyFluid.Lactation.BodyPortResolver.IsBlockedBySiblingMutualLock(actor, pawn, isEmergency: false))
            {
                Reject(pawn, actor, BodyFluid.Data.AccessPolicyCore.FailMutualLock.Translate());
                return false;
            }
            bool allowed = actor != null && RjwBondageHelper.HasMatchingPhysicalHolokey(actor, ap);
            if (!allowed)
            {
                Reject(pawn, actor, "BodyFluid.WearBlockedLockedOldGear".Translate(ap.LabelCap));
                return false;
            }
        }
        if (helpless && actor != null && actor != pawn && HasAnyLockedGear(pawn))
        {
            // 倒地/昏迷/手术中的穿戴者：身上有锁时仍须持物理钥匙
            bool key = BodyFluid.Lactation.BodyPortResolver.HoldsAllRequiredKeys(actor, pawn, BodyFluid.Data.UnifiedBodyPort.All, physicalOnly: true);
            if (!key)
            {
                Reject(pawn, actor, "BodyFluid.WearBlockedLockedOldGear".Translate(pawn.LabelShort));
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

    public static void Postfix(Pawn_ApparelTracker __instance, Apparel newApparel, (Pawn Actor, bool ForcedDress) __state)
    {
        if (Recipe_UpgradeWornLockedLatex.InInternalUpgradeWear) return;
        Pawn wearer = __instance?.pawn;
        if (wearer == null || newApparel == null || newApparel.Wearer != wearer) return;
        if (!__state.ForcedDress || __state.Actor == null || __state.Actor == wearer) return;

        Comp_LockableApparel lc = newApparel.TryGetComp<Comp_LockableApparel>();
        if (lc != null && lc.HasLockHardware && !lc.IsLocked)
            lc.EngageLockOnForcedWear(__state.Actor);
    }

    static bool IsBodyPartExclusive(ThingDef def)
    {
        if (def == null) return false;
        if (ChastityFluidAccessUtility.IsChastityGear(def) || def is anal_plug_def) return true;
        string n = def.defName;
        return n == "BodyFluid_Catheter" || n == "BodyFluid_PortableVaginaPump" || n == "BodyFluid_PortableCumPump"
            || n == "BodyFluid_PortableBreastPump" || n == "Cumpilation_Apparel_Plug";
    }

    internal static bool IsNanoBodysuitDef(ThingDef def)
        => def != null && (def == BodyFluidDefOf.BodyFluid_NanoBodysuit
            || def.defName == "BodyFluid_NanoBodysuit"
            || def.GetCompProperties<CompProperties_NanoBodysuit>() != null);

    static bool HasAnyLockedGear(Pawn pawn)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return false;
        for (int i = 0; i < worn.Count; i++)
            if (AccessGate.IsGearLocked(worn[i])) return true;
        return false;
    }

    /// <summary>找出是谁在穿：本人 Wear 任务 → 本人；别人的 ForceTargetWear / GiveBondageGear 指向本人和这件衣服 → 那个人；否则 null。</summary>
    static Pawn ResolveWearActor(Pawn wearer, Apparel apparel, out bool forcedDress)
    {
        forcedDress = false;
        Job wj = wearer.CurJob;
        if (wj != null && wj.def == JobDefOf.Wear && wj.targetA.Thing == apparel)
            return wearer;

        Map map = wearer.MapHeld;
        if (map != null)
        {
            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn p = pawns[i];
                Job j = p?.CurJob;
                if (p == null || p == wearer || j?.def == null) continue;
                if (JobDefOf.ForceTargetWear != null && j.def == JobDefOf.ForceTargetWear
                    && j.targetA.Thing == wearer && (j.targetB.Thing == apparel || p.carryTracker?.CarriedThing == apparel))
                {
                    forcedDress = true;
                    return p;
                }
                if (j.def.defName == "GiveBondageGear"
                    && j.targetB.Thing == wearer && (j.targetA.Thing == apparel || p.carryTracker?.CarriedThing == apparel))
                {
                    forcedDress = true;
                    return p;
                }
            }
        }
        // 11.2 修复：未知穿戴来源返回 null，不再默认为 wearer 本人以防绕过锁具剥离。
        return null;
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
        if (old.def is anal_plug_def && GameComponent_AnalSterileBag.TryGetPort(wearer, out Thing analBag, out _))
        {
            Thing detachedAnal = GameComponent_AnalSterileBag.Detach(wearer);
            if (detachedAnal != null)
                PlaceBagWithWearer(wearer, detachedAnal);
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

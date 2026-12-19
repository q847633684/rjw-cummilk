using System.Collections.Generic;
using MilkCum.Milk.Comps;
using MilkCum.RJW;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.UI;

/// <summary>
/// 动态全息锁与脑部神经密钥环右键菜单（RimWorld 1.7 FloatMenuOptionProvider）：
/// - 地面 Hololock → 加锁穿戴/地面可锁衣物
/// - 地面/随身/佩戴 Holokey → 导入神经密钥环（立即销毁实体钥匙）
/// - 人物 → 持钥解锁（保留穿戴或脱下） / 携带 Hololock 加锁
/// - 尸体 → 摘除脑部神经密钥环 / 持钥解锁并脱下
/// - 地面未锁可锁衣物 → 携带 Hololock 加锁
/// </summary>
public class FloatMenuOptionProvider_LockableApparel : FloatMenuOptionProvider
{
    protected override bool Drafted => true;
    protected override bool Undrafted => true;
    protected override bool Multiselect => false;
    protected override bool RequiresManipulation => true;
    protected override bool CanSelfTarget => true;
    protected override bool MechanoidCanDo => false;
    public override bool CanTargetDespawned => false;

    public override bool TargetThingValid(Thing thing, FloatMenuContext context)
    {
        if (!RjwBondageHelper.Active) return false;
        if (!base.TargetThingValid(thing, context)) return false;
        if (thing == null) return false;

        string defName = thing.def?.defName;
        if (defName == "Hololock" || defName == "Holokey") return true;
        if (thing is Pawn || thing is Corpse) return true;
        if (thing is Apparel ap && ap.TryGetComp<Comp_LockableApparel>() != null) return true;
        return false;
    }

    public override IEnumerable<FloatMenuOption> GetOptionsFor(Thing clickedThing, FloatMenuContext context)
    {
        Pawn selPawn = context.FirstSelectedPawn;
        if (selPawn == null || !RjwBondageHelper.Active) yield break;

        if (clickedThing.def?.defName == "Hololock" && clickedThing.Spawned)
        {
            foreach (FloatMenuOption o in OptionsForGroundHololock(selPawn, clickedThing))
                yield return o;
            yield break;
        }

        if (clickedThing.def?.defName == "Holokey" && clickedThing.Spawned)
        {
            foreach (FloatMenuOption o in OptionsForGroundHolokey(selPawn, clickedThing))
                yield return o;
            yield break;
        }

        if (clickedThing is Corpse corpse && corpse.InnerPawn != null)
        {
            foreach (FloatMenuOption o in OptionsForCorpse(selPawn, corpse))
                yield return o;
            yield break;
        }

        if (clickedThing is Pawn targetPawn)
        {
            foreach (FloatMenuOption o in OptionsForPawn(selPawn, targetPawn))
                yield return o;
            yield break;
        }

        if (clickedThing is Apparel groundApp && groundApp.Spawned && groundApp.Wearer == null)
        {
            foreach (FloatMenuOption o in OptionsForGroundApparel(selPawn, groundApp))
                yield return o;
        }
    }

    static IEnumerable<FloatMenuOption> OptionsForGroundHololock(Pawn selPawn, Thing hololock)
    {
        if (selPawn.Faction != Faction.OfPlayer) yield break;
        if (!selPawn.CanReach(hololock, PathEndMode.ClosestTouch, Danger.Some)) yield break;
        if (!selPawn.CanReserve(hololock)) yield break;

        Map map = selPawn.Map;
        if (map?.mapPawns == null) yield break;

        var candidates = new List<Apparel>();
        CollectUnlockedWorn(selPawn, candidates);

        foreach (Pawn other in map.mapPawns.FreeColonists)
        {
            if (other != selPawn && selPawn.CanReach(other, PathEndMode.Touch, Danger.Some))
                CollectUnlockedWorn(other, candidates);
        }
        foreach (Pawn prisoner in map.mapPawns.PrisonersOfColony)
        {
            if (selPawn.CanReach(prisoner, PathEndMode.Touch, Danger.Some))
                CollectUnlockedWorn(prisoner, candidates);
        }

        for (int i = 0; i < candidates.Count; i++)
        {
            Apparel ap = candidates[i];
            Comp_LockableApparel lockComp = ap.TryGetComp<Comp_LockableApparel>();
            if (lockComp == null || lockComp.IsLocked) continue;
            string who = ap.Wearer == selPawn ? "self".Translate().ToString() : ap.Wearer.LabelShort;
            yield return new FloatMenuOption("MilkCum.Lock.InstallLockTargetOption".Translate(ap.LabelCap, who), () =>
            {
                if (hololock.Destroyed || lockComp.IsLocked) return;
                if (!selPawn.CanReach(hololock, PathEndMode.ClosestTouch, Danger.Some)) return;
                lockComp.LockWithNewKey(selPawn, hololock);
            });
        }

        var groundList = map.listerThings.ThingsInGroup(ThingRequestGroup.Apparel);
        int shown = 0;
        for (int i = 0; i < groundList.Count && shown < 8; i++)
        {
            if (groundList[i] is not Apparel ap || !ap.Spawned || ap.Wearer != null) continue;
            Comp_LockableApparel lockComp = ap.TryGetComp<Comp_LockableApparel>();
            if (lockComp == null || lockComp.IsLocked) continue;
            if (!selPawn.CanReach(ap, PathEndMode.ClosestTouch, Danger.Some)) continue;
            if (ap.Position.DistanceTo(hololock.Position) > 25f) continue;
            shown++;
            yield return new FloatMenuOption("MilkCum.Lock.InstallLockOption".Translate(ap.LabelCap), () =>
            {
                if (hololock.Destroyed || lockComp.IsLocked) return;
                lockComp.LockWithNewKey(selPawn, hololock);
            });
        }
    }

    static IEnumerable<FloatMenuOption> OptionsForGroundHolokey(Pawn selPawn, Thing holokey)
    {
        if (!NeuralKeyringUtility.HasKeyring(selPawn)) yield break;
        if (!RjwBondageHelper.TryReadPhysicalHolokey(holokey, out string name, out string key)) yield break;

        if (NeuralKeyringUtility.HasKey(selPawn, key))
        {
            yield return new FloatMenuOption("MilkCum.NeuralKeyring.DuplicateKey".Translate(name ?? "?"), null);
            yield break;
        }
        if (!selPawn.CanReach(holokey, PathEndMode.ClosestTouch, Danger.Some) || !selPawn.CanReserve(holokey))
            yield break;

        yield return new FloatMenuOption("MilkCum.NeuralKeyring.ImportOption".Translate(name ?? "?"), () =>
        {
            if (holokey.Destroyed) return;
            NeuralKeyringUtility.ImportPhysicalHolokey(selPawn, holokey);
        });
    }

    static IEnumerable<FloatMenuOption> OptionsForPawn(Pawn selPawn, Pawn targetPawn)
    {
        if (selPawn != targetPawn && !selPawn.CanReach(targetPawn, PathEndMode.Touch, Danger.Some))
            yield break;

        if (targetPawn.apparel?.WornApparel != null)
        {
            Thing carriedLock = Comp_LockableApparel.FindThingOfDefOnPawn(selPawn, RjwBondageHelper.HololockDef);
            var worn = targetPawn.apparel.WornApparel;
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel ap = worn[i];
                Comp_LockableApparel lockComp = ap?.TryGetComp<Comp_LockableApparel>();
                if (lockComp == null) continue;

                if (lockComp.IsLocked)
                {
                    if (!RjwBondageHelper.HasMatchingHolokey(selPawn, ap)) continue;
                    Apparel capAp = ap;
                    Comp_LockableApparel capComp = lockComp;
                    yield return new FloatMenuOption("MilkCum.Lock.UnlockOption".Translate(capAp.LabelCap), () =>
                    {
                        if (!capComp.IsLocked) return;
                        capComp.UnlockAndReturnLock(selPawn, usedPhysicalKey: null, dropApparel: false);
                    });
                    yield return new FloatMenuOption("MilkCum.Lock.UnlockAndRemoveOption".Translate(capAp.LabelCap), () =>
                    {
                        if (!capComp.IsLocked) return;
                        capComp.UnlockAndReturnLock(selPawn, usedPhysicalKey: null, dropApparel: true);
                    });
                }
                else if (carriedLock != null && !carriedLock.Destroyed)
                {
                    Comp_LockableApparel capComp = lockComp;
                    Apparel capAp = ap;
                    yield return new FloatMenuOption("MilkCum.Lock.InstallLockOption".Translate(capAp.LabelCap), () =>
                    {
                        Thing lockNow = Comp_LockableApparel.FindThingOfDefOnPawn(selPawn, RjwBondageHelper.HololockDef);
                        if (lockNow == null || capComp.IsLocked) return;
                        capComp.LockWithNewKey(selPawn, lockNow);
                    });
                }
            }
        }

        if (selPawn == targetPawn && NeuralKeyringUtility.HasKeyring(selPawn))
        {
            var heldKeys = new List<Thing>();
            CollectHeldPhysicalHolokeys(selPawn, heldKeys);
            for (int i = 0; i < heldKeys.Count; i++)
            {
                Thing hk = heldKeys[i];
                if (!RjwBondageHelper.TryReadPhysicalHolokey(hk, out string name, out string key)) continue;
                if (NeuralKeyringUtility.HasKey(selPawn, key))
                {
                    yield return new FloatMenuOption("MilkCum.NeuralKeyring.DuplicateKey".Translate(name ?? "?"), null);
                }
                else
                {
                    Thing capKey = hk;
                    yield return new FloatMenuOption("MilkCum.NeuralKeyring.ImportOption".Translate(name ?? "?"), () =>
                    {
                        if (capKey.Destroyed) return;
                        NeuralKeyringUtility.ImportPhysicalHolokey(selPawn, capKey);
                    });
                }
            }
        }
    }

    static IEnumerable<FloatMenuOption> OptionsForCorpse(Pawn selPawn, Corpse corpse)
    {
        if (!selPawn.CanReach(corpse, PathEndMode.Touch, Danger.Some)) yield break;
        Pawn inner = corpse.InnerPawn;

        if (NeuralKeyringUtility.HasKeyring(inner))
        {
            yield return new FloatMenuOption("MilkCum.NeuralKeyring.ExtractCorpseOption".Translate(inner.LabelShort), () =>
            {
                if (corpse.Destroyed || !NeuralKeyringUtility.HasKeyring(inner)) return;
                NeuralKeyringUtility.ExtractKeyringFromPawn(inner, corpse.PositionHeld, corpse.MapHeld, out _);
            });
        }

        var worn = inner?.apparel?.WornApparel;
        if (worn == null) yield break;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            Comp_LockableApparel lockComp = ap?.TryGetComp<Comp_LockableApparel>();
            if (lockComp == null || !lockComp.IsLocked) continue;
            if (!RjwBondageHelper.HasMatchingHolokey(selPawn, ap)) continue;
            Apparel capAp = ap;
            Comp_LockableApparel capComp = lockComp;
            yield return new FloatMenuOption("MilkCum.Lock.UnlockAndRemoveOption".Translate(capAp.LabelCap), () =>
            {
                if (!capComp.IsLocked) return;
                capComp.UnlockAndReturnLock(selPawn, usedPhysicalKey: null, dropApparel: true);
            });
        }
    }

    static IEnumerable<FloatMenuOption> OptionsForGroundApparel(Pawn selPawn, Apparel ap)
    {
        Comp_LockableApparel lockComp = ap.TryGetComp<Comp_LockableApparel>();
        if (lockComp == null) yield break;
        if (!selPawn.CanReach(ap, PathEndMode.ClosestTouch, Danger.Some)) yield break;

        if (!lockComp.IsLocked)
        {
            Thing carriedLock = Comp_LockableApparel.FindThingOfDefOnPawn(selPawn, RjwBondageHelper.HololockDef);
            if (carriedLock == null) yield break;
            yield return new FloatMenuOption("MilkCum.Lock.InstallLockOption".Translate(ap.LabelCap), () =>
            {
                Thing lockNow = Comp_LockableApparel.FindThingOfDefOnPawn(selPawn, RjwBondageHelper.HololockDef);
                if (lockNow == null || lockComp.IsLocked) return;
                lockComp.LockWithNewKey(selPawn, lockNow);
            });
        }
        else if (RjwBondageHelper.HasMatchingHolokey(selPawn, ap))
        {
            yield return new FloatMenuOption("MilkCum.Lock.UnlockOption".Translate(ap.LabelCap), () =>
            {
                if (!lockComp.IsLocked) return;
                lockComp.UnlockAndReturnLock(selPawn, usedPhysicalKey: null, dropApparel: false);
            });
        }
    }

    static void CollectUnlockedWorn(Pawn pawn, List<Apparel> dst)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel a = worn[i];
            Comp_LockableApparel c = a?.TryGetComp<Comp_LockableApparel>();
            if (c != null && !c.IsLocked)
                dst.Add(a);
        }
    }

    static void CollectHeldPhysicalHolokeys(Pawn pawn, List<Thing> dst)
    {
        if (pawn?.apparel?.WornApparel != null)
        {
            var worn = pawn.apparel.WornApparel;
            for (int i = 0; i < worn.Count; i++)
                if (worn[i]?.def?.defName == "Holokey") dst.Add(worn[i]);
        }
        if (pawn?.inventory?.innerContainer != null)
        {
            var inv = pawn.inventory.innerContainer;
            for (int i = 0; i < inv.Count; i++)
                if (inv[i]?.def?.defName == "Holokey") dst.Add(inv[i]);
        }
        if (pawn?.carryTracker?.CarriedThing?.def?.defName == "Holokey")
            dst.Add(pawn.carryTracker.CarriedThing);
    }
}

using System.Collections.Generic;
using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.UI;

/// <summary>
/// 动态全息锁与双人神经解绑右键菜单（RimWorld 1.7 FloatMenuOptionProvider）：
/// - 地面 Hololock → 加锁穿戴/地面可锁衣物（总是生成 1 枚实体 Holokey）
/// - 人物 → 持实体 Holokey 直接解锁（保留穿戴或脱下）/ 脑内密钥发起双人神经解绑手术 / 携带 Hololock 加锁
/// - 尸体 → 持实体 Holokey 解锁并脱下
/// - 地面未锁/已锁可锁衣物 → 携带 Hololock 加锁 / 持实体 Holokey 解锁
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

        ThingDef lockDef = RjwBondageHelper.HololockDef;
        if (lockDef != null && thing.def == lockDef) return true;
        if (thing is Pawn || thing is Corpse) return true;
        if (thing is Apparel ap && ap.TryGetComp<Comp_LockableApparel>() != null) return true;
        return false;
    }

    public override IEnumerable<FloatMenuOption> GetOptionsFor(Thing clickedThing, FloatMenuContext context)
    {
        Pawn selPawn = context.FirstSelectedPawn;
        if (selPawn == null || !RjwBondageHelper.Active) yield break;

        ThingDef lockDef = RjwBondageHelper.HololockDef;
        if (lockDef != null && clickedThing.def == lockDef && clickedThing.Spawned)
        {
            foreach (FloatMenuOption o in OptionsForGroundHololock(selPawn, clickedThing))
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

        var seenPawns = new HashSet<Pawn> { selPawn };
        foreach (Pawn other in map.mapPawns.FreeColonists)
        {
            if (seenPawns.Add(other) && selPawn.CanReach(other, PathEndMode.Touch, Danger.Some))
                CollectUnlockedWorn(other, candidates);
        }
        foreach (Pawn slave in map.mapPawns.SlavesOfColonySpawned)
        {
            if (seenPawns.Add(slave) && selPawn.CanReach(slave, PathEndMode.Touch, Danger.Some))
                CollectUnlockedWorn(slave, candidates);
        }
        foreach (Pawn prisoner in map.mapPawns.PrisonersOfColony)
        {
            if (seenPawns.Add(prisoner) && selPawn.CanReach(prisoner, PathEndMode.Touch, Danger.Some))
                CollectUnlockedWorn(prisoner, candidates);
        }

        for (int i = 0; i < candidates.Count; i++)
        {
            Apparel ap = candidates[i];
            Comp_LockableApparel lockComp = ap.TryGetComp<Comp_LockableApparel>();
            if (lockComp == null || lockComp.IsLocked) continue;
            string who = ap.Wearer == selPawn ? "self".Translate().ToString() : ap.Wearer.LabelShort;
            yield return new FloatMenuOption("BodyFluid.Lock.InstallLockTargetOption".Translate(ap.LabelCap, who), () =>
            {
                if (hololock.Destroyed || lockComp.IsLocked) return;
                if (!selPawn.CanReach(hololock, PathEndMode.ClosestTouch, Danger.Some)) return;
                Comp_LockableApparel.TryOrderInstallLockJob(selPawn, ap, hololock);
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
            yield return new FloatMenuOption("BodyFluid.Lock.InstallLockOption".Translate(ap.LabelCap), () =>
            {
                if (hololock.Destroyed || lockComp.IsLocked) return;
                Comp_LockableApparel.TryOrderInstallLockJob(selPawn, ap, hololock);
            });
        }
    }

    static IEnumerable<FloatMenuOption> OptionsForPawn(Pawn selPawn, Pawn targetPawn)
    {
        if (selPawn != targetPawn && !selPawn.CanReach(targetPawn, PathEndMode.Touch, Danger.Some))
            yield break;

        if (targetPawn.apparel?.WornApparel == null) yield break;
        // 访客/盟友保护：禁止对访客擅自加锁/解锁
        if (selPawn != targetPawn && AccessGate.IsVisitorOrAllyOperator(targetPawn)) yield break;
        bool armbound = BodyPortResolver.IsWearingArmbinder(selPawn);
        bool mutualBlocked = BodyPortResolver.IsBlockedBySiblingMutualLock(selPawn, targetPawn, isEmergency: false);

        Thing carriedLock = Comp_LockableApparel.FindThingOfDefOnPawn(selPawn, RjwBondageHelper.HololockDef);
        var worn = targetPawn.apparel.WornApparel;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            Comp_LockableApparel lockComp = ap?.TryGetComp<Comp_LockableApparel>();
            if (lockComp == null) continue;

            if (lockComp.IsLocked)
            {
                bool hasPhysical = RjwBondageHelper.HasMatchingPhysicalHolokey(selPawn, ap);
                if (hasPhysical)
                {
                    if (armbound)
                    {
                        yield return new FloatMenuOption("BodyFluid.Lock.UnlockOption".Translate(ap.LabelCap) + " (" + "BodyFluid.FailArmbinderHands".Translate() + ")", null);
                    }
                    else if (mutualBlocked)
                    {
                        yield return new FloatMenuOption("BodyFluid.Lock.UnlockOption".Translate(ap.LabelCap) + " (" + "BodyFluid.SiblingBond.RejectUnlockOnlyYou".Translate() + ")", null);
                    }
                    else
                    {
                        Apparel capAp = ap;
                        Comp_LockableApparel capComp = lockComp;
                        yield return new FloatMenuOption("BodyFluid.Lock.UnlockOption".Translate(capAp.LabelCap), () =>
                        {
                            void DoUnlock()
                            {
                                if (!capComp.IsLocked) return;
                                capComp.UnlockAndReturnLock(selPawn, usedPhysicalKey: null, dropApparel: false, allowNeuralKey: false);
                            }
                            if (selPawn == targetPawn) DoUnlock();
                            else JobDriver_KeyholderAdjustGear.QueueAction(selPawn, targetPawn, DoUnlock);
                        });
                        yield return new FloatMenuOption("BodyFluid.Lock.UnlockAndRemoveOption".Translate(capAp.LabelCap), () =>
                        {
                            void DoRemove()
                            {
                                if (!capComp.IsLocked) return;
                                capComp.UnlockAndReturnLock(selPawn, usedPhysicalKey: null, dropApparel: true, allowNeuralKey: false);
                            }
                            if (selPawn == targetPawn) DoRemove();
                            else JobDriver_KeyholderAdjustGear.QueueAction(selPawn, targetPawn, DoRemove);
                        });
                    }
                }
                else if (NeuralKeyringUtility.HasKey(selPawn, lockComp.LockKey))
                {
                    yield return new FloatMenuOption("BodyFluid.Lock.BrainKeyNoDirectUnlock".Translate(ap.LabelCap), null);
                }

                Pawn keyHolder = NeuralKeyringUtility.FindLiveKeyHolderOnMap(targetPawn.MapHeld, lockComp.LockKey);
                if (keyHolder != null
                    && BodyFluidDefOf.BodyFluid_CoopNeuralUnbind != null
                    && BodyFluidDefOf.BodyFluid_WaitCoopUnbind != null
                    && (keyHolder == selPawn || keyHolder == targetPawn || keyHolder.CanReach(targetPawn, PathEndMode.Touch, Danger.Some)))
                {
                    Apparel capAp = ap;
                    Pawn capHolder = keyHolder;
                    yield return new FloatMenuOption("BodyFluid.CoopUnbind.Option".Translate(capAp.LabelCap, capHolder.LabelShort), () =>
                    {
                        StartCoopUnbind(selPawn, targetPawn, capHolder, capAp);
                    });
                }
            }
            else if (carriedLock != null && !carriedLock.Destroyed)
            {
                if (armbound)
                {
                    yield return new FloatMenuOption("BodyFluid.Lock.InstallLockOption".Translate(ap.LabelCap) + " (" + "BodyFluid.FailArmbinderHands".Translate() + ")", null);
                }
                else
                {
                    Comp_LockableApparel capComp = lockComp;
                    Apparel capAp = ap;
                    yield return new FloatMenuOption("BodyFluid.Lock.InstallLockOption".Translate(capAp.LabelCap), () =>
                    {
                        Thing lockNow = Comp_LockableApparel.FindThingOfDefOnPawn(selPawn, RjwBondageHelper.HololockDef);
                        if (lockNow == null || capComp.IsLocked) return;
                        Comp_LockableApparel.TryOrderInstallLockJob(selPawn, capAp, lockNow);
                    });
                }
            }
        }
    }

    static void StartCoopUnbind(Pawn doctor, Pawn wearerB, Pawn keyHolderA, Apparel lockedGear)
    {
        if (doctor == null || wearerB == null || keyHolderA == null || lockedGear == null) return;
        if (wearerB.Dead || keyHolderA.Dead) return;

        if (!wearerB.Downed && !wearerB.InBed() && wearerB != doctor && wearerB != keyHolderA && wearerB.jobs != null)
        {
            Building_Bed bed = RestUtility.FindBedFor(wearerB, doctor, checkSocialProperness: false);
            if (bed != null && bed.Medical && wearerB.CanReserveAndReach(bed, PathEndMode.OnCell, Danger.Some))
            {
                Job bedJob = JobMaker.MakeJob(JobDefOf.LayDown, bed);
                bedJob.forceSleep = false;
                wearerB.jobs.TryTakeOrderedJob(bedJob, JobTag.Misc);
            }
            else
            {
                Job waitB = JobMaker.MakeJob(JobDefOf.Wait, 3600);
                wearerB.jobs.TryTakeOrderedJob(waitB, JobTag.Misc);
            }
        }

        if (keyHolderA != doctor && keyHolderA != wearerB && !keyHolderA.Downed && keyHolderA.jobs != null)
        {
            Job waitA = JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_WaitCoopUnbind, wearerB, doctor);
            keyHolderA.jobs.TryTakeOrderedJob(waitA, JobTag.Misc);
        }

        Job docJob = JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_CoopNeuralUnbind, wearerB, keyHolderA);
        docJob.count = lockedGear.thingIDNumber;
        doctor.jobs?.TryTakeOrderedJob(docJob, JobTag.Misc);
    }

    static IEnumerable<FloatMenuOption> OptionsForCorpse(Pawn selPawn, Corpse corpse)
    {
        if (!selPawn.CanReach(corpse, PathEndMode.Touch, Danger.Some)) yield break;
        var worn = corpse.InnerPawn?.apparel?.WornApparel;
        if (worn == null) yield break;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            Comp_LockableApparel lockComp = ap?.TryGetComp<Comp_LockableApparel>();
            if (lockComp == null || !lockComp.IsLocked) continue;
            if (!RjwBondageHelper.HasMatchingPhysicalHolokey(selPawn, ap)) continue;
            Apparel capAp = ap;
            Comp_LockableApparel capComp = lockComp;
            yield return new FloatMenuOption("BodyFluid.Lock.UnlockAndRemoveOption".Translate(capAp.LabelCap), () =>
            {
                if (!capComp.IsLocked) return;
                capComp.UnlockAndReturnLock(selPawn, usedPhysicalKey: null, dropApparel: true, allowNeuralKey: false);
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
            yield return new FloatMenuOption("BodyFluid.Lock.InstallLockOption".Translate(ap.LabelCap), () =>
            {
                Thing lockNow = Comp_LockableApparel.FindThingOfDefOnPawn(selPawn, RjwBondageHelper.HololockDef);
                if (lockNow == null || lockComp.IsLocked) return;
                Comp_LockableApparel.TryOrderInstallLockJob(selPawn, ap, lockNow);
            });
        }
        else if (RjwBondageHelper.HasMatchingPhysicalHolokey(selPawn, ap))
        {
            yield return new FloatMenuOption("BodyFluid.Lock.UnlockOption".Translate(ap.LabelCap), () =>
            {
                if (!lockComp.IsLocked) return;
                lockComp.UnlockAndReturnLock(selPawn, usedPhysicalKey: null, dropApparel: false, allowNeuralKey: false);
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
}

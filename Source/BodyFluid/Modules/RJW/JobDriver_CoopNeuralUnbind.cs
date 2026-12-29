using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.RJW;

/// <summary>双人神经解绑：医生（pawn）与穿戴者 B（TargetA）及持钥者 A（TargetB）协作卸下脑钥锁定衣物。</summary>
public class JobDriver_CoopNeuralUnbind : JobDriver
{
    const float MaxCoopDistance = 3.5f;
    const int BaseWorkTicks = 1800;
    const int WaitForHelperTimeoutTicks = 1800;

    Pawn WearerB => TargetA.Thing as Pawn;
    Pawn KeyHolderA => TargetB.Thing as Pawn;

    Apparel FindTargetApparel()
    {
        var worn = WearerB?.apparel?.WornApparel;
        if (worn == null) return null;
        int id = job.count;
        for (int i = 0; i < worn.Count; i++)
        {
            if (worn[i]?.thingIDNumber == id)
                return worn[i];
        }
        return null;
    }

    bool TargetValid()
    {
        Apparel ap = FindTargetApparel();
        Comp_LockableApparel lockComp = ap?.TryGetComp<Comp_LockableApparel>();
        if (lockComp == null || !lockComp.IsLocked) return false;
        return KeyHolderA != null && !KeyHolderA.Dead && !KeyHolderA.Destroyed
            && NeuralKeyringUtility.HasKey(KeyHolderA, lockComp.LockKey);
    }

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        if (WearerB == null) return false;
        if (WearerB == pawn) return true;
        return pawn.Reserve(WearerB, job, 1, -1, null, errorOnFailed);
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => WearerB == null || WearerB.Dead || WearerB.Destroyed);
        this.FailOn(() => !TargetValid());

        if (WearerB != pawn)
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

        int waited = 0;
        Toil waitHelper = ToilMaker.MakeToil("WaitForCoopKeyHolder");
        waitHelper.defaultCompleteMode = ToilCompleteMode.Never;
        waitHelper.initAction = () => waited = 0;
        waitHelper.tickAction = () =>
        {
            if (KeyHolderA == null || KeyHolderA.Dead || KeyHolderA.Destroyed || KeyHolderA.Downed || KeyHolderA.Map != pawn.Map)
            {
                EndJobWith(JobCondition.Incompletable);
                return;
            }
            if (KeyHolderA.Position.DistanceTo(WearerB.Position) <= MaxCoopDistance)
            {
                ReadyForNextToil();
                return;
            }
            waited++;
            if (waited >= WaitForHelperTimeoutTicks)
            {
                Messages.Message("BodyFluid.CoopUnbind.HelperTimeout".Translate(KeyHolderA.LabelShort),
                    pawn, MessageTypeDefOf.RejectInput, false);
                EndJobWith(JobCondition.Incompletable);
            }
        };
        yield return waitHelper;

        StatDef opSpeedStat = DefDatabase<StatDef>.GetNamedSilentFail("MedicalOperationSpeed");
        float opSpeed = opSpeedStat != null ? pawn.GetStatValue(opSpeedStat) : 1f;
        int workTicks = Mathf.RoundToInt(BaseWorkTicks / Mathf.Max(0.3f, opSpeed));
        Toil work = Toils_General.Wait(workTicks);
        work.FailOn(() => KeyHolderA == null || KeyHolderA.Dead || KeyHolderA.Destroyed || KeyHolderA.Downed || KeyHolderA.Map != pawn.Map || KeyHolderA.Position.DistanceTo(WearerB.Position) > MaxCoopDistance + 1.5f);
        work.WithProgressBarToilDelay(TargetIndex.A);
        work.WithEffect(EffecterDefOf.Surgery, TargetIndex.A);
        work.socialMode = RandomSocialMode.Off;
        yield return work;

        yield return Toils_General.Do(CompleteUnbind);
    }

    void CompleteUnbind()
    {
        Pawn wearer = WearerB;
        Pawn keyHolder = KeyHolderA;
        Apparel ap = FindTargetApparel();
        Comp_LockableApparel lockComp = ap?.TryGetComp<Comp_LockableApparel>();
        if (wearer == null || keyHolder == null || lockComp == null || !lockComp.IsLocked)
            return;

        string gearLabel = ap.LabelCap;
        if (!lockComp.UnlockAndReturnLock(keyHolder, usedPhysicalKey: null, dropApparel: true, allowNeuralKey: true))
            return;

        HediffDef shockDef = BodyFluidDefOf.BodyFluid_NeuralUnbindShock
            ?? DefDatabase<HediffDef>.GetNamedSilentFail("BodyFluid_NeuralUnbindShock");
        if (shockDef != null && !keyHolder.Dead && keyHolder.health?.hediffSet != null)
        {
            BodyPartRecord brain = keyHolder.health.hediffSet.GetBrain();
            Hediff shock = HediffMaker.MakeHediff(shockDef, keyHolder, brain);
            shock.Severity = 1f;
            keyHolder.health.AddHediff(shock, brain);
        }

        HediffDef traumaDef = BodyFluidDefOf.BodyFluid_LatexStripTrauma
            ?? DefDatabase<HediffDef>.GetNamedSilentFail("BodyFluid_LatexStripTrauma");
        if (traumaDef != null && !wearer.Dead && wearer.health?.hediffSet != null)
        {
            Hediff trauma = HediffMaker.MakeHediff(traumaDef, wearer);
            trauma.Severity = 1f;
            wearer.health.AddHediff(trauma);
        }

        if (!wearer.Dead)
        {
            int med = pawn.skills?.GetSkill(SkillDefOf.Medicine)?.Level ?? 0;
            float burnDmg = Mathf.Clamp(6f - med * 0.25f, 1f, 6f);
            wearer.TakeDamage(new DamageInfo(DamageDefOf.Burn, burnDmg, 0f, -1f, pawn, wearer.RaceProps?.body?.corePart));
        }

        Messages.Message("BodyFluid.CoopUnbind.Completed".Translate(wearer.LabelShort, gearLabel, keyHolder.LabelShort),
            wearer, MessageTypeDefOf.NeutralEvent, false);
    }
}

/// <summary>双人神经解绑辅助等待 Job：持钥者 A 站在穿戴者 B（TargetA）身旁，直至医生（TargetB）完成或取消。</summary>
public class JobDriver_WaitCoopUnbind : JobDriver
{
    Pawn WearerB => TargetA.Thing as Pawn;
    Pawn Doctor => TargetB.Thing as Pawn;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => WearerB == null || WearerB.Dead || WearerB.Destroyed);

        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

        int waited = 0;
        Toil wait = ToilMaker.MakeToil("WaitCoopUnbind");
        wait.defaultCompleteMode = ToilCompleteMode.Never;
        wait.initAction = () => waited = 0;
        wait.tickAction = () =>
        {
            waited++;
            pawn.rotationTracker?.FaceTarget(TargetA);
            if (waited > 30 && (Doctor == null || Doctor.Dead || Doctor.Destroyed || Doctor.CurJobDef != BodyFluidDefOf.BodyFluid_CoopNeuralUnbind))
                ReadyForNextToil();
            else if (waited > 4500)
                ReadyForNextToil();
        };
        yield return wait;
    }
}

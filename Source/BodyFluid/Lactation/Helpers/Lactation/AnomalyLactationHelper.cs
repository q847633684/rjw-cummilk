using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace BodyFluid.Lactation;

/// <summary>
/// 4.3 Anomaly 镇静乳剂：对收容实体使用/喂服，降低活跃度并挂载镇静 Hediff（延长越狱间隔）。
/// </summary>
public class CompProperties_ContainmentSedative : CompProperties
{
    public float activityDrop = 0.35f;
    public float sedativeSeverity = 1f;

    public CompProperties_ContainmentSedative()
    {
        compClass = typeof(Comp_ContainmentSedative);
    }
}

public class Comp_ContainmentSedative : ThingComp
{
    public CompProperties_ContainmentSedative Props => (CompProperties_ContainmentSedative)props;

    public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
    {
        foreach (FloatMenuOption opt in base.CompFloatMenuOptions(selPawn))
            yield return opt;

        if (!ModsConfig.AnomalyActive || selPawn == null || !selPawn.IsColonistPlayerControlled || selPawn.Map == null)
            yield break;
        if (!selPawn.CanReserveAndReach(parent, PathEndMode.ClosestTouch, Danger.Some))
            yield break;

        JobDef jobDef = DefDatabase<JobDef>.GetNamedSilentFail("BodyFluid_AdministerContainmentSedative");
        if (jobDef == null) yield break;

        List<Thing> holders = selPawn.Map.listerThings.ThingsInGroup(ThingRequestGroup.EntityHolder);
        if (holders == null || holders.Count == 0) yield break;

        var targets = new List<FloatMenuOption>();
        for (int i = 0; i < holders.Count; i++)
        {
            Thing holder = holders[i];
            Pawn entity = holder?.TryGetComp<CompEntityHolder>()?.HeldPawn;
            if (entity == null || entity.Dead || entity.Destroyed) continue;
            if (!selPawn.CanReserveAndReach(holder, PathEndMode.Touch, Danger.Some)) continue;

            Thing capturedHolder = holder;
            Pawn capturedEntity = entity;
            targets.Add(new FloatMenuOption(
                "BodyFluid.AdministerSedativeTarget".Translate(capturedEntity.LabelShort),
                () =>
                {
                    Job job = JobMaker.MakeJob(jobDef, capturedHolder, parent);
                    job.count = 1;
                    selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                }));
        }

        if (targets.Count == 0) yield break;
        if (targets.Count == 1)
        {
            yield return targets[0];
            yield break;
        }

        yield return new FloatMenuOption(
            "BodyFluid.AdministerSedativeSubmenu".Translate(parent.LabelShort, targets.Count),
            () => Find.WindowStack.Add(new FloatMenu(targets)));
    }
}

/// <summary>4.3 将收容镇静乳剂喂服/施用于收容平台上的实体。</summary>
public class JobDriver_AdministerContainmentSedative : JobDriver
{
    const TargetIndex HolderInd = TargetIndex.A;
    const TargetIndex ItemInd = TargetIndex.B;
    const int ApplyTicks = 240;

    Thing HolderThing => job.GetTarget(HolderInd).Thing;
    Thing SedativeItem => job.GetTarget(ItemInd).Thing;
    Pawn HeldEntity => HolderThing?.TryGetComp<CompEntityHolder>()?.HeldPawn;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        return pawn.Reserve(HolderThing, job, 1, -1, null, errorOnFailed)
            && pawn.Reserve(SedativeItem, job, 1, 1, null, errorOnFailed);
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(HolderInd);
        this.FailOn(() => !ModsConfig.AnomalyActive || HeldEntity == null || HeldEntity.Dead);

        yield return Toils_Goto.GotoThing(ItemInd, PathEndMode.ClosestTouch)
            .FailOnDespawnedNullOrForbidden(ItemInd);
        yield return Toils_Haul.StartCarryThing(ItemInd, putRemainderInQueue: false, subtractNumTakenFromJobCount: false)
            .FailOnDestroyedNullOrForbidden(ItemInd);
        yield return Toils_Goto.GotoThing(HolderInd, PathEndMode.Touch);
        yield return Toils_General.Wait(ApplyTicks)
            .FailOnDestroyedNullOrForbidden(HolderInd)
            .FailOnCannotTouch(HolderInd, PathEndMode.Touch)
            .WithProgressBarToilDelay(HolderInd);

        yield return Toils_General.DoAtomic(() =>
        {
            Pawn entity = HeldEntity;
            if (entity == null || entity.Dead) return;

            Comp_ContainmentSedative comp = SedativeItem?.TryGetComp<Comp_ContainmentSedative>();
            float activityDrop = comp?.Props.activityDrop ?? 0.35f;
            float sev = comp?.Props.sedativeSeverity ?? 1f;

            CompActivity act = entity.TryGetComp<CompActivity>();
            if (act != null && activityDrop > 0f)
                act.AdjustActivity(-activityDrop);

            HediffDef sedDef = DefDatabase<HediffDef>.GetNamedSilentFail("BodyFluid_ContainmentSedated");
            if (sedDef != null && entity.health != null)
            {
                Hediff h = entity.health.GetOrAddHediff(sedDef);
                if (h != null) h.Severity = Mathf.Max(h.Severity, sev);
            }

            if (SedativeItem != null && !SedativeItem.Destroyed)
                SedativeItem.SplitOff(1).Destroy();

            Messages.Message(
                "BodyFluid.ContainmentSedativeApplied".Translate(pawn.LabelShort, entity.LabelShort),
                entity,
                MessageTypeDefOf.PositiveEvent,
                historical: false);
        });
    }
}

/// <summary>
/// 4.3 诡秘乳压（WeirdMilkPressure）排空结算 + 镇静乳剂延缓实体越狱 MTB 补丁。
/// </summary>
public static class AnomalyLactationHelper
{
    public const int WeirdDrainBioferriteMin = 3;
    public const int WeirdDrainBioferriteMax = 6;
    public const float WeirdDrainKnowledgeAmount = 2.5f;

    /// <summary>挤奶或护理主动排空角色身上的 BodyFluid_WeirdMilkPressure，析出少量活铁并推进暗黑研究。</summary>
    public static bool TryDrainWeirdMilkPressure(Pawn subject, Pawn actor)
    {
        if (!ModsConfig.AnomalyActive || subject?.health?.hediffSet == null) return false;
        HediffDef weirdDef = DefDatabase<HediffDef>.GetNamedSilentFail("BodyFluid_WeirdMilkPressure");
        if (weirdDef == null) return false;
        Hediff weird = subject.health.hediffSet.GetFirstHediffOfDef(weirdDef);
        if (weird == null) return false;

        float factor = Mathf.Clamp(weird.Severity, 0.35f, 1f);
        subject.health.RemoveHediff(weird);

        int bioferriteCount = 0;
        if (ThingDefOf.Bioferrite != null && subject.MapHeld != null)
        {
            bioferriteCount = Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(WeirdDrainBioferriteMin, WeirdDrainBioferriteMax, factor)));
            Thing bioferrite = ThingMaker.MakeThing(ThingDefOf.Bioferrite);
            bioferrite.stackCount = bioferriteCount;
            IntVec3 dropCell = actor?.Spawned == true && actor.Map == subject.MapHeld ? actor.Position : subject.PositionHeld;
            GenPlace.TryPlaceThing(bioferrite, dropCell, subject.MapHeld, ThingPlaceMode.Near);
        }

        float knowledgeGain = WeirdDrainKnowledgeAmount * factor;
        if (Find.ResearchManager != null && KnowledgeCategoryDefOf.Basic != null)
        {
            KnowledgeCategoryDef cat = Find.ResearchManager.GetProject(KnowledgeCategoryDefOf.Advanced) != null
                ? KnowledgeCategoryDefOf.Advanced
                : KnowledgeCategoryDefOf.Basic;
            Find.ResearchManager.ApplyKnowledge(cat, knowledgeGain);
        }

        if (subject.Faction == Faction.OfPlayer || actor?.Faction == Faction.OfPlayer)
        {
            Messages.Message(
                "BodyFluid.WeirdMilkPressureDrained".Translate(
                    subject.LabelShort,
                    bioferriteCount.ToString(),
                    knowledgeGain.ToString("F1")),
                subject,
                MessageTypeDefOf.PositiveEvent,
                historical: true);
        }
        return true;
    }
}

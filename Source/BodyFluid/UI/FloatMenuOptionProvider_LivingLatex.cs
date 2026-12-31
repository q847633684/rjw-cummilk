using System;
using System.Collections.Generic;
using BodyFluid.Core;
using BodyFluid.Lactation;
using BodyFluid.Latex;
using RimWorld;
using Verse;
using Verse.AI;

namespace BodyFluid.UI;

/// <summary>
/// 活性乳胶衣战地应急修补右键菜单（仅右键，无底部 Gizmo）：
/// - 右击地面同产主 BodyFluid_LivingLatex 精华 → 走近修补身上受损的活性乳胶衣；
/// - 右击自己（随身携带同产主精华）→ 原地消耗背包精华修补身上受损的活性乳胶衣。
/// </summary>
public class FloatMenuOptionProvider_LivingLatex : FloatMenuOptionProvider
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
        if (!base.TargetThingValid(thing, context)) return false;
        if (thing == null || !thing.Spawned) return false;
        if (thing is Pawn p)
            return p == context.FirstSelectedPawn;
        if (BodyFluidDefOf.BodyFluid_LivingLatex == null || thing.def != BodyFluidDefOf.BodyFluid_LivingLatex)
            return false;
        return thing.TryGetComp<Comp_LivingLatexFluid>() != null;
    }

    public override IEnumerable<FloatMenuOption> GetOptionsFor(Thing clickedThing, FloatMenuContext context)
    {
        Pawn selPawn = context.FirstSelectedPawn;
        if (selPawn == null || selPawn.Faction != Faction.OfPlayer) yield break;
        if (selPawn.apparel?.WornApparel == null) yield break;

        bool armbound = BodyPortResolver.IsWearingArmbinder(selPawn);

        // 右击自己：使用随身背包中的同产主活性乳胶精华修补
        if (clickedThing is Pawn targetPawn)
        {
            if (targetPawn != selPawn) yield break;
            List<Apparel> wornSelf = selPawn.apparel.WornApparel;
            for (int i = 0; i < wornSelf.Count; i++)
            {
                Apparel ap = wornSelf[i];
                if (ap == null || ap.def?.useHitPoints != true || ap.HitPoints >= ap.MaxHitPoints) continue;
                if (ap.TryGetComp<Comp_LivingLatexSuit>() == null) continue;
                Thing fluid = Comp_LivingLatexSuit.FindMatchingFluidOnPawn(selPawn, ap);
                if (fluid == null) continue;

                int missingHp = ap.MaxHitPoints - ap.HitPoints;
                int needed = Comp_LivingLatexSuit.RepairCostFor(missingHp);
                int planned = Math.Min(needed, fluid.stackCount);
                string repairLabel = "BodyFluid.LivingLatex.FieldRepairOption".Translate(ap.LabelCap, planned, needed);
                if (armbound)
                {
                    yield return new FloatMenuOption(repairLabel + " (" + "BodyFluid.FailArmbinderHands".Translate() + ")", null);
                    continue;
                }
                Apparel capSuit = ap;
                yield return new FloatMenuOption(repairLabel, () =>
                {
                    Thing currentFluid = Comp_LivingLatexSuit.FindMatchingFluidOnPawn(selPawn, capSuit);
                    if (currentFluid == null || capSuit.Destroyed || capSuit.Wearer != selPawn || capSuit.HitPoints >= capSuit.MaxHitPoints) return;
                    Comp_LivingLatexSuit.TryFieldRepair(selPawn, currentFluid, capSuit);
                });
            }
            yield break;
        }

        // 右击地面活性乳胶精华：前往拾取并修补
        if (BodyFluidDefOf.BodyFluid_FieldRepairLivingLatex == null) yield break;
        if (!selPawn.CanReach(clickedThing, PathEndMode.ClosestTouch, Danger.Some)) yield break;
        if (!selPawn.CanReserve(clickedThing)) yield break;

        List<Apparel> worn = selPawn.apparel.WornApparel;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap == null || ap.def?.useHitPoints != true) continue;
            if (ap.HitPoints >= ap.MaxHitPoints) continue;
            if (ap.TryGetComp<Comp_LivingLatexSuit>() == null) continue;
            if (!Comp_LivingLatexSuit.ProducerMatches(clickedThing, ap)) continue;

            int missingHp = ap.MaxHitPoints - ap.HitPoints;
            int needed = Comp_LivingLatexSuit.RepairCostFor(missingHp);
            int planned = Math.Min(needed, clickedThing.stackCount);
            Apparel targetSuit = ap;
            string repairLabel = "BodyFluid.LivingLatex.FieldRepairOption".Translate(targetSuit.LabelCap, planned, needed);
            if (armbound)
            {
                yield return new FloatMenuOption(repairLabel + " (" + "BodyFluid.FailArmbinderHands".Translate() + ")", null);
                continue;
            }
            yield return new FloatMenuOption(
                repairLabel,
                () =>
                {
                    if (clickedThing.Destroyed || !clickedThing.Spawned) return;
                    if (targetSuit.Destroyed || targetSuit.Wearer != selPawn) return;
                    if (targetSuit.HitPoints >= targetSuit.MaxHitPoints) return;
                    Job job = JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_FieldRepairLivingLatex, clickedThing);
                    job.count = targetSuit.thingIDNumber;
                    selPawn.jobs?.TryTakeOrderedJob(job, JobTag.Misc);
                });
        }
    }
}

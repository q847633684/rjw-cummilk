using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Fluids.Lactation.Helpers;

public static class MenuHelper
{
    internal static bool ShouldShowInjectMenu(this Thing thing)
    {
        Pawn pawn = thing as Pawn ?? (thing as Building_HoldingPlatform)?.HeldPawn;
        if (pawn == null) { return false; }
        if (!pawn.IsMilkable()) { return false; }

        bool isMech = pawn.IsColonyMech;
        bool isColonist = pawn.IsFreeNonSlaveColonist;
        bool isSlave = pawn.IsSlaveOfColony;
        bool isPrisoner = pawn.IsPrisonerOfColony;
        bool isAnimal = pawn.IsNormalAnimal() && pawn.Faction == Faction.OfPlayer;

        if (MilkCumSettings.showMechOptions && isMech) { return true; }
        if (MilkCumSettings.showColonistOptions && pawn.IsFreeNonSlaveColonist) { return true; }
        if (MilkCumSettings.showSlaveOptions && pawn.IsSlaveOfColony) { return true; }
        if (MilkCumSettings.showPrisonerOptions && pawn.IsPrisonerOfColony) { return true; }
        if (MilkCumSettings.showAnimalOptions && isAnimal) { return true; }
        bool isMisc = !isMech && !isColonist && !isSlave && !isPrisoner && !isAnimal;
        if (MilkCumSettings.showMiscOptions && (pawn.IsOnHoldingPlatform || isMisc)) { return true; }
        return false;
    }
    internal static IEnumerable<FloatMenuOption> InjectMenuOptions(this Thing thing, Pawn actor)
    {
        Map map = thing.MapHeld;
        ListerThings listerThings = map.listerThings;
        Pawn pawn = thing as Pawn ?? (thing as Building_HoldingPlatform)?.HeldPawn;
        if (pawn == null) { yield break; } // This should never happen, but just in case
        Thing firstProlactinInStorage = listerThings.ThingsOfDef(MilkCumDefOf.EM_Prolactin).FirstOrDefault(t => t.IsInAnyStorage());
        if (firstProlactinInStorage != null && !(pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Lactating)?.Severity >= 1f))
        {
            yield return new FloatMenuOption(Lang.GiveTo(MilkCumDefOf.EM_Prolactin.label, thing.LabelShort), delegate
            {
                Thing target = listerThings.ThingsOfDef(MilkCumDefOf.EM_Prolactin).FirstOrDefault(t => t.IsInAnyStorage());
                if (target != null)
                {
                    Job job = new Job(MilkCumDefOf.EM_InjectLactatingDrug, target, pawn) { count = 1 };
                    actor.jobs.TryTakeOrderedJob(job);
                }
            }, MilkCumDefOf.EM_Prolactin);
        }
        Thing firstLucilactinInStorage = listerThings.ThingsOfDef(MilkCumDefOf.EM_Lucilactin).FirstOrDefault(t => t.IsInAnyStorage());
        if (firstLucilactinInStorage != null)
        {
            yield return new FloatMenuOption(Lang.GiveTo(MilkCumDefOf.EM_Lucilactin.label, thing.LabelShort), delegate
            {
                Thing target = listerThings.ThingsOfDef(MilkCumDefOf.EM_Lucilactin).FirstOrDefault(t => t.IsInAnyStorage());
                if (target != null)
                {
                    Job job = new Job(MilkCumDefOf.EM_InjectLactatingDrug, target, pawn) { count = 1 };
                    actor.jobs.TryTakeOrderedJob(job);
                }
            }, MilkCumDefOf.EM_Lucilactin);
        }
        Thing firstAntilactinInStorage = MilkCumDefOf.EM_Antilactin != null
            ? listerThings.ThingsOfDef(MilkCumDefOf.EM_Antilactin).FirstOrDefault(t => t.IsInAnyStorage())
            : null;
        if (firstAntilactinInStorage != null && pawn.health?.hediffSet?.HasHediff(HediffDefOf.Lactating) == true)
        {
            yield return new FloatMenuOption(Lang.GiveTo(MilkCumDefOf.EM_Antilactin.label, thing.LabelShort), delegate
            {
                Thing target = listerThings.ThingsOfDef(MilkCumDefOf.EM_Antilactin).FirstOrDefault(t => t.IsInAnyStorage());
                if (target != null)
                {
                    Job job = new Job(MilkCumDefOf.EM_InjectLactatingDrug, target, pawn) { count = 1 };
                    actor.jobs.TryTakeOrderedJob(job);
                }
            }, MilkCumDefOf.EM_Antilactin);
        }
    }
    internal static IEnumerable<FloatMenuOption> BreastfeedMenuOptions(this Thing thing, Pawn actor)
    {
        Pawn pawn = thing as Pawn ?? (thing as Building_HoldingPlatform)?.HeldPawn;
        if (pawn == null) { yield break; }
        // actor 已禁用育儿/哺乳工作类型时，不显示喂奶/吸奶选项
        if (actor.workSettings != null
            && (actor.WorkTypeIsDisabled(WorkTypeDefOf.Childcare) || actor.IsWorkTypeDisabledByAge(WorkTypeDefOf.Childcare, out _)))
        { yield break; }
        // 产奶者（actor）去喂 吸奶者（pawn）：须在产奶者的「谁可以用我的奶」中允许 pawn
        if (actor.CanBreastfeedNow(pawn, out _) && MilkPermissionExtensions.IsAllowedBreastfeed(actor, pawn))
        {
            yield return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(Lang.Join(Lang.Breastfeed, pawn.LabelShort), delegate
                {
                    actor.jobs.TryTakeOrderedJob(new Job(MilkCumDefOf.EM_ForcedBreastfeed, pawn) { count = 1 });
                }, actor.MilkDef()), actor, pawn);
        }
        // 吸奶者（actor）去吸 产奶者（pawn）的奶：须在产奶者（pawn）的「谁可以用我的奶」中允许 actor
        if (pawn.CanBreastfeedNow(actor, out _) && MilkPermissionExtensions.IsAllowedBreastfeed(pawn, actor))
        {
            string suckleLabel = "EM.MenuSuckleFrom".Translate(pawn.LabelShort);
            yield return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(suckleLabel, delegate
            {
                actor.jobs.TryTakeOrderedJob(new Job(MilkCumDefOf.EM_ActiveSuckle, pawn) { count = 1 });
            }, actor.MilkDef()), actor, pawn);
        }
    }
}
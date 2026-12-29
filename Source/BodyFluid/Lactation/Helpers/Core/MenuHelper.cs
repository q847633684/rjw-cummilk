using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

public static class MenuHelper
{
    internal static bool ShouldShowInjectMenu(this Thing thing)
    {
        Pawn pawn = thing as Pawn ?? (thing as Building_HoldingPlatform)?.HeldPawn;
        if (pawn == null) { return false; }
        if (!pawn.IsMilkable()) { return false; }
        if (BodyFluidSettings.showMechOptions && pawn.IsColonyMech && MechanitorUtility.IsMechanitor(pawn)) { return true; }
        if (BodyFluidSettings.showColonistOptions && pawn.IsFreeNonSlaveColonist) { return true; }
        if (BodyFluidSettings.showSlaveOptions && pawn.IsSlaveOfColony) { return true; }
        if (BodyFluidSettings.showPrisonerOptions && pawn.IsPrisonerOfColony) { return true; }
        if (BodyFluidSettings.showAnimalOptions && pawn.IsNormalAnimal() && pawn.Faction == Faction.OfPlayer) { return true; }
        if (BodyFluidSettings.showMiscOptions && (pawn.IsOnHoldingPlatform || pawn.Faction == Faction.OfPlayer)) { return true; }
        return false;
    }

    /// <summary>
    /// 找一份可供 actor 给目标注射的药：先背包，再地图上最近可达、未禁止、可预约的堆。
    /// 不要求 IsInAnyStorage（地上/空投也可用）。见 记忆库/药品.md。
    /// </summary>
    internal static Thing FindInjectDrug(Pawn actor, ThingDef drugDef)
    {
        if (actor == null || drugDef == null) return null;
        if (actor.inventory?.innerContainer != null)
        {
            foreach (Thing t in actor.inventory.innerContainer)
            {
                if (t?.def == drugDef && t.IngestibleNow)
                    return t;
            }
        }
        Map map = actor.MapHeld;
        if (map == null) return null;
        // 地图上该 Def 一件都没有时跳过 GenClosest（右键每个小人否则会白跑 9999 寻路）
        if (map.listerThings.ThingsOfDef(drugDef).Count == 0) return null;
        return GenClosest.ClosestThingReachable(
            actor.PositionHeld,
            map,
            ThingRequest.ForDef(drugDef),
            PathEndMode.ClosestTouch,
            TraverseParms.For(actor),
            9999f,
            t => t != null
                && !t.IsForbidden(actor)
                && t.IngestibleNow
                && actor.CanReserve(t, 10, 1));
    }

    internal static IEnumerable<FloatMenuOption> InjectMenuOptions(this Thing thing, Pawn actor)
    {
        Pawn pawn = thing as Pawn ?? (thing as Building_HoldingPlatform)?.HeldPawn;
        if (pawn == null || actor == null) yield break;

        FloatMenuOption prolactin = TryCreateInjectOption(thing, actor, pawn, BodyFluidDefOf.BodyFluid_Prolactin);
        if (prolactin != null) yield return prolactin;
        FloatMenuOption lucilactin = TryCreateInjectOption(thing, actor, pawn, BodyFluidDefOf.BodyFluid_Lucilactin);
        if (lucilactin != null) yield return lucilactin;
    }

    private static FloatMenuOption TryCreateInjectOption(Thing thing, Pawn actor, Pawn target, ThingDef drugDef)
    {
        if (drugDef == null) return null;
        Thing found = FindInjectDrug(actor, drugDef);
        if (found == null) return null;
        Thing snapshot = found;
        return new FloatMenuOption(Lang.GiveTo(drugDef.label, thing.LabelShort), delegate
        {
            Thing chosen = FindInjectDrug(actor, drugDef) ?? snapshot;
            if (chosen == null) return;
            Job job = JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_InjectLactatingDrug, chosen, target);
            job.count = 1;
            actor.jobs.TryTakeOrderedJob(job);
        }, drugDef);
    }

    internal static IEnumerable<FloatMenuOption> BreastfeedMenuOptions(this Thing thing, Pawn actor)
    {
        Pawn pawn = thing as Pawn ?? (thing as Building_HoldingPlatform)?.HeldPawn;
        if (pawn == null) { yield break; }
        // 右键哺乳：产主自钥（或未锁）；未开锁扣池仍由 DrainForConsume 兜底，派工带开锁 toil
        if (actor.CanBreastfeedNow(pawn, out _)
            && !BodyFluid.Lactation.BodyPortResolver.IsMouthBlocked(pawn, out _)
            && BodyFluid.Lactation.AccessPolicy.CanUsePort(actor, actor, BodyFluid.Data.UnifiedBodyPort.Breasts, out _))
        {
            yield return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(Lang.Join(Lang.Breastfeed, pawn.LabelShort), delegate
                {
                    actor.jobs.TryTakeOrderedJob(new Job(BodyFluidDefOf.BodyFluid_ForcedBreastfeed, pawn) { count = 1 });
                }, actor.MilkDef()), actor, pawn);
        }
        // RISK-03：Beer.ingestible 判空（其它 Mod 改动 Def 时避免 NRE）。
        string roomName = "BodyFluid.PossessiveItem".Translate().Replace("{PAWN_labelShort}", pawn.LabelShort).Replace("{1}", Lang.Milk);
        string suckleText = Lang.Join(ThingDefOf.Beer?.ingestible != null
            ? ThingDefOf.Beer.ingestible.ingestCommandString.Replace("{0}", roomName)
            : roomName);
        // 主动吸奶：拒挤另拦；名单可被持钥强行跳过；锁具走 AccessPolicy
        bool keyOverride = BodyFluid.Lactation.BodyPortResolver.HasBreastAccessGate(pawn)
            && BodyFluid.Lactation.AccessPolicy.CanUsePort(actor, pawn, BodyFluid.Data.UnifiedBodyPort.Breasts, out _, actorPort: BodyFluid.Data.UnifiedBodyPort.Head);
        bool lockedEngorged = BodyFluid.RJW.RjwBondageHelper.IsBreastChastityLocked(pawn)
            && (pawn.Comp_BodyFluidMilkable()?.Fullness ?? 0f)
                >= (pawn.Comp_BodyFluidMilkable()?.maxFullness ?? 1f) * 0.75f;
        // 持钥短排解：锁着且偏满时，持钥者可开锁吸一截（不再要求名单/囚奴额外条件）
        if (lockedEngorged && keyOverride
            && (!pawn.RaceProps.Humanlike || pawn.IsAdult())
            && (!actor.RaceProps.Humanlike || actor.IsAdult())
            && !LactationSocialHelper.IsRefusingMilking(pawn)
            && AccessGate.Can(AccessGateAction.Suckle, actor, pawn, out _, BodyFluid.Data.UnifiedBodyPort.Breasts))
        {
            yield return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(
                "BodyFluid.KeyholderReliefSuckle".Translate(pawn.LabelShort),
                delegate
                {
                    actor.jobs.TryTakeOrderedJob(new Job(BodyFluidDefOf.BodyFluid_ActiveSuckle, pawn) { count = 1 });
                }, pawn.MilkDef()), actor, pawn);
        }
        else if (!LactationSocialHelper.IsRefusingMilking(pawn)
            && pawn.CanBreastfeedNow(actor, out _, ignoreSucklerList: keyOverride)
            && BodyFluid.Lactation.AccessPolicy.CanUsePort(actor, pawn, BodyFluid.Data.UnifiedBodyPort.Breasts, out _, actorPort: BodyFluid.Data.UnifiedBodyPort.Head))
        {
            yield return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(suckleText, delegate
            {
                actor.jobs.TryTakeOrderedJob(new Job(BodyFluidDefOf.BodyFluid_ActiveSuckle, pawn) { count = 1 });
            }, actor.MilkDef()), actor, pawn);
        }

        if (BodyFluidDefOf.BodyFluid_PartnerEmptyAssist != null
            && LactationSocialHelper.CanOfferPartnerEmptyAssist(actor, pawn)
            && BodyFluid.Lactation.AccessPolicy.CanUsePort(actor, pawn, BodyFluid.Data.UnifiedBodyPort.Breasts, out _, needsHands: true))
        {
            yield return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(
                "BodyFluid.PartnerEmptyAssistMenu".Translate(pawn.LabelShort),
                delegate
                {
                    actor.jobs.TryTakeOrderedJob(new Job(BodyFluidDefOf.BodyFluid_PartnerEmptyAssist, pawn) { count = 1 });
                }, pawn.MilkDef()), actor, pawn);
        }
    }
}

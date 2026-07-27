using System.Collections.Generic;
using System.Linq;
using MilkCum.CattleConditioning;
using MilkCum.Core;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;
using MilkCum.Fluids.Cum.Cumflation;

namespace MilkCum.Fluids.Lactation.Givers;
[StaticConstructorOnStartup]
public class WorkGiver_MilkCumMilk : WorkGiver_Milk
{
    protected override CompHasGatherableBodyResource GetComp(Pawn animal)
    {
        return animal.CompEquallyMilkable();
    }

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        Pawn target = t as Pawn ?? t?.TryGetComp<CompEntityHolder>()?.HeldPawn;
        if (target == null
        || target == pawn
        || target.IsForbiddenHeld(pawn)
        || target.InAggroMentalState
        || target.IsFormingCaravan()
        || !target.CanCasuallyInteractNow(false, true) //Allow sleeping pawns to be milked
        || ShouldDeferMilkingForCurrentJob(target, forced)
        || !target.IsLactating()
        || !MilkPermissionExtensions.IsAllowedHandMilking(target, pawn)
        || target.GetDefaultMilkSetting() == null)
        {
            return false;
        }
        CompEquallyMilkable comp = target.CompEquallyMilkable();
        if (comp?.ActiveAndFull == true)
        {
            // 若目标同时有较高 Cumflation 且奶量并不高，优先让其执行泄精相关 Job。
            var cumflation = CumflationUtility.GetOrCreateCumflationHediff(target);
            if (cumflation != null && cumflation.Severity > 0.75f && comp.Fullness < comp.maxFullness * 0.75f && !forced)
            {
                return false;
            }
            return pawn.CanReserve(target, 1, -1, null, forced);
        }
        return false;
    }

    /// <summary>
    /// 是否因目标当前 Job 应推迟挤奶。对齐原版 <c>casualInterruptible</c>：
    /// 拦「对另一小人做事」与不可随意打断的连续工作；娱乐/派工占用非床建筑仍拦；
    /// 不再把「TargetA 是任意非床建筑」（如搬运落点）一律当成连续 Job，减少误拦。
    /// </summary>
    internal static bool ShouldDeferMilkingForCurrentJob(Pawn target, bool forced)
    {
        Job job = target?.CurJob;
        if (job == null) return false;

        // 正在对另一小人做事（被挤/被治疗/社交等）——始终不打断
        if (job.GetTarget(TargetIndex.A).Thing is Pawn)
            return true;

        JobDef def = job.def;
        if (def == null) return false;

        // 玩家强制挤奶：仅当 Job 本身不可随意打断时才推迟
        if (forced)
            return !def.casualInterruptible;

        if (!def.casualInterruptible)
            return true;

        // 连续占用非床建筑：娱乐或派工（工作台/研究等）；搬运落点等不拦
        if (job.GetTarget(TargetIndex.A).Thing is Building building && building is not Building_Bed)
        {
            if (def.joyKind != null) return true;
            if (job.workGiverDef != null) return true;
        }

        return false;
    }

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (!HasJobOnThing(pawn, t, forced))
            return null;
        Pawn target = t as Pawn ?? t?.TryGetComp<CompEntityHolder>()?.HeldPawn;
        if (McHandMilkingDispatch.ShouldUseMcHandMilkHumanJob(pawn, target))
            return JobMaker.MakeJob(MilkCumDefOf.MC_HandMilkHuman, target);
        return base.JobOnThing(pawn, t, forced);
    }

    public override bool ShouldSkip(Pawn pawn, bool forced = false)
    {
        foreach (Pawn target in PotentialWorkThingsGlobal(pawn).OfType<Pawn>())
        {
            CompEquallyMilkable comp = target.CompEquallyMilkable();
            if (comp?.ActiveAndFull == true)
            {
                return false;
            }
        }
        return true;
    }
	public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
	{
		IEnumerable<Thing> colony = pawn.Map.AllColonyPawns();
		if (!MilkCumSettings.aiPreferHighFullnessTargets)
		{
			return colony;
		}
		// 优先满度更高的目标，减少溢出。
		return colony
			.OrderByDescending(t =>
			{
				Pawn p = t as Pawn ?? t?.TryGetComp<CompEntityHolder>()?.HeldPawn;
				return p?.CompEquallyMilkable()?.Fullness ?? 0f;
			});
	}
}

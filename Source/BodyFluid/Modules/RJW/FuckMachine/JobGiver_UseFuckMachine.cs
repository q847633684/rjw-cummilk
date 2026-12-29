using RimWorld;
using rjw;
using Verse;
using Verse.AI;

namespace BodyFluid.RJW;

public class ThinkNode_ConditionalCanUseFuckMachine : ThinkNode_Conditional
{
    protected override bool Satisfied(Pawn p)
    {
        if (p?.Map == null || p.Drafted) return false;
        if (xxx.is_animal(p) || p.HostileTo(Faction.OfPlayer)) return false;
        return p.needs?.TryGetNeed<Need_Sex>() != null;
    }
}

public class ThinkNode_ChancePerHour_UsingFuckMachine : ThinkNode_ChancePerHour
{
    protected override float MtbHours(Pawn p) => 8f;
}

public class JobGiver_UseFuckMachine : ThinkNode_JobGiver
{
    protected override Job TryGiveJob(Pawn pawn)
    {
        if (pawn.Drafted) return null;
        if (!RJWSettings.WildMode)
        {
            if (!xxx.is_healthy(pawn) || (!SexUtility.ReadyForLovin(pawn) && !xxx.is_frustrated(pawn)))
                return null;
        }
        if (pawn.jobs?.curJob != null && pawn.jobs.curJob.def != JobDefOf.LayDown)
            return null;
        if (!(pawn.Faction?.IsPlayer ?? false) && !pawn.IsPrisonerOfColony)
            return null;

        // 自动灌入先于骑乘孔位硬检：持钥封具走 CanStartInject（requireAccessibleSeal: false）
        Building_FuckMachine inject = FuckMachineRegistry.FindInjectFor(pawn);
        if (inject != null)
        {
            JobDef receiveDef = DefDatabase<JobDef>.GetNamedSilentFail("ReceiveFM");
            if (receiveDef != null)
                return FuckMachineTankInject.MakeReceiveJob(receiveDef, inject, inject.ResolveOrificeFor(pawn));
        }

        if (!FuckMachineAccess.HasAnyUsableOrifice(pawn))
            return null;

        Building_FuckMachine best = FuckMachineRegistry.FindFor(pawn);
        if (best == null) return null;
        JobDef def = DefDatabase<JobDef>.GetNamedSilentFail("UseFM");
        return def == null ? null : JobMaker.MakeJob(def, best);
    }
}

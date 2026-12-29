using HarmonyLib;
using BodyFluid.Core;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Latex;

public class HediffCompProperties_LatexVacuumBed : HediffCompProperties
{
    public HediffCompProperties_LatexVacuumBed()
    {
        compClass = typeof(HediffComp_LatexVacuumBed);
    }
}

/// <summary>
/// 自愈校验真空乳胶床联动 Hediff：离床、读档或拆床后立即自删，绝不残留。
/// </summary>
public class HediffComp_LatexVacuumBed : HediffComp
{
    const int CheckIntervalTicks = 250;
    int tickAccum;

    public override void CompPostTickInterval(ref float severityAdjustment, int delta)
    {
        base.CompPostTickInterval(ref severityAdjustment, delta);
        tickAccum += delta;
        if (tickAccum < CheckIntervalTicks) return;
        tickAccum = 0;

        Pawn p = Pawn;
        if (p == null || p.Dead || p.CurrentBed() is not Building_LatexBed)
            p?.health?.RemoveHediff(parent);
    }
}

/// <summary>
/// 处于 Stage 2（深度真空负压锁定）且床体通电开启真空拘束模式时，拦截主动离床 Job；
/// 放行卧床、手术/治疗、急救、火灾逃生与征召/持钥者强制指令。
/// </summary>
[HarmonyPatch(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.StartJob))]
public static class Patch_LatexVacuumBed_PreventLeave
{
    static AccessTools.FieldRef<Pawn_JobTracker, Pawn> _pawnField;

    public static bool Prepare()
    {
        _pawnField = AccessTools.FieldRefAccess<Pawn_JobTracker, Pawn>("pawn");
        return _pawnField != null;
    }

    public static bool Prefix(Pawn_JobTracker __instance, Job newJob)
    {
        if (__instance == null || newJob?.def == null) return true;
        Pawn pawn = _pawnField(__instance);
        if (pawn == null || pawn.Dead || pawn.Downed || pawn.Drafted) return true;

        HediffDef vacDef = BodyFluidDefOf.BodyFluid_Hediff_LatexVacuumBed;
        if (vacDef == null || pawn.health?.hediffSet == null) return true;
        Hediff vac = pawn.health.hediffSet.GetFirstHediffOfDef(vacDef);
        if (vac == null || vac.Severity < 0.80f) return true;

        if (pawn.CurrentBed() is not Building_LatexBed bed || !bed.IsPowered || !bed.vacuumRestraintMode)
            return true;
        if (bed.Map != null && FireUtility.ContainsStaticFire(bed.Position, bed.Map))
            return true;
        if (IsAllowedWhileRestrained(newJob.def))
            return true;

        if (newJob.playerForced)
        {
            Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(pawn);
            Apparel suit = nano?.parent as Apparel;
            if (suit != null && (!AccessGate.IsGearLocked(suit)
                || (BodyFluid.Lactation.BodyPortResolver.HoldsAllRequiredKeys(pawn, pawn, BodyFluid.Data.UnifiedBodyPort.All, physicalOnly: false)
                    && !BodyFluid.Lactation.BodyPortResolver.IsBlockedBySiblingMutualLock(pawn, pawn, isEmergency: false))))
            {
                return true;
            }
        }

        Messages.Message("BodyFluid.LatexBed.VacuumNeedKey".Translate(), pawn, MessageTypeDefOf.RejectInput, false);
        return false;
    }

    static bool IsAllowedWhileRestrained(JobDef def)
        => def == JobDefOf.LayDown
            || def == JobDefOf.LayDownAwake
            || def == JobDefOf.Wait
            || def == JobDefOf.Wait_MaintainPosture
            || def == JobDefOf.Wait_Downed
            || def == JobDefOf.BeatFire
            || def == JobDefOf.Flee
            || def == JobDefOf.FleeAndCower
            || def == JobDefOf.ExtinguishSelf
            || def == JobDefOf.Rescue
            || def == JobDefOf.CarryToCryptosleepCasket
            || def == JobDefOf.TakeToBedToOperate;
}

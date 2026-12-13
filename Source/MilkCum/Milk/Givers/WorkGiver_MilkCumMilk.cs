using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using RimWorld;
using UnityEngine;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Givers;

[StaticConstructorOnStartup]
public class WorkGiver_MilkCumMilk : WorkGiver_Milk
{
    readonly List<Thing> milkCandidates = new();

    protected override CompHasGatherableBodyResource GetComp(Pawn animal)
    {
        return animal.CompMilkCumMilkable();
    }

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        return TryResolveMilkJob(pawn, t, forced, out _, out _);
    }

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (!TryResolveMilkJob(pawn, t, forced, out Pawn target, out Building_Milking spot))
            return null;
        return JobMaker.MakeJob(JobDef, target, spot);
    }

    /// <summary>HasJob / JobOnThing 共用：权限、挤奶点、膨胀门槛、预约只算一遍。</summary>
    private static bool TryResolveMilkJob(Pawn pawn, Thing t, bool forced, out Pawn target, out Building_Milking spot)
    {
        target = null;
        spot = null;
        target = t as Pawn ?? t?.TryGetComp<CompEntityHolder>()?.HeldPawn;
        if (target == null) return false;
        bool entityHeld = target.IsEntity && target.IsOnHoldingPlatform;
        if (target == pawn
            || target.IsForbiddenHeld(pawn)
            || target.InAggroMentalState
            // 拒挤：他人手挤与机挤均走本 WorkGiver，一并拦截
            || LactationSocialHelper.IsRefusingMilking(target)
            || target.IsFormingCaravan()
            || (!entityHeld && !target.CanCasuallyInteractNow(false, true))
            || target.CurJob?.GetTarget(TargetIndex.A).Thing is Pawn
            || !target.IsLactating()
            || target.GetDefaultMilkSetting() == null
            || (target.CurJob?.GetTarget(TargetIndex.A).Thing is Building building && building is not Building_Bed))
        {
            return false;
        }

        bool hand = MilkPermissionExtensions.IsAllowedHandMilker(target, pawn);
        bool machine = MilkPermissionExtensions.IsAllowedMachineMilker(target, pawn);
        if (!hand && !machine)
        {
            // 持钥强行：右键强制；囚犯/奴隶可由 AI 自动。自由殖民者不自动强挤。
            bool keyForce = BreastAccess.WearerHasAccessGate(target)
                && BreastAccess.CanReachBreasts(pawn, target, out _)
                && (forced || target.IsPrisonerOfColony || target.IsSlaveOfColony);
            if (keyForce)
            {
                hand = true;
                machine = true;
            }
            else
            {
                if (forced)
                    JobFailReason.Is("MilkCum.FailNotOnMilkList".Translate(target.LabelShort));
                return false;
            }
        }

        if (!BreastAccess.CanReachBreasts(pawn, target, out string braFail))
        {
            if (forced)
                JobFailReason.Is(braFail.Translate());
            return false;
        }

        CompMilkCumMilkable comp = target.CompMilkCumMilkable();
        // 强制指令保留原来的找点顺序，未满时仍先给出缺机器提示。
        if (!forced && !CanAutoMilkNow(comp, target))
            return false;

        spot = NursingSpotHelper.PickMilkingSpot(pawn, target, hand, machine);
        if (machine && !hand && spot == null)
        {
            if (forced)
                JobFailReason.Is("MilkCum.FailNoMilkingMachine".Translate());
            return false;
        }

        if (forced && comp?.ActiveAndFull != true)
            return false;

        return pawn.CanReserve(target, 1, -1, null, forced);
    }

    static bool CanAutoMilkNow(CompMilkCumMilkable comp, Pawn target)
    {
        if (comp?.ActiveAndFull != true) return false;
        var cumflation = Cumpilation.Cumflation.CumflationUtility.TryGetCumflationHediff(target);
        if (cumflation != null && cumflation.Severity > 0.75f && comp.Fullness < comp.maxFullness * 0.75f)
            return false;
        return true;
    }

    public override bool ShouldSkip(Pawn pawn, bool forced = false)
    {
        // 勿走 PotentialWorkThingsGlobal（可能排序）；仅探测是否有可挤目标
        foreach (Pawn target in pawn.Map.AllColonyPawns())
        {
            CompMilkCumMilkable comp = target.CompMilkCumMilkable();
            if (comp?.ActiveAndFull == true)
                return false;
        }
        return true;
    }

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        milkCandidates.Clear();
        foreach (Pawn target in pawn.Map.AllColonyPawns())
        {
            if (target?.CompMilkCumMilkable()?.ActiveAndFull == true)
                milkCandidates.Add(target);
        }
        if (MilkCumSettings.aiPreferHighFullnessTargets && milkCandidates.Count > 1)
            SortByFullnessDescending(milkCandidates);
        return milkCandidates;
    }

    static float FullnessOf(Thing thing)
    {
        Pawn p = thing as Pawn ?? thing?.TryGetComp<CompEntityHolder>()?.HeldPawn;
        CompMilkCumMilkable comp = p?.CompMilkCumMilkable();
        if (comp == null) return 0f;
        return comp.Fullness / Mathf.Max(0.01f, comp.maxFullness);
    }

    /// <summary>按满度降序，满度相同保持原顺序。</summary>
    static void SortByFullnessDescending(List<Thing> list)
    {
        for (int i = 1; i < list.Count; i++)
        {
            Thing cur = list[i];
            float curFullness = FullnessOf(cur);
            int j = i - 1;
            while (j >= 0 && FullnessOf(list[j]) < curFullness)
            {
                list[j + 1] = list[j];
                j--;
            }
            list[j + 1] = cur;
        }
    }
}

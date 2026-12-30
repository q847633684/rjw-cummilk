using System.Collections.Generic;
using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using UnityEngine;
using RimWorld.Planet;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

[StaticConstructorOnStartup]
public class WorkGiver_BodyFluidMilk : WorkGiver_Milk
{
    readonly List<Thing> milkCandidates = new();

    protected override CompHasGatherableBodyResource GetComp(Pawn animal)
    {
        return animal.Comp_BodyFluidMilkable();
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
        Comp_BodyFluidMilkable animalComp = target.Comp_BodyFluidMilkable();
        if (animalComp != null && animalComp.UseVanillaAnimalTrack)
        {
            if (target == pawn
                || target.IsForbiddenHeld(pawn)
                || target.InAggroMentalState
                || target.IsFormingCaravan()
                || !target.CanCasuallyInteractNow(false, true)
                || target.CurJob?.GetTarget(TargetIndex.A).Thing is Pawn)
                return false;
            if (!forced && !animalComp.ActiveAndFull)
                return false;
            if (forced && (!animalComp.IsActiveNow || animalComp.Fullness <= 0.01f))
                return false;
            return pawn.CanReserve(target, 1, -1, null, forced);
        }
        if (target.RaceProps.Humanlike && !target.IsAdult())
            return false;
        bool entityHeld = target.IsEntity && target.IsOnHoldingPlatform;
        if (target == pawn
            || target.IsForbiddenHeld(pawn)
            || target.InAggroMentalState
            // 拒挤：仅拦普通自愿挤奶，不拦囚犯/奴隶/倒地/麻醉手术目标
            || (LactationSocialHelper.IsRefusingMilking(target)
                && !target.IsPrisonerOfColony
                && !target.IsSlaveOfColony
                && !AccessGate.IsDownedOrSurgery(target))
            || target.IsFormingCaravan()
            || (!entityHeld && !target.CanCasuallyInteractNow(false, true))
            || target.CurJob?.GetTarget(TargetIndex.A).Thing is Pawn
            || !target.IsLactating()
            || target.GetDefaultMilkSetting() == null
            || (target.CurJob?.GetTarget(TargetIndex.A).Thing is Building building && building is not Building_Bed))
        {
            return false;
        }

        // 访客/盟友不作我方挤奶目标（含自动强挤）
        if (AccessGate.IsVisitorOrAllyOperator(target))
            return false;

        bool hand = AccessGate.PassesWillingness(AccessGateAction.HandMilk, pawn, target, out _);
        bool machine = AccessGate.PassesWillingness(AccessGateAction.MachineMilk, pawn, target, out _);
        if (!hand && !machine)
        {
            // 持钥强行：右键强制；囚犯/奴隶意愿关已由 AccessGate 绕开。自由殖民者不自动强挤。
            bool keyForce = BodyFluid.Lactation.BodyPortResolver.HasBreastAccessGate(target)
                && AccessGate.CanReachBreasts(pawn, target, out _)
                && AccessGate.IsKeyholderForPart(pawn, target, BodyFluid.Data.UnifiedBodyPort.Breasts)
                && forced;
            if (keyForce)
            {
                hand = true;
                machine = true;
            }
            else
            {
                if (forced)
                    JobFailReason.Is("BodyFluid.FailNotOnMilkList".Translate(target.LabelShort));
                return false;
            }
        }

        // 手挤与押送机挤均要求手部自由（产主远程已在 AccessGate.PassesCapability 豁免）
        if (hand && !AccessGate.PassesCapability(AccessGateAction.HandMilk, pawn, target, out string handFail))
        {
            if (!machine)
            {
                if (forced) JobFailReason.Is(handFail.Translate());
                return false;
            }
            hand = false;
        }
        if (machine && !AccessGate.PassesCapability(AccessGateAction.MachineMilk, pawn, target, out string machFail))
        {
            if (!hand)
            {
                if (forced) JobFailReason.Is(machFail.Translate());
                return false;
            }
            machine = false;
        }

        if (!AccessGate.CanReachBreasts(pawn, target, out string braFail))
        {
            if (forced)
                JobFailReason.Is(braFail.Translate());
            return false;
        }

        Comp_BodyFluidMilkable comp = target.Comp_BodyFluidMilkable();
        // 强制指令保留原来的找点顺序，未满时仍先给出缺机器提示。
        if (!forced && !CanAutoMilkNow(comp, target))
            return false;
        if (forced && (comp?.IsActiveNow != true || comp.TotalPoolEquivalent() <= 0.01f))
            return false;

        spot = NursingSpotHelper.PickMilkingSpot(pawn, target, hand, machine);
        if (machine && !hand && spot == null)
        {
            if (forced)
                JobFailReason.Is("BodyFluid.FailNoMilkingMachine".Translate());
            return false;
        }

        // 右键强制挤奶不再要求奶量已满
        return pawn.CanReserve(target, 1, -1, null, forced);
    }

    static bool CanAutoMilkNow(Comp_BodyFluidMilkable comp, Pawn target)
    {
        if (comp?.ActiveAndFull != true) return false;
        var cumflation = Cumpilation.Cumflation.CumflationUtility.TryGetCumflationHediff(target);
        if (cumflation != null && cumflation.Severity > 0.75f && comp.Fullness < comp.maxFullness * 0.75f)
            return false;

        if (comp.maxFullness > 0.01f && comp.MilkSettings != null)
        {
            float ratio = comp.Fullness / comp.maxFullness;
            if (comp.MilkSettings.milkShiftMode == BodyFluid.Data.MilkShiftMode.ForemilkHigh && ratio < 0.70f)
                return false;
            if (comp.MilkSettings.milkShiftMode == BodyFluid.Data.MilkShiftMode.HindmilkLow
                && ratio > 0.55f && ratio < 0.95f)
                return false;
        }
        return true;
    }

    public override bool ShouldSkip(Pawn pawn, bool forced = false)
    {
        // 勿走 PotentialWorkThingsGlobal（可能排序）；仅探测是否有可挤目标
        foreach (Pawn target in pawn.Map.AllColonyPawns())
        {
            Comp_BodyFluidMilkable comp = target.Comp_BodyFluidMilkable();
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
            if (target?.Comp_BodyFluidMilkable()?.ActiveAndFull == true)
                milkCandidates.Add(target);
        }
        if (BodyFluidSettings.aiPreferHighFullnessTargets && milkCandidates.Count > 1)
            SortByFullnessDescending(milkCandidates);
        return milkCandidates;
    }

    static float FullnessOf(Thing thing)
    {
        Pawn p = thing as Pawn ?? thing?.TryGetComp<CompEntityHolder>()?.HeldPawn;
        Comp_BodyFluidMilkable comp = p?.Comp_BodyFluidMilkable();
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

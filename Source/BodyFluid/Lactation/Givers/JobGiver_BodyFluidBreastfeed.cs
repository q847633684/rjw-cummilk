using System;
using System.Collections.Generic;
using System.Linq;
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
/// <summary>
/// Allow non-humanlike to breastfeed
/// </summary>
public class JobGiver_BodyFluidBreastfeed : ThinkNode_JobGiver
{
    private readonly List<Pawn> tmpBabies = new();
    protected virtual IEnumerable<Pawn> Babies(Pawn pawn)
    {
        // OPT-05：手写枚举替代 LINQ 闭包（AI 寻工路径）。
        var all = pawn.Map.AllColonyPawns();
        foreach (Pawn p in all)
            if (p != pawn && p.IsBabyForNursing()) yield return p;
    }
    protected virtual bool IsValidFeederBasic(Pawn pawn)
    {
        return pawn.IsColonyPawn() && pawn.LactatingHediffComp()?.CanActivate == true;
    }
    protected virtual bool IsValidFeeder(Pawn pawn)
    {
        return true;
    }
    /// <summary>紧急代哺仅对婴儿；成互喂子类关闭，避免绕过吸奶名单。</summary>
    protected virtual bool AllowEmergencyWetNurse => true;
    protected virtual bool CanAutoFeed(Pawn mom, Pawn baby, out ChildcareUtility.BreastfeedFailReason? breastfeedFailReason)
    {
        if (!baby.IsConsideredHungryForMom(mom))
        {
            breastfeedFailReason = ChildcareUtility.BreastfeedFailReason.BabyNotHungry;
            return false;
        }
        if (BodyFluid.Lactation.BodyPortResolver.IsMouthBlocked(baby, out _))
        {
            breastfeedFailReason = null;
            return false;
        }
        // 密封/关泵门：无钥不派工；有钥走 ForcedBreastfeed Prepare
        if (!BodyFluid.Lactation.AccessPolicy.CanUsePort(mom, mom, BodyFluid.Data.UnifiedBodyPort.Breasts, out _))
        {
            breastfeedFailReason = null;
            return false;
        }
        if (!ChildcareUtility.CanMomBreastfeedBabyNow(mom, baby, out breastfeedFailReason)) { return false; }
        if (!ChildcareUtility.CanHaulBabyToMomNow(mom, mom, baby, false, out breastfeedFailReason)) { return false; }
        if (baby.mindState.AutofeedSetting(mom) == AutofeedMode.Never) { return false; }
        return true;
    }
    protected override Job TryGiveJob(Pawn pawn)
    {
        if (pawn.GetDefaultMilkSetting() == null) { return null; }
        if (!IsValidFeeder(pawn) || !IsValidFeederBasic(pawn)) { return null; }
        bool selfReservable = pawn.CanReserve(pawn); // OPT-05：循环外单次判定。
        tmpBabies.Clear();
        foreach (Pawn baby in Babies(pawn))
        {
            if (!pawn.AllowedToAutoBreastFeed(baby)) { continue; }
            if (!CanAutoFeed(pawn, baby, out ChildcareUtility.BreastfeedFailReason? breastfeedFailReason))
            {
                if (breastfeedFailReason.IsMomsFault()) { break; }
                continue;
            }
            if (!selfReservable || !pawn.CanReserveAndReach(baby, PathEndMode.ClosestTouch, Danger.Some))
            {
                continue;
            }
            tmpBabies.Add(baby);
        }
        // 紧急代哺：名单外婴儿，生母不可哺时由关系良好的泌乳者接手（不含成人互喂）
        if (tmpBabies.Count == 0 && AllowEmergencyWetNurse
            && BodyFluidSettings.allowEmergencyWetNursing && LactationSocialHelper.Enabled)
        {
            foreach (Pawn baby in Babies(pawn))
            {
                if (!baby.IsBabyForNursing()) continue;
                Pawn bioMom = baby.GetMother();
                if (bioMom == pawn) continue;
                if (LactationSocialHelper.TryFindEmergencyWetNurse(baby, bioMom) != pawn) continue;
                if (!CanAutoFeed(pawn, baby, out _)) continue;
                if (!selfReservable || !pawn.CanReserveAndReach(baby, PathEndMode.ClosestTouch, Danger.Some))
                    continue;
                tmpBabies.Add(baby);
                LactationSocialHelper.MarkEmergencyWetNurseUsed(baby, pawn, bioMom);
                break;
            }
        }
        // Distance sort
        if (tmpBabies.Count > 0 && BodyFluidDefOf.BodyFluid_ForcedBreastfeed != null)
        {
            tmpBabies.SortBy(x => x.PositionHeld.DistanceToSquared(pawn.PositionHeld));
            Job job = JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_ForcedBreastfeed, tmpBabies[0]);
            job.count = 1;
            return job;
        }
        return null;
    }
}

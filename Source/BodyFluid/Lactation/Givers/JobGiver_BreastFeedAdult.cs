using System.Collections.Generic;
using Verse;
using RimWorld;
using System.Linq;
using RimWorld.Planet;
using BodyFluid.RJW;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;
/// <summary>泌乳者主动喂成年殖民者（互喂）。</summary>
public class JobGiver_BreastFeedAdult : JobGiver_BodyFluidBreastfeed
{
    protected override bool AllowEmergencyWetNurse => false;

    protected override IEnumerable<Pawn> Babies(Pawn pawn)
    {
        return pawn.Map.AllColonyPawns().Where(p => p != pawn && p.IsAdult());
    }
    protected override bool IsValidFeeder(Pawn pawn)
    {
        return true;
    }
    protected override bool CanAutoFeed(Pawn mom, Pawn baby, out ChildcareUtility.BreastfeedFailReason? breastfeedFailReason)
    {
        breastfeedFailReason = null;
        if (!baby.IsConsideredHungryForMom(mom))
        {
            breastfeedFailReason = ChildcareUtility.BreastfeedFailReason.BabyNotHungry;
            return false;
        }
        // 合计营养 ≥ 0.65（原版 Charge 阈值口径）
        if ((mom.Comp_BodyFluidMilkable()?.TotalNutrition() ?? mom.LactatingHediffComp()?.Charge ?? 0f) < 0.65f)
        {
            breastfeedFailReason = ChildcareUtility.BreastfeedFailReason.MomNotEnoughMilk;
            return false;
        }
        if (mom.IsFormingCaravan())
        {
            breastfeedFailReason = ChildcareUtility.BreastfeedFailReason.MomNotOnMap;
            return false;
        }
        if (baby.mindState?.AutofeedSetting(mom) == AutofeedMode.Never)
            return false;
        if (BodyFluid.Lactation.BodyPortResolver.IsMouthBlocked(baby, out _))
            return false;
        if (!BodyFluid.Lactation.AccessPolicy.CanUsePort(mom, mom, BodyFluid.Data.UnifiedBodyPort.Breasts, out _))
            return false;
        if (mom.IsHardBusyForCasualNursing() || !mom.CanCasuallyInteractNow(false, true))
            return false;
        // 目标成年人很饿时仍应可喂；饥饿检查只挡产奶者被打扰
        if (baby.IsHardBusyForCasualNursing(checkHungry: false))
            return false;
        return baby.CanCasuallyInteractNow(false, true)
            && (baby.needs.food != null || baby.needs.energy != null)
            && mom.DistanceTo(baby) <= 30f;
    }
}

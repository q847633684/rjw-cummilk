using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

public class JobDriver_ComfortLactatingPartner : JobDriver
{
    Pawn Partner => (Pawn)TargetA.Thing;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(() => Partner.Dead || Partner.Downed || Partner.Map != pawn.Map
            || (!Partner.IsLactating() && !pawn.IsLactating()));
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        Toil wait = Toils_General.Wait(1500);
        wait.socialMode = RandomSocialMode.SuperActive;
        wait.tickIntervalAction = delegate
        {
            pawn.rotationTracker?.FaceCell(Partner.Position);
        };
        yield return wait;
        // 仅完整读条后结算，避免打断白嫖（正向/反向安抚）
        yield return Toils_General.Do(() => LactationSocialHelper.ComfortPartnerFinish(pawn, Partner));
    }
}

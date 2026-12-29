using RimWorld;
using Verse;

namespace BodyFluid.ACI;

public class ThoughtWorker_SharedBloodline : ThoughtWorker
{
    protected override ThoughtState CurrentSocialStateInternal(Pawn p, Pawn otherPawn)
    {
        return PawnHelper.AreBothAlive(p, otherPawn) && FamilyUtility.AreRelatedByBlood(p, otherPawn) && BloodlineUtility.HasStrongBloodGene(p) && BloodlineUtility.HasStrongBloodGene(otherPawn);
    }
}

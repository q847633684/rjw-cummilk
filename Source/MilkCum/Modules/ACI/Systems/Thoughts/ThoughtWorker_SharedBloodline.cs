using MilkCum.ACI.Core.Utilities;
using RimWorld;
using Verse;

namespace MilkCum.ACI.Systems.Thoughts;

public class ThoughtWorker_SharedBloodline : ThoughtWorker
{
    protected override ThoughtState CurrentSocialStateInternal(Pawn p, Pawn otherPawn)
    {
        return PawnHelper.AreBothAlive(p, otherPawn) && FamilyUtility.AreRelatedByBlood(p, otherPawn) && BloodlineUtility.HasStrongBloodGene(p) && BloodlineUtility.HasStrongBloodGene(otherPawn);
    }
}

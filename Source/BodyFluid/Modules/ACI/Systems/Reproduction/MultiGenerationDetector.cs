using BodyFluid.ACI.Core.Utilities;
using Verse;

namespace BodyFluid.ACI.Systems.Reproduction;

public static class MultiGenerationDetector
{
    public static bool IsMultiGenerationalStrongBlood(Pawn baby, Pawn mother, Pawn father)
    {
        if (!PawnHelper.IsValidBaby(baby) || mother == null || father == null || !FamilyUtility.AreRelatedByBlood(mother, father))
        {
            return false;
        }
        if (!BloodlineUtility.HasStrongBloodGene(baby))
        {
            return false;
        }
        return BloodlineUtility.GetBloodlineGeneration(baby) == 3;
    }
}

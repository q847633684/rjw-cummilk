using System.Collections.Generic;
using MilkCum.ACI.Core.Utilities;
using Verse;

namespace MilkCum.ACI.Systems.Reproduction;

public static class MultiGenerationDetector
{
    public static bool IsMultiGenerationalStrongBlood(Pawn baby, Pawn mother, Pawn father)
    {
        if (!PawnHelper.IsValidBaby(baby) || mother == null || father == null || !FamilyUtility.AreRelatedByBlood(mother, father))
        {
            return false;
        }
        if (!HasAnyStrongBloodGene(baby))
        {
            return false;
        }
        return BloodlineUtility.GetBloodlineGeneration(baby) == 3;
    }

    private static bool HasAnyStrongBloodGene(Pawn pawn)
    {
        if (!PawnHelper.IsValidForGenetics(pawn))
        {
            return false;
        }
        List<Gene> genesListForReading = pawn.genes.GenesListForReading;
        if (genesListForReading == null)
        {
            return false;
        }
        foreach (Gene item in genesListForReading)
        {
            if (item == null || item.def?.defName == null)
            {
                continue;
            }
            string defName = item.def.defName;
            if (!(defName == "ACI_Strong_Blood"))
            {
                switch (defName)
                {
                case "ACI_Strong_Blood_Gen2":
                case "ACI_Strong_Blood_Gen3":
                case "ACI_Strong_Blood":
                    break;
                default:
                    continue;
                }
            }
            return true;
        }
        return false;
    }
}

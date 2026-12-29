using System.Collections.Generic;
using RimWorld;
using Verse;

namespace BodyFluid.ACI.Core.Utilities;

public static class VatDetectionUtility
{
    public static bool IsBaselineHuman(Pawn pawn)
    {
        return pawn?.def?.defName == "Human";
    }

    public static bool IsLikelyModdedRace(Pawn pawn)
    {
        if (pawn?.def != null && !IsBaselineHuman(pawn))
        {
            return pawn.RaceProps.Humanlike;
        }
        return false;
    }

    public static bool ShouldSkipBloodlineProcessing(Pawn pawn)
    {
        if (pawn == null || !pawn.RaceProps.Humanlike)
        {
            return true;
        }
        return WasArtificiallyCreated(pawn);
    }

    private static bool WasArtificiallyCreated(Pawn pawn)
    {
        if (pawn?.genes == null)
        {
            return false;
        }
        if (HasVatGrownBackstory(pawn))
        {
            return true;
        }
        if (HasNoParentsButHasXenogenes(pawn))
        {
            return true;
        }
        return false;
    }

    private static bool HasVatGrownBackstory(Pawn pawn)
    {
        if (!(pawn.story?.Adulthood?.identifier == "VatGrown"))
        {
            return pawn.story?.Childhood?.identifier == "VatGrown";
        }
        return true;
    }

    private static bool HasNoParentsButHasXenogenes(Pawn pawn)
    {
        bool num = pawn.GetFather() == null && pawn.GetMother() == null;
        List<Gene> xenogenes = pawn.genes.Xenogenes;
        bool flag = xenogenes != null && xenogenes.Count > 0;
        return num && flag;
    }
}

using MilkCum.ACI.Core.Constants;
using RimWorld;
using Verse;

namespace MilkCum.ACI.Core.Utilities;

public static class PawnHelper
{
    public static bool IsPlayerColonist(Pawn pawn)
    {
        if (pawn?.Faction == null || pawn.Dead)
        {
            return false;
        }
        if (pawn.Faction.IsPlayer)
        {
            return pawn.IsColonist;
        }
        return false;
    }

    public static bool AreBothPlayerColonists(Pawn pawn1, Pawn pawn2)
    {
        if (IsPlayerColonist(pawn1))
        {
            return IsPlayerColonist(pawn2);
        }
        return false;
    }

    public static Pawn? GetPawnById(int pawnId)
    {
        if (pawnId <= 0)
        {
            return null;
        }
        return PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead.FirstOrDefault((Pawn p) => p.thingIDNumber == pawnId);
    }

    public static string GetSafeName(Pawn pawn)
    {
        return pawn?.Name?.ToStringShort ?? "Unknown";
    }

    public static Gender GetSafeGender(Pawn pawn)
    {
        return pawn?.gender ?? Gender.None;
    }

    public static bool HasValidIdeology(Pawn pawn)
    {
        if (pawn?.Ideo != null)
        {
            return ModsConfig.IdeologyActive;
        }
        return false;
    }

    public static bool CanReceiveThoughts(Pawn pawn)
    {
        if (IsValidForThoughts(pawn))
        {
            return pawn.needs.mood.thoughts?.memories != null;
        }
        return false;
    }

    public static bool HasBothParents(Pawn pawn)
    {
        if (!IsValidForRelationships(pawn))
        {
            return false;
        }
        if (pawn.GetMother() != null)
        {
            return pawn.GetFather() != null;
        }
        return false;
    }

    public static bool IsValidForGenetics(Pawn pawn)
    {
        if (pawn != null && !pawn.Dead && pawn.genes != null)
        {
            return !VatDetectionUtility.ShouldSkipBloodlineProcessing(pawn);
        }
        return false;
    }

    public static bool IsValidForRomance(Pawn pawn)
    {
        if (pawn?.ageTracker == null || pawn.Dead)
        {
            return false;
        }
        return pawn.ageTracker.AgeBiologicalYearsFloat >= MilkCum.Core.MilkCumSettings.HumanlikeAdultMinYears;
    }

    public static bool IsValidForRelationships(Pawn pawn)
    {
        if (pawn != null && pawn.relations != null)
        {
            return !pawn.Dead;
        }
        return false;
    }

    public static bool IsValidForThoughts(Pawn pawn)
    {
        if (pawn?.needs?.mood != null)
        {
            return !pawn.Dead;
        }
        return false;
    }

    public static bool IsValidBaby(Pawn baby)
    {
        if (baby?.ageTracker == null || baby.Dead)
        {
            return false;
        }
        return baby.ageTracker.AgeBiologicalYears <= 1;
    }

    public static bool AreBothValidForGenetics(Pawn pawn1, Pawn pawn2)
    {
        if (IsValidForGenetics(pawn1))
        {
            return IsValidForGenetics(pawn2);
        }
        return false;
    }

    public static bool AreBothValidForRelationships(Pawn pawn1, Pawn pawn2)
    {
        if (IsValidForRelationships(pawn1))
        {
            return IsValidForRelationships(pawn2);
        }
        return false;
    }

    public static bool AreBothAlive(Pawn pawn1, Pawn pawn2)
    {
        if (pawn1 != null && !pawn1.Dead)
        {
            if (pawn2 == null)
            {
                return false;
            }
            return !pawn2.Dead;
        }
        return false;
    }
}

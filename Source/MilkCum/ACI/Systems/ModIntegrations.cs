using MilkCum.ACI.Core.Constants;
using MilkCum.ACI.Core.Mod;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Verse;

namespace MilkCum.ACI.Systems;

public static class AdoptionIntegration
{
    public static Func<Pawn, Pawn, List<PawnRelationDef>> DetermineAdoptionRelativeLevel = null;
    public static Func<Pawn, Pawn, bool> AreAdoptionRelated = null;
    public static Func<Pawn, Pawn, bool> AreAdoptionCloseRelatives = null;
    public static Func<PawnRelationDef, bool> IsAdoptiveRelationship = null;
    public static Func<PawnRelationDef, bool> IsCloseAdoptiveRelationship = null;

    /// <summary>
    /// Determines what relation there is between 2 pawns if they are related due to adoption.
    /// </summary>
    public static List<PawnRelationDef> DetermineAdoptionRelationship(Pawn pawnA, Pawn pawnB)
    {
        var dummyResult = new List<PawnRelationDef>();

        if (!ACIMod.Settings.enableAdoptions)
            return dummyResult;

        if (DetermineAdoptionRelativeLevel != null)
            return DetermineAdoptionRelativeLevel(pawnA, pawnB);

        return dummyResult;
    }

    /// <summary>
    /// Checks if the 2 pawns are related due to adoption.
    /// </summary>
    public static bool ArePawnsAdoptionRelated(Pawn pawnA, Pawn pawnB)
    {
        if (!ACIMod.Settings.enableAdoptions)
            return false;

        if (AreAdoptionRelated == null)
            return false;
        else
            return AreAdoptionRelated(pawnA, pawnB);
    }

    /// <summary>
    /// Checks if the pawns are related by adoption parent or sibling relationship
    /// </summary>
    public static bool ArePawnsAdoptedCloseRelatives(Pawn pawnA, Pawn pawnB)
    {
        if (!ACIMod.Settings.enableAdoptions)
            return false;

        if (AreAdoptionCloseRelatives == null)
            return false;
        else
            return AreAdoptionCloseRelatives(pawnA, pawnB);
    }

    /// <summary>
    /// Checks if a relationship count as adoption relationship
    /// </summary>
    public static bool IsRelationshipAdoptive(PawnRelationDef relationship)
    {
        if (!ACIMod.Settings.enableAdoptions)
            return false;

        if (IsAdoptiveRelationship == null)
            return false;
        else
            return IsAdoptiveRelationship(relationship);
    }

    /// <summary>
    /// Checks if a relationship count as adoption parent or sibling relationship
    /// </summary>
    public static bool IsRelationshipCloseAdoptive(PawnRelationDef relationship)
    {
        if (!ACIMod.Settings.enableAdoptions)
            return false;

        if (IsCloseAdoptiveRelationship == null)
            return false;
        else
            return IsCloseAdoptiveRelationship(relationship);
    }

    /// <summary>
    /// Simple check to see if the adoption mod is active and the setting enabled
    /// </summary>
    /// <returns></returns>
    public static bool AreAdoptionsPossible()
    {
        return ModsConfig.IsActive("Rycon.FamilyRelationsAdoption") && ACIMod.Settings.enableAdoptions;
    }
}

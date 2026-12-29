using BodyFluid.ACI.Core.Constants;
using BodyFluid.ACI.Core.Mod;
using BodyFluid.ACI.Core.Utilities;
using BodyFluid.ACI.Systems.Ideology;
using RimWorld;
using System.Collections.Generic;
using Verse;

namespace BodyFluid.ACI.Systems.Relationships;

public static class KinshipPreferenceValidator
{
    private static readonly Dictionary<string, KinshipPreferenceType> PreceptToType = new Dictionary<string, KinshipPreferenceType>
    {
        ["ACI_Kinship_Preference_Open"] = KinshipPreferenceType.Open,
        ["ACI_Kinship_Preference_Close"] = KinshipPreferenceType.Close,
        ["ACI_Kinship_Preference_Distant"] = KinshipPreferenceType.Distant,
        ["ACI_Kinship_Preference_Equal"] = KinshipPreferenceType.Equal,
        ["ACI_Kinship_Preference_Generational"] = KinshipPreferenceType.Generational
    };

    private static readonly HashSet<PawnRelationDef?> CloseRelationships = new HashSet<PawnRelationDef>
    {
        RelationshipDefOf.Parent,
        RelationshipDefOf.Child,
        RelationshipDefOf.ParentBirth,
        RelationshipDefOf.Sibling,
        RelationshipDefOf.HalfSibling
    };

    private static readonly HashSet<PawnRelationDef?> DistantRelationships = new HashSet<PawnRelationDef>
    {
        RelationshipDefOf.Grandparent,
        RelationshipDefOf.Grandchild,
        RelationshipDefOf.GreatGrandparent,
        RelationshipDefOf.GreatGrandchild,
        RelationshipDefOf.UncleOrAunt,
        RelationshipDefOf.NephewOrNiece,
        RelationshipDefOf.GranduncleOrGrandaunt,
        RelationshipDefOf.GrandnephewOrGrandniece,
        RelationshipDefOf.Cousin,
        RelationshipDefOf.SecondCousin
    };

    private static readonly HashSet<PawnRelationDef?> SameGenerationRelationships = new HashSet<PawnRelationDef>
    {
        RelationshipDefOf.Sibling,
        RelationshipDefOf.HalfSibling,
        RelationshipDefOf.Cousin,
        RelationshipDefOf.SecondCousin
    };

    private static readonly HashSet<PawnRelationDef?> HierarchicalRelationships = new HashSet<PawnRelationDef>
    {
        RelationshipDefOf.Parent,
        RelationshipDefOf.Child,
        RelationshipDefOf.ParentBirth,
        RelationshipDefOf.Grandparent,
        RelationshipDefOf.Grandchild,
        RelationshipDefOf.GreatGrandparent,
        RelationshipDefOf.GreatGrandchild,
        RelationshipDefOf.UncleOrAunt,
        RelationshipDefOf.NephewOrNiece,
        RelationshipDefOf.GranduncleOrGrandaunt,
        RelationshipDefOf.GrandnephewOrGrandniece
    };

    private static readonly HashSet<PawnRelationDef> RomanticRelations = new HashSet<PawnRelationDef>
    {
        PawnRelationDefOf.Lover,
        PawnRelationDefOf.Fiance,
        PawnRelationDefOf.Spouse,
        PawnRelationDefOf.ExLover,
        PawnRelationDefOf.ExSpouse
    };

    public static bool IsRelationshipAllowedByKinshipPreference(Pawn pawn1, Pawn pawn2)
    {
        if (!PawnHelper.AreBothValidForRelationships(pawn1, pawn2) || !ModsConfig.IdeologyActive)
        {
            return true;
        }
        if (!FamilyUtility.AreRelatedByBlood(pawn1, pawn2))
        {
            return true;
        }
        KinshipPreferenceType? pawnKinshipPreference = GetPawnKinshipPreference(pawn1, ACIMod.PreceptHandler);
        KinshipPreferenceType? pawnKinshipPreference2 = GetPawnKinshipPreference(pawn2, ACIMod.PreceptHandler);
        // PawnRelationDef mostImportantRelation = pawn1.GetMostImportantRelation(pawn2);
        PawnRelationDef mostImportantRelation = pawn1.GetMostImportantNonRomanticRelation(pawn2);
        if (mostImportantRelation == null)
        {
            return true;
        }
        bool num = !pawnKinshipPreference.HasValue || IsRelationshipAllowedByPreference(mostImportantRelation, pawnKinshipPreference.Value);
        bool flag = !pawnKinshipPreference2.HasValue || IsRelationshipAllowedByPreference(mostImportantRelation, pawnKinshipPreference2.Value);
        return num && flag;
    }

    public static KinshipPreferenceType? GetPawnKinshipPreference(Pawn pawn, PreceptHandler? handler)
    {
        if (!PawnHelper.HasValidIdeology(pawn))
        {
            return null;
        }
        foreach (KeyValuePair<string, KinshipPreferenceType> item in PreceptToType)
        {
            if (handler != null)
            {
                if (handler.PawnHasPrecept(pawn, item.Key))
                {
                    return item.Value;
                }
                continue;
            }
            PreceptDef namedSilentFail = DefDatabase<PreceptDef>.GetNamedSilentFail(item.Key);
            if (namedSilentFail != null)
            {
                Ideo ideo = pawn.Ideo;
                if (ideo != null && ideo.HasPrecept(namedSilentFail))
                {
                    return item.Value;
                }
            }
        }
        return null;
    }

    private static bool IsRelationshipAllowedByPreference(PawnRelationDef relationship, KinshipPreferenceType preference)
    {
        return preference switch
        {
            KinshipPreferenceType.Open => true,
            KinshipPreferenceType.Close => CloseRelationships.Contains(relationship),
            KinshipPreferenceType.Distant => DistantRelationships.Contains(relationship),
            KinshipPreferenceType.Equal => SameGenerationRelationships.Contains(relationship),
            KinshipPreferenceType.Generational => HierarchicalRelationships.Contains(relationship),
            _ => true,
        };
    }

    /// <summary>
    /// Gets the most important relation between two pawns, ignoring primary romantic relations.
    /// </summary>
    public static PawnRelationDef GetMostImportantNonRomanticRelation(this Pawn me, Pawn other)
    {
        PawnRelationDef highestDef = null;

        foreach (PawnRelationDef relation in me.GetRelations(other))
        {
            // Skip romantic relations
            if (RomanticRelations.Contains(relation))
                continue;

            // Find highest importance among remaining relations
            if (highestDef == null || relation.importance > highestDef.importance)
            {
                highestDef = relation;
            }
        }

        return highestDef;
    }
}

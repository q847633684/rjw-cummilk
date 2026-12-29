using System;
using System.Collections.Generic;
using System.Linq;
using BodyFluid.ACI.Core.Constants;
using BodyFluid.ACI.Core.Mod;
using BodyFluid.ACI.Systems.Relationships;
using RimWorld;
using Verse;

namespace BodyFluid.ACI.Core.Utilities;

public static class FamilyUtility
{
    private static RelationshipService RelationshipService => ACIMod.RelationshipService;

    public static bool AreRelatedByBlood(Pawn pawn1, Pawn pawn2)
    {
        return RelationshipService.AreRelatedByBlood(pawn1, pawn2);
    }

    public static bool IsParentOf(Pawn parent, Pawn child)
    {
        if (!PawnHelper.AreBothValidForRelationships(parent, child))
        {
            return false;
        }
        if (child.GetMother() != parent)
        {
            return child.GetFather() == parent;
        }
        return true;
    }

    public static bool IsSiblingOf(Pawn pawn1, Pawn pawn2)
    {
        if (!PawnHelper.AreBothValidForRelationships(pawn1, pawn2) || pawn1 == pawn2)
        {
            return false;
        }
        Pawn mother = pawn1.GetMother();
        Pawn father = pawn1.GetFather();
        if (mother == null && father == null)
        {
            return false;
        }
        Pawn mother2 = pawn2.GetMother();
        Pawn father2 = pawn2.GetFather();
        if (mother == null || mother != mother2)
        {
            if (father != null)
            {
                return father == father2;
            }
            return false;
        }
        return true;
    }

    public static string GetClosestRelationshipType(Pawn pawn1, Pawn pawn2)
    {
        if (!AreRelatedByBlood(pawn1, pawn2))
        {
            return "None";
        }
        if (IsParentOf(pawn1, pawn2))
        {
            return "Parent";
        }
        if (IsParentOf(pawn2, pawn1))
        {
            return "Child";
        }
        if (IsSiblingOf(pawn1, pawn2))
        {
            return "Sibling";
        }
        IReadOnlyList<PawnRelationDef> relations = RelationshipService.GetRelations(pawn1, pawn2);
        if (relations.Count <= 0)
        {
            return "Distant";
        }
        return relations[0].defName;
    }

    public static float CalculateRelationshipCloseness(Pawn pawn1, Pawn pawn2)
    {
        if (!PawnHelper.AreBothValidForRelationships(pawn1, pawn2))
        {
            return 1f;
        }
        IReadOnlyList<PawnRelationDef> relations = RelationshipService.GetRelations(pawn1, pawn2);
        if (relations.Count == 0)
        {
            return 1f;
        }
        float num = 1f;
        foreach (PawnRelationDef item in relations)
        {
            float val = ClosenessForRelation(item);
            num = Math.Max(num, val);
        }
        return num;
    }

    static float ClosenessForRelation(PawnRelationDef rel)
    {
        if (rel == null) return 1f;
        if (rel == RelationshipDefOf.Parent || rel == RelationshipDefOf.Child || rel == RelationshipDefOf.ParentBirth)
            return 1.5f;
        if (rel == RelationshipDefOf.Sibling) return 1.3f;
        if (rel == RelationshipDefOf.HalfSibling) return 1.1f;
        if (rel == RelationshipDefOf.Grandparent || rel == RelationshipDefOf.Grandchild
            || rel == RelationshipDefOf.GreatGrandparent || rel == RelationshipDefOf.GreatGrandchild
            || rel == RelationshipDefOf.GranduncleOrGrandaunt || rel == RelationshipDefOf.GrandnephewOrGrandniece)
            return 0.9f;
        if (rel == RelationshipDefOf.UncleOrAunt || rel == RelationshipDefOf.NephewOrNiece)
            return 0.8f;
        if (rel == RelationshipDefOf.Cousin || rel == RelationshipDefOf.SecondCousin)
            return 0.6f;
        string defName = rel.defName;
        if (string.IsNullOrEmpty(defName)) return 1f;
        if (defName.Contains("Grand", StringComparison.Ordinal))
            return 0.9f;
        if (defName.Contains("Uncle", StringComparison.Ordinal) || defName.Contains("Aunt", StringComparison.Ordinal)
            || defName.Contains("Nephew", StringComparison.Ordinal) || defName.Contains("Niece", StringComparison.Ordinal))
            return 0.8f;
        if (defName.Contains("Cousin", StringComparison.Ordinal))
            return 0.6f;
        return 1f;
    }

    public static bool AreSpousesOrLovers(Pawn pawn1, Pawn pawn2)
    {
        if (!PawnHelper.AreBothValidForRelationships(pawn1, pawn2) || pawn1 == pawn2)
        {
            return false;
        }
        if (pawn1.relations?.DirectRelations != null)
        {
            return pawn1.relations.DirectRelations.Any((DirectPawnRelation rel) => (rel.def == RelationshipDefOf.Spouse || rel.def == RelationshipDefOf.Lover) && rel.otherPawn == pawn2);
        }
        return false;
    }

    public static List<Pawn> GetFamilyMembersInColony(Pawn pawn)
    {
        if (!PawnHelper.IsValidForRelationships(pawn))
        {
            return new List<Pawn>();
        }
        IEnumerable<Pawn> enumerable = pawn.relations?.FamilyByBlood;
        if (enumerable == null)
        {
            return new List<Pawn>();
        }
        return enumerable.Where((Pawn relative) => relative != null && !relative.Dead && PawnHelper.IsPlayerColonist(relative)).ToList();
    }

    public static List<Pawn> GetAllBloodRelatives(Pawn pawn)
    {
        if (!PawnHelper.IsValidForRelationships(pawn))
        {
            return new List<Pawn>();
        }
        IEnumerable<Pawn> enumerable = pawn.relations?.FamilyByBlood;
        if (enumerable == null)
        {
            return new List<Pawn>();
        }
        return enumerable.Where((Pawn relative) => relative != null && !relative.Dead).ToList();
    }

    public static bool IsInBreedingRelationship(Pawn pawn1, Pawn pawn2)
    {
        if (AreRelatedByBlood(pawn1, pawn2))
        {
            return AreSpousesOrLovers(pawn1, pawn2);
        }
        return false;
    }

    public static bool ShouldReceiveFamilyThought(Pawn observer, Pawn subject)
    {
        if (!PawnHelper.CanReceiveThoughts(observer) || subject == null)
        {
            return false;
        }
        if (observer == subject)
        {
            return false;
        }
        if (AreRelatedByBlood(observer, subject))
        {
            return true;
        }
        if (PawnHelper.AreBothPlayerColonists(observer, subject))
        {
            return true;
        }
        return false;
    }

    public static Pawn? GetSpouse(Pawn pawn)
    {
        if (!PawnHelper.IsValidForRelationships(pawn))
        {
            return null;
        }
        return pawn.relations?.GetFirstDirectRelationPawn(RelationshipDefOf.Spouse);
    }

    public static Pawn? GetLover(Pawn pawn)
    {
        if (!PawnHelper.IsValidForRelationships(pawn))
        {
            return null;
        }
        return pawn.relations?.GetFirstDirectRelationPawn(RelationshipDefOf.Lover);
    }

    public static Pawn? GetSpouseOrLover(Pawn pawn)
    {
        return GetSpouse(pawn) ?? GetLover(pawn);
    }
}

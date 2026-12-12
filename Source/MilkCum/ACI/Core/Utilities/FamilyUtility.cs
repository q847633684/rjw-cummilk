using System;
using System.Collections.Generic;
using System.Linq;
using MilkCum.ACI.Core.Constants;
using MilkCum.ACI.Core.Mod;
using MilkCum.ACI.Systems.Relationships;
using RimWorld;
using Verse;

namespace MilkCum.ACI.Core.Utilities;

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
            string defName = item.defName;
            float num2;
            switch (defName)
            {
            case "Parent":
            case "Child":
            case "ParentBirth":
                num2 = 1.5f;
                break;
            case "Sibling":
                num2 = 1.3f;
                break;
            case "HalfSibling":
                num2 = 1.1f;
                break;
            default:
                num2 = ((!defName.Contains("Grand")) ? ((!defName.Contains("Uncle") && !defName.Contains("Aunt") && !defName.Contains("Nephew") && !defName.Contains("Niece")) ? ((!defName.Contains("Cousin")) ? 1f : 0.6f) : 0.8f) : 0.9f);
                break;
            }
            float val = num2;
            num = Math.Max(num, val);
        }
        return num;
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

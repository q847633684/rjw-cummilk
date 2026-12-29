using BodyFluid.ACI.Core.Constants;
using BodyFluid.ACI.Core.Mod;
using BodyFluid.ACI.Core.Utilities;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace BodyFluid.ACI.Systems.Relationships;

public class RelationshipValidator
{
    private static readonly Dictionary<string, GameConstants.RelationshipCategory> RelationshipMapping = new Dictionary<string, GameConstants.RelationshipCategory>(StringComparer.OrdinalIgnoreCase)
    {
        ["Parent"] = GameConstants.RelationshipCategory.ParentChild,
        ["Child"] = GameConstants.RelationshipCategory.ParentChild,
        ["ParentBirth"] = GameConstants.RelationshipCategory.ParentChild,
        ["Sibling"] = GameConstants.RelationshipCategory.Sibling,
        ["HalfSibling"] = GameConstants.RelationshipCategory.Sibling,
        ["Grandparent"] = GameConstants.RelationshipCategory.Grandparent,
        ["Grandchild"] = GameConstants.RelationshipCategory.Grandparent,
        ["GreatGrandparent"] = GameConstants.RelationshipCategory.Grandparent,
        ["GreatGrandchild"] = GameConstants.RelationshipCategory.Grandparent,
        ["UncleOrAunt"] = GameConstants.RelationshipCategory.UncleNiece,
        ["NephewOrNiece"] = GameConstants.RelationshipCategory.UncleNiece,
        ["GranduncleOrGrandaunt"] = GameConstants.RelationshipCategory.UncleNiece,
        ["GrandnephewOrGrandniece"] = GameConstants.RelationshipCategory.UncleNiece
    };

    public bool IsRelationshipAllowed(Pawn p1, Pawn p2, bool allowParentChild, bool allowSiblings, bool allowGrandparent, bool allowUncle)
    {
        if (!FamilyUtility.AreRelatedByBlood(p1, p2))
        {
            return true;
        }
        if (ModsConfig.IdeologyActive)
        {
            return IsAllowedByKinshipPreference(p1, p2);
        }
        return IsAllowedByModSettings(p1, p2, allowParentChild, allowSiblings, allowGrandparent, allowUncle);
    }

    private bool IsAllowedByKinshipPreference(Pawn p1, Pawn p2)
    {
        return KinshipPreferenceValidator.IsRelationshipAllowedByKinshipPreference(p1, p2);
    }

    public static bool IsAllowedByModSettings(Pawn p1, Pawn p2, bool allowParentChild, bool allowSiblings, bool allowGrandparent, bool allowUncle)
    {
        IReadOnlyList<PawnRelationDef> relations = ACIMod.RelationshipService.GetRelations(p1, p2);
        GameConstants.RelationshipCategory relationshipCategory = GameConstants.RelationshipCategory.None;
        foreach (PawnRelationDef item in relations)
        {
            if (item != null && item.defName != null && RelationshipMapping.TryGetValue(item.defName, out var value))
            {
                relationshipCategory |= value;
            }
        }
        if (relationshipCategory.HasFlag(GameConstants.RelationshipCategory.ParentChild) && !allowParentChild)
        {
            return false;
        }
        if (relationshipCategory.HasFlag(GameConstants.RelationshipCategory.Sibling) && !allowSiblings)
        {
            return false;
        }
        if (relationshipCategory.HasFlag(GameConstants.RelationshipCategory.Grandparent) && !allowGrandparent)
        {
            return false;
        }
        if (relationshipCategory.HasFlag(GameConstants.RelationshipCategory.UncleNiece) && !allowUncle)
        {
            return false;
        }
        return true;
    }

    public string GetRelationshipType(Pawn p1, Pawn p2)
    {
        if (!PawnHelper.AreBothValidForRelationships(p1, p2))
        {
            return "None";
        }
        IReadOnlyList<PawnRelationDef> relations = ACIMod.RelationshipService.GetRelations(p1, p2);
        if (!relations.Any())
        {
            return "None";
        }
        return string.Join(", ", relations.Select((PawnRelationDef r) => r.defName));
    }

    public bool IsParentOf(Pawn parent, Pawn child)
    {
        return FamilyUtility.IsParentOf(parent, child);
    }

    public bool IsSiblingOf(Pawn pawn1, Pawn pawn2)
    {
        return FamilyUtility.IsSiblingOf(pawn1, pawn2);
    }

    public bool AreFamily(Pawn pawn1, Pawn pawn2)
    {
        return FamilyUtility.AreRelatedByBlood(pawn1, pawn2);
    }

    public string GetClosestRelationship(Pawn pawn1, Pawn pawn2)
    {
        return FamilyUtility.GetClosestRelationshipType(pawn1, pawn2);
    }

    public float GetRelationshipCloseness(Pawn pawn1, Pawn pawn2)
    {
        return FamilyUtility.CalculateRelationshipCloseness(pawn1, pawn2);
    }

    public void ClearRelationshipCache()
    {
        ACIMod.RelationshipService.ClearCache();
    }

    public (int count, int capacity) GetCacheStats()
    {
        return ACIMod.RelationshipService.GetCacheStats();
    }
}

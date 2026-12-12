using MilkCum.ACI.Core.Mod;
using MilkCum.ACI.Core.Utilities;
using MilkCum.ACI.Systems.Ideology;
using Verse;

namespace MilkCum.ACI.Systems.Relationships;

public class RomanceHelper
{
    private readonly RelationshipValidator relationshipValidator = ACIMod.RelationshipValidator;

    private readonly PreceptHandler preceptHandler = ACIMod.PreceptHandler;

    public float CalculateRomanceChanceFactor(Pawn initiator, Pawn target, bool allowParentChild, bool allowSiblings, bool allowGrandparent, bool allowUncle)
    {
        if (initiator == null || target == null)
        {
            return 1f;
        }
        if (!relationshipValidator.IsRelationshipAllowed(initiator, target, allowParentChild, allowSiblings, allowGrandparent, allowUncle))
        {
            return 0f;
        }
        if (!FamilyUtility.AreRelatedByBlood(initiator, target))
        {
            return 1f;
        }
        return GetKinRomanceFactor(initiator);
    }

    public float GetNonFamilyIdeologyModifier(Pawn initiator, Pawn target)
    {
        if (!PawnHelper.HasValidIdeology(initiator) || preceptHandler == null)
        {
            return 1f;
        }
        if (preceptHandler.PawnHasPrecept(initiator, "ACI_Kin_Seeking_Favored") && !FamilyUtility.AreRelatedByBlood(initiator, target))
        {
            return 0.25f;
        }
        return 1f;
    }

    private float GetKinRomanceFactor(Pawn initiator)
    {
        if (!PawnHelper.HasValidIdeology(initiator) || preceptHandler == null)
        {
            return 0.25f;
        }
        return GetPreceptBasedFactor(initiator);
    }

    private float GetPreceptBasedFactor(Pawn initiator)
    {
        if (preceptHandler.PawnHasPrecept(initiator, "ACI_Kin_Seeking_Favored"))
        {
            return 1f;
        }
        if (preceptHandler.PawnHasPrecept(initiator, "ACI_Kin_Seeking_Common"))
        {
            return 1f;
        }
        if (preceptHandler.PawnHasPrecept(initiator, "ACI_Kin_Seeking_Uncommon"))
        {
            return 0.5f;
        }
        preceptHandler.PawnHasPrecept(initiator, "ACI_Kin_Seeking_Rare");
        return 0.25f;
    }

    public AcceptanceReport IsRomanceEligible(Pawn initiator, Pawn target, bool allowParentChild, bool allowSiblings, bool allowGrandparent, bool allowUncle)
    {
        if (!relationshipValidator.IsRelationshipAllowed(initiator, target, allowParentChild, allowSiblings, allowGrandparent, allowUncle))
        {
            if (FamilyUtility.AreRelatedByBlood(initiator, target))
            {
                return new AcceptanceReport("Kinship preferences forbid this relationship");
            }
            return new AcceptanceReport("Colony settings forbid this family relationship");
        }
        return AcceptanceReport.WasAccepted;
    }
}

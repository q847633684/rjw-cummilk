using BodyFluid.ACI.Core.Mod;
using BodyFluid.ACI.Core.Utilities;
using BodyFluid.ACI.Systems;
using BodyFluid.ACI.Systems.Ideology;
using BodyFluid.ACI.Systems.Relationships;
using rjw;
using rjw.Modules.Attraction;
using UnityEngine;
using Verse;

namespace BodyFluid.ACI.Compat.RimJobWorld;

// Romantic attraction toward relatives
public class KinshipSeekingPrecept : AttractionPreference
{
    [StandardPreference]
    public static void ApplyTo(ref AttractionRequest request)
    {
        if (!ModsConfig.IdeologyActive)
            return;

        // Validate Pawn A (Initiator)
        if (!xxx.is_human(request.Pawn))
            return;

        // Validate Pawn B (Target)
        if (!xxx.is_human(request.Target))
            return;

        // TODO: Include animals
        if (IsIncestuousRelationship(request.Pawn, request.Target) && IsAllowedBySettings(request.Pawn, request.Target))
        {
            request.SetPreference(new KinshipSeekingPrecept());
        }
    }

    private KinshipSeekingPrecept() : base(
        AttractionMode.Romantic,
        nameof(KinshipSeekingPrecept),
        FactorOperation.Multiply)
    {
        Priority = 250;
    }

    protected override float GetOperand(ref AttractionRequest request, float factor)
    {
        var pawnA = request.Pawn;
        var pawnB = request.Target;
        float attractionPref = 1f;

        if (PawnHelper.HasValidIdeology(pawnA))
        {
            // Calculate the factor due to kinship seeking
            attractionPref = CalculateKinshipSeekingFactor(pawnA, pawnB);
        }

        return Mathf.Clamp(attractionPref, 0f, 1.5f);
    }

    private static bool IsIncestuousRelationship(Pawn pawn, Pawn target)
    {
        if (pawn == null || target == null)
            return false;

        // Adoptive relationship
        if (AdoptionIntegration.AreAdoptionsPossible())
        {
            bool isAdoptive = AdoptionIntegration.ArePawnsAdoptionRelated(pawn, target);

            if (isAdoptive)
                return true;
        }

        // Check if the pawns are related by blood
        return FamilyUtility.AreRelatedByBlood(pawn, target);
    }

    private static bool IsAllowedBySettings(Pawn pawn, Pawn target)
    {
        ACIModSettings settings = ACIMod.Settings;
        return RelationshipValidator.IsAllowedByModSettings(pawn, target, settings.allowParentChild, settings.allowSiblings, settings.allowGrandparentChild, settings.allowUncleNephew);
    }

    private static float CalculateKinshipSeekingFactor(Pawn initiator, Pawn target)
    {
        var preceptHandler = ACIMod.PreceptHandler;
        if (preceptHandler.PawnHasPrecept(initiator, "ACI_Kin_Seeking_Favored"))
        {
            return 1.5f;
        }
        if (preceptHandler.PawnHasPrecept(initiator, "ACI_Kin_Seeking_Common"))
        {
            return 1.2f;
        }
        if (preceptHandler.PawnHasPrecept(initiator, "ACI_Kin_Seeking_Uncommon"))
        {
            return 0.8f;
        }
        if (preceptHandler.PawnHasPrecept(initiator, "ACI_Kin_Seeking_Rare"))
        {
            return 0.8f;
        }

        return 0.5f;
    }
}
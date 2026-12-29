using BodyFluid.ACI.Core.Mod;
using BodyFluid.ACI.Core.Utilities;
using BodyFluid.ACI.Systems;
using BodyFluid.ACI.Systems.Relationships;
using rjw;
using rjw.Modules.Attraction;
using UnityEngine;
using Verse;

namespace BodyFluid.ACI.Compat.RimJobWorld;

// Romantic attraction toward specific type of relatives
public class KinshipTypePreference : AttractionPreference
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

        if (IsIncestuousRelationship(request.Pawn, request.Target) && IsAllowedBySettings(request.Pawn, request.Target))
        {
            // Only evaluate if the precept exists
            var pawnPreference = KinshipPreferenceValidator.GetPawnKinshipPreference(request.Pawn, ACIMod.PreceptHandler);
            if (pawnPreference != null)
                request.SetPreference(new KinshipTypePreference());
        }
    }

    private KinshipTypePreference() : base(
        AttractionMode.Romantic,
        nameof(KinshipTypePreference),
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
            var pawnPreference = KinshipPreferenceValidator.GetPawnKinshipPreference(request.Pawn, ACIMod.PreceptHandler);
            // Open kinship gets a neutral x1
            if (pawnPreference != null && pawnPreference != KinshipPreferenceType.Open)
            {
                bool isKinshipPreferred = KinshipPreferenceValidator.IsRelationshipAllowedByKinshipPreference(pawnA, pawnB);

                // Encourage it if the kinship preference is matched, otherwise discourage it
                if (isKinshipPreferred)
                    attractionPref = 1.2f;
                else
                    attractionPref = 0.5f;
            }
        }

        return Mathf.Clamp(attractionPref, 0f, 1.2f);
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
}
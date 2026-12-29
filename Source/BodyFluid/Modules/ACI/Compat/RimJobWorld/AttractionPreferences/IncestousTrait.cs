using BodyFluid.ACI.Core.Constants;
using BodyFluid.ACI.Core.Mod;
using BodyFluid.ACI.Core.Utilities;
using BodyFluid.ACI.Systems;
using BodyFluid.ACI.Systems.Relationships;
using RimWorld;
using rjw;
using rjw.Modules.Attraction;
using UnityEngine;
using Verse;

namespace BodyFluid.ACI.Compat.RimJobWorld;

public class IncestousTrait : AttractionPreference
{
    [StandardPreference]
    public static void ApplyTo(ref AttractionRequest request)
    {
        // Validate Pawn A (Initiator)
        if (!xxx.is_human(request.Pawn))
            return;

        // Validate Pawn B (Target)
        if (!xxx.is_human(request.Target))
            return;

        // Pawn must have the incestous trait
        TraitDef incestous = ACITraitDefOf.ACI_Incestuous;
        if (incestous != null && request.Pawn?.story?.traits?.HasTrait(incestous) == true)
            request.SetPreference(new IncestousTrait());
    }

    private IncestousTrait() : base(
        AttractionMode.Physical,
        nameof(IncestousTrait),
        FactorOperation.Multiply)
    {
        Priority = 250;
    }

    protected override float GetOperand(ref AttractionRequest request, float factor)
    {
        var pawnA = request.Pawn;
        var pawnB = request.Target;

        float attractionPref = 0.5f;

        if (IsIncestuousRelationship(request.Pawn, request.Target) && IsAllowedBySettings(request.Pawn, request.Target))
        {
            attractionPref = CalculateIncestousFactor(pawnA, pawnB);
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

    private static float CalculateIncestousFactor(Pawn initiator, Pawn target)
    {
        if (FamilyUtility.IsParentOf(initiator, target))
            return 1.2f;

        if (FamilyUtility.IsParentOf(target, initiator))
            return 1.5f;

        if (FamilyUtility.IsSiblingOf(target, initiator))
            return 1.5f;

        return 1.1f;
    }
}
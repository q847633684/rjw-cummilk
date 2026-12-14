using MilkCum.ACI.Core.Mod;
using MilkCum.ACI.Core.Utilities;
using MilkCum.ACI.Systems;
using MilkCum.ACI.Systems.Ideology;
using MilkCum.ACI.Systems.Relationships;
using RimWorld;
using rjw;
using rjw.Modules.Attraction;
using rjw.Modules.Shared;
using UnityEngine;
using Verse;

namespace MilkCum.ACI.Compat.RimJobWorld;

// Phisical attraction toward relatives
public class KinshipAttraction : AttractionPreference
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

        if (IsIncestuousRelationship(request.Pawn, request.Target))
        {
            request.SetPreference(new KinshipAttraction());
        }
    }

    private KinshipAttraction() : base(
        AttractionMode.Physical,
        nameof(KinshipAttraction),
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

    private static float CalculateKinshipSeekingFactor(Pawn initiator, Pawn target)
    {
        // RISK-03：PreceptHandler/Pawn 判空防御。
        if (initiator == null || target == null) return 1f;
        var preceptHandler = ACIMod.PreceptHandler;
        if (preceptHandler == null) return 1f;
        float rapistMultiplier = CalculateRapistMultiplier();

        if (preceptHandler.PawnHasPrecept(initiator, "ACI_Kin_Seeking_Favored"))
        {
            return rapistMultiplier * 1.5f;
        }
        if (preceptHandler.PawnHasPrecept(initiator, "ACI_Kin_Seeking_Common"))
        {
            return rapistMultiplier;
        }
        if (preceptHandler.PawnHasPrecept(initiator, "ACI_Kin_Seeking_Uncommon"))
        {
            return 0.8f;
        }
        if (preceptHandler.PawnHasPrecept(initiator, "ACI_Kin_Seeking_Rare"))
        {
            return 0.5f;
        }

        return 1f;
    }

    /// <summary>
    /// Checks for presence of Sexperience ideology rapist precepts
    /// TODO: Add SCE when it's ready
    /// </summary>
    private static float CalculateRapistMultiplier()
    {
        Ideo playerIdeo = Faction.OfPlayer?.ideos?.PrimaryIdeo;
        if (playerIdeo == null) return 1f;

        // Check for rapist meme
        MemeDef rapistMeme = DefDatabase<MemeDef>.GetNamed("Rapist", false);
        if (rapistMeme != null && playerIdeo.HasMeme(rapistMeme))
            return 1.25f; // BUG-10：强奸理念视为「可接受」同级；不再提前返回导致跳过 precept 检查。

        // Shouldn't be necessary, but check for rapist precept
        PreceptDef rapeAccepted = DefDatabase<PreceptDef>.GetNamed("Rape_Acceptable", false);
        PreceptDef rapeHonorable = DefDatabase<PreceptDef>.GetNamed("Rape_Honorable", false);

        var precepts = playerIdeo.PreceptsListForReading;
        for (int i = 0; i < precepts.Count; i++)
        {
            if (rapeAccepted != null && precepts[i].def == rapeAccepted)
            {
                return 1.25f; // BUG-10：可接受 < 光荣，修正倍率倒置。
            }

            if (rapeHonorable != null && precepts[i].def == rapeHonorable)
            {
                return 1.5f;
            }
        }
        return 1f;
    }
}

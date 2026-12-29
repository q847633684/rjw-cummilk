using BodyFluid.ACI.Core.Mod;
using BodyFluid.ACI.Core.Utilities;
using BodyFluid.ACI.Systems;
using BodyFluid.ACI.Systems.Ideology;
using BodyFluid.ACI.Systems.Relationships;
using RimWorld;
using rjw;
using rjw.Modules.Attraction;
using rjw.Modules.Shared;
using UnityEngine;
using Verse;

namespace BodyFluid.ACI.Compat.RimJobWorld;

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
        float rapistMultiplier = CalculateRapistMultiplier(initiator);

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
    private static float CalculateRapistMultiplier(Pawn initiator)
    {
        Ideo playerIdeo = initiator?.Ideo;
        if (playerIdeo == null) return 1f;

        // BUG-10：先查戒律（光荣 1.5 > 可接受 1.25），未命中再回退 Rapist Meme（1.25），
        // 避免 Meme 提前返回导致「Rapist Meme + Rape_Honorable 戒律」拿不到 1.5。
        PreceptDef rapeAccepted = DefDatabase<PreceptDef>.GetNamed("Rape_Acceptable", false);
        PreceptDef rapeHonorable = DefDatabase<PreceptDef>.GetNamed("Rape_Honorable", false);

        var precepts = playerIdeo.PreceptsListForReading;
        for (int i = 0; i < precepts.Count; i++)
        {
            if (rapeHonorable != null && precepts[i].def == rapeHonorable)
            {
                return 1.5f;
            }

            if (rapeAccepted != null && precepts[i].def == rapeAccepted)
            {
                return 1.25f;
            }
        }
        // Rapist Meme 视为「可接受」同级。
        MemeDef rapistMeme = DefDatabase<MemeDef>.GetNamed("Rapist", false);
        if (rapistMeme != null && playerIdeo.HasMeme(rapistMeme))
            return 1.25f;
        return 1f;
    }
}

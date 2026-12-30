using System;
using RimWorld;
using Verse;

namespace BodyFluid.ACI;

/// <summary>
/// 血统冥想加成原生 StatPart（挂载至 MeditationFocusGain 与 MeditationFocusStrength 说明）。
/// 数值倍率直接在 Stat 路径计算（allowMoodlet: false），心情副作用保留在冥想 tick 路径。
/// </summary>
public class StatPart_ACIBloodlineMeditation : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (!ModsConfig.RoyaltyActive) return;
        Pawn pawn = req.Thing as Pawn ?? req.Pawn;
        if (pawn == null) return;
        ACIModSettings settings = ACIMod.Settings;
        if (settings == null) return;
        float mult = MeditationCalculator.GetBloodlineMeditationMultiplier(
            pawn, settings.enableMeditationModifiers, settings.selectedLoreTheme, allowMoodlet: false);
        if (Math.Abs(mult - 1f) >= 0.001f)
            val *= mult;
    }

    public override string ExplanationPart(StatRequest req)
    {
        if (!ModsConfig.RoyaltyActive) return null;
        Pawn pawn = req.Thing as Pawn ?? req.Pawn;
        if (pawn == null) return null;
        ACIModSettings settings = ACIMod.Settings;
        if (settings == null) return null;
        string explanation = MeditationCalculator.GetMeditationBonusExplanation(
            pawn, settings.enableMeditationModifiers, settings.selectedLoreTheme);
        if (string.IsNullOrEmpty(explanation)) return null;
        return "BodyFluid.ACI.BloodlineEffects.Stat".Translate("BodyFluid.ACI.BloodlineEffects".Translate(), explanation);
    }
}

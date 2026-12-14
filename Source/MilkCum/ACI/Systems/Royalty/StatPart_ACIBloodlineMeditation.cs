using MilkCum.ACI.Core.Mod;
using RimWorld;
using Verse;

namespace MilkCum.ACI.Systems.Royalty;

/// <summary>
/// OPT-03：血统冥想加成的信息卡说明原生化为 StatPart（替换全局 Patch_StatExplanation 补丁）。
/// 数值倍率仍由 BloodlineMeditationPatches 在冥想 tick 计算；心情副作用留在 tick 路径，不进入渲染。
/// </summary>
public class StatPart_ACIBloodlineMeditation : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        // 数值由冥想 tick 补丁负责，本 StatPart 仅提供说明展示。
    }

    public override string ExplanationPart(StatRequest req)
    {
        if (!ModsConfig.RoyaltyActive || req.Thing is not Pawn pawn) return null;
        ACIModSettings settings = ACIMod.Settings;
        if (settings == null) return null;
        string explanation = MeditationCalculator.GetMeditationBonusExplanation(pawn, settings.enableMeditationModifiers, settings.selectedLoreTheme);
        if (string.IsNullOrEmpty(explanation)) return null;
        return "ACI.BloodlineEffects".Translate() + ": " + explanation;
    }
}

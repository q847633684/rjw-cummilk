using System.Collections.Generic;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>KCD 穿孔软读：体液权限窗详情 + 打歪警示 + 轻微乳腺炎 MTB 修正。</summary>
public static class KcdPiercingFluidAccessHelper
{
    const float BotchedMastitisMtbMult = 0.88f;

    public static float GetBreastMastitisMtbMult(Pawn pawn)
        => HasBotched(pawn, "KCD_Piercing_Nipple_Botched") ? BotchedMastitisMtbMult : 1f;

    public static string BreastCardWarning(Pawn pawn)
    {
        if (HasBotched(pawn, "KCD_Piercing_Nipple_Botched"))
            return "MilkCum.FluidAccessKcdBotchedWarn".Translate();
        return null;
    }

    public static string GenitalSemenCardWarning(Pawn pawn)
    {
        if (HasAnyBotched(pawn, "KCD_Piercing_PA_Botched", "KCD_Piercing_Prostate_Botched"))
            return "MilkCum.FluidAccessKcdBotchedWarn".Translate();
        return null;
    }

    public static string GenitalVaginaCardWarning(Pawn pawn)
    {
        if (HasAnyBotched(pawn,
                "KCD_Piercing_VCH_Botched",
                "KCD_Piercing_Albertina_Botched",
                "KCD_Piercing_ClitGlans_Botched"))
            return "MilkCum.FluidAccessKcdBotchedWarn".Translate();
        return null;
    }

    public static void AppendBreastDetailLines(Pawn pawn, List<string> lines)
    {
        if (pawn?.health?.hediffSet == null || lines == null) return;
        AppendIfPresent(pawn, lines, "KCD_Piercing_Nipple");
        AppendIfPresent(pawn, lines, "KCD_Piercing_Nipple_Botched");
    }

    public static void AppendGenitalSemenDetailLines(Pawn pawn, List<string> lines)
    {
        if (pawn?.health?.hediffSet == null || lines == null) return;
        AppendIfPresent(pawn, lines, "KCD_Piercing_PA");
        AppendIfPresent(pawn, lines, "KCD_Piercing_PA_Botched");
        AppendIfPresent(pawn, lines, "KCD_Piercing_Prostate");
        AppendIfPresent(pawn, lines, "KCD_Piercing_Prostate_Botched");
    }

    public static void AppendGenitalVaginaDetailLines(Pawn pawn, List<string> lines)
    {
        if (pawn?.health?.hediffSet == null || lines == null) return;
        AppendIfPresent(pawn, lines, "KCD_Piercing_VCH");
        AppendIfPresent(pawn, lines, "KCD_Piercing_VCH_Botched");
        AppendIfPresent(pawn, lines, "KCD_Piercing_Albertina");
        AppendIfPresent(pawn, lines, "KCD_Piercing_Albertina_Botched");
        AppendIfPresent(pawn, lines, "KCD_Piercing_ClitGlans");
        AppendIfPresent(pawn, lines, "KCD_Piercing_ClitGlans_Botched");
    }

    static void AppendIfPresent(Pawn pawn, List<string> lines, string defName)
    {
        HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(defName);
        if (def == null || !pawn.health.hediffSet.HasHediff(def)) return;
        Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(def);
        string lab = h?.LabelCap ?? def.LabelCap;
        bool botched = defName.EndsWith("_Botched");
        lines.Add(botched
            ? "MilkCum.FluidAccessKcdPiercingBotchedDetail".Translate(lab)
            : "MilkCum.FluidAccessKcdPiercingDetail".Translate(lab));
    }

    static bool HasBotched(Pawn pawn, string defName)
    {
        HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(defName);
        return def != null && pawn?.health?.hediffSet != null && pawn.health.hediffSet.HasHediff(def);
    }

    static bool HasAnyBotched(Pawn pawn, params string[] defNames)
    {
        for (int i = 0; i < defNames.Length; i++)
            if (HasBotched(pawn, defNames[i])) return true;
        return false;
    }
}
using System.Collections.Generic;
using BodyFluid.ACI.Core.Utilities;
using RimWorld;
using Verse;

namespace BodyFluid.Lactation;

/// <summary>KCD 穿孔软读：体液权限窗详情 + 打歪警示 + 轻微乳腺炎 MTB 修正。</summary>
public static class KcdPiercingFluidAccessHelper
{
    const float BotchedMastitisMtbMult = 0.88f;

    static HediffDef Hediff(string name) => DefUtility.GetHediffDef(name);

    static readonly HediffDef NippleBotched = Hediff("KCD_Piercing_Nipple_Botched");
    static readonly HediffDef PaBotched = Hediff("KCD_Piercing_PA_Botched");
    static readonly HediffDef ProstateBotched = Hediff("KCD_Piercing_Prostate_Botched");
    static readonly HediffDef VchBotched = Hediff("KCD_Piercing_VCH_Botched");
    static readonly HediffDef AlbertinaBotched = Hediff("KCD_Piercing_Albertina_Botched");
    static readonly HediffDef ClitGlansBotched = Hediff("KCD_Piercing_ClitGlans_Botched");

    public static float GetBreastMastitisMtbMult(Pawn pawn)
        => HasHediff(pawn, NippleBotched) ? BotchedMastitisMtbMult : 1f;

    public static string BreastCardWarning(Pawn pawn)
    {
        if (HasHediff(pawn, NippleBotched))
            return "BodyFluid.FluidAccessKcdBotchedWarn".Translate();
        return null;
    }

    public static string GenitalSemenCardWarning(Pawn pawn)
    {
        if (HasHediff(pawn, PaBotched) || HasHediff(pawn, ProstateBotched))
            return "BodyFluid.FluidAccessKcdBotchedWarn".Translate();
        return null;
    }

    public static string GenitalVaginaCardWarning(Pawn pawn)
    {
        if (HasHediff(pawn, VchBotched) || HasHediff(pawn, AlbertinaBotched) || HasHediff(pawn, ClitGlansBotched))
            return "BodyFluid.FluidAccessKcdBotchedWarn".Translate();
        return null;
    }

    public static void AppendBreastDetailLines(Pawn pawn, List<string> lines)
    {
        if (pawn?.health?.hediffSet == null || lines == null) return;
        AppendIfPresent(pawn, lines, Hediff("KCD_Piercing_Nipple"), botched: false);
        AppendIfPresent(pawn, lines, NippleBotched, botched: true);
    }

    public static void AppendGenitalSemenDetailLines(Pawn pawn, List<string> lines)
    {
        if (pawn?.health?.hediffSet == null || lines == null) return;
        AppendIfPresent(pawn, lines, Hediff("KCD_Piercing_PA"), botched: false);
        AppendIfPresent(pawn, lines, PaBotched, botched: true);
        AppendIfPresent(pawn, lines, Hediff("KCD_Piercing_Prostate"), botched: false);
        AppendIfPresent(pawn, lines, ProstateBotched, botched: true);
    }

    public static void AppendGenitalVaginaDetailLines(Pawn pawn, List<string> lines)
    {
        if (pawn?.health?.hediffSet == null || lines == null) return;
        AppendIfPresent(pawn, lines, Hediff("KCD_Piercing_VCH"), botched: false);
        AppendIfPresent(pawn, lines, VchBotched, botched: true);
        AppendIfPresent(pawn, lines, Hediff("KCD_Piercing_Albertina"), botched: false);
        AppendIfPresent(pawn, lines, AlbertinaBotched, botched: true);
        AppendIfPresent(pawn, lines, Hediff("KCD_Piercing_ClitGlans"), botched: false);
        AppendIfPresent(pawn, lines, ClitGlansBotched, botched: true);
    }

    static void AppendIfPresent(Pawn pawn, List<string> lines, HediffDef def, bool botched)
    {
        if (def == null || !pawn.health.hediffSet.HasHediff(def)) return;
        Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(def);
        string lab = h?.LabelCap ?? def.LabelCap;
        lines.Add(botched
            ? "BodyFluid.FluidAccessKcdPiercingBotchedDetail".Translate(lab)
            : "BodyFluid.FluidAccessKcdPiercingDetail".Translate(lab));
    }

    static readonly HediffDef NippleDef = Hediff("KCD_Piercing_Nipple");

    public static bool HasUnhealedBreastPiercing(Pawn pawn)
    {
        if (pawn?.health?.hediffSet?.hediffs == null) return false;
        var list = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < list.Count; i++)
        {
            Hediff h = list[i];
            if (h == null) continue;
            if (h.def != NippleDef && h.def != NippleBotched) continue;
            if (h.Severity < 0.99f) return true;
        }
        return false;
    }

    static bool HasHediff(Pawn pawn, HediffDef def)
        => def != null && pawn?.health?.hediffSet != null && pawn.health.hediffSet.HasHediff(def);
}
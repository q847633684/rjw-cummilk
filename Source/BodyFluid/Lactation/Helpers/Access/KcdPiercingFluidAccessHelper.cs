using BodyFluid.ACI;
using Verse;

namespace BodyFluid.Lactation;

/// <summary>KCD 穿孔软读：轻微乳腺炎 MTB 修正与未愈合乳头穿孔检测。</summary>
public static class KcdPiercingFluidAccessHelper
{
    const float BotchedMastitisMtbMult = 0.88f;

    static HediffDef Hediff(string name) => DefUtility.GetHediffDef(name);

    static readonly HediffDef NippleDef = Hediff("KCD_Piercing_Nipple");
    static readonly HediffDef NippleBotched = Hediff("KCD_Piercing_Nipple_Botched");

    public static float GetBreastMastitisMtbMult(Pawn pawn)
        => HasHediff(pawn, NippleBotched) ? BotchedMastitisMtbMult : 1f;

    public static bool HasUnhealedBreastPiercing(Pawn pawn)
    {
        if (pawn?.health?.hediffSet?.hediffs == null) return false;
        var list = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < list.Count; i++)
        {
            Hediff h = list[i];
            if (h == null) continue;
            if (h.def != NippleDef && h.def != NippleBotched) continue;
            if (h is BodyFluid.KCD.Hediff_Piercing hp && hp.HolePermanent) continue;
            if (h.Severity < BodyFluid.KCD.PiercingEffectRules.HealedSeverityThreshold) return true;
        }
        return false;
    }

    static bool HasHediff(Pawn pawn, HediffDef def)
        => def != null && pawn?.health?.hediffSet != null && pawn.health.hediffSet.HasHediff(def);
}

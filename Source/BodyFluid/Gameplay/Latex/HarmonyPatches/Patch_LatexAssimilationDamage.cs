using HarmonyLib;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Latex;

/// <summary>
/// Assimilation 2.0 elastic anti-fracture / anti-dismemberment mitigation.
/// Reduces incoming non-surgical physical injury severity by 25% once per injury
/// when the hit part (or an eligible major ancestor part) has reached &gt;= 80% assimilation
/// (halved to 12.5% when coating an artificial/bionic/archotech part).
/// </summary>
[HarmonyPatch(
    typeof(DamageWorker_AddInjury),
    "FinalizeAndAddInjury",
    new[] { typeof(Pawn), typeof(Hediff_Injury), typeof(DamageInfo), typeof(DamageWorker.DamageResult) })]
public static class Patch_LatexAssimilationDamage
{
    public const float MitigationMultiplier = 0.75f;
    public const float CoatedMitigationMultiplier = 0.875f;

    public static void Prefix(Pawn pawn, Hediff_Injury injury, DamageInfo dinfo)
    {
        if (pawn == null || pawn.Dead || pawn.Destroyed) return;
        if (injury == null || injury.Part == null || injury.Severity <= 0f) return;
        if (!ShouldMitigateDamageDef(dinfo.Def)) return;
        if (LatexAssimilationSystem.GetController(pawn) == null) return;
        if (!LatexAssimilationSystem.IsPartProtectedByElasticLatex(pawn, injury.Part)) return;

        bool coatedArtificial = LatexAssimilationSystem.HasAddedPartOn(pawn, injury.Part);
        injury.Severity *= coatedArtificial ? CoatedMitigationMultiplier : MitigationMultiplier;
    }

    static bool ShouldMitigateDamageDef(DamageDef def)
    {
        if (def == null || !def.harmsHealth) return false;
        if (def == DamageDefOf.SurgicalCut
            || def == DamageDefOf.ExecutionCut
            || def == DamageDefOf.Extinguish
            || def == DamageDefOf.Smoke
            || def == DamageDefOf.Deterioration
            || def == DamageDefOf.Rotting
            || def == DamageDefOf.Psychic
            || def == DamageDefOf.ToxGas
            || def == DamageDefOf.EMP
            || def == DamageDefOf.Stun
            || def == DamageDefOf.NerveStun)
        {
            return false;
        }
        return true;
    }
}

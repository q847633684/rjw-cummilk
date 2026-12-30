using BodyFluid.Core;
using Verse;

namespace BodyFluid.Lactation;

/// <summary>VRE 等为 Xenotype（仍是 Human）：按 xenotype 映射专用奶；独立种族则写入 defaultMilkProducts。</summary>
public static class RaceMilkDefaultsBootstrap
{
    /// <summary>在 GetMilkProductDef 基因奶之后、种族表之前调用。</summary>
    public static ThingDef TryGetXenotypeMilk(Pawn pawn)
    {
        if (pawn?.genes == null) return null;
        if (ModsConfig.BiotechActive && HasHemolactationGene(pawn))
        {
            ThingDef bloodMilk = DefDatabase<ThingDef>.GetNamedSilentFail("BodyFluid_CrimsonBloodMilk");
            if (bloodMilk != null) return bloodMilk;
        }
        if (pawn.genes.Xenotype == null) return null;
        string x = pawn.genes.Xenotype.defName;
        return x switch
        {
            "VRE_Poluxkin" or "VRE_Gauranlenkin" or "VRE_Animakin" => DefDatabase<ThingDef>.GetNamedSilentFail("BodyFluid_PhytokinSapMilk"),
            "VRE_Fungoid" => DefDatabase<ThingDef>.GetNamedSilentFail("BodyFluid_FungoidSporeMilk"),
            "Highmate" => DefDatabase<ThingDef>.GetNamedSilentFail("BodyFluid_HighmateNectarMilk"),
            "Impid" => DefDatabase<ThingDef>.GetNamedSilentFail("BodyFluid_ImpidSpiceMilk"),
            "Dirtmole" => DefDatabase<ThingDef>.GetNamedSilentFail("BodyFluid_DirtmoleMineralMilk"),
            _ => null
        };
    }

    static GeneDef _hemolactationGeneDef;
    static bool _hemolactationLookedUp;

    public static bool HasHemolactationGene(Pawn pawn)
    {
        if (!ModsConfig.BiotechActive || pawn?.genes == null) return false;
        if (!_hemolactationLookedUp)
        {
            _hemolactationLookedUp = true;
            _hemolactationGeneDef = DefDatabase<GeneDef>.GetNamedSilentFail("BodyFluid_Gene_Hemolactation");
        }
        return _hemolactationGeneDef != null && pawn.genes.HasActiveGene(_hemolactationGeneDef);
    }

    public static void Apply()
    {
        foreach (string raceName in new[] { "IG_InsectGirl", "InsectGirl", "Alien_InsectGirl" })
        {
            var race = DefDatabase<ThingDef>.GetNamedSilentFail(raceName);
            if (race?.race == null || BodyFluidDefOf.BodyFluid_HumanMilk == null) continue;
            BodyFluidSettings.RegisterDefaultMilkProduct(race, BodyFluidDefOf.BodyFluid_HumanMilk);
        }
    }
}

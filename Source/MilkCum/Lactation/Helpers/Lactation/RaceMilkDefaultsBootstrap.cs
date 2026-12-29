using MilkCum.Core;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>VRE 等为 Xenotype（仍是 Human）：按 xenotype 映射专用奶；独立种族则写入 defaultMilkProducts。</summary>
public static class RaceMilkDefaultsBootstrap
{
    /// <summary>在 GetMilkProductDef 基因奶之后、种族表之前调用。</summary>
    public static ThingDef TryGetXenotypeMilk(Pawn pawn)
    {
        if (pawn?.genes?.Xenotype == null) return null;
        string x = pawn.genes.Xenotype.defName;
        return x switch
        {
            "VRE_Poluxkin" => DefDatabase<ThingDef>.GetNamedSilentFail("MilkCum_PhytokinSapMilk"),
            "VRE_Fungoid" => DefDatabase<ThingDef>.GetNamedSilentFail("MilkCum_FungoidSporeMilk"),
            _ => null
        };
    }

    public static void Apply()
    {
        foreach (string raceName in new[] { "IG_InsectGirl", "InsectGirl", "Alien_InsectGirl" })
        {
            var race = DefDatabase<ThingDef>.GetNamedSilentFail(raceName);
            if (race?.race == null || MilkCumDefOf.MilkCum_HumanMilk == null) continue;
            MilkCumSettings.RegisterDefaultMilkProduct(race, MilkCumDefOf.MilkCum_HumanMilk);
        }
    }
}

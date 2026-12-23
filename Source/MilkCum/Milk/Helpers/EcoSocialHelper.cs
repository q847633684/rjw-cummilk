using MilkCum.Compat;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>P4/P5 轻量故事与经济钩：溢奶着衣、奴隶镇压、嫉妒、名人溢价、天气、暖饮。</summary>
public static class EcoSocialHelper
{
    public static void NotifyOverflowFilth(Pawn pawn, int filthSpawned)
    {
        if (pawn == null || filthSpawned <= 0 || !pawn.RaceProps.Humanlike) return;
        if (MilkCumSettings.apparelOverflowMode == MilkCumSettings.ApparelOverflowMode.WetClothes)
            TryWetClothesThought(pawn);
        else
            TryGain(pawn, DefDatabase<ThoughtDef>.GetNamedSilentFail("MilkCum_ArmorEngorgeDiscomfort"));

        if (QuirksCompat.HasNamedQuirk(pawn, "Messy"))
            TryGain(pawn, DefDatabase<ThoughtDef>.GetNamedSilentFail("MilkCum_MessyOverflowJoy"));
        if (QuirksCompat.HasNamedQuirk(pawn, "Breeder") || QuirksCompat.HasNamedQuirk(pawn, "Cumslut"))
            TryGain(pawn, DefDatabase<ThoughtDef>.GetNamedSilentFail("MilkCum_BreederFluidComfort"));
    }

    /// <summary>胸前遮盖时溢奶量倍率：湿衣模式吸收一部分（少落地）；无遮盖 1。</summary>
    public static float GetApparelOverflowAmountMult(Pawn pawn)
    {
        if (pawn == null) return 1f;
        if (MilkCumSettings.apparelOverflowMode != MilkCumSettings.ApparelOverflowMode.WetClothes)
            return 1f;
        if (!HasChestCovering(pawn)) return 1f;
        return 0.7f; // 衣物吸住约三成，落地污物减少
    }

    static bool HasChestCovering(Pawn pawn)
    {
        if (pawn.apparel?.WornApparel == null) return false;
        BodyPartGroupDef chest = DefDatabase<BodyPartGroupDef>.GetNamedSilentFail("ChestBPG")
            ?? DefDatabase<BodyPartGroupDef>.GetNamedSilentFail("Chest");
        var worn = pawn.apparel.WornApparel;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap?.def == null) continue;
            if (IsS16NippleSticker(ap.def.defName))
                return true;
            var groups = ap.def.apparel?.bodyPartGroups;
            if (groups == null) continue;
            if (groups.Contains(BodyPartGroupDefOf.Torso) || (chest != null && groups.Contains(chest)))
                return true;
        }
        return false;
    }

    static bool IsS16NippleSticker(string defName)
        => defName is "S16_RoundStickers" or "S16_BlackStickers" or "S16_StickersC";

    static void TryWetClothesThought(Pawn pawn)
    {
        if (!HasChestCovering(pawn)) return;
        ThoughtDef shame = DefDatabase<ThoughtDef>.GetNamedSilentFail("MilkCum_WetClothesShame");
        ThoughtDef exhibition = DefDatabase<ThoughtDef>.GetNamedSilentFail("MilkCum_WetClothesExhibition");
        if (QuirksCompat.HasNamedQuirk(pawn, "Messy") || QuirksCompat.HasNamedQuirk(pawn, "Exhibitionist"))
            TryGain(pawn, exhibition ?? shame);
        else
            TryGain(pawn, shame);
    }

    /// <summary>重甲压迫：堵塞/条件系数惩罚（仅 ArmorClog 模式）。</summary>
    public static float GetArmorClogConditionMult(Pawn pawn)
    {
        if (MilkCumSettings.apparelOverflowMode != MilkCumSettings.ApparelOverflowMode.ArmorClog) return 1f;
        if (pawn?.apparel?.WornApparel == null) return 1f;
        float armor = 0f;
        var worn = pawn.apparel.WornApparel;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel a = worn[i];
            if (a == null) continue;
            armor += a.GetStatValue(StatDefOf.ArmorRating_Sharp);
        }
        if (armor < 0.35f) return 1f;
        return Mathf.Clamp(1f - 0.12f * Mathf.InverseLerp(0.35f, 1.2f, armor), 0.85f, 1f);
    }

    /// <summary>奴隶被挤后轻度镇压（可关；效果极轻，不滑向调教经济）。</summary>
    public static void NotifyMilkedSuppression(Pawn milked, Pawn doer)
    {
        if (!MilkCumSettings.enableSlaveMilkingSuppression) return;
        if (milked == null || !milked.IsSlaveOfColony) return;
        NeedDef suppressDef = DefDatabase<NeedDef>.GetNamedSilentFail("Suppression");
        Need need = suppressDef != null ? milked.needs?.TryGetNeed(suppressDef) : null;
        if (need != null)
            need.CurLevel = Mathf.Min(need.MaxLevel, need.CurLevel + 0.015f);
    }

    /// <summary>伴侣撞见爱人吸吮他人 → 嫉妒。</summary>
    public static void NotifyPartnerJealousy(Pawn suckler, Pawn producer)
    {
        if (!MilkCumSettings.enablePartnerJealousy) return;
        if (suckler == null || producer == null || suckler.Map == null) return;
        if (!suckler.IsAdult() || !producer.IsAdult()) return;
        Pawn partner = LovePartnerRelationUtility.ExistingMostLikedLovePartner(suckler, allowDead: false);
        if (partner == null || partner == producer || !partner.Spawned || partner.Map != suckler.Map) return;
        if (!GenSight.LineOfSight(partner.Position, suckler.Position, suckler.Map))
            return;
        ThoughtDef t = DefDatabase<ThoughtDef>.GetNamedSilentFail("MilkCum_PartnerJealousSuckle");
        if (t != null)
            partner.needs?.mood?.thoughts?.memories?.TryGainMemory(t, suckler);
    }

    /// <summary>ShowProducer 名人溢价：高魅力/贵族/强血 × 市价。</summary>
    public static float GetCelebrityMarketMult(Thing thing)
    {
        if (!MilkCumSettings.enableCelebrityMilkPremium) return 1f;
        var show = thing?.TryGetComp<CompShowProducer>();
        Pawn p = show?.producer;
        if (p == null) return 1f;
        float m = 1f;
        float beauty = p.GetStatValue(StatDefOf.PawnBeauty);
        if (beauty > 0f) m += 0.04f * beauty;
        if (ModsConfig.RoyaltyActive && p.royalty?.MostSeniorTitle != null)
            m += 0.08f;
        if (AciLactationCompat.HasStrongBlood(p))
            m += 0.05f;
        return Mathf.Clamp(m, 1f, 1.25f);
    }

    /// <summary>天气：寒流微降流速；热浪略抬产奶。</summary>
    public static float GetWeatherFlowMult(Pawn pawn)
    {
        if (!MilkCumSettings.enableWeatherLactationMods) return 1f;
        Map map = pawn?.Map;
        if (map?.mapTemperature == null) return 1f;
        float outdoor = map.mapTemperature.OutdoorTemp;
        if (outdoor < 0f)
            return Mathf.Lerp(0.92f, 1f, Mathf.InverseLerp(-20f, 0f, outdoor));
        if (outdoor > 35f)
            return Mathf.Lerp(1f, 1.04f, Mathf.InverseLerp(35f, 45f, outdoor));
        return 1f;
    }

    public static float GetWeatherMastitisMtbMult(Pawn pawn)
    {
        if (!MilkCumSettings.enableWeatherLactationMods) return 1f;
        Map map = pawn?.Map;
        if (map?.mapTemperature == null) return 1f;
        float outdoor = map.mapTemperature.OutdoorTemp;
        if (outdoor > 38f)
            return Mathf.Lerp(1f, 0.9f, Mathf.InverseLerp(38f, 48f, outdoor));
        return 1f;
    }

    /// <summary>温热奶饮：非冷藏环境盖章奶。</summary>
    public static void NotifyWarmMilkDrink(Pawn ingester, Thing food)
    {
        if (!MilkCumSettings.enableWarmMilkDrinkThought) return;
        if (ingester == null || food == null) return;
        var show = food.TryGetComp<CompShowProducer>();
        if (show == null || show.milkQuality < 0f) return;
        Room room = food.GetRoom();
        if (room != null && room.Temperature < 5f) return;
        TryGain(ingester, DefDatabase<ThoughtDef>.GetNamedSilentFail("MilkCum_WarmMilkDrink"));
    }

    static void TryGain(Pawn p, ThoughtDef def)
    {
        if (p == null || def == null) return;
        p.needs?.mood?.thoughts?.memories?.TryGainMemory(def);
    }
}

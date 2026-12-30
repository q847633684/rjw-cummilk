using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using RimWorld;
using Verse;

namespace BodyFluid.ACI;

public static class MeditationCalculator
{
    private class PawnMeditationCache
    {
        public int LastThoughtTick { get; set; } = -999999;

        public int LastFamilyCountTick { get; set; } = -1;

        public int CachedFamilyCount { get; set; }

        public IntVec3 LastPosition { get; set; } = IntVec3.Invalid;

        // OPT-04：主题加成（含全图扫描）按 tick 缓存，避免渲染帧/每 tick 重复扫描。
        public int LastThemeBonusTick { get; set; } = -1;

        public float CachedThemeBonus { get; set; } = 1f;

        public LoreTheme CachedTheme { get; set; }
    }

    private static readonly ConditionalWeakTable<Pawn, PawnMeditationCache> _pawnCache = new ConditionalWeakTable<Pawn, PawnMeditationCache>();

    /// <summary>血统冥想倍率。allowMoodlet 仅在非渲染路径（冥想 tick）为 true，避免 OnGUI 触发心情副作用。</summary>
    public static float GetBloodlineMeditationMultiplier(Pawn pawn, bool meditationBonusesEnabled, LoreTheme currentLoreTheme, bool allowMoodlet = true)
    {
        if (!ModsConfig.RoyaltyActive || !MeetsBaseRequirements(pawn, meditationBonusesEnabled))
        {
            return 1f;
        }
        float geneBasedMultiplier = GetGeneBasedMultiplier(pawn);
        float familyProximityBonus = GetFamilyProximityBonus(pawn);
        // OPT-04：主题加成缓存（≤625 tick 复用一次全图扫描），并与心情共用同一判定结果。
        float themeSpecificBonus = GetThemeSpecificBonusCached(pawn, currentLoreTheme);
        if (allowMoodlet && themeSpecificBonus > 1f)
            TryApplyThemeMoodlet(pawn, currentLoreTheme);
        return geneBasedMultiplier * familyProximityBonus * themeSpecificBonus;
    }

    internal static void TryApplyThemeMoodletOnTick(Pawn pawn, bool meditationBonusesEnabled, LoreTheme currentLoreTheme)
    {
        if (!ModsConfig.RoyaltyActive || !MeetsBaseRequirements(pawn, meditationBonusesEnabled))
            return;
        if (GetThemeSpecificBonusCached(pawn, currentLoreTheme) > 1f)
            TryApplyThemeMoodlet(pawn, currentLoreTheme);
    }

    /// <summary>OPT-04：主题加成按 (Pawn, tick) 缓存；同 tick 内 OnGUI/每 tick 调用只做一次全图扫描。</summary>
    private static float GetThemeSpecificBonusCached(Pawn pawn, LoreTheme currentTheme)
    {
        PawnMeditationCache cache = _pawnCache.GetOrCreateValue(pawn);
        int now = Find.TickManager.TicksGame;
        if (now - cache.LastThemeBonusTick < 625 && cache.CachedTheme == currentTheme)
            return cache.CachedThemeBonus;
        float bonus = GetThemeSpecificBonus(pawn, currentTheme);
        cache.LastThemeBonusTick = now;
        cache.CachedTheme = currentTheme;
        cache.CachedThemeBonus = bonus;
        return bonus;
    }

    private static bool MeetsBaseRequirements(Pawn pawn, bool meditationBonusesEnabled)
    {
        if (meditationBonusesEnabled && PawnHelper.IsValidForGenetics(pawn))
        {
            return BloodlineUtility.HasAnyBloodlineGene(pawn);
        }
        return false;
    }

    private static float GetGeneBasedMultiplier(Pawn pawn)
    {
        if (!PawnHelper.IsValidForGenetics(pawn))
        {
            return 1f;
        }
        if (BloodlineUtility.HasStrongBloodGene(pawn))
        {
            GeneDef gen3 = DefUtility.GetGeneDef("ACI_Strong_Blood_Gen3");
            GeneDef gen2 = DefUtility.GetGeneDef("ACI_Strong_Blood_Gen2");
            List<Gene> list = pawn.genes?.GenesListForReading;
            if (list != null)
            {
                foreach (Gene item in list)
                {
                    if (item?.def == null) continue;
                    if (gen3 != null && item.def == gen3) return 1.5f;
                    if (gen2 != null && item.def == gen2) return 1.35f;
                }
            }
            return 1.2f;
        }
        if (BloodlineUtility.HasInbredGene(pawn))
        {
            GeneDef inbredGen3 = DefUtility.GetGeneDef("ACI_Inbred_Gen3");
            GeneDef inbredGen2 = DefUtility.GetGeneDef("ACI_Inbred_Gen2");
            List<Gene> list2 = pawn.genes?.GenesListForReading;
            if (list2 != null)
            {
                foreach (Gene item2 in list2)
                {
                    if (item2?.def == null) continue;
                    if (inbredGen3 != null && item2.def == inbredGen3) return 0.65f;
                    if (inbredGen2 != null && item2.def == inbredGen2) return 0.75f;
                }
            }
            return 0.85f;
        }
        return 1f;
    }

    private static float GetFamilyProximityBonus(Pawn pawn)
    {
        if (!PawnHelper.IsValidForRelationships(pawn) || pawn?.Map == null)
        {
            return 1f;
        }
        if (GetNearbyFamilyCached(pawn) <= 0)
        {
            return 1f;
        }
        return 1.15f;
    }

    private static int GetNearbyFamilyCached(Pawn pawn)
    {
        if (pawn.Map == null || pawn.Faction == null)
        {
            return 0;
        }
        PawnMeditationCache orCreateValue = _pawnCache.GetOrCreateValue(pawn);
        int ticksGame = Find.TickManager.TicksGame;
        if (ticksGame - orCreateValue.LastFamilyCountTick < 625 && orCreateValue.LastPosition.IsValid && orCreateValue.LastPosition.DistanceTo(pawn.Position) <= 5f)
        {
            return orCreateValue.CachedFamilyCount;
        }
        int num = CalculateNearbyFamily(pawn);
        orCreateValue.LastFamilyCountTick = ticksGame;
        orCreateValue.CachedFamilyCount = num;
        orCreateValue.LastPosition = pawn.Position;
        return num;
    }

    private static int CalculateNearbyFamily(Pawn pawn)
    {
        bool favoredKinSeeking = ACIMod.PreceptHandler?.PawnHasPrecept(pawn, "ACI_Kin_Seeking_Favored") ?? false;
        IEnumerable<Pawn> enumerable = from p in GenRadial.RadialDistinctThingsAround(pawn.Position, pawn.Map, 20f, useCenter: true).OfType<Pawn>()
            where p.Faction == pawn.Faction
            select p;
        int num = 0;
        foreach (Pawn item in enumerable)
        {
            if (item != pawn && !(GetEffectiveDistance(pawn, item) > 20f) && FamilyUtility.AreRelatedByBlood(pawn, item) && ShouldGrantProximityBonus(pawn, item, favoredKinSeeking))
            {
                num++;
            }
        }
        return num;
    }

    private static float GetEffectiveDistance(Pawn pawn1, Pawn pawn2)
    {
        if (pawn1.Map == null || pawn2.Map == null || pawn1.Map != pawn2.Map)
        {
            return float.MaxValue;
        }
        float num = pawn1.Position.DistanceTo(pawn2.Position);
        float weatherMaxRangeCap = GetWeatherMaxRangeCap(pawn1.Map);
        if (weatherMaxRangeCap > 0f && num > weatherMaxRangeCap)
        {
            return float.MaxValue;
        }
        return num;
    }

    private static float GetWeatherMaxRangeCap(Map map)
    {
        if (map?.weatherManager == null)
        {
            return -1f;
        }
        return map.weatherManager.CurWeatherMaxRangeCap;
    }

    private static bool ShouldGrantProximityBonus(Pawn pawn, Pawn other, bool favoredKinSeeking)
    {
        if (FamilyUtility.AreSpousesOrLovers(pawn, other))
        {
            return true;
        }
        if (favoredKinSeeking && FamilyUtility.GetSpouseOrLover(other) != null)
        {
            Pawn spouseOrLover = FamilyUtility.GetSpouseOrLover(other);
            if (spouseOrLover != null)
            {
                return FamilyUtility.AreRelatedByBlood(other, spouseOrLover);
            }
            return false;
        }
        return false;
    }

    private static float GetThemeSpecificBonus(Pawn pawn, LoreTheme currentTheme)
    {
        if (currentTheme == LoreTheme.None || BloodlineUtility.HasInbredGene(pawn))
        {
            return 1f;
        }
        return currentTheme switch
        {
            LoreTheme.Medieval => GetMedievalBonus(pawn), 
            LoreTheme.Tribal => GetTribalBonus(pawn), 
            LoreTheme.Dynasty => GetDynastyBonus(pawn), 
            LoreTheme.Biotech => GetBiotechBonus(pawn), 
            _ => 1f, 
        };
    }

    private static float GetMedievalBonus(Pawn pawn)
    {
        if (HasNearbyThrone(pawn) || HasNearbyArt(pawn))
        {
            return 1.1f;
        }
        return 1f;
    }

    private static float GetTribalBonus(Pawn pawn)
    {
        if (IsOutdoors(pawn) || HasNearbyPlants(pawn))
        {
            return 1.1f;
        }
        return 1f;
    }

    private static float GetDynastyBonus(Pawn pawn)
    {
        int bloodlineGeneration = BloodlineUtility.GetBloodlineGeneration(pawn);
        if (bloodlineGeneration >= 2)
        {
            if (bloodlineGeneration >= 3)
            {
                return 1.25f;
            }
            return 1.15f;
        }
        if (bloodlineGeneration >= 1)
        {
            return 1.05f;
        }
        return 1f;
    }

    private static float GetBiotechBonus(Pawn pawn)
    {
        if (HasNearbyTech(pawn))
        {
            return 1.1f;
        }
        return 1f;
    }

    private static void TryApplyThemeMoodlet(Pawn pawn, LoreTheme currentTheme)
    {
        // OPT-04：激活判定已由调用方（缓存后的主题加成 > 1f）完成，这里不再二次全图扫描。
        if (!PawnHelper.CanReceiveThoughts(pawn) || currentTheme == LoreTheme.None || BloodlineUtility.HasInbredGene(pawn))
        {
            return;
        }
        PawnMeditationCache orCreateValue = _pawnCache.GetOrCreateValue(pawn);
        int ticksGame = Find.TickManager.TicksGame;
        int num = 180000;
        if (ticksGame - orCreateValue.LastThoughtTick >= num && Rand.Chance(0.3f))
        {
            ThoughtDef themeMeditationThought = GetThemeMeditationThought(currentTheme);
            if (themeMeditationThought != null)
            {
                pawn.needs.mood.thoughts.memories.TryGainMemory(themeMeditationThought);
                orCreateValue.LastThoughtTick = ticksGame;
            }
        }
    }

    private static ThoughtDef? GetThemeMeditationThought(LoreTheme theme)
    {
        return DefUtility.GetThoughtDef("ACI_Meditation");
    }

    private static bool HasNearbyThrone(Pawn pawn)
    {
        if (pawn.Map == null)
        {
            return false;
        }
        return pawn.Map.listerThings.ThingsOfDef(ThingDefOf.Throne).Any((Thing throne) => GetEffectiveDistanceToThing(pawn, throne) <= 20f);
    }

    private static bool HasNearbyArt(Pawn pawn)
    {
        if (pawn.Map == null)
        {
            return false;
        }
        return pawn.Map.listerThings.ThingsInGroup(ThingRequestGroup.Art).Any((Thing art) => GetEffectiveDistanceToThing(pawn, art) <= 10f);
    }

    private static bool IsOutdoors(Pawn pawn)
    {
        if (pawn.Map == null)
        {
            return false;
        }
        return !pawn.Position.Roofed(pawn.Map);
    }

    private static bool HasNearbyPlants(Pawn pawn)
    {
        if (pawn.Map == null)
        {
            return false;
        }
        return pawn.Map.listerThings.ThingsInGroup(ThingRequestGroup.Plant).Any((Thing plant) => GetEffectiveDistanceToThing(pawn, plant) <= 8f);
    }

    private static bool HasNearbyTech(Pawn pawn)
    {
        if (pawn.Map == null)
        {
            return false;
        }
        return pawn.Map.listerBuildings.allBuildingsColonist.Any(delegate(Building building)
        {
            if (GetEffectiveDistanceToThing(pawn, building) <= 12f)
            {
                if (!CountsAsMeditationTechBuilding(building))
                    return false;
                return true;
            }
            return false;
        });
    }

    static readonly Dictionary<string, bool> MeditationTechCache = new();

    static bool CountsAsMeditationTechBuilding(Building building)
    {
        if (building?.def == null) return false;
        string name = building.def.defName;
        if (!string.IsNullOrEmpty(name) && MeditationTechCache.TryGetValue(name, out bool cached))
            return cached;
        BuildingProperties props = building.def.building;
        bool result = props != null && !props.isInert;
        if (!result && !string.IsNullOrEmpty(name))
            result = name.Contains("Console", StringComparison.Ordinal)
                || name.Contains("Computer", StringComparison.Ordinal);
        if (!string.IsNullOrEmpty(name))
            MeditationTechCache[name] = result;
        return result;
    }

    private static float GetEffectiveDistanceToThing(Pawn pawn, Thing thing)
    {
        if (pawn.Map == null || thing.Map == null || pawn.Map != thing.Map)
        {
            return float.MaxValue;
        }
        float num = pawn.Position.DistanceTo(thing.Position);
        float weatherMaxRangeCap = GetWeatherMaxRangeCap(pawn.Map);
        if (weatherMaxRangeCap > 0f && num > weatherMaxRangeCap)
        {
            return float.MaxValue;
        }
        return num;
    }

    public static string GetMeditationBonusExplanation(Pawn pawn, bool meditationBonusesEnabled, LoreTheme currentLoreTheme)
    {
        if (!ModsConfig.RoyaltyActive || !MeetsBaseRequirements(pawn, meditationBonusesEnabled))
        {
            return "";
        }
        // OPT-04：OnGUI/悬停说明只读数值，不触发心情副作用。
        float bloodlineMeditationMultiplier = GetBloodlineMeditationMultiplier(pawn, meditationBonusesEnabled, currentLoreTheme, allowMoodlet: false);
        if (Math.Abs(bloodlineMeditationMultiplier - 1f) < 0.01f)
        {
            return "";
        }
        string themeExplanation = GetThemeExplanation(currentLoreTheme, bloodlineMeditationMultiplier);
        string text = "";
        if (BloodlineUtility.HasStrongBloodGene(pawn))
        {
            text = "Bloodline genetics enhance psychic focus";
        }
        else if (BloodlineUtility.HasInbredGene(pawn))
        {
            text = "Genetic complications reduce meditation effectiveness";
        }
        string text2 = "";
        if (GetFamilyProximityBonus(pawn) > 1f)
        {
            PreceptHandler preceptHandler = ACIMod.PreceptHandler;
            text2 = ((preceptHandler == null || !preceptHandler.PawnHasPrecept(pawn, "ACI_Kin_Seeking_Favored")) ? $"Romantic bond with blood relative within {20} tiles strengthens psychic connection" : $"Romantic bond with blood relative within {20} tiles and kin-seeking ideology strengthen psychic connection");
        }
        IEnumerable<string> values = new string[3] { themeExplanation, text, text2 }.Where((string s) => !string.IsNullOrEmpty(s));
        return string.Join(". ", values) + ".";
    }

    private static string GetThemeExplanation(LoreTheme theme, float multiplier)
    {
        if (Math.Abs(multiplier - 1f) < 0.05f)
        {
            return "";
        }
        return theme switch
        {
            LoreTheme.Medieval => "Noble heritage resonates with royal surroundings", 
            LoreTheme.Tribal => "Ancestral spirits guide meditation in natural settings", 
            LoreTheme.Dynasty => "Generational legacy amplifies psychic potential", 
            LoreTheme.Biotech => "Genetic refinement optimizes neural pathways", 
            _ => "Bloodline heritage influences meditation effectiveness", 
        };
    }
}

using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Compat;

/// <summary>
/// #48 / #57–#62 血脉基因联动与 RJW-Genes 软桥：未安装 RJW-Genes 或 Biotech 时零报错、零硬依赖。
/// 所有成年伴侣判断均走 <see cref="SiblingBondUtility.IsAdultSiblingRomancePair"/>（含 allowSiblings 与 18 岁门槛）。
/// </summary>
public static class SiblingGenesCompat
{
    const float SharedGeneInheritChance = 0.72f;
    const float XenogenePromoteChance = 0.35f;
    const float RareParentGeneChance = 0.25f;
    const int ElderBrotherAgeLeadTicks = 600;
    const int TwinBirthDedupeTicks = 60000;

    static bool _pheromonePatched;

    // 防止刚生成的双胞胎再次触发双胞胎后处理（不跨存档持久化，仅用于同一次分娩窗口防重入）。
    static readonly HashSet<int> SpawnedTwinBabyIds = new();
    static readonly Dictionary<long, int> LastTwinBirthTickByPair = new();

    public static void ApplyPatches(Harmony harmony)
    {
        if (harmony == null || _pheromonePatched) return;
        _pheromonePatched = true;
        if (!RjwGenesCompat.IsActive) return;

        // #60 催情信息素软挂接：仅在目标 Mod 存在对应方法时挂载，签名漂移时安全跳过。
        try
        {
            Type pheromoneType = AccessTools.TypeByName("RJW_Genes.Gene_AphrodisiacPheromones")
                ?? AccessTools.TypeByName("RJW_Genes.PheromoneUtility");
            MethodInfo boostMethod = pheromoneType != null
                ? AccessTools.Method(pheromoneType, "ApplyPheromoneSocialBoost")
                    ?? AccessTools.Method(pheromoneType, "TryApplyPheromone")
                : null;
            if (boostMethod != null)
            {
                var prefix = new HarmonyMethod(typeof(SiblingGenesCompat), nameof(Prefix_BlockPheromoneSocialBoost));
                harmony.Patch(boostMethod, prefix: prefix);
            }
        }
        catch (Exception ex)
        {
            Log.Warning($"[BodyFluid/SiblingGenesCompat] Optional pheromone hook skipped: {ex.Message}");
        }
    }

    static bool Prefix_BlockPheromoneSocialBoost(Pawn target, Pawn source)
        => !ShouldBlockPheromoneSocialBoost(target, source);

    public static bool ShouldBlockPheromoneSocialBoost(Pawn target, Pawn source)
    {
        if (target == null || source == null || target == source) return false;
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(target, out Pawn partner)) return false;
        if (SiblingBondUtility.GetBondStage(target, partner) < SiblingBondStage.Contracted) return false;
        return source != partner;
    }

    /// <summary>#57 同源泌乳基因血脉共振倍率（双方共有泌乳/乳腺体液相关基因时上浮）。</summary>
    public static float SharedLactationResonanceMultiplier(Pawn a, Pawn b)
    {
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(a, b)) return 1f;
        float mult = 1f;
        if (RjwGenesCompat.IsActive && RjwGenesCompat.HasCumBreasts(a) && RjwGenesCompat.HasCumBreasts(b))
            mult += 0.25f;
        int shared = CountSharedEndogenes(a, b);
        if (shared >= 3)
            mult += 0.1f;
        return mult;
    }

    /// <summary>#58 多产/双生显性基因联动体液产出倍率微调。</summary>
    public static float GetFluidLimitBonusMult(Pawn a, Pawn b)
    {
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(a, b)) return 1f;
        float bonus = 1f;
        int shared = CountSharedEndogenes(a, b);
        if (shared >= 2)
            bonus += 0.1f;
        if (shared >= 5)
            bonus += 0.1f;
        return bonus;
    }

    /// <summary>#62 血脉共鸣度摘要（只读，供 FluidAccessSnapshot 显示）。</summary>
    public static bool TryGetResonanceSummaryLine(Pawn pawn, Pawn partner, out string line)
    {
        line = null;
        if (!ModsConfig.BiotechActive || !SiblingBondUtility.IsAdultSiblingRomancePair(pawn, partner))
            return false;
        int shared = CountSharedEndogenes(pawn, partner);
        if (shared <= 0) return false;
        float lacMult = SharedLactationResonanceMultiplier(pawn, partner);
        int pct = UnityEngine.Mathf.RoundToInt((lacMult - 1f) * 100f);
        line = "BodyFluid.SiblingBond.GeneResonance".Translate(shared, pct);
        return true;
    }

    public static int CountSharedEndogenes(Pawn a, Pawn b)
    {
        if (!ModsConfig.BiotechActive || a?.genes == null || b?.genes == null) return 0;
        var aDefs = new HashSet<GeneDef>();
        List<Gene> aList = a.genes.Endogenes;
        for (int i = 0; i < aList.Count; i++)
        {
            if (aList[i]?.def != null) aDefs.Add(aList[i].def);
        }
        int count = 0;
        List<Gene> bList = b.genes.Endogenes;
        for (int i = 0; i < bList.Count; i++)
        {
            GeneDef def = bList[i]?.def;
            if (def != null && aDefs.Remove(def))
                count++;
        }
        return count;
    }

    /// <summary>#34 成年同胞伴侣生育必产兄妹双胞胎（兄长在前略长、妹妹在后）。</summary>
    public static void TrySpawnSiblingTwin(Pawn firstBaby, Pawn mother, Pawn father)
    {
        if (firstBaby == null || mother == null || father == null) return;
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(mother, father)) return;
        if (SpawnedTwinBabyIds.Contains(firstBaby.thingIDNumber)) return;

        long pairKey = SiblingBondUtility.GetPairKey(mother, father);
        int nowTick = Find.TickManager?.TicksGame ?? 0;
        if (LastTwinBirthTickByPair.TryGetValue(pairKey, out int lastTick) && nowTick - lastTick < TwinBirthDedupeTicks)
            return;
        LastTwinBirthTickByPair[pairKey] = nowTick;

        // 固定第一胎为兄长（男）、第二胎为妹妹（女），并确保兄长生理年龄略长于妹妹。
        firstBaby.gender = Gender.Male;
        if (firstBaby.ageTracker != null)
            firstBaby.ageTracker.AgeBiologicalTicks += ElderBrotherAgeLeadTicks;

        PawnGenerationRequest req = new PawnGenerationRequest(
            kind: firstBaby.kindDef ?? PawnKindDefOf.Colonist,
            faction: mother.Faction ?? Faction.OfPlayer,
            context: PawnGenerationContext.NonPlayer,
            fixedGender: Gender.Female,
            fixedBiologicalAge: 0f,
            fixedChronologicalAge: 0f,
            allowDowned: true,
            canGeneratePawnRelations: false,
            forceGenerateNewPawn: true,
            developmentalStages: DevelopmentalStage.Newborn);
        Pawn sister = PawnGenerator.GeneratePawn(req);
        if (sister == null) return;

        SpawnedTwinBabyIds.Add(firstBaby.thingIDNumber);
        SpawnedTwinBabyIds.Add(sister.thingIDNumber);

        sister.gender = Gender.Female;
        if (firstBaby.ageTracker != null && sister.ageTracker != null
            && sister.ageTracker.AgeBiologicalTicks >= firstBaby.ageTracker.AgeBiologicalTicks)
        {
            long target = Math.Max(0L, firstBaby.ageTracker.AgeBiologicalTicks - ElderBrotherAgeLeadTicks);
            sister.ageTracker.AgeBiologicalTicks = target;
        }

        if (sister.relations != null)
        {
            sister.relations.AddDirectRelation(PawnRelationDefOf.Parent, mother);
            sister.relations.AddDirectRelation(PawnRelationDefOf.Parent, father);
            sister.relations.AddDirectRelation(PawnRelationDefOf.Sibling, firstBaby);
        }
        firstBaby.relations?.AddDirectRelation(PawnRelationDefOf.Sibling, sister);

        // #48 / #59 对双胞胎妹妹也应用基因纯化与固化后处理。
        TryPurifyAndPromoteGenes(sister, mother, father);

        if (firstBaby.Spawned && firstBaby.Map != null)
        {
            IntVec3 spawnPos = CellFinder.StandableCellNear(firstBaby.Position, firstBaby.Map, 2f);
            GenSpawn.Spawn(sister, spawnPos, firstBaby.Map);
        }
    }

    /// <summary>#48 基因纯化 / 双生显性 + #59 共有 Xenogene 固化为 Endogene。</summary>
    public static void TryPurifyAndPromoteGenes(Pawn baby, Pawn mother, Pawn father)
    {
        if (!ModsConfig.BiotechActive || baby?.genes == null || mother?.genes == null || father?.genes == null)
            return;
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(mother, father))
            return;

        // 1) #48 提升双亲共有或稀有的先天/后天基因同频继承率。
        var motherDefs = CollectAllGeneDefs(mother);
        var fatherDefs = CollectAllGeneDefs(father);

        foreach (GeneDef def in motherDefs)
        {
            if (def == null || baby.genes.HasActiveGene(def)) continue;
            bool shared = fatherDefs.Contains(def);
            float chance = shared ? SharedGeneInheritChance : RareParentGeneChance;
            if (Rand.Chance(chance))
                baby.genes.AddGene(def, xenogene: false);
        }
        foreach (GeneDef def in fatherDefs)
        {
            if (def == null || motherDefs.Contains(def) || baby.genes.HasActiveGene(def)) continue;
            if (Rand.Chance(RareParentGeneChance))
                baby.genes.AddGene(def, xenogene: false);
        }

        // 2) #59 将宝宝身上继承自双亲共有的 Xenogene 固化为可继续遗传的 Endogene。
        List<Gene> xenoSnapshot = new(baby.genes.Xenogenes);
        for (int i = 0; i < xenoSnapshot.Count; i++)
        {
            Gene g = xenoSnapshot[i];
            if (g?.def == null) continue;
            if (!motherDefs.Contains(g.def) || !fatherDefs.Contains(g.def)) continue;
            if (!Rand.Chance(XenogenePromoteChance)) continue;
            baby.genes.RemoveGene(g);
            if (!baby.genes.HasActiveGene(g.def))
                baby.genes.AddGene(g.def, xenogene: false);
        }
    }

    static HashSet<GeneDef> CollectAllGeneDefs(Pawn pawn)
    {
        var set = new HashSet<GeneDef>();
        if (pawn?.genes == null) return set;
        List<Gene> all = pawn.genes.GenesListForReading;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i]?.def != null) set.Add(all[i].def);
        }
        return set;
    }
}

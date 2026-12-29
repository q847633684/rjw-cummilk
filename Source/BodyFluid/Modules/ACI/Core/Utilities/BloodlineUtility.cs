using BodyFluid.ACI.Core.Constants;
using BodyFluid.ACI.Systems.Genetics;
using RimWorld;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace BodyFluid.ACI.Core.Utilities;

[StaticConstructorOnStartup]
public static class BloodlineUtility
{
    private static readonly HashSet<GeneDef> InbredDefs;

    private static readonly HashSet<GeneDef> StrongBloodDefs;

    private static readonly HashSet<GeneDef> GenerationalDefs;

    private static readonly GeneDef? VanillaInbredDef;

    private const int ReasonableComplexityLimit = 15;

    private const int HighMetabolicLoadThreshold = -8;

    static BloodlineUtility()
    {
        InbredDefs = InitializeDefSet(new string[]
        {
        "ACI_Inbred",
        "ACI_Inbred_Gen2",
        "ACI_Inbred_Gen3",
        "Inbred"
        });

        StrongBloodDefs = InitializeDefSet(new string[]
        {
        "ACI_Strong_Blood",
        "ACI_Strong_Blood_Gen2",
        "ACI_Strong_Blood_Gen3"
        });

        GenerationalDefs = InitializeDefSet(new string[]
        {
        "ACI_Inbred_Gen2",
        "ACI_Inbred_Gen3",
        "ACI_Strong_Blood_Gen2",
        "ACI_Strong_Blood_Gen3"
        });

        VanillaInbredDef = DefDatabase<GeneDef>.GetNamedSilentFail("Inbred");
    }

    private static HashSet<GeneDef> InitializeDefSet(IEnumerable<string> names)
    {
        HashSet<GeneDef> hashSet = new HashSet<GeneDef>();
        foreach (GeneDef item in from def in names.Select(DefDatabase<GeneDef>.GetNamedSilentFail)
                                 where def != null
                                 select def)
        {
            hashSet.Add(item);
        }
        return hashSet;
    }

    public static bool IsInbredGene(GeneDef geneDef)
    {
        if (geneDef != null)
        {
            return InbredDefs.Contains(geneDef);
        }
        return false;
    }

    public static bool IsStrongBloodGene(GeneDef geneDef)
    {
        if (geneDef != null)
        {
            return StrongBloodDefs.Contains(geneDef);
        }
        return false;
    }

    public static bool IsGenerationalGene(GeneDef geneDef)
    {
        if (geneDef != null)
        {
            return GenerationalDefs.Contains(geneDef);
        }
        return false;
    }

    public static bool IsVanillaInbredGene(GeneDef geneDef)
    {
        if (geneDef != null)
        {
            return geneDef == VanillaInbredDef;
        }
        return false;
    }

    public static bool IsBloodlineGeneDef(GeneDef geneDef)
    {
        if (geneDef == null)
        {
            return false;
        }
        List<string> exclusionTags = geneDef.exclusionTags;
        if (exclusionTags != null && exclusionTags.Contains("ACI_Bloodline_Gene"))
        {
            return true;
        }
        if (!IsInbredGene(geneDef))
        {
            return IsStrongBloodGene(geneDef);
        }
        return true;
    }

    public static GeneDef? GetInbredGeneDef()
    {
        return DefDatabase<GeneDef>.GetNamedSilentFail("ACI_Inbred");
    }

    public static GeneDef? GetStrongBloodGeneDef()
    {
        return DefDatabase<GeneDef>.GetNamedSilentFail("ACI_Strong_Blood");
    }

    public static GeneDef? GetVanillaInbredGeneDef()
    {
        return VanillaInbredDef;
    }

    public static bool HasInbredGene(Pawn pawn)
    {
        if (pawn?.genes == null)
        {
            return false;
        }
        foreach (GeneDef inbredDef in InbredDefs)
        {
            if (pawn.genes.HasActiveGene(inbredDef))
            {
                return true;
            }
        }
        return false;
    }

    public static bool HasStrongBloodGene(Pawn pawn)
    {
        if (pawn?.genes == null)
        {
            return false;
        }
        foreach (GeneDef strongBloodDef in StrongBloodDefs)
        {
            if (pawn.genes.HasActiveGene(strongBloodDef))
            {
                return true;
            }
        }
        return false;
    }

    public static bool HasAnyBloodlineGene(Pawn pawn)
    {
        if (!HasInbredGene(pawn))
        {
            return HasStrongBloodGene(pawn);
        }
        return true;
    }

    public static bool TryAddBloodlineGene(Pawn pawn, string geneDefName)
    {
        if (string.IsNullOrEmpty(geneDefName) || !PawnHelper.IsValidForGenetics(pawn))
        {
            return false;
        }
        GeneDef named = DefDatabase<GeneDef>.GetNamed(geneDefName, errorOnFail: false);
        if (named == null)
        {
            return false;
        }
        if (pawn.genes.HasActiveGene(named))
        {
            return true;
        }
        if (!CanSafelyAddBloodlineGene(pawn, named))
        {
            return false;
        }
        ForceRemoveAllBloodlineGenes(pawn, andDeregister: false);
        pawn.genes.AddGene(named, xenogene: false);
        Find.World?.GetComponent<BloodlineGeneWorldData>()?.RegisterPawn(pawn);
        return true;
    }

    public static void ForceRemoveAllBloodlineGenes(Pawn pawn, bool andDeregister = true)
    {
        if (!PawnHelper.IsValidForGenetics(pawn))
        {
            return;
        }
        List<Gene> genesListForReading = pawn.genes.GenesListForReading;
        for (int num = genesListForReading.Count - 1; num >= 0; num--)
        {
            Gene gene = genesListForReading[num];
            if (gene?.def != null && IsBloodlineGeneDef(gene.def))
            {
                pawn.genes.RemoveGene(gene);
            }
        }
        if (andDeregister && !HasAnyBloodlineGene(pawn))
        {
            Find.World?.GetComponent<BloodlineGeneWorldData>()?.DeregisterPawn(pawn);
        }
    }

    public static void RefreshGenesForAllPawns(bool inbredEnabled, bool strongBloodEnabled, GeneInheritanceMode inheritanceMode)
    {
        if (Current.Game?.World == null)
        {
            return;
        }
        BloodlineGeneWorldData component = Find.World.GetComponent<BloodlineGeneWorldData>();
        if (component == null)
        {
            return;
        }
        HashSet<Pawn> hashSet = new HashSet<Pawn>();
        foreach (Pawn pawnsWithBloodlineGene in component.GetPawnsWithBloodlineGenes())
        {
            hashSet.Add(pawnsWithBloodlineGene);
        }
        foreach (Pawn allMapsCaravansAndTravellingTransporters_Alive_Colonist in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists)
        {
            if (PawnHelper.IsValidForGenetics(allMapsCaravansAndTravellingTransporters_Alive_Colonist))
            {
                hashSet.Add(allMapsCaravansAndTravellingTransporters_Alive_Colonist);
            }
        }
        foreach (Pawn item in hashSet)
        {
            RefreshGenesForPawn(item, inbredEnabled, strongBloodEnabled, inheritanceMode);
        }
    }

    public static void RefreshGenesForPawn(Pawn pawn, bool inbredEnabled, bool strongBloodEnabled, GeneInheritanceMode inheritanceMode)
    {
        if (!PawnHelper.IsValidForGenetics(pawn))
        {
            return;
        }
        List<Gene> list = new List<Gene>();
        foreach (Gene item in pawn.genes.GenesListForReading)
        {
            GeneDef def = item.def;
            if (def != null)
            {
                bool flag = false;
                if (!inbredEnabled && IsInbredGene(def))
                {
                    flag = true;
                }
                else if (!strongBloodEnabled && IsStrongBloodGene(def))
                {
                    flag = true;
                }
                else if (inheritanceMode != GeneInheritanceMode.Generational && IsGenerationalGene(def))
                {
                    flag = true;
                }
                if (flag)
                {
                    list.Add(item);
                }
            }
        }
        if (list.Any())
        {
            foreach (Gene item2 in list)
            {
                pawn.genes.RemoveGene(item2);
            }
        }
        if (!HasAnyBloodlineGene(pawn))
        {
            Find.World.GetComponent<BloodlineGeneWorldData>()?.DeregisterPawn(pawn);
        }
    }

    public static bool ShouldGeneBeVisible(GeneDef geneDef, bool inbredEnabled, bool strongBloodEnabled, GeneInheritanceMode inheritanceMode)
    {
        if (geneDef == null || IsVanillaInbredGene(geneDef))
        {
            return false;
        }
        if (IsInbredGene(geneDef) && (!inbredEnabled || (IsGenerationalGene(geneDef) && inheritanceMode != GeneInheritanceMode.Generational)))
        {
            return false;
        }
        if (IsStrongBloodGene(geneDef) && (!strongBloodEnabled || (IsGenerationalGene(geneDef) && inheritanceMode != GeneInheritanceMode.Generational)))
        {
            return false;
        }
        return true;
    }

    private static BloodlineTracker? GetTracker()
    {
        return Find.World?.GetComponent<BloodlineTracker>();
    }

    public static int GetBloodlineGeneration(Pawn pawn)
    {
        return GetTracker()?.GetGeneration(pawn) ?? 0;
    }

    /// <summary>孩子出生时的血统世代。父母缺失或非血亲为 0。</summary>
    public static int CalculateBabyGeneration(Pawn mother, Pawn father)
    {
        if (mother == null || father == null) return 0;
        bool related = FamilyUtility.AreRelatedByBlood(mother, father);
        return BloodlineGenerationMath.NextGeneration(
            related,
            GetBloodlineGeneration(mother),
            GetBloodlineGeneration(father));
    }

    public static void SetBloodlineGeneration(Pawn pawn, int generation)
    {
        if (PawnHelper.IsValidForGenetics(pawn))
        {
            GetTracker()?.SetGeneration(pawn.thingIDNumber, generation);
        }
    }

    public static void InvalidateGeneration(Pawn pawn)
    {
        if (PawnHelper.IsValidForGenetics(pawn))
        {
            GetTracker()?.InvalidateGeneration(pawn.thingIDNumber);
        }
    }

    public static void RemovePawnFromTracking(Pawn pawn)
    {
        if (pawn != null)
        {
            GetTracker()?.RemovePawn(pawn.thingIDNumber);
        }
    }

    public static void RecalculateAllGenerations()
    {
        GetTracker()?.RecalculateAllGenerations();
    }

    public static (int generationCount, int tickCount) GetCacheStats()
    {
        return GetTracker()?.GetCacheStats() ?? (0, 0);
    }

    public static bool CanSafelyAddBloodlineGene(Pawn pawn, GeneDef geneDef)
    {
        if (!PawnHelper.IsValidForGenetics(pawn) || geneDef == null)
        {
            return false;
        }
        if (WouldExceedComplexityLimit(pawn, geneDef))
        {
            return false;
        }
        if (WouldCauseHighMetabolicLoad(pawn, geneDef))
        {
            LogUtility.Warning("High metabolic load warning for " + PawnHelper.GetSafeName(pawn) + " with gene " + geneDef.defName);
        }
        if (HasCriticalGeneConflicts(pawn, geneDef))
        {
            LogUtility.Warning("Potential gene conflict for " + PawnHelper.GetSafeName(pawn) + " with gene " + geneDef.defName);
            return false;
        }
        return true;
    }

    private static bool WouldExceedComplexityLimit(Pawn pawn, GeneDef geneDef)
    {
        return pawn.genes.GenesListForReading.Sum((Gene g) => g.def.biostatCpx) + geneDef.biostatCpx > 15;
    }

    private static bool WouldCauseHighMetabolicLoad(Pawn pawn, GeneDef newGene)
    {
        List<Gene> list = pawn.genes?.GenesListForReading;
        if (list == null)
        {
            return false;
        }
        return list.Sum((Gene g) => (g?.def?.biostatMet).GetValueOrDefault()) + newGene.biostatMet < -8;
    }

    private static bool HasCriticalGeneConflicts(Pawn pawn, GeneDef newGene)
    {
        List<Gene> list = pawn.genes?.GenesListForReading;
        if (list == null || newGene.exclusionTags == null)
        {
            return false;
        }
        foreach (Gene existingGene in list)
        {
            if (existingGene?.def?.exclusionTags != null && newGene.exclusionTags.Any((string tag) => existingGene.def.exclusionTags.Contains(tag)) && !IsBloodlineGeneDef(existingGene.def))
            {
                return true;
            }
        }
        return false;
    }
}

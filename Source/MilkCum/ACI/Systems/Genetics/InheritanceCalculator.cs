using MilkCum.ACI.Core.Constants;
using MilkCum.ACI.Core.Mod;
using MilkCum.ACI.Core.Utilities;
using MilkCum.ACI.Systems.Ideology;
using System;
using UnityEngine;
using Verse;

namespace MilkCum.ACI.Systems.Genetics;

public class InheritanceCalculator
{
    /// <summary>
    /// Determines which gene, if any, should be assigned to the baby based on the parents' genetics and the inheritance mode
    /// </summary>
    public GeneDef? GetBloodlineGeneToAssign(Pawn mother, Pawn father, bool inbredEnabled, bool strongBloodEnabled, GeneInheritanceMode inheritanceMode, PreceptHandler? preceptHandler = null)
    {
        if (!PawnHelper.AreBothValidForGenetics(mother, father) || !FamilyUtility.AreRelatedByBlood(mother, father) || (!inbredEnabled && !strongBloodEnabled))
        {
            return null;
        }
        float inbredChance = CalculateFixedInbredChance(inbredEnabled);
        float strongBloodChance = CalculateFixedStrongBloodChance(strongBloodEnabled);
        GeneDef inbredGeneDef = null;
        GeneDef strongBloodGeneDef = null;
        switch (inheritanceMode)
        {
            case GeneInheritanceMode.Fixed:
                {
                    inbredGeneDef = GetBasicInbredGene(inbredEnabled);
                    strongBloodGeneDef = GetBasicStrongBloodGene(strongBloodEnabled);
                    break;
                }
            case GeneInheritanceMode.Generational:
                {
                    int generation = CalculateBabyGeneration(mother, father);
                    inbredChance = CalculateGenerationalInbredChance(generation, inbredEnabled, inbredChance);
                    strongBloodChance = CalculateGenerationalStrongBloodChance(generation, strongBloodEnabled, strongBloodChance);
                    inbredGeneDef = GetInbredGeneByGeneration(generation, inbredEnabled);
                    strongBloodGeneDef = GetStrongBloodGeneByGeneration(generation, strongBloodEnabled);
                    break;
                }
        }

        // TODO: If pawn is already tier 2 or 3, keep the gene?
        return PerformGeneRoll(inbredChance, strongBloodChance, inbredGeneDef, strongBloodGeneDef, inbredEnabled, strongBloodEnabled);
    }

    /// <summary>
    /// Calculates what generation of inbreeding there is for the baby
    /// </summary>
    private int CalculateBabyGeneration(Pawn mother, Pawn father)
    {
        if (!FamilyUtility.AreRelatedByBlood(mother, father))
        {
            return 1;
        }
        int bloodlineGeneration = BloodlineUtility.GetBloodlineGeneration(mother);
        int bloodlineGeneration2 = BloodlineUtility.GetBloodlineGeneration(father);
        int num = Math.Max(bloodlineGeneration, bloodlineGeneration2);
        return Math.Max(1, Math.Min(num + 1, 3));
    }

    /// <summary>
    /// Adds the generational chance to the base chance for inbred gene inheritance.
    /// </summary>
    private float CalculateGenerationalInbredChance(int generation, bool inbredEnabled, float baseChance)
    {
        if (!inbredEnabled || generation <= 0)
        {
            return baseChance; // Fallback to base setting if disabled or Gen <= 0
        }

        int num = Math.Min(Math.Min(generation, 3) - 1, GameConstants.Bloodline.InbredGenerationChances.Length - 1);
        float generationChance = GameConstants.Bloodline.InbredGenerationChances[num];

        // Add the generational chance to baseChance and cap at 1.0 (100%)
        return Mathf.Clamp01(baseChance + generationChance);
    }

    /// <summary>
    /// Adds the generational chance to the base chance for strongblood gene inheritance.
    /// </summary>
    private float CalculateGenerationalStrongBloodChance(int generation, bool strongBloodEnabled, float baseChance)
    {
        if (!strongBloodEnabled || generation <= 0)
        {
            return baseChance; // Fallback to base setting if disabled or Gen <= 0
        }

        int num = Math.Min(Math.Min(generation, 3) - 1, GameConstants.Bloodline.StrongBloodGenerationChances.Length - 1);
        float generationChance = GameConstants.Bloodline.StrongBloodGenerationChances[num];

        // Add the generational chance to baseChance and cap at 1.0 (100%)
        return Mathf.Clamp01(baseChance + generationChance);
    }

    private GeneDef? GetBasicInbredGene(bool inbredEnabled)
    {
        if (!inbredEnabled)
        {
            return null;
        }
        return DefUtility.GetGeneDef("ACI_Inbred");
    }

    private GeneDef? GetBasicStrongBloodGene(bool strongBloodEnabled)
    {
        if (!strongBloodEnabled)
        {
            return null;
        }
        return DefUtility.GetGeneDef("ACI_Strong_Blood");
    }

    private GeneDef? GetInbredGeneByGeneration(int generation, bool inbredEnabled)
    {
        if (!inbredEnabled)
        {
            return null;
        }
        string text = Math.Min(generation, 3) switch
        {
            1 => "ACI_Inbred",
            2 => "ACI_Inbred_Gen2",
            3 => "ACI_Inbred_Gen3",
            _ => "ACI_Inbred",
        };
        if (text == null)
        {
            return null;
        }
        return DefUtility.GetGeneDef(text);
    }

    private GeneDef? GetStrongBloodGeneByGeneration(int generation, bool strongBloodEnabled)
    {
        if (!strongBloodEnabled)
        {
            return null;
        }
        string text = Math.Min(generation, 3) switch
        {
            1 => "ACI_Strong_Blood",
            2 => "ACI_Strong_Blood_Gen2",
            3 => "ACI_Strong_Blood_Gen3",
            _ => "ACI_Strong_Blood",
        };
        if (text == null)
        {
            return null;
        }
        return DefUtility.GetGeneDef(text);
    }

    private GeneDef? PerformGeneRoll(float inbredChance, float strongBloodChance, GeneDef? inbredGeneDef, GeneDef? strongBloodGeneDef, bool inbredEnabled, bool strongBloodEnabled)
    {
        float num = ((strongBloodEnabled && strongBloodGeneDef != null) ? strongBloodChance : 0f);
        float num2 = ((inbredEnabled && inbredGeneDef != null) ? inbredChance : 0f);
        float value = Rand.Value;
        float value2 = Rand.Value;
        bool flag = value < num && strongBloodGeneDef != null;
        bool flag2 = value2 < num2 && inbredGeneDef != null;
        if (flag && flag2)
        {
            if (!(value < value2))
            {
                return inbredGeneDef;
            }
            return strongBloodGeneDef;
        }
        if (flag)
        {
            return strongBloodGeneDef;
        }
        if (flag2)
        {
            return inbredGeneDef;
        }
        return null;
    }

    private float CalculateFixedInbredChance(bool inbredEnabled)
    {
        if (!inbredEnabled)
        {
            return 0f;
        }
        return ACIMod.Settings.inbredChance;
    }

    private float CalculateFixedStrongBloodChance(bool strongBloodEnabled)
    {
        if (!strongBloodEnabled)
        {
            return 0f;
        }
        return ACIMod.Settings.strongBloodChance;
    }
}

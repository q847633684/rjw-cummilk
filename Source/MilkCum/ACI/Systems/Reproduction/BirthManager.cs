using System;
using MilkCum.ACI.Core.Constants;
using MilkCum.ACI.Core.Utilities;
using RimWorld;
using Verse;

namespace MilkCum.ACI.Systems.Reproduction;

public class BirthManager
{
    public void RegisterNewBaby(Pawn baby)
    {
        if (PawnHelper.IsValidBaby(baby) && PawnHelper.IsValidForGenetics(baby))
        {
            (Current.Game?.GetComponent<BirthProcessorComponent>())?.ScheduleBabyProcessing(baby.thingIDNumber);
        }
    }

    public void ProcessBabyGenes(Pawn baby, Pawn? mother, Pawn? father, bool shouldShowNotifications, bool shouldApplyMoodEffects)
    {
        if (!PawnHelper.IsValidBaby(baby) || !PawnHelper.IsValidForGenetics(baby))
        {
            return;
        }
        if (mother == null || father == null)
        {
            (mother, father) = FindBabyParents(baby);
        }
        if (mother == null || father == null || !PawnHelper.AreBothAlive(mother, father) || !PawnHelper.AreBothValidForGenetics(mother, father))
        {
            return;
        }
        try
        {
            int generation = CalculateBabyGeneration(mother, father);
            BloodlineUtility.SetBloodlineGeneration(baby, generation);
            MilkCum.Compat.SiblingGenesCompat.TryPurifyAndPromoteGenes(baby, mother, father);
            MilkCum.Compat.SiblingGenesCompat.TrySpawnSiblingTwin(baby, mother, father);
            if (baby.genes?.GenesListForReading.FirstOrDefault((Gene g) => g != null && BloodlineUtility.IsBloodlineGeneDef(g.def)) != null)
            {
                BirthEventService.HandleSpecialBirth(baby, mother, father, shouldShowNotifications, shouldApplyMoodEffects);
            }
        }
        catch (Exception ex)
        {
            LogUtility.LogException("Error in ProcessBabyGenes for baby " + baby.LabelShort, ex);
        }
    }

    private (Pawn? mother, Pawn? father) FindBabyParents(Pawn baby)
    {
        if (!PawnHelper.IsValidForRelationships(baby))
        {
            return (mother: null, father: null);
        }
        Pawn pawn = baby.GetMother();
        Pawn pawn2 = baby.GetFather();
        if (pawn != null && pawn2 != null)
        {
            return (mother: pawn, father: pawn2);
        }
        if (baby.relations?.DirectRelations != null)
        {
            foreach (DirectPawnRelation directRelation in baby.relations.DirectRelations)
            {
                if (directRelation.def == RelationshipDefOf.Parent && directRelation.otherPawn != null)
                {
                    if (PawnHelper.GetSafeGender(directRelation.otherPawn) == Gender.Female && pawn == null)
                    {
                        pawn = directRelation.otherPawn;
                    }
                    else if (PawnHelper.GetSafeGender(directRelation.otherPawn) == Gender.Male && pawn2 == null)
                    {
                        pawn2 = directRelation.otherPawn;
                    }
                }
            }
        }
        return (mother: pawn, father: pawn2);
    }

    private int CalculateBabyGeneration(Pawn mother, Pawn father)
    {
        if (!FamilyUtility.AreRelatedByBlood(mother, father))
        {
            return 0;
        }
        int bloodlineGeneration = BloodlineUtility.GetBloodlineGeneration(mother);
        int bloodlineGeneration2 = BloodlineUtility.GetBloodlineGeneration(father);
        return Math.Max(bloodlineGeneration, bloodlineGeneration2) + 1;
    }
}

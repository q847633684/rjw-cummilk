using System;
using System.Collections.Generic;
using Cumpilation.Common;
using HarmonyLib;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace Cumpilation.Bukkake.Visuals;

internal static class Patch_TransferFluids_GangbangBukkake
{
    static readonly HashSet<string> HeadOrFacePartDefs = new(StringComparer.Ordinal)
    {
        "Head", "Jaw", "Neck"
    };

    static readonly HashSet<string> UpperBodyPartDefs = new(StringComparer.Ordinal)
    {
        "Chest", "Torso", "Arm", "BodyFluid_LeftBreast", "BodyFluid_RightBreast"
    };

    internal static void HandleTransferFluids(SexProps props)
    {
        if (!global::Cumpilation.Settings.EnableBukkake) return;
        if (props == null || props.usedCondom || props.pawn == null || props.partner == null) return;

        bool validDirection = (!props.isReceiver && !props.isRevese) || (props.isReceiver && props.isRevese);
        if (!validDirection) return;

        Pawn giver = props.pawn;
        Pawn receiver = props.partner;
        if (!BukkakeUtility.CanBeCovered(receiver)) return;
        if (!IsGangbangOrRitual(giver, receiver)) return;

        if (FluidUtility.IsSexWithFluidFlyingAround(props))
        {
            RefreshControllersAndGraphics(receiver);
            return;
        }

        xxx.rjwSextype sexType = props.sexType;
        if (sexType == xxx.rjwSextype.None
            || sexType == xxx.rjwSextype.Fingering
            || sexType == xxx.rjwSextype.Fisting
            || sexType == xxx.rjwSextype.Rimming)
        {
            return;
        }

        List<ISexPartHediff> giverGenitals = FluidUtility.GetGenitalsWithFluids(giver, true);
        if (giverGenitals == null || giverGenitals.Count == 0) return;

        List<BodyPartRecord> available = null;
        bool appliedAny = false;
        for (int i = 0; i < giverGenitals.Count; i++)
        {
            ISexPartHediff shootingGenital = giverGenitals[i];
            var sexPartComp = shootingGenital?.GetPartComp();
            if (sexPartComp?.Fluid == null) continue;

            HediffDef splashDef = BukkakeUtility.LookupCoverageHediff(sexPartComp.Fluid);
            var spawnProps = splashDef?.CompProps<HediffCompProperties_BukkakeSpawnedByFluid>();
            if (spawnProps == null || spawnProps.fluidRequiredForSeverityOne <= 0f) continue;

            float totalSeverity = sexPartComp.FluidAmount / spawnProps.fluidRequiredForSeverityOne / Math.Max(0.25f, receiver.BodySize);
            if (totalSeverity <= 0.1f) continue;

            if (available == null)
            {
                available = new List<BodyPartRecord>();
                foreach (BodyPartRecord bpr in BukkakeUtility.GetAvailableBodyParts(receiver))
                {
                    if (bpr != null) available.Add(bpr);
                }
                if (available.Count == 0) return;
            }

            int droplets = Mathf.Clamp(Mathf.RoundToInt(totalSeverity * 3f) + 1, 2, 8);
            float perSplash = totalSeverity / droplets;
            bool oralFocus = sexType == xxx.rjwSextype.Fellatio
                             || sexType == xxx.rjwSextype.Oral
                             || sexType == xxx.rjwSextype.Sixtynine
                             || sexType == xxx.rjwSextype.Cunnilingus;

            for (int d = 0; d < droplets; d++)
            {
                BodyPartRecord target = PickGangbangTargetPart(available, oralFocus, d, droplets);
                if (target != null)
                    BukkakeUtility.CumOn(receiver, splashDef, target, perSplash, giver);
            }

            BukkakeUtility.AddAndCalculateControllers(splashDef, receiver);
            appliedAny = true;
        }

        if (!appliedAny) return;

        RefreshControllersAndGraphics(receiver);
    }

    static void RefreshControllersAndGraphics(Pawn receiver)
    {
        List<Hediff> hediffs = receiver?.health?.hediffSet?.hediffs;
        if (hediffs != null)
        {
            for (int i = 0; i < hediffs.Count; i++)
            {
                if (hediffs[i] is Hediff_CoverageController ctrl)
                    ctrl.CalculateSeverity();
            }
        }

        receiver?.Drawer?.renderer?.SetAllGraphicsDirty();
        if (receiver != null)
            GlobalTextureAtlasManager.TryMarkPawnFrameSetDirty(receiver);
    }

    static bool IsGangbangOrRitual(Pawn giver, Pawn receiver)
    {
        if (IsGangbangLordOrDuty(giver) || IsGangbangLordOrDuty(receiver))
            return true;

        string giverJob = giver.CurJobDef?.defName;
        if (giverJob == "Gangbang" || giverJob == "RapeVictim" || giverJob == "FuckVictim"
            || giverJob == "PW_GangbangClient" || giverJob == "Bestiality"
            || giverJob == "BestialityForFemale" || giverJob == "BestialityForMale")
            return true;

        string rcvJob = receiver.CurJobDef?.defName;
        if (rcvJob == "GettinGangbang" || rcvJob == "GettinRaped" || rcvJob == "PW_GangbangReceiver")
            return true;

        if (receiver.jobs?.curDriver is JobDriver_SexBaseReciever rcvDriver
            && rcvDriver.parteners != null && rcvDriver.parteners.Count >= 2)
        {
            return true;
        }

        return false;
    }

    static bool IsGangbangLordOrDuty(Pawn pawn)
    {
        if (pawn == null) return false;
        string lordJob = pawn.GetLord()?.LordJob?.GetType().Name;
        if (lordJob == "LordJob_Ritual_Gangbang" || lordJob == "LordJob_Ritual_GangbangByAnimal")
            return true;

        string duty = pawn.mindState?.duty?.def?.defName;
        return duty == "Gangbang_Rape" || duty == "Gangbang_Consensual"
               || duty == "GangbangByAnimal" || duty == "GangbangByAnimal_Consensual";
    }

    static BodyPartRecord PickGangbangTargetPart(List<BodyPartRecord> available, bool oralFocus, int index, int total)
    {
        bool wantHead = oralFocus ? index < Math.Max(1, (total * 3) / 4) : index < Math.Max(1, total / 3);
        List<BodyPartRecord> headPool = null;
        List<BodyPartRecord> upperPool = null;
        for (int i = 0; i < available.Count; i++)
        {
            string defName = available[i].def?.defName;
            if (defName == null) continue;
            if (HeadOrFacePartDefs.Contains(defName))
            {
                headPool ??= new List<BodyPartRecord>(4);
                headPool.Add(available[i]);
            }
            else if (UpperBodyPartDefs.Contains(defName))
            {
                upperPool ??= new List<BodyPartRecord>(4);
                upperPool.Add(available[i]);
            }
        }

        if (wantHead && headPool != null && headPool.Count > 0)
            return headPool.RandomElement();
        if (upperPool != null && upperPool.Count > 0 && Rand.Chance(0.65f))
            return upperPool.RandomElement();
        return available.RandomElement();
    }
}
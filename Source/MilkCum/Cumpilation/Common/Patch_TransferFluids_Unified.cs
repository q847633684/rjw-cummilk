using System;
using System.Linq;
using Cumpilation.Bukkake;
using Cumpilation.Bukkake.Visuals;
using Cumpilation.Cumflation;
using Cumpilation.Reactions;
using HarmonyLib;
using rjw;
using Verse;

namespace Cumpilation.Common;

/// <summary>
/// Unified dispatcher replacing 5 separate Harmony Postfixes on SexUtility.TransferFluids.
/// Runs Bukkake, Gangbang Bukkake, Cumflation, Stuffing, and fluid-consumption records/thoughts in deterministic order.
/// </summary>
[HarmonyPatch(typeof(SexUtility), nameof(SexUtility.TransferFluids))]
public static class Patch_TransferFluids_Unified
{
    public static void Postfix(SexProps props)
    {
        if (props == null) return;
        bool validDirection = (!props.isReceiver && !props.isRevese) || (props.isReceiver && props.isRevese);

        RunStep("Bukkake", () =>
        {
            if (Settings.EnableBukkake && validDirection)
                BukkakeUtility.CalculateAndApplyCum(props.pawn, props.partner, props);
        });

        RunStep("GangbangBukkake", () => Patch_TransferFluids_GangbangBukkake.HandleTransferFluids(props));

        RunStep("Cumflation", () =>
        {
            if (Settings.EnableCumflation && validDirection)
                CumflationUtility.CumflatePawn(props.pawn, props.partner, props);
        });

        RunStep("Stuffing", () =>
        {
            if (Settings.EnableStuffing && validDirection)
                StuffingUtility.StuffPawn(props.pawn, props.partner, props);
        });

        RunStep("RecordsAndThoughts", () => UpdateRecordAndGiveThoughts(props, validDirection));

        RunStep("SexXRayEjaculation", () =>
        {
            if (!validDirection || props.pawn == null) return;
            float totalMl = 0f;
            float mult = MilkCum.Milk.SiblingBond.SiblingPhysiologyHelper.SexFluidAmountMultiplier(props.pawn, props.partner)
                * MilkCum.Compat.AciLactationCompat.GetSemenOutputMultiplier(props.pawn);
            foreach (var g in FluidUtility.GetGenitalsWithFluids(props.pawn))
            {
                var comp = g?.GetPartComp();
                if (comp != null && comp.FluidAmount > 0f)
                    totalMl += comp.FluidAmount * mult;
            }
            if (totalMl > 0.01f)
                MilkCum.UI.SexXRayStateTracker.RecordEjaculation(props.pawn, props.partner, props.sexType, totalMl, props.usedCondom);
        });
    }

    static void RunStep(string module, Action step)
    {
        try
        {
            step();
        }
        catch (Exception ex)
        {
            Log.Error($"[MilkCum/Cumpilation] TransferFluids step '{module}' failed: {ex}");
        }
    }

    static void UpdateRecordAndGiveThoughts(SexProps props, bool validDirection)
    {
        if (props.pawn == null || props.partner == null || props.partner.IsAnimal() || props.partner.IsColonyMech)
            return;
        if (props.usedCondom || !validDirection)
            return;
        if (!StuffingUtility.IsSexTypeThatCanCumstuff(props))
            return;

        Pawn pawn = props.pawn;
        Pawn partner = props.partner;

        var parts = FluidUtility.GetGenitalsWithFluids(pawn)
            .Where(p => p.Def.genitalTags.Contains(GenitalTag.CanPenetrate));

        foreach (var part in parts)
        {
            var partComp = part.GetPartComp();
            var recordMapping = ReactionUtility.LookupFluid(partComp.Fluid);
            if (recordMapping == null) continue;
            partner.records.Increment(recordMapping.numConsumedRecord);
            partner.records.AddTo(recordMapping.amountConsumedRecord, partComp.FluidAmount);
            ModLog.Debug($"Bumping {partner}s records for {partComp.Fluid} by {partComp.FluidAmount}. New:#{partner.records.GetValue(recordMapping.numConsumedRecord)} dinings ({partner.records.GetValue(recordMapping.amountConsumedRecord)} ml total)");

            if (Settings.EnableProgressingConsumptionThoughts)
                ReactionUtility.TryGiveThought(recordMapping, partner);
        }
    }
}
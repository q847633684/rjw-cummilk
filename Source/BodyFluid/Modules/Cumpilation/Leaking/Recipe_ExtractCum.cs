using System.Collections.Generic;
using System.Linq;
using Cumpilation.Cumflation;
using Cumpilation.Gathering;
using BodyFluid.Compat;
using BodyFluid.RJW;
using RimWorld;
using rjw;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace Cumpilation.Leaking;

public class Recipe_ExtractCum : Recipe_Surgery
{
    public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
    {
        if (thing is Pawn pawn)
        {
            Hediff cf = CumflationUtility.TryGetCumflationHediff(pawn);
            if (cf == null || cf.Severity <= 0f)
                return false;
            // 封精：仅当全部锁具可由 Holokey 管理时仍显示账单（术者须持钥）
            if (RjwBondageHelper.WearingVaginaChastity(pawn)
                && !RjwBondageHelper.AllGenitalSealsHolokeyManaged(pawn))
                return false;
        }
        return base.AvailableOnNow(thing, part);
    }

    public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
    {
        if (pawn == null || billDoer == null) return;

        var gateSession = new BodyFluid.Lactation.AccessExecutionSession();
        if (!BodyFluid.Lactation.AccessExecutor.TryBeginPortSession(billDoer, pawn, BodyFluid.Data.UnifiedBodyPort.Vagina, gateSession, keepOpenAfter: true))
        {
            Messages.Message("BodyFluid.FailGenitalChastityLocked".Translate(), pawn, MessageTypeDefOf.RejectInput, false);
            return;
        }

        try
        {
            Hediff cumflationHediff = CumflationUtility.TryGetCumflationHediff(pawn);
            if (cumflationHediff == null || cumflationHediff.Severity <= 0f)
                return;

            List<FluidSource> sources = cumflationHediff.TryGetComp<HediffComp_SourceStorage>()?.sources;
            if (!sources.NullOrEmpty())
            {
                float amountTotal = 0f;
                foreach (FluidSource source in sources)
                    amountTotal += source.amount;
                if (amountTotal <= 0f)
                    SpawnCum(pawn, billDoer, DefOfs.Cum, cumflationHediff.Severity);
                else
                {
                    foreach (FluidSource source in sources)
                        SpawnCum(pawn, billDoer, source.fluid, cumflationHediff.Severity * (source.amount / amountTotal));
                }
            }
            else
            {
                SpawnCum(pawn, billDoer, DefOfs.Cum, cumflationHediff.Severity);
            }
            CumflationUtility.DrainCumflation(pawn, cumflationHediff, cumflationHediff.Severity);
        }
        finally
        {
            BodyFluid.Lactation.AccessExecutor.Restore(gateSession);
        }
    }

    private void SpawnCum(Pawn pawn, Pawn billDoer, SexFluidDef fluid, float severity)
    {
        float fluidAmount = CumflationUtility.FluidAmountRequiredToCumflatePawn(pawn, fluid) * severity * Settings.DeflateMult;
        if (!GatheringUtility.TryGetItemStep(fluid, out float fluidPerItem, out ThingDef itemDef)) return;
        int count = (int)(fluidAmount / fluidPerItem);
        if (count <= 0) return;
        CumpilationIntegration.CumProducerForNextSpawn = pawn;
        try
        {
            GatheringUtility.TrySpawnFluidItems(itemDef, count, billDoer.PositionHeld, billDoer.MapHeld, ThingPlaceMode.Near);
        }
        finally
        {
            CumpilationIntegration.CumProducerForNextSpawn = null;
        }
    }
}

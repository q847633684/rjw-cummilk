using rjw;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Cumpilation.Common;

public class HediffCompProperties_FluidAmountChange : HediffCompProperties_PartTargetting
{
    public float multiplier = 1.0f;

    public HediffCompProperties_FluidAmountChange() => this.compClass = typeof(HediffComp_FluidAmountChange);
}

public sealed class FluidAmountRecord : IExposable
{
    public Hediff part;
    public float originalMultiplier = 1f;

    public void ExposeData()
    {
        Scribe_References.Look(ref part, "part");
        Scribe_Values.Look(ref originalMultiplier, "originalMultiplier", 1f);
    }
}

public class HediffComp_FluidAmountChange : HediffComp
{

    public HediffCompProperties_FluidAmountChange Props => (HediffCompProperties_FluidAmountChange)this.props;

    internal List<FluidAmountRecord> amountRecords = new List<FluidAmountRecord>();

    public override void CompPostPostAdd(DamageInfo? dinfo)
    {
        base.CompPostPostAdd(dinfo);

        Pawn pawn = this.parent.pawn;

        foreach (Hediff partToChange in Props.GetSexPartHediffs(pawn)) {
            StoreAndChangeFluidAmount(partToChange);
        }

        ModLog.Debug($"Changed {amountRecords.Count} fluids for {this.parent.pawn}: multiplied by {Props.multiplier}");
    }


    protected void StoreAndChangeFluidAmount(Hediff part)
    {
        if (part is not ISexPartHediff sexPart) return;
        var comp = sexPart.GetPartComp();
        if (comp == null) return;
        amountRecords.Add(new FluidAmountRecord { part = part, originalMultiplier = comp.partFluidMultiplier });
        comp.partFluidMultiplier *= Props.multiplier;
    }

    public override void CompPostPostRemoved()
    {
        base.CompPostPostRemoved();
        ModLog.Debug($"Resetting Fluids-Multipliers for {this.parent.pawn} of {amountRecords.Count} SexParts");
        Pawn pawn = parent?.pawn;
        if (pawn?.health?.hediffSet == null) return;
        var hediffs = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < amountRecords.Count; i++)
        {
            FluidAmountRecord record = amountRecords[i];
            if (record?.part is not ISexPartHediff sexPart) continue;
            var partComp = sexPart.GetPartComp();
            if (partComp == null) continue;

            float value = record.originalMultiplier;
            for (int h = 0; h < hediffs.Count; h++)
            {
                var amountComp = hediffs[h].TryGetComp<HediffComp_FluidAmountChange>();
                if (amountComp == null || amountComp == this) continue;
                if (!amountComp.AffectsPart(record.part)) continue;
                value *= amountComp.Props.multiplier;
            }

            partComp.partFluidMultiplier = value;
        }
    }

    internal bool AffectsPart(Hediff part)
    {
        for (int i = 0; i < amountRecords.Count; i++)
        {
            if (amountRecords[i]?.part == part) return true;
        }
        return false;
    }

    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_Collections.Look(ref amountRecords, "amountRecords", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            amountRecords ??= new List<FluidAmountRecord>();
            for (int i = amountRecords.Count - 1; i >= 0; i--)
            {
                FluidAmountRecord r = amountRecords[i];
                if (r?.part != null && r.part.pawn != null && !r.part.pawn.Destroyed)
                    continue;
                amountRecords.RemoveAt(i);
            }
        }
    }


    public bool WasSuccessfullyApplied() => amountRecords.Any();
}
using Cumpilation.Cumflation;
using rjw;
using System.Collections.Generic;
using System.Linq;
using Verse;
using RimWorld;

namespace Cumpilation.Common;

public class HediffCompProperties_FluidChange : HediffCompProperties_PartTargetting
{
    public SexFluidDef fluid;

    public HediffCompProperties_FluidChange() => this.compClass = typeof(HediffComp_FluidChange);
}

public sealed class FluidChangeRecord : IExposable
{
    public Hediff part;
    public SexFluidDef originalFluid;

    public void ExposeData()
    {
        Scribe_References.Look(ref part, "part");
        Scribe_Defs.Look(ref originalFluid, "fluid");
    }
}

public class HediffComp_FluidChange : HediffComp
{

    public HediffCompProperties_FluidChange Props => (HediffCompProperties_FluidChange)this.props;

    List<FluidChangeRecord> changeRecords = new List<FluidChangeRecord>();

    public override void CompPostPostAdd(DamageInfo? dinfo)
    {
        base.CompPostPostAdd(dinfo);

        ModLog.Debug($"Running HediffComp_FluidChange PostPostAdd for {this.parent.pawn}");
        Pawn pawn = this.parent.pawn;

        foreach (Hediff partToChange in Props.GetSexPartHediffs(pawn)){
            StoreAndChangeFluid(partToChange);
        }

        ModLog.Debug($"Changed {changeRecords.Count} fluids for {this.parent.pawn} to {Props.fluid}");
    }


    protected void StoreAndChangeFluid(Hediff part)
    {
        if (part is not ISexPartHediff sexPart) return;
        var comp = sexPart.GetPartComp();
        if (comp == null) return;
        changeRecords.Add(new FluidChangeRecord { part = part, originalFluid = comp.Fluid });
        comp.Fluid = Props.fluid;
    }

    public override void CompPostPostRemoved()
    {
        base.CompPostPostRemoved();
        ModLog.Debug($"Resetting Fluids for {this.parent.pawn} of {changeRecords.Count} SexParts");
        for (int i = 0; i < changeRecords.Count; i++)
        {
            FluidChangeRecord record = changeRecords[i];
            if (record?.part is not ISexPartHediff sexPart) continue;
            if (record.originalFluid == null) continue;
            var comp = sexPart.GetPartComp();
            if (comp == null) continue;
            comp.Fluid = record.originalFluid;
        }
    }

    public override void CompExposeData()
    {
        base.CompExposeData();

        Scribe_Collections.Look(ref changeRecords, "changeRecords", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            changeRecords ??= new List<FluidChangeRecord>();
            for (int i = changeRecords.Count - 1; i >= 0; i--)
            {
                FluidChangeRecord r = changeRecords[i];
                if (r?.part != null && r.part.pawn != null && !r.part.pawn.Destroyed)
                    continue;
                changeRecords.RemoveAt(i);
            }
        }
    }


    public bool WasSuccessfullyApplied() => changeRecords.Any();
}
using Cumpilation.Cumflation;
using rjw;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse;
using RimWorld;

namespace Cumpilation.Common;

public class HediffCompProperties_FluidChange : HediffCompProperties_PartTargetting
{
    public SexFluidDef fluid;

    public HediffCompProperties_FluidChange() => this.compClass = typeof(HediffComp_FluidChange);
}

public class HediffComp_FluidChange : HediffComp
{

    public HediffCompProperties_FluidChange Props => (HediffCompProperties_FluidChange)this.props;

    List<Hediff> storedHediffs = new List<Hediff>();
    List<SexFluidDef> storedDefs = new List<SexFluidDef>();

    public override void CompPostPostAdd(DamageInfo? dinfo)
    {
        base.CompPostPostAdd(dinfo);

        ModLog.Debug($"Running HediffComp_FluidChange PostPostAdd for {this.parent.pawn}");
        Pawn pawn = this.parent.pawn;

        foreach (Hediff partToChange in Props.GetSexPartHediffs(pawn)){
            StoreAndChangeFluid(partToChange);
        }

        ModLog.Debug($"Changed {storedHediffs.Count()} fluids for {this.parent.pawn} to {Props.fluid}");
    }


    protected void StoreAndChangeFluid(Hediff part)
    {
        // DevNote: Due to the logic before, I assume all of these Casts are save and have values;
        ISexPartHediff sexPart = (ISexPartHediff)part;
        var comp = sexPart.GetPartComp();
        storedHediffs.Add(part);
        storedDefs.Add(comp.Fluid);
        comp.Fluid = Props.fluid;
    }

    public override void CompPostPostRemoved()
    {
        base.CompPostPostRemoved();
        ModLog.Debug($"Resetting Fluids for {this.parent.pawn} of {storedDefs.Count()} SexParts");
        for (int i = 0; i < storedHediffs.Count; i++) { 
            Hediff part = storedHediffs[i];
            if (part is ISexPartHediff sexPart)
            {
                sexPart.GetPartComp().Fluid = storedDefs[i];
            }
        }
    }

    public override void CompExposeData()
    {
        base.CompExposeData();

        Scribe_Collections.Look<Hediff>(ref storedHediffs, "storedHediffs", LookMode.Reference);
        Scribe_Collections.Look<SexFluidDef>(ref storedDefs, "storedDefs", LookMode.Def);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            storedHediffs ??= new List<Hediff>();
            storedDefs ??= new List<SexFluidDef>();
            for (int i = storedHediffs.Count - 1; i >= 0; i--)
            {
                if (storedHediffs[i] != null && storedHediffs[i].pawn != null && !storedHediffs[i].pawn.Destroyed)
                    continue;
                storedHediffs.RemoveAt(i);
                if (storedDefs != null && i < storedDefs.Count)
                    storedDefs.RemoveAt(i);
            }
        }
    }


    public bool WasSuccessfullyApplied() => storedHediffs.Any();
}

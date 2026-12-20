using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using rjw;
using Verse;

namespace Cumpilation.Fluids;

public class CompProperties_BiosculpterPod_ResetFluidAmountCycle : CompProperties_BiosculpterPod_BaseCycle
{
    public CompProperties_BiosculpterPod_ResetFluidAmountCycle() => this.compClass = typeof(Comp_BiosculpterPod_ResetFluidAmountCycle);
}

public class Comp_BiosculpterPod_ResetFluidAmountCycle : CompBiosculpterPod_Cycle
{
    public override void CycleCompleted(Pawn occupant)
    {
        if (!occupant.ageTracker.Adult)
        {
            ModLog.Debug($"Tried a fluid-cycle for an under-aged pawn {occupant} --- doing nothing");
            return;
        }

        var parts = Genital_Helper.get_AllPartsHediffList(occupant);
        foreach (var part in parts)
        {
            if (part is ISexPartHediff sexPart && sexPart.GetPartComp().Fluid != null)
            {
                sexPart.GetPartComp().Fluid = sexPart.GetPartComp().Def.fluid;
                if (sexPart.GetPartComp().Fluid != null)
                    sexPart.GetPartComp().partFluidMultiplier = sexPart.GetPartComp().Def.fluidMultiplier;
            }
        }
    }
}

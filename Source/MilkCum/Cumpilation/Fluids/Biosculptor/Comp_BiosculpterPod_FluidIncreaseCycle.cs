using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Cumpilation.Common;
using rjw;
using Verse;

namespace Cumpilation.Fluids;

public class CompProperties_BiosculpterPod_FluidIncreaseCycle : CompProperties_BiosculpterPod_BaseCycle
{

    public float increaseFactor = 1.2f;

    public CompProperties_BiosculpterPod_FluidIncreaseCycle() => this.compClass = typeof(Comp_BiosculpterPod_FluidIncreaseCycle);

}

public class Comp_BiosculpterPod_FluidIncreaseCycle : CompBiosculpterPod_Cycle
{

    public new CompProperties_BiosculpterPod_FluidIncreaseCycle Props => (CompProperties_BiosculpterPod_FluidIncreaseCycle)this.props;

    public override void CycleCompleted(Pawn occupant)
    {
        if (!occupant.ageTracker.Adult)
        {
            ModLog.Debug($"Tried a fluid-cycle for an under-aged pawn {occupant} --- doing nothing");
            return;
        }

        var parts = Genital_Helper.get_AllPartsHediffList(occupant);
        foreach (var part in parts) { 
            if (part is ISexPartHediff sexPart && sexPart.GetPartComp().Fluid != null)
            {
                sexPart.GetPartComp().partFluidMultiplier *= Props.increaseFactor;
                occupant?.needs?.mood?.thoughts?.memories?.TryGainMemory(DefOfs.Cumpilation_Juiced_Up);
            }
        }
    }

}

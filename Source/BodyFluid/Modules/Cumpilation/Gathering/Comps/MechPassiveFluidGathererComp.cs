using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse;

namespace Cumpilation.Gathering;

/// <summary>
/// Does basically the same as the Passive-Fluid Gatherer but checks that it's only for mechs that have power. 
/// </summary>
public class MechPassiveFluidGathererComp : PassiveFluidGathererComp
{

    public override void CompTickInterval(int delta)
    {
        if (this.parent is not Pawn p) return;
        if (!parent.IsHashIntervalTick(Props.tickIntervall, delta)) return;
        Need_MechEnergy energy = p.needs?.TryGetNeed<Need_MechEnergy>();
        // BUG-10：无电机械体（CurLevel<=0）不采集；原 >= 0 恒真。
        if (p.IsColonyMech && energy != null && energy.CurLevel > 0)
            base.CompTickInterval(delta);
    }
}

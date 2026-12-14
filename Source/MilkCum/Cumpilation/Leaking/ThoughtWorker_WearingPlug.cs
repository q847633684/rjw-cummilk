using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Cumpilation.Leaking;

public class ThoughtWorker_WearingPlug : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        // BUG-03：动物无 apparel，判空防御 NRE。
        if (p?.apparel?.WornApparel == null)
            return ThoughtState.Inactive;
        if (p.apparel.WornApparel.Any(a => a.def == DefOfs.Cumpilation_Apparel_Plug))
        {
            return ThoughtState.ActiveAtStage(0);
        }
        return ThoughtState.Inactive;
    }
}

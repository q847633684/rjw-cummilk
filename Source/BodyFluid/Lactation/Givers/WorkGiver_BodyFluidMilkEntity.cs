using Verse;
using Verse.AI;
using RimWorld;
using System.Collections.Generic;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

[StaticConstructorOnStartup]
public class WorkGiver_BodyFluidMilkEntity : WorkGiver_BodyFluidMilk
{
    /// <summary>
    /// Somehow potential work thing global just doesn't process entities, Must use potential work thing request
    /// </summary>
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.EntityHolder);

    public override bool ShouldSkip(Pawn pawn, bool forced = false)
    {
        if (pawn?.Map == null) return true;
        // 直接扫收容平台；勿依赖 AllColonyPawns 300-tick 缓存（且与 PotentialWorkThingRequest 同口径）
        List<Thing> holders = pawn.Map.listerThings.ThingsInGroup(ThingRequestGroup.EntityHolder);
        for (int i = 0; i < holders.Count; i++)
        {
            Pawn held = holders[i]?.TryGetComp<CompEntityHolder>()?.HeldPawn;
            if (held?.Comp_BodyFluidMilkable()?.ActiveAndFull == true)
                return false;
        }
        return true;
    }

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => null;

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        => base.JobOnThing(pawn, t?.TryGetComp<CompEntityHolder>()?.HeldPawn, forced);
}

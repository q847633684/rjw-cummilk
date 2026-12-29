using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using rjw;
using Verse;

namespace Cumpilation.Bukkake.Visuals;

[HarmonyPatch(typeof(BukkakeUtility), nameof(BukkakeUtility.FindFittingBodyParts))]
static class Patch_BukkakeUtility_FindFittingBodyParts
{
    static void Postfix(Pawn receiver, SexProps props, List<BodyPartRecord> __result)
    {
        if (receiver == null || props == null || __result == null || __result.Count > 0)
            return;

        if (props.sexType == xxx.rjwSextype.Fellatio || props.sexType == xxx.rjwSextype.Cunnilingus)
        {
            BodyPartRecord jaw = receiver.RaceProps?.body?.AllParts?.Find(x => x.def == BukkakeUtility.JawDef)
                ?? receiver.RaceProps?.body?.AllParts?.Find(x => x.def == BodyPartDefOf.Head);
            if (jaw != null)
                __result.Add(jaw);
        }
    }
}
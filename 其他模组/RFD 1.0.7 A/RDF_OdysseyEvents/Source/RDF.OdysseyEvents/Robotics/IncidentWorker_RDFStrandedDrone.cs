using RimWorld;
using Verse;

namespace RDF.OdysseyEvents.Robotics
{
    public class IncidentWorker_RDFStrandedDrone : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!base.CanFireNowSub(parms))
            {
                return false;
            }

            Map map = parms.target as Map;
            if (map == null || !RDFDroneIncidentUtility.AnyDroneKindAvailable())
            {
                return false;
            }

            IntVec3 cell;
            return RDFDroneIncidentUtility.TryFindOpenSpawnCell(map, out cell);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (map == null)
            {
                return false;
            }

            IntVec3 cell;
            if (!RDFDroneIncidentUtility.TryFindOpenSpawnCell(map, out cell))
            {
                return false;
            }

            PawnKindDef kind = RDFDroneIncidentUtility.ResolveStrandedKind();
            Corpse corpse = RDFDroneIncidentUtility.MakeRecoverableCorpse(kind, map);
            if (kind == null || corpse == null)
            {
                return false;
            }

            GenSpawn.Spawn(corpse, cell, map, Rot4.Random);
            ScatterDebrisUtility.ScatterFilthAroundThing(corpse, map, ThingDefOf.Filth_MachineBits);

            TaggedString label = "Stranded RDF drone";
            TaggedString text = "A damaged RDF drone transport has failed nearby. The impact destroyed a "
                + kind.label + ", but its chassis is still recoverable. If you have the required RDF Doll Gestator research and materials, the existing drone resurrection process can restore it.";

            SendStandardLetter(label, text, def.letterDef, parms, corpse);
            return true;
        }
    }
}

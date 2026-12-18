using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RDF.Creatures
{
    public class CompProperties_RDFFacehuggerNest : CompProperties
    {
        public int minDormantClusters = 4;
        public int maxDormantClusters = 8;
        public int maxNearbyFacehuggers = 8;
        public int nearbyRadius = 30;
        public IntRange releaseIntervalTicks = new IntRange(60000, 120000);

        public CompProperties_RDFFacehuggerNest()
        {
            compClass = typeof(CompRDFFacehuggerNest);
        }
    }

    public class CompRDFFacehuggerNest : ThingComp
    {
        private int dormantClusters = -1;
        private int nextReleaseTick = -1;
        private int returnedFacehuggers;

        private CompProperties_RDFFacehuggerNest Props => (CompProperties_RDFFacehuggerNest)props;

        public override void PostPostMake()
        {
            base.PostPostMake();
            EnsureInitialized();
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref dormantClusters, "rdfFacehuggerNestDormantClusters", -1);
            Scribe_Values.Look(ref nextReleaseTick, "rdfFacehuggerNestNextReleaseTick", -1);
            Scribe_Values.Look(ref returnedFacehuggers, "rdfFacehuggerNestReturnedFacehuggers", 0);
        }

        public override void CompTickRare()
        {
            base.CompTickRare();
            EnsureInitialized();

            if (parent == null || !parent.Spawned || parent.Map == null || dormantClusters <= 0)
                return;

            if (Find.TickManager.TicksGame < nextReleaseTick)
                return;

            if (CountNearbyFacehuggers() >= Props.maxNearbyFacehuggers)
            {
                nextReleaseTick = Find.TickManager.TicksGame + 30000;
                return;
            }

            if (TryReleaseFacehugger())
            {
                dormantClusters--;
                ScheduleNextRelease();
            }
            else
            {
                nextReleaseTick = Find.TickManager.TicksGame + 5000;
            }
        }

        public void NotifyFacehuggerReturned(Pawn facehugger)
        {
            returnedFacehuggers++;
        }

        private void EnsureInitialized()
        {
            if (dormantClusters < 0)
                dormantClusters = Rand.RangeInclusive(Props.minDormantClusters, Props.maxDormantClusters);

            if (nextReleaseTick < 0)
                ScheduleNextRelease();
        }

        private void ScheduleNextRelease()
        {
            nextReleaseTick = Find.TickManager.TicksGame + Props.releaseIntervalTicks.RandomInRange;
        }

        private int CountNearbyFacehuggers()
        {
            Map map = parent.Map;
            if (map == null)
                return 0;

            int radiusSq = Props.nearbyRadius * Props.nearbyRadius;
            return map.mapPawns.AllPawnsSpawned.Count(p =>
                p != null &&
                !p.Dead &&
                p.def != null &&
                p.def.defName == "RDF_Facehugger" &&
                p.Position.DistanceToSquared(parent.Position) <= radiusSq);
        }

        private bool TryReleaseFacehugger()
        {
            Map map = parent.Map;
            if (map == null)
                return false;

            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(
                RDFFacehuggerLifecycleUtility.AdultKindDefName);
            if (kind == null)
            {
                Log.Warning("[RDF Creatures] Facehugger nest cannot release pawn: RDF_Facehugger PawnKindDef missing.");
                return false;
            }

            IntVec3 cell;
            if (!TryFindSpawnCell(out cell))
                return false;

            Pawn pawn;
            try
            {
                pawn = PawnGenerator.GeneratePawn(kind, null);
            }
            catch (Exception ex)
            {
                Log.Error("[RDF Creatures] Facehugger nest failed generating pawn: " + ex);
                return false;
            }

            if (pawn == null)
                return false;

            GenSpawn.Spawn(pawn, cell, map, WipeMode.VanishOrMoveAside);
            return true;
        }

        private bool TryFindSpawnCell(out IntVec3 result)
        {
            Map map = parent.Map;
            IntVec3 center = parent.Position;

            for (int attempt = 0; attempt < 12; attempt++)
            {
                int dx = Rand.RangeInclusive(-2, 2);
                int dz = Rand.RangeInclusive(-2, 2);
                if (dx == 0 && dz == 0)
                    continue;

                IntVec3 cell = center + new IntVec3(dx, 0, dz);
                if (cell.InBounds(map) && cell.Standable(map))
                {
                    result = cell;
                    return true;
                }
            }

            for (int dx = -2; dx <= 2; dx++)
            {
                for (int dz = -2; dz <= 2; dz++)
                {
                    if (dx == 0 && dz == 0)
                        continue;

                    IntVec3 cell = center + new IntVec3(dx, 0, dz);
                    if (cell.InBounds(map) && cell.Standable(map))
                    {
                        result = cell;
                        return true;
                    }
                }
            }

            result = IntVec3.Invalid;
            return false;
        }

        public override string CompInspectStringExtra()
        {
            EnsureInitialized();
            int ticksRemaining = Math.Max(0, nextReleaseTick - Find.TickManager.TicksGame);
            string next = dormantClusters <= 0
                ? "empty"
                : (ticksRemaining / 60000f).ToString("0.0") + " days";

            return "Dormant Facehugger clusters: " + dormantClusters +
                   "\nNext release: " + next +
                   "\nReturned Facehuggers: " + returnedFacehuggers;
        }
    }
}

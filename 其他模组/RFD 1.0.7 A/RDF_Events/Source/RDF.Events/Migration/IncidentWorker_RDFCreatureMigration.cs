using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RDF.Events.Migration
{
    public class IncidentWorker_RDFCreatureMigration : IncidentWorker
    {
        private sealed class MigrationOption
        {
            public string DefName;
            public int MinCount;
            public int MaxCount;
            public int Weight;

            public MigrationOption(string defName, int minCount, int maxCount, int weight)
            {
                DefName = defName;
                MinCount = minCount;
                MaxCount = maxCount;
                Weight = weight;
            }
        }

        private static readonly List<MigrationOption> Options = new List<MigrationOption>
        {
            new MigrationOption("RDF_RubberBitch", 3, 6, 4),
            new MigrationOption("RDF_Dollmare", 2, 5, 3),
            new MigrationOption("RDF_PillowKitten", 5, 10, 4),
            new MigrationOption("RDF_Plugtail", 4, 8, 5),
            new MigrationOption("RDF_Udderbeast", 3, 7, 6),
            new MigrationOption("RDF_LatexHugger", 3, 6, 3),
            new MigrationOption("RDF_Inflatail", 4, 8, 4),
            new MigrationOption("RDF_LatexMaw", 1, 3, 1)
        };

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!base.CanFireNowSub(parms))
            {
                return false;
            }

            Map map = parms.target as Map;
            if (map == null || !AnyMigrationKindAvailable())
            {
                return false;
            }

            MapComponent_RDFCreatureMigration tracker = map.GetComponent<MapComponent_RDFCreatureMigration>();
            if (tracker != null && tracker.Active)
            {
                return false;
            }

            IntVec3 entry;
            IntVec3 exit;
            return TryFindRoute(map, out entry, out exit);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (map == null)
            {
                return false;
            }

            MapComponent_RDFCreatureMigration tracker = map.GetComponent<MapComponent_RDFCreatureMigration>();
            if (tracker == null || tracker.Active)
            {
                return false;
            }

            MigrationOption option = ChooseAvailableOption();
            if (option == null)
            {
                return false;
            }

            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(option.DefName);
            if (kind == null)
            {
                return false;
            }

            IntVec3 entry;
            IntVec3 exit;
            if (!TryFindRoute(map, out entry, out exit))
            {
                return false;
            }

            int count = Rand.RangeInclusive(option.MinCount, option.MaxCount);
            List<Pawn> migrants = new List<Pawn>();

            for (int i = 0; i < count; i++)
            {
                Pawn pawn = PawnGenerator.GeneratePawn(kind, null);
                if (pawn == null)
                {
                    continue;
                }

                IntVec3 spawnCell = CellFinder.RandomClosewalkCellNear(entry, map, 4);
                GenSpawn.Spawn(pawn, spawnCell, map, Rot4.Random);
                migrants.Add(pawn);
            }

            if (migrants.Count == 0)
            {
                return false;
            }

            tracker.Begin(migrants, exit);

            string speciesLabel = kind.label.CapitalizeFirst();
            TaggedString label = "Creature migration: " + speciesLabel;
            TaggedString text = "A group of " + kind.label + " is passing through the area. "
                + "They are not hostile and will cross the map before moving on. "
                + "They can be interacted with, hunted, or tamed normally while present.";

            SendStandardLetter(label, text, def.letterDef, parms, new LookTargets(migrants[0]));
            Find.TickManager.slower.SignalForceNormalSpeedShort();
            return true;
        }

        private static bool AnyMigrationKindAvailable()
        {
            for (int i = 0; i < Options.Count; i++)
            {
                if (DefDatabase<PawnKindDef>.GetNamedSilentFail(Options[i].DefName) != null)
                {
                    return true;
                }
            }

            return false;
        }

        private static MigrationOption ChooseAvailableOption()
        {
            int totalWeight = 0;
            for (int i = 0; i < Options.Count; i++)
            {
                MigrationOption option = Options[i];
                if (option.Weight > 0 && DefDatabase<PawnKindDef>.GetNamedSilentFail(option.DefName) != null)
                {
                    totalWeight += option.Weight;
                }
            }

            if (totalWeight <= 0)
            {
                return null;
            }

            int roll = Rand.Range(0, totalWeight);
            for (int i = 0; i < Options.Count; i++)
            {
                MigrationOption option = Options[i];
                if (option.Weight <= 0 || DefDatabase<PawnKindDef>.GetNamedSilentFail(option.DefName) == null)
                {
                    continue;
                }

                if (roll < option.Weight)
                {
                    return option;
                }

                roll -= option.Weight;
            }

            return null;
        }

        private static bool TryFindRoute(Map map, out IntVec3 entry, out IntVec3 exit)
        {
            entry = IntVec3.Invalid;
            exit = IntVec3.Invalid;

            if (map == null)
            {
                return false;
            }

            if (!CellFinder.TryFindRandomEdgeCellWith(
                c => !c.Fogged(map) && c.Standable(map) && map.reachability.CanReachColony(c),
                map,
                CellFinder.EdgeRoadChance_Neutral,
                out entry))
            {
                return false;
            }

            int minDistance = (map.Size.x + map.Size.z) / 3;
            int minDistanceSquared = minDistance * minDistance;
            IntVec3 entryCell = entry;

            return CellFinder.TryFindRandomEdgeCellWith(
                c => !c.Fogged(map)
                    && c.Standable(map)
                    && map.reachability.CanReachColony(c)
                    && c.DistanceToSquared(entryCell) >= minDistanceSquared,
                map,
                CellFinder.EdgeRoadChance_Neutral,
                out exit);
        }
    }
}

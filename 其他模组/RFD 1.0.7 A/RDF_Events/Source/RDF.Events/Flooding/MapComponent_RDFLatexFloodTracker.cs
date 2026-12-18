using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RDF.Events.Flooding
{
    public enum RDFLatexFloodColor
    {
        None = 0,
        Pink = 1,
        Black = 2
    }

    // Per-map state only. Odyssey's SeasonalFlood thing remains responsible for
    // actual flood growth and temporary-terrain recession/restoration.
    public class MapComponent_RDFLatexFloodTracker : MapComponent
    {
        private const int ControllerCheckInterval = 60;
        private const int StartupGraceTicks = 600;
        private const int EndGraceTicks = 600;

        private bool active;
        private bool sawSeasonalFloodController;
        private int ticksWithoutController;
        private RDFLatexFloodColor floodColor;

        public MapComponent_RDFLatexFloodTracker(Map map) : base(map)
        {
        }

        public bool Active
        {
            get { return active; }
        }

        public RDFLatexFloodColor FloodColor
        {
            get { return floodColor; }
        }

        public TerrainDef ReplacementFloodTerrain
        {
            get
            {
                if (!active)
                {
                    return null;
                }

                string defName = floodColor == RDFLatexFloodColor.Black
                    ? "RDF_BlackLatexFlood"
                    : "RDF_PinkLatexFlood";
                return DefDatabase<TerrainDef>.GetNamedSilentFail(defName);
            }
        }

        public void Begin(RDFLatexFloodColor color)
        {
            active = color != RDFLatexFloodColor.None;
            floodColor = color;
            sawSeasonalFloodController = false;
            ticksWithoutController = 0;
        }

        public void Cancel()
        {
            active = false;
            floodColor = RDFLatexFloodColor.None;
            sawSeasonalFloodController = false;
            ticksWithoutController = 0;
        }

        public override void MapComponentTick()
        {
            base.MapComponentTick();

            if (!active || Find.TickManager == null)
            {
                return;
            }

            if (Find.TickManager.TicksGame % ControllerCheckInterval != 0)
            {
                return;
            }

            ThingDef seasonalFloodDef = DefDatabase<ThingDef>.GetNamedSilentFail("SeasonalFlood");
            bool hasController = false;
            if (seasonalFloodDef != null && map.listerThings != null)
            {
                List<Thing> things = map.listerThings.ThingsOfDef(seasonalFloodDef);
                hasController = things != null && things.Count > 0;
            }

            if (hasController)
            {
                sawSeasonalFloodController = true;
                ticksWithoutController = 0;
                return;
            }

            ticksWithoutController += ControllerCheckInterval;

            if ((!sawSeasonalFloodController && ticksWithoutController >= StartupGraceTicks)
                || (sawSeasonalFloodController && ticksWithoutController >= EndGraceTicks))
            {
                Cancel();
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref active, "rdfLatexFloodActive", false);
            Scribe_Values.Look(ref sawSeasonalFloodController, "rdfLatexFloodSawController", false);
            Scribe_Values.Look(ref ticksWithoutController, "rdfLatexFloodTicksWithoutController", 0);
            Scribe_Values.Look(ref floodColor, "rdfLatexFloodColor", RDFLatexFloodColor.None);
        }
    }
}

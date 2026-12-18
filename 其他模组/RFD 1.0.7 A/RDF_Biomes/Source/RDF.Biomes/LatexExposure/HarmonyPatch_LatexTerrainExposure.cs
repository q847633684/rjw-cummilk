using System.Collections.Generic;
using Verse;

namespace RDF.Biomes.LatexExposure
{
    // TPS pass: environmental latex used to be implemented as a global Pawn.Tick
    // Harmony postfix even though it only sampled each pawn once every 60 ticks.
    // A map component now performs the same 60-tick sampling in one batched pass,
    // removing a Harmony dispatch from every spawned pawn on every game tick.
    public sealed class MapComponent_RDFLatexExposureSampler : MapComponent
    {
        private const int SampleInterval = 60;
        private int nextSampleTick;

        public MapComponent_RDFLatexExposureSampler(Map map) : base(map)
        {
        }

        public override void MapComponentTick()
        {
            base.MapComponentTick();

            if (map == null || map.mapPawns == null || Find.TickManager == null)
                return;

            int now = Find.TickManager.TicksGame;
            if (now < nextSampleTick)
                return;

            nextSampleTick = now + SampleInterval;

            bool mixedRain;
            RDFLatexExposureColor rainColor = RDFLatexExposureUtility.RainColor(map, out mixedRain);

            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (pawn == null || !pawn.Spawned)
                    continue;

                RDFLatexExposureUtility.ApplyTerrainExposure(pawn);

                if (rainColor != RDFLatexExposureColor.None)
                    RDFLatexExposureUtility.ApplyRainExposure(pawn, rainColor, mixedRain);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref nextSampleTick, "rdfLatexExposureNextSampleTick", 0);
        }
    }
}

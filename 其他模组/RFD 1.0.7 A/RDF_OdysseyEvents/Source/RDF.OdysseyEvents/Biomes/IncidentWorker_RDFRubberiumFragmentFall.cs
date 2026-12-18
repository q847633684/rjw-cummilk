using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RDF.OdysseyEvents.Biomes
{
    /// <summary>
    /// Thin RDF specialization of RimWorld 1.6's native MeteoriteImpact worker.
    /// Vanilla keeps full control of cell finding, colonist avoidance, monument protection,
    /// the incoming skyfaller and impact timing. RDF only supplies the fragment contents,
    /// planet-only gating and player-facing letter.
    /// </summary>
    public sealed class IncidentWorker_RDFRubberiumFragmentFall : IncidentWorker_MeteoriteImpact
    {
        private static readonly IntRange FragmentCountRange = new IntRange(5, 8);

        private ThingDef cachedOreBlack;
        private ThingDef cachedOrePink;
        private ThingDef cachedRockBlack;
        private ThingDef cachedRockPink;

        private ThingDef OreBlack => cachedOreBlack ??= DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MineableRubberium_Black");
        private ThingDef OrePink => cachedOrePink ??= DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MineableRubberium_Pink");
        private ThingDef RockBlack => cachedRockBlack ??= DefDatabase<ThingDef>.GetNamedSilentFail("RDF_RockBlackCrystallizedRubber");
        private ThingDef RockPink => cachedRockPink ??= DefDatabase<ThingDef>.GetNamedSilentFail("RDF_RockPinkCrystallizedRubber");

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!(parms.target is Map map) || !DefsReady || !IsPlanetMap(map))
            {
                return false;
            }

            return base.CanFireNowSub(parms);
        }

        protected override List<Thing> GenerateMeteorContents(IncidentParms parms)
        {
            int total = FragmentCountRange.RandomInRange;
            List<Thing> things = new List<Thing>(total);

            // One guaranteed Rubberium-bearing cell keeps the reward meaningful without
            // turning the incident into an oversized ore windfall.
            ThingDef ore = Rand.Bool ? OreBlack : OrePink;
            things.Add(ThingMaker.MakeThing(ore));

            for (int i = 1; i < total; i++)
            {
                ThingDef shell = Rand.Bool ? RockBlack : RockPink;
                things.Add(ThingMaker.MakeThing(shell));
            }

            return things;
        }

        protected override Letter MakeLetter(Skyfaller meteorite, List<Thing> contents)
        {
            return LetterMaker.MakeLetter(
                def.letterLabel,
                def.letterText,
                def.letterDef,
                new TargetInfo(meteorite.Position, meteorite.Map));
        }

        private bool DefsReady => OreBlack != null && OrePink != null && RockBlack != null && RockPink != null;

        private static bool IsPlanetMap(Map map)
        {
            string biome = map.Biome?.defName;
            return biome != "Space" && biome != "Orbit";
        }
    }
}

using Verse;

namespace RDF.Creatures
{
    public class CompProperties_RDFCreatureAppearance : CompProperties
    {
        public string defaultBodyVariant = "Default";
        public string defaultAccentVariant = "RDFPink";
        public string defaultFinishVariant = "Glossy";

        public CompProperties_RDFCreatureAppearance()
        {
            compClass = typeof(CompRDFCreatureAppearance);
        }
    }

    /// <summary>
    /// Persistent visual phenotype data for non-humanlike RDF creatures.
    /// This intentionally stores stable IDs rather than recalculating appearance from biome every tick.
    /// </summary>
    public class CompRDFCreatureAppearance : ThingComp
    {
        public string bodyVariant;
        public string accentVariant;
        public string finishVariant;
        public string climateVariant;

        public CompProperties_RDFCreatureAppearance Props => (CompProperties_RDFCreatureAppearance)props;

        public override void PostPostMake()
        {
            base.PostPostMake();
            bodyVariant ??= Props.defaultBodyVariant;
            accentVariant ??= Props.defaultAccentVariant;
            finishVariant ??= Props.defaultFinishVariant;
        }


        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            RDFCreatureAgeUtility.RemoveVanillaAgeDegeneration(parent as Pawn);
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref bodyVariant, "rdfBodyVariant", Props.defaultBodyVariant);
            Scribe_Values.Look(ref accentVariant, "rdfAccentVariant", Props.defaultAccentVariant);
            Scribe_Values.Look(ref finishVariant, "rdfFinishVariant", Props.defaultFinishVariant);
            Scribe_Values.Look(ref climateVariant, "rdfClimateVariant", null);
        }
    }
}

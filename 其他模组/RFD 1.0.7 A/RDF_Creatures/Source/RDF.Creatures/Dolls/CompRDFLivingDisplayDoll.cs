using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RDF.Creatures
{
    public class CompProperties_RDFLivingDisplayDoll : CompProperties
    {
        public CompProperties_RDFLivingDisplayDoll()
        {
            compClass = typeof(CompRDFLivingDisplayDoll);
        }
    }

    public class CompRDFLivingDisplayDoll : ThingComp
    {
        private static readonly string[] ApprovedVariants =
        {
            "BlackGlossy",
            "PinkClassic",
            "BubblegumGlossy",
            "SilverMetallic",
            "PurpleMetallic",
            "RDFPinkGlossy"
        };

        private string anatomyStatus = "RDF anatomy: not checked yet";
        private string colorVariant;
        private Pawn Pawn => parent as Pawn;

        public string ColorVariant
        {
            get
            {
                EnsureVariant();
                return colorVariant;
            }
        }

        public override void PostPostMake()
        {
            base.PostPostMake();
            EnsureVariant();
            Configure();
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            EnsureVariant();
            Configure();
            Pawn?.Drawer?.renderer?.SetAllGraphicsDirty();
        }

        public override void CompTickRare()
        {
            base.CompTickRare();
            // RJW may initialize/replace anatomy after pawn creation. Reassert the
            // fixed Display Doll anatomy on rare ticks so the final assignment wins.
            Pawn pawn = Pawn;
            if (pawn != null && pawn.Spawned)
                anatomyStatus = RDFRJWAnatomyUtility.EnsureLivingDisplayDollFutaAnatomy(pawn);
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref colorVariant, "rdfLivingDisplayDollColorVariant", null);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureVariant();
        }

        private void EnsureVariant()
        {
            if (string.IsNullOrEmpty(colorVariant))
                colorVariant = ApprovedVariants.RandomElement();
        }

        private void Configure()
        {
            Pawn pawn = Pawn;
            if (pawn == null)
                return;

            pawn.gender = Gender.Female;
            ApplyRDFGenesIfAvailable(pawn);
            anatomyStatus = RDFRJWAnatomyUtility.EnsureLivingDisplayDollFutaAnatomy(pawn);
        }

        private static void ApplyRDFGenesIfAvailable(Pawn pawn)
        {
            if (pawn.genes == null)
                return;

            AddGene(pawn, "RDF_Gene_FutaAnatomy");
            AddGene(pawn, "RDF_Gene_DollAnatomy");
            AddGene(pawn, "RDF_Gene_RubberGenitalia");
            AddGene(pawn, "RDF_Gene_InfertileDoll");
        }

        private static void AddGene(Pawn pawn, string defName)
        {
            GeneDef def = DefDatabase<GeneDef>.GetNamedSilentFail(defName);
            if (def == null)
                return;
            if (pawn.genes.GenesListForReading.Any(g => g.def == def))
                return;
            pawn.genes.AddGene(def, xenogene: true);
        }

        public override string CompInspectStringExtra()
        {
            return "Display Doll finish: " + ColorVariant +
                   "\nSex: Futanari (female)\nSterile: yes\n" + anatomyStatus;
        }
    }
}

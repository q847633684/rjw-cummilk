using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RDF.Creatures
{
    public class CompProperties_RDFDollmare : CompProperties
    {
        public CompProperties_RDFDollmare() { compClass = typeof(CompRDFDollmare); }
    }

    /// <summary>
    /// Stores the wild Dollmare's latent RDF phenotype. The animal itself keeps
    /// dedicated creature sprites; these gene defs become active only on a
    /// humanlike Sentient Dollmare offspring/test pawn.
    /// </summary>
    public class CompRDFDollmare : ThingComp
    {
        private Pawn Pawn => parent as Pawn;
        private string latentSkinGene;
        private string latentHairGene;
        private string rjwStatus = "RJW anatomy: not checked yet";
        private int nextCompanionThoughtTick;

        private static readonly string[] SkinGenes =
        {
            "RDF_Skin_Pink_Glossy", "RDF_Skin_Pink_Metallic", "RDF_Skin_Pink_Wet",
            "RDF_Skin_Black_Glossy", "RDF_Skin_Black_Metallic", "RDF_Skin_Black_Wet",
            "RDF_Skin_Purple_Glossy", "RDF_Skin_Purple_Metallic", "RDF_Skin_Purple_Wet",
            "RDF_Skin_Silver_Glossy", "RDF_Skin_Silver_Metallic", "RDF_Skin_Silver_Wet",
            "RDF_Skin_Gold_Glossy", "RDF_Skin_Gold_Metallic", "RDF_Skin_Gold_Wet",
            "RDF_Skin_HotPink_Glossy", "RDF_Skin_HotPink_Metallic", "RDF_Skin_HotPink_Wet",
            "RDF_Skin_Bubblegum_Glossy", "RDF_Skin_Bubblegum_Metallic", "RDF_Skin_Bubblegum_Wet",
            "RDF_Skin_RDFPink_Glossy", "RDF_Skin_RDFPink_Metallic", "RDF_Skin_RDFPink_Wet"
        };

        private static readonly string[] HairGenes =
        {
            "RDF_Hair_Black", "RDF_Hair_Pink", "RDF_Hair_HotPink", "RDF_Hair_PalePink",
            "RDF_Hair_MetallicSilver", "RDF_Hair_White", "RDF_Hair_VioletBlack", "RDF_Hair_Blonde"
        };

        public string LatentSkinGene => latentSkinGene;
        public string LatentHairGene => latentHairGene;

        public string TextureVariantKey
        {
            get
            {
                string skin = string.IsNullOrEmpty(latentSkinGene) ? "Black_Glossy" : latentSkinGene.Replace("RDF_Skin_", "");
                string hair = string.IsNullOrEmpty(latentHairGene) ? "Pink" : latentHairGene.Replace("RDF_Hair_", "");
                return skin + "_" + hair;
            }
        }

        public override void PostPostMake()
        {
            base.PostPostMake();
            EnsureLatentPhenotype();
            rjwStatus = RDFRJWAnatomyUtility.EnsureDollmareAnatomy(Pawn);
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            EnsureLatentPhenotype();
            rjwStatus = RDFRJWAnatomyUtility.EnsureDollmareAnatomy(Pawn);
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref latentSkinGene, "rdfDollmareLatentSkinGene", null);
            Scribe_Values.Look(ref latentHairGene, "rdfDollmareLatentHairGene", null);
            Scribe_Values.Look(ref nextCompanionThoughtTick, "rdfDollmareNextCompanionThoughtTick", 0);
        }


        public override void CompTickRare()
        {
            base.CompTickRare();

            // Keep anatomy synchronized when a juvenile naturally enters its reproductive
            // adult life stage; this also repairs late RJW sexualization without a reload.
            rjwStatus = RDFRJWAnatomyUtility.EnsureDollmareAnatomy(Pawn);

            Pawn pawn = Pawn;
            if (pawn == null || !pawn.Spawned || pawn.Map == null || pawn.Faction != Faction.OfPlayer)
                return;

            Pawn bonded = RDFCreatureThoughtUtility.FindBondedPlayerColonist(pawn);
            int now = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            if (bonded != null && bonded.Spawned && bonded.Map == pawn.Map &&
                bonded.Position.DistanceToSquared(pawn.Position) <= 100 &&
                now >= nextCompanionThoughtTick)
            {
                RDFCreatureThoughtUtility.TryGainMemory(bonded, "RDF_DollmareCompanion", pawn);
                nextCompanionThoughtTick = now + 18000;
            }
        }

        public override void PostPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
        {
            base.PostPostApplyDamage(dinfo, totalDamageDealt);

            Pawn pawn = Pawn;
            if (pawn == null || pawn.Faction != Faction.OfPlayer || totalDamageDealt <= 0f)
                return;

            Pawn bonded = RDFCreatureThoughtUtility.FindBondedPlayerColonist(pawn);
            RDFCreatureThoughtUtility.TryGainMemory(bonded, "RDF_DollmareHurt", pawn);
        }

        private void EnsureLatentPhenotype()
        {
            // Roll once, save permanently, and use the exact same hidden phenotype
            // when a sentient Dollmare offspring is created.
            if (string.IsNullOrEmpty(latentSkinGene)) latentSkinGene = SkinGenes.RandomElement();
            if (string.IsNullOrEmpty(latentHairGene)) latentHairGene = HairGenes.RandomElement();
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
            if (!Prefs.DevMode || Pawn == null || !Pawn.Spawned) yield break;

            yield return new Command_Action
            {
                defaultLabel = "RDF DEV: spawn sentient Dollmare",
                defaultDesc = "Spawns a humanlike Sentient Dollmare and activates the finished RDF Dollmare xenotype plus this animal's hidden skin/hair phenotype.",
                icon = BaseContent.BadTex,
                action = SpawnSentientTest
            };
        }

        private void SpawnSentientTest()
        {
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail("RDF_SentientDollmare");
            if (kind == null)
            {
                Messages.Message("RDF_SentientDollmare PawnKind is missing.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            Pawn child = PawnGenerator.GeneratePawn(kind, Faction.OfPlayer);
            string status = RDFGenesBridge.ApplySentientDollmareGenes(child, latentSkinGene, latentHairGene);
            IntVec3 cell = CellFinder.RandomClosewalkCellNear(Pawn.Position, Pawn.Map, 2);
            GenSpawn.Spawn(child, cell, Pawn.Map);
            Messages.Message("Spawned Sentient Dollmare test offspring. " + status, child, MessageTypeDefOf.PositiveEvent);
        }

        public override string CompInspectStringExtra()
        {
            return "RDF creature core: active\n" +
                   "Dollmare phenotype: " + TextureVariantKey + "\n" +
                   "Hidden skin gene: " + latentSkinGene + "\n" +
                   "Hidden hair/tail gene: " + latentHairGene + "\n" +
                   (RDFGenesBridge.GenesModActive ? "RDF Genes bridge: ready" : "RDF Genes bridge: unavailable") + "\n" +
                   rjwStatus;
        }
    }
}

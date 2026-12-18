using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RDF.Creatures
{
    public class CompProperties_RDFRubberBitch : CompProperties
    {
        public CompProperties_RDFRubberBitch()
        {
            compClass = typeof(CompRDFRubberBitch);
        }
    }

    /// <summary>
    /// Rubber Bitch runtime component.
    /// Wild/non-sapient form is always visually creature-native. RDF Biotech genes
    /// are latent/template-only and are activated only when a humanlike offspring
    /// becomes the Sapient Rubber Bitch outcome.
    /// </summary>
    public class CompRDFRubberBitch : ThingComp
    {
        private Pawn Pawn => parent as Pawn;
        private string rjwStatus = "RJW anatomy: not checked yet";
        private int nextCompanionThoughtTick;

        public override void PostPostMake()
        {
            base.PostPostMake();
            EnforceFemale();
            RefreshRJWAnatomy();
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            EnforceFemale();
            RefreshRJWAnatomy();
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref nextCompanionThoughtTick, "rdfRubberBitchNextCompanionThoughtTick", 0);
        }

        public override void CompTickRare()
        {
            base.CompTickRare();
            EnforceFemale();
            RefreshRJWAnatomy();

            Pawn pawn = Pawn;
            if (pawn == null || !pawn.Spawned || pawn.Map == null || pawn.Faction != Faction.OfPlayer)
                return;

            Pawn bonded = RDFCreatureThoughtUtility.FindBondedPlayerColonist(pawn);
            int now = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            if (bonded != null && bonded.Spawned && bonded.Map == pawn.Map &&
                bonded.Position.DistanceToSquared(pawn.Position) <= 64 &&
                now >= nextCompanionThoughtTick)
            {
                RDFCreatureThoughtUtility.TryGainMemory(bonded, "RDF_RubberBitchCompanion", pawn);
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
            RDFCreatureThoughtUtility.TryGainMemory(bonded, "RDF_RubberBitchHurt", pawn);
        }

        private void EnforceFemale()
        {
            if (Pawn != null && Pawn.gender != Gender.Female)
                Pawn.gender = Gender.Female;
        }

        private void RefreshRJWAnatomy()
        {
            if (Pawn == null)
                return;

            rjwStatus = RDFRJWAnatomyUtility.EnsureRubberBitchAnatomy(Pawn);
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo gizmo in base.CompGetGizmosExtra())
                yield return gizmo;

            if (!Prefs.DevMode || Pawn == null || !Pawn.Spawned)
                yield break;

            yield return new Command_Action
            {
                defaultLabel = "RDF DEV: spawn sapient offspring",
                defaultDesc = "Spawns a humanlike Sapient Rubber Bitch test pawn. This is the form on which the latent RDF gene package becomes active.",
                icon = BaseContent.BadTex,
                action = SpawnSapientOffspringTest
            };

            yield return new Command_Action
            {
                defaultLabel = "RDF DEV: roll humanlike offspring 50/50",
                defaultDesc = "Runs the locked Rubber Bitch + humanlike offspring roll: 50% normal Rubber Bitch, 50% Sapient Rubber Bitch. The normal animal receives no active RDF appearance genes.",
                icon = BaseContent.BadTex,
                action = SpawnFiftyFiftyHumanlikeOutcomeTest
            };
        }

        private void SpawnSapientOffspringTest()
        {
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(RDFCreatureReproductionUtility.SapientRubberBitchKindDefName);
            if (kind == null)
            {
                Messages.Message("RDF_SapientRubberBitch PawnKind is missing.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            Pawn child = PawnGenerator.GeneratePawn(kind, Faction.OfPlayer);
            SpawnNearParent(child);
            Messages.Message("Spawned Sapient Rubber Bitch test offspring. Its RDF genes should now be active.", child, MessageTypeDefOf.PositiveEvent);
        }

        private void SpawnFiftyFiftyHumanlikeOutcomeTest()
        {
            bool sapient = Rand.Bool;
            string defName = sapient
                ? RDFCreatureReproductionUtility.SapientRubberBitchKindDefName
                : RDFCreatureReproductionUtility.RubberBitchKindDefName;

            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(defName);
            if (kind == null)
            {
                Messages.Message(defName + " PawnKind is missing.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            Pawn child = PawnGenerator.GeneratePawn(kind, Faction.OfPlayer);
            SpawnNearParent(child);

            string result = sapient
                ? "50/50 result: Sapient Rubber Bitch — RDF genes ACTIVE on the humanlike offspring."
                : "50/50 result: normal Rubber Bitch — RDF genes remain LATENT and do not affect the animal appearance.";
            Messages.Message(result, child, MessageTypeDefOf.PositiveEvent);
        }

        private void SpawnNearParent(Pawn child)
        {
            if (child == null || Pawn?.Map == null)
                return;

            IntVec3 cell = CellFinder.RandomClosewalkCellNear(Pawn.Position, Pawn.Map, 2);
            GenSpawn.Spawn(child, cell, Pawn.Map);
        }

        public override string CompInspectStringExtra()
        {
            return "RDF creature core: active\n" +
                   "Rubber Bitch phenotype: female-only\n" +
                   RDFGenesBridge.WildRubberBitchGeneStatus(Pawn) + "\n" +
                   rjwStatus;
        }
    }
}

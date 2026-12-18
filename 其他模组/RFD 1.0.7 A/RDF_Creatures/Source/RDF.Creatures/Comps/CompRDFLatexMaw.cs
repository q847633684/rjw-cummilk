using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RDF.Creatures
{
    public class CompProperties_RDFLatexMaw : CompProperties
    {
        public CompProperties_RDFLatexMaw()
        {
            compClass = typeof(CompRDFLatexMaw);
        }
    }

    public class CompRDFLatexMaw : ThingComp
    {
        private const float FilthFullnessGain = 0.10f;
        private const float WastepackFullnessGain = 0.45f;
        private const float FullnessCostPerLatex = 0.20f;
        private const int ProcessingTicksPerLatex = 12500;
        private const int SearchRadius = 45;
        private const float EggLayFullnessThreshold = 0.75f;
        private const float EggLayFullnessCost = 0.35f;
        private const int EggLayCooldownTicks = 120000; // 2 RimWorld days

        private float fullness;
        private int processingTicks;
        private string state = "seeking waste";
        private int eggCooldownTicks;

        private Pawn Pawn => parent as Pawn;
        public float Fullness => fullness;
        public int FullnessStage
        {
            get
            {
                if (fullness < 0.20f) return 0;
                if (fullness < 0.40f) return 1;
                if (fullness < 0.60f) return 2;
                if (fullness < 0.80f) return 3;
                return 4;
            }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref fullness, "rdfLatexMawFullness", 0f);
            Scribe_Values.Look(ref processingTicks, "rdfLatexMawProcessingTicks", 0);
            Scribe_Values.Look(ref state, "rdfLatexMawState", "seeking waste");
            Scribe_Values.Look(ref eggCooldownTicks, "rdfLatexMawEggCooldownTicks", 0);
        }

        public override void CompTickRare()
        {
            base.CompTickRare();

            Pawn pawn = Pawn;
            if (pawn == null || !pawn.Spawned || pawn.Map == null || pawn.Dead || pawn.Downed)
                return;

            if (eggCooldownTicks > 0)
                eggCooldownTicks = UnityEngine.Mathf.Max(0, eggCooldownTicks - 250);

            // Keep the confirmed v0.16b waste-processing order intact.
            ProcessStoredWaste(pawn);
            TryLayEggCluster(pawn);

            if (fullness >= 0.95f || pawn.jobs == null || pawn.Drafted)
                return;

            JobDef consumeDef = DefDatabase<JobDef>.GetNamedSilentFail("RDF_LatexMawConsumeWaste");
            if (consumeDef == null || pawn.CurJobDef == consumeDef)
                return;

            // Follow the same proven idle-job gating already used by the Pillow Kitten:
            // do not interrupt combat, hauling, training, medical jobs, etc.
            if (pawn.CurJob != null)
            {
                JobDef cur = pawn.CurJobDef;
                if (cur != JobDefOf.Wait && cur != JobDefOf.LayDown && cur.defName != "Wander")
                    return;
            }

            Thing target = FindWasteTarget(pawn);
            if (target == null)
            {
                state = fullness > 0.01f ? "processing stored waste" : "seeking waste";
                return;
            }

            Job job = JobMaker.MakeJob(consumeDef, target);
            job.playerForced = false;
            if (pawn.jobs.TryTakeOrderedJob(job, new JobTag?(JobTag.Misc), false))
                state = target is Filth ? "moving to filth" : "moving to wastepack";
        }

        private void ProcessStoredWaste(Pawn pawn)
        {
            if (fullness < FullnessCostPerLatex)
            {
                processingTicks = 0;
                if (fullness < 0.01f)
                    state = "seeking waste";
                return;
            }

            ThingDef rawLatexDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_RawLatex");
            if (rawLatexDef == null)
            {
                state = "stored waste; RDF raw latex def unavailable";
                return;
            }

            processingTicks += 250; // CompTickRare cadence
            state = "processing stored waste";
            if (processingTicks < ProcessingTicksPerLatex)
                return;

            processingTicks -= ProcessingTicksPerLatex;
            int oldStage = FullnessStage;
            fullness = UnityEngine.Mathf.Clamp01(fullness - FullnessCostPerLatex);
            NotifyFullnessStageChanged(oldStage);

            Thing result = ThingMaker.MakeThing(rawLatexDef);
            result.stackCount = 1;
            Thing placed;
            if (!GenPlace.TryPlaceThing(result, pawn.PositionHeld, pawn.Map, ThingPlaceMode.Near, out placed))
                result.Destroy(DestroyMode.Vanish);

            state = fullness >= FullnessCostPerLatex ? "processing stored waste" : "seeking waste";
        }

        private static Thing FindWasteTarget(Pawn maw)
        {
            return maw.Map.listerThings.AllThings
                .Where(t => t != null && t.Spawned && IsConsumableWaste(t))
                .Where(t => t.Position.DistanceToSquared(maw.Position) <= SearchRadius * SearchRadius)
                .Where(t => maw.Faction != Faction.OfPlayer || !t.IsForbidden(maw))
                .Where(t => maw.CanReach(t, PathEndMode.Touch, Danger.Some))
                .OrderBy(t => t is Filth ? 0 : 1)
                .ThenBy(t => t.Position.DistanceToSquared(maw.Position))
                .FirstOrDefault();
        }

        private static bool IsConsumableWaste(Thing thing)
        {
            return thing is Filth || thing.def?.defName == "Wastepack";
        }

        public void NotifyConsumed(Thing target)
        {
            if (target == null)
                return;

            int oldStage = FullnessStage;
            if (target is Filth)
            {
                fullness = UnityEngine.Mathf.Clamp01(fullness + FilthFullnessGain);
                state = "consumed filth";
                NotifyFullnessStageChanged(oldStage);
                return;
            }

            if (target.def?.defName == "Wastepack")
            {
                fullness = UnityEngine.Mathf.Clamp01(fullness + WastepackFullnessGain);
                state = "consumed wastepack";
                NotifyFullnessStageChanged(oldStage);
            }
        }

        private void TryLayEggCluster(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null || eggCooldownTicks > 0 || fullness < EggLayFullnessThreshold)
                return;

            ThingDef eggDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_LatexMawEggCluster");
            if (eggDef == null)
                return;

            int clusterCount = Rand.RangeInclusive(1, 3);
            int placedCount = 0;
            for (int i = 0; i < clusterCount; i++)
            {
                Thing eggCluster = ThingMaker.MakeThing(eggDef);
                Thing placed;
                if (GenPlace.TryPlaceThing(eggCluster, pawn.PositionHeld, pawn.Map, ThingPlaceMode.Near, out placed))
                    placedCount++;
                else if (!eggCluster.Destroyed)
                    eggCluster.Destroy(DestroyMode.Vanish);
            }

            if (placedCount <= 0)
                return;

            int oldStage = FullnessStage;
            fullness = UnityEngine.Mathf.Clamp01(fullness - EggLayFullnessCost);
            eggCooldownTicks = EggLayCooldownTicks;
            state = "laid " + placedCount + " latex egg cluster" + (placedCount == 1 ? "" : "s");
            NotifyFullnessStageChanged(oldStage);
        }

        private void NotifyFullnessStageChanged(int oldStage)
        {
            Pawn pawn = Pawn;
            if (pawn != null && FullnessStage != oldStage)
                pawn.Drawer?.renderer?.SetAllGraphicsDirty();
        }

        public override string CompInspectStringExtra()
        {
            int pct = UnityEngine.Mathf.RoundToInt(fullness * 100f);
            ThingDef rawLatexDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_RawLatex");
            string output = rawLatexDef == null ? "RDF Raw Latex unavailable" : "RDF Raw Latex";
            int cooldownHours = UnityEngine.Mathf.CeilToInt(eggCooldownTicks / 2500f);
            string eggStatus = eggCooldownTicks > 0
                ? cooldownHours + "h until next clutch"
                : (fullness >= EggLayFullnessThreshold ? "ready to lay" : "needs 75% fullness");

            return "Maw fullness: " + pct + "% (stage " + (FullnessStage + 1) + "/5)" +
                   "\nState: " + (state ?? "unknown") +
                   "\nEggs: " + eggStatus +
                   "\nProcesses into: " + output;
        }
    }
}

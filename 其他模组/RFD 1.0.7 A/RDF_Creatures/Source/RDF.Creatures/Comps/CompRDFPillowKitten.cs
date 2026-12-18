
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RDF.Creatures
{
    public class CompProperties_RDFPillowKitten : CompProperties
    {
        public CompProperties_RDFPillowKitten()
        {
            compClass = typeof(CompRDFPillowKitten);
        }
    }

    public class CompRDFPillowKitten : ThingComp
    {
        private static readonly string[] CommonPatterns =
        {
            "SolidRDFPink",
            "PinkBlackTuxedo",
            "BlackPinkTuxedo",
            "PinkTabby",
            "BlackPinkTabby",
            "PinkCalico",
            "PinkPoint"
        };

        private string coatPattern;
        private string rjwStatus = "RJW anatomy: not checked yet";
        private int lastCuddleDay = -999;

        public string CoatPattern
        {
            get
            {
                EnsurePattern();
                return coatPattern;
            }
        }

        private Pawn Pawn => parent as Pawn;

        public override void PostPostMake()
        {
            base.PostPostMake();
            EnsurePattern();
            rjwStatus = RDFRJWAnatomyUtility.EnsurePillowKittenAnatomy(Pawn);
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            EnsurePattern();
            rjwStatus = RDFRJWAnatomyUtility.EnsurePillowKittenAnatomy(Pawn);
            Pawn?.Drawer?.renderer?.SetAllGraphicsDirty();
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref coatPattern, "rdfPillowKittenCoatPattern", null);
            Scribe_Values.Look(ref lastCuddleDay, "rdfPillowKittenLastCuddleDay", -999);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsurePattern();
        }

        private void EnsurePattern()
        {
            if (!string.IsNullOrEmpty(coatPattern))
                return;

            // Rare Heart/Paw marking: 5%. All other approved patterns share the rest.
            if (Rand.Value < 0.05f)
                coatPattern = "HeartPawRare";
            else
                coatPattern = CommonPatterns.RandomElement();
        }


        public override void CompTickRare()
        {
            base.CompTickRare();

            // Keep anatomy synchronized when a juvenile naturally enters its reproductive
            // adult life stage; this also repairs late RJW sexualization without a reload.
            rjwStatus = RDFRJWAnatomyUtility.EnsurePillowKittenAnatomy(Pawn);

            Pawn pawn = Pawn;
            if (pawn == null || !pawn.Spawned || pawn.Map == null || pawn.Faction != Faction.OfPlayer)
                return;

            // Only start from an idle/resting state. Do not interrupt combat, hauling,
            // medical work, training, drafted orders, etc.
            if (pawn.Drafted || pawn.jobs == null || pawn.CurJob == null)
                return;

            JobDef cur = pawn.CurJobDef;
            if (cur != JobDefOf.Wait && cur != JobDefOf.LayDown && cur.defName != "Wander")
                return;

            int hour = GenLocalDate.HourOfDay(pawn);
            if (!(hour >= 21 || hour <= 5))
                return;

            int day = GenLocalDate.DayOfYear(pawn);
            if (lastCuddleDay == day)
                return;

            // A rare tick is 250 ticks. Keep this gentle so kittens do not all pile
            // onto sleepers immediately every night.
            if (!Rand.Chance(0.08f))
                return;

            Pawn sleeper = FindSleepingColonist(pawn);
            if (sleeper == null)
                return;

            JobDef cuddleDef = DefDatabase<JobDef>.GetNamedSilentFail("RDF_PillowKittenCuddleSleep");
            if (cuddleDef == null)
                return;

            Job job = JobMaker.MakeJob(cuddleDef, sleeper);
            job.playerForced = false;
            if (pawn.jobs.TryTakeOrderedJob(job, new JobTag?(JobTag.Misc), false))
                lastCuddleDay = day;
        }


        public override void PostPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
        {
            base.PostPostApplyDamage(dinfo, totalDamageDealt);

            Pawn pawn = Pawn;
            if (pawn == null || pawn.Faction != Faction.OfPlayer || totalDamageDealt <= 0f)
                return;

            Pawn bonded = RDFCreatureThoughtUtility.FindBondedPlayerColonist(pawn);
            RDFCreatureThoughtUtility.TryGainMemory(bonded, "RDF_PillowKittenHurt", pawn);
        }

        private static Pawn FindSleepingColonist(Pawn kitten)
        {
            return kitten.Map.mapPawns.FreeColonistsSpawned
                .Where(p => p != null &&
                            p != kitten &&
                            p.Spawned &&
                            !p.Dead &&
                            !p.Downed &&
                            p.CurJobDef == JobDefOf.LayDown &&
                            p.CurrentBed() != null &&
                            kitten.CanReach(p, PathEndMode.Touch, Danger.Some))
                .OrderBy(p => p.Position.DistanceToSquared(kitten.Position))
                .FirstOrDefault();
        }

        public override string CompInspectStringExtra()
        {
            return "Pillow Kitten coat: " + CoatPattern + "\n" + rjwStatus;
        }
    }
}

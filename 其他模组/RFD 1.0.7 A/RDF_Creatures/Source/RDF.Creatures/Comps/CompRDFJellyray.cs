using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RDF.Creatures
{
    public class CompProperties_RDFJellyray : CompProperties
    {
        public CompProperties_RDFJellyray()
        {
            compClass = typeof(CompRDFJellyray);
        }
    }

    /// <summary>
    /// Strict water-only baseline for the RDF Jellyray, with optional RJW intersex-tentacle
    /// compatibility so successful Jellyray x Jellyray mating can fertilize the normal egg layer.
    /// Native RimWorld water pathing remains authoritative; this comp prevents idle/wander
    /// behavior from deliberately choosing dry land and keeps the species in water whenever possible.
    /// </summary>
    public class CompRDFJellyray : ThingComp
    {
        private const int WaterSearchRadius = 45;
        private const int SchoolSearchRadius = 18;
        private const int SchoolRetryMinTicks = 3500;
        private const int SchoolRetryMaxTicks = 7000;
        private const int SchoolCooldownMinTicks = 10000;
        private const int SchoolCooldownMaxTicks = 18000;
        private const float SchoolAttemptChance = 0.55f;
        private string behaviorState = "aquatic";
        private string schoolState = "ready";
        private int nextSchoolAttemptTick;
        private string rjwStatus = "RJW anatomy: not checked yet";
        private Pawn Pawn => parent as Pawn;

        public override void PostPostMake()
        {
            base.PostPostMake();
            RefreshRJWIfPresent();
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            RefreshRJWIfPresent();
            if (!respawningAfterLoad && Find.TickManager != null)
                nextSchoolAttemptTick = Find.TickManager.TicksGame + Rand.RangeInclusive(SchoolRetryMinTicks, SchoolRetryMaxTicks);
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref behaviorState, "rdfJellyrayBehaviorState", "aquatic");
            Scribe_Values.Look(ref schoolState, "rdfJellyraySchoolState", "ready");
            Scribe_Values.Look(ref nextSchoolAttemptTick, "rdfJellyrayNextSchoolAttemptTick", 0);
        }

        public override void CompTickRare()
        {
            base.CompTickRare();
            RefreshRJWIfPresent();

            Pawn pawn = Pawn;
            if (pawn == null || !pawn.Spawned || pawn.Map == null || pawn.Dead || pawn.Downed || pawn.jobs == null)
                return;

            bool inWater = IsWater(pawn.Map, pawn.Position);
            if (!inWater)
            {
                behaviorState = "stranded on land";
                // v0.18b still does not auto-rescue a beached Jellyray.
                // The dedicated pawn-assisted Return to Water command remains the next pass.
                if (IsIdleWander(pawn))
                {
                    Job wait = JobMaker.MakeJob(JobDefOf.Wait);
                    wait.expiryInterval = 250;
                    pawn.jobs.TryTakeOrderedJob(wait, new JobTag?(JobTag.Misc), false);
                }
                return;
            }

            JobDef schoolDef = DefDatabase<JobDef>.GetNamedSilentFail("RDF_JellyraySchoolPlay");
            if (schoolDef != null && pawn.CurJobDef == schoolDef)
            {
                behaviorState = "schooling";
                schoolState = "playing with school";
                return;
            }

            IntVec3 dest = pawn.CurJob != null ? pawn.CurJob.targetA.Cell : IntVec3.Invalid;
            bool wanderingTowardLand = IsIdleWander(pawn) && dest.IsValid && !IsWater(pawn.Map, dest);
            if (!wanderingTowardLand)
            {
                behaviorState = "in water";
                TryStartSchooling(pawn, schoolDef);
                return;
            }

            IntVec3 waterCell = FindWaterCell(pawn);
            if (!waterCell.IsValid)
            {
                behaviorState = "no alternate water cell";
                return;
            }

            JobDef gotoDef = DefDatabase<JobDef>.GetNamedSilentFail("RDF_JellyrayStayInWater");
            if (gotoDef == null)
            {
                behaviorState = "water-only job unavailable";
                return;
            }

            Job job = JobMaker.MakeJob(gotoDef, waterCell);
            job.playerForced = false;
            job.expiryInterval = 6000;
            job.checkOverrideOnExpire = true;
            if (pawn.jobs.TryTakeOrderedJob(job, new JobTag?(JobTag.Misc), false))
                behaviorState = "redirecting wander through water";
        }

        private void TryStartSchooling(Pawn pawn, JobDef schoolDef)
        {
            if (schoolDef == null || !IsIdleEnoughForSchooling(pawn))
                return;

            int now = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            if (now < nextSchoolAttemptTick)
                return;

            if (Rand.Value > SchoolAttemptChance)
            {
                schoolState = "free swimming";
                nextSchoolAttemptTick = now + Rand.RangeInclusive(SchoolRetryMinTicks, SchoolRetryMaxTicks);
                return;
            }

            Pawn partner = FindSchoolPartner(pawn);
            if (partner == null)
            {
                schoolState = "no nearby school";
                nextSchoolAttemptTick = now + Rand.RangeInclusive(SchoolRetryMinTicks, SchoolRetryMaxTicks);
                return;
            }

            IntVec3 joinCell = FindSchoolJoinCell(pawn, partner);
            if (!joinCell.IsValid)
            {
                schoolState = "school unreachable";
                nextSchoolAttemptTick = now + Rand.RangeInclusive(SchoolRetryMinTicks, SchoolRetryMaxTicks);
                return;
            }

            Job job = JobMaker.MakeJob(schoolDef, partner, joinCell);
            job.playerForced = false;
            job.expiryInterval = 5000;
            job.checkOverrideOnExpire = true;

            if (pawn.jobs.TryTakeOrderedJob(job, new JobTag?(JobTag.Misc), false))
            {
                schoolState = "joining " + partner.LabelShortCap;
                nextSchoolAttemptTick = now + Rand.RangeInclusive(SchoolCooldownMinTicks, SchoolCooldownMaxTicks);
            }
            else
            {
                schoolState = "could not join school";
                nextSchoolAttemptTick = now + Rand.RangeInclusive(SchoolRetryMinTicks, SchoolRetryMaxTicks);
            }
        }

        private static bool IsIdleEnoughForSchooling(Pawn pawn)
        {
            if (pawn == null)
                return false;

            Job job = pawn.CurJob;
            if (job == null)
                return true;
            if (job.playerForced)
                return false;

            JobDef def = pawn.CurJobDef;
            if (def == null)
                return true;

            // Do not interrupt LayDown/rest or any purposeful job.
            return def == JobDefOf.Wait ||
                   def.defName == "Wander" ||
                   def.defName == "Wait_Wander";
        }

        private static Pawn FindSchoolPartner(Pawn pawn)
        {
            Map map = pawn?.Map;
            if (map == null)
                return null;

            List<Pawn> partners = map.mapPawns.AllPawnsSpawned
                .Where(p => p != null && p != pawn && !p.Dead && !p.Downed &&
                            p.def != null && p.def.defName == "RDF_Jellyray" &&
                            p.Position.DistanceToSquared(pawn.Position) <= SchoolSearchRadius * SchoolSearchRadius &&
                            IsWater(map, p.Position) &&
                            IsAvailableSchoolPartner(p) &&
                            pawn.CanReach(p, PathEndMode.Touch, Danger.Some))
                .OrderBy(p => p.Position.DistanceToSquared(pawn.Position))
                .Take(8)
                .ToList();

            if (partners.Count == 0)
                return null;

            return partners[Rand.Range(0, partners.Count)];
        }

        private static bool IsAvailableSchoolPartner(Pawn pawn)
        {
            if (pawn == null || pawn.Drafted)
                return false;

            Job job = pawn.CurJob;
            if (job == null)
                return true;
            if (job.playerForced)
                return false;

            JobDef def = pawn.CurJobDef;
            if (def == null)
                return true;

            return def == JobDefOf.Wait ||
                   def == JobDefOf.LayDown ||
                   def.defName == "Wander" ||
                   def.defName == "Wait_Wander" ||
                   def.defName == "RDF_JellyraySchoolPlay";
        }

        private static IntVec3 FindSchoolJoinCell(Pawn pawn, Pawn partner)
        {
            if (pawn?.Map == null || partner == null)
                return IntVec3.Invalid;

            Map map = pawn.Map;
            List<IntVec3> cells = GenRadial.RadialCellsAround(partner.Position, 4f, true)
                .Where(c => c.InBounds(map) && IsWater(map, c) && !c.Fogged(map))
                .Where(c => c.DistanceToSquared(partner.Position) >= 1 && c.DistanceToSquared(partner.Position) <= 16)
                .Where(c => pawn.CanReach(c, PathEndMode.OnCell, Danger.Some))
                .OrderBy(c => c.DistanceToSquared(pawn.Position))
                .Take(16)
                .ToList();

            if (cells.Count == 0)
                return IntVec3.Invalid;

            return cells[Rand.Range(0, Math.Min(cells.Count, 8))];
        }

        private static bool IsIdleWander(Pawn pawn)
        {
            Job job = pawn.CurJob;
            if (job == null)
                return true;
            if (job.playerForced)
                return false;

            JobDef def = pawn.CurJobDef;
            if (def == null)
                return true;

            return def == JobDefOf.Wait ||
                   def == JobDefOf.LayDown ||
                   def.defName == "Wander" ||
                   def.defName == "Wait_Wander";
        }

        private static IntVec3 FindWaterCell(Pawn pawn)
        {
            Map map = pawn.Map;
            if (map == null)
                return IntVec3.Invalid;

            List<IntVec3> cells = GenRadial.RadialCellsAround(pawn.Position, WaterSearchRadius, true)
                .Where(c => c.InBounds(map) && IsWater(map, c) && !c.Fogged(map))
                .Where(c => pawn.CanReach(c, PathEndMode.OnCell, Danger.Some))
                .OrderBy(c => c.DistanceToSquared(pawn.Position))
                .Take(50)
                .ToList();

            if (cells.Count == 0)
                return IntVec3.Invalid;

            int pool = Math.Min(cells.Count, 12);
            return cells[Rand.Range(0, pool)];
        }

        private static bool IsWater(Map map, IntVec3 cell)
        {
            if (map == null || !cell.IsValid || !cell.InBounds(map))
                return false;
            TerrainDef terrain = cell.GetTerrain(map);
            return terrain != null && terrain.IsWater;
        }

        public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
        {
            foreach (FloatMenuOption option in base.CompFloatMenuOptions(selPawn))
                yield return option;

            Pawn jellyray = Pawn;
            if (jellyray == null || !jellyray.Spawned || jellyray.Map == null || jellyray.Dead)
                yield break;

            if (jellyray.Faction != Faction.OfPlayer || IsWater(jellyray.Map, jellyray.Position))
                yield break;

            if (selPawn == null || !selPawn.Spawned || selPawn.Map != jellyray.Map ||
                selPawn.Dead || selPawn.Downed || selPawn.RaceProps == null ||
                !selPawn.RaceProps.Humanlike || selPawn.Faction != Faction.OfPlayer)
                yield break;

            const string label = "Return Jellyray to Water";
            JobDef rescueDef = DefDatabase<JobDef>.GetNamedSilentFail("RDF_ReturnJellyrayToWater");
            if (rescueDef == null)
            {
                yield return new FloatMenuOption(label + " (job unavailable)", null);
                yield break;
            }

            if (!selPawn.CanReach(jellyray, PathEndMode.Touch, Danger.Some))
            {
                yield return new FloatMenuOption(label + " (" + "NoPath".Translate() + ")", null);
                yield break;
            }

            if (!selPawn.CanReserve(jellyray, 1, -1, null, false))
            {
                yield return new FloatMenuOption(label + " (" + "Reserved".Translate() + ")", null);
                yield break;
            }

            IntVec3 waterCell = FindRescueWaterCell(selPawn, jellyray.Position);
            if (!waterCell.IsValid)
            {
                yield return new FloatMenuOption(label + " (no reachable water)", null);
                yield break;
            }

            yield return new FloatMenuOption(label, delegate
            {
                if (selPawn.jobs == null || jellyray.DestroyedOrNull())
                    return;

                Job job = JobMaker.MakeJob(rescueDef, jellyray, waterCell);
                job.playerForced = true;
                selPawn.jobs.TryTakeOrderedJob(job, new JobTag?(JobTag.Misc), false);
            });
        }

        private static IntVec3 FindRescueWaterCell(Pawn rescuer, IntVec3 origin)
        {
            Map map = rescuer?.Map;
            if (map == null)
                return IntVec3.Invalid;

            List<IntVec3> cells = GenRadial.RadialCellsAround(origin, WaterSearchRadius, true)
                .Where(c => c.InBounds(map) && IsWater(map, c) && !c.Fogged(map))
                .Where(c => rescuer.CanReach(c, PathEndMode.OnCell, Danger.Some))
                .OrderBy(c => c.DistanceToSquared(origin))
                .Take(60)
                .ToList();

            if (cells.Count == 0)
                return IntVec3.Invalid;

            int pool = Math.Min(cells.Count, 10);
            return cells[Rand.Range(0, pool)];
        }

        public void NotifySchoolingFinished(Pawn partner)
        {
            if (partner != null && !partner.DestroyedOrNull())
                schoolState = "played with " + partner.LabelShortCap;
            else
                schoolState = "schooling complete";

            behaviorState = "schooling / play";
            int now = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            nextSchoolAttemptTick = now + Rand.RangeInclusive(SchoolCooldownMinTicks, SchoolCooldownMaxTicks);
        }

        public void NotifySchoolingPartner(Pawn initiator)
        {
            if (initiator != null && !initiator.DestroyedOrNull() && IsIdleEnoughForSchooling(Pawn))
                schoolState = "schooling with " + initiator.LabelShortCap;
        }

        private void RefreshRJWIfPresent()
        {
            Pawn pawn = Pawn;
            if (pawn != null)
                rjwStatus = RDFRJWAnatomyUtility.EnsureJellyrayIntersexAnatomy(pawn);
        }

        public override string CompInspectStringExtra()
        {
            Pawn pawn = Pawn;
            if (pawn == null || !pawn.Spawned)
                return null;

            return "Jellyray behavior: " + behaviorState +
                   "\nSchooling: " + schoolState +
                   "\nBioluminescence: faint" +
                   "\n" + rjwStatus +
                   "\nReproduction: tentacle-compatible internal gel clutch; 1-3 eggs";
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RDF.Creatures
{
    public class CompProperties_RDFSiren : CompProperties
    {
        public CompProperties_RDFSiren()
        {
            compClass = typeof(CompRDFSiren);
        }
    }

    /// <summary>
    /// Persistent Siren variant + colony fishing + water-return behavior.
    /// v0.17b1 keeps the approved v0.17a1 rendering and aquatic land penalty intact.
    /// </summary>
    public class CompRDFSiren : ThingComp
    {
        private static readonly string[] Variants =
        {
            "RDFBlack",
            "SilverPink",
            "DeepPurple",
            "BubblegumPink"
        };

        private const int FishingSearchRadius = 45;
        private const int FishingRetryMinTicks = 2400;
        private const int FishingRetryMaxTicks = 7200;
        private const int FishingSuccessCooldownMinTicks = 18000;
        private const int FishingSuccessCooldownMaxTicks = 30000;
        private const float FishingSkipChanceWhenIdle = 0.55f;
        private const int WaterReturnSearchRadius = 60;

        private string textureVariantKey;
        private int nextFishingAttemptTick;
        private string fishingState = "idle";
        private string waterBehaviorState = "water preferred";
        private string rjwAnatomyFamilyKey;
        private string rjwStatus = "RJW anatomy: not checked yet";
        private Pawn lastSocialPawn;
        private int lastSocialTick = -1;

        private Pawn Pawn => parent as Pawn;

        public string TextureVariantKey
        {
            get
            {
                EnsureVariant();
                return textureVariantKey;
            }
        }

        public override void PostPostMake()
        {
            base.PostPostMake();
            EnsureVariant();
            EnsureRJWAnatomyFamily();
            RefreshRJWAnatomy();
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            EnsureVariant();
            EnsureRJWAnatomyFamily();
            RefreshRJWAnatomy();

            if (!respawningAfterLoad && Find.TickManager != null)
                nextFishingAttemptTick = Find.TickManager.TicksGame + Rand.RangeInclusive(FishingRetryMinTicks, FishingRetryMaxTicks);
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref textureVariantKey, "rdfSirenTextureVariant", null);
            Scribe_Values.Look(ref nextFishingAttemptTick, "rdfSirenNextFishingAttemptTick", 0);
            Scribe_Values.Look(ref fishingState, "rdfSirenFishingState", "idle");
            Scribe_Values.Look(ref waterBehaviorState, "rdfSirenWaterBehaviorState", "water preferred");
            Scribe_Values.Look(ref rjwAnatomyFamilyKey, "rdfSirenRJWAnatomyFamily", null);
            Scribe_References.Look(ref lastSocialPawn, "rdfSirenLastSocialPawn");
            Scribe_Values.Look(ref lastSocialTick, "rdfSirenLastSocialTick", -1);
        }

        public override void CompTickRare()
        {
            base.CompTickRare();

            // RJW sexualizes generated pawns in a PawnGenerator postfix, which can run after
            // our initial comp setup. Reassert the locked Siren anatomy here so RJW's random
            // initial assignment cannot leave the Siren without the intersex pair required by
            // RJW's native animal RMB interaction checks.
            EnsureRJWAnatomyFamily();
            RefreshRJWAnatomy();

            Pawn pawn = Pawn;
            if (pawn == null || !pawn.Spawned || pawn.Map == null || pawn.Dead || pawn.Downed || pawn.jobs == null)
                return;

            // Water preference applies to both wild and tamed Sirens. Migration onto land
            // remains possible, but an idle/wandering Siren should return to water instead
            // of treating dry land as an equally valid home area.
            if (TryCorrectIdleLandWandering(pawn))
                return;

            // Fishing is a colony utility behavior for tamed/player Sirens only.
            if (pawn.Faction == null || !pawn.Faction.IsPlayer)
            {
                fishingState = "wild";
                return;
            }

            JobDef rdfFishDef = DefDatabase<JobDef>.GetNamedSilentFail("RDF_SirenFish");
            if (rdfFishDef == null)
            {
                fishingState = "RDF fishing job unavailable";
                return;
            }

            if (pawn.Drafted)
                return;

            if (pawn.CurJobDef == rdfFishDef)
            {
                fishingState = "fishing";
                return;
            }

            if (!IsIdleEnoughForUtilityJob(pawn))
                return;

            int now = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            if (now < nextFishingAttemptTick)
                return;

            if (!ShouldAutonomouslyFish(pawn))
            {
                fishingState = "resting / socializing / wandering";
                nextFishingAttemptTick = now + Rand.RangeInclusive(FishingRetryMinTicks, FishingRetryMaxTicks);
                return;
            }

            IntVec3 fishingCell = FindFishingZoneCell(pawn);
            if (!fishingCell.IsValid)
            {
                fishingState = "no reachable fishing-zone water";
                nextFishingAttemptTick = now + Rand.RangeInclusive(FishingRetryMinTicks, FishingRetryMaxTicks);
                return;
            }

            Job job = JobMaker.MakeJob(rdfFishDef, fishingCell);
            job.playerForced = false;
            job.expiryInterval = 10000;
            job.checkOverrideOnExpire = true;

            if (pawn.jobs.TryTakeOrderedJob(job, new JobTag?(JobTag.Misc), false))
            {
                fishingState = "going fishing";
                waterBehaviorState = "using fishing zone";
                nextFishingAttemptTick = now + Rand.RangeInclusive(FishingSuccessCooldownMinTicks, FishingSuccessCooldownMaxTicks);
            }
            else
            {
                fishingState = "could not start RDF fishing job";
                nextFishingAttemptTick = now + Rand.RangeInclusive(FishingRetryMinTicks, FishingRetryMaxTicks);
            }
        }

        private static bool IsIdleEnoughForUtilityJob(Pawn pawn)
        {
            Job curJob = pawn.CurJob;
            if (curJob == null)
                return true;

            if (curJob.playerForced)
                return false;

            JobDef cur = pawn.CurJobDef;
            if (cur == null)
                return true;

            return cur == JobDefOf.Wait ||
                   cur.defName == "Wander" ||
                   cur.defName == "Wait_Wander";
        }

        private static bool ShouldAutonomouslyFish(Pawn pawn)
        {
            if (pawn == null || pawn.needs == null)
                return Rand.Value > FishingSkipChanceWhenIdle;

            Need_Rest rest = pawn.needs.rest;
            if (rest != null && rest.CurLevelPercentage < 0.72f)
                return false;

            Need_Food food = pawn.needs.food;
            if (food != null && food.CurLevelPercentage < 0.38f)
                return false;

            // Sirens should still enjoy ordinary idle / wander time even with a fishing zone present.
            // When fully free to choose, they only decide to fish some of the time.
            return Rand.Value > FishingSkipChanceWhenIdle;
        }

        private bool TryCorrectIdleLandWandering(Pawn pawn)
        {
            if (pawn.Drafted || !IsIdleEnoughForUtilityJob(pawn))
                return false;

            bool standingInWater = IsWater(pawn.Map, pawn.Position);
            IntVec3 currentDest = pawn.CurJob != null ? pawn.CurJob.targetA.Cell : IntVec3.Invalid;
            bool wanderingTowardLand = standingInWater &&
                                       pawn.CurJobDef != null &&
                                       (pawn.CurJobDef.defName == "Wander" || pawn.CurJobDef.defName == "Wait_Wander") &&
                                       currentDest.IsValid &&
                                       !IsWater(pawn.Map, currentDest);

            if (standingInWater && !wanderingTowardLand)
            {
                waterBehaviorState = "in water";
                return false;
            }

            IntVec3 waterCell = FindPreferredWaterCell(pawn);
            if (!waterCell.IsValid)
            {
                waterBehaviorState = "no reachable water";
                return false;
            }

            JobDef returnDef = DefDatabase<JobDef>.GetNamedSilentFail("RDF_SirenReturnToWater");
            if (returnDef == null)
            {
                waterBehaviorState = "return job unavailable";
                return false;
            }

            Job job = JobMaker.MakeJob(returnDef, waterCell);
            job.playerForced = false;
            job.expiryInterval = 10000;
            job.checkOverrideOnExpire = true;

            if (pawn.jobs.TryTakeOrderedJob(job, new JobTag?(JobTag.Misc), false))
            {
                waterBehaviorState = standingInWater ? "redirecting wander into water" : "returning to water";
                return true;
            }

            waterBehaviorState = "could not start water-return job";
            return false;
        }

        private static IntVec3 FindFishingZoneCell(Pawn siren)
        {
            Map map = siren.Map;
            if (map == null)
                return IntVec3.Invalid;

            List<IntVec3> candidates = RDFSirenFishingUtility.FishingZoneWaterCells(map)
                .Where(c => c.DistanceToSquared(siren.Position) <= FishingSearchRadius * FishingSearchRadius)
                .Where(c => siren.CanReach(c, PathEndMode.OnCell, Danger.Some))
                .OrderBy(c => c.DistanceToSquared(siren.Position))
                .Take(80)
                .ToList();

            if (candidates.Count == 0)
                return IntVec3.Invalid;

            int pool = Math.Min(candidates.Count, 20);
            return candidates[Rand.Range(0, pool)];
        }

        private static IntVec3 FindPreferredWaterCell(Pawn siren)
        {
            Map map = siren.Map;
            if (map == null)
                return IntVec3.Invalid;

            // Prefer the colony's fishing-zone water when present, because it is already
            // player-selected safe/useful aquatic space.
            List<IntVec3> zoneCells = RDFSirenFishingUtility.FishingZoneWaterCells(map)
                .Where(c => c.DistanceToSquared(siren.Position) <= WaterReturnSearchRadius * WaterReturnSearchRadius)
                .Where(c => siren.CanReach(c, PathEndMode.OnCell, Danger.Some))
                .OrderBy(c => c.DistanceToSquared(siren.Position))
                .ToList();

            if (zoneCells.Count > 0)
                return zoneCells[Math.Min(Rand.Range(0, Math.Min(zoneCells.Count, 12)), zoneCells.Count - 1)];

            List<IntVec3> waterCells = GenRadial.RadialCellsAround(siren.Position, WaterReturnSearchRadius, true)
                .Where(c => c.InBounds(map) && IsWater(map, c) && !c.Fogged(map))
                .Where(c => siren.CanReach(c, PathEndMode.OnCell, Danger.Some))
                .OrderBy(c => c.DistanceToSquared(siren.Position))
                .Take(60)
                .ToList();

            if (waterCells.Count == 0)
                return IntVec3.Invalid;

            int pool = Math.Min(waterCells.Count, 12);
            return waterCells[Rand.Range(0, pool)];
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

            Pawn siren = Pawn;
            if (siren == null || !siren.Spawned || siren.Map == null || siren.Dead || siren.Downed)
                yield break;

            if (selPawn == null || !selPawn.Spawned || selPawn.Map != siren.Map ||
                selPawn.Dead || selPawn.Downed || selPawn.RaceProps == null ||
                !selPawn.RaceProps.Humanlike || selPawn.Faction != Faction.OfPlayer)
                yield break;

            // Basic social interaction is currently intended for colony/tamed Sirens.
            if (siren.Faction != Faction.OfPlayer)
                yield break;

            const string label = "Chat with Siren";
            JobDef socialDef = DefDatabase<JobDef>.GetNamedSilentFail("RDF_SocializeWithSiren");
            if (socialDef == null)
            {
                yield return new FloatMenuOption(label + " (job unavailable)", null);
                yield break;
            }

            if (!selPawn.CanReach(siren, PathEndMode.Touch, Danger.Some))
            {
                yield return new FloatMenuOption(label + " (" + "NoPath".Translate() + ")", null);
                yield break;
            }

            if (!selPawn.CanReserve(siren, 1, -1, null, false))
            {
                yield return new FloatMenuOption(label + " (" + "Reserved".Translate() + ")", null);
                yield break;
            }

            yield return new FloatMenuOption(label, delegate
            {
                if (selPawn.jobs == null || siren.DestroyedOrNull())
                    return;

                Job job = JobMaker.MakeJob(socialDef, siren);
                job.playerForced = true;
                selPawn.jobs.TryTakeOrderedJob(job, new JobTag?(JobTag.Misc), false);
            });
        }

        public void NotifySocialized(Pawn colonist)
        {
            if (colonist == null || colonist.DestroyedOrNull())
                return;

            lastSocialPawn = colonist;
            lastSocialTick = Find.TickManager != null ? Find.TickManager.TicksGame : -1;

            CompRDFCreatureAffinity affinity = Pawn != null ? Pawn.TryGetComp<CompRDFCreatureAffinity>() : null;
            affinity?.RecordInteraction(colonist, 1f);

            // Repeated chats become the stronger familiar-Siren memory.
            string thought = affinity != null && affinity.FavoritePerson == colonist && affinity.Affinity >= 3f
                ? "RDF_RelaxedWithSiren"
                : "RDF_TalkedWithSiren";
            RDFCreatureThoughtUtility.TryGainMemory(colonist, thought, Pawn);
        }

        private void EnsureRJWAnatomyFamily()
        {
            if (string.IsNullOrEmpty(rjwAnatomyFamilyKey))
                rjwAnatomyFamilyKey = Rand.Bool ? "Horse" : "Dragon";
        }

        private void RefreshRJWAnatomy()
        {
            Pawn pawn = Pawn;
            if (pawn == null)
                return;

            EnsureRJWAnatomyFamily();
            rjwStatus = RDFRJWAnatomyUtility.EnsureSirenIntersexAnatomy(pawn, rjwAnatomyFamilyKey);
        }

        private void EnsureVariant()
        {
            if (string.IsNullOrEmpty(textureVariantKey))
                textureVariantKey = Variants.RandomElement();
        }

        public override string CompInspectStringExtra()
        {
            string fishing = string.IsNullOrEmpty(fishingState) ? "idle" : fishingState;
            string water = string.IsNullOrEmpty(waterBehaviorState) ? "water preferred" : waterBehaviorState;
            string social = lastSocialPawn != null && !lastSocialPawn.DestroyedOrNull()
                ? "last chatted with " + lastSocialPawn.LabelShortCap
                : "ready";

            return "Siren color: " + TextureVariantKey +
                   "\nFishing: " + fishing +
                   "\nWater behavior: " + water +
                   "\nSocial: " + social +
                   "\nRJW anatomy family: " + (string.IsNullOrEmpty(rjwAnatomyFamilyKey) ? "not rolled" : rjwAnatomyFamilyKey) +
                   "\n" + rjwStatus +
                   "\nReproduction: internal gel-egg fertilization; 1-3 egg cluster";
        }
    }
}

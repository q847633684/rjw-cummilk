using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RDF.Furniture
{
    [DefOf]
    public static class RDFLatexPoolDefOf
    {
        public static ThingDef RDF_LatexPool;
        public static JobDef RDF_UseLatexPool;
        public static JoyKindDef RDF_LatexImmersion;

        static RDFLatexPoolDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(RDFLatexPoolDefOf));
        }
    }

    // v0.16a functional pool.
    // DBH is used only as a behavioral reference: a large pass-through pool is
    // a shared recreation area, not a single reserved interaction spot.
    public class Building_LatexPool : Building, IThingHolder
    {
        public const int MaxSimultaneousUsers = 10;
        public const int SessionTicks = 4000;

        private ThingOwner<Thing> innerContainer;

        // Parallel lists map every stored apparel item to the exact pawn that
        // entered with it.  This lets several pawns use the same pool at once
        // without mixing their outfits.
        private List<string> storedApparelPawnIds = new List<string>();
        private List<Apparel> storedApparelItems = new List<Apparel>();

        private ThingOwner<Thing> InnerContainer
        {
            get
            {
                if (innerContainer == null)
                {
                    innerContainer = new ThingOwner<Thing>(this, LookMode.Deep, removeContentsIfDestroyed: false);
                }
                return innerContainer;
            }
        }

        public bool IsPowered
        {
            get
            {
                CompPowerTrader power = GetComp<CompPowerTrader>();
                return power == null || power.PowerOn;
            }
        }

        public bool CanUse(Pawn pawn)
        {
            return pawn != null
                && pawn.Spawned
                && !pawn.Dead
                && !pawn.Downed
                && pawn.RaceProps != null
                && pawn.RaceProps.Humanlike
                && IsPowered;
        }

        private bool IsPoolJobForThis(Pawn pawn)
        {
            if (pawn == null || pawn.CurJob == null || pawn.CurJob.def != RDFLatexPoolDefOf.RDF_UseLatexPool)
            {
                return false;
            }
            return pawn.CurJob.GetTarget(TargetIndex.A).Thing == this;
        }

        private int CountOtherPoolUsers(Pawn exceptPawn)
        {
            if (Map == null || Map.mapPawns == null)
            {
                return 0;
            }

            int count = 0;
            foreach (Pawn other in Map.mapPawns.AllPawnsSpawned)
            {
                if (other == exceptPawn)
                {
                    continue;
                }
                if (IsPoolJobForThis(other))
                {
                    count++;
                }
            }
            return count;
        }

        private bool CellClaimedByOtherPoolUser(IntVec3 cell, Pawn exceptPawn)
        {
            if (Map == null || Map.mapPawns == null)
            {
                return false;
            }

            foreach (Pawn other in Map.mapPawns.AllPawnsSpawned)
            {
                if (other == exceptPawn || !IsPoolJobForThis(other))
                {
                    continue;
                }

                LocalTargetInfo target = other.CurJob.GetTarget(TargetIndex.B);
                if (target.IsValid && target.Cell == cell)
                {
                    return true;
                }
            }
            return false;
        }

        private void GetAvailableInteriorCells(Pawn pawn, List<IntVec3> cells, bool includeCurrentCell)
        {
            cells.Clear();
            if (!CanUse(pawn) || Map == null)
            {
                return;
            }

            CellRect rect = GenAdj.OccupiedRect(this);

            // The visible outer tile is the pool rim.  Only the enclosed area is
            // used as a swimming destination.  Rotation is automatically handled
            // by the occupied rect.
            for (int x = rect.minX + 1; x <= rect.maxX - 1; x++)
            {
                for (int z = rect.minZ + 1; z <= rect.maxZ - 1; z++)
                {
                    IntVec3 cell = new IntVec3(x, 0, z);
                    if (!cell.InBounds(Map) || !cell.Walkable(Map))
                    {
                        continue;
                    }
                    if (!includeCurrentCell && cell == pawn.Position)
                    {
                        continue;
                    }
                    if (CellClaimedByOtherPoolUser(cell, pawn))
                    {
                        continue;
                    }
                    if (!pawn.CanReach(cell, PathEndMode.OnCell, Danger.Some))
                    {
                        continue;
                    }
                    cells.Add(cell);
                }
            }
        }

        public bool TryFindUseCell(Pawn pawn, out IntVec3 result)
        {
            result = IntVec3.Invalid;
            if (!CanUse(pawn) || CountOtherPoolUsers(pawn) >= MaxSimultaneousUsers)
            {
                return false;
            }

            List<IntVec3> cells = new List<IntVec3>();
            GetAvailableInteriorCells(pawn, cells, true);
            if (cells.Count == 0)
            {
                return false;
            }

            float bestDistance = 999999f;
            for (int i = 0; i < cells.Count; i++)
            {
                float distance = pawn.Position.DistanceToSquared(cells[i]);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    result = cells[i];
                }
            }
            return result.IsValid;
        }

        // Used while the delayed swim toil is running.  The pawn periodically
        // claims a different free interior cell and physically paths to it.
        public bool TryFindNextSwimCell(Pawn pawn, out IntVec3 result)
        {
            result = IntVec3.Invalid;
            if (!CanUse(pawn))
            {
                return false;
            }

            List<IntVec3> cells = new List<IntVec3>();
            GetAvailableInteriorCells(pawn, cells, false);
            if (cells.Count == 0)
            {
                return false;
            }

            result = cells[Rand.RangeInclusive(0, cells.Count - 1)];
            return result.IsValid;
        }

        private string PawnKey(Pawn pawn)
        {
            return pawn == null ? null : pawn.GetUniqueLoadID();
        }

        private bool HasStoredApparelForPawn(Pawn pawn)
        {
            string key = PawnKey(pawn);
            if (string.IsNullOrEmpty(key) || storedApparelPawnIds == null)
            {
                return false;
            }
            return storedApparelPawnIds.Contains(key);
        }

        public bool StripApparelForPawn(Pawn pawn)
        {
            if (pawn == null || pawn.apparel == null || pawn.apparel.WornApparel == null)
            {
                return true;
            }

            // Avoid double stripping if a save/load or a modded job restart
            // reaches the preparation toil twice.
            if (HasStoredApparelForPawn(pawn))
            {
                return true;
            }

            if (storedApparelPawnIds == null)
            {
                storedApparelPawnIds = new List<string>();
            }
            if (storedApparelItems == null)
            {
                storedApparelItems = new List<Apparel>();
            }

            string key = PawnKey(pawn);
            List<Apparel> worn = new List<Apparel>();
            for (int i = 0; i < pawn.apparel.WornApparel.Count; i++)
            {
                Apparel apparel = pawn.apparel.WornApparel[i];
                if (apparel != null)
                {
                    worn.Add(apparel);
                }
            }

            for (int i = 0; i < worn.Count; i++)
            {
                Apparel apparel = worn[i];
                pawn.apparel.Remove(apparel);

                if (!InnerContainer.TryAdd(apparel))
                {
                    // Never destroy an outfit if another mod blocks the transfer.
                    pawn.apparel.Wear(apparel, false);
                    RestoreApparelForPawn(pawn);
                    return false;
                }

                storedApparelPawnIds.Add(key);
                storedApparelItems.Add(apparel);
            }

            if (pawn.Drawer != null && pawn.Drawer.renderer != null)
            {
                pawn.Drawer.renderer.SetAllGraphicsDirty();
            }
            return true;
        }

        public void RestoreApparelForPawn(Pawn pawn)
        {
            if (pawn == null || pawn.apparel == null || storedApparelPawnIds == null || storedApparelItems == null)
            {
                return;
            }

            string key = PawnKey(pawn);
            int max = storedApparelItems.Count;
            if (storedApparelPawnIds.Count < max)
            {
                max = storedApparelPawnIds.Count;
            }

            for (int i = max - 1; i >= 0; i--)
            {
                if (storedApparelPawnIds[i] != key)
                {
                    continue;
                }

                Apparel apparel = storedApparelItems[i];
                storedApparelPawnIds.RemoveAt(i);
                storedApparelItems.RemoveAt(i);

                if (apparel == null)
                {
                    continue;
                }

                Thing taken = InnerContainer.Take(apparel);
                Apparel toWear = taken as Apparel;
                if (toWear == null)
                {
                    continue;
                }

                try
                {
                    pawn.apparel.Wear(toWear, false);
                }
                catch
                {
                    // Preserve the exact original item even if another mod makes
                    // it temporarily impossible to wear when the session ends.
                    if (pawn.Spawned && pawn.Map != null)
                    {
                        GenPlace.TryPlaceThing(toWear, pawn.Position, pawn.Map, ThingPlaceMode.Near);
                    }
                    else
                    {
                        InnerContainer.TryAdd(toWear);
                        storedApparelPawnIds.Add(key);
                        storedApparelItems.Add(toWear);
                    }
                }
            }

            if (pawn.Drawer != null && pawn.Drawer.renderer != null)
            {
                pawn.Drawer.renderer.SetAllGraphicsDirty();
            }
        }

        public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn selPawn)
        {
            foreach (FloatMenuOption option in base.GetFloatMenuOptions(selPawn))
            {
                yield return option;
            }

            if (selPawn == null || selPawn.RaceProps == null || !selPawn.RaceProps.Humanlike)
            {
                yield break;
            }

            if (!IsPowered)
            {
                yield return new FloatMenuOption("Swim in liquid latex pool (no power)", null);
                yield break;
            }

            IntVec3 useCell;
            if (!TryFindUseCell(selPawn, out useCell))
            {
                yield return new FloatMenuOption("Swim in liquid latex pool (no free pool space)", null);
                yield break;
            }

            IntVec3 capturedCell = useCell;
            yield return new FloatMenuOption(
                "Swim in liquid latex pool",
                delegate
                {
                    Job job = JobMaker.MakeJob(RDFLatexPoolDefOf.RDF_UseLatexPool, this);
                    job.targetB = capturedCell;
                    selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                });
        }

        public override string GetInspectString()
        {
            string text = base.GetInspectString();
            if (!string.IsNullOrEmpty(text))
            {
                text += "\n";
            }

            text += IsPowered ? "Latex pool: ready" : "Latex pool: unpowered";
            text += "\nCapacity: up to " + MaxSimultaneousUsers.ToString() + " simultaneous swimmers";
            return text;
        }

        public ThingOwner GetDirectlyHeldThings()
        {
            return InnerContainer;
        }

        public void GetChildHolders(List<IThingHolder> outChildren)
        {
            ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref storedApparelPawnIds, "rdfPoolStoredApparelPawnIds", LookMode.Value);
            Scribe_Collections.Look(ref storedApparelItems, "rdfPoolStoredApparelItems", LookMode.Reference);
            Scribe_Deep.Look(ref innerContainer, "rdfPoolInnerContainer", this);

            if (storedApparelPawnIds == null)
            {
                storedApparelPawnIds = new List<string>();
            }
            if (storedApparelItems == null)
            {
                storedApparelItems = new List<Apparel>();
            }
            if (innerContainer == null)
            {
                innerContainer = new ThingOwner<Thing>(this, LookMode.Deep, removeContentsIfDestroyed: false);
            }
        }
    }

    public class JoyGiver_LatexPool : JoyGiver
    {
        public override Job TryGiveJob(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null || pawn.RaceProps == null || !pawn.RaceProps.Humanlike)
            {
                return null;
            }

            List<Thing> pools = pawn.Map.listerThings.ThingsOfDef(RDFLatexPoolDefOf.RDF_LatexPool);
            if (pools == null || pools.Count == 0)
            {
                return null;
            }

            Building_LatexPool bestPool = null;
            IntVec3 bestCell = IntVec3.Invalid;
            float bestDistance = 999999f;

            for (int i = 0; i < pools.Count; i++)
            {
                Building_LatexPool pool = pools[i] as Building_LatexPool;
                if (pool == null || !pool.CanUse(pawn))
                {
                    continue;
                }

                IntVec3 cell;
                if (!pool.TryFindUseCell(pawn, out cell))
                {
                    continue;
                }

                float distance = pawn.Position.DistanceToSquared(cell);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestPool = pool;
                    bestCell = cell;
                }
            }

            if (bestPool == null || !bestCell.IsValid)
            {
                return null;
            }

            Job job = JobMaker.MakeJob(RDFLatexPoolDefOf.RDF_UseLatexPool, bestPool);
            job.targetB = bestCell;
            return job;
        }
    }

    public class JobDriver_UseLatexPool : JobDriver
    {
        private int nextMoveTick;
        private int swimStartTick = -1;

        private Building_LatexPool Pool
        {
            get { return job.GetTarget(TargetIndex.A).Thing as Building_LatexPool; }
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            // Important: do NOT reserve Target A (the pool building).  Reserving
            // the shared building made the v0.16 baseline behave as a one-user
            // interaction and could displace the previous swimmer.  Individual
            // pool jobs claim their current interior destination through target B.
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOn(delegate
            {
                Building_LatexPool pool = Pool;
                return pool == null || !pool.IsPowered;
            });

            AddFinishAction(delegate
            {
                // Odyssey uses Job.swimming as the canonical swimming state.
                // Clearing it here returns the pawn to normal rendering as soon
                // as the RDF pool session ends or is interrupted.
                job.swimming = false;
                job.locomotionUrgency = LocomotionUrgency.Walk;

                Building_LatexPool pool = Pool;
                if (pool != null)
                {
                    // Clothing restoration belongs in the finish action so it
                    // still happens when a swim is interrupted. Coating layers
                    // are granted only by the normal-completion toil below.
                    pool.RestoreApparelForPawn(pawn);
                }
            });

            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);

            Toil prepare = ToilMaker.MakeToil("RDF_PrepareForLatexPool");
            prepare.initAction = delegate
            {
                Building_LatexPool pool = Pool;
                if (pool == null || !pool.StripApparelForPawn(pawn))
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                // Exact Odyssey visual state: Pawn.Swimming is driven by
                // CurJob.swimming. Vanilla rendering then hides the humanlike
                // body and lowers the head/hair to the waterline without any
                // custom PawnRenderTree node.
                job.swimming = true;
                job.locomotionUrgency = LocomotionUrgency.Walk;
                if (pawn.mindState != null)
                {
                    pawn.mindState.lastSwamTick = GenTicks.TicksGame;
                }

                swimStartTick = Find.TickManager.TicksGame;
                nextMoveTick = Find.TickManager.TicksGame + Rand.RangeInclusive(180, 360);
            };
            prepare.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return prepare;

            Toil swim = ToilMaker.MakeToil("RDF_SwimInLatexPool");
            swim.defaultCompleteMode = ToilCompleteMode.Delay;
            swim.defaultDuration = Building_LatexPool.SessionTicks;
            swim.socialMode = RandomSocialMode.Normal;
            swim.tickAction = delegate
            {
                Building_LatexPool pool = Pool;
                if (pool == null)
                {
                    return;
                }

                // Keep Odyssey's swimming state active while the pawn moves
                // between RDF interior cells. Unlike vanilla GoSwimming we do
                // not test TerrainDef.IsWater because the pool is a building.
                job.swimming = true;
                if (pawn.mindState != null)
                {
                    pawn.mindState.lastSwamTick = GenTicks.TicksGame;
                }

                if (pawn.needs != null && pawn.needs.joy != null)
                {
                    float joyFactor = pool.GetStatValue(StatDefOf.JoyGainFactor);
                    pawn.needs.joy.GainJoy(0.00030f * joyFactor, RDFLatexPoolDefOf.RDF_LatexImmersion);
                }

                int now = Find.TickManager.TicksGame;
                if (now >= nextMoveTick)
                {
                    IntVec3 nextCell;
                    if (pool.TryFindNextSwimCell(pawn, out nextCell))
                    {
                        // target B acts as this swimmer's live cell claim. Other
                        // pool users therefore select a different destination.
                        job.targetB = nextCell;
                        if (pawn.pather != null)
                        {
                            pawn.pather.StartPath(nextCell, PathEndMode.OnCell);
                        }
                    }
                    nextMoveTick = now + Rand.RangeInclusive(180, 360);
                }
            };
            yield return swim;

            // Only a genuinely completed swimming session grants coating.
            // A full session applies exactly two of the fifteen coating stages
            // (capped at 15/15) and can create the coating on a clean pawn.
            // Pool coating does not modify the Coating Arc cooldown.
            Toil applyPoolCoating = ToilMaker.MakeToil("RDF_ApplyLatexPoolCoating");
            applyPoolCoating.initAction = delegate
            {
                if (RDFLatexCoatingUtility.ApplyPoolStages(pawn, RDFLatexCoatingUtility.PoolStagesPerCompletedSession))
                {
                    RDFLatexCoatingMoodUtility.ApplyMemory(pawn, LatexCoatingMoodContext.PoolSwim);
                    int stage = RDFLatexCoatingUtility.CoverageStage(pawn);
                    Messages.Message("Latex pool applied two coating layers. Coverage is now stage " + stage.ToString() + "/15.", pawn, MessageTypeDefOf.PositiveEvent, false);
                }
            };
            applyPoolCoating.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return applyPoolCoating;
        }
    }
}

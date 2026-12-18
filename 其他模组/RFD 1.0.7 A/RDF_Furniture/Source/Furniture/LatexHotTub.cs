using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RDF.Furniture
{
    [DefOf]
    public static class RDFLatexHotTubDefOf
    {
        public static ThingDef RDF_LatexHotTub;
        public static JobDef RDF_UseLatexHotTub;

        static RDFLatexHotTubDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(RDFLatexHotTubDefOf));
        }
    }

    // RDF latex hot tub, based on the Dubs Bad Hygiene hot-tub recreation pattern:
    // 2x2, two simultaneous users, 4000-tick recreation session. The RDF version
    // remains standalone and uses the existing RDF coating/apparel systems.
    public class Building_LatexHotTub : Building, IThingHolder
    {
        public const int MaxSimultaneousUsers = 2;
        public const int SessionTicks = 4000;
        public const int CoatingStagesPerCompletedSession = 1;

        private ThingOwner<Thing> innerContainer;
        private List<string> storedApparelPawnIds = new List<string>();
        private List<Apparel> storedApparelItems = new List<Apparel>();

        // Favorite-color liquid state. The first pawn who actually starts soaking
        // sets the liquid color; it remains until the final active user leaves.
        private bool liquidColorAssigned;
        private Color assignedLiquidColor = RDFLatexCoatingRenderUtility.FallbackPurple;
        private List<string> activeLiquidUserPawnIds = new List<string>();
        private Graphic cachedLiquidGraphic;
        private Color cachedLiquidGraphicColor;
        private int lastLiquidDrawFrame = -1;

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

        public bool PawnLikesAutonomousUse(Pawn pawn)
        {
            return RDFLatexCoatingMoodUtility.GetDisposition(pawn) == LatexCoatingDisposition.Positive;
        }

        private bool IsHotTubJobForThis(Pawn pawn)
        {
            if (pawn == null || pawn.CurJob == null || pawn.CurJob.def != RDFLatexHotTubDefOf.RDF_UseLatexHotTub)
            {
                return false;
            }
            return pawn.CurJob.GetTarget(TargetIndex.A).Thing == this;
        }

        // DBH 1.6 hot-tub placement pattern: two bed-style slots inside the 2x2
        // footprint. This is the same BedUtility slot calculation used by
        // DubsBadHygiene.Building_HotTub.GetSleepingSlotPos().
        public IntVec3 GetSleepingSlotPos(int index)
        {
            return BedUtility.GetSleepingSlotPos(index, Position, Rotation, def.size);
        }

        public Pawn GetCurOccupant(int slotIndex)
        {
            if (!Spawned || Map == null)
            {
                return null;
            }

            IntVec3 cell = GetSleepingSlotPos(slotIndex);
            List<Thing> things = Map.thingGrid.ThingsListAt(cell);
            for (int i = 0; i < things.Count; i++)
            {
                Pawn other = things[i] as Pawn;
                if (other == null || other.CurJob == null || other.jobs == null)
                {
                    continue;
                }

                if (other.jobs.posture == PawnPosture.LayingInBed && IsHotTubJobForThis(other))
                {
                    return other;
                }
            }

            return null;
        }

        // Mirrors DBH JobDriver_UseHotTub.GetBedSleepingSlotPosFor(): keep an
        // existing user in their current slot, otherwise take the first free
        // slot, with slot 0 as a final fallback.
        public IntVec3 GetSleepingSlotPosFor(Pawn pawn)
        {
            for (int i = 0; i < MaxSimultaneousUsers; i++)
            {
                Pawn occupant = GetCurOccupant(i);
                if (occupant == pawn)
                {
                    return GetSleepingSlotPos(i);
                }
            }

            for (int i = 0; i < MaxSimultaneousUsers; i++)
            {
                if (GetCurOccupant(i) == null)
                {
                    return GetSleepingSlotPos(i);
                }
            }

            return GetSleepingSlotPos(0);
        }

        public bool TryFindUseCell(Pawn pawn, out IntVec3 result)
        {
            result = IntVec3.Invalid;
            if (!CanUse(pawn) || Map == null)
            {
                return false;
            }

            int occupied = 0;
            for (int i = 0; i < MaxSimultaneousUsers; i++)
            {
                Pawn occupant = GetCurOccupant(i);
                if (occupant != null && occupant != pawn)
                {
                    occupied++;
                }
            }
            if (occupied >= MaxSimultaneousUsers)
            {
                return false;
            }

            IntVec3 slot = GetSleepingSlotPosFor(pawn);
            if (!slot.InBounds(Map) || !slot.Walkable(Map) || !pawn.CanReach(slot, PathEndMode.OnCell, Danger.Some))
            {
                return false;
            }

            result = slot;
            return true;
        }

        private static readonly Color DefaultTubPink = new Color(0.93f, 0.28f, 0.63f, 1f);

        private Color CurrentLiquidColor
        {
            get
            {
                Color color = liquidColorAssigned ? assignedLiquidColor : DefaultTubPink;
                color.a = 1f;
                return color;
            }
        }

        public void RegisterLiquidUser(Pawn pawn)
        {
            string key = PawnKey(pawn);
            if (string.IsNullOrEmpty(key))
            {
                return;
            }
            if (activeLiquidUserPawnIds == null)
            {
                activeLiquidUserPawnIds = new List<string>();
            }
            if (activeLiquidUserPawnIds.Contains(key))
            {
                return;
            }

            if (activeLiquidUserPawnIds.Count == 0 || !liquidColorAssigned)
            {
                assignedLiquidColor = RDFLatexCoatingRenderUtility.CoatingColor(pawn);
                assignedLiquidColor.a = 1f;
                liquidColorAssigned = true;
                cachedLiquidGraphic = null;
            }
            activeLiquidUserPawnIds.Add(key);
        }

        public void UnregisterLiquidUser(Pawn pawn)
        {
            string key = PawnKey(pawn);
            if (activeLiquidUserPawnIds != null && !string.IsNullOrEmpty(key))
            {
                activeLiquidUserPawnIds.Remove(key);
            }

            if (activeLiquidUserPawnIds == null || activeLiquidUserPawnIds.Count == 0)
            {
                liquidColorAssigned = false;
                assignedLiquidColor = RDFLatexCoatingRenderUtility.FallbackPurple;
                cachedLiquidGraphic = null;
            }
        }

        private Graphic LiquidGraphic
        {
            get
            {
                Color color = CurrentLiquidColor;
                if (cachedLiquidGraphic == null || cachedLiquidGraphicColor != color)
                {
                    cachedLiquidGraphicColor = color;
                    cachedLiquidGraphic = GraphicDatabase.Get<Graphic_Single>(
                        "RDF/Recreation/LatexHotTub_Liquid",
                        ShaderTypeDefOf.Transparent.Shader,
                        def.graphicData.drawSize,
                        color);
                }
                return cachedLiquidGraphic;
            }
        }

        public override void DynamicDrawPhaseAt(DrawPhase drawPhase, Vector3 drawLoc, bool flip = false)
        {
            base.DynamicDrawPhaseAt(drawPhase, drawLoc, flip);

            if (!liquidColorAssigned || lastLiquidDrawFrame == Time.frameCount)
            {
                return;
            }
            lastLiquidDrawFrame = Time.frameCount;

            Graphic liquid = LiquidGraphic;
            if (liquid == null)
            {
                return;
            }

            // Draw just above the static tub graphic but still below the pawn altitude.
            Vector3 loc = drawLoc;
            loc.y += 0.006f;
            liquid.Draw(loc, Rot4.North, this);
        }

        private string PawnKey(Pawn pawn)
        {
            return pawn == null ? null : pawn.GetUniqueLoadID();
        }

        private bool HasStoredApparelForPawn(Pawn pawn)
        {
            string key = PawnKey(pawn);
            return !string.IsNullOrEmpty(key)
                && storedApparelPawnIds != null
                && storedApparelPawnIds.Contains(key);
        }

        public bool StripApparelForPawn(Pawn pawn)
        {
            if (pawn == null || pawn.apparel == null || pawn.apparel.WornApparel == null)
            {
                return true;
            }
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
                yield return new FloatMenuOption("Relax in RDF latex hot tub (no power)", null);
                yield break;
            }

            IntVec3 useCell;
            if (!TryFindUseCell(selPawn, out useCell))
            {
                yield return new FloatMenuOption("Relax in RDF latex hot tub (no free seat)", null);
                yield break;
            }

            IntVec3 capturedCell = useCell;
            yield return new FloatMenuOption(
                "Relax in RDF latex hot tub",
                delegate
                {
                    Job job = JobMaker.MakeJob(RDFLatexHotTubDefOf.RDF_UseLatexHotTub, this);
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
            text += IsPowered ? "Latex hot tub: bubbling" : "Latex hot tub: unpowered";
            text += "\nCapacity: 2";
            text += "\nCompleted soak: +1 coating layer";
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
            Scribe_Collections.Look(ref storedApparelPawnIds, "rdfHotTubStoredApparelPawnIds", LookMode.Value);
            Scribe_Collections.Look(ref storedApparelItems, "rdfHotTubStoredApparelItems", LookMode.Reference);
            Scribe_Deep.Look(ref innerContainer, "rdfHotTubInnerContainer", this);
            Scribe_Values.Look(ref liquidColorAssigned, "rdfHotTubLiquidColorAssigned", false);
            float liquidR = assignedLiquidColor.r;
            float liquidG = assignedLiquidColor.g;
            float liquidB = assignedLiquidColor.b;
            Scribe_Values.Look(ref liquidR, "rdfHotTubLiquidR", RDFLatexCoatingRenderUtility.FallbackPurple.r);
            Scribe_Values.Look(ref liquidG, "rdfHotTubLiquidG", RDFLatexCoatingRenderUtility.FallbackPurple.g);
            Scribe_Values.Look(ref liquidB, "rdfHotTubLiquidB", RDFLatexCoatingRenderUtility.FallbackPurple.b);
            Scribe_Collections.Look(ref activeLiquidUserPawnIds, "rdfHotTubActiveLiquidUsers", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                assignedLiquidColor = new Color(liquidR, liquidG, liquidB, 1f);
                cachedLiquidGraphic = null;
            }

            if (storedApparelPawnIds == null)
            {
                storedApparelPawnIds = new List<string>();
            }
            if (storedApparelItems == null)
            {
                storedApparelItems = new List<Apparel>();
            }
            if (activeLiquidUserPawnIds == null)
            {
                activeLiquidUserPawnIds = new List<string>();
            }
            if (innerContainer == null)
            {
                innerContainer = new ThingOwner<Thing>(this, LookMode.Deep, removeContentsIfDestroyed: false);
            }
        }
    }

    public class JoyGiver_LatexHotTub : JoyGiver
    {
        public override Job TryGiveJob(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null || pawn.RaceProps == null || !pawn.RaceProps.Humanlike)
            {
                return null;
            }

            List<Thing> tubs = pawn.Map.listerThings.ThingsOfDef(RDFLatexHotTubDefOf.RDF_LatexHotTub);
            if (tubs == null || tubs.Count == 0)
            {
                return null;
            }

            Building_LatexHotTub bestTub = null;
            IntVec3 bestCell = IntVec3.Invalid;
            float bestDistance = 999999f;

            for (int i = 0; i < tubs.Count; i++)
            {
                Building_LatexHotTub tub = tubs[i] as Building_LatexHotTub;
                if (tub == null || !tub.CanUse(pawn) || !tub.PawnLikesAutonomousUse(pawn))
                {
                    continue;
                }

                IntVec3 cell;
                if (!tub.TryFindUseCell(pawn, out cell))
                {
                    continue;
                }

                float distance = pawn.Position.DistanceToSquared(cell);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestTub = tub;
                    bestCell = cell;
                }
            }

            if (bestTub == null || !bestCell.IsValid)
            {
                return null;
            }

            Job job = JobMaker.MakeJob(RDFLatexHotTubDefOf.RDF_UseLatexHotTub, bestTub);
            job.targetB = bestCell;
            return job;
        }
    }

    public class JobDriver_UseLatexHotTub : JobDriver
    {
        private Building_LatexHotTub HotTub
        {
            get { return job.GetTarget(TargetIndex.A).Thing as Building_LatexHotTub; }
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            // DBH JobDriver_UseHotTub reserves the shared tub target using the
            // job's joyMaxParticipants value. RDF mirrors that with 2 users.
            int maxParticipants = job.def.joyMaxParticipants > 0 ? job.def.joyMaxParticipants : Building_LatexHotTub.MaxSimultaneousUsers;
            return pawn.Reserve(job.targetA, job, maxParticipants, 0, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOn(delegate
            {
                Building_LatexHotTub tub = HotTub;
                return tub == null || !tub.IsPowered;
            });

            AddFinishAction(delegate
            {
                job.swimming = false;
                if (pawn != null && pawn.jobs != null)
                {
                    pawn.jobs.posture = PawnPosture.Standing;
                }
                Building_LatexHotTub tub = HotTub;
                if (tub != null)
                {
                    tub.UnregisterLiquidUser(pawn);
                    tub.RestoreApparelForPawn(pawn);
                }
            });

            // DBH first approaches the hot tub, then moves into a bed-style
            // sleeping slot calculated from the 2x2 building footprint.
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch);

            Toil chooseSlot = ToilMaker.MakeToil("RDF_ChooseDBHHotTubSlot");
            chooseSlot.initAction = delegate
            {
                Building_LatexHotTub tub = HotTub;
                if (tub == null)
                {
                    pawn.jobs.EndCurrentJob(JobCondition.Incompletable, true, true);
                    return;
                }
                job.targetB = tub.GetSleepingSlotPosFor(pawn);
            };
            chooseSlot.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return chooseSlot;

            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);

            Toil prepare = ToilMaker.MakeToil("RDF_PrepareForLatexHotTub");
            prepare.initAction = delegate
            {
                Building_LatexHotTub tub = HotTub;
                if (tub == null || !tub.StripApparelForPawn(pawn))
                {
                    pawn.jobs.EndCurrentJob(JobCondition.Incompletable, true, true);
                    return;
                }

                tub.RegisterLiquidUser(pawn);

                // DBH hot-tub occupants use LayingInBed posture at the two
                // BedUtility slots. Do not use job.swimming here: that was what
                // reduced RDF occupants to displaced swimming heads.
                job.swimming = false;
                if (pawn.pather != null)
                {
                    pawn.pather.StopDead();
                }
                if (pawn.jobs != null)
                {
                    pawn.jobs.posture = PawnPosture.LayingInBed;
                }
                pawn.Rotation = Rot4.South;
            };
            prepare.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return prepare;

            Toil soak = ToilMaker.MakeToil("RDF_RelaxInLatexHotTub");
            soak.defaultCompleteMode = ToilCompleteMode.Delay;
            soak.defaultDuration = Building_LatexHotTub.SessionTicks;
            soak.socialMode = RandomSocialMode.Normal;
            soak.tickAction = delegate
            {
                Building_LatexHotTub tub = HotTub;
                if (tub == null)
                {
                    return;
                }

                job.swimming = false;
                if (pawn.pather != null)
                {
                    pawn.pather.StopDead();
                }
                if (pawn.jobs != null)
                {
                    pawn.jobs.posture = PawnPosture.LayingInBed;
                }
                pawn.Rotation = Rot4.South;

                // If another user somehow claimed this slot during approach,
                // follow DBH's intent and move to the currently free slot.
                IntVec3 desiredSlot = tub.GetSleepingSlotPosFor(pawn);
                if (pawn.Position != desiredSlot && desiredSlot.InBounds(pawn.Map))
                {
                    pawn.Position = desiredSlot;
                }

                if (pawn.needs != null && pawn.needs.joy != null)
                {
                    float joyFactor = tub.GetStatValue(StatDefOf.JoyGainFactor);
                    pawn.needs.joy.GainJoy(0.00034f * joyFactor, RDFLatexPoolDefOf.RDF_LatexImmersion);
                }
            };
            yield return soak;

            Toil applyCoating = ToilMaker.MakeToil("RDF_ApplyLatexHotTubCoating");
            applyCoating.initAction = delegate
            {
                int before = RDFLatexCoatingUtility.CoverageStage(pawn);
                if (before >= RDFLatexCoatingUtility.MaxStages)
                {
                    return;
                }

                if (RDFLatexCoatingUtility.ApplyPoolStages(pawn, Building_LatexHotTub.CoatingStagesPerCompletedSession))
                {
                    RDFLatexCoatingMoodUtility.ApplyMemory(pawn, LatexCoatingMoodContext.PoolSwim);
                    int stage = RDFLatexCoatingUtility.CoverageStage(pawn);
                    Messages.Message("Latex hot tub applied one coating layer. Coverage is now stage " + stage.ToString() + "/15.", pawn, MessageTypeDefOf.PositiveEvent, false);
                }
            };
            applyCoating.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return applyCoating;
        }
    }
}

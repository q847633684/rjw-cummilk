using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RDF.Furniture
{
    /// <summary>
    /// Enemy-only RDF capture trap.
    ///
    /// The class deliberately derives from vanilla Building_Trap so hostile pawns use
    /// RimWorld's normal trap-knowledge/path-cost rules.  Pawns that know about player
    /// traps avoid it exactly like a vanilla trap; pawns that do not know about it do
    /// not receive a custom RDF visibility/pathing exception.
    ///
    /// v0.20a is mechanics-first.  It captures one adult hostile humanlike, holds the
    /// real pawn in the sinkhole cell, and builds Binding Rubber from 1/15 to 15/15.
    /// Onahole stimulation is intentionally deferred to the next pass.
    /// </summary>
    [StaticConstructorOnStartup]
    public class Building_RDFCaptureSinkhole : Building_Trap, IThingHolder
    {
        private Pawn occupant;
        private int nextBindingTick;
        private ThingOwner<Thing> storedApparel;

        public static bool OnaholeIntegrationLoaded = false;

        private const int BindingIntervalTicks = 300;
        private const float MaxBindingSeverity = 15f;

        private static readonly Vector2 OpenDrawSize = new Vector2(1.55f, 2.35f);
        private static readonly Vector2 FrontDrawSize = new Vector2(1.55f, 2.35f);

        private Graphic openGraphic;
        private Graphic frontGraphic;
        private Material frontOverlayMaterial;
        private int lastFrontOverlayFrame = -1;

        private static Graphic[] sinkholeVaginalMachineFrames;
        private static Graphic[] sinkholeAnalMachineFrames;
        private static JobDef cachedCapturedJobDef;
        private static JobDef cachedOnaholeCapturedJobDef;

        public Pawn Occupant
        {
            get { return occupant; }
        }

        public override bool ShouldShowTrapDamageStat
        {
            get { return false; }
        }

        public bool IsOccupied
        {
            get { return occupant != null && !occupant.Dead; }
        }

        private ThingOwner<Thing> StoredApparel
        {
            get
            {
                if (storedApparel == null)
                {
                    storedApparel = new ThingOwner<Thing>(this, LookMode.Deep, removeContentsIfDestroyed: false);
                }
                return storedApparel;
            }
        }

        private HediffDef BindingRubberDef
        {
            get { return RDFBindingRubberRenderUtility.Def; }
        }

        private JobDef CapturedJobDef
        {
            get
            {
                if (cachedCapturedJobDef == null) cachedCapturedJobDef = DefDatabase<JobDef>.GetNamedSilentFail("RDF_CapturedInSinkhole");
                return cachedCapturedJobDef;
            }
        }

        private JobDef OnaholeCapturedJobDef
        {
            get
            {
                if (cachedOnaholeCapturedJobDef == null) cachedOnaholeCapturedJobDef = DefDatabase<JobDef>.GetNamedSilentFail("RDF_BeOnaholeSinkhole");
                return cachedOnaholeCapturedJobDef;
            }
        }

        public bool UsesOnaholeOccupantFlow
        {
            get
            {
                return OnaholeIntegrationLoaded && OnaholeCapturedJobDef != null;
            }
        }

        public bool IsLiveOnaholeUser(Pawn p)
        {
            return p != null && p == occupant && Spawned && p.Spawned && p.Map == Map;
        }

        public Vector3 GetNativeOnaholeDrawPos(Vector3 normalPawnDrawPos)
        {
            Vector3 result = normalPawnDrawPos;
            Vector3 center = DrawPos;
            result.x = center.x;
            result.z = center.z - 1.02f;
            result.y = normalPawnDrawPos.y;
            return result;
        }

        public void DrawNativeOnaholeAfterPawn(Vector3 pawnDrawLoc, Vector3 vaginalOffset,
            Vector2 vaginalScale, Vector3 analOffset, Vector2 analScale)
        {
            if (!IsOccupied || occupant == null || occupant != Occupant)
            {
                return;
            }

            if (lastFrontOverlayFrame == Time.frameCount)
            {
                return;
            }
            lastFrontOverlayFrame = Time.frameCount;

            DrawOnaholeMachineAnimations(pawnDrawLoc, vaginalOffset, vaginalScale, analOffset, analScale);

            // Re-anchor the front cover at the surface while the pawn is visually shifted deeper below.
            Vector3 overlayLoc = DrawPos;
            overlayLoc.y = pawnDrawLoc.y + 0.065f;
            DrawFrontOverlay(overlayLoc);
        }


        private int CurrentMachineFrame
        {
            get
            {
                int frame = Mathf.FloorToInt(Find.TickManager.TicksGame * (16f / 60f)) % 16;
                return frame < 0 ? 0 : frame;
            }
        }

        private static Graphic GetMachineFrame(bool vaginal, int frame, Vector2 drawSize)
        {
            Graphic[] cache = vaginal ? sinkholeVaginalMachineFrames : sinkholeAnalMachineFrames;
            if (cache == null)
            {
                cache = new Graphic[16];
                if (vaginal)
                    sinkholeVaginalMachineFrames = cache;
                else
                    sinkholeAnalMachineFrames = cache;
            }

            frame = Mathf.Clamp(frame, 0, 15);
            if (cache[frame] == null)
            {
                string prefix = vaginal
                    ? "RDF/Recreation/CubeMachines/Vaginal_"
                    : "RDF/Recreation/CubeMachines/Anal_";
                string suffix = frame < 10 ? "0" + frame.ToString() : frame.ToString();
                cache[frame] = GraphicDatabase.Get<Graphic_Single>(
                    prefix + suffix,
                    ShaderTypeDefOf.Transparent.Shader,
                    drawSize,
                    Color.white);
            }
            return cache[frame];
        }

        private void DrawOnaholeMachineAnimations(Vector3 drawLoc, Vector3 vaginalOffset,
            Vector2 vaginalScale, Vector3 analOffset, Vector2 analScale)
        {
            if (!UsesOnaholeOccupantFlow || occupant == null || occupant.CurJobDef != OnaholeCapturedJobDef)
            {
                return;
            }

            int frame = CurrentMachineFrame;

            Vector3 analLoc = drawLoc + analOffset;
            analLoc.y += 0.031f;
            GetMachineFrame(false, frame, analScale).Draw(analLoc, Rot4.North, this);

            Vector3 vaginalLoc = drawLoc + vaginalOffset;
            vaginalLoc.y += 0.033f;
            GetMachineFrame(true, (frame + 8) % 16, vaginalScale).Draw(vaginalLoc, Rot4.North, this);
        }

        private Graphic OpenGraphic
        {
            get
            {
                if (openGraphic == null)
                {
                    openGraphic = GraphicDatabase.Get<Graphic_Single>(
                        "RDF/Security/CaptureSinkhole_Open",
                        ShaderTypeDefOf.Transparent.Shader,
                        OpenDrawSize,
                        Color.white);
                }
                return openGraphic;
            }
        }

        private Graphic FrontGraphic
        {
            get
            {
                if (frontGraphic == null)
                {
                    frontGraphic = GraphicDatabase.Get<Graphic_Single>(
                        "RDF/Security/CaptureSinkhole_Front",
                        ShaderTypeDefOf.Transparent.Shader,
                        FrontDrawSize,
                        Color.white);
                }
                return frontGraphic;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref occupant, "rdfSinkholeOccupant");
            Scribe_Values.Look(ref nextBindingTick, "rdfSinkholeNextBindingTick", 0);
            Scribe_Deep.Look(ref storedApparel, "rdfSinkholeStoredApparel", this);
            if (storedApparel == null)
            {
                storedApparel = new ThingOwner<Thing>(this, LookMode.Deep, removeContentsIfDestroyed: false);
            }
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            if (nextBindingTick <= 0)
            {
                nextBindingTick = Find.TickManager.TicksGame + BindingIntervalTicks;
            }
        }

        protected override float SpringChance(Pawn p)
        {
            // This is the only trigger-policy change.  The actual trap knowledge,
            // visibility and path-cost behavior remains vanilla Building_Trap.
            if (!IsEligibleEnemy(p) || IsOccupied)
            {
                return 0f;
            }
            return base.SpringChance(p);
        }

        protected override void SpringSub(Pawn p)
        {
            if (!IsEligibleEnemy(p) || IsOccupied)
            {
                return;
            }

            occupant = p;
            nextBindingTick = Find.TickManager.TicksGame + BindingIntervalTicks;

            StripPawnGearIntoTrap(p);
            EnsureBindingRubber(p, 1f);
            StartCapturedJob(p);

        }

        protected override void Tick()
        {
            base.Tick();

            if (!IsOccupied)
            {
                if (occupant != null && (occupant.Dead || !occupant.Spawned))
                {
                    occupant = null;
                }
                return;
            }

            // Do not automatically clear containment when the final Binding Rubber
            // stage downs the pawn. RimWorld can briefly change pawn state during
            // the downing transition; the trap must continue owning the captive.
            if (!occupant.Spawned || occupant.Map != Map)
            {
                return;
            }

            // Keep the captured pawn centered in the simulated underground cell.
            if (occupant.Position != Position)
            {
                occupant.Position = Position;
            }
            occupant.Rotation = Rot4.South;

            if (!occupant.Dead
                && occupant.CurJobDef != CapturedJobDef
                && occupant.CurJobDef != OnaholeCapturedJobDef)
            {
                EnsureCapturedJob(occupant);
            }

            int now = Find.TickManager.TicksGame;
            if (now >= nextBindingTick)
            {
                nextBindingTick = now + BindingIntervalTicks;
                AddBindingStage(occupant);
            }
        }

        private bool IsEligibleEnemy(Pawn p)
        {
            if (p == null || p.Dead || p.Downed || p.RaceProps == null || !p.RaceProps.Humanlike)
            {
                return false;
            }
            if ((p.DevelopmentalStage & DevelopmentalStage.Adult) == 0)
            {
                return false;
            }
            if (Faction == null)
            {
                return false;
            }

            if (p.Faction != null)
            {
                return p.Faction.HostileTo(Faction);
            }

            // Factionless humanlikes are normally not considered enemies.  Only an
            // actually aggressive mental-state pawn is accepted here.
            return p.InAggroMentalState;
        }

        private JobDef DesiredOccupantJobDef(Pawn p)
        {
            if (p == null) return CapturedJobDef;
            HediffDef binding = BindingRubberDef;
            Hediff current = binding == null || p.health == null ? null : p.health.hediffSet.GetFirstHediffOfDef(binding);
            if (UsesOnaholeOccupantFlow && current != null && current.Severity >= MaxBindingSeverity)
            {
                return OnaholeCapturedJobDef ?? CapturedJobDef;
            }
            return CapturedJobDef;
        }

        private void StartCapturedJob(Pawn p)
        {
            JobDef def = DesiredOccupantJobDef(p);
            if (p == null || p.Downed || p.jobs == null || def == null)
            {
                return;
            }

            Job job = JobMaker.MakeJob(def, p, this);
            p.jobs.StartJob(job, JobCondition.InterruptForced, continueSleeping: true);
        }

        private void EnsureCapturedJob(Pawn p)
        {
            JobDef def = DesiredOccupantJobDef(p);
            if (p == null || p.jobs == null || def == null)
            {
                return;
            }

            if (p.CurJobDef != def)
            {
                StartCapturedJob(p);
            }
        }

        private bool StripPawnGearIntoTrap(Pawn pawn)
        {
            if (pawn == null)
            {
                return true;
            }

            if (pawn.apparel != null && pawn.apparel.WornApparel != null)
            {
                List<Apparel> worn = new List<Apparel>();
                for (int i = 0; i < pawn.apparel.WornApparel.Count; i++)
                {
                    Apparel apparel = pawn.apparel.WornApparel[i];
                    if (apparel != null) worn.Add(apparel);
                }

                for (int i = 0; i < worn.Count; i++)
                {
                    Apparel apparel = worn[i];
                    pawn.apparel.Remove(apparel);
                    if (!StoredApparel.TryAdd(apparel))
                    {
                        pawn.apparel.Wear(apparel, false);
                        return false;
                    }
                }
            }

            // Store the exact equipped weapon as well. The capture trap is meant
            // to disarm its victim, and the original Thing is preserved rather
            // than recreated so quality/modded state is not lost.
            if (pawn.equipment != null && pawn.equipment.Primary != null)
            {
                ThingWithComps weapon = pawn.equipment.Primary;
                if (!pawn.equipment.TryTransferEquipmentToContainer(weapon, StoredApparel))
                {
                    return false;
                }
            }

            if (pawn.Drawer != null && pawn.Drawer.renderer != null)
            {
                pawn.Drawer.renderer.SetAllGraphicsDirty();
            }
            return true;
        }

        private void DropStoredGear(Pawn pawn)
        {
            Map map = Map;
            IntVec3 dropCell = pawn != null && pawn.Spawned ? pawn.Position : Position;
            if (map == null) return;

            for (int i = StoredApparel.Count - 1; i >= 0; i--)
            {
                Thing thing = StoredApparel[i];
                if (thing == null) continue;
                Thing taken = StoredApparel.Take(thing);
                if (taken != null)
                {
                    GenPlace.TryPlaceThing(taken, dropCell, map, ThingPlaceMode.Near);
                }
            }
        }

        private void EnsureBindingRubber(Pawn p, float minimumSeverity)
        {
            HediffDef def = BindingRubberDef;
            if (p == null || p.health == null || def == null)
            {
                return;
            }

            Hediff hediff = p.health.hediffSet.GetFirstHediffOfDef(def);
            if (hediff == null)
            {
                hediff = HediffMaker.MakeHediff(def, p);
                hediff.Severity = Mathf.Clamp(minimumSeverity, 1f, MaxBindingSeverity);
                p.health.AddHediff(hediff);
            }
            else if (hediff.Severity < minimumSeverity)
            {
                hediff.Severity = minimumSeverity;
            }

            RDFBindingRubberRenderUtility.InvalidateStageCache(p);
            MarkPawnGraphicsDirty(p);
        }

        private void AddBindingStage(Pawn p)
        {
            HediffDef def = BindingRubberDef;
            if (p == null || p.health == null || def == null)
            {
                return;
            }

            Hediff hediff = p.health.hediffSet.GetFirstHediffOfDef(def);
            if (hediff == null)
            {
                EnsureBindingRubber(p, 1f);
                return;
            }

            float oldSeverity = hediff.Severity;
            hediff.Severity = Mathf.Min(MaxBindingSeverity, hediff.Severity + 1f);
            if (Math.Abs(oldSeverity - hediff.Severity) > 0.001f)
            {
                RDFBindingRubberRenderUtility.InvalidateStageCache(p);
                MarkPawnGraphicsDirty(p);
                EnsureCapturedJob(p);
            }
        }

        private void MarkPawnGraphicsDirty(Pawn p)
        {
            if (p == null)
            {
                return;
            }
            PortraitsCache.SetDirty(p);
            GlobalTextureAtlasManager.TryMarkPawnFrameSetDirty(p);
        }

        public void ReleaseOccupant(bool emergency)
        {
            Pawn p = occupant;
            occupant = null;

            if (p == null)
            {
                return;
            }

            // Binding Rubber intentionally persists after release. It is a physical
            // cocoon-style restraint and is removed only by the medical operation.
            // Fully clear the held job/posture so a partial-stage release immediately
            // returns to normal AI/pathing instead of remaining in the sinkhole state.
            if (p.jobs != null)
            {
                if (p.CurJobDef == CapturedJobDef || p.CurJobDef == OnaholeCapturedJobDef)
                {
                    p.jobs.EndCurrentJob(JobCondition.InterruptForced, true, true);
                }
                p.jobs.posture = PawnPosture.Standing;
            }

            Map map = Map;
            if (map != null && p.Spawned && p.Map == map)
            {
                IntVec3 releaseCell;
                if (!RCellFinder.TryFindRandomCellNearWith(Position, c => c.InBounds(map) && c.Standable(map) && c != Position, map, out releaseCell, 2))
                {
                    releaseCell = Position;
                }
                p.Position = releaseCell;
                p.Rotation = Rot4.South;
            }

            DropStoredGear(p);
            MarkPawnGraphicsDirty(p);
        }

        public bool IsCurrentOccupant(Pawn p)
        {
            return p != null && p == occupant && Spawned && p.Spawned && p.Map == Map;
        }

        public override string GetInspectString()
        {
            string text = base.GetInspectString();
            if (!IsOccupied)
            {
                return string.IsNullOrEmpty(text) ? "Armed — enemy-only trigger" : text + "\nArmed — enemy-only trigger";
            }

            HediffDef binding = BindingRubberDef;
            Hediff h = binding == null ? null : occupant.health.hediffSet.GetFirstHediffOfDef(binding);
            int stage = h == null ? 0 : Mathf.Clamp(Mathf.FloorToInt(h.Severity), 0, 15);
            string state = "Captured: " + occupant.LabelShortCap + "\nBinding Rubber: " + stage + "/15";
            return string.IsNullOrEmpty(text) ? state : text + "\n" + state;
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo gizmo in base.GetGizmos())
            {
                yield return gizmo;
            }

            if (Faction == Faction.OfPlayer && IsOccupied)
            {
                Command_Action release = new Command_Action();
                release.defaultLabel = "Release captured pawn";
                release.defaultDesc = "Open the RDF capture sinkhole. Binding Rubber remains on the pawn and must be removed surgically.";
                release.action = delegate { ReleaseOccupant(false); };
                yield return release;
            }
        }

        public ThingOwner GetDirectlyHeldThings()
        {
            return StoredApparel;
        }

        public void GetChildHolders(List<IThingHolder> outChildren)
        {
            ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            if (Spawned && occupant != null)
            {
                ReleaseOccupant(true);
            }
            else if (Spawned && StoredApparel.Count > 0)
            {
                DropStoredGear(null);
            }
            base.DeSpawn(mode);
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            if (!IsOccupied)
            {
                base.DrawAt(drawLoc, flip);
                return;
            }

            // Draw a fake deep shaft below the surface tile while the actual trap
            // logic still occupies one normal cell. The ring remains visually at
            // the surface; the shaft extends below and the occupant is rendered
            // deeper through the optional Onahole-style DrawPos redirect.
            Vector3 backLoc = drawLoc;
            backLoc.z -= 0.54f;
            backLoc.y -= 0.18f;
            OpenGraphic.Draw(backLoc, Rot4.North, this);
        }

        private Material FrontOverlayMaterial
        {
            get
            {
                if (frontOverlayMaterial == null)
                {
                    frontOverlayMaterial = MaterialPool.MatFrom(
                        "RDF/Security/CaptureSinkhole_Front",
                        ShaderDatabase.TransparentPostLight);
                    frontOverlayMaterial.renderQueue = 4035;
                }
                return frontOverlayMaterial;
            }
        }

        private void DrawFrontOverlay(Vector3 drawLoc)
        {
            Material material = FrontOverlayMaterial;
            if (material == null) return;

            Vector3 loc = drawLoc;
            loc.y += 0.010f;
            loc.z -= 0.58f;
            Vector3 scale = new Vector3(1.82f, 1f, 2.36f);
            Matrix4x4 matrix = Matrix4x4.TRS(loc, Quaternion.identity, scale);
            Graphics.DrawMesh(MeshPool.plane10, matrix, material, 0);
        }

        public override void DynamicDrawPhaseAt(DrawPhase drawPhase, Vector3 drawLoc, bool flip = false)
        {
            base.DynamicDrawPhaseAt(drawPhase, drawLoc, flip);
            if (!IsOccupied || lastFrontOverlayFrame == Time.frameCount) return;
            if (UsesOnaholeOccupantFlow && occupant != null && occupant.CurJobDef == OnaholeCapturedJobDef) return;
            lastFrontOverlayFrame = Time.frameCount;
            DrawFrontOverlay(drawLoc);
        }
    }

    public static class RDFCaptureSinkholeUtility
    {
        public static Building_RDFCaptureSinkhole TrapForCurrentOccupant(Pawn pawn)
        {
            if (pawn == null || !pawn.Spawned || pawn.Map == null)
            {
                return null;
            }

            // Every live sinkhole occupant receives Binding Rubber at capture time.
            // This cheap cached check prevents global ThreatDisabled/TakeDamage hooks
            // from touching the map-cell Thing list for ordinary pawns.
            if (RDFBindingRubberRenderUtility.Stage(pawn) <= 0)
            {
                return null;
            }

            List<Thing> things = pawn.Position.GetThingList(pawn.Map);
            for (int i = 0; i < things.Count; i++)
            {
                Building_RDFCaptureSinkhole trap = things[i] as Building_RDFCaptureSinkhole;
                if (trap != null && trap.IsCurrentOccupant(pawn))
                {
                    return trap;
                }
            }
            return null;
        }
    }

    public class Hediff_BindingRubber : HediffWithComps
    {
        private void InterruptCombat()
        {
            Pawn p = pawn;
            if (p == null || p.Dead || p.jobs == null) return;

            JobDef cur = p.CurJobDef;
            bool combatJob = cur == JobDefOf.AttackMelee || cur == JobDefOf.AttackStatic || cur == JobDefOf.Wait_Combat;
            if (!combatJob && p.CurJob != null && p.CurJob.verbToUse != null)
            {
                combatJob = true;
            }
            if (combatJob)
            {
                // Do not cancel the whole attack job while the pawn is still pathing.
                // That previously froze released hostile pawns because their AI kept
                // receiving a combat job and losing it before they could take a step.
                // Once movement stops and an attack would actually be performed, cancel
                // the busy stance/job so Binding Rubber still forbids melee and shooting.
                if (p.pather != null && p.pather.Moving)
                {
                    return;
                }
                if (p.stances != null) p.stances.CancelBusyStanceHard();
                p.jobs.EndCurrentJob(JobCondition.InterruptForced);
            }
        }

        public override void PostTick()
        {
            base.PostTick();
            InterruptCombat();
        }

        public override void PostTickInterval(int delta)
        {
            base.PostTickInterval(delta);
            InterruptCombat();
        }

        public override void PostRemoved()
        {
            RDFBindingRubberRenderUtility.InvalidateStageCache(pawn);
            base.PostRemoved();
        }
    }

    public class JobDriver_RDFCapturedInSinkhole : JobDriver
    {
        private Building_RDFCaptureSinkhole Trap
        {
            get
            {
                if (job == null) return null;
                Building_RDFCaptureSinkhole trap = job.GetTarget(TargetIndex.B).Thing as Building_RDFCaptureSinkhole;
                if (trap == null) trap = job.GetTarget(TargetIndex.A).Thing as Building_RDFCaptureSinkhole;
                return trap;
            }
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.AddEndCondition(delegate
            {
                Building_RDFCaptureSinkhole trap = Trap;
                if (trap == null || !trap.Spawned || !trap.IsCurrentOccupant(pawn))
                {
                    return JobCondition.Succeeded;
                }
                return JobCondition.Ongoing;
            });

            this.AddFinishAction(delegate(JobCondition condition)
            {
                // Never remove Binding Rubber from a job cleanup path. The Hediff
                // persists outside the trap until the medical removal operation.
                if (pawn != null && pawn.jobs != null)
                {
                    pawn.jobs.posture = PawnPosture.Standing;
                }
            });

            Toil held = ToilMaker.MakeToil("RDF_CapturedInSinkhole");
            held.defaultCompleteMode = ToilCompleteMode.Never;
            held.handlingFacing = true;
            held.socialMode = RandomSocialMode.Off;
            held.initAction = delegate
            {
                if (pawn.pather != null) pawn.pather.StopDead();
                pawn.Rotation = Rot4.South;
                Building_RDFCaptureSinkhole trap = Trap;
                if (trap != null && trap.Spawned) pawn.Position = trap.Position;
            };
            held.tickAction = delegate
            {
                Building_RDFCaptureSinkhole trap = Trap;
                if (trap == null || !trap.Spawned || !trap.IsCurrentOccupant(pawn))
                {
                    ReadyForNextToil();
                    return;
                }
                if (pawn.pather != null) pawn.pather.StopDead();
                if (pawn.Position != trap.Position) pawn.Position = trap.Position;
                pawn.Rotation = Rot4.South;
            };
            yield return held;
        }
    }
}

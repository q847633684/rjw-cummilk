using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RDF.Furniture
{
    [DefOf]
    public static class RDFDisplayPodDefOf
    {
        public static ThingDef RDF_DisplayPod;
        public static JobDef RDF_UseDisplayPod;
        public static JoyKindDef RDF_DisplayRelaxation;

        static RDFDisplayPodDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(RDFDisplayPodDefOf));
        }
    }

    public enum DisplayPodVisualState
    {
        Ready,
        Loading,
        Displaying,
        Resting,
        Unpowered
    }

    // v0.19c: Onahole-inspired real-pawn occupant architecture without
    // importing Onahole's sexual mechanics. One real spawned pawn remains on the
    // pass-through pod cell under a persistent reserved job. The building owns the
    // visual state and safe cleanup, while normal RimWorld pawn rendering remains
    // active for compatibility with custom races and Facial Animation.
    [StaticConstructorOnStartup]
    public class Building_DisplayPod : Building, IThingHolder
    {
        // Set only by the conditional Onahole integration DLL. Persistent mode
        // can therefore gain the full Onahole path without making Furniture
        // hard-depend on RJW/Onahole.
        public static bool OnaholeIntegrationLoaded = false;
        // v0.19c keeps the original 6000-tick session as the Standard mode,
        // while allowing the player to choose a shorter or longer showcase cycle.
        public const int ShortSessionTicks = 4000;
        public const int SessionTicks = 6000;
        public const int LongSessionTicks = 10000;
        public const int LoadingTicks = 240;
        public const int DoorClosingEndTick = 540;

        private Pawn activeUser;
        private Pawn liveOnaholeOccupant;
        private ThingOwner<Thing> persistentApparelContainer;
        private int sessionTicks;
        private int durationMode = 1;
        private bool persistentDisplay;
        private bool vaginalMachineEnabled = true;
        private bool analMachineEnabled = true;
        private int reliefAnimationTicks;
        private bool allowAnyExternalOnaholeUser = true;
        private List<string> explicitlyAllowedExternalUserIds = new List<string>();
        private int lastOverlayDrawFrame = -1;
        private int nativeOverlayFrame = -1;

        private static Material loadingOverlayMaterial;
        private static Material activeOverlayMaterial;
        private static Material restingOverlayMaterial;
        private static Material unpoweredOverlayMaterial;
        private static Material frontOverlayMaterial;
        private static Graphic[] pistonCrossSectionFrames;
        private static Graphic vaginaCrossSectionBackground;
        private static Graphic anusCrossSectionBackground;
        private static Texture2D vaginalMachineIcon;
        private static Texture2D analMachineIcon;

        public Pawn ActiveUser
        {
            get { return activeUser; }
        }

        public bool OnaholeBridgeReady
        {
            get { return OnaholeIntegrationLoaded; }
        }

        public bool IsLiveOnaholeUser(Pawn pawn)
        {
            return pawn != null && liveOnaholeOccupant == pawn && activeUser == pawn;
        }

        public bool VaginalMachineEnabled
        {
            get { return vaginalMachineEnabled; }
        }

        public bool AnalMachineEnabled
        {
            get { return analMachineEnabled; }
        }

        public int CurrentSessionTicks
        {
            get { return sessionTicks; }
        }

        public int ConfiguredSessionTicks
        {
            get
            {
                if (durationMode <= 0)
                {
                    return ShortSessionTicks;
                }
                if (durationMode >= 2)
                {
                    return LongSessionTicks;
                }
                return SessionTicks;
            }
        }

        public bool PersistentDisplay
        {
            get { return persistentDisplay; }
        }

        public int ConfiguredRestingStartTick
        {
            get
            {
                int tick = (ConfiguredSessionTicks * 7) / 10;
                if (tick <= DoorClosingEndTick)
                {
                    tick = DoorClosingEndTick + 1;
                }
                return tick;
            }
        }

        private string DurationLabel
        {
            get
            {
                if (durationMode <= 0)
                {
                    return "Short";
                }
                if (durationMode >= 2)
                {
                    return "Long";
                }
                return "Standard";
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

        private bool JobTargetsThisPod(Pawn pawn)
        {
            if (pawn == null || pawn.CurJob == null || pawn.CurJob.def == null)
            {
                return false;
            }
            if (pawn.CurJob.def == RDFDisplayPodDefOf.RDF_UseDisplayPod)
            {
                return pawn.CurJob.GetTarget(TargetIndex.A).Thing == this;
            }
            if (pawn.CurJob.def.defName == "RDF_BeOnaholeDisplayPod"
                || pawn.CurJob.def.defName == "BeOnahole")
            {
                return pawn.CurJob.GetTarget(TargetIndex.B).Thing == this;
            }
            return false;
        }

        private bool IsAdultHumanlike(Pawn pawn)
        {
            return pawn != null
                && pawn.RaceProps != null
                && pawn.RaceProps.Humanlike
                && (pawn.DevelopmentalStage & DevelopmentalStage.Adult) != 0;
        }

        private string PermissionKey(Pawn pawn)
        {
            return pawn == null ? null : pawn.GetUniqueLoadID();
        }

        public bool IsEligibleExternalOnaholeUser(Pawn pawn)
        {
            return IsAdultHumanlike(pawn) && !pawn.Dead && pawn.Faction == Faction.OfPlayer
                && !pawn.IsPrisonerOfColony;
        }

        public bool AllowAnyExternalOnaholeUser
        {
            get { return allowAnyExternalOnaholeUser; }
            set { allowAnyExternalOnaholeUser = value; }
        }

        public bool IsExplicitlyAllowedExternalUser(Pawn pawn)
        {
            string key = PermissionKey(pawn);
            return key != null && explicitlyAllowedExternalUserIds != null
                && explicitlyAllowedExternalUserIds.Contains(key);
        }

        public void SetExplicitlyAllowedExternalUser(Pawn pawn, bool allowed)
        {
            string key = PermissionKey(pawn);
            if (key == null)
            {
                return;
            }
            if (explicitlyAllowedExternalUserIds == null)
            {
                explicitlyAllowedExternalUserIds = new List<string>();
            }
            if (allowed)
            {
                if (!explicitlyAllowedExternalUserIds.Contains(key))
                {
                    explicitlyAllowedExternalUserIds.Add(key);
                }
            }
            else
            {
                explicitlyAllowedExternalUserIds.Remove(key);
            }
        }

        public bool IsExternalOnaholeUserAllowed(Pawn pawn)
        {
            if (!IsEligibleExternalOnaholeUser(pawn))
            {
                return false;
            }
            return allowAnyExternalOnaholeUser || IsExplicitlyAllowedExternalUser(pawn);
        }

        public List<Pawn> ExternalAllowedMenuCandidates()
        {
            List<Pawn> result = new List<Pawn>();
            if (Map == null || Map.mapPawns == null)
            {
                return result;
            }
            foreach (Pawn pawn in Map.mapPawns.AllPawnsSpawned)
            {
                if (IsEligibleExternalOnaholeUser(pawn))
                {
                    result.Add(pawn);
                }
            }
            result.Sort(delegate(Pawn a, Pawn b)
            {
                return string.Compare(a.LabelShort, b.LabelShort, System.StringComparison.OrdinalIgnoreCase);
            });
            return result;
        }

        public bool CanExternalOnaholeUse(Pawn user, Pawn targetPawn)
        {
            if (!OnaholeBridgeReady || !persistentDisplay || !Spawned || !IsPowered)
            {
                return false;
            }
            if (user == null || targetPawn == null || user == targetPawn
                || !IsExternalOnaholeUserAllowed(user))
            {
                return false;
            }
            if (activeUser != targetPawn || liveOnaholeOccupant != targetPawn)
            {
                return false;
            }
            if (user.Dead || user.Downed || targetPawn.Dead || targetPawn.Downed
                || !user.Spawned || !targetPawn.Spawned || user.Map != Map || targetPawn.Map != Map)
            {
                return false;
            }
            return JobTargetsThisPod(targetPawn);
        }

        public bool BeginExternalOnaholeUse(Pawn user)
        {
            Pawn targetPawn = activeUser;
            if (!CanExternalOnaholeUse(user, targetPawn))
            {
                return false;
            }
            JobDef useOnahole = DefDatabase<JobDef>.GetNamedSilentFail("RDF_UseOnaholeDisplayPod");
            if (useOnahole == null)
            {
                return false;
            }
            Job job = JobMaker.MakeJob(useOnahole, targetPawn, this);
            user.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            return true;
        }

        public bool TryStartPersistentOnahole(Pawn pawn)
        {
            if (!persistentDisplay || !OnaholeBridgeReady || pawn == null || activeUser != pawn)
            {
                return false;
            }
            JobDef beOnahole = DefDatabase<JobDef>.GetNamedSilentFail("RDF_BeOnaholeDisplayPod");
            if (beOnahole == null)
            {
                return false;
            }
            liveOnaholeOccupant = pawn;
            pawn.Position = Position;
            pawn.Rotation = Rot4.South;
            pawn.jobs.ClearQueuedJobs();
            Job onaholeJob = JobMaker.MakeJob(beOnahole, null, this);
            pawn.jobs.StartJob(onaholeJob, JobCondition.InterruptForced, continueSleeping: true);
            pawn.jobs.ClearQueuedJobs();
            return true;
        }

        public void NotifyPersistentOnaholeTick(Pawn pawn)
        {
            if (!IsLiveOnaholeUser(pawn))
            {
                return;
            }
            NotifySessionTick(pawn);
            if (reliefAnimationTicks > 0)
            {
                reliefAnimationTicks--;
            }
            if (pawn.needs != null)
            {
                if (pawn.needs.joy != null)
                {
                    pawn.needs.joy.GainJoy(0.00020f * this.GetStatValue(StatDefOf.JoyGainFactor), RDFDisplayPodDefOf.RDF_DisplayRelaxation);
                }
                Need_Comfort comfort = pawn.needs.TryGetNeed<Need_Comfort>();
                if (comfort != null)
                {
                    comfort.CurLevel += 0.00006f * this.GetStatValue(StatDefOf.Comfort);
                }
                if (CurrentSessionTicks >= ConfiguredRestingStartTick)
                {
                    Need_Rest rest = pawn.needs.TryGetNeed<Need_Rest>();
                    if (rest != null)
                    {
                        rest.CurLevel += 0.000035f;
                    }
                }
            }
        }

        public void NotifyRealOnaholeRelief(Pawn pawn)
        {
            if (!IsLiveOnaholeUser(pawn))
            {
                return;
            }
            reliefAnimationTicks = 100;
            if (pawn.needs != null && pawn.needs.joy != null)
            {
                pawn.needs.joy.CurLevel += 0.20f;
            }
        }

        public void NotifyOnaholeJobEnded(Pawn pawn)
        {
            if (!IsLiveOnaholeUser(pawn))
            {
                return;
            }
            liveOnaholeOccupant = null;
            NotifyUserEnded(pawn);
        }

        public bool CanUse(Pawn pawn)
        {
            if (!IsAdultHumanlike(pawn) || pawn.Dead || pawn.Downed || !pawn.Spawned || !IsPowered)
            {
                return false;
            }

            if (activeUser != null && activeUser != pawn)
            {
                return false;
            }

            if (Map == null || !pawn.CanReach(Position, PathEndMode.OnCell, Danger.Some))
            {
                return false;
            }

            return true;
        }

        private ThingOwner<Thing> PersistentApparelContainer
        {
            get
            {
                if (persistentApparelContainer == null)
                {
                    persistentApparelContainer = new ThingOwner<Thing>(this, LookMode.Deep, removeContentsIfDestroyed: false);
                }
                return persistentApparelContainer;
            }
        }

        private bool StripPersistentApparel(Pawn pawn)
        {
            if (pawn == null || pawn.apparel == null)
            {
                return true;
            }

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
                if (!PersistentApparelContainer.TryAdd(apparel))
                {
                    pawn.apparel.Wear(apparel, false);
                    RestorePersistentApparel(pawn);
                    return false;
                }
            }

            if (pawn.Drawer != null && pawn.Drawer.renderer != null)
            {
                pawn.Drawer.renderer.SetAllGraphicsDirty();
            }
            return true;
        }

        private void RestorePersistentApparel(Pawn pawn)
        {
            if (pawn == null || pawn.apparel == null)
            {
                return;
            }

            for (int i = PersistentApparelContainer.Count - 1; i >= 0; i--)
            {
                Apparel apparel = PersistentApparelContainer[i] as Apparel;
                if (apparel == null)
                {
                    continue;
                }

                Thing taken = PersistentApparelContainer.Take(apparel);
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
                        PersistentApparelContainer.TryAdd(toWear);
                    }
                }
            }

            if (pawn.Drawer != null && pawn.Drawer.renderer != null)
            {
                pawn.Drawer.renderer.SetAllGraphicsDirty();
            }
        }

        public bool TryRegisterUser(Pawn pawn)
        {
            if (!CanUse(pawn))
            {
                return false;
            }

            if (activeUser == null)
            {
                activeUser = pawn;
                sessionTicks = 0;

                // Only persistent Display Pod sessions strip the subject.
                // The exact worn apparel is held by this pod and restored on
                // every normal, manual, safety or interrupted release path.
                if (persistentDisplay && !StripPersistentApparel(pawn))
                {
                    activeUser = null;
                    sessionTicks = 0;
                    return false;
                }
            }

            return activeUser == pawn;
        }

        public void NotifySessionTick(Pawn pawn)
        {
            if (pawn == null || activeUser != pawn)
            {
                return;
            }
            if (sessionTicks < int.MaxValue)
            {
                sessionTicks++;
            }
        }

        public bool ShouldSafetyRelease(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.Downed || !pawn.Spawned)
            {
                return true;
            }

            // Full nutrient/waste support is intentionally deferred. Persistent
            // display therefore has a conservative food safety exit so a willing
            // subject cannot starve simply because the pod was left sealed.
            if (pawn.needs != null && pawn.needs.food != null
                && pawn.needs.food.CurLevelPercentage <= 0.12f)
            {
                return true;
            }

            return false;
        }

        public void RequestRelease()
        {
            Pawn pawn = activeUser;
            if (pawn == null)
            {
                return;
            }

            if (pawn.jobs != null && JobTargetsThisPod(pawn))
            {
                pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
            }
            else
            {
                NotifyUserEnded(pawn);
            }
        }

        public void NotifyUserEnded(Pawn pawn)
        {
            if (pawn != null && activeUser != pawn)
            {
                return;
            }

            Pawn endedPawn = pawn != null ? pawn : activeUser;
            if (endedPawn != null)
            {
                RestorePersistentApparel(endedPawn);
            }

            activeUser = null;
            liveOnaholeOccupant = null;
            sessionTicks = 0;
        }

        public DisplayPodVisualState VisualState
        {
            get
            {
                if (!IsPowered)
                {
                    return DisplayPodVisualState.Unpowered;
                }
                if (activeUser == null)
                {
                    return DisplayPodVisualState.Ready;
                }
                if (sessionTicks < DoorClosingEndTick)
                {
                    return DisplayPodVisualState.Loading;
                }
                if (sessionTicks >= ConfiguredRestingStartTick)
                {
                    return DisplayPodVisualState.Resting;
                }
                return DisplayPodVisualState.Displaying;
            }
        }

        private static Texture2D VaginalMachineIcon
        {
            get
            {
                if (vaginalMachineIcon == null)
                {
                    vaginalMachineIcon = ContentFinder<Texture2D>.Get("RDF/UI/VaginalSexMachine", true);
                }
                return vaginalMachineIcon;
            }
        }

        private static Texture2D AnalMachineIcon
        {
            get
            {
                if (analMachineIcon == null)
                {
                    analMachineIcon = ContentFinder<Texture2D>.Get("RDF/UI/AnalSexMachine", true);
                }
                return analMachineIcon;
            }
        }

        private static Graphic VaginaCrossSectionBackground
        {
            get
            {
                if (vaginaCrossSectionBackground == null)
                {
                    vaginaCrossSectionBackground = GraphicDatabase.Get<Graphic_Single>(
                        "RDF/Recreation/CubeCrossSections/VaginaBackground",
                        ShaderTypeDefOf.Transparent.Shader, new Vector2(0.50f, 0.50f), Color.white);
                }
                return vaginaCrossSectionBackground;
            }
        }

        private static Graphic AnusCrossSectionBackground
        {
            get
            {
                if (anusCrossSectionBackground == null)
                {
                    anusCrossSectionBackground = GraphicDatabase.Get<Graphic_Single>(
                        "RDF/Recreation/CubeCrossSections/AnusBackground",
                        ShaderTypeDefOf.Transparent.Shader, new Vector2(0.50f, 0.50f), Color.white);
                }
                return anusCrossSectionBackground;
            }
        }

        private static Graphic[] GetPistonCrossSectionFrames()
        {
            if (pistonCrossSectionFrames != null)
            {
                return pistonCrossSectionFrames;
            }
            pistonCrossSectionFrames = new Graphic[16];
            for (int i = 0; i < pistonCrossSectionFrames.Length; i++)
            {
                string suffix = i < 10 ? "0" + i.ToString() : i.ToString();
                pistonCrossSectionFrames[i] = GraphicDatabase.Get<Graphic_Single>(
                    "RDF/Recreation/CubeCrossSections/Piston_" + suffix,
                    ShaderTypeDefOf.Transparent.Shader, new Vector2(0.50f, 0.50f), Color.white);
            }
            return pistonCrossSectionFrames;
        }

        private int CurrentMachineFrame
        {
            get
            {
                int frame = Mathf.FloorToInt(Find.TickManager.TicksGame * (16f / 60f)) % 16;
                return frame < 0 ? 0 : frame;
            }
        }

        private bool AnySexMachineEnabled
        {
            get { return vaginalMachineEnabled || analMachineEnabled; }
        }

        private static Graphic GetMachineFrame(bool vaginal, int frame, Vector2 drawSize)
        {
            string prefix = vaginal
                ? "RDF/Recreation/CubeMachines/Vaginal_"
                : "RDF/Recreation/CubeMachines/Anal_";
            string suffix = frame < 10 ? "0" + frame.ToString() : frame.ToString();
            return GraphicDatabase.Get<Graphic_Single>(prefix + suffix,
                ShaderTypeDefOf.Transparent.Shader, drawSize, Color.white);
        }

        private void DrawOnaholeMachineAnimations(Vector3 drawLoc, Vector3 vaginalOffset,
            Vector2 vaginalScale, Vector3 analOffset, Vector2 analScale)
        {
            if (!persistentDisplay || activeUser == null || !IsPowered || !AnySexMachineEnabled)
            {
                return;
            }
            int frame = CurrentMachineFrame;
            if (analMachineEnabled)
            {
                Vector3 analLoc = drawLoc + analOffset;
                analLoc.y += 0.031f;
                GetMachineFrame(false, frame, analScale).Draw(analLoc, Rot4.North, this);
            }
            if (vaginalMachineEnabled)
            {
                Vector3 vaginalLoc = drawLoc + vaginalOffset;
                vaginalLoc.y += 0.033f;
                GetMachineFrame(true, (frame + 8) % 16, vaginalScale).Draw(vaginalLoc, Rot4.North, this);
            }
        }

        private void DrawOnaholeCrossSections(Vector3 drawLoc)
        {
            if (!persistentDisplay || activeUser == null || !IsPowered || !AnySexMachineEnabled)
            {
                return;
            }
            Graphic[] pistonFrames = GetPistonCrossSectionFrames();
            int frame = CurrentMachineFrame;
            if (vaginalMachineEnabled)
            {
                Vector3 vaginaLoc = drawLoc;
                vaginaLoc.x -= 0.40f;
                vaginaLoc.z += 0.50f;
                vaginaLoc.y += 0.035f;
                VaginaCrossSectionBackground.Draw(vaginaLoc, Rot4.North, this);
                Vector3 pistonLoc = vaginaLoc;
                pistonLoc.y += 0.001f;
                pistonFrames[(frame + 8) % 16].Draw(pistonLoc, Rot4.North, this);
            }
            if (analMachineEnabled)
            {
                Vector3 anusLoc = drawLoc;
                anusLoc.x += 0.40f;
                anusLoc.z += 0.50f;
                anusLoc.y += 0.035f;
                AnusCrossSectionBackground.Draw(anusLoc, Rot4.North, this);
                Vector3 pistonLoc = anusLoc;
                pistonLoc.x += 0.11f;
                pistonLoc.y += 0.001f;
                pistonFrames[frame].Draw(pistonLoc, Rot4.North, this);
            }
        }

        private Vector3 ApplyReliefMotion(Vector3 drawLoc)
        {
            if (!AnySexMachineEnabled || !IsPowered)
            {
                return drawLoc;
            }
            float cycle = Find.TickManager.TicksGame * 0.24f;
            drawLoc.z += Mathf.Sin(cycle) * 0.012f;
            if (reliefAnimationTicks > 0)
            {
                float t = 1f - (reliefAnimationTicks / 100f);
                float envelope = Mathf.Sin(t * Mathf.PI);
                drawLoc.z += envelope * 0.075f;
                drawLoc.x += Mathf.Sin(t * Mathf.PI * 4f) * envelope * 0.018f;
            }
            return drawLoc;
        }

        public Vector3 GetNativeOnaholeDrawPos(Vector3 normalPawnDrawPos)
        {
            Vector3 result = normalPawnDrawPos;
            Vector3 center = DrawPos;
            result.x = center.x;
            result.z = center.z;
            return ApplyReliefMotion(result);
        }

        public void DrawNativeOnaholeAfterPawn(Vector3 pawnDrawLoc, Vector3 vaginalOffset,
            Vector2 vaginalScale, Vector3 analOffset, Vector2 analScale)
        {
            if (!IsLiveOnaholeUser(activeUser))
            {
                return;
            }
            if (nativeOverlayFrame == Time.frameCount)
            {
                return;
            }
            nativeOverlayFrame = Time.frameCount;
            DrawOnaholeMachineAnimations(pawnDrawLoc, vaginalOffset, vaginalScale, analOffset, analScale);
            DrawOnaholeCrossSections(pawnDrawLoc);
            DrawMaterial(FrontOverlayMaterial, DrawPos, 0.070f);
        }

        private Material MaterialForState(DisplayPodVisualState state)
        {
            if (state == DisplayPodVisualState.Loading)
            {
                if (loadingOverlayMaterial == null)
                {
                    loadingOverlayMaterial = MaterialPool.MatFrom("RDF/DisplayPod/DisplayPod_LoadingOverlay", ShaderDatabase.TransparentPostLight);
                    loadingOverlayMaterial.renderQueue = 3990;
                }
                return loadingOverlayMaterial;
            }
            if (state == DisplayPodVisualState.Displaying)
            {
                if (activeOverlayMaterial == null)
                {
                    activeOverlayMaterial = MaterialPool.MatFrom("RDF/DisplayPod/DisplayPod_ActiveOverlay", ShaderDatabase.TransparentPostLight);
                    activeOverlayMaterial.renderQueue = 3990;
                }
                return activeOverlayMaterial;
            }
            if (state == DisplayPodVisualState.Resting)
            {
                if (restingOverlayMaterial == null)
                {
                    restingOverlayMaterial = MaterialPool.MatFrom("RDF/DisplayPod/DisplayPod_RestingOverlay", ShaderDatabase.TransparentPostLight);
                    restingOverlayMaterial.renderQueue = 3990;
                }
                return restingOverlayMaterial;
            }
            if (state == DisplayPodVisualState.Unpowered)
            {
                if (unpoweredOverlayMaterial == null)
                {
                    unpoweredOverlayMaterial = MaterialPool.MatFrom("RDF/DisplayPod/DisplayPod_UnpoweredOverlay", ShaderDatabase.TransparentPostLight);
                    unpoweredOverlayMaterial.renderQueue = 3990;
                }
                return unpoweredOverlayMaterial;
            }
            return null;
        }

        private Material FrontOverlayMaterial
        {
            get
            {
                if (frontOverlayMaterial == null)
                {
                    frontOverlayMaterial = MaterialPool.MatFrom("RDF/DisplayPod/DisplayPod_FrontOverlay", ShaderDatabase.TransparentPostLight);
                    frontOverlayMaterial.renderQueue = 4020;
                }
                return frontOverlayMaterial;
            }
        }

        private void DrawMaterial(Material material, Vector3 drawLoc, float altitudeOffset)
        {
            if (material == null || def == null || def.graphicData == null)
            {
                return;
            }

            Vector2 drawSize = def.graphicData.drawSize;
            Vector3 loc = drawLoc;
            loc.y += altitudeOffset;
            Quaternion rotation = Quaternion.AngleAxis(Rotation.AsAngle, Vector3.up);
            Vector3 scale = new Vector3(drawSize.x, 1f, drawSize.y);
            Matrix4x4 matrix = Matrix4x4.TRS(loc, rotation, scale);
            Graphics.DrawMesh(MeshPool.plane10, matrix, material, 0);
        }

        public override void DynamicDrawPhaseAt(DrawPhase drawPhase, Vector3 drawLoc, bool flip = false)
        {
            base.DynamicDrawPhaseAt(drawPhase, drawLoc, flip);

            if (lastOverlayDrawFrame == Time.frameCount)
            {
                return;
            }
            lastOverlayDrawFrame = Time.frameCount;

            Material stateMaterial = MaterialForState(VisualState);
            if (stateMaterial != null)
            {
                DrawMaterial(stateMaterial, drawLoc, 0.008f);
            }

            // A live Onahole occupant gets the foreground glass after the native
            // pawn + machine pass from the optional integration DLL. Normal timed
            // display sessions retain the v0.19c direct overlay path.
            if (liveOnaholeOccupant == null)
            {
                DrawMaterial(FrontOverlayMaterial, drawLoc, 0.055f);
            }
        }

        protected override void Tick()
        {
            base.Tick();

            if (activeUser == null)
            {
                return;
            }

            if (!activeUser.Spawned || activeUser.Dead || activeUser.Downed || !JobTargetsThisPod(activeUser))
            {
                liveOnaholeOccupant = null;
                NotifyUserEnded(activeUser);
                return;
            }

            if (reliefAnimationTicks > 0 && liveOnaholeOccupant == null)
            {
                reliefAnimationTicks--;
            }

            if (ShouldSafetyRelease(activeUser) && activeUser.jobs != null)
            {
                activeUser.jobs.EndCurrentJob(JobCondition.InterruptForced);
                return;
            }

            if (!IsPowered && activeUser.jobs != null)
            {
                activeUser.jobs.EndCurrentJob(JobCondition.Incompletable, true, true);
            }
        }

        public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn selPawn)
        {
            foreach (FloatMenuOption option in base.GetFloatMenuOptions(selPawn))
            {
                yield return option;
            }

            if (!IsAdultHumanlike(selPawn))
            {
                yield break;
            }

            if (!IsPowered)
            {
                yield return new FloatMenuOption("Enter RDF display pod (no power)", null);
                yield break;
            }

            if (activeUser != null && activeUser != selPawn)
            {
                Pawn capturedUser = activeUser;
                if (persistentDisplay && OnaholeBridgeReady)
                {
                    if (CanExternalOnaholeUse(selPawn, capturedUser))
                    {
                        yield return new FloatMenuOption(
                            "Use " + capturedUser.LabelShort + " in display pod",
                            delegate { BeginExternalOnaholeUse(selPawn); });
                    }
                    else if (IsEligibleExternalOnaholeUser(selPawn)
                        && !IsExternalOnaholeUserAllowed(selPawn))
                    {
                        yield return new FloatMenuOption(
                            "Use " + capturedUser.LabelShort + " in display pod (not allowed by external-user settings)", null);
                    }
                }
                yield return new FloatMenuOption("Enter RDF display pod (occupied)", null);
                yield break;
            }

            if (!selPawn.CanReach(Position, PathEndMode.OnCell, Danger.Some))
            {
                yield return new FloatMenuOption("Enter RDF display pod (no path)", null);
                yield break;
            }

            yield return new FloatMenuOption(
                "Enter RDF display pod",
                delegate
                {
                    Job job = JobMaker.MakeJob(RDFDisplayPodDefOf.RDF_UseDisplayPod, this);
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

            DisplayPodVisualState state = VisualState;
            text += "Display pod: " + state.ToString();
            if (activeUser != null)
            {
                text += "\nSubject: " + activeUser.LabelShortCap;
                int percent = Mathf.Clamp((sessionTicks * 100) / ConfiguredSessionTicks, 0, 100);
                if (persistentDisplay)
                {
                    text += "\nSession: persistent";
                    text += "\nCycle progress: " + percent.ToString() + "%";
                }
                else
                {
                    text += "\nSession: " + percent.ToString() + "%";
                }
            }
            else
            {
                text += "\nCapacity: 1";
            }
            text += "\nDuration: " + DurationLabel;
            text += "\nPersistent display: " + (persistentDisplay ? "enabled" : "disabled");
            if (persistentDisplay && OnaholeBridgeReady)
            {
                text += "\nOnahole integration: active";
                text += "\nAnal machine: " + (analMachineEnabled ? "enabled" : "disabled");
                text += "\nVaginal machine: " + (vaginalMachineEnabled ? "enabled" : "disabled");
            }
            text += "\nMode: showcase / comfort";
            return text;
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo gizmo in base.GetGizmos() ?? new List<Gizmo>())
            {
                yield return gizmo;
            }

            if (Faction != Faction.OfPlayer)
            {
                yield break;
            }

            if (OnaholeBridgeReady)
            {
                Command_Action externalUsers = new Command_Action();
                externalUsers.defaultLabel = "Allowed external users";
                externalUsers.defaultDesc = "Choose which eligible adult colony pawns may use a persistent Display Pod occupant through Onahole/RJW.";
                externalUsers.icon = TexCommand.ForbidOff;
                externalUsers.action = delegate
                {
                    Find.WindowStack.Add(new Dialog_DisplayPodExternalUsers(this));
                };
                yield return externalUsers;

                Command_Toggle analToggle = new Command_Toggle();
                analToggle.defaultLabel = "Anal sex machine";
                analToggle.defaultDesc = "Enable the Display Pod's anal Onahole machine while persistent mode is active.";
                analToggle.icon = AnalMachineIcon;
                analToggle.isActive = delegate { return analMachineEnabled; };
                analToggle.toggleAction = delegate { analMachineEnabled = !analMachineEnabled; };
                yield return analToggle;

                Command_Toggle vaginalToggle = new Command_Toggle();
                vaginalToggle.defaultLabel = "Vaginal sex machine";
                vaginalToggle.defaultDesc = "Enable the Display Pod's vaginal Onahole machine while persistent mode is active.";
                vaginalToggle.icon = VaginalMachineIcon;
                vaginalToggle.isActive = delegate { return vaginalMachineEnabled; };
                vaginalToggle.toggleAction = delegate { vaginalMachineEnabled = !vaginalMachineEnabled; };
                yield return vaginalToggle;
            }

            if (activeUser == null)
            {
                Command_Action durationCommand = new Command_Action();
                durationCommand.defaultLabel = "Display duration: " + DurationLabel;
                durationCommand.defaultDesc = "Cycle the normal RDF Display Pod session length. Short is 4000 ticks, Standard keeps the original 6000-tick session, and Long is 10000 ticks.";
                durationCommand.icon = TexCommand.DesirePower;
                durationCommand.action = delegate
                {
                    durationMode++;
                    if (durationMode > 2)
                    {
                        durationMode = 0;
                    }
                };
                yield return durationCommand;

                Command_Toggle persistentToggle = new Command_Toggle();
                persistentToggle.defaultLabel = "Persistent display";
                persistentToggle.defaultDesc = "Keep a willing subject displayed until manually released. With Onahole installed, persistent mode uses the same real BeOnahole/UseOnahole interaction framework and sex-machine modules as the Vacuum Cube. Power loss, incapacity and critically low food still force a safety release.";
                persistentToggle.icon = TexCommand.ForbidOff;
                persistentToggle.isActive = delegate { return persistentDisplay; };
                persistentToggle.toggleAction = delegate
                {
                    persistentDisplay = !persistentDisplay;
                };
                yield return persistentToggle;
            }
            else
            {
                Command_Action releaseCommand = new Command_Action();
                releaseCommand.defaultLabel = "Release displayed subject";
                releaseCommand.defaultDesc = "Open the pod and end the current display/rest session immediately.";
                releaseCommand.icon = TexCommand.ForbidOff;
                releaseCommand.action = delegate
                {
                    RequestRelease();
                };
                yield return releaseCommand;
            }
        }

        public ThingOwner GetDirectlyHeldThings()
        {
            return PersistentApparelContainer;
        }

        public void GetChildHolders(List<IThingHolder> outChildren)
        {
            ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            if (Spawned && activeUser != null)
            {
                RequestRelease();
            }
            base.DeSpawn(mode);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref activeUser, "rdfDisplayPodActiveUser");
            Scribe_Values.Look(ref sessionTicks, "rdfDisplayPodSessionTicks", 0);
            Scribe_Values.Look(ref durationMode, "rdfDisplayPodDurationMode", 1);
            Scribe_Values.Look(ref persistentDisplay, "rdfDisplayPodPersistentDisplay", false);
            Scribe_Values.Look(ref vaginalMachineEnabled, "rdfDisplayPodVaginalMachineEnabled", true);
            Scribe_Values.Look(ref analMachineEnabled, "rdfDisplayPodAnalMachineEnabled", true);
            Scribe_Values.Look(ref reliefAnimationTicks, "rdfDisplayPodReliefAnimationTicks", 0);
            Scribe_Values.Look(ref allowAnyExternalOnaholeUser, "rdfDisplayPodAllowAnyExternalOnaholeUser", true);
            Scribe_Collections.Look(ref explicitlyAllowedExternalUserIds, "rdfDisplayPodAllowedExternalIds", LookMode.Value);
            Scribe_References.Look(ref liveOnaholeOccupant, "rdfDisplayPodLiveOnaholeOccupant");
            Scribe_Deep.Look(ref persistentApparelContainer, "rdfDisplayPodPersistentApparel", this);
            if (explicitlyAllowedExternalUserIds == null) explicitlyAllowedExternalUserIds = new List<string>();
            if (persistentApparelContainer == null)
            {
                persistentApparelContainer = new ThingOwner<Thing>(this, LookMode.Deep, removeContentsIfDestroyed: false);
            }
        }
    }

    public class Dialog_DisplayPodExternalUsers : Window
    {
        private readonly Building_DisplayPod pod;
        private Vector2 scrollPosition = Vector2.zero;

        public Dialog_DisplayPodExternalUsers(Building_DisplayPod pod)
        {
            this.pod = pod;
            this.doCloseX = true;
            this.closeOnClickedOutside = true;
            this.absorbInputAroundWindow = true;
        }

        public override Vector2 InitialSize
        {
            get { return new Vector2(520f, 620f); }
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 38f), "Display pod - allowed external users");
            Text.Font = GameFont.Small;
            Widgets.Label(new Rect(inRect.x, inRect.y + 42f, inRect.width, 66f),
                "Controls who may approach a persistent Display Pod and use its displayed pawn through the real Onahole/RJW UseOnahole job.");

            bool allowAll = pod.AllowAnyExternalOnaholeUser;
            Rect allowAllRect = new Rect(inRect.x, inRect.y + 112f, inRect.width, 34f);
            Widgets.CheckboxLabeled(allowAllRect, "Allow any eligible adult colony pawn", ref allowAll);
            pod.AllowAnyExternalOnaholeUser = allowAll;

            Widgets.DrawLineHorizontal(inRect.x, inRect.y + 152f, inRect.width);
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y + 162f, inRect.width, 34f), "Specific allowed external users");
            Text.Font = GameFont.Small;

            Rect outRect = new Rect(inRect.x, inRect.y + 200f, inRect.width, inRect.height - 240f);
            List<Pawn> candidates = pod.ExternalAllowedMenuCandidates();
            float rowHeight = 42f;
            Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, candidates.Count * rowHeight + 8f);
            Widgets.BeginScrollView(outRect, ref scrollPosition, viewRect);
            for (int i = 0; i < candidates.Count; i++)
            {
                Pawn candidate = candidates[i];
                Rect row = new Rect(0f, i * rowHeight, viewRect.width, rowHeight);
                if ((i & 1) == 1) Widgets.DrawLightHighlight(row);
                Rect iconRect = new Rect(row.x + 2f, row.y + 3f, 36f, 36f);
                Widgets.ThingIcon(iconRect, candidate);
                Rect labelRect = new Rect(iconRect.xMax + 8f, row.y, row.width - 92f, row.height);
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(labelRect, candidate.LabelCap);
                Text.Anchor = TextAnchor.UpperLeft;
                bool allowed = pod.IsExplicitlyAllowedExternalUser(candidate);
                Rect checkRect = new Rect(row.xMax - 42f, row.y + 5f, 32f, 32f);
                Widgets.Checkbox(checkRect.position, ref allowed, 32f);
                pod.SetExplicitlyAllowedExternalUser(candidate, allowed);
            }
            Widgets.EndScrollView();

            if (pod.AllowAnyExternalOnaholeUser)
            {
                Rect note = new Rect(inRect.x, inRect.yMax - 34f, inRect.width, 30f);
                GUI.color = Color.gray;
                Widgets.Label(note, "'Allow any' is active; the specific list is saved for later use.");
                GUI.color = Color.white;
            }
        }
    }

    public class JobDriver_UseDisplayPod : JobDriver
    {
        private Building_DisplayPod Pod
        {
            get { return job.GetTarget(TargetIndex.A).Thing as Building_DisplayPod; }
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            Building_DisplayPod pod = Pod;
            if (pod == null || !pod.CanUse(pawn))
            {
                return false;
            }
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOn(delegate
            {
                Building_DisplayPod pod = Pod;
                return pod == null || !pod.IsPowered;
            });

            AddFinishAction(delegate
            {
                if (pawn != null && pawn.jobs != null)
                {
                    pawn.jobs.posture = PawnPosture.Standing;
                }
                Building_DisplayPod pod = Pod;
                if (pod != null && !pod.IsLiveOnaholeUser(pawn))
                {
                    pod.NotifyUserEnded(pawn);
                }
            });

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.OnCell);

            Toil enter = ToilMaker.MakeToil("RDF_EnterDisplayPod");
            enter.defaultCompleteMode = ToilCompleteMode.Instant;
            enter.initAction = delegate
            {
                Building_DisplayPod pod = Pod;
                if (pod == null || !pod.TryRegisterUser(pawn))
                {
                    pawn.jobs.EndCurrentJob(JobCondition.Incompletable, true, true);
                    return;
                }

                if (pawn.pather != null)
                {
                    pawn.pather.StopDead();
                }
                pawn.Position = pod.Position;
                pawn.Rotation = Rot4.South;
                if (pawn.jobs != null)
                {
                    pawn.jobs.posture = PawnPosture.Standing;
                }
                PortraitsCache.SetDirty(pawn);
                GlobalTextureAtlasManager.TryMarkPawnFrameSetDirty(pawn);

                // Persistent mode becomes a true live Onahole state only when the
                // optional bridge is present. Otherwise the v0.19c comfort-only
                // persistent behavior remains intact.
                if (pod.PersistentDisplay && pod.OnaholeBridgeReady)
                {
                    pod.TryStartPersistentOnahole(pawn);
                }
            };
            yield return enter;

            Toil display = ToilMaker.MakeToil("RDF_DisplayPodSession");
            display.defaultCompleteMode = ToilCompleteMode.Never;
            display.socialMode = RandomSocialMode.Off;
            display.handlingFacing = true;
            display.tickAction = delegate
            {
                Building_DisplayPod pod = Pod;
                if (pod == null)
                {
                    return;
                }

                if (pawn.pather != null)
                {
                    pawn.pather.StopDead();
                }
                if (pawn.Position != pod.Position)
                {
                    pawn.Position = pod.Position;
                }
                pawn.Rotation = Rot4.South;
                if (pawn.jobs != null)
                {
                    pawn.jobs.posture = PawnPosture.Standing;
                }

                pod.NotifySessionTick(pawn);

                if (pod.ShouldSafetyRelease(pawn))
                {
                    ReadyForNextToil();
                    return;
                }

                if (pawn.needs != null)
                {
                    if (pawn.needs.joy != null)
                    {
                        float joyFactor = pod.GetStatValue(StatDefOf.JoyGainFactor);
                        pawn.needs.joy.GainJoy(0.00020f * joyFactor, RDFDisplayPodDefOf.RDF_DisplayRelaxation);
                    }

                    Need_Comfort comfort = pawn.needs.TryGetNeed<Need_Comfort>();
                    if (comfort != null)
                    {
                        float comfortFactor = pod.GetStatValue(StatDefOf.Comfort);
                        comfort.CurLevel += 0.00006f * comfortFactor;
                    }

                    if (pod.CurrentSessionTicks >= pod.ConfiguredRestingStartTick)
                    {
                        Need_Rest rest = pawn.needs.TryGetNeed<Need_Rest>();
                        if (rest != null)
                        {
                            rest.CurLevel += 0.000035f;
                        }
                    }
                }

                if (!pod.PersistentDisplay && pod.CurrentSessionTicks >= pod.ConfiguredSessionTicks)
                {
                    ReadyForNextToil();
                }
            };
            yield return display;
        }
    }
}

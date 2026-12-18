using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RDF.Furniture
{
    [DefOf]
    public static class RDFCubeDefOf
    {
        public static JobDef RDF_UseVacuumCube;
        public static JobDef RDF_AssistIntoVacuumCube;
        public static JobDef RDF_LockedInVacuumCube;
        public static JobDef RDF_ReleaseVacuumCube;
        public static ThingDef RDF_VacuumCube;

        static RDFCubeDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(RDFCubeDefOf));
        }
    }

    public enum VacuumCubeState
    {
        Unpowered,
        Ready,
        Occupied
    }

    // v0.14 V2 architecture:
    // The cube is a real holder. Once a pawn enters, the pawn is despawned from
    // the map and stored in this building's ThingOwner until release. This is
    // based on the holder pattern used by the user's Dreadmeld/Seedbed reference
    // rather than the old RDF render-offset workaround.
    [StaticConstructorOnStartup]
    public class Building_VacuumCube : Building, IThingHolder
    {
        // Set by the conditional Onahole integration assembly when it actually loads.
        // Do not infer this from JobDef.driverClass: v0.15 used that global mutation and
        // could leave saves referencing a class from an integration DLL that was absent.
        public static bool OnaholeIntegrationLoaded = false;

        private ThingOwner<Thing> innerContainer;
        private bool assistedMode;
        private int sessionTicks;
        private Pawn assistedPendingTarget;
        private Pawn assistedOperator;
        // With the optional Onahole bridge active, both voluntary and assisted
        // occupants stay spawned and run the real BeOnahole JobDriver so Facial
        // Animation works in either mode. Without Onahole, voluntary use keeps
        // the true ThingOwner containment fallback.
        private Pawn liveOnaholeOccupant;
        private bool assistedJobFinishingCallback;

        // Voluntary self-release gameplay.  This is deliberately stored on the
        // building so each Cube can be configured independently.
        private bool selfReleaseRequiresStruggle = true;
        // 0 = short, 1 = standard, 2 = long.  An int is used for save-game
        // compatibility with the user's legacy C# compiler.
        private int sealDurationMode = 1;
        private bool struggleActive;
        private float struggleProgress;
        private int struggleTicks;
        private bool stuckNotified;
        private float struggleXpGained;

        private const int AbsoluteMaximumContainmentTicks = 45000;
        private const float MaximumStruggleXpPerSession = 120f;

        private static Graphic frontOverlayGraphic;
        private static Graphic[] vaginalMachineFrames;
        private static Graphic[] analMachineFrames;
        private static Graphic[] pistonCrossSectionFrames;
        private static Graphic vaginaCrossSectionBackground;
        private static Graphic anusCrossSectionBackground;
        private static Texture2D vaginalMachineIcon;
        private static Texture2D analMachineIcon;

        // Onahole-style module controls. These deliberately remain RDF-native
        // so the Furniture DLL can compile without a hard RJW/Onahole reference.
        // At runtime the Sex need is discovered by its RJW NeedDef name ("Sex").
        private bool vaginalMachineEnabled = true;
        private bool analMachineEnabled = true;
        private int machineStimulationTicks;
        private int reliefAnimationTicks;

        // Onahole-style per-cube user permissions. Prisoner support remains
        // intentionally disabled for the Furniture Cube; this list controls
        // which eligible adult player pawns may self-use the Cube or be chosen
        // as the target of assisted loading.
        private bool allowAnyEligibleUser = true;
        // v0.15a stores permissions by stable pawn load ID rather than direct Pawn
        // references.  The old reference lists are retained only for one-time save
        // migration from v0.14e3/v0.15.
        private List<string> explicitlyAllowedUserIds = new List<string>();
        private List<Pawn> explicitlyAllowedUsersLegacy = new List<Pawn>();

        // Separate Onahole-style permission layer for pawns who may approach an
        // occupied Cube and use its contained pawn through the real UseOnahole
        // job.  Keep this independent from occupant permissions so a pawn may be
        // allowed to enter the Cube without automatically being allowed to use
        // somebody else who is inside it (and vice versa).
        private bool allowAnyExternalOnaholeUser = true;
        private List<string> explicitlyAllowedExternalUserIds = new List<string>();
        private List<Pawn> explicitlyAllowedExternalUsersLegacy = new List<Pawn>();
        private int nativeOverlayFrame = -1;

        private static Graphic FrontOverlayGraphic
        {
            get
            {
                if (frontOverlayGraphic == null)
                {
                    frontOverlayGraphic = GraphicDatabase.Get<Graphic_Single>(
                        "RDF/Recreation/VacuumCube_FrontOverlay",
                        ShaderTypeDefOf.Transparent.Shader,
                        new Vector2(2f, 2f),
                        Color.white);
                }
                return frontOverlayGraphic;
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
                        ShaderTypeDefOf.Transparent.Shader,
                        new Vector2(0.50f, 0.50f),
                        Color.white);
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
                        ShaderTypeDefOf.Transparent.Shader,
                        new Vector2(0.50f, 0.50f),
                        Color.white);
                }
                return anusCrossSectionBackground;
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
                    ShaderTypeDefOf.Transparent.Shader,
                    new Vector2(0.50f, 0.50f),
                    Color.white);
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
            return GraphicDatabase.Get<Graphic_Single>(
                prefix + suffix,
                ShaderTypeDefOf.Transparent.Shader,
                drawSize,
                Color.white);
        }

        private void DrawOnaholeMachineAnimations(
            Vector3 drawLoc,
            Vector3 vaginalOffset,
            Vector2 vaginalScale,
            Vector3 analOffset,
            Vector2 analScale)
        {
            if (Occupant == null || !IsPowered || !AnySexMachineEnabled)
            {
                return;
            }

            int frame = CurrentMachineFrame;

            // Offsets/scales are supplied by the optional Onahole integration
            // from TransformUtility.PawnTransformData(). This is the same race-
            // specific positioning system used by the real Onahole Metal Frame.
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

        private void DrawOnaholeMachineAnimations(Vector3 drawLoc)
        {
            // No-Onahole fallback uses the exact Human transform defaults from
            // Onahole's Human.xml instead of the older hand-tuned Cube offsets.
            DrawOnaholeMachineAnimations(
                drawLoc,
                new Vector3(0f, 0f, -0.49f), new Vector2(0.30f, 0.30f),
                new Vector3(0f, 0f, -0.57f), new Vector2(0.20f, 0.20f));
        }

        // Reproduces the useful Onahole cross-section presentation using the
        // supplied reference graphics, but without taking a compile-time
        // dependency on the Onahole assembly. Each enabled machine gets the
        // matching speech-bubble background plus the 16-frame piston loop.
        private void DrawOnaholeCrossSections(Vector3 drawLoc)
        {
            if (Occupant == null || !IsPowered || !AnySexMachineEnabled)
            {
                return;
            }

            Graphic[] pistonFrames = GetPistonCrossSectionFrames();
            int frame = CurrentMachineFrame;

            if (vaginalMachineEnabled)
            {
                Vector3 vaginaLoc = drawLoc;
                // Exact FullFunctionOnaholeBed / Metal Frame cross-section position.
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
                // Exact Onahole frame background position: +0.91 overlay
                // plus the AnusBackground -0.51 local offset = +0.40.
                anusLoc.x += 0.40f;
                anusLoc.z += 0.50f;
                anusLoc.y += 0.035f;
                AnusCrossSectionBackground.Draw(anusLoc, Rot4.North, this);

                // Onahole's anus background sits ~0.11 cells farther left than
                // its piston animation. Preserve that relative alignment.
                Vector3 pistonLoc = anusLoc;
                pistonLoc.x += 0.11f;
                pistonLoc.y += 0.001f;
                pistonFrames[frame].Draw(pistonLoc, Rot4.North, this);
            }
        }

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

        public Pawn Occupant
        {
            get
            {
                if (liveOnaholeOccupant != null)
                {
                    return liveOnaholeOccupant;
                }

                ThingOwner<Thing> container = InnerContainer;
                for (int i = 0; i < container.Count; i++)
                {
                    Pawn pawn = container[i] as Pawn;
                    if (pawn != null)
                    {
                        return pawn;
                    }
                }
                return null;
            }
        }

        private bool OnaholeBridgeReady
        {
            get { return OnaholeIntegrationLoaded; }
        }

        private bool IsCubeOnaholeJob(JobDef def)
        {
            if (def == null)
            {
                return false;
            }
            // v0.15a uses RDF-specific JobDefs so normal Onahole furniture is
            // never globally redirected to RDF driver classes.  Keep the old
            // BeOnahole name accepted so saves made by v0.14c-v0.15 can finish
            // and release safely once the optional integration DLL is present.
            return def.defName == "RDF_BeOnaholeCube" || def.defName == "BeOnahole";
        }

        // Compatibility properties retained so other RDF Furniture source does
        // not need to know whether occupancy is physical or container based.
        public Pawn CurrentUser
        {
            get { return Occupant; }
        }

        public Pawn AssistedLockedUser
        {
            get { return assistedMode ? Occupant : null; }
        }

        public bool IsPowered
        {
            get
            {
                CompPowerTrader power = GetComp<CompPowerTrader>();
                return power == null || power.PowerOn;
            }
        }

        public VacuumCubeState CurrentState
        {
            get
            {
                if (!IsPowered)
                {
                    return VacuumCubeState.Unpowered;
                }
                if (Occupant != null || assistedPendingTarget != null)
                {
                    return VacuumCubeState.Occupied;
                }
                return VacuumCubeState.Ready;
            }
        }

        public IntVec3 UseCell
        {
            get { return InteractionCell; }
        }

        private bool IsAdultHumanlike(Pawn pawn)
        {
            return pawn != null
                && pawn.RaceProps != null
                && pawn.RaceProps.Humanlike
                && (pawn.DevelopmentalStage & DevelopmentalStage.Adult) != 0;
        }

        public bool IsEligibleAllowedUser(Pawn pawn)
        {
            if (!IsAdultHumanlike(pawn) || pawn.Dead)
            {
                return false;
            }

            // Prisoner Cube support was deliberately removed from this addon.
            if (pawn.IsPrisonerOfColony)
            {
                return false;
            }

            return pawn.Faction == Faction.OfPlayer;
        }

        private string PermissionKey(Pawn pawn)
        {
            return pawn == null ? null : pawn.GetUniqueLoadID();
        }

        public bool IsUserAllowed(Pawn pawn)
        {
            if (!IsEligibleAllowedUser(pawn))
            {
                return false;
            }
            if (allowAnyEligibleUser)
            {
                return true;
            }
            return IsExplicitlyAllowed(pawn);
        }

        public bool AllowAnyEligibleUser
        {
            get { return allowAnyEligibleUser; }
            set { allowAnyEligibleUser = value; }
        }

        public bool IsExplicitlyAllowed(Pawn pawn)
        {
            string key = PermissionKey(pawn);
            return key != null && explicitlyAllowedUserIds != null && explicitlyAllowedUserIds.Contains(key);
        }

        public void SetExplicitlyAllowed(Pawn pawn, bool allowed)
        {
            string key = PermissionKey(pawn);
            if (key == null)
            {
                return;
            }
            if (explicitlyAllowedUserIds == null)
            {
                explicitlyAllowedUserIds = new List<string>();
            }
            if (allowed)
            {
                if (!explicitlyAllowedUserIds.Contains(key))
                {
                    explicitlyAllowedUserIds.Add(key);
                }
            }
            else
            {
                explicitlyAllowedUserIds.Remove(key);
            }
        }

        public List<Pawn> AllowedMenuCandidates()
        {
            List<Pawn> result = new List<Pawn>();
            if (Map == null || Map.mapPawns == null)
            {
                return result;
            }

            // RimWorld 1.6 exposes AllPawnsSpawned as IReadOnlyList<Pawn>.
            // Iterate it directly so this also compiles with the legacy .NET csc.
            foreach (Pawn pawn in Map.mapPawns.AllPawnsSpawned)
            {
                if (IsEligibleAllowedUser(pawn))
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


        public bool IsEligibleExternalOnaholeUser(Pawn pawn)
        {
            // RDF Furniture intentionally keeps Cube sexual use to adult colony
            // pawns. Prisoner-target support remains outside this addon.
            return IsEligibleAllowedUser(pawn);
        }

        public bool IsExternalOnaholeUserAllowed(Pawn pawn)
        {
            if (!IsEligibleExternalOnaholeUser(pawn))
            {
                return false;
            }
            if (allowAnyExternalOnaholeUser)
            {
                return true;
            }
            return IsExplicitlyAllowedExternalUser(pawn);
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

        public List<Pawn> ExternalAllowedMenuCandidates()
        {
            // Same eligible adult colony-pawn pool as occupant permissions, but
            // saved and evaluated separately.
            return AllowedMenuCandidates();
        }

        public bool CanExternalOnaholeUse(Pawn user, Pawn targetPawn)
        {
            if (!OnaholeBridgeReady || !Spawned || !IsPowered || struggleActive)
            {
                return false;
            }
            if (user == null || targetPawn == null || user == targetPawn)
            {
                return false;
            }
            if (!IsExternalOnaholeUserAllowed(user))
            {
                return false;
            }
            if (Occupant != targetPawn || liveOnaholeOccupant != targetPawn)
            {
                return false;
            }
            if (user.Dead || user.Downed || targetPawn.Dead || targetPawn.Downed)
            {
                return false;
            }
            if (!user.Spawned || user.Map != Map || !targetPawn.Spawned || targetPawn.Map != Map)
            {
                return false;
            }
            if (!IsCubeOnaholeJob(targetPawn.CurJobDef))
            {
                return false;
            }
            return true;
        }

        public bool BeginExternalOnaholeUse(Pawn user)
        {
            Pawn targetPawn = Occupant;
            if (!CanExternalOnaholeUse(user, targetPawn))
            {
                return false;
            }

            JobDef useOnahole = DefDatabase<JobDef>.GetNamedSilentFail("RDF_UseOnaholeCube");
            if (useOnahole == null)
            {
                return false;
            }

            Job job = JobMaker.MakeJob(useOnahole, targetPawn, this);
            user.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            return true;
        }

        private Need FindNeedByDefName(Pawn pawn, string defName)
        {
            if (pawn == null || pawn.needs == null || pawn.needs.AllNeeds == null)
            {
                return null;
            }

            List<Need> needs = pawn.needs.AllNeeds;
            for (int i = 0; i < needs.Count; i++)
            {
                Need need = needs[i];
                if (need != null && need.def != null && need.def.defName == defName)
                {
                    return need;
                }
            }
            return null;
        }

        private void GainContainedNeeds(Pawn pawn)
        {
            if (pawn == null || pawn.needs == null)
            {
                return;
            }

            // Held pawns are despawned, so vanilla joy jobs and RJW sex jobs do
            // not tick. Update the needs directly while the Cube owns the session.
            if (pawn.needs.joy != null && !struggleActive)
            {
                pawn.needs.joy.CurLevel += assistedMode ? 0.00010f : 0.00022f;
            }

            if (!AnySexMachineEnabled || !IsPowered || struggleActive)
            {
                return;
            }

            // Assisted mode is now driven by the real BeOnahole JobDriver via
            // the optional integration assembly. Let RJW/Onahole own Sex need,
            // orgasm progress, voice and facial-animation state there.
            if (assistedMode && IsCubeOnaholeJob(pawn.CurJobDef))
            {
                return;
            }

            Need sexNeed = FindNeedByDefName(pawn, "Sex");
            if (sexNeed != null)
            {
                int machineCount = (vaginalMachineEnabled ? 1 : 0) + (analMachineEnabled ? 1 : 0);
                sexNeed.CurLevel += 0.00010f * machineCount;
            }

            machineStimulationTicks++;
            int reliefInterval = vaginalMachineEnabled && analMachineEnabled ? 900 : 1200;
            if (machineStimulationTicks >= reliefInterval)
            {
                machineStimulationTicks = 0;
                TriggerMachineRelief(pawn);
            }
        }

        private void TriggerMachineRelief(Pawn pawn)
        {
            if (pawn == null)
            {
                return;
            }

            // Mirrors the key result of Onahole's MachineSatisfy: a meaningful
            // Sex-need increase plus positive joy, without requiring a spawned
            // RJW JobDriver on the physically contained pawn.
            Need sexNeed = FindNeedByDefName(pawn, "Sex");
            if (sexNeed != null)
            {
                sexNeed.CurLevel += 0.40f;
            }
            if (pawn.needs != null && pawn.needs.joy != null)
            {
                pawn.needs.joy.CurLevel += 0.20f;
            }

            reliefAnimationTicks = 100;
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

        public bool VaginalMachineEnabled
        {
            get { return vaginalMachineEnabled; }
        }

        public bool AnalMachineEnabled
        {
            get { return analMachineEnabled; }
        }

        public void NotifyRealOnaholeRelief(Pawn pawn)
        {
            if (pawn == null || pawn != Occupant)
            {
                return;
            }
            reliefAnimationTicks = 100;
            machineStimulationTicks = 0;
            if (pawn.needs != null && pawn.needs.joy != null)
            {
                pawn.needs.joy.CurLevel += 0.20f;
            }
        }

        public void NotifyOnaholeJobEnded(Pawn pawn)
        {
            if (pawn == null || liveOnaholeOccupant != pawn)
            {
                return;
            }

            // A BeOnahole interruption must never strand a spawned pawn inside
            // the Cube without a controlling job. Mark that the JobDriver itself
            // is already finishing so ReleaseOccupantInternal does not recursively
            // call EndCurrentJob from inside the finish callback.
            assistedJobFinishingCallback = true;
            try
            {
                ReleaseOccupantInternal(applyThought: true);
            }
            finally
            {
                assistedJobFinishingCallback = false;
            }
        }

        public bool IsAssistedUser(Pawn pawn)
        {
            return pawn != null && assistedMode && Occupant == pawn;
        }

        public bool IsLiveOnaholeUser(Pawn pawn)
        {
            return pawn != null && liveOnaholeOccupant == pawn && Occupant == pawn;
        }

        public bool IsPendingTarget(Pawn pawn)
        {
            return pawn != null && assistedPendingTarget == pawn;
        }

        public bool SelfReleaseRequiresStruggle
        {
            get { return selfReleaseRequiresStruggle; }
        }

        private string SealDurationLabel
        {
            get
            {
                if (sealDurationMode <= 0)
                {
                    return "short";
                }
                if (sealDurationMode >= 2)
                {
                    return "long";
                }
                return "standard";
            }
        }

        private int RecreationTargetTicks
        {
            get
            {
                if (sealDurationMode <= 0)
                {
                    return 1800;
                }
                if (sealDurationMode >= 2)
                {
                    return 4000;
                }
                return 2500;
            }
        }

        private float StruggleDifficultyFactor
        {
            get
            {
                if (sealDurationMode <= 0)
                {
                    return 0.75f;
                }
                if (sealDurationMode >= 2)
                {
                    return 1.75f;
                }
                return 1f;
            }
        }

        private int StuckCheckTicks
        {
            get
            {
                if (sealDurationMode <= 0)
                {
                    return 6000;
                }
                if (sealDurationMode >= 2)
                {
                    return 12000;
                }
                return 9000;
            }
        }

        private float EscapeProgressPerTick(Pawn pawn)
        {
            if (pawn == null)
            {
                return 0f;
            }

            // Adapted from the supplied Dreadmeld Living Clothes struggle
            // mechanic: Melee * BodySize * Manipulation.  Melee is the main
            // driver, with body size and manipulation acting as secondary
            // modifiers.  Longer seal settings increase the required effort.
            float melee = 4f;
            if (pawn.skills != null)
            {
                SkillRecord meleeSkill = pawn.skills.GetSkill(SkillDefOf.Melee);
                if (meleeSkill != null)
                {
                    melee = meleeSkill.Level;
                }
            }

            float skillFactor = Mathf.Max(1f, melee);
            float bodyFactor = Mathf.Clamp(pawn.BodySize, 0.50f, 2.00f);
            float manipulation = 1f;
            if (pawn.health != null && pawn.health.capacities != null)
            {
                manipulation = pawn.health.capacities.GetLevel(PawnCapacityDefOf.Manipulation);
            }
            manipulation = Mathf.Clamp(manipulation, 0.15f, 1.50f);

            return (skillFactor * bodyFactor * manipulation)
                / (60000f * StruggleDifficultyFactor);
        }

        private void StartVoluntaryStruggle(Pawn pawn)
        {
            if (pawn == null || assistedMode || struggleActive)
            {
                return;
            }

            struggleActive = true;
            struggleProgress = 0f;
            struggleTicks = 0;
            stuckNotified = false;
            struggleXpGained = 0f;
        }

        private void TickVoluntaryStruggle(Pawn pawn)
        {
            if (pawn == null || !struggleActive || assistedMode)
            {
                return;
            }

            struggleTicks++;
            struggleProgress = Mathf.Min(1f, struggleProgress + EscapeProgressPerTick(pawn));

            // Small, capped Melee learning reward.  This follows the useful
            // skill-training pattern in the Dreadmeld reference without
            // turning the Cube into an unlimited training exploit.
            if (pawn.skills != null && struggleXpGained < MaximumStruggleXpPerSession
                && struggleTicks % 60 == 0)
            {
                float xp = Mathf.Min(1.5f, MaximumStruggleXpPerSession - struggleXpGained);
                pawn.skills.Learn(SkillDefOf.Melee, xp);
                struggleXpGained += xp;
            }

            if (!stuckNotified && struggleTicks >= StuckCheckTicks && struggleProgress < 0.35f)
            {
                stuckNotified = true;
                Messages.Message(
                    pawn.LabelShortCap + " appears to be stuck in the vacuum cube. Another colonist may need to release "
                        + "them.",
                    this,
                    MessageTypeDefOf.NegativeEvent);
            }

            if (struggleProgress >= 1f)
            {
                ReleaseOccupantInternal(applyThought: true);
            }
        }

        private bool ShouldEmergencyRelease(Pawn pawn, out string reason)
        {
            reason = null;
            if (pawn == null)
            {
                return false;
            }

            if (sessionTicks >= AbsoluteMaximumContainmentTicks)
            {
                reason = "maximum safe containment time reached";
                return true;
            }

            if (pawn.needs != null)
            {
                if (pawn.needs.food != null && pawn.needs.food.CurLevel <= 0.12f)
                {
                    reason = "occupant needs food";
                    return true;
                }
                if (pawn.needs.rest != null && pawn.needs.rest.CurLevel <= 0.08f)
                {
                    reason = "occupant is dangerously exhausted";
                    return true;
                }
            }

            if (pawn.health != null && pawn.health.capacities != null
                && pawn.health.capacities.GetLevel(PawnCapacityDefOf.Consciousness) < 0.35f)
            {
                reason = "occupant is medically unstable";
                return true;
            }

            return false;
        }

        public bool CanExternalRelease(Pawn operatorPawn)
        {
            Pawn occupant = Occupant;
            if (operatorPawn == null || occupant == null || !Spawned || operatorPawn.Map != Map)
            {
                return false;
            }
            if (!IsAdultHumanlike(operatorPawn) || operatorPawn.Dead || operatorPawn.Downed)
            {
                return false;
            }
            if (operatorPawn.Faction == null || occupant.Faction != operatorPawn.Faction)
            {
                return false;
            }
            if (!operatorPawn.CanReach(UseCell, PathEndMode.OnCell, Danger.Some))
            {
                return false;
            }
            return true;
        }

        public bool BeginExternalRelease(Pawn operatorPawn)
        {
            if (!CanExternalRelease(operatorPawn))
            {
                return false;
            }

            Job job = JobMaker.MakeJob(RDFCubeDefOf.RDF_ReleaseVacuumCube, this);
            job.targetB = UseCell;
            operatorPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            return true;
        }

        public bool AvailableFor(Pawn pawn)
        {
            if (!IsAdultHumanlike(pawn) || !Spawned || !IsPowered)
            {
                return false;
            }
            if (!IsUserAllowed(pawn))
            {
                return false;
            }
            if (Occupant != null || assistedPendingTarget != null)
            {
                return false;
            }
            if (!pawn.CanReserve(this))
            {
                return false;
            }
            if (!pawn.CanReach(UseCell, PathEndMode.OnCell, Danger.Some))
            {
                return false;
            }
            return true;
        }

        public bool CanBeginAssistedUse(Pawn operatorPawn, Pawn targetPawn)
        {
            if (!OnaholeBridgeReady)
            {
                return false;
            }
            if (!Spawned || !IsPowered || Occupant != null || assistedPendingTarget != null)
            {
                return false;
            }
            if (!IsAdultHumanlike(operatorPawn) || !IsAdultHumanlike(targetPawn))
            {
                return false;
            }
            if (!IsUserAllowed(targetPawn))
            {
                return false;
            }
            if (operatorPawn == targetPawn || operatorPawn.Map != Map || targetPawn.Map != Map)
            {
                return false;
            }

            // Prisoner support is intentionally not part of the Furniture Cube.
            if (operatorPawn.Faction == null || targetPawn.Faction != operatorPawn.Faction)
            {
                return false;
            }
            if (operatorPawn.Dead || operatorPawn.Downed || targetPawn.Dead || targetPawn.Downed)
            {
                return false;
            }
            if (!operatorPawn.CanReserve(targetPawn) || !targetPawn.CanReserve(this))
            {
                return false;
            }
            if (!operatorPawn.CanReach(targetPawn, PathEndMode.Touch, Danger.Some))
            {
                return false;
            }
            if (!targetPawn.CanReach(UseCell, PathEndMode.OnCell, Danger.Some))
            {
                return false;
            }
            return true;
        }

        public bool BeginAssistedUse(Pawn operatorPawn, Pawn targetPawn)
        {
            if (!CanBeginAssistedUse(operatorPawn, targetPawn))
            {
                return false;
            }

            assistedOperator = operatorPawn;
            assistedPendingTarget = targetPawn;

            Job job = JobMaker.MakeJob(RDFCubeDefOf.RDF_AssistIntoVacuumCube, this);
            job.targetB = targetPawn;
            operatorPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            return true;
        }

        public void ClearPendingAssistedUse()
        {
            assistedPendingTarget = null;
            assistedOperator = null;
        }

        public void CancelPendingFor(Pawn targetPawn)
        {
            if (assistedPendingTarget == targetPawn && Occupant != targetPawn)
            {
                ClearPendingAssistedUse();
            }
        }


        private bool StripPawnApparelIntoCube(Pawn pawn)
        {
            if (pawn == null || pawn.apparel == null || pawn.apparel.WornApparel == null)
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

                if (!InnerContainer.TryAdd(apparel))
                {
                    // Do not allow a failed container transfer to destroy or
                    // lose equipment. Put the item back immediately.
                    pawn.apparel.Wear(apparel, false);
                    RestoreStoredApparelToPawn(pawn);
                    return false;
                }
            }

            if (pawn.Drawer != null && pawn.Drawer.renderer != null)
            {
                pawn.Drawer.renderer.SetAllGraphicsDirty();
            }
            return true;
        }

        private void RestoreStoredApparelToPawn(Pawn pawn)
        {
            if (pawn == null || pawn.apparel == null)
            {
                return;
            }

            for (int i = InnerContainer.Count - 1; i >= 0; i--)
            {
                Apparel apparel = InnerContainer[i] as Apparel;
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
                    // If another mod makes the original outfit temporarily
                    // invalid, preserve the item by spawning it beside the pawn.
                    if (pawn.Spawned && pawn.Map != null)
                    {
                        GenPlace.TryPlaceThing(toWear, pawn.Position, pawn.Map, ThingPlaceMode.Near);
                    }
                    else
                    {
                        InnerContainer.TryAdd(toWear);
                    }
                }
            }

            if (pawn.Drawer != null && pawn.Drawer.renderer != null)
            {
                pawn.Drawer.renderer.SetAllGraphicsDirty();
            }
        }

        // The core V2 operation. A pawn entering the chamber ceases to be a map
        // pawn and becomes directly held by the building until release.
        public bool TryEnterPawn(Pawn pawn, bool assisted)
        {
            if (!IsAdultHumanlike(pawn) || !Spawned || !IsPowered || Occupant != null)
            {
                return false;
            }
            if (!IsUserAllowed(pawn))
            {
                return false;
            }
            if (assisted && assistedPendingTarget != pawn)
            {
                return false;
            }
            if (!assisted && assistedPendingTarget != null)
            {
                return false;
            }

            Map map = pawn.Map;
            if (map == null || map != Map)
            {
                return false;
            }

            if (pawn.drafter != null && pawn.drafter.Drafted)
            {
                pawn.drafter.Drafted = false;
            }
            if (pawn.pather != null)
            {
                pawn.pather.StopDead();
            }

            // Cube sessions are visually unclothed. Apparel is not destroyed:
            // every worn item is transferred into this same ThingOwner and
            // restored to the pawn on release.
            if (!StripPawnApparelIntoCube(pawn))
            {
                return false;
            }

            JobDef beOnahole = DefDatabase<JobDef>.GetNamedSilentFail("RDF_BeOnaholeCube");
            bool useLiveOnahole = OnaholeBridgeReady && beOnahole != null;

            if (assisted && !useLiveOnahole)
            {
                // Assisted mode explicitly depends on the Onahole compatibility
                // bridge. Do not silently fall back to holder-only containment.
                RestoreStoredApparelToPawn(pawn);
                return false;
            }

            assistedMode = assisted;

            if (useLiveOnahole)
            {
                // When Onahole is present, every Cube occupant (voluntary or
                // assisted) stays spawned and runs the real BeOnahole job. This
                // lets RJW Onahole and NAL Facial Animation see the exact state
                // they already support. The compatibility DLL suppresses the
                // pawn's ordinary map draw and the Cube redraws that same live
                // pawn inside the chamber.
                liveOnaholeOccupant = pawn;
                pawn.Position = Position;
                pawn.Rotation = Rot4.South;
                pawn.jobs.ClearQueuedJobs();

                Job onaholeJob = JobMaker.MakeJob(beOnahole, null, this);
                pawn.jobs.StartJob(onaholeJob, JobCondition.InterruptForced, continueSleeping: true);
                pawn.jobs.ClearQueuedJobs();
            }
            else
            {
                // No Onahole installed: preserve the original true ThingOwner
                // containment path for voluntary recreation.
                if (pawn.Spawned)
                {
                    pawn.DeSpawn();
                }

                if (!InnerContainer.TryAdd(pawn))
                {
                    // Extremely defensive fallback: if another holder rejected the
                    // pawn after despawn, restore it near the cube instead of losing it.
                    if (!pawn.Spawned)
                    {
                        IntVec3 fallback = UseCell;
                        if (!fallback.InBounds(map) || !fallback.Standable(map))
                        {
                            RCellFinder.TryFindRandomCellNearWith(Position, c => c.Standable(map), map, out fallback, 3);
                        }
                        GenSpawn.Spawn(pawn, fallback, map);
                    }
                    RestoreStoredApparelToPawn(pawn);
                    return false;
                }
            }

            sessionTicks = 0;
            machineStimulationTicks = 0;
            reliefAnimationTicks = 0;
            struggleActive = false;
            struggleProgress = 0f;
            struggleTicks = 0;
            stuckNotified = false;
            struggleXpGained = 0f;
            assistedPendingTarget = null;
            assistedOperator = null;
            return true;
        }

        public bool ReleaseOccupant()
        {
            return ReleaseOccupantInternal(applyThought: true);
        }

        private bool ReleaseOccupantInternal(bool applyThought)
        {
            Pawn pawn = Occupant;
            if (pawn == null)
            {
                assistedMode = false;
                sessionTicks = 0;
                machineStimulationTicks = 0;
                reliefAnimationTicks = 0;
                struggleActive = false;
                struggleProgress = 0f;
                struggleTicks = 0;
                stuckNotified = false;
                struggleXpGained = 0f;
                return false;
            }

            Map map = Map;
            if (map == null)
            {
                return false;
            }

            bool wasAssisted = assistedMode;
            int completedTicks = sessionTicks;
            Pawn released = null;

            if (liveOnaholeOccupant == pawn)
            {
                // End the real BeOnahole job first, then move the still-spawned
                // pawn to the Cube controls and restore the stored outfit.
                liveOnaholeOccupant = null;
                if (!assistedJobFinishingCallback
                    && pawn.jobs != null
                    && IsCubeOnaholeJob(pawn.CurJobDef))
                {
                    pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
                }

                IntVec3 releaseCell = UseCell;
                if (!releaseCell.InBounds(map) || !releaseCell.Standable(map))
                {
                    RCellFinder.TryFindRandomCellNearWith(Position, c => c.Standable(map), map, out releaseCell, 3);
                }
                pawn.Position = releaseCell;
                released = pawn;
                RestoreStoredApparelToPawn(released);
            }
            else
            {
                Thing resultingThing;
                if (!InnerContainer.TryDrop(pawn, UseCell, map, ThingPlaceMode.Near, out resultingThing))
                {
                    IntVec3 fallback;
                    if (!RCellFinder.TryFindRandomCellNearWith(Position, c => c.Standable(map), map, out fallback, 3))
                    {
                        fallback = UseCell;
                    }

                    Thing taken = InnerContainer.Take(pawn);
                    if (taken == null)
                    {
                        return false;
                    }
                    resultingThing = GenSpawn.Spawn(taken, fallback, map);
                }

                released = resultingThing as Pawn;
                if (released == null && resultingThing is Corpse)
                {
                    released = ((Corpse)resultingThing).InnerPawn;
                }

                if (released != null)
                {
                    RestoreStoredApparelToPawn(released);
                }
            }

            assistedMode = false;
            sessionTicks = 0;
            machineStimulationTicks = 0;
            reliefAnimationTicks = 0;
            struggleActive = false;
            struggleProgress = 0f;
            struggleTicks = 0;
            stuckNotified = false;
            struggleXpGained = 0f;
            assistedPendingTarget = null;
            assistedOperator = null;
            liveOnaholeOccupant = null;

            if (released != null)
            {
                if (released.drafter != null && released.drafter.Drafted)
                {
                    released.drafter.Drafted = false;
                }

                JobDef releasedJobDef = released.CurJobDef;
                if (!released.Dead && released.jobs != null && releasedJobDef != null
                    && (releasedJobDef == RDFCubeDefOf.RDF_UseVacuumCube
                        || releasedJobDef == RDFCubeDefOf.RDF_LockedInVacuumCube
                        || IsCubeOnaholeJob(releasedJobDef)))
                {
                    released.jobs.EndCurrentJob(JobCondition.Succeeded);
                }

                if (applyThought && completedTicks >= 600)
                {
                    VacuumMoodUtility.ApplyThought(
                        released,
                        wasAssisted ? VacuumMoodContext.CubeAssisted : VacuumMoodContext.CubeVoluntary);
                }
            }

            return true;
        }

        private bool JobTargetsThisCube(Job job, JobDef expectedDef)
        {
            return job != null
                && job.def == expectedDef
                && job.GetTarget(TargetIndex.A).Thing == this;
        }

        private bool AssistJobMatches(Job job, Pawn targetPawn)
        {
            return job != null
                && job.def == RDFCubeDefOf.RDF_AssistIntoVacuumCube
                && job.GetTarget(TargetIndex.A).Thing == this
                && job.GetTarget(TargetIndex.B).Thing == targetPawn;
        }

        // Native Onahole/Metal-Frame rendering support. The conditional
        // integration DLL lets RimWorld render the spawned pawn normally and only
        // redirects its DrawPos to the visual center of this 2x2 Cube. This avoids
        // the upside-down / flickering result caused by manually invoking the pawn
        // renderer from inside the building draw pass.
        public Vector3 GetNativeOnaholeDrawPos(Vector3 normalPawnDrawPos)
        {
            Vector3 result = normalPawnDrawPos;
            Vector3 center = this.DrawPos;
            result.x = center.x;
            result.z = center.z;
            return ApplyReliefMotion(result);
        }

        public void DrawNativeOnaholeAfterPawn(
            Vector3 pawnDrawLoc,
            Vector3 vaginalOffset,
            Vector2 vaginalScale,
            Vector3 analOffset,
            Vector2 analScale)
        {
            if (liveOnaholeOccupant == null || Occupant != liveOnaholeOccupant)
            {
                return;
            }

            // PawnRenderer can enter more than one RenderPawnAt overload in one
            // Unity frame. Only draw the module/foreground pass once per frame.
            if (nativeOverlayFrame == Time.frameCount)
            {
                return;
            }
            nativeOverlayFrame = Time.frameCount;

            // Draw the supplied machine/cross-section graphics after the complete
            // native pawn render using Onahole's own race TransformData. The
            // chamber front bar is last, matching frame -> pawn -> machine -> bar.
            DrawOnaholeMachineAnimations(
                pawnDrawLoc,
                vaginalOffset, vaginalScale,
                analOffset, analScale);
            DrawOnaholeCrossSections(pawnDrawLoc);

            Vector3 overlayDrawLoc = this.DrawPos;
            // The base Cube graphic is on the building altitude while the native
            // occupant is on a pawn altitude. Anchor the foreground bar above the
            // actual pawn draw altitude so it cannot disappear behind the pawn.
            overlayDrawLoc.y = pawnDrawLoc.y + 0.060f;
            FrontOverlayGraphic.Draw(overlayDrawLoc, Rotation, this);
        }

        // With Onahole active, voluntary and assisted occupants remain spawned
        // and are rendered by RimWorld's normal pawn pipeline, like an Onahole
        // Metal Frame. Without Onahole, voluntary occupants still use the older
        // ThingOwner containment and therefore need the explicit fallback draw.
        public override void DynamicDrawPhaseAt(DrawPhase drawPhase, Vector3 drawLoc, bool flip = false)
        {
            base.DynamicDrawPhaseAt(drawPhase, drawLoc, flip);

            Pawn occupant = Occupant;
            if (occupant == null)
            {
                return;
            }

            // A live BeOnahole occupant is drawn once by RimWorld's normal pawn
            // renderer. The optional integration postfix then draws machines and
            // the front bar. Do not manually draw the pawn a second time here.
            if (occupant == liveOnaholeOccupant)
            {
                return;
            }

            Rot4 previousRotation = occupant.Rotation;
            occupant.Rotation = Rot4.South;
            VacuumRenderUtility.ActiveCubeRender = this;

            try
            {
                // Draw over the current placeholder cube art. Final cube state
                // textures will later provide a dedicated foreground/frame layer.
                Vector3 occupantDrawLoc = drawLoc;
                occupantDrawLoc.y += 0.02f;
                occupantDrawLoc = ApplyReliefMotion(occupantDrawLoc);
                occupant.DynamicDrawPhaseAt(drawPhase, occupantDrawLoc, false);

                // Replay the supplied Onahole machine loops and matching
                // cross-section presentation over the contained pawn.
                DrawOnaholeMachineAnimations(occupantDrawLoc);
                DrawOnaholeCrossSections(occupantDrawLoc);

                // Separate foreground layer: draw the chamber's center/front bar
                // after the held pawn. This produces the correct depth order:
                // cube body -> contained pawn -> front restraint/frame bar.
                // The texture is intentionally isolated so future Cube artwork can
                // replace the foreground without touching containment mechanics.
                Vector3 overlayDrawLoc = drawLoc;
                overlayDrawLoc.y += 0.04f;
                FrontOverlayGraphic.Draw(overlayDrawLoc, Rotation, this);
            }
            finally
            {
                VacuumRenderUtility.ActiveCubeRender = null;
                occupant.Rotation = previousRotation;
            }
        }

        protected override void Tick()
        {
            base.Tick();

            Pawn occupant = Occupant;
            if (occupant != null)
            {
                // A held pawn cannot walk, draft or accept normal map jobs. The
                // building owns the session timing and recreation while held.
                sessionTicks++;

                if (!IsPowered || occupant.Dead || occupant.Downed)
                {
                    ReleaseOccupantInternal(applyThought: true);
                    return;
                }

                string safetyReason;
                if (ShouldEmergencyRelease(occupant, out safetyReason))
                {
                    Messages.Message(
                        "Vacuum cube safety release for " + occupant.LabelShortCap + ": " + safetyReason + ".",
                        this,
                        MessageTypeDefOf.NeutralEvent);
                    ReleaseOccupantInternal(applyThought: true);
                    return;
                }

                if (reliefAnimationTicks > 0)
                {
                    reliefAnimationTicks--;
                }

                GainContainedNeeds(occupant);

                if (!assistedMode)
                {
                    if (struggleActive)
                    {
                        TickVoluntaryStruggle(occupant);
                        return;
                    }

                    bool recreationComplete = sessionTicks >= RecreationTargetTicks;

                    if (recreationComplete)
                    {
                        if (selfReleaseRequiresStruggle)
                        {
                            StartVoluntaryStruggle(occupant);
                        }
                        else
                        {
                            ReleaseOccupantInternal(applyThought: true);
                        }
                        return;
                    }
                }

                return;
            }

            // Pending assisted loading must not leave the cube permanently busy
            // if either the operator or target job is interrupted before entry.
            if (assistedPendingTarget != null)
            {
                if (!IsPowered || assistedPendingTarget.Dead || assistedPendingTarget.Downed
                    || !assistedPendingTarget.Spawned || assistedPendingTarget.Map != Map)
                {
                    ClearPendingAssistedUse();
                }
                else
                {
                    bool operatorStillAssisting = assistedOperator != null
                        && assistedOperator.Spawned
                        && AssistJobMatches(assistedOperator.CurJob, assistedPendingTarget);

                    bool targetStillEntering = JobTargetsThisCube(
                        assistedPendingTarget.CurJob,
                        RDFCubeDefOf.RDF_LockedInVacuumCube);

                    if (!operatorStillAssisting && !targetStillEntering)
                    {
                        ClearPendingAssistedUse();
                    }
                }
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

            Pawn occupant = Occupant;
            if (occupant != null)
            {
                Pawn capturedOccupant = occupant;

                if (OnaholeBridgeReady)
                {
                    if (CanExternalOnaholeUse(selPawn, capturedOccupant))
                    {
                        yield return new FloatMenuOption(
                            "Use " + capturedOccupant.LabelShort + " in vacuum cube",
                            delegate { BeginExternalOnaholeUse(selPawn); });
                    }
                    else if (IsEligibleExternalOnaholeUser(selPawn)
                        && !IsExternalOnaholeUserAllowed(selPawn))
                    {
                        yield return new FloatMenuOption(
                            "Use " + capturedOccupant.LabelShort + " in vacuum cube (not allowed by external-user settings)",
                            null);
                    }
                }

                if (CanExternalRelease(selPawn))
                {
                    yield return new FloatMenuOption(
                        "Release " + capturedOccupant.LabelShort + " from vacuum cube",
                        delegate { BeginExternalRelease(selPawn); });
                }
                else
                {
                    yield return new FloatMenuOption(
                        "Release " + capturedOccupant.LabelShort + " from vacuum cube (cannot reach controls)",
                        null);
                }
                yield break;
            }

            if (assistedPendingTarget != null)
            {
                if (selPawn == assistedOperator)
                {
                    yield return new FloatMenuOption(
                        "Cancel assisted vacuum-cube loading",
                        delegate { ClearPendingAssistedUse(); });
                }
                else
                {
                    yield return new FloatMenuOption("Vacuum cube (assisted loading in progress)", null);
                }
                yield break;
            }

            if (!IsUserAllowed(selPawn))
            {
                yield return new FloatMenuOption("Relax in vacuum cube (not allowed by cube settings)", null);
                yield break;
            }

            if (!IsPowered)
            {
                yield return new FloatMenuOption("Relax in vacuum cube (no power)", null);
                yield break;
            }

            if (!selPawn.CanReserve(this))
            {
                yield return new FloatMenuOption("Relax in vacuum cube (reserved)", null);
                yield break;
            }

            yield return new FloatMenuOption(
                "Relax in vacuum cube",
                delegate
                {
                    Job job = JobMaker.MakeJob(RDFCubeDefOf.RDF_UseVacuumCube, this);
                    job.targetB = UseCell;
                    selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                });

            IEnumerable<Pawn> candidates = selPawn.Map.mapPawns.FreeColonistsSpawned;
            foreach (Pawn candidate in candidates)
            {
                if (!CanBeginAssistedUse(selPawn, candidate))
                {
                    continue;
                }

                Pawn capturedTarget = candidate;
                yield return new FloatMenuOption(
                    "Assist " + capturedTarget.LabelShort + " into vacuum cube",
                    delegate { BeginAssistedUse(selPawn, capturedTarget); });
            }
        }

        public override string GetInspectString()
        {
            string text = base.GetInspectString();
            if (!string.IsNullOrEmpty(text))
            {
                text += "\n";
            }

            text += "Vacuum cube state: " + CurrentState.ToString().ToLowerInvariant();

            if (assistedPendingTarget != null)
            {
                text += "\nAssisted loading: " + assistedPendingTarget.LabelShort;
                if (assistedOperator != null)
                {
                    text += " (operator: " + assistedOperator.LabelShort + ")";
                }
            }
            else if (Occupant != null)
            {
                text += assistedMode ? "\nMode: assisted Onahole containment" : "\nMode: recreation";
                text += "\nContained occupant: " + Occupant.LabelShort;
                if (assistedMode)
                {
                    text += "\nJob: " + (Occupant.CurJobDef != null ? Occupant.CurJobDef.defName : "none");
                    text += "\nDriver: " + (Occupant.jobs != null && Occupant.jobs.curDriver != null
                        ? Occupant.jobs.curDriver.GetType().Name
                        : "none");
                }
                text += "\nSession: " + (sessionTicks / 60f).ToString("0.0") + " s";
                text += "\nAnal machine: " + (analMachineEnabled ? "on" : "off");
                text += " | Vaginal machine: " + (vaginalMachineEnabled ? "on" : "off");
                if (reliefAnimationTicks > 0)
                {
                    text += "\nMachine relief: active";
                }
                if (!assistedMode)
                {
                    text += "\nSelf-release struggle: " + (selfReleaseRequiresStruggle ? "enabled" : "disabled");
                    text += "\nSeal duration: " + SealDurationLabel;
                    if (struggleActive)
                    {
                        text += "\nEscape progress: " + (struggleProgress * 100f).ToString("0") + "%";
                        if (stuckNotified)
                        {
                            text += " (stuck - external release recommended)";
                        }
                    }
                }
            }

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

            Command_Action allowedUsers = new Command_Action();
            allowedUsers.defaultLabel = "Allowed occupants";
            allowedUsers.defaultDesc = "Choose which eligible adult colony pawns may enter this vacuum cube or be selected as its assisted occupant. Prisoners remain unsupported.";
            allowedUsers.icon = TexCommand.ForbidOff;
            allowedUsers.action = delegate
            {
                Find.WindowStack.Add(new Dialog_VacuumCubeAllowedUsers(this));
            };
            yield return allowedUsers;

            if (OnaholeBridgeReady)
            {
                Command_Action externalUsers = new Command_Action();
                externalUsers.defaultLabel = "Allowed external users";
                externalUsers.defaultDesc = "Choose which eligible adult colony pawns may use the contained pawn through Onahole/RJW. This is independent of who may enter the Cube.";
                externalUsers.icon = TexCommand.ForbidOff;
                externalUsers.action = delegate
                {
                    Find.WindowStack.Add(new Dialog_VacuumCubeExternalUsers(this));
                };
                yield return externalUsers;
            }

            Command_Toggle analToggle = new Command_Toggle();
            analToggle.defaultLabel = "Anal sex machine";
            analToggle.defaultDesc = "Enable the Cube's anal machine module. While occupied it animates, contributes stimulation, and participates in the Onahole-style relief cycle.";
            analToggle.icon = AnalMachineIcon;
            analToggle.isActive = delegate { return analMachineEnabled; };
            analToggle.toggleAction = delegate
            {
                analMachineEnabled = !analMachineEnabled;
                machineStimulationTicks = 0;
            };
            yield return analToggle;

            Command_Toggle vaginalToggle = new Command_Toggle();
            vaginalToggle.defaultLabel = "Vaginal sex machine";
            vaginalToggle.defaultDesc = "Enable the Cube's vaginal machine module. While occupied it animates, contributes stimulation, and participates in the Onahole-style relief cycle.";
            vaginalToggle.icon = VaginalMachineIcon;
            vaginalToggle.isActive = delegate { return vaginalMachineEnabled; };
            vaginalToggle.toggleAction = delegate
            {
                vaginalMachineEnabled = !vaginalMachineEnabled;
                machineStimulationTicks = 0;
            };
            yield return vaginalToggle;

            // RimWorld 1.6 keeps Gizmo.disabled/disabledReason non-public in some builds.
            // Only expose configuration commands while the cube is empty instead of
            // trying to mutate inaccessible Gizmo state. Current settings remain
            // visible in the inspect string while occupied.
            if (Occupant == null)
            {
                Command_Toggle struggleToggle = new Command_Toggle();
                struggleToggle.defaultLabel = "Self-release struggle";
                struggleToggle.defaultDesc = "When enabled, voluntary occupants must struggle free after their recreation cycle. Escape speed is driven mainly by Melee; Manipulation, body size and seal duration also matter.";
                struggleToggle.icon = TexCommand.RearmTrap;
                struggleToggle.isActive = delegate { return selfReleaseRequiresStruggle; };
                struggleToggle.toggleAction = delegate
                {
                    selfReleaseRequiresStruggle = !selfReleaseRequiresStruggle;
                };
                yield return struggleToggle;

                Command_Action durationCommand = new Command_Action();
                durationCommand.defaultLabel = "Seal duration: " + SealDurationLabel;
                durationCommand.defaultDesc = "Cycle voluntary sealing duration. Longer settings also make self-release struggle harder.";
                durationCommand.icon = TexCommand.DesirePower;
                durationCommand.action = delegate
                {
                    sealDurationMode++;
                    if (sealDurationMode > 2)
                    {
                        sealDurationMode = 0;
                    }
                };
                yield return durationCommand;
            }
        }

        public ThingOwner GetDirectlyHeldThings()
        {
            return InnerContainer;
        }

        public void GetChildHolders(List<IThingHolder> outChildren)
        {
            ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            // ThingOwner is already bound to this building by its constructor.
            // RimWorld 1.6 keeps ThingOwner.owner non-public; no extra assignment is required.
            base.SpawnSetup(map, respawningAfterLoad);
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            // Never let a contained pawn vanish with the building.
            if (Spawned && Occupant != null)
            {
                ReleaseOccupantInternal(applyThought: true);
            }
            base.DeSpawn(mode);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref assistedMode, "rdfCubeAssistedMode", false);
            Scribe_Values.Look(ref sessionTicks, "rdfCubeSessionTicks", 0);
            Scribe_Values.Look(ref vaginalMachineEnabled, "rdfCubeVaginalMachineEnabled", true);
            Scribe_Values.Look(ref analMachineEnabled, "rdfCubeAnalMachineEnabled", true);
            Scribe_Values.Look(ref machineStimulationTicks, "rdfCubeMachineStimulationTicks", 0);
            Scribe_Values.Look(ref reliefAnimationTicks, "rdfCubeReliefAnimationTicks", 0);
            Scribe_Values.Look(ref allowAnyEligibleUser, "rdfCubeAllowAnyEligibleUser", true);
            // Read the v0.15 reference lists once for migration, then write only
            // stable string IDs from v0.15a onward.
            Scribe_Collections.Look(ref explicitlyAllowedUsersLegacy, "rdfCubeExplicitAllowedUsers", LookMode.Reference);
            Scribe_Collections.Look(ref explicitlyAllowedUserIds, "rdfCubeAllowedOccupantIdsV2", LookMode.Value);
            if (explicitlyAllowedUsersLegacy == null) explicitlyAllowedUsersLegacy = new List<Pawn>();
            if (explicitlyAllowedUserIds == null) explicitlyAllowedUserIds = new List<string>();

            Scribe_Values.Look(ref allowAnyExternalOnaholeUser, "rdfCubeAllowAnyExternalOnaholeUser", true);
            Scribe_Collections.Look(ref explicitlyAllowedExternalUsersLegacy, "rdfCubeExplicitAllowedExternalUsers", LookMode.Reference);
            Scribe_Collections.Look(ref explicitlyAllowedExternalUserIds, "rdfCubeAllowedExternalIdsV2", LookMode.Value);
            if (explicitlyAllowedExternalUsersLegacy == null) explicitlyAllowedExternalUsersLegacy = new List<Pawn>();
            if (explicitlyAllowedExternalUserIds == null) explicitlyAllowedExternalUserIds = new List<string>();
            Scribe_Values.Look(ref selfReleaseRequiresStruggle, "rdfCubeSelfReleaseRequiresStruggle", true);
            Scribe_Values.Look(ref sealDurationMode, "rdfCubeSealDurationMode", 1);
            Scribe_Values.Look(ref struggleActive, "rdfCubeStruggleActive", false);
            Scribe_Values.Look(ref struggleProgress, "rdfCubeStruggleProgress", 0f);
            Scribe_Values.Look(ref struggleTicks, "rdfCubeStruggleTicks", 0);
            Scribe_Values.Look(ref stuckNotified, "rdfCubeStuckNotified", false);
            Scribe_Values.Look(ref struggleXpGained, "rdfCubeStruggleXpGained", 0f);
            Scribe_References.Look(ref assistedPendingTarget, "rdfCubePendingTarget");
            Scribe_References.Look(ref assistedOperator, "rdfCubeAssistedOperator");
            Scribe_References.Look(ref liveOnaholeOccupant, "rdfCubeAssistedSpawnedOccupant");
            Scribe_Deep.Look(ref innerContainer, "rdfCubeInnerContainer", this);

            if (innerContainer == null)
            {
                innerContainer = new ThingOwner<Thing>(this, LookMode.Deep, removeContentsIfDestroyed: false);
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (explicitlyAllowedUsersLegacy != null)
                {
                    for (int i = 0; i < explicitlyAllowedUsersLegacy.Count; i++)
                    {
                        Pawn oldPawn = explicitlyAllowedUsersLegacy[i];
                        string key = PermissionKey(oldPawn);
                        if (key != null && !explicitlyAllowedUserIds.Contains(key)) explicitlyAllowedUserIds.Add(key);
                    }
                    explicitlyAllowedUsersLegacy.Clear();
                }
                if (explicitlyAllowedExternalUsersLegacy != null)
                {
                    for (int i = 0; i < explicitlyAllowedExternalUsersLegacy.Count; i++)
                    {
                        Pawn oldPawn = explicitlyAllowedExternalUsersLegacy[i];
                        string key = PermissionKey(oldPawn);
                        if (key != null && !explicitlyAllowedExternalUserIds.Contains(key)) explicitlyAllowedExternalUserIds.Add(key);
                    }
                    explicitlyAllowedExternalUsersLegacy.Clear();
                }
                if (innerContainer.removeContentsIfDestroyed)
                {
                    innerContainer.removeContentsIfDestroyed = false;
                }
            }
        }
    }

    public class Dialog_VacuumCubeAllowedUsers : Window
    {
        private readonly Building_VacuumCube cube;
        private Vector2 scrollPosition = Vector2.zero;

        public Dialog_VacuumCubeAllowedUsers(Building_VacuumCube cube)
        {
            this.cube = cube;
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
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 38f), "Vacuum cube - allowed occupants");
            Text.Font = GameFont.Small;

            Rect explanation = new Rect(inRect.x, inRect.y + 42f, inRect.width, 54f);
            Widgets.Label(explanation, "Choose who may enter or be assisted into this cube. Only adult player pawns are eligible; prisoner support remains disabled.");

            bool allowAll = cube.AllowAnyEligibleUser;
            Rect allowAllRect = new Rect(inRect.x, inRect.y + 102f, inRect.width, 34f);
            Widgets.CheckboxLabeled(allowAllRect, "Allow any eligible adult colony pawn", ref allowAll);
            cube.AllowAnyEligibleUser = allowAll;

            Rect lineRect = new Rect(inRect.x, inRect.y + 142f, inRect.width, 2f);
            Widgets.DrawLineHorizontal(lineRect.x, lineRect.y, lineRect.width);

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y + 152f, inRect.width, 34f), "Specific allowed pawns");
            Text.Font = GameFont.Small;

            Rect outRect = new Rect(inRect.x, inRect.y + 190f, inRect.width, inRect.height - 230f);
            List<Pawn> candidates = cube.AllowedMenuCandidates();
            float rowHeight = 42f;
            Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, candidates.Count * rowHeight + 8f);
            Widgets.BeginScrollView(outRect, ref scrollPosition, viewRect);

            for (int i = 0; i < candidates.Count; i++)
            {
                Pawn pawn = candidates[i];
                Rect row = new Rect(0f, i * rowHeight, viewRect.width, rowHeight);
                if ((i & 1) == 1)
                {
                    Widgets.DrawLightHighlight(row);
                }

                Rect iconRect = new Rect(row.x + 2f, row.y + 3f, 36f, 36f);
                Widgets.ThingIcon(iconRect, pawn);
                Rect labelRect = new Rect(iconRect.xMax + 8f, row.y, row.width - 92f, row.height);
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(labelRect, pawn.LabelCap);
                Text.Anchor = TextAnchor.UpperLeft;

                bool allowed = cube.IsExplicitlyAllowed(pawn);
                Rect checkRect = new Rect(row.xMax - 42f, row.y + 5f, 32f, 32f);
                Widgets.Checkbox(checkRect.position, ref allowed, 32f);
                cube.SetExplicitlyAllowed(pawn, allowed);
            }

            Widgets.EndScrollView();

            if (cube.AllowAnyEligibleUser)
            {
                Rect note = new Rect(inRect.x, inRect.yMax - 34f, inRect.width, 30f);
                GUI.color = Color.gray;
                Widgets.Label(note, "'Allow any' is active; the specific list is saved for later use.");
                GUI.color = Color.white;
            }
        }
    }

    public class Dialog_VacuumCubeExternalUsers : Window
    {
        private readonly Building_VacuumCube cube;
        private Vector2 scrollPosition = Vector2.zero;

        public Dialog_VacuumCubeExternalUsers(Building_VacuumCube cube)
        {
            this.cube = cube;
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
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 38f), "Vacuum cube - allowed external users");
            Text.Font = GameFont.Small;

            Rect explanation = new Rect(inRect.x, inRect.y + 42f, inRect.width, 66f);
            Widgets.Label(explanation, "Controls who may approach an occupied cube and use its contained pawn through the real Onahole/RJW UseOnahole job. Occupant permissions are configured separately.");

            bool allowAll = cube.AllowAnyExternalOnaholeUser;
            Rect allowAllRect = new Rect(inRect.x, inRect.y + 112f, inRect.width, 34f);
            Widgets.CheckboxLabeled(allowAllRect, "Allow any eligible adult colony pawn", ref allowAll);
            cube.AllowAnyExternalOnaholeUser = allowAll;

            Rect lineRect = new Rect(inRect.x, inRect.y + 152f, inRect.width, 2f);
            Widgets.DrawLineHorizontal(lineRect.x, lineRect.y, lineRect.width);

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y + 162f, inRect.width, 34f), "Specific allowed external users");
            Text.Font = GameFont.Small;

            Rect outRect = new Rect(inRect.x, inRect.y + 200f, inRect.width, inRect.height - 240f);
            List<Pawn> candidates = cube.ExternalAllowedMenuCandidates();
            float rowHeight = 42f;
            Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, candidates.Count * rowHeight + 8f);
            Widgets.BeginScrollView(outRect, ref scrollPosition, viewRect);

            for (int i = 0; i < candidates.Count; i++)
            {
                Pawn pawn = candidates[i];
                Rect row = new Rect(0f, i * rowHeight, viewRect.width, rowHeight);
                if ((i & 1) == 1)
                {
                    Widgets.DrawLightHighlight(row);
                }

                Rect iconRect = new Rect(row.x + 2f, row.y + 3f, 36f, 36f);
                Widgets.ThingIcon(iconRect, pawn);
                Rect labelRect = new Rect(iconRect.xMax + 8f, row.y, row.width - 92f, row.height);
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(labelRect, pawn.LabelCap);
                Text.Anchor = TextAnchor.UpperLeft;

                bool allowed = cube.IsExplicitlyAllowedExternalUser(pawn);
                Rect checkRect = new Rect(row.xMax - 42f, row.y + 5f, 32f, 32f);
                Widgets.Checkbox(checkRect.position, ref allowed, 32f);
                cube.SetExplicitlyAllowedExternalUser(pawn, allowed);
            }

            Widgets.EndScrollView();

            if (cube.AllowAnyExternalOnaholeUser)
            {
                Rect note = new Rect(inRect.x, inRect.yMax - 34f, inRect.width, 30f);
                GUI.color = Color.gray;
                Widgets.Label(note, "'Allow any' is active; the specific list is saved for later use.");
                GUI.color = Color.white;
            }
        }
    }

    // Uses RimWorld's existing joy selection. Once the pawn reaches the cube,
    // the building takes ownership of the timed recreation session.
    public class JoyGiver_VacuumCube : JoyGiver
    {
        public override Job TryGiveJob(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null || pawn.RaceProps == null || !pawn.RaceProps.Humanlike)
            {
                return null;
            }

            List<Thing> cubes = pawn.Map.listerThings.ThingsOfDef(RDFCubeDefOf.RDF_VacuumCube);
            if (cubes == null || cubes.Count == 0)
            {
                return null;
            }

            Building_VacuumCube bestCube = null;
            float bestDistance = 999999f;

            for (int i = 0; i < cubes.Count; i++)
            {
                Building_VacuumCube cube = cubes[i] as Building_VacuumCube;
                if (cube == null || !cube.AvailableFor(pawn))
                {
                    continue;
                }

                float dist = pawn.Position.DistanceToSquared(cube.Position);
                if (dist < bestDistance)
                {
                    bestDistance = dist;
                    bestCube = cube;
                }
            }

            if (bestCube == null)
            {
                return null;
            }

            Job job = JobMaker.MakeJob(RDFCubeDefOf.RDF_UseVacuumCube, bestCube);
            job.targetB = bestCube.UseCell;
            return job;
        }
    }

    public class JobDriver_UseVacuumCube : JobDriver
    {
        private Building_VacuumCube Cube
        {
            get { return job.GetTarget(TargetIndex.A).Thing as Building_VacuumCube; }
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOn(delegate
            {
                Building_VacuumCube cube = Cube;
                return cube == null || !cube.IsPowered || cube.Occupant != null;
            });

            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);
            yield return Toils_General.Wait(30, TargetIndex.A);

            Toil enter = ToilMaker.MakeToil("RDF_EnterVacuumCubeV2");
            enter.initAction = delegate
            {
                Building_VacuumCube cube = Cube;
                if (cube != null)
                {
                    cube.TryEnterPawn(pawn, assisted: false);
                }
            };
            enter.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return enter;
        }
    }

    // Operator starts the target's forced entry job. The target still walks to
    // the chamber under its own locomotion; once entry happens it becomes a held
    // pawn and therefore cannot draft, path or accept other map work.
    public class JobDriver_AssistIntoVacuumCube : JobDriver
    {
        private Building_VacuumCube Cube
        {
            get { return job.GetTarget(TargetIndex.A).Thing as Building_VacuumCube; }
        }

        private Pawn TargetPawn
        {
            get { return job.GetTarget(TargetIndex.B).Thing as Pawn; }
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetB, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOnDestroyedOrNull(TargetIndex.B);
            this.FailOn(delegate
            {
                Building_VacuumCube cube = Cube;
                Pawn target = TargetPawn;
                return cube == null || target == null || !cube.IsPowered
                    || (!cube.IsPendingTarget(target) && !cube.IsAssistedUser(target));
            });

            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.Touch);

            Toil startTarget = ToilMaker.MakeToil("RDF_StartVacuumCubeV2Target");
            startTarget.initAction = delegate
            {
                Building_VacuumCube cube = Cube;
                Pawn target = TargetPawn;
                if (cube == null || target == null || !cube.IsPendingTarget(target))
                {
                    return;
                }

                if (target.drafter != null && target.drafter.Drafted)
                {
                    target.drafter.Drafted = false;
                }

                Job targetJob = JobMaker.MakeJob(RDFCubeDefOf.RDF_LockedInVacuumCube, cube);
                targetJob.targetB = cube.UseCell;
                target.jobs.TryTakeOrderedJob(targetJob, JobTag.Misc);
            };
            startTarget.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return startTarget;

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil waitForEntry = ToilMaker.MakeToil("RDF_WaitForVacuumCubeV2Entry");
            waitForEntry.tickAction = delegate
            {
                Building_VacuumCube cube = Cube;
                Pawn target = TargetPawn;
                if (cube == null || target == null || !cube.IsPowered
                    || cube.IsAssistedUser(target) || !cube.IsPendingTarget(target))
                {
                    ReadyForNextToil();
                }
            };
            waitForEntry.defaultCompleteMode = ToilCompleteMode.Delay;
            waitForEntry.defaultDuration = 2500;
            yield return waitForEntry;

            AddFinishAction(delegate
            {
                Building_VacuumCube cube = Cube;
                Pawn target = TargetPawn;
                if (cube != null && target != null && !cube.IsAssistedUser(target))
                {
                    cube.CancelPendingFor(target);
                }
            });
        }
    }

    // External release is an actual colony job rather than an instant remote
    // button.  The helper walks to the Cube controls, operates them briefly,
    // then the building performs its normal safe release/restoration path.
    public class JobDriver_ReleaseVacuumCube : JobDriver
    {
        private Building_VacuumCube Cube
        {
            get { return job.GetTarget(TargetIndex.A).Thing as Building_VacuumCube; }
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            // A held pawn may still own an old reservation in heavily modded
            // games.  Rescue/release must never be blocked by that reservation.
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOn(delegate
            {
                Building_VacuumCube cube = Cube;
                return cube == null || cube.Occupant == null;
            });

            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);
            yield return Toils_General.Wait(180, TargetIndex.A);

            Toil release = ToilMaker.MakeToil("RDF_ReleaseVacuumCubeOccupant");
            release.initAction = delegate
            {
                Building_VacuumCube cube = Cube;
                if (cube != null)
                {
                    cube.ReleaseOccupant();
                }
            };
            release.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return release;
        }
    }

    // In V2 this is an ENTRY job only. There is no permanent lock toil: after
    // the pawn reaches the cube, TryEnterPawn despawns it into the ThingOwner.
    public class JobDriver_LockedInVacuumCube : JobDriver
    {
        private Building_VacuumCube Cube
        {
            get { return job.GetTarget(TargetIndex.A).Thing as Building_VacuumCube; }
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOn(delegate
            {
                Building_VacuumCube cube = Cube;
                return cube == null || !cube.IsPowered
                    || (!cube.IsPendingTarget(pawn) && !cube.IsAssistedUser(pawn));
            });

            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);
            yield return Toils_General.Wait(30, TargetIndex.A);

            Toil enter = ToilMaker.MakeToil("RDF_EnterAssistedVacuumCubeV2");
            enter.initAction = delegate
            {
                Building_VacuumCube cube = Cube;
                if (cube != null)
                {
                    cube.TryEnterPawn(pawn, assisted: true);
                }
            };
            enter.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return enter;
        }
    }
}

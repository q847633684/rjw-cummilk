using System;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using rjw;
using RJW_Onahole.Extensions;
using RJW_Onahole.Jobs;
using RJW_Onahole.Data;
using RJW_Onahole.Utilities;

namespace RDF.Furniture.Onahole
{
    // Loaded only when rim.job.world.onahole.ext is active (see loadFolders.xml).
    // Keep the real BeOnahole JobDef so Onahole, RJW and Facial Animation see
    // exactly the job they already understand. We only replace its driver class
    // with a subclass that adds a Vacuum-Cube branch and delegates normal beds
    // back to the original JobDriver_BeOnahole implementation.
    [StaticConstructorOnStartup]
    public static class RDFOnaholeBootstrap
    {
        public static Harmony Harmony;

        static RDFOnaholeBootstrap()
        {
            // v0.15a: do NOT replace Onahole's global BeOnahole/UseOnahole
            // JobDef drivers.  Older RDF builds did that, which caused ordinary
            // Onahole jobs to serialize RDF-only driver class names into saves.
            // The conditional folder now supplies RDF-specific JobDefs whose
            // drivers subclass the real Onahole drivers instead.
            Building_VacuumCube.OnaholeIntegrationLoaded = true;
            Building_DisplayPod.OnaholeIntegrationLoaded = true;
            Building_RDFCaptureSinkhole.OnaholeIntegrationLoaded = true;
            Log.Message("[RDF Furniture] v0.20b Onahole integration loaded (Vacuum Cube + persistent Display Pod + Capture Sinkhole machines).");

            Harmony = new Harmony("rdf.rubberdollfactory.furniture.onahole");
            Harmony.PatchAll(Assembly.GetExecutingAssembly());
        }
    }


    // Captured sinkhole pawns are visually underground and are not valid combat
    // threats while the trap owns them. RimWorld attack target finders already
    // honor Pawn.ThreatDisabled, so this keeps colonists/animals/combat AI from
    // selecting the captive without changing the pawn's faction or prisoner state.
    [HarmonyPatch(typeof(Pawn), "ThreatDisabled")]
    public static class Patch_Pawn_ThreatDisabled_RDFSinkhole
    {
        public static void Postfix(Pawn __instance, ref bool __result)
        {
            if (__result || __instance == null) return;
            if (RDFCaptureSinkholeUtility.TrapForCurrentOccupant(__instance) != null)
            {
                __result = true;
            }
        }
    }

    // Secondary safety net for non-standard targeters, direct player orders,
    // stray projectiles and AoE. If the pawn is the live occupant of an RDF
    // capture sinkhole, absorb damage at Thing.TakeDamage before vanilla applies
    // injuries. This does not protect the pawn after release.
    [HarmonyPatch(typeof(Thing), "TakeDamage")]
    public static class Patch_Thing_TakeDamage_RDFSinkhole
    {
        public static bool Prefix(Thing __instance, ref DamageWorker.DamageResult __result)
        {
            Pawn pawn = __instance as Pawn;
            if (pawn == null || RDFCaptureSinkholeUtility.TrapForCurrentOccupant(pawn) == null)
            {
                return true;
            }

            __result = new DamageWorker.DamageResult();
            return false;
        }
    }

    internal static class RDFCertaintyUtility
    {
        private static readonly FieldInfo IdeoField = AccessTools.Field(typeof(Pawn), "ideo");

        public static float Snapshot(Pawn pawn)
        {
            float value;
            return TryGet(pawn, out value) ? value : -1f;
        }

        public static void RestoreFloor(Pawn pawn, float floor)
        {
            if (floor < 0f || pawn == null || !ModsConfig.IdeologyActive || IdeoField == null)
            {
                return;
            }
            object tracker = IdeoField.GetValue(pawn);
            if (tracker == null)
            {
                return;
            }
            PropertyInfo certainty = tracker.GetType().GetProperty(
                "Certainty", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (certainty == null || !certainty.CanRead || !certainty.CanWrite)
            {
                return;
            }
            object raw = certainty.GetValue(tracker, null);
            if (!(raw is float))
            {
                return;
            }
            float current = (float)raw;
            if (current < floor)
            {
                certainty.SetValue(tracker, floor, null);
            }
        }

        private static bool TryGet(Pawn pawn, out float value)
        {
            value = 0f;
            if (pawn == null || !ModsConfig.IdeologyActive || IdeoField == null)
            {
                return false;
            }
            object tracker = IdeoField.GetValue(pawn);
            if (tracker == null)
            {
                return false;
            }
            PropertyInfo certainty = tracker.GetType().GetProperty(
                "Certainty", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (certainty == null || !certainty.CanRead)
            {
                return false;
            }
            object raw = certainty.GetValue(tracker, null);
            if (!(raw is float))
            {
                return false;
            }
            value = (float)raw;
            return true;
        }
    }

    public class JobDriver_BeOnahole_RDFCompatible : JobDriver_BeOnahole
    {
        private static readonly FieldInfo LastStimulationField = typeof(JobDriver_BeOnahole).GetField(
            "lastStimulation", BindingFlags.Instance | BindingFlags.NonPublic);
        private float rdfCertaintyFloor = -1f;
        private bool rdfSexPropsWarningLogged;

        private bool EnsureRDFMachineSexProps()
        {
            if (pawn == null) return false;
            try
            {
                SexProps props = SexUtility.SelectSextype(pawn, null, false, false);
                if (props == null)
                {
                    if (!rdfSexPropsWarningLogged)
                    {
                        rdfSexPropsWarningLogged = true;
                        Log.Warning("[RDF Furniture] Onahole 3.2.6 could not create machine SexProps for " + pawn.LabelShort + "; stimulation is skipped instead of throwing.");
                    }
                    this.Sexprops = null;
                    return false;
                }
                props.pawn = pawn;
                props.partner = null;
                props.isRape = true;
                props.isWhoring = false;
                this.Sexprops = props;
                return true;
            }
            catch (Exception ex)
            {
                if (!rdfSexPropsWarningLogged)
                {
                    rdfSexPropsWarningLogged = true;
                    Log.Warning("[RDF Furniture] Onahole machine SexProps initialization failed for " + pawn.LabelShort + ": " + ex.Message);
                }
                this.Sexprops = null;
                return false;
            }
        }

        private Building_VacuumCube Cube
        {
            get { return job == null ? null : job.GetTarget(TargetIndex.B).Thing as Building_VacuumCube; }
        }

        private Building_DisplayPod Pod
        {
            get { return job == null ? null : job.GetTarget(TargetIndex.B).Thing as Building_DisplayPod; }
        }

        private Building_RDFCaptureSinkhole Sinkhole
        {
            get { return job == null ? null : job.GetTarget(TargetIndex.B).Thing as Building_RDFCaptureSinkhole; }
        }

        public override Rot4 ForcedLayingRotation
        {
            get
            {
                if (Cube != null || Pod != null || Sinkhole != null) return Rot4.South;
                return base.ForcedLayingRotation;
            }
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            Building_VacuumCube cube = Cube;
            Building_DisplayPod pod = Pod;
            Building_RDFCaptureSinkhole sinkhole = Sinkhole;
            if (cube == null && pod == null && sinkhole == null)
            {
                IEnumerable<Toil> original = base.MakeNewToils();
                if (original != null)
                {
                    foreach (Toil toil in original) yield return toil;
                }
                yield break;
            }

            pawn.jobs.posture = PawnPosture.LayingInBedFaceUp;
            EnsureRDFMachineSexProps();
            // Sinkhole occupant flow is occupant-only. No external use job is generated for it yet;
            // the Onahole driver is reused only because it provides a stable never-ending held state
            // and clean native DrawPos rendering through the existing compatibility bridge.
            // Preserve the existing Onahole occupant semantics. Certainty is
            // protected separately below so this pass does not alter RJW mood,
            // preference, role or interaction behavior beyond the requested fix.
            this.neverendingsex = true;
            rdfCertaintyFloor = RDFCertaintyUtility.Snapshot(pawn);

            this.AddEndCondition(delegate
            {
                if (cube != null)
                {
                    if (!cube.Spawned || !cube.IsPowered || !cube.IsLiveOnaholeUser(pawn))
                        return JobCondition.Succeeded;
                }
                else if (pod != null)
                {
                    if (!pod.Spawned || !pod.IsPowered || !pod.PersistentDisplay
                        || !pod.IsLiveOnaholeUser(pawn) || pod.ShouldSafetyRelease(pawn))
                        return JobCondition.Succeeded;
                }
                else
                {
                    if (!sinkhole.Spawned || !sinkhole.IsLiveOnaholeUser(pawn))
                        return JobCondition.Succeeded;
                }
                return JobCondition.Ongoing;
            });

            this.AddFinishAction(delegate(JobCondition condition)
            {
                if (sinkhole == null)
                {
                    RDFCertaintyUtility.RestoreFloor(pawn, rdfCertaintyFloor);
                }
                if (sinkhole != null && pawn != null && pawn.jobs != null)
                {
                    pawn.jobs.posture = PawnPosture.Standing;
                }
                if (cube != null) cube.NotifyOnaholeJobEnded(pawn);
                else if (pod != null) pod.NotifyOnaholeJobEnded(pawn);
            });

            Toil contained = ToilMaker.MakeToil(sinkhole != null ? "RDF_RealBeOnaholeInSinkhole" : (pod != null
                ? "RDF_RealBeOnaholeInDisplayPod" : "RDF_RealBeOnaholeInVacuumCube"));
            contained.defaultCompleteMode = ToilCompleteMode.Never;
            contained.handlingFacing = true;
            contained.socialMode = RandomSocialMode.Off;
            contained.initAction = delegate
            {
                if (pawn.pather != null) pawn.pather.StopDead();
                pawn.jobs.curDriver.asleep = false;
                pawn.jobs.posture = PawnPosture.LayingInBedFaceUp;
                pawn.Position = cube != null ? cube.Position : (pod != null ? pod.Position : sinkhole.Position);
                pawn.Rotation = Rot4.South;
                PortraitsCache.SetDirty(pawn);
                GlobalTextureAtlasManager.TryMarkPawnFrameSetDirty(pawn);
            };
            contained.tickAction = delegate
            {
                bool valid = cube != null
                    ? cube.IsPowered && cube.IsLiveOnaholeUser(pawn)
                    : (pod != null
                        ? pod.IsPowered && pod.PersistentDisplay && pod.IsLiveOnaholeUser(pawn)
                            && !pod.ShouldSafetyRelease(pawn)
                        : sinkhole.IsLiveOnaholeUser(pawn));
                if (!valid) return;

                IntVec3 devicePosition = cube != null ? cube.Position : (pod != null ? pod.Position : sinkhole.Position);
                if (pawn.Position != devicePosition) pawn.Position = devicePosition;
                pawn.Rotation = Rot4.South;
                pawn.jobs.curDriver.asleep = false;

                if (pod != null) pod.NotifyPersistentOnaholeTick(pawn);

                if (pawn.IsHashIntervalTick(60))
                {
                    int beforeOrgasms = this.orgasms;
                    bool vaginal = sinkhole != null ? true : (cube != null ? cube.VaginalMachineEnabled : pod.VaginalMachineEnabled);
                    bool anal = sinkhole != null ? true : (cube != null ? cube.AnalMachineEnabled : pod.AnalMachineEnabled);
                    bool sexPropsReady = this.Sexprops != null || EnsureRDFMachineSexProps();
                    if (sexPropsReady && vaginal) this.AddOrgasmProgress(Rand.RangeInclusive(5, 10));
                    if (sexPropsReady && anal) this.AddOrgasmProgress(Rand.RangeInclusive(5, 10));
                    if ((vaginal || anal) && LastStimulationField != null)
                        LastStimulationField.SetValue(this, Find.TickManager.TicksGame);
                    if (this.orgasms > beforeOrgasms)
                    {
                        if (cube != null) cube.NotifyRealOnaholeRelief(pawn);
                        else if (pod != null) pod.NotifyRealOnaholeRelief(pawn);
                    }
                    if (sinkhole == null)
                    {
                        RDFCertaintyUtility.RestoreFloor(pawn, rdfCertaintyFloor);
                    }
                }
            };
            yield return contained;
        }
    }

    public class JobDriver_UseOnahole_RDFCompatible : JobDriver_UseOnahole
    {
        private static readonly FieldInfo FinishedField = typeof(JobDriver_UseOnahole).GetField(
            "finished", BindingFlags.Instance | BindingFlags.NonPublic);
        private bool rdfDamageTaken;
        private float userCertaintyFloor = -1f;
        private float partnerCertaintyFloor = -1f;

        private Building_VacuumCube Cube
        {
            get { return job == null ? null : job.GetTarget(TargetIndex.B).Thing as Building_VacuumCube; }
        }
        private Building_DisplayPod Pod
        {
            get { return job == null ? null : job.GetTarget(TargetIndex.B).Thing as Building_DisplayPod; }
        }

        private Building_RDFCaptureSinkhole Sinkhole
        {
            get { return job == null ? null : job.GetTarget(TargetIndex.B).Thing as Building_RDFCaptureSinkhole; }
        }
        private Pawn DevicePartner
        {
            get { return job == null ? null : job.GetTarget(TargetIndex.A).Pawn; }
        }
        private bool CanDeviceUse(Pawn user, Pawn target)
        {
            Building_VacuumCube cube = Cube;
            if (cube != null) return cube.CanExternalOnaholeUse(user, target);
            Building_DisplayPod pod = Pod;
            return pod != null && pod.CanExternalOnaholeUse(user, target);
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (Cube == null && Pod == null) return base.TryMakePreToilReservations(errorOnFailed);
            Pawn targetPawn = DevicePartner;
            if (targetPawn == null || !CanDeviceUse(pawn, targetPawn)
                || !(targetPawn.jobs.curDriver is JobDriver_BeOnahole)
                || !targetPawn.IsFreeOnahole(pawn)) return false;
            bool canReserve = pawn.Reserve(targetPawn, job, 1, -1, null, errorOnFailed, true);
            if (!canReserve) return false;
            JobDriver_BeOnahole driver = targetPawn.jobs.curDriver as JobDriver_BeOnahole;
            if (driver != null)
            {
                driver.AddPartner(pawn);
                return true;
            }
            pawn.ClearReservationsForJob(job);
            return false;
        }

        public override void Notify_DamageTaken(DamageInfo dinfo)
        {
            base.Notify_DamageTaken(dinfo);
            rdfDamageTaken = true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            Building_VacuumCube cube = Cube;
            Building_DisplayPod pod = Pod;
            Building_RDFCaptureSinkhole sinkhole = Sinkhole;
            if (cube == null && pod == null && sinkhole == null)
            {
                IEnumerable<Toil> original = base.MakeNewToils();
                if (original != null) foreach (Toil toil in original) yield return toil;
                yield break;
            }

            Pawn initialPartner = DevicePartner;
            userCertaintyFloor = RDFCertaintyUtility.Snapshot(pawn);
            partnerCertaintyFloor = RDFCertaintyUtility.Snapshot(initialPartner);
            setup_ticks();
            this.neverendingsex = false;

            this.FailOnDespawnedNullOrForbidden(iTarget);
            this.FailOn(delegate
            {
                Pawn partner = DevicePartner;
                return partner == null || !CanDeviceUse(pawn, partner);
            });
            this.FailOn(delegate { return !pawn.CanReserve(DevicePartner, 1, -1); });
            this.FailOn(delegate
            {
                Pawn partner = DevicePartner;
                return partner == null || !partner.IsFreeOnahole(pawn);
            });
            this.FailOn(delegate { return pawn.Drafted; });
            this.FailOn(delegate
            {
                Pawn partner = DevicePartner;
                return partner == null || !partner.IsOnahole();
            });
            this.FailOn(delegate { return pawn.InMentalState; });
            this.FailOn(delegate { return rdfDamageTaken; });

            this.AddFinishAction(delegate(JobCondition condition)
            {
                base.OnaholeFinishAction();
                RDFCertaintyUtility.RestoreFloor(pawn, userCertaintyFloor);
                RDFCertaintyUtility.RestoreFloor(initialPartner, partnerCertaintyFloor);
            });

            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.InteractionCell)
                .FailOnForbidden(TargetIndex.B);

            Toil startPartnerJob = new Toil();
            startPartnerJob.defaultCompleteMode = ToilCompleteMode.Instant;
            startPartnerJob.socialMode = RandomSocialMode.Off;
            startPartnerJob.initAction = delegate
            {
                Pawn partner = DevicePartner;
                JobDriver_BeOnahole driver = partner != null ? partner.jobs.curDriver as JobDriver_BeOnahole : null;
                if (driver != null)
                {
                    driver.AddPartner(pawn);
                    driver.asleep = false;
                }
            };
            yield return startPartnerJob;

            Toil sexToil = new Toil();
            sexToil.defaultCompleteMode = ToilCompleteMode.Never;
            sexToil.defaultDuration = duration;
            sexToil.handlingFacing = true;
            sexToil.initAction = delegate
            {
                Pawn partner = DevicePartner;
                if (partner == null) return;
                // Preserve the Display Pod's established clothed-display behavior.
                // The Vacuum Cube keeps its existing strip behavior.
                if (cube != null && RJWSettings.rape_stripping && (partner.IsColonist || pawn.IsColonist))
                    partner.StripSafe();
                JobDriver_BeOnahole driver = partner.jobs.curDriver as JobDriver_BeOnahole;
                if (driver != null) driver.AddPartner(pawn);
                Start();
            };
            sexToil.tickAction = delegate
            {
                Pawn partner = DevicePartner;
                if (partner == null)
                {
                    ReadyForNextToil();
                    return;
                }
                if (pawn.IsHashIntervalTick(ticks_between_hearts))
                {
                    ThrowMetaIconF(pawn.Position, pawn.Map, FleckDefOf.Heart);
                    if (xxx.is_masochist(partner) || xxx.is_psychopath(partner))
                        ThrowMetaIconF(partner.Position, pawn.Map, FleckDefOf.Heart);
                    else ThrowMetaIconF(partner.Position, pawn.Map, xxx.mote_noheart);
                }
                SexUtility.reduce_rest(partner, 1);
                SexUtility.reduce_rest(pawn, 2);
                try { SexTick(pawn, partner); }
                catch (NullReferenceException) { }
                RDFCertaintyUtility.RestoreFloor(pawn, userCertaintyFloor);
                RDFCertaintyUtility.RestoreFloor(partner, partnerCertaintyFloor);
                if (ticks_left <= 0)
                {
                    if (FinishedField != null) FinishedField.SetValue(this, true);
                    ReadyForNextToil();
                }
            };

            if (this.Sexprops == null)
                this.Sexprops = this.pawn.GetRJWPawnData().SexProps
                    ?? SexUtility.SelectSextype(pawn, DevicePartner, true, false);
            if (this.Sexprops != null)
            {
                this.Sexprops.isRevese = this.Sexprops.IsSexReverse();
            }
            this.neverendingsex = false;
            yield return sexToil;
        }
    }

    internal static class RDFExternalUseUtility
    {
        private static bool CommonGate(Pawn pawn, Pawn target, Thing device, out float score)
        {
            score = 0f;
            if (pawn == null || target == null || device == null || pawn.Map == null) return false;
            if (!xxx.is_hornyorfrustrated(pawn) || !xxx.can_be_fucked(target)) return false;
            if (!pawn.CanReserve(target, 1, -1, null, false) || !target.IsFreeOnahole(pawn)) return false;
            if (target.IsForbiddenHeld(pawn)) return false;
            if (!RJWSettings.WildMode)
            {
                if (pawn.IsDesignatedComfort() || pawn.IsDesignatedBreeding()) return false;
                if (!xxx.is_healthy_enough(pawn)) return false;
                if (pawn.RaceProps.Humanlike && xxx.is_asexual(pawn)) return false;
            }
            if (!pawn.CanReach(device, PathEndMode.InteractionCell, Danger.Some)) return false;
            score = pawn.WouldFuck(target);
            return score >= 0.1f || pawn.RaceProps.IsMechanoid;
        }

        public static bool CanUseAutomatically(Pawn pawn, Building_VacuumCube cube, out float score)
        {
            score = 0f;
            if (cube == null || !cube.CanExternalOnaholeUse(pawn, cube.Occupant)) return false;
            return CommonGate(pawn, cube.Occupant, cube, out score);
        }

        public static bool CanUseAutomatically(Pawn pawn, Building_DisplayPod pod, out float score)
        {
            score = 0f;
            if (pod == null || !pod.PersistentDisplay || !pod.CanExternalOnaholeUse(pawn, pod.ActiveUser)) return false;
            return CommonGate(pawn, pod.ActiveUser, pod, out score);
        }
    }

    // Onahole's normal JobGiver searches Building_OnaholeBed instances only.
    // If it did not find a normal Onahole job, offer an occupied RDF Cube using
    // the same horniness/interest/reservation gate and Onahole scoring. This keeps
    // normal Onahole furniture authoritative while making Cubes participate in
    // the same autonomous behavior when an external user is allowed.
    [HarmonyPatch(typeof(JobGiver_UseOnahole), "TryGiveJob")]
    public static class Patch_JobGiver_UseOnahole_RDFCube
    {
        private class Candidate
        {
            public Thing device;
            public Pawn target;
            public float score;
        }

        public static void Postfix(Pawn pawn, ref Job __result)
        {
            if (__result != null || pawn == null || pawn.Map == null) return;
            List<Candidate> targets = new List<Candidate>();

            List<Thing> cubes = pawn.Map.listerThings.ThingsOfDef(RDFCubeDefOf.RDF_VacuumCube);
            if (cubes != null)
            {
                for (int i = 0; i < cubes.Count; i++)
                {
                    Building_VacuumCube cube = cubes[i] as Building_VacuumCube;
                    float score;
                    if (cube != null && RDFExternalUseUtility.CanUseAutomatically(pawn, cube, out score))
                    {
                        Pawn target = cube.Occupant;
                        targets.Add(new Candidate { device = cube, target = target, score = pawn.OnaholeScore(target, score) });
                    }
                }
            }

            List<Thing> pods = pawn.Map.listerThings.ThingsOfDef(RDFDisplayPodDefOf.RDF_DisplayPod);
            if (pods != null)
            {
                for (int i = 0; i < pods.Count; i++)
                {
                    Building_DisplayPod pod = pods[i] as Building_DisplayPod;
                    float score;
                    if (pod != null && RDFExternalUseUtility.CanUseAutomatically(pawn, pod, out score))
                    {
                        Pawn target = pod.ActiveUser;
                        targets.Add(new Candidate { device = pod, target = target, score = pawn.OnaholeScore(target, score) });
                    }
                }
            }

            if (targets.Count == 0) return;
            targets.Sort(delegate(Candidate a, Candidate b) { return b.score.CompareTo(a.score); });
            const float acceptableRange = 0.2f;
            float minScore = targets[0].score - acceptableRange;
            int maxIndex = 0;
            for (int i = 1; i < targets.Count; i++)
            {
                if (targets[i].score <= minScore) break;
                maxIndex = i;
            }
            Candidate selected = targets[Rand.RangeInclusive(0, maxIndex)];
            string defName = selected.device is Building_DisplayPod
                ? "RDF_UseOnaholeDisplayPod" : "RDF_UseOnaholeCube";
            JobDef useJob = DefDatabase<JobDef>.GetNamedSilentFail(defName);
            if (useJob != null) __result = JobMaker.MakeJob(useJob, selected.target, selected.device);
        }
    }


    // Onahole's stock IsFreeOnahole removes partners whose JobDef is not the
    // stock UseOnahole def.  RDF uses an isolated JobDef to avoid globally
    // mutating Onahole's driver class, so preserve the original semantics for
    // Cube occupants while accepting any real JobDriver_UseOnahole subclass.
    [HarmonyPatch(typeof(OnaholeExt), "IsFreeOnahole")]
    public static class Patch_OnaholeExt_IsFreeOnahole_RDFCube
    {
        public static bool Prefix(Pawn pawn, Pawn user, ref bool __result)
        {
            Building_VacuumCube cube;
            Building_DisplayPod pod;
            Building_RDFCaptureSinkhole sinkhole;
            if (!RDFOnaholeRenderUtility.TryGetActiveRDFDevice(pawn, out cube, out pod, out sinkhole)
                || (cube == null && pod == null)) return true;
            JobDriver_BeOnahole driver = pawn != null ? pawn.jobs.curDriver as JobDriver_BeOnahole : null;
            if (driver == null)
            {
                __result = false;
                return false;
            }
            driver.parteners.RemoveAll(delegate(Pawn partner)
            {
                return partner == null || !(partner.jobs != null && partner.jobs.curDriver is JobDriver_UseOnahole);
            });
            if (driver.PartnerPawn != null
                && !(driver.PartnerPawn.jobs != null && driver.PartnerPawn.jobs.curDriver is JobDriver_UseOnahole))
                driver.PartnerPawn = null;
            __result = (driver.Partner == user || driver.Partner == null)
                && (driver.parteners.Count == 0 || (driver.parteners.Contains(user) && driver.parteners.Count == 1));
            return false;
        }
    }

    // Onahole's Facial Animation bridge asks IsOnahole() before allowing its
    // lovin/laydown expressions. Every live Cube occupant has the real BeOnahole
    // driver but targets an RDF building rather than Building_OnaholeBed, so tell
    // that compatibility check this is a valid Onahole-style state.
    [HarmonyPatch(typeof(OnaholeExt), "IsOnahole")]
    public static class Patch_OnaholeExt_IsOnahole_RDFCube
    {
        public static void Postfix(Pawn pawn, ref bool __result)
        {
            if (__result || pawn == null || pawn.CurJob == null || pawn.CurJob.def == null) return;
            string defName = pawn.CurJob.def.defName;
            if (defName != "RDF_BeOnaholeCube" && defName != "RDF_BeOnaholeDisplayPod" && defName != "RDF_BeOnaholeSinkhole" && defName != "BeOnahole") return;
            Building_VacuumCube cube;
            Building_DisplayPod pod;
            Building_RDFCaptureSinkhole sinkhole;
            if (RDFOnaholeRenderUtility.TryGetActiveRDFDevice(pawn, out cube, out pod, out sinkhole))
                __result = true;
        }
    }

    internal static class RDFOnaholeRenderUtility
    {
        public static bool TryGetActiveRDFDevice(Pawn pawn, out Building_VacuumCube cube, out Building_DisplayPod pod, out Building_RDFCaptureSinkhole sinkhole)
        {
            cube = null;
            pod = null;
            sinkhole = null;

            if (!HasRDFBeJob(pawn)) return false;
            Thing target = pawn.CurJob.GetTarget(TargetIndex.B).Thing;
            if (target == null) return false;

            cube = target as Building_VacuumCube;
            if (cube != null)
            {
                if (cube.IsLiveOnaholeUser(pawn)) return true;
                cube = null;
                return false;
            }

            pod = target as Building_DisplayPod;
            if (pod != null)
            {
                if (pod.IsLiveOnaholeUser(pawn)) return true;
                pod = null;
                return false;
            }

            sinkhole = target as Building_RDFCaptureSinkhole;
            if (sinkhole != null)
            {
                if (sinkhole.IsLiveOnaholeUser(pawn)) return true;
                sinkhole = null;
            }
            return false;
        }

        public static Building_VacuumCube CubeFor(Pawn pawn)
        {
            Building_VacuumCube cube;
            Building_DisplayPod pod;
            Building_RDFCaptureSinkhole sinkhole;
            return TryGetActiveRDFDevice(pawn, out cube, out pod, out sinkhole) ? cube : null;
        }

        public static Building_DisplayPod PodFor(Pawn pawn)
        {
            Building_VacuumCube cube;
            Building_DisplayPod pod;
            Building_RDFCaptureSinkhole sinkhole;
            return TryGetActiveRDFDevice(pawn, out cube, out pod, out sinkhole) ? pod : null;
        }

        public static Building_RDFCaptureSinkhole SinkholeFor(Pawn pawn)
        {
            Building_VacuumCube cube;
            Building_DisplayPod pod;
            Building_RDFCaptureSinkhole sinkhole;
            return TryGetActiveRDFDevice(pawn, out cube, out pod, out sinkhole) ? sinkhole : null;
        }

        private static bool HasRDFBeJob(Pawn pawn)
        {
            if (pawn == null || pawn.CurJob == null || pawn.CurJob.def == null) return false;
            string name = pawn.CurJob.def.defName;
            return name == "RDF_BeOnaholeCube" || name == "RDF_BeOnaholeDisplayPod" || name == "RDF_BeOnaholeSinkhole" || name == "BeOnahole";
        }

        private static bool transformMethodResolved;
        private static MethodInfo pawnTransformDataMethod;

        private static void ResolveTransformMethod()
        {
            if (transformMethodResolved) return;
            transformMethodResolved = true;
            Type type = typeof(TransformUtility);
            pawnTransformDataMethod = type.GetMethod("PawnTransformData", BindingFlags.Static | BindingFlags.Public, null,
                new Type[] { typeof(Pawn), typeof(HediffDef), typeof(bool), typeof(bool) }, null);
            if (pawnTransformDataMethod == null)
            {
                pawnTransformDataMethod = type.GetMethod("PawnTransformData", BindingFlags.Static | BindingFlags.Public, null,
                    new Type[] { typeof(Pawn), typeof(HediffDef) }, null);
            }
        }

        public static TransformData TransformFor(Pawn pawn, string hediffDefName)
        {
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(hediffDefName);
            if (pawn == null || def == null) return null;
            ResolveTransformMethod();
            if (pawnTransformDataMethod == null) return null;
            try
            {
                ParameterInfo[] parameters = pawnTransformDataMethod.GetParameters();
                object result = parameters.Length == 4
                    ? pawnTransformDataMethod.Invoke(null, new object[] { pawn, def, false, false })
                    : pawnTransformDataMethod.Invoke(null, new object[] { pawn, def });
                return result as TransformData;
            }
            catch
            {
                return null;
            }
        }
        public static Vector3 Offset(TransformData data)
        {
            if (data == null) return Vector3.zero;
            Vector3 result = data.Offset;
            result.x += data.Separation;
            return result;
        }
        public static Vector2 Scale(TransformData data, Vector2 fallback)
        {
            return data == null ? fallback : new Vector2(data.Scale.x, data.Scale.z);
        }
    }

    // The Onahole Metal Frame does not manually redraw its pawn. It lets the
    // normal RimWorld pawn renderer handle the laying pawn and only controls the
    // bed rotation/angle. Do the same for the Cube, but redirect the visual
    // DrawPos to the center of the 2x2 chamber.
    [HarmonyPatch]
    public static class Patch_Pawn_DrawPos_RDFCube
    {
        public static MethodBase TargetMethod()
        {
            return AccessTools.PropertyGetter(typeof(Pawn), "DrawPos");
        }

        public static void Postfix(Pawn __instance, ref Vector3 __result)
        {
            Building_VacuumCube cube;
            Building_DisplayPod pod;
            Building_RDFCaptureSinkhole sinkhole;
            if (!RDFOnaholeRenderUtility.TryGetActiveRDFDevice(__instance, out cube, out pod, out sinkhole)) return;

            if (cube != null)
            {
                __result = cube.GetNativeOnaholeDrawPos(__result);
                return;
            }
            if (pod != null)
            {
                __result = pod.GetNativeOnaholeDrawPos(__result);
                return;
            }
            if (sinkhole != null) __result = sinkhole.GetNativeOnaholeDrawPos(__result);
        }
    }

    // Onahole's normal frame uses Manager.Angle (zero unless the frame rotation
    // module changes it). The Cube has no Onahole bed manager, so explicitly use
    // that default instead of allowing a non-bed laying transform to flip the
    // pawn upside down.
    [HarmonyPatch(typeof(PawnRenderer))]
    public static class Patch_PawnRenderer_BodyAngle_RDFCube
    {
        // RimWorld 1.6 keeps PawnRenderer.pawn non-public in some builds.
        // Resolve it through Harmony reflection instead of accessing the field
        // directly so this compiles against the user's Assembly-CSharp.dll.
        private static readonly FieldInfo PawnField = AccessTools.Field(typeof(PawnRenderer), "pawn");

        [HarmonyPostfix]
        [HarmonyPatch("BodyAngle")]
        public static void Postfix(PawnRenderer __instance, ref float __result)
        {
            if (__instance == null || PawnField == null)
            {
                return;
            }

            Pawn renderedPawn = PawnField.GetValue(__instance) as Pawn;
            Building_VacuumCube cube;
            Building_DisplayPod pod;
            Building_RDFCaptureSinkhole sinkhole;
            if (RDFOnaholeRenderUtility.TryGetActiveRDFDevice(renderedPawn, out cube, out pod, out sinkhole))
            {
                __result = 0f;
            }
        }
    }

    // After the native pawn render, draw the Cube modules and front bar. Machine
    // offsets and scales come straight from Onahole's race TransformDefs, so Human
    // and supported custom races use the same positioning as the Metal Frame.
    // Draw the actual Onahole-positioned machine pass after RimWorld has
    // completed the pawn renderer. Patching Pawn.DynamicDrawPhaseAt proved too
    // early/inconsistent for the 1.6 native rendering path, while RenderPawnAt
    // is the same final pawn-render entry point used for normal Onahole frames.
    [HarmonyPatch]
    public static class Patch_PawnRenderer_RenderPawnAt_RDFCube
    {
        private static readonly FieldInfo PawnField = AccessTools.Field(typeof(PawnRenderer), "pawn");

        public static IEnumerable<MethodBase> TargetMethods()
        {
            return AccessTools.GetDeclaredMethods(typeof(PawnRenderer))
                .Where(delegate(MethodInfo method) { return method.Name == "RenderPawnAt"; })
                .Cast<MethodBase>();
        }

        public static void Postfix(PawnRenderer __instance)
        {
            if (__instance == null || PawnField == null)
            {
                return;
            }

            Pawn pawn = PawnField.GetValue(__instance) as Pawn;
            Building_VacuumCube cube;
            Building_DisplayPod pod;
            Building_RDFCaptureSinkhole sinkhole;
            if (!RDFOnaholeRenderUtility.TryGetActiveRDFDevice(pawn, out cube, out pod, out sinkhole)) return;

            TransformData vaginal = RDFOnaholeRenderUtility.TransformFor(pawn, "OnaholeVaginalSexMachine");
            TransformData anal = RDFOnaholeRenderUtility.TransformFor(pawn, "OnaholeAnalSexMachine");
            Vector3 vaginalOffset = RDFOnaholeRenderUtility.Offset(vaginal);
            Vector2 vaginalScale = RDFOnaholeRenderUtility.Scale(vaginal, new Vector2(0.30f, 0.30f));
            Vector3 analOffset = RDFOnaholeRenderUtility.Offset(anal);
            Vector2 analScale = RDFOnaholeRenderUtility.Scale(anal, new Vector2(0.20f, 0.20f));

            if (sinkhole != null)
            {
                sinkhole.DrawNativeOnaholeAfterPawn(pawn.DrawPos, vaginalOffset, vaginalScale, analOffset, analScale);
                return;
            }

            if (cube != null)
                cube.DrawNativeOnaholeAfterPawn(pawn.DrawPos, vaginalOffset, vaginalScale, analOffset, analScale);
            else
                pod.DrawNativeOnaholeAfterPawn(pawn.DrawPos, vaginalOffset, vaginalScale, analOffset, analScale);
        }
    }
}

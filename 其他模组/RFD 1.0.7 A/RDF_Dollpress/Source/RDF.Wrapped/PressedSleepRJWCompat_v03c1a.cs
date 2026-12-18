using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RDF.Wrapped
{
    internal static class RDFPressedSleepSyncUtility
    {
        private static readonly int[] OffsetX =
            new int[] { 1, -1, 0, 0, 1, 1, -1, -1 };

        private static readonly int[] OffsetZ =
            new int[] { 0, 0, 1, -1, 1, -1, 1, -1 };

        internal static bool IsSleepJob(Job job)
        {
            if (job == null || job.def == null)
                return false;

            string n = job.def.defName ?? string.Empty;

            return n.IndexOf(
                    "LayDown",
                    StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf(
                    "Sleep",
                    StringComparison.OrdinalIgnoreCase) >= 0;
        }

        internal static bool OwnerIsSleeping(Pawn owner)
        {
            if (owner == null || owner.Dead || owner.Downed)
                return false;

            try
            {
                if (owner.InBed())
                    return true;
            }
            catch
            {
            }

            return IsSleepJob(owner.CurJob);
        }

        private static Building_Bed OwnerBed(Pawn owner)
        {
            if (owner == null)
                return null;

            try
            {
                object ownership = owner.ownership;

                if (ownership != null)
                {
                    Type t = ownership.GetType();

                    PropertyInfo p =
                        t.GetProperty(
                            "OwnedBed",
                            BindingFlags.Instance |
                            BindingFlags.Public |
                            BindingFlags.NonPublic);

                    if (p != null)
                    {
                        Building_Bed bed =
                            p.GetValue(ownership, null)
                            as Building_Bed;

                        if (bed != null)
                            return bed;
                    }

                    FieldInfo f =
                        t.GetField(
                            "ownedBed",
                            BindingFlags.Instance |
                            BindingFlags.Public |
                            BindingFlags.NonPublic);

                    if (f != null)
                    {
                        Building_Bed bed =
                            f.GetValue(ownership)
                            as Building_Bed;

                        if (bed != null)
                            return bed;
                    }
                }
            }
            catch
            {
            }

            try
            {
                Job job = owner.CurJob;

                if (job != null)
                    return job.GetTarget(TargetIndex.A).Thing as Building_Bed;
            }
            catch
            {
            }

            return null;
        }

        private static bool TryOwnerBedGuestCell(
            Pawn doll,
            Pawn owner,
            out IntVec3 cell)
        {
            cell = IntVec3.Invalid;

            if (doll == null || owner == null || doll.Map == null)
                return false;

            Building_Bed bed = OwnerBed(owner);

            if (bed == null ||
                !bed.Spawned ||
                bed.Map != doll.Map ||
                bed.SleepingSlotsCount < 2)
            {
                return false;
            }

            int ownerSlot = -1;

            try
            {
                List<Pawn> owners = bed.OwnersForReading;

                if (owners != null)
                {
                    for (int i = 0; i < owners.Count; i++)
                    {
                        if (owners[i] == owner)
                        {
                            ownerSlot = i;
                            break;
                        }
                    }
                }
            }
            catch
            {
                ownerSlot = -1;
            }

            for (int i = 0; i < bed.SleepingSlotsCount; i++)
            {
                if (i == ownerSlot)
                    continue;

                try
                {
                    Pawn occupant = bed.GetCurOccupant(i);

                    if (occupant != null && occupant != doll)
                        continue;

                    IntVec3 candidate = bed.GetSleepingSlotPos(i);

                    if (!candidate.InBounds(doll.Map))
                        continue;

                    if (!doll.CanReach(
                        candidate,
                        PathEndMode.OnCell,
                        Danger.Deadly))
                    {
                        continue;
                    }

                    cell = candidate;
                    return true;
                }
                catch
                {
                }
            }

            return false;
        }

        private static bool TryFloorBesideOwner(
            Pawn doll,
            Pawn owner,
            out IntVec3 cell)
        {
            cell = IntVec3.Invalid;

            if (doll == null ||
                owner == null ||
                doll.Map == null ||
                owner.Map != doll.Map)
            {
                return false;
            }

            IntVec3 center = owner.Position;
            Building_Bed bed = OwnerBed(owner);

            if (bed != null && bed.Spawned && bed.Map == doll.Map)
                center = bed.Position;

            for (int i = 0; i < OffsetX.Length; i++)
            {
                IntVec3 candidate =
                    new IntVec3(
                        center.x + OffsetX[i],
                        center.y,
                        center.z + OffsetZ[i]);

                if (!candidate.InBounds(doll.Map))
                    continue;

                if (!candidate.Standable(doll.Map))
                    continue;

                try
                {
                    if (!doll.CanReach(
                        candidate,
                        PathEndMode.OnCell,
                        Danger.Deadly))
                    {
                        continue;
                    }
                }
                catch
                {
                    continue;
                }

                cell = candidate;
                return true;
            }

            return false;
        }

        private static Job BuildForcedOwnerSleepJob(
            Pawn doll,
            Pawn owner,
            Building_Bed bed,
            IntVec3 cell)
        {
            if (doll == null ||
                owner == null ||
                !cell.IsValid)
            {
                return null;
            }

            JobDef def =
                DefDatabase<JobDef>.GetNamedSilentFail(
                    "RDF_SleepWithOwner");

            if (def == null)
                return null;

            Job job =
                JobMaker.MakeJob(def);

            if (bed != null)
                job.SetTarget(TargetIndex.A, bed);
            else
                job.SetTarget(TargetIndex.A, cell);

            job.SetTarget(TargetIndex.B, cell);
            job.SetTarget(TargetIndex.C, owner);

            // This is an explicit owner rule. It must remain active even when
            // the Doll's Rest need is already full.
            job.playerForced = true;
            job.forceSleep = true;
            job.expiryInterval = 60000;

            return job;
        }

        internal static Job BuildOwnerSleepJob(
            Pawn doll,
            Pawn owner,
            RDFPressedSleepLocationMode location)
        {
            if (doll == null ||
                owner == null ||
                doll.Map == null ||
                owner.Map != doll.Map)
            {
                return null;
            }

            IntVec3 cell;

            if (location == RDFPressedSleepLocationMode.OwnerBed)
            {
                Building_Bed bed =
                    OwnerBed(owner);

                if (bed != null &&
                    TryOwnerBedGuestCell(
                        doll,
                        owner,
                        out cell))
                {
                    // Bed Thing is only supplied as a render/posture reference
                    // for the RDF driver. The Doll still never claims ownership.
                    return BuildForcedOwnerSleepJob(
                        doll,
                        owner,
                        bed,
                        cell);
                }
            }

            if (TryFloorBesideOwner(
                doll,
                owner,
                out cell))
            {
                return BuildForcedOwnerSleepJob(
                    doll,
                    owner,
                    null,
                    cell);
            }

            return null;
        }

        internal static Job RedirectRestJob(
            Pawn doll,
            Job vanillaResult)
        {
            if (doll == null ||
                !RDFWrappedUtility.IsPressedDoll(doll))
            {
                return vanillaResult;
            }

            // Downed/medical rest is handled entirely by vanilla. Never
            // redirect a rescued patient to owner-synchronized sleep.
            if (doll.Downed)
                return vanillaResult;

            HediffComp_RDFPressedDollData data =
                RDFWrappedUtility.GetPressedDollData(doll);

            if (data == null || !data.IsClaimed)
                return vanillaResult;

            Pawn owner = data.OwnerPawn;

            if (data.SleepTiming ==
                RDFPressedSleepTimingMode.FollowOwnerBedtime)
            {
                if (owner == null ||
                    !owner.Spawned ||
                    owner.Map != doll.Map ||
                    !OwnerIsSleeping(owner))
                {
                    // Owner is awake: no autonomous sleep job.
                    return null;
                }

                return BuildOwnerSleepJob(
                    doll,
                    owner,
                    data.SleepLocation);
            }

            if (data.SleepLocation == RDFPressedSleepLocationMode.Free)
                return vanillaResult;

            if (owner == null ||
                !owner.Spawned ||
                owner.Map != doll.Map)
            {
                return vanillaResult;
            }

            Job redirected =
                BuildOwnerSleepJob(
                    doll,
                    owner,
                    data.SleepLocation);

            return redirected ?? vanillaResult;
        }

        internal static void Tick(
            HediffComp_RDFPressedDollData data)
        {
            if (data == null ||
                data.SleepTiming !=
                    RDFPressedSleepTimingMode.FollowOwnerBedtime)
            {
                return;
            }

            Pawn doll = data.Pawn;
            Pawn owner = data.OwnerPawn;

            if (doll == null ||
                owner == null ||
                doll.Dead ||
                doll.Downed ||
                !doll.Spawned ||
                !owner.Spawned ||
                doll.Map != owner.Map ||
                doll.jobs == null)
            {
                return;
            }

            bool ownerSleeping = OwnerIsSleeping(owner);
            bool dollSleeping = IsSleepJob(doll.CurJob);

            if (!ownerSleeping)
            {
                // The dedicated RDF owner-sleep job is intentionally marked
                // playerForced so ordinary ThinkTree logic cannot override it.
                // Nevertheless it must end immediately when the owner wakes.
                if (dollSleeping)
                {
                    bool rdfOwnerSleep =
                        doll.CurJob != null &&
                        doll.CurJob.def != null &&
                        doll.CurJob.def.defName ==
                            "RDF_SleepWithOwner";

                    bool forced = false;

                    try
                    {
                        forced =
                            doll.CurJob != null &&
                            doll.CurJob.playerForced;
                    }
                    catch
                    {
                        forced = false;
                    }

                    if (rdfOwnerSleep || !forced)
                    {
                        try
                        {
                            doll.jobs.EndCurrentJob(
                                JobCondition.InterruptForced,
                                true,
                                true);
                        }
                        catch
                        {
                        }
                    }
                }

                return;
            }

            if (dollSleeping)
                return;

            bool playerForced = false;

            try
            {
                playerForced =
                    doll.CurJob != null &&
                    doll.CurJob.playerForced;
            }
            catch
            {
                playerForced = false;
            }

            if (playerForced)
                return;

            Job sleep =
                BuildOwnerSleepJob(
                    doll,
                    owner,
                    data.SleepLocation);

            if (sleep == null)
                return;

            try
            {
                doll.jobs.StartJob(
                    sleep,
                    JobCondition.InterruptForced);
            }
            catch
            {
            }
        }
    }


    public class JobDriver_RDFSleepWithOwner : JobDriver
    {
        private Building_Bed Bed
        {
            get
            {
                if (job == null)
                    return null;

                return job.GetTarget(
                    TargetIndex.A).Thing as Building_Bed;
            }
        }

        private IntVec3 SleepCell
        {
            get
            {
                if (job == null)
                    return IntVec3.Invalid;

                return job.GetTarget(
                    TargetIndex.B).Cell;
            }
        }

        private Pawn Owner
        {
            get
            {
                if (job == null)
                    return null;

                return job.GetTarget(
                    TargetIndex.C).Pawn;
            }
        }

        public override bool TryMakePreToilReservations(
            bool errorOnFailed)
        {
            // Deliberately do NOT reserve/claim the Bed Thing.
            // The owner keeps their normal bed ownership.
            return true;
        }

        public override bool CanBeginNowWhileLyingDown()
        {
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            yield return Toils_Goto.GotoCell(
                TargetIndex.B,
                PathEndMode.OnCell);

            Toil lieDown =
                ToilMaker.MakeToil(
                    "RDF_SleepWithOwner");

            lieDown.initAction = delegate
            {
                Pawn actor =
                    lieDown.actor;

                if (actor == null)
                    return;

                actor.pather.StopDead();

                Building_Bed bed =
                    Bed;

                if (bed != null &&
                    bed.Spawned &&
                    bed.OccupiedRect().Contains(
                        actor.Position))
                {
                    actor.jobs.posture =
                        PawnPosture.LayingInBed;
                }
                else
                {
                    actor.jobs.posture =
                        PawnPosture.LayingOnGroundNormal;
                }

                // Core requirement: sleep is owner-commanded and therefore
                // completely independent of the Doll's current Rest level.
                this.asleep = true;
            };

            lieDown.tickAction = delegate
            {
                Pawn actor =
                    lieDown.actor;

                Pawn owner =
                    Owner;

                if (actor == null ||
                    owner == null ||
                    owner.Dead ||
                    owner.Downed ||
                    !owner.Spawned ||
                    actor.Map != owner.Map ||
                    !RDFPressedSleepSyncUtility.OwnerIsSleeping(
                        owner))
                {
                    EndJobWith(
                        JobCondition.Succeeded);
                    return;
                }

                Building_Bed bed =
                    Bed;

                if (bed != null)
                {
                    if (!bed.Spawned ||
                        bed.Map != actor.Map ||
                        !bed.OccupiedRect().Contains(
                            actor.Position))
                    {
                        EndJobWith(
                            JobCondition.Incompletable);
                        return;
                    }

                    actor.jobs.posture =
                        PawnPosture.LayingInBed;
                }
                else
                {
                    if (actor.Position != SleepCell)
                    {
                        EndJobWith(
                            JobCondition.Incompletable);
                        return;
                    }

                    actor.jobs.posture =
                        PawnPosture.LayingOnGroundNormal;
                }

                // Never consult RestUtility.FallAsleepMaxLevel / WakeThreshold.
                // Owner bedtime keeps the Doll asleep until the owner rises.
                this.asleep = true;

                // Comfort gain omitted in this compatibility build.
                // It is not required for forced owner sleep.

                // Rest may still recover normally, but reaching 100% does NOT
                // terminate or wake this forced owner-sleep job.
                if (actor.needs != null &&
                    actor.needs.rest != null)
                {
                    float effectiveness =
                        StatDefOf.BedRestEffectiveness.valueIfMissing;

                    if (bed != null)
                    {
                        try
                        {
                            effectiveness =
                                bed.GetStatValue(
                                    StatDefOf.BedRestEffectiveness);
                        }
                        catch
                        {
                        }
                    }

                    try
                    {
                        actor.needs.rest.TickResting(
                            effectiveness);
                    }
                    catch
                    {
                    }
                }

                // Sleep-Z visual mote omitted for RimWorld 1.6 API compatibility.
            };

            lieDown.defaultCompleteMode =
                ToilCompleteMode.Never;

            lieDown.AddFinishAction(delegate
            {
                Pawn actor =
                    lieDown.actor;

                this.asleep = false;

                if (actor != null &&
                    actor.jobs != null)
                {
                    actor.jobs.posture =
                        PawnPosture.Standing;
                }
            });

            yield return lieDown;
        }

        public override string GetReport()
        {
            return "Sleeping by owner's order";
        }
    }


    [StaticConstructorOnStartup]
    internal static class RDFPressedSleepSyncBootstrap
    {
        static RDFPressedSleepSyncBootstrap()
        {
            try
            {
                Log.Message(
                    "[RDF Dollpress] v0.3c1b sleep/RJW + rescue/bed compatibility source ACTIVE.");

                Log.Message(
                    "[RDF Dollpress] v0.3c1a shell defs use explicit RJW size profiles + non-replacement NaturalSexPart runtime semantics for Cock/Vagina coexistence.");
                Type restGiver =
                    AccessTools.TypeByName(
                        "RimWorld.JobGiver_GetRest");

                if (restGiver != null)
                {
                    MethodInfo method =
                        restGiver.GetMethod(
                            "TryGiveJob",
                            BindingFlags.Instance |
                            BindingFlags.Public |
                            BindingFlags.NonPublic |
                            BindingFlags.DeclaredOnly,
                            null,
                            new Type[] { typeof(Pawn) },
                            null);

                    if (method != null &&
                        method.ReturnType == typeof(Job))
                    {
                        MethodInfo postfix =
                            typeof(RDFPressedSleepSyncBootstrap)
                                .GetMethod(
                                    "RestPostfix",
                                    BindingFlags.Static |
                                    BindingFlags.NonPublic);

                        HarmonyMethod hm =
                            new HarmonyMethod(postfix);
                        hm.priority = Priority.Last;

                        new Harmony(
                            "rdf.rubberdollfactory.pressed.sleepsync.v03c1a")
                            .Patch(
                                method,
                                null,
                                hm);
                    }
                }

                MethodInfo tick =
                    typeof(HediffComp_RDFPressedDollData)
                        .GetMethod(
                            "CompPostTick",
                            BindingFlags.Instance |
                            BindingFlags.Public |
                            BindingFlags.NonPublic);

                if (tick != null)
                {
                    MethodInfo postfix =
                        typeof(RDFPressedSleepSyncBootstrap)
                            .GetMethod(
                                "CompTickPostfix",
                                BindingFlags.Static |
                                BindingFlags.NonPublic);

                    new Harmony(
                        "rdf.rubberdollfactory.pressed.sleeptick.v03c1a")
                        .Patch(
                            tick,
                            null,
                            new HarmonyMethod(postfix));
                }
            }
            catch (Exception ex)
            {
                Log.Warning(
                    "[RDF Dollpress] v0.3c1a sleep-sync bootstrap failed: " +
                    ex.Message);
            }
        }

        private static void RestPostfix(
            Pawn pawn,
            ref Job __result)
        {
            __result =
                RDFPressedSleepSyncUtility.RedirectRestJob(
                    pawn,
                    __result);
        }

        private static void CompTickPostfix(
            HediffComp_RDFPressedDollData __instance)
        {
            if (__instance == null ||
                Find.TickManager == null ||
                __instance.Pawn == null)
            {
                return;
            }

            if ((Find.TickManager.TicksGame +
                    __instance.Pawn.thingIDNumber) % 90 != 0)
            {
                return;
            }

            RDFPressedSleepSyncUtility.Tick(
                __instance);
        }
    }


    [StaticConstructorOnStartup]
    internal static class RDFPressedBedOwnershipBlockBootstrap
    {
        private static FieldInfo pawnField;

        static RDFPressedBedOwnershipBlockBootstrap()
        {
            try
            {
                Type t = typeof(Pawn_Ownership);
                pawnField = AccessTools.Field(t, "pawn");

                Harmony harmony =
                    new Harmony(
                        "rdf.rubberdollfactory.pressed.bedownership.v03c1a");

                MethodInfo[] methods =
                    t.GetMethods(
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic);

                int patched = 0;

                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo m = methods[i];

                    if (m == null)
                        continue;

                    if (m.Name != "ClaimBedIfNonMedical" &&
                        m.Name != "ClaimBed")
                    {
                        continue;
                    }

                    MethodInfo prefix =
                        typeof(RDFPressedBedOwnershipBlockBootstrap)
                            .GetMethod(
                                "Prefix",
                                BindingFlags.Static |
                                BindingFlags.NonPublic);

                    harmony.Patch(
                        m,
                        new HarmonyMethod(prefix),
                        null);

                    patched++;
                }

                Log.Message(
                    "[RDF Dollpress] v0.3c1b bed ownership pass-through hooks=" +
                    patched +
                    ".");
            }
            catch (Exception ex)
            {
                Log.Warning(
                    "[RDF Dollpress] Pressed Doll bed ownership block failed: " +
                    ex.Message);
            }
        }

        private static bool Prefix(
            object __instance)
        {
            // v0.3c1b: Pressed Dolls may own/claim normal beds again.
            // Owner-synchronized sleep is a job-routing preference, not a
            // prohibition on normal RimWorld bed ownership.
            return true;
        }
    }


    [StaticConstructorOnStartup]
    internal static class RDFPressedStaleBedOwnershipCleanup
    {
        static RDFPressedStaleBedOwnershipCleanup()
        {
            try
            {
                MethodInfo tick =
                    typeof(HediffComp_RDFPressedDollData)
                        .GetMethod(
                            "CompPostTick",
                            BindingFlags.Instance |
                            BindingFlags.Public |
                            BindingFlags.NonPublic);

                if (tick == null)
                    return;

                MethodInfo postfix =
                    typeof(RDFPressedStaleBedOwnershipCleanup)
                        .GetMethod(
                            "Postfix",
                            BindingFlags.Static |
                            BindingFlags.NonPublic);

                new Harmony(
                    "rdf.rubberdollfactory.pressed.bedcleanup.v03c1a")
                    .Patch(
                        tick,
                        null,
                        new HarmonyMethod(postfix));
            }
            catch
            {
            }
        }

        private static void Postfix(
            HediffComp_RDFPressedDollData __instance)
        {
            // v0.3c1b: normal bed ownership is valid for Pressed Dolls.
            // Intentionally do not clear OwnedBed.
        }
    }


    internal enum RDFPressedShellPartKind
    {
        None = 0,
        Breasts = 1,
        Vagina = 2,
        Anus = 3,
        Cock = 4
    }


    internal static class RDFPressedRJWCompatUtility
    {
        internal static bool Available
        {
            get
            {
                return AccessTools.TypeByName("rjw.Need_Sex") != null;
            }
        }

        private static bool InvokeGenitalBool(
            string name,
            Pawn pawn,
            out bool value)
        {
            value = false;

            Type helper =
                AccessTools.TypeByName(
                    "rjw.Genital_Helper");

            if (helper == null || pawn == null)
                return false;

            MethodInfo method =
                helper.GetMethod(
                    name,
                    BindingFlags.Static |
                    BindingFlags.Public |
                    BindingFlags.NonPublic,
                    null,
                    new Type[] { typeof(Pawn) },
                    null);

            if (method == null ||
                method.ReturnType != typeof(bool))
            {
                return false;
            }

            try
            {
                value =
                    (bool)method.Invoke(
                        null,
                        new object[] { pawn });

                return true;
            }
            catch
            {
                return false;
            }
        }

        internal static bool HasVagina(Pawn pawn)
        {
            bool value;

            return InvokeGenitalBool(
                    "has_vagina",
                    pawn,
                    out value) &&
                value;
        }

        internal static bool HasMaleBits(Pawn pawn)
        {
            bool value;

            if (InvokeGenitalBool(
                    "has_male_bits",
                    pawn,
                    out value))
            {
                return value;
            }

            bool fertile = false;
            bool infertile = false;

            bool a =
                InvokeGenitalBool(
                    "has_penis_fertile",
                    pawn,
                    out fertile);

            bool b =
                InvokeGenitalBool(
                    "has_penis_infertile",
                    pawn,
                    out infertile);

            return (a && fertile) ||
                (b && infertile);
        }

        internal static bool EnsureAnatomy(
            Pawn doll)
        {
            return RDFPressedShellAnatomyUtility.EnsureShellAnatomy(
                doll);
        }


        private static bool InvokePartPredicate(
            string methodName,
            Hediff hediff)
        {
            if (hediff == null)
                return false;

            Type helper =
                AccessTools.TypeByName(
                    "rjw.Genital_Helper");

            if (helper == null)
                return false;

            MethodInfo[] methods =
                helper.GetMethods(
                    BindingFlags.Static |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);

            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo method = methods[i];

                if (method == null ||
                    method.Name != methodName ||
                    method.ReturnType != typeof(bool))
                {
                    continue;
                }

                ParameterInfo[] parameters =
                    method.GetParameters();

                if (parameters == null ||
                    parameters.Length != 1 ||
                    !parameters[0].ParameterType.IsAssignableFrom(
                        hediff.GetType()) &&
                    !parameters[0].ParameterType.IsAssignableFrom(
                        typeof(Hediff)))
                {
                    continue;
                }

                try
                {
                    return (bool)method.Invoke(
                        null,
                        new object[] { hediff });
                }
                catch
                {
                }
            }

            return false;
        }

        private static bool FallbackPartNameMatch(
            Hediff hediff,
            string token)
        {
            if (hediff == null ||
                hediff.def == null ||
                string.IsNullOrEmpty(token))
            {
                return false;
            }

            string defName =
                hediff.def.defName ?? string.Empty;

            string label =
                hediff.def.label ?? string.Empty;

            return defName.IndexOf(
                    token,
                    StringComparison.OrdinalIgnoreCase) >= 0 ||
                label.IndexOf(
                    token,
                    StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static float LargestOriginalPart(
            Pawn pawn,
            string predicate,
            string fallbackToken)
        {
            if (pawn == null ||
                pawn.health == null ||
                pawn.health.hediffSet == null ||
                pawn.health.hediffSet.hediffs == null)
            {
                return 0f;
            }

            float largest = 0f;

            List<Hediff> list =
                pawn.health.hediffSet.hediffs;

            for (int i = 0; i < list.Count; i++)
            {
                Hediff hediff = list[i];

                if (hediff == null ||
                    hediff.def == null)
                {
                    continue;
                }

                string defName =
                    hediff.def.defName ?? string.Empty;

                // Never let the exterior shell contaminate the inner-body
                // snapshot, including migrations from v0.2c0 saves.
                if (defName.StartsWith(
                    "RDF_Rubber",
                    StringComparison.Ordinal))
                {
                    continue;
                }

                bool matches =
                    InvokePartPredicate(
                        predicate,
                        hediff);

                if (!matches)
                {
                    matches =
                        FallbackPartNameMatch(
                            hediff,
                            fallbackToken);
                }

                if (!matches)
                    continue;

                float severity =
                    hediff.Severity;

                if (severity > largest)
                    largest = severity;
            }

            return largest;
        }

        internal static void CaptureOriginalAnatomy(
            Pawn pawn,
            out bool hadPenis,
            out bool hadVagina,
            out bool hadAnus,
            out bool hadBreasts,
            out float penisSize,
            out float vaginaSize,
            out float anusSize,
            out float breastSize)
        {
            penisSize =
                LargestOriginalPart(
                    pawn,
                    "is_penis",
                    "penis");

            vaginaSize =
                LargestOriginalPart(
                    pawn,
                    "is_vagina",
                    "vagina");

            anusSize =
                LargestOriginalPart(
                    pawn,
                    "is_anus",
                    "anus");

            breastSize =
                LargestOriginalPart(
                    pawn,
                    "is_breasts",
                    "breast");

            hadPenis = penisSize > 0.001f;
            hadVagina = vaginaSize > 0.001f;
            hadAnus = anusSize > 0.001f;

            // RJW may represent a flat male chest as a tiny "Breasts" sexpart
            // at severity ~0.01. Count only Small-or-larger as having breasts
            // for the "new Rubber Breasts" mental reaction.
            hadBreasts = breastSize >= 0.20f;
        }

        internal static float LargestSexPartSeverity(
            Pawn pawn,
            string predicate)
        {
            if (pawn == null ||
                pawn.health == null ||
                pawn.health.hediffSet == null ||
                pawn.health.hediffSet.hediffs == null)
            {
                return 0f;
            }

            float largest = 0f;
            List<Hediff> list = pawn.health.hediffSet.hediffs;

            for (int i = 0; i < list.Count; i++)
            {
                Hediff hediff = list[i];

                if (hediff == null)
                    continue;

                if (!InvokePartPredicate(
                        predicate,
                        hediff))
                {
                    continue;
                }

                if (hediff.Severity > largest)
                    largest = hediff.Severity;
            }

            return largest;
        }
    }


    internal static class RDFPressedShellAnatomyUtility
    {
        internal const string BreastsDefName = "RDF_RubberBreasts";
        internal const string VaginaDefName = "RDF_RubberVagina";
        internal const string AnusDefName = "RDF_RubberAnus";
        internal const string CockDefName = "RDF_RubberCock";

        internal const float BreastsSeverity = 0.60f;
        internal const float VaginaSeverity = 0.20f;
        internal const float AnusSeverity = 0.20f;
        internal const float CockSeverity = 1.01f;

        private static readonly HashSet<int> loggedPawns =
            new HashSet<int>();

        private static bool warnedMissingDefs;

        internal static RDFPressedShellPartKind PartKind(
            Hediff hediff)
        {
            if (hediff == null || hediff.def == null)
                return RDFPressedShellPartKind.None;

            string n = hediff.def.defName;

            if (n == BreastsDefName)
                return RDFPressedShellPartKind.Breasts;

            if (n == VaginaDefName)
                return RDFPressedShellPartKind.Vagina;

            if (n == AnusDefName)
                return RDFPressedShellPartKind.Anus;

            if (n == CockDefName)
                return RDFPressedShellPartKind.Cock;

            return RDFPressedShellPartKind.None;
        }

        internal static bool IsShellPart(
            Hediff hediff)
        {
            return PartKind(hediff) !=
                RDFPressedShellPartKind.None;
        }

        private static HediffDef Def(
            string defName)
        {
            return DefDatabase<HediffDef>.GetNamedSilentFail(
                defName);
        }

        private static BodyPartRecord HelperBodyPart(
            Pawn pawn,
            string methodName,
            string fallbackDefName)
        {
            if (pawn == null)
                return null;

            Type helper =
                AccessTools.TypeByName(
                    "rjw.Genital_Helper");

            if (helper != null)
            {
                MethodInfo method =
                    helper.GetMethod(
                        methodName,
                        BindingFlags.Static |
                        BindingFlags.Public |
                        BindingFlags.NonPublic,
                        null,
                        new Type[] { typeof(Pawn) },
                        null);

                if (method != null &&
                    typeof(BodyPartRecord).IsAssignableFrom(
                        method.ReturnType))
                {
                    try
                    {
                        BodyPartRecord result =
                            method.Invoke(
                                null,
                                new object[] { pawn })
                            as BodyPartRecord;

                        if (result != null)
                            return result;
                    }
                    catch
                    {
                    }
                }
            }

            try
            {
                if (pawn.RaceProps != null &&
                    pawn.RaceProps.body != null &&
                    pawn.RaceProps.body.AllParts != null)
                {
                    List<BodyPartRecord> parts =
                        pawn.RaceProps.body.AllParts;

                    for (int i = 0; i < parts.Count; i++)
                    {
                        BodyPartRecord part = parts[i];

                        if (part != null &&
                            part.def != null &&
                            part.def.defName == fallbackDefName)
                        {
                            return part;
                        }
                    }
                }
            }
            catch
            {
            }

            return null;
        }

        private static Hediff Existing(
            Pawn pawn,
            HediffDef def)
        {
            if (pawn == null ||
                def == null ||
                pawn.health == null ||
                pawn.health.hediffSet == null ||
                pawn.health.hediffSet.hediffs == null)
            {
                return null;
            }

            List<Hediff> list =
                pawn.health.hediffSet.hediffs;

            for (int i = 0; i < list.Count; i++)
            {
                Hediff h = list[i];

                if (h != null &&
                    h.def == def)
                {
                    return h;
                }
            }

            return null;
        }

        private static void InitializeRJWSexPartComp(
            Hediff hediff,
            Pawn pawn)
        {
            if (hediff == null || pawn == null)
                return;

            HediffWithComps withComps =
                hediff as HediffWithComps;

            if (withComps == null)
                return;

            FieldInfo compsField =
                typeof(HediffWithComps).GetField(
                    "comps",
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);

            if (compsField == null)
                return;

            object raw = null;

            try
            {
                raw = compsField.GetValue(withComps);
            }
            catch
            {
                raw = null;
            }

            System.Collections.IEnumerable comps =
                raw as System.Collections.IEnumerable;

            if (comps == null)
                return;

            foreach (object comp in comps)
            {
                if (comp == null ||
                    comp.GetType().FullName !=
                        "rjw.HediffComp_SexPart")
                {
                    continue;
                }

                try
                {
                    MethodInfo init =
                        comp.GetType().GetMethod(
                            "Init",
                            BindingFlags.Instance |
                            BindingFlags.Public |
                            BindingFlags.NonPublic,
                            null,
                            new Type[] { typeof(Pawn) },
                            null);

                    if (init != null)
                    {
                        init.Invoke(
                            comp,
                            new object[] { pawn });
                    }

                    MethodInfo update =
                        comp.GetType().GetMethod(
                            "UpdateSeverity",
                            BindingFlags.Instance |
                            BindingFlags.Public |
                            BindingFlags.NonPublic,
                            null,
                            Type.EmptyTypes,
                            null);

                    if (update != null)
                        update.Invoke(comp, null);
                }
                catch
                {
                }

                return;
            }
        }

        private static bool EnsurePart(
            Pawn pawn,
            string defName,
            string helperMethod,
            string fallbackBodyPart,
            float severity)
        {
            HediffDef def = Def(defName);

            if (def == null)
                return false;

            Hediff existing =
                Existing(
                    pawn,
                    def);

            if (existing != null)
            {
                return true;
            }

            BodyPartRecord part =
                HelperBodyPart(
                    pawn,
                    helperMethod,
                    fallbackBodyPart);

            if (part == null)
                return false;

            try
            {
                Hediff hediff =
                    HediffMaker.MakeHediff(
                        def,
                        pawn,
                        part);

                InitializeRJWSexPartComp(
                    hediff,
                    pawn);

                pawn.health.AddHediff(
                    hediff,
                    part);

                // Fixed exterior shell size. The initial RJW comp setup above
                // is allowed to initialize itself first; RDF then pins the
                // active shell size to the design value.
                hediff.Severity = severity;

                return true;
            }
            catch (Exception ex)
            {
                Log.Warning(
                    "[RDF Dollpress] Failed to add " +
                    defName +
                    " to " +
                    pawn.LabelShortCap +
                    ": " +
                    ex.Message);

                return false;
            }
        }

        private static void PinSeverityOnce(
            Pawn pawn,
            string defName,
            float severity)
        {
            Hediff hediff =
                Existing(
                    pawn,
                    Def(defName));

            if (hediff == null)
                return;

            if (Math.Abs(
                    hediff.Severity -
                    severity) > 0.0001f)
            {
                hediff.Severity = severity;
            }
        }

        private static void PinAllShellSizesOnce(
            Pawn pawn)
        {
            if (pawn == null ||
                loggedPawns.Contains(
                    pawn.thingIDNumber))
            {
                return;
            }

            PinSeverityOnce(
                pawn,
                BreastsDefName,
                BreastsSeverity);

            PinSeverityOnce(
                pawn,
                VaginaDefName,
                VaginaSeverity);

            PinSeverityOnce(
                pawn,
                AnusDefName,
                AnusSeverity);

            PinSeverityOnce(
                pawn,
                CockDefName,
                CockSeverity);
        }

        internal static bool HasAllShellParts(
            Pawn pawn)
        {
            if (pawn == null)
                return false;

            return Existing(pawn, Def(BreastsDefName)) != null &&
                Existing(pawn, Def(VaginaDefName)) != null &&
                Existing(pawn, Def(AnusDefName)) != null &&
                Existing(pawn, Def(CockDefName)) != null;
        }

        internal static bool EnsureShellAnatomy(
            Pawn doll)
        {
            if (!RDFPressedRJWCompatUtility.Available ||
                doll == null ||
                !RDFWrappedUtility.IsPressedDoll(doll) ||
                doll.health == null)
            {
                return false;
            }

            if (Def(BreastsDefName) == null ||
                Def(VaginaDefName) == null ||
                Def(AnusDefName) == null ||
                Def(CockDefName) == null)
            {
                if (!warnedMissingDefs)
                {
                    warnedMissingDefs = true;
                    Log.Warning(
                        "[RDF Dollpress] RJW detected but one or more RDF Rubber shell sexpart defs are missing.");
                }

                return false;
            }

            bool breasts =
                EnsurePart(
                    doll,
                    BreastsDefName,
                    "get_breastsBPR",
                    "Chest",
                    BreastsSeverity);

            bool vagina =
                EnsurePart(
                    doll,
                    VaginaDefName,
                    "get_genitalsBPR",
                    "Genitals",
                    VaginaSeverity);

            bool anus =
                EnsurePart(
                    doll,
                    AnusDefName,
                    "get_anusBPR",
                    "Anus",
                    AnusSeverity);

            bool cock =
                EnsurePart(
                    doll,
                    CockDefName,
                    "get_genitalsBPR",
                    "Genitals",
                    CockSeverity);

            bool complete =
                breasts &&
                vagina &&
                anus &&
                cock;

            if (complete &&
                !loggedPawns.Contains(doll.thingIDNumber))
            {
                int shellCount = 0;

                if (Existing(doll, Def(BreastsDefName)) != null)
                    shellCount++;
                if (Existing(doll, Def(VaginaDefName)) != null)
                    shellCount++;
                if (Existing(doll, Def(AnusDefName)) != null)
                    shellCount++;
                if (Existing(doll, Def(CockDefName)) != null)
                    shellCount++;

                Log.Message(
                    "[RDF Dollpress] Pressed shell anatomy Health set count=" +
                    shellCount +
                    " for " +
                    doll.LabelShortCap +
                    " (Breasts/Vagina/Anus/Cock expected=4).");

                // Migration for b3 saves and first creation: apply the four
                // design sizes once. After this, Genital_Helper list queries
                // never rewrite severity, avoiding the b3 severity feedback loop.
                PinAllShellSizesOnce(doll);

                loggedPawns.Add(doll.thingIDNumber);

                Log.Message(
                    "[RDF Dollpress] Pressed shell anatomy active for " +
                    doll.LabelShortCap +
                    ": Rubber Breasts=Large(0.60), Rubber Vagina=Small(0.20), Rubber Anus=Small(0.20), Rubber Cock=Massive(1.01). Original anatomy retained internally.");
            }

            return complete;
        }
    }


    [HarmonyPatch(typeof(Hediff_RDFPressedDoll), "PostAdd")]
    internal static class RDFPressedRJWShellAnatomyPostAddPatch
    {
        private static void Postfix(
            Hediff_RDFPressedDoll __instance)
        {
            if (__instance == null)
                return;

            RDFPressedShellAnatomyUtility.EnsureShellAnatomy(
                __instance.pawn);
        }
    }


    [StaticConstructorOnStartup]
    internal static class RDFPressedRJWExistingSaveShellAnatomyBootstrap
    {
        static RDFPressedRJWExistingSaveShellAnatomyBootstrap()
        {
            try
            {
                MethodInfo tick =
                    typeof(HediffComp_RDFPressedDollData)
                        .GetMethod(
                            "CompPostTick",
                            BindingFlags.Instance |
                            BindingFlags.Public |
                            BindingFlags.NonPublic);

                if (tick == null)
                    return;

                MethodInfo postfix =
                    typeof(RDFPressedRJWExistingSaveShellAnatomyBootstrap)
                        .GetMethod(
                            "Postfix",
                            BindingFlags.Static |
                            BindingFlags.NonPublic);

                new Harmony(
                    "rdf.rubberdollfactory.pressed.rjw.shellanatomy.v03c1a")
                    .Patch(
                        tick,
                        null,
                        new HarmonyMethod(postfix));
            }
            catch
            {
            }
        }

        private static void Postfix(
            HediffComp_RDFPressedDollData __instance)
        {
            if (!RDFPressedRJWCompatUtility.Available ||
                __instance == null ||
                __instance.Pawn == null ||
                Find.TickManager == null)
            {
                return;
            }

            if ((Find.TickManager.TicksGame +
                    __instance.Pawn.thingIDNumber) % 2500 != 0)
            {
                return;
            }

            if (!RDFPressedShellAnatomyUtility.HasAllShellParts(
                    __instance.Pawn))
            {
                RDFPressedShellAnatomyUtility.EnsureShellAnatomy(
                    __instance.Pawn);
            }
        }
    }


    [StaticConstructorOnStartup]
    internal static class RDFPressedRJWShellPartSelectionBootstrap
    {
        static RDFPressedRJWShellPartSelectionBootstrap()
        {
            try
            {
                Type helper =
                    AccessTools.TypeByName(
                        "rjw.Genital_Helper");

                if (helper == null)
                    return;

                MethodInfo postfix =
                    typeof(RDFPressedRJWShellPartSelectionBootstrap)
                        .GetMethod(
                            "FilterPostfix",
                            BindingFlags.Static |
                            BindingFlags.NonPublic);

                Harmony harmony =
                    new Harmony(
                        "rdf.rubberdollfactory.pressed.rjw.shellparts.v03c1a");

                MethodInfo[] methods =
                    helper.GetMethods(
                        BindingFlags.Static |
                        BindingFlags.Public |
                        BindingFlags.NonPublic);

                int patched = 0;

                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo method = methods[i];

                    if (method == null ||
                        (method.Name != "get_AllPartsHediffList" &&
                         method.Name != "get_PartsHediffList"))
                    {
                        continue;
                    }

                    if (method.ReturnType !=
                        typeof(List<Hediff>))
                    {
                        continue;
                    }

                    harmony.Patch(
                        method,
                        null,
                        new HarmonyMethod(postfix));

                    patched++;
                }

                Log.Message(
                    "[RDF Dollpress] RJW shell-part selection hooks=" +
                    patched +
                    ".");
            }
            catch (Exception ex)
            {
                Log.Warning(
                    "[RDF Dollpress] RJW shell-part selection bootstrap failed: " +
                    ex.Message);
            }
        }

        private static Pawn PawnFromArgs(
            object[] args)
        {
            if (args == null)
                return null;

            for (int i = 0; i < args.Length; i++)
            {
                Pawn pawn = args[i] as Pawn;

                if (pawn != null)
                    return pawn;
            }

            return null;
        }

        private static void FilterPostfix(
            object[] __args,
            ref List<Hediff> __result)
        {
            Pawn pawn =
                PawnFromArgs(__args);

            if (pawn == null ||
                !RDFWrappedUtility.IsPressedDoll(pawn))
            {
                return;
            }

            RDFPressedShellAnatomyUtility.EnsureShellAnatomy(
                pawn);

            if (__result == null)
                return;

            List<Hediff> shell =
                new List<Hediff>();

            for (int i = 0; i < __result.Count; i++)
            {
                Hediff hediff = __result[i];

                if (RDFPressedShellAnatomyUtility.IsShellPart(
                        hediff))
                {
                    shell.Add(hediff);
                }
            }

            // Never destroy RJW compatibility if a third-party body/race
            // prevented shell creation. Filter only after all four parts exist.
            if (shell.Count >= 4)
                __result = shell;
        }
    }


    [StaticConstructorOnStartup]
    internal static class RDFPressedRJWAttractionBootstrap_v03c1a
    {
        static RDFPressedRJWAttractionBootstrap_v03c1a()
        {
            try
            {
                Type appraisal =
                    AccessTools.TypeByName(
                        "rjw.AppraisalResult");

                Type appraiser =
                    AccessTools.TypeByName(
                        "rjw.SexAppraiser");

                if (appraisal == null || appraiser == null)
                    return;

                Harmony harmony =
                    new Harmony(
                        "rdf.rubberdollfactory.pressed.rjw.attraction.v03c1a");

                int patched = 0;

                PropertyInfo p =
                    appraisal.GetProperty(
                        "ObserverAttraction",
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic);

                if (p != null)
                {
                    MethodInfo getter = p.GetGetMethod(true);

                    if (getter != null &&
                        getter.ReturnType == typeof(float))
                    {
                        MethodInfo postfix =
                            typeof(RDFPressedRJWAttractionBootstrap_v03c1a)
                                .GetMethod(
                                    "AttractionPostfix",
                                    BindingFlags.Static |
                                    BindingFlags.NonPublic);

                        harmony.Patch(
                            getter,
                            null,
                            new HarmonyMethod(postfix));

                        patched++;
                    }
                }

                MethodInfo[] methods =
                    appraiser.GetMethods(
                        BindingFlags.Static |
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic |
                        BindingFlags.DeclaredOnly);

                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo m = methods[i];

                    if (m == null ||
                        m.ReturnType != typeof(bool) ||
                        !m.Name.StartsWith(
                            "ValidFor",
                            StringComparison.Ordinal))
                    {
                        continue;
                    }

                    ParameterInfo[] pars = m.GetParameters();

                    if (pars.Length != 1 ||
                        pars[0].ParameterType != appraisal)
                    {
                        continue;
                    }

                    MethodInfo postfix =
                        typeof(RDFPressedRJWAttractionBootstrap_v03c1a)
                            .GetMethod(
                                "ValidityPostfix",
                                BindingFlags.Static |
                                BindingFlags.NonPublic);

                    harmony.Patch(
                        m,
                        null,
                        new HarmonyMethod(postfix));

                    patched++;
                }

                Log.Message(
                    "[RDF Dollpress] RJW owner/Doll attraction hooks=" +
                    patched +
                    ".");
            }
            catch (Exception ex)
            {
                Log.Warning(
                    "[RDF Dollpress] RJW owner/Doll attraction bootstrap failed: " +
                    ex.Message);
            }
        }

        private static void CollectPawns(
            object instance,
            List<Pawn> result)
        {
            if (instance == null || result == null)
                return;

            Type t = instance.GetType();

            FieldInfo[] fields =
                t.GetFields(
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);

            for (int i = 0; i < fields.Length; i++)
            {
                FieldInfo f = fields[i];

                if (f == null ||
                    !typeof(Pawn).IsAssignableFrom(f.FieldType))
                {
                    continue;
                }

                try
                {
                    Pawn pawn = f.GetValue(instance) as Pawn;

                    if (pawn != null && !result.Contains(pawn))
                        result.Add(pawn);
                }
                catch
                {
                }
            }

            PropertyInfo[] props =
                t.GetProperties(
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);

            for (int i = 0; i < props.Length; i++)
            {
                PropertyInfo p = props[i];

                if (p == null ||
                    p.GetIndexParameters().Length != 0 ||
                    !typeof(Pawn).IsAssignableFrom(p.PropertyType))
                {
                    continue;
                }

                try
                {
                    Pawn pawn = p.GetValue(instance, null) as Pawn;

                    if (pawn != null && !result.Contains(pawn))
                        result.Add(pawn);
                }
                catch
                {
                }
            }
        }

        private static Pawn PawnMemberByRole(
            object instance,
            string role)
        {
            if (instance == null ||
                string.IsNullOrEmpty(role))
            {
                return null;
            }

            Type t =
                instance.GetType();

            string[] names =
            {
                role,
                role.ToLowerInvariant(),
                "<" + role + ">k__BackingField"
            };

            for (int i = 0;
                i < names.Length;
                i++)
            {
                PropertyInfo p =
                    t.GetProperty(
                        names[i],
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic |
                        BindingFlags.IgnoreCase);

                if (p != null &&
                    p.GetIndexParameters().Length == 0 &&
                    typeof(Pawn).IsAssignableFrom(
                        p.PropertyType))
                {
                    try
                    {
                        Pawn pawn =
                            p.GetValue(
                                instance,
                                null) as Pawn;

                        if (pawn != null)
                            return pawn;
                    }
                    catch
                    {
                    }
                }

                FieldInfo f =
                    t.GetField(
                        names[i],
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic |
                        BindingFlags.IgnoreCase);

                if (f != null &&
                    typeof(Pawn).IsAssignableFrom(
                        f.FieldType))
                {
                    try
                    {
                        Pawn pawn =
                            f.GetValue(instance) as Pawn;

                        if (pawn != null)
                            return pawn;
                    }
                    catch
                    {
                    }
                }
            }

            // Last-resort semantic scan for RJW builds that rename backing
            // members but still include "observer" in the field/property name.
            FieldInfo[] fields =
                t.GetFields(
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);

            for (int i = 0;
                i < fields.Length;
                i++)
            {
                FieldInfo f =
                    fields[i];

                if (f == null ||
                    !typeof(Pawn).IsAssignableFrom(
                        f.FieldType) ||
                    f.Name.IndexOf(
                        role,
                        StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                try
                {
                    Pawn pawn =
                        f.GetValue(instance) as Pawn;

                    if (pawn != null)
                        return pawn;
                }
                catch
                {
                }
            }

            PropertyInfo[] props =
                t.GetProperties(
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);

            for (int i = 0;
                i < props.Length;
                i++)
            {
                PropertyInfo p =
                    props[i];

                if (p == null ||
                    p.GetIndexParameters().Length != 0 ||
                    !typeof(Pawn).IsAssignableFrom(
                        p.PropertyType) ||
                    p.Name.IndexOf(
                        role,
                        StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                try
                {
                    Pawn pawn =
                        p.GetValue(
                            instance,
                            null) as Pawn;

                    if (pawn != null)
                        return pawn;
                }
                catch
                {
                }
            }

            return null;
        }

        private static bool ThirdPartyDollObserver(
            object appraisal)
        {
            Pawn observer =
                PawnMemberByRole(
                    appraisal,
                    "Observer");

            if (observer == null ||
                !RDFWrappedUtility.IsPressedDoll(
                    observer))
            {
                return false;
            }

            HediffComp_RDFPressedDollData data =
                RDFWrappedUtility.GetPressedDollData(
                    observer);

            if (data == null ||
                !data.ThirdPartyServiceAllowed)
            {
                return false;
            }

            Pawn partner =
                PawnMemberByRole(
                    appraisal,
                    "Target");

            if (partner == null)
            {
                List<Pawn> pawns =
                    new List<Pawn>();

                CollectPawns(
                    appraisal,
                    pawns);

                for (int i = 0;
                    i < pawns.Count;
                    i++)
                {
                    if (pawns[i] != observer)
                    {
                        partner = pawns[i];
                        break;
                    }
                }
            }

            if (partner == null ||
                partner == observer)
            {
                return false;
            }

            // The owner is already handled by the established OwnedPair path.
            // This branch exists specifically for permitted non-owner users.
            if (partner == data.OwnerPawn)
                return false;

            return true;
        }


        private static bool OwnedPair(
            object appraisal)
        {
            List<Pawn> pawns = new List<Pawn>();
            CollectPawns(appraisal, pawns);

            if (pawns.Count < 2)
                return false;

            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn doll = pawns[i];

                if (!RDFWrappedUtility.IsPressedDoll(doll))
                    continue;

                Pawn owner =
                    RDFWrappedUtility.PressedDollOwner(doll);

                if (owner == null)
                    continue;

                for (int j = 0; j < pawns.Count; j++)
                {
                    if (pawns[j] == owner)
                        return true;
                }
            }

            return false;
        }

        private static void AttractionPostfix(
            object __instance,
            ref float __result)
        {
            if ((OwnedPair(__instance) ||
                 ThirdPartyDollObserver(__instance)) &&
                __result < 1f)
            {
                __result = 1f;
            }
        }

        private static void ValidityPostfix(
            MethodBase __originalMethod,
            object[] __args,
            ref bool __result)
        {
            if (__args == null ||
                __args.Length == 0)
            {
                return;
            }

            object appraisal =
                __args[0];

            if (OwnedPair(appraisal))
            {
                __result = true;
                return;
            }

            // Third-party permission removes only the DOLL'S veto.
            // Do not globally force every ValidFor* direction, because the
            // initiating colonist is still allowed to have their own normal
            // RJW attraction rules.
            if (__originalMethod != null &&
                string.Equals(
                    __originalMethod.Name,
                    "ValidForObserver",
                    StringComparison.Ordinal) &&
                ThirdPartyDollObserver(appraisal))
            {
                __result = true;

                Log.Message(
                    "[RDF Dollpress] third-party Doll attraction veto bypassed for RJW ValidForObserver.");
            }
        }
    }


    [Flags]
    internal enum RDFPressedShellUse
    {
        None = 0,
        Breasts = 1,
        Vagina = 2,
        Anus = 4,
        Cock = 8
    }


    internal static class RDFPressedOptionalPreferenceUtility
    {
        private static Type quirkUtilityType;
        private static MethodInfo[] hasQuirkMethods;
        private static bool quirkScanDone;
        private static bool quirkBridgeLogged;

        private static void EnsureQuirkBridge()
        {
            if (quirkScanDone)
                return;

            quirkScanDone = true;

            string[] knownTypes =
            {
                "RJWQuirks.QuirkUtility",
                "RJWQuirks.QuirksUtility",
                "rjw.QuirkUtility"
            };

            for (int i = 0; i < knownTypes.Length; i++)
            {
                quirkUtilityType =
                    AccessTools.TypeByName(
                        knownTypes[i]);

                if (quirkUtilityType != null)
                    break;
            }

            if (quirkUtilityType == null)
            {
                try
                {
                    Assembly[] assemblies =
                        AppDomain.CurrentDomain.GetAssemblies();

                    for (int a = 0; a < assemblies.Length &&
                        quirkUtilityType == null; a++)
                    {
                        Type[] types;

                        try
                        {
                            types = assemblies[a].GetTypes();
                        }
                        catch
                        {
                            continue;
                        }

                        for (int t = 0; t < types.Length; t++)
                        {
                            Type type = types[t];

                            if (type != null &&
                                type.Name == "QuirkUtility")
                            {
                                quirkUtilityType = type;
                                break;
                            }
                        }
                    }
                }
                catch
                {
                }
            }

            if (quirkUtilityType == null)
                return;

            List<MethodInfo> methods =
                new List<MethodInfo>();

            MethodInfo[] all =
                quirkUtilityType.GetMethods(
                    BindingFlags.Static |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);

            for (int i = 0; i < all.Length; i++)
            {
                MethodInfo method = all[i];

                if (method != null &&
                    method.Name == "HasQuirk" &&
                    method.ReturnType == typeof(bool))
                {
                    methods.Add(method);
                }
            }

            hasQuirkMethods = methods.ToArray();

            if (!quirkBridgeLogged)
            {
                quirkBridgeLogged = true;
                Log.Message(
                    "[RDF Dollpress] optional RJW Quirks bridge: type=" +
                    quirkUtilityType.FullName +
                    ", HasQuirk overloads=" +
                    hasQuirkMethods.Length +
                    ".");
            }
        }

        private static object ResolveQuirkArgument(
            Type type,
            string name)
        {
            if (type == typeof(string))
                return name;

            if (type.IsEnum)
            {
                try
                {
                    return Enum.Parse(
                        type,
                        name,
                        true);
                }
                catch
                {
                    return null;
                }
            }

            FieldInfo field =
                type.GetField(
                    name,
                    BindingFlags.Static |
                    BindingFlags.Public |
                    BindingFlags.NonPublic |
                    BindingFlags.IgnoreCase);

            if (field != null)
            {
                try
                {
                    return field.GetValue(null);
                }
                catch
                {
                }
            }

            PropertyInfo property =
                type.GetProperty(
                    name,
                    BindingFlags.Static |
                    BindingFlags.Public |
                    BindingFlags.NonPublic |
                    BindingFlags.IgnoreCase);

            if (property != null &&
                property.CanRead)
            {
                try
                {
                    return property.GetValue(
                        null,
                        null);
                }
                catch
                {
                }
            }

            return null;
        }

        internal static bool HasAnyQuirk(
            Pawn pawn,
            params string[] names)
        {
            if (pawn == null ||
                names == null ||
                names.Length == 0)
            {
                return false;
            }

            EnsureQuirkBridge();

            if (quirkUtilityType == null ||
                hasQuirkMethods == null)
            {
                return false;
            }

            for (int m = 0; m < hasQuirkMethods.Length; m++)
            {
                MethodInfo method =
                    hasQuirkMethods[m];

                ParameterInfo[] parameters =
                    method.GetParameters();

                if (parameters == null ||
                    parameters.Length != 2)
                {
                    continue;
                }

                int pawnIndex = -1;
                int quirkIndex = -1;

                if (parameters[0].ParameterType.IsAssignableFrom(
                        typeof(Pawn)))
                {
                    pawnIndex = 0;
                    quirkIndex = 1;
                }
                else if (parameters[1].ParameterType.IsAssignableFrom(
                        typeof(Pawn)))
                {
                    pawnIndex = 1;
                    quirkIndex = 0;
                }

                if (pawnIndex < 0)
                    continue;

                for (int n = 0; n < names.Length; n++)
                {
                    object quirkArg =
                        ResolveQuirkArgument(
                            parameters[quirkIndex].ParameterType,
                            names[n]);

                    if (quirkArg == null)
                        continue;

                    object[] args =
                        new object[2];

                    args[pawnIndex] = pawn;
                    args[quirkIndex] = quirkArg;

                    try
                    {
                        if ((bool)method.Invoke(
                            null,
                            args))
                        {
                            return true;
                        }
                    }
                    catch
                    {
                    }
                }
            }

            return false;
        }

        internal static int IdeologyBias(
            Pawn pawn,
            Pawn other)
        {
            if (pawn == null ||
                !ModsConfig.IdeologyActive)
            {
                return 0;
            }

            try
            {
                PropertyInfo ideoProperty =
                    pawn.GetType().GetProperty(
                        "Ideo",
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic);

                object ideo =
                    ideoProperty == null
                        ? null
                        : ideoProperty.GetValue(
                            pawn,
                            null);

                if (ideo == null)
                    return 0;

                PropertyInfo preceptsProperty =
                    ideo.GetType().GetProperty(
                        "PreceptsListForReading",
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic);

                System.Collections.IEnumerable precepts =
                    preceptsProperty == null
                        ? null
                        : preceptsProperty.GetValue(
                            ideo,
                            null) as System.Collections.IEnumerable;

                if (precepts == null)
                    return 0;

                int bias = 0;

                foreach (object precept in precepts)
                {
                    if (precept == null)
                        continue;

                    FieldInfo defField =
                        precept.GetType().GetField(
                            "def",
                            BindingFlags.Instance |
                            BindingFlags.Public |
                            BindingFlags.NonPublic);

                    object def = null;

                    if (defField != null)
                    {
                        try
                        {
                            def = defField.GetValue(precept);
                        }
                        catch
                        {
                            def = null;
                        }
                    }

                    if (def == null)
                    {
                        PropertyInfo defProperty =
                            precept.GetType().GetProperty(
                                "def",
                                BindingFlags.Instance |
                                BindingFlags.Public |
                                BindingFlags.NonPublic);

                        if (defProperty != null)
                        {
                            def =
                                defProperty.GetValue(
                                    precept,
                                    null);
                        }
                    }

                    Def verseDef = def as Def;

                    if (verseDef == null ||
                        string.IsNullOrEmpty(verseDef.defName))
                    {
                        continue;
                    }

                    string n =
                        verseDef.defName.ToLowerInvariant();

                    // Soft optional hooks only. No hard dependency on RDF
                    // Ideology or Sexperience Ideology DefNames.
                    if ((n.Contains("bodymod") ||
                         n.Contains("body_mod")) &&
                        (n.Contains("approve") ||
                         n.Contains("good") ||
                         n.Contains("encourage")))
                    {
                        bias++;
                    }

                    if ((n.Contains("lovin") ||
                         n.Contains("sex")) &&
                        (n.Contains("free") ||
                         n.Contains("approve")))
                    {
                        bias++;
                    }

                    if ((n.Contains("lovin") ||
                         n.Contains("sex")) &&
                        (n.Contains("horrible") ||
                         n.Contains("forbid")))
                    {
                        bias--;
                    }
                }

                if (bias > 1) return 1;
                if (bias < -1) return -1;
                return bias;
            }
            catch
            {
                return 0;
            }
        }
    }


    internal static class RDFPressedRJWOrgasmTracker
    {
        private static readonly Dictionary<int, int> counts =
            new Dictionary<int, int>();

        internal static void Register(
            Pawn pawn)
        {
            if (pawn == null ||
                !RDFWrappedUtility.IsPressedDoll(pawn))
            {
                return;
            }

            int value;
            counts.TryGetValue(
                pawn.thingIDNumber,
                out value);

            counts[pawn.thingIDNumber] =
                value + 1;
        }

        internal static int Consume(
            Pawn pawn,
            int fallback)
        {
            if (pawn == null)
                return fallback;

            int value;

            if (counts.TryGetValue(
                    pawn.thingIDNumber,
                    out value))
            {
                counts.Remove(
                    pawn.thingIDNumber);

                if (value > fallback)
                    return value;
            }

            return fallback;
        }
    }


    [StaticConstructorOnStartup]
    internal static class RDFPressedRJWOrgasmBootstrap_v03c1a
    {
        static RDFPressedRJWOrgasmBootstrap_v03c1a()
        {
            try
            {
                Type sexUtility =
                    AccessTools.TypeByName(
                        "rjw.SexUtility");

                if (sexUtility == null)
                    return;

                MethodInfo postfix =
                    typeof(RDFPressedRJWOrgasmBootstrap_v03c1a)
                        .GetMethod(
                            "Postfix",
                            BindingFlags.Static |
                            BindingFlags.NonPublic);

                Harmony harmony =
                    new Harmony(
                        "rdf.rubberdollfactory.pressed.orgasmtracker.v03c1a");

                MethodInfo[] methods =
                    sexUtility.GetMethods(
                        BindingFlags.Static |
                        BindingFlags.Public |
                        BindingFlags.NonPublic);

                int patched = 0;

                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo method = methods[i];

                    if (method == null ||
                        method.Name != "SatisfyPersonal")
                    {
                        continue;
                    }

                    harmony.Patch(
                        method,
                        null,
                        new HarmonyMethod(postfix));

                    patched++;
                }

                Log.Message(
                    "[RDF Dollpress] RJW SatisfyPersonal orgasm tracker hooks=" +
                    patched +
                    ".");
            }
            catch (Exception ex)
            {
                Log.Warning(
                    "[RDF Dollpress] RJW orgasm tracker bootstrap failed: " +
                    ex.Message);
            }
        }

        private static Pawn PawnFromSexProps(
            object props)
        {
            if (props == null)
                return null;

            FieldInfo field =
                props.GetType().GetField(
                    "pawn",
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);

            if (field != null)
            {
                try
                {
                    return field.GetValue(props) as Pawn;
                }
                catch
                {
                }
            }

            PropertyInfo property =
                props.GetType().GetProperty(
                    "pawn",
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);

            if (property != null)
            {
                try
                {
                    return property.GetValue(
                        props,
                        null) as Pawn;
                }
                catch
                {
                }
            }

            return null;
        }

        private static void Postfix(
            object[] __args)
        {
            if (__args == null)
                return;

            Pawn subject = null;

            // Current RJW 1.6 exposes either Pawn as an explicit first
            // parameter or the subject via SexProps.pawn. Support both.
            for (int i = 0; i < __args.Length; i++)
            {
                Pawn pawn = __args[i] as Pawn;

                if (pawn != null)
                {
                    subject = pawn;
                    break;
                }
            }

            if (subject == null)
            {
                for (int i = 0; i < __args.Length; i++)
                {
                    Pawn pawn =
                        PawnFromSexProps(
                            __args[i]);

                    if (pawn != null)
                    {
                        subject = pawn;
                        break;
                    }
                }
            }

            RDFPressedRJWOrgasmTracker.Register(
                subject);
        }
    }


    internal static class RDFPressedPrecisionResolver
    {
        private static bool Contains(
            string value,
            string token)
        {
            return !string.IsNullOrEmpty(value) &&
                value.IndexOf(
                    token,
                    StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static RDFPressedShellUse InferShellUse(
            string sexType,
            string interactionName,
            bool dollSubmissive)
        {
            string combined =
                (sexType ?? string.Empty) +
                "|" +
                (interactionName ?? string.Empty);

            if (Contains(combined, "DoublePenetration"))
            {
                return dollSubmissive
                    ? RDFPressedShellUse.Vagina |
                        RDFPressedShellUse.Anus
                    : RDFPressedShellUse.Cock;
            }

            if (Contains(combined, "Vaginal"))
            {
                return dollSubmissive
                    ? RDFPressedShellUse.Vagina
                    : RDFPressedShellUse.Cock;
            }

            if (Contains(combined, "Anal") &&
                !Contains(combined, "Rimming"))
            {
                return dollSubmissive
                    ? RDFPressedShellUse.Anus
                    : RDFPressedShellUse.Cock;
            }

            if (Contains(combined, "Breastjob") ||
                Contains(combined, "Boobjob"))
            {
                return dollSubmissive
                    ? RDFPressedShellUse.Breasts
                    : RDFPressedShellUse.Cock;
            }

            // Cunnilingus/rimming have a clear receiving shell opening.
            if (Contains(combined, "Cunnilingus"))
            {
                return dollSubmissive
                    ? RDFPressedShellUse.Vagina
                    : RDFPressedShellUse.None;
            }

            if (Contains(combined, "Rimming"))
            {
                return dollSubmissive
                    ? RDFPressedShellUse.Anus
                    : RDFPressedShellUse.None;
            }

            // Fellatio: the penetrator's cock is the only RDF shell sexpart
            // involved. If Doll is the submissive/oral side, its mouth is used
            // but there is intentionally no synthetic mouth sexpart in c1.
            if (Contains(combined, "Fellatio") ||
                Contains(combined, "Blowjob"))
            {
                return dollSubmissive
                    ? RDFPressedShellUse.None
                    : RDFPressedShellUse.Cock;
            }

            // Handjob uses the receiver's cock; fingering uses the receiver's
            // vaginal opening. Keep these conservative rather than pretending
            // hands/mouth are Rubber sexparts.
            if (Contains(combined, "Handjob"))
            {
                return dollSubmissive
                    ? RDFPressedShellUse.None
                    : RDFPressedShellUse.Cock;
            }

            if (Contains(combined, "Fingering"))
            {
                return dollSubmissive
                    ? RDFPressedShellUse.Vagina
                    : RDFPressedShellUse.None;
            }

            if (Contains(combined, "Sixtynine"))
            {
                // Simultaneous oral is intentionally logged as generic shell
                // service unless the current interaction exposes a clearer
                // selected part in a later RJW API.
                return RDFPressedShellUse.None;
            }

            return RDFPressedShellUse.None;
        }

        private static int ClampReaction(
            int score)
        {
            if (score >= 1) return 1;
            if (score <= -1) return -1;
            return 0;
        }

        private static RDFPressedDisposition DispositionFromScore(
            int score)
        {
            int clamped =
                ClampReaction(score);

            return clamped > 0
                ? RDFPressedDisposition.Positive
                : clamped < 0
                    ? RDFPressedDisposition.Negative
                    : RDFPressedDisposition.Neutral;
        }

        private static bool Uses(
            RDFPressedShellUse use,
            RDFPressedShellUse flag)
        {
            return (use & flag) != 0;
        }

        private static int PreferenceBias(
            Pawn doll,
            Pawn other,
            RDFPressedShellUse use,
            string sexType,
            bool dollSubmissive,
            bool oversized)
        {
            int bias = 0;

            if (dollSubmissive &&
                RDFPressedOptionalPreferenceUtility.HasAnyQuirk(
                    doll,
                    "Submissive",
                    "Sub",
                    "Bottom"))
            {
                bias++;
            }

            if (!dollSubmissive &&
                RDFPressedOptionalPreferenceUtility.HasAnyQuirk(
                    doll,
                    "Dominant",
                    "Dom",
                    "Top"))
            {
                bias++;
            }

            if (Uses(use, RDFPressedShellUse.Anus))
            {
                if (RDFPressedOptionalPreferenceUtility.HasAnyQuirk(
                    doll,
                    "Anal",
                    "AnalLover",
                    "Anal Lover",
                    "ButtLover"))
                {
                    bias += 2;
                }
            }

            if (Uses(use, RDFPressedShellUse.Breasts) &&
                RDFPressedOptionalPreferenceUtility.HasAnyQuirk(
                    doll,
                    "BreastLover",
                    "Breasts",
                    "Boobjob"))
            {
                bias++;
            }

            if ((Contains(sexType, "Oral") ||
                 Contains(sexType, "Fellatio") ||
                 Contains(sexType, "Cunnilingus")) &&
                RDFPressedOptionalPreferenceUtility.HasAnyQuirk(
                    doll,
                    "Oral",
                    "OralLover",
                    "Oral Lover"))
            {
                bias++;
            }

            if (oversized &&
                RDFPressedOptionalPreferenceUtility.HasAnyQuirk(
                    doll,
                    "SizeQueen",
                    "Size Queen",
                    "Big",
                    "BigLover"))
            {
                bias += 2;
            }

            if (RDFPressedOptionalPreferenceUtility.HasAnyQuirk(
                doll,
                "Masochist",
                "PainLover"))
            {
                bias++;
            }

            bias +=
                RDFPressedOptionalPreferenceUtility.IdeologyBias(
                    doll,
                    other);

            if (other != null &&
                doll.relations != null)
            {
                try
                {
                    int opinion =
                        doll.relations.OpinionOf(
                            other);

                    if (opinion >= 40)
                        bias++;
                    else if (opinion <= -20)
                        bias--;
                }
                catch
                {
                }
            }

            if (bias > 2) return 2;
            if (bias < -2) return -2;
            return bias;
        }

        private static string ReactionSuffix(
            RDFPressedDisposition disposition)
        {
            return RDFPressedThoughtUtility.ReactionSuffix(
                disposition);
        }

        private static void GainExactUseMemory(
            Pawn doll,
            RDFPressedShellPartKind kind)
        {
            string defName = null;

            if (kind == RDFPressedShellPartKind.Vagina)
                defName = "RDF_Precision_RubberVaginaUsed";
            else if (kind == RDFPressedShellPartKind.Anus)
                defName = "RDF_Precision_RubberAnusUsed";
            else if (kind == RDFPressedShellPartKind.Cock)
                defName = "RDF_Precision_RubberCockUsed";
            else if (kind == RDFPressedShellPartKind.Breasts)
                defName = "RDF_Precision_RubberBreastsUsed";

            RDFPressedThoughtUtility.GainMemoryByName(
                doll,
                defName);
        }

        private static string FirstUseBaseDef(
            HediffComp_RDFPressedDollData data,
            RDFPressedShellPartKind kind)
        {
            if (data == null)
                return null;

            if (kind == RDFPressedShellPartKind.Vagina)
            {
                if (data.OriginalHadVagina)
                    return "RDF_Precision_FirstVagina_Familiar_";

                if (data.OriginalGenderValue == (int)Gender.Male)
                    return "RDF_Precision_FirstVagina_MaleOrigin_";

                return "RDF_Precision_FirstVagina_New_";
            }

            if (kind == RDFPressedShellPartKind.Anus)
                return "RDF_Precision_FirstAnus_";

            if (kind == RDFPressedShellPartKind.Cock)
            {
                if (data.OriginalHadPenis)
                    return "RDF_Precision_FirstCock_Familiar_";

                if (data.OriginalGenderValue == (int)Gender.Female)
                    return "RDF_Precision_FirstCock_FemaleOrigin_";

                return "RDF_Precision_FirstCock_New_";
            }

            if (kind == RDFPressedShellPartKind.Breasts)
            {
                return data.OriginalHadBreasts
                    ? "RDF_Precision_FirstBreasts_Familiar_"
                    : "RDF_Precision_FirstBreasts_New_";
            }

            return null;
        }

        private static void GainFirstUseMemory(
            Pawn doll,
            HediffComp_RDFPressedDollData data,
            RDFPressedShellPartKind kind,
            RDFPressedDisposition reaction,
            bool isRape)
        {
            if (doll == null ||
                data == null ||
                isRape)
            {
                // Rape/unwanted events never receive a positive/neutral
                // "first use" framing. The dedicated unwanted memory already
                // describes the lack of consent.
                return;
            }

            string baseDef =
                FirstUseBaseDef(
                    data,
                    kind);

            if (string.IsNullOrEmpty(baseDef))
                return;

            RDFPressedThoughtUtility.GainMemoryByName(
                doll,
                baseDef +
                ReactionSuffix(reaction));
        }

        private static void GainAdaptationMemory(
            Pawn doll,
            RDFPressedShellPartKind kind,
            int count)
        {
            if (count != 3)
                return;

            string defName = null;

            if (kind == RDFPressedShellPartKind.Vagina)
                defName = "RDF_Precision_AdaptedVagina";
            else if (kind == RDFPressedShellPartKind.Anus)
                defName = "RDF_Precision_AdaptedAnus";
            else if (kind == RDFPressedShellPartKind.Cock)
                defName = "RDF_Precision_AdaptedCock";
            else if (kind == RDFPressedShellPartKind.Breasts)
                defName = "RDF_Precision_AdaptedBreasts";

            RDFPressedThoughtUtility.GainMemoryByName(
                doll,
                defName);
        }

        private static float ReceiverCapacity(
            Pawn receiver,
            bool anal)
        {
            if (receiver == null)
                return 0f;

            if (RDFWrappedUtility.IsPressedDoll(receiver))
            {
                return anal
                    ? RDFPressedShellAnatomyUtility.AnusSeverity
                    : RDFPressedShellAnatomyUtility.VaginaSeverity;
            }

            return RDFPressedRJWCompatUtility.LargestSexPartSeverity(
                receiver,
                anal
                    ? "is_anus"
                    : "is_vagina");
        }

        private static float PenetratorSize(
            Pawn penetrator)
        {
            if (penetrator == null)
                return 0f;

            if (RDFWrappedUtility.IsPressedDoll(penetrator))
                return RDFPressedShellAnatomyUtility.CockSeverity;

            return RDFPressedRJWCompatUtility.LargestSexPartSeverity(
                penetrator,
                "is_penis");
        }

        private static float SizeRatio(
            Pawn doll,
            Pawn other,
            RDFPressedShellUse use,
            string sexType,
            bool dollSubmissive)
        {
            bool vaginal =
                Uses(use, RDFPressedShellUse.Vagina);

            bool anal =
                Uses(use, RDFPressedShellUse.Anus);

            bool cock =
                Uses(use, RDFPressedShellUse.Cock);

            if (dollSubmissive &&
                (vaginal || anal))
            {
                float penetrator =
                    PenetratorSize(other);

                float receiver =
                    anal
                        ? RDFPressedShellAnatomyUtility.AnusSeverity
                        : RDFPressedShellAnatomyUtility.VaginaSeverity;

                if (penetrator > 0f &&
                    receiver > 0.01f)
                {
                    return penetrator / receiver;
                }
            }

            if (!dollSubmissive &&
                cock)
            {
                bool intoAnal =
                    Contains(sexType, "Anal");

                bool intoVaginal =
                    Contains(sexType, "Vaginal") ||
                    Contains(sexType, "DoublePenetration");

                if (intoAnal || intoVaginal)
                {
                    float receiver =
                        ReceiverCapacity(
                            other,
                            intoAnal);

                    if (receiver > 0.01f)
                    {
                        return RDFPressedShellAnatomyUtility.CockSeverity /
                            receiver;
                    }
                }
            }

            return 0f;
        }

        private static void GainSizeMemory(
            Pawn doll,
            bool dollSubmissive,
            RDFPressedDisposition reaction,
            float ratio)
        {
            if (ratio < 1.60f)
                return;

            string baseDef =
                dollSubmissive
                    ? "RDF_Precision_OversizedReceived_"
                    : "RDF_Precision_MassiveCockMismatch_";

            RDFPressedThoughtUtility.GainMemoryByName(
                doll,
                baseDef +
                ReactionSuffix(reaction));
        }

        private static void GainOwnerPartMemory(
            Pawn owner,
            RDFPressedShellUse use)
        {
            if (owner == null)
                return;

            if (Uses(use, RDFPressedShellUse.Vagina))
            {
                RDFPressedThoughtUtility.GainMemoryByName(
                    owner,
                    "RDF_Precision_OwnerRubberVagina");
            }

            if (Uses(use, RDFPressedShellUse.Anus))
            {
                RDFPressedThoughtUtility.GainMemoryByName(
                    owner,
                    "RDF_Precision_OwnerRubberAnus");
            }

            if (Uses(use, RDFPressedShellUse.Cock))
            {
                RDFPressedThoughtUtility.GainMemoryByName(
                    owner,
                    "RDF_Precision_OwnerRubberCock");
            }

            if (Uses(use, RDFPressedShellUse.Breasts))
            {
                RDFPressedThoughtUtility.GainMemoryByName(
                    owner,
                    "RDF_Precision_OwnerRubberBreasts");
            }
        }

        private static void RecordPart(
            Pawn doll,
            HediffComp_RDFPressedDollData data,
            RDFPressedShellPartKind kind,
            RDFPressedDisposition reaction,
            bool isRape)
        {
            if (doll == null ||
                data == null)
            {
                return;
            }

            int before =
                data.ShellPartUseCount(
                    kind);

            int after =
                data.RecordShellPartUse(
                    kind);

            GainExactUseMemory(
                doll,
                kind);

            if (before == 0)
            {
                GainFirstUseMemory(
                    doll,
                    data,
                    kind,
                    reaction,
                    isRape);
            }

            GainAdaptationMemory(
                doll,
                kind,
                after);
        }

        internal static void ResolveAndApply(
            Pawn doll,
            Pawn other,
            bool ownerPair,
            bool dollSubmissive,
            bool isRape,
            string sexType,
            string interactionName,
            int orgasms)
        {
            if (doll == null)
                return;

            HediffComp_RDFPressedDollData data =
                RDFWrappedUtility.GetPressedDollData(
                    doll);

            if (data == null)
                return;

            if (other != null &&
                other.RaceProps != null &&
                other.RaceProps.Animal)
            {
                // Locked design rule: animal-partner Thoughts stay general and
                // non-graphic. The c0 generic Owner/Other memory remains, but
                // c1 deliberately suppresses explicit Rubber-part memories.
                Log.Message(
                    "[RDF Dollpress] Precision resolver kept animal-partner event general for " +
                    doll.LabelShort +
                    ".");
                return;
            }

            RDFPressedShellUse use =
                InferShellUse(
                    sexType,
                    interactionName,
                    dollSubmissive);

            data.RecordResolvedSexEvent();

            float ratio =
                SizeRatio(
                    doll,
                    other,
                    use,
                    sexType,
                    dollSubmissive);

            bool oversized =
                ratio >= 1.60f;

            int score =
                (int)RDFPressedThoughtUtility.Disposition(
                    doll);

            score +=
                PreferenceBias(
                    doll,
                    other,
                    use,
                    sexType,
                    dollSubmissive,
                    oversized);

            // Repeated experience can soften a negative first reaction toward
            // neutral, but never overrides an RJW nonconsensual event.
            int experience =
                data.ResolvedSexEvents;

            if (!isRape &&
                experience >= 4 &&
                score < 0)
            {
                score++;
            }

            if (isRape)
                score = -1;

            RDFPressedDisposition reaction =
                DispositionFromScore(
                    score);

            if (Uses(use, RDFPressedShellUse.Vagina))
            {
                RecordPart(
                    doll,
                    data,
                    RDFPressedShellPartKind.Vagina,
                    reaction,
                    isRape);
            }

            if (Uses(use, RDFPressedShellUse.Anus))
            {
                RecordPart(
                    doll,
                    data,
                    RDFPressedShellPartKind.Anus,
                    reaction,
                    isRape);
            }

            if (Uses(use, RDFPressedShellUse.Cock))
            {
                RecordPart(
                    doll,
                    data,
                    RDFPressedShellPartKind.Cock,
                    reaction,
                    isRape);
            }

            if (Uses(use, RDFPressedShellUse.Breasts))
            {
                RecordPart(
                    doll,
                    data,
                    RDFPressedShellPartKind.Breasts,
                    reaction,
                    isRape);
            }

            if (!isRape)
            {
                GainSizeMemory(
                    doll,
                    dollSubmissive,
                    reaction,
                    ratio);
            }

            float pain = 0f;

            try
            {
                if (doll.health != null &&
                    doll.health.hediffSet != null)
                {
                    pain =
                        doll.health.hediffSet.PainTotal;
                }
            }
            catch
            {
                pain = 0f;
            }

            if (pain >= 0.12f &&
                (isRape || oversized))
            {
                RDFPressedThoughtUtility.GainMemoryByName(
                    doll,
                    "RDF_Precision_PainfulShellUse");
            }

            if (orgasms > 0)
            {
                if (isRape)
                {
                    RDFPressedThoughtUtility.GainMemoryByName(
                        doll,
                        "RDF_Precision_OrgasmDuringUnwantedUse");
                }
                else
                {
                    RDFPressedThoughtUtility.GainMemoryByName(
                        doll,
                        "RDF_Precision_OrgasmDuringShellUse_" +
                        ReactionSuffix(reaction));
                }
            }

            if (ownerPair)
            {
                GainOwnerPartMemory(
                    other,
                    use);
            }

            string context =
                ownerPair
                    ? "owner"
                    : data.IsClaimed
                        ? "thirdParty"
                        : "unclaimed";

            Log.Message(
                "[RDF Dollpress] Precision sex resolver: doll=" +
                doll.LabelShort +
                ", context=" +
                context +
                ", sexType=" +
                (sexType ?? "unknown") +
                ", interaction=" +
                (interactionName ?? "unknown") +
                ", shellUse=" +
                use +
                ", originalGender=" +
                ((Gender)data.OriginalGenderValue) +
                ", original[p/v/a/b]=" +
                data.OriginalHadPenis +
                "/" +
                data.OriginalHadVagina +
                "/" +
                data.OriginalHadAnus +
                "/" +
                data.OriginalHadBreasts +
                ", ratio=" +
                ratio.ToString("0.00") +
                ", pain=" +
                pain.ToString("0.00") +
                ", orgasms=" +
                orgasms +
                ", rape=" +
                isRape +
                ", reaction=" +
                reaction +
                ".");
        }
    }


    [StaticConstructorOnStartup]
    internal static class RDFPressedRJWSexThoughtBootstrap_v03c1a
    {
        static RDFPressedRJWSexThoughtBootstrap_v03c1a()
        {
            try
            {
                Type sexUtility =
                    AccessTools.TypeByName(
                        "rjw.SexUtility");

                if (sexUtility == null)
                    return;

                MethodInfo[] methods =
                    sexUtility.GetMethods(
                        BindingFlags.Static |
                        BindingFlags.Public |
                        BindingFlags.NonPublic);

                MethodInfo process = null;

                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo method = methods[i];

                    if (method == null ||
                        method.Name != "ProcessSex")
                    {
                        continue;
                    }

                    ParameterInfo[] parameters =
                        method.GetParameters();

                    if (parameters != null &&
                        parameters.Length == 1)
                    {
                        process = method;
                        break;
                    }
                }

                if (process == null)
                {
                    Log.Warning(
                        "[RDF Dollpress] RJW ProcessSex not found; Pressed sex-event memories disabled.");
                    return;
                }

                MethodInfo postfix =
                    typeof(RDFPressedRJWSexThoughtBootstrap_v03c1a)
                        .GetMethod(
                            "ProcessSexPostfix",
                            BindingFlags.Static |
                            BindingFlags.NonPublic);

                new Harmony(
                    "rdf.rubberdollfactory.pressed.sexthoughts.v03c1a")
                    .Patch(
                        process,
                        null,
                        new HarmonyMethod(postfix));

                Log.Message(
                    "[RDF Dollpress] RJW ProcessSex -> Pressed Thought/Memory completion hook active.");
            }
            catch (Exception ex)
            {
                Log.Warning(
                    "[RDF Dollpress] RJW Pressed sex-memory hook failed: " +
                    ex.Message);
            }
        }

        private static object FieldOrProperty(
            object instance,
            string name)
        {
            if (instance == null ||
                string.IsNullOrEmpty(name))
            {
                return null;
            }

            Type type = instance.GetType();

            FieldInfo field =
                type.GetField(
                    name,
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);

            if (field != null)
            {
                try
                {
                    return field.GetValue(instance);
                }
                catch
                {
                }
            }

            PropertyInfo property =
                type.GetProperty(
                    name,
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);

            if (property != null &&
                property.GetIndexParameters().Length == 0)
            {
                try
                {
                    return property.GetValue(
                        instance,
                        null);
                }
                catch
                {
                }
            }

            return null;
        }

        private static bool BoolValue(
            object instance,
            string name)
        {
            object value =
                FieldOrProperty(
                    instance,
                    name);

            return value is bool &&
                (bool)value;
        }

        private static int IntValue(
            object instance,
            string name)
        {
            object value =
                FieldOrProperty(
                    instance,
                    name);

            if (value is int)
                return (int)value;

            return 0;
        }

        private static string SexTypeString(
            object props)
        {
            object value =
                FieldOrProperty(
                    props,
                    "sexType");

            if (value == null)
                value =
                    FieldOrProperty(
                        props,
                        "interaction");

            return value == null
                ? "unknown"
                : value.ToString();
        }

        private static string DefNameFromObject(
            object value)
        {
            if (value == null)
                return null;

            Def verseDef =
                value as Def;

            if (verseDef != null)
                return verseDef.defName;

            object direct =
                FieldOrProperty(
                    value,
                    "defName");

            if (direct != null)
                return direct.ToString();

            object def =
                FieldOrProperty(
                    value,
                    "def");

            verseDef = def as Def;

            if (verseDef != null)
                return verseDef.defName;

            if (def != null)
            {
                direct =
                    FieldOrProperty(
                        def,
                        "defName");

                if (direct != null)
                    return direct.ToString();
            }

            return null;
        }

        private static string InteractionName(
            object props)
        {
            if (props == null)
                return "unknown";

            object dictionaryKey =
                FieldOrProperty(
                    props,
                    "dictionaryKey");

            string name =
                DefNameFromObject(
                    dictionaryKey);

            if (!string.IsNullOrEmpty(name))
                return name;

            object interaction =
                FieldOrProperty(
                    props,
                    "interaction");

            name =
                DefNameFromObject(
                    interaction);

            if (!string.IsNullOrEmpty(name))
                return name;

            return interaction == null
                ? "unknown"
                : interaction.ToString();
        }

        private static void ProcessSexPostfix(
            object __0)
        {
            object props = __0;

            if (props == null)
                return;

            Pawn pawn =
                FieldOrProperty(
                    props,
                    "pawn") as Pawn;

            Pawn partner =
                FieldOrProperty(
                    props,
                    "partner") as Pawn;

            if (pawn == null ||
                partner == null ||
                pawn == partner)
            {
                return;
            }

            Pawn doll = null;
            Pawn other = null;
            bool dollIsPawn = false;

            if (RDFWrappedUtility.IsPressedDoll(pawn))
            {
                doll = pawn;
                other = partner;
                dollIsPawn = true;
            }
            else if (RDFWrappedUtility.IsPressedDoll(partner))
            {
                doll = partner;
                other = pawn;
                dollIsPawn = false;
            }
            else
            {
                return;
            }

            bool isReceiver =
                BoolValue(
                    props,
                    "isReceiver");

            bool isReverse =
                BoolValue(
                    props,
                    "isRevese") ||
                BoolValue(
                    props,
                    "isReverse");

            bool pawnSubmissive =
                (isReceiver && !isReverse) ||
                (!isReceiver && isReverse);

            bool dollSubmissive =
                dollIsPawn
                    ? pawnSubmissive
                    : !pawnSubmissive;

            bool isRape =
                BoolValue(
                    props,
                    "isRape");

            int orgasms =
                RDFPressedRJWOrgasmTracker.Consume(
                    doll,
                    dollIsPawn
                        ? IntValue(props, "orgasms")
                        : 0);

            Pawn owner =
                RDFWrappedUtility.PressedDollOwner(
                    doll);

            bool ownerPair =
                owner != null &&
                other == owner;

            string sexType =
                SexTypeString(props);

            string interactionName =
                InteractionName(props);

            // Core owner/other/consent memory from v0.2c0.
            RDFPressedThoughtUtility.GainSexEventMemories(
                doll,
                other,
                ownerPair,
                dollSubmissive,
                isRape,
                sexType,
                orgasms);

            // v0.3c1a precision layer: original anatomy, inferred active Rubber
            // part, first-use, size ratio, pain, orgasm, optional quirks /
            // ideology, and adaptation.
            RDFPressedPrecisionResolver.ResolveAndApply(
                doll,
                other,
                ownerPair,
                dollSubmissive,
                isRape,
                sexType,
                interactionName,
                orgasms);
        }
    }

}

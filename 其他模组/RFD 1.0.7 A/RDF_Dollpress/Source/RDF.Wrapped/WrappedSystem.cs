using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RDF.Wrapped
{
    [StaticConstructorOnStartup]
    public static class RDFWrappedBootstrap
    {
        static RDFWrappedBootstrap()
        {
            new Harmony("rdf.rubberdollfactory.dollpress.v03c1aa").PatchAll();
            Log.Message("[RDF Dollpress] v0.3c1b loaded: Pressed Doll safety + rescue/bed compatibility active.");

            Log.Message(
                "[RDF Dollpress] Pressed Doll work whitelist active: " +
                RDFPressedWorkWhitelist.AllowedSummary +
                ".");

            Log.Message(
                "[RDF Dollpress] v0.3c1b Pressed Thought/Memory core active.");
            Log.Message(
                "[RDF Dollpress] v0.3c1b precision anatomy/sex resolver data layer active.");
            Log.Message(
                "[RDF Dollpress] TPS pass 3 per-tick Wrapped/Pressed status cache active.");

            Log.Message(
                "[RDF Dollpress] v0.3c1b RDF-restyled Growth-Vat + foreground latex visual core active.");
        }
    }

    [DefOf]
    public static class RDFWrappedDefOf
    {
        public static ThingDef RDF_WrappingSpot;
        public static ThingDef RDF_DollPress;
        public static HediffDef RDF_LatexWrapped;
        public static HediffDef RDF_PressedDoll;
        public static JobDef RDF_WrapPawn;
        public static JobDef RDF_WaitForWrapping;
        public static JobDef RDF_UnwrapPawn;
        public static JobDef RDF_WaitForUnwrapping;
        public static JobDef RDF_RequestPermission;
        public static JobDef RDF_OperateDollPress;
        public static JobDef RDF_WaitForDollPress;
        public static InteractionDef RDF_RequestFoodPermission;
        public static InteractionDef RDF_RequestSleepPermission;
        public static InteractionDef RDF_RequestReliefPermission;
        public static InteractionDef RDF_AllowFoodPermission;
        public static InteractionDef RDF_AllowSleepPermission;
        public static InteractionDef RDF_AllowReliefPermission;
        public static InteractionDef RDF_DenyFoodPermission;
        public static InteractionDef RDF_DenySleepPermission;
        public static InteractionDef RDF_DenyReliefPermission;
        public static InteractionDef RDF_RequestRecreationPermission;
        public static InteractionDef RDF_RequestSexPermission;
        public static InteractionDef RDF_AllowRecreationPermission;
        public static InteractionDef RDF_AllowSexPermission;
        public static InteractionDef RDF_DenyRecreationPermission;
        public static InteractionDef RDF_DenySexPermission;
        public static ThoughtDef RDF_WrappedPregnancy_Start;
        public static ThoughtDef RDF_WrappedPregnancy_Growing;
        public static ThoughtDef RDF_WrappedPregnancy_Large;
        public static ThoughtDef RDF_WrappedInflation_Start;
        public static ThoughtDef RDF_WrappedInflation_Growing;
        public static ThoughtDef RDF_WrappedInflation_Large;
        public static ThoughtDef RDF_WrappedUnwrapped;
        public static ThoughtDef RDF_WrappedUnwrappedForced;

        // Pressed Doll core situational thoughts.
        public static ThoughtDef RDF_PressedPhysical;
        public static ThoughtDef RDF_PressedMental;
        public static ThoughtDef RDF_OwnerHasPressedDoll;

        // Pressing / ownership memories.
        public static ThoughtDef RDF_PressedConversionForced;
        public static ThoughtDef RDF_PressedConversionNegative;
        public static ThoughtDef RDF_PressedConversionNeutral;
        public static ThoughtDef RDF_PressedConversionPositive;
        public static ThoughtDef RDF_PressedClaimedNegative;
        public static ThoughtDef RDF_PressedClaimedNeutral;
        public static ThoughtDef RDF_PressedClaimedPositive;
        public static ThoughtDef RDF_OwnerClaimedDollLenient;
        public static ThoughtDef RDF_OwnerClaimedDollStructured;
        public static ThoughtDef RDF_OwnerClaimedDollControlling;
        public static ThoughtDef RDF_OwnerClaimedDollStrict;

        // Permission memories from the Doll perspective.
        public static ThoughtDef RDF_PressedAllowedFood;
        public static ThoughtDef RDF_PressedAllowedSleep;
        public static ThoughtDef RDF_PressedAllowedRelief;
        public static ThoughtDef RDF_PressedAllowedRecreation;
        public static ThoughtDef RDF_PressedAllowedSex;
        public static ThoughtDef RDF_PressedDeniedFood;
        public static ThoughtDef RDF_PressedDeniedSleep;
        public static ThoughtDef RDF_PressedDeniedRelief;
        public static ThoughtDef RDF_PressedDeniedRecreation;
        public static ThoughtDef RDF_PressedDeniedSex;

        // Permission memories from the Owner perspective.
        public static ThoughtDef RDF_OwnerAllowedDollRequest;
        public static ThoughtDef RDF_OwnerDeniedDollRequestKind;
        public static ThoughtDef RDF_OwnerDeniedDollRequestNeutral;
        public static ThoughtDef RDF_OwnerDeniedDollRequestControlling;

        // RJW event memories.
        public static ThoughtDef RDF_PressedUsedByOwnerNegative;
        public static ThoughtDef RDF_PressedUsedByOwnerNeutral;
        public static ThoughtDef RDF_PressedUsedByOwnerPositive;
        public static ThoughtDef RDF_PressedServicedOwnerNegative;
        public static ThoughtDef RDF_PressedServicedOwnerNeutral;
        public static ThoughtDef RDF_PressedServicedOwnerPositive;
        public static ThoughtDef RDF_PressedUsedByOtherNegative;
        public static ThoughtDef RDF_PressedUsedByOtherNeutral;
        public static ThoughtDef RDF_PressedUsedByOtherPositive;
        public static ThoughtDef RDF_PressedServicedOtherNegative;
        public static ThoughtDef RDF_PressedServicedOtherNeutral;
        public static ThoughtDef RDF_PressedServicedOtherPositive;
        public static ThoughtDef RDF_PressedUnwantedSex;
        public static ThoughtDef RDF_OwnerUsedPressedDoll;
        public static ThoughtDef RDF_OwnerServicedByPressedDoll;

        static RDFWrappedDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(RDFWrappedDefOf));
        }
    }

    internal static class RDFWrappedUtility
    {
        internal const int WrapTicks = 900;
        internal const int UnwrapTicks = 450;
        internal static readonly Color DefaultWrappedColor = new Color(0.95f, 0.20f, 0.60f, 1f);

        private sealed class RDFWrappedStatusCache
        {
            public int tick = int.MinValue;
            public int hediffCount = -1;
            public bool wrapped;
            public Hediff_RDFPressedDoll pressed;
        }

        private static readonly ConditionalWeakTable<Pawn, RDFWrappedStatusCache> StatusCache =
            new ConditionalWeakTable<Pawn, RDFWrappedStatusCache>();

        private static RDFWrappedStatusCache StatusFor(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null ||
                pawn.health.hediffSet.hediffs == null) return null;

            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            int now = Find.TickManager == null ? int.MinValue : Find.TickManager.TicksGame;
            RDFWrappedStatusCache cache = StatusCache.GetValue(pawn, delegate(Pawn ignored) { return new RDFWrappedStatusCache(); });

            // WorkTagIsDisabled, WorkTypeIsDisabled, apparel scoring and render hooks can ask
            // the same pawn's status many times in one game tick. Scan the HediffSet once per
            // tick (or immediately when the Hediff count changes) and answer all hot callers
            // from this cache. With no TickManager (generation/loading), always read live data.
            if (now == int.MinValue || cache.tick != now || cache.hediffCount != hediffs.Count)
            {
                cache.tick = now;
                cache.hediffCount = hediffs.Count;
                cache.wrapped = false;
                cache.pressed = null;

                HediffDef wrappedDef = RDFWrappedDefOf.RDF_LatexWrapped;
                HediffDef pressedDef = RDFWrappedDefOf.RDF_PressedDoll;
                for (int i = 0; i < hediffs.Count; i++)
                {
                    Hediff h = hediffs[i];
                    if (h == null) continue;
                    if (wrappedDef != null && h.def == wrappedDef) cache.wrapped = true;
                    if (pressedDef != null && h.def == pressedDef) cache.pressed = h as Hediff_RDFPressedDoll;
                    if (cache.wrapped && cache.pressed != null) break;
                }
            }

            return cache;
        }

        internal static bool IsWrapped(Pawn pawn)
        {
            RDFWrappedStatusCache cache = StatusFor(pawn);
            return cache != null && cache.wrapped;
        }

        internal static bool IsPressedDoll(Pawn pawn)
        {
            RDFWrappedStatusCache cache = StatusFor(pawn);
            return cache != null && cache.pressed != null;
        }

        internal static Hediff_RDFPressedDoll GetPressedDollHediff(Pawn pawn)
        {
            RDFWrappedStatusCache cache = StatusFor(pawn);
            return cache == null ? null : cache.pressed;
        }

        internal static HediffComp_RDFPressedDollData GetPressedDollData(Pawn pawn)
        {
            Hediff_RDFPressedDoll hediff = GetPressedDollHediff(pawn);
            if (hediff == null) return null;
            return hediff.TryGetComp<HediffComp_RDFPressedDollData>();
        }

        internal static Pawn PressedDollOwner(Pawn doll)
        {
            HediffComp_RDFPressedDollData data = GetPressedDollData(doll);
            return data == null ? null : data.OwnerPawn;
        }

        internal static bool IsPressedDollClaimed(Pawn doll)
        {
            HediffComp_RDFPressedDollData data = GetPressedDollData(doll);
            return data != null && data.IsClaimed;
        }

        internal static IEnumerable<Pawn> OwnedPressedDollsOnMap(Pawn owner)
        {
            if (owner == null || owner.Map == null)
                yield break;

            IReadOnlyList<Pawn> pawns = owner.Map.mapPawns.AllPawnsSpawned;
            if (pawns == null)
                yield break;

            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn doll = pawns[i];
                if (!IsPressedDoll(doll))
                    continue;

                HediffComp_RDFPressedDollData data =
                    GetPressedDollData(doll);
                if (data != null && data.OwnerPawn == owner)
                    yield return doll;
            }
        }

        internal static void OpenPressedDollSettings(Pawn owner, Pawn doll)
        {
            if (owner == null || doll == null)
                return;

            Find.WindowStack.Add(
                new Dialog_RDFPressedDollControl(owner, doll));
        }

        internal static bool CanOwnPressedDoll(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.Downed || !pawn.Spawned)
                return false;
            if (pawn.RaceProps == null || !pawn.RaceProps.Humanlike)
                return false;
            if ((pawn.DevelopmentalStage & DevelopmentalStage.Adult) == 0)
                return false;
            if (pawn.Faction != Faction.OfPlayer || pawn.IsPrisoner)
                return false;
            if (IsWrapped(pawn) || IsPressedDoll(pawn))
                return false;
            return true;
        }

        internal static bool ClaimPressedDoll(Pawn owner, Pawn doll, bool showMessage)
        {
            if (!CanOwnPressedDoll(owner) || !IsPressedDoll(doll))
                return false;

            HediffComp_RDFPressedDollData data = GetPressedDollData(doll);
            if (data == null || data.IsClaimed)
                return false;

            data.SetOwner(owner);

            if (showMessage)
            {
                Messages.Message(
                    owner.LabelShortCap + " now owns " +
                    doll.LabelShortCap + "'s RDF doll shell.",
                    doll,
                    MessageTypeDefOf.NeutralEvent,
                    false);
            }

            return true;
        }

        internal static bool TransferPressedDollOwnership(
            Pawn currentOwner,
            Pawn newOwner,
            Pawn doll,
            bool showMessage)
        {
            if (!CanOwnPressedDoll(currentOwner) ||
                !CanOwnPressedDoll(newOwner) ||
                newOwner == currentOwner ||
                !IsPressedDoll(doll))
            {
                return false;
            }

            HediffComp_RDFPressedDollData data =
                GetPressedDollData(doll);

            if (data == null ||
                data.OwnerPawn != currentOwner)
            {
                return false;
            }

            data.SetOwner(newOwner);

            if (showMessage)
            {
                Messages.Message(
                    currentOwner.LabelShortCap +
                    " transferred ownership of " +
                    doll.LabelShortCap +
                    " to " +
                    newOwner.LabelShortCap +
                    ".",
                    doll,
                    MessageTypeDefOf.NeutralEvent,
                    false);
            }

            Log.Message(
                "[RDF Dollpress] Ownership transfer: doll=" +
                doll.LabelShort +
                ", oldOwner=" +
                currentOwner.LabelShort +
                ", newOwner=" +
                newOwner.LabelShort +
                ".");

            return true;
        }


        internal static bool CanPressTarget(Pawn pawn)
        {
            return pawn != null &&
                pawn.Spawned &&
                CanPressContainedTarget(pawn);
        }

        internal static bool ApplyPressedDoll(Pawn pawn, bool showMessage)
        {
            if (!CanPressTarget(pawn)) return false;

            DropNormalGear(pawn);

            Hediff hediff = HediffMaker.MakeHediff(
                RDFWrappedDefOf.RDF_PressedDoll,
                pawn);
            pawn.health.AddHediff(hediff);

            // Stop whatever normal work the pawn was doing. Need-driven AI will
            // immediately remain available because Pressed v0.2a is unclaimed.
            if (pawn.jobs != null && pawn.CurJob != null)
            {
                try
                {
                    pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
                }
                catch { }
            }

            MarkGraphicsDirty(pawn);

            if (showMessage)
            {
                Messages.Message(
                    pawn.LabelShortCap +
                    " has been permanently pressed into an RDF doll shell.",
                    pawn,
                    MessageTypeDefOf.NeutralEvent,
                    false);
            }

            return true;
        }

        internal static bool CanWrapTarget(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.Downed || !pawn.Spawned) return false;
            if (pawn.RaceProps == null || !pawn.RaceProps.Humanlike) return false;
            if (IsWrapped(pawn) || IsPressedDoll(pawn)) return false;

            bool playerColonist = pawn.Faction == Faction.OfPlayer && !pawn.IsPrisoner;
            bool colonyPrisoner = pawn.IsPrisonerOfColony;
            return playerColonist || colonyPrisoner;
        }

        internal static bool CanActAsWrapper(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.Downed || !pawn.Spawned) return false;
            if (pawn.Faction != Faction.OfPlayer || pawn.IsPrisoner) return false;
            if (pawn.RaceProps == null || !pawn.RaceProps.Humanlike) return false;
            if (IsWrapped(pawn) || IsPressedDoll(pawn)) return false;
            if (pawn.health == null || pawn.health.capacities == null) return false;
            return pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation);
        }

        internal static void MarkGraphicsDirty(Pawn pawn)
        {
            if (pawn != null && pawn.Drawer != null && pawn.Drawer.renderer != null)
                pawn.Drawer.renderer.SetAllGraphicsDirty();
        }

        internal static int DropWornApparelOnly(
            Pawn pawn)
        {
            if (pawn == null ||
                !pawn.Spawned ||
                pawn.apparel == null ||
                pawn.apparel.WornApparel == null)
            {
                return 0;
            }

            int droppedCount = 0;

            List<Apparel> worn =
                new List<Apparel>(
                    pawn.apparel.WornApparel);

            for (int i = worn.Count - 1;
                i >= 0;
                i--)
            {
                Apparel apparel =
                    worn[i];

                if (apparel == null)
                    continue;

                Apparel dropped;
                bool droppedNormally = false;

                try
                {
                    droppedNormally =
                        pawn.apparel.TryDrop(
                            apparel,
                            out dropped,
                            pawn.PositionHeld,
                            false);
                }
                catch (Exception ex)
                {
                    Log.Warning(
                        "[RDF Dollpress] Pre-vat apparel TryDrop failed for " +
                        apparel +
                        "; using force-remove fallback: " +
                        ex.Message);
                }

                if (droppedNormally)
                {
                    droppedCount++;
                    continue;
                }

                if (pawn.apparel.WornApparel.Contains(
                    apparel))
                {
                    try
                    {
                        IntVec3 dropCell =
                            pawn.PositionHeld;

                        Map map =
                            pawn.MapHeld;

                        pawn.apparel.Remove(
                            apparel);

                        if (!apparel.Spawned &&
                            !apparel.Destroyed &&
                            map != null)
                        {
                            GenPlace.TryPlaceThing(
                                apparel,
                                dropCell,
                                map,
                                ThingPlaceMode.Near);
                        }

                        droppedCount++;
                    }
                    catch (Exception ex)
                    {
                        Log.Error(
                            "[RDF Dollpress] Could not strip/drop apparel " +
                            apparel +
                            " before Doll Press entry: " +
                            ex);
                    }
                }
            }

            if (droppedCount > 0)
            {
                MarkGraphicsDirty(
                    pawn);

                Log.Message(
                    "[RDF Dollpress] Pre-vat strip: dropped " +
                    droppedCount +
                    " apparel item(s) around " +
                    pawn.LabelShort +
                    " before chamber entry.");
            }

            return droppedCount;
        }


        internal static void DropNormalGear(Pawn pawn)
        {
            if (pawn == null || !pawn.Spawned) return;

            if (pawn.apparel != null && pawn.apparel.WornApparel != null)
            {
                List<Apparel> worn = new List<Apparel>(pawn.apparel.WornApparel);
                for (int i = worn.Count - 1; i >= 0; i--)
                {
                    Apparel apparel = worn[i];
                    if (apparel == null) continue;

                    Apparel dropped;
                    bool droppedNormally = false;
                    try
                    {
                        droppedNormally = pawn.apparel.TryDrop(apparel, out dropped, pawn.PositionHeld, false);
                    }
                    catch (Exception ex)
                    {
                        Log.Warning("[RDF Wrapped] TryDrop apparel failed, using force-remove fallback: " + ex.Message);
                    }

                    if (!droppedNormally && pawn.apparel.WornApparel.Contains(apparel))
                    {
                        try
                        {
                            pawn.apparel.Remove(apparel);
                            if (!apparel.Spawned && !apparel.Destroyed)
                                GenPlace.TryPlaceThing(apparel, pawn.PositionHeld, pawn.MapHeld, ThingPlaceMode.Near);
                        }
                        catch (Exception ex)
                        {
                            Log.Error("[RDF Wrapped] Could not remove apparel " + apparel + ": " + ex);
                        }
                    }
                }
            }

            if (pawn.equipment != null && pawn.equipment.AllEquipmentListForReading != null)
            {
                List<ThingWithComps> equipment = new List<ThingWithComps>(pawn.equipment.AllEquipmentListForReading);
                for (int i = equipment.Count - 1; i >= 0; i--)
                {
                    ThingWithComps eq = equipment[i];
                    if (eq == null) continue;

                    ThingWithComps droppedEq;
                    bool droppedNormally = false;
                    try
                    {
                        droppedNormally = pawn.equipment.TryDropEquipment(eq, out droppedEq, pawn.PositionHeld, false);
                    }
                    catch (Exception ex)
                    {
                        Log.Warning("[RDF Wrapped] TryDropEquipment failed for " + eq + ": " + ex.Message);
                    }

                    if (!droppedNormally && pawn.equipment.AllEquipmentListForReading.Contains(eq))
                    {
                        try
                        {
                            pawn.equipment.Remove(eq);
                            if (!eq.Spawned && !eq.Destroyed)
                                GenPlace.TryPlaceThing(eq, pawn.PositionHeld, pawn.MapHeld, ThingPlaceMode.Near);
                        }
                        catch (Exception ex)
                        {
                            Log.Error("[RDF Wrapped] Could not remove equipment " + eq + ": " + ex);
                        }
                    }
                }
            }
        }

        internal static bool ApplyWrapped(Pawn pawn, bool showMessage)
        {
            if (!CanWrapTarget(pawn)) return false;

            DropNormalGear(pawn);

            Hediff hediff = HediffMaker.MakeHediff(RDFWrappedDefOf.RDF_LatexWrapped, pawn);
            pawn.health.AddHediff(hediff);
            MarkGraphicsDirty(pawn);

            if (showMessage)
                Messages.Message(pawn.LabelShortCap + " is now latex wrapped.", pawn, MessageTypeDefOf.NeutralEvent, false);
            return true;
        }

        internal static bool RemoveWrapped(Pawn pawn, bool showMessage)
        {
            if (!IsWrapped(pawn)) return false;
            Hediff hediff = pawn.health.hediffSet.GetFirstHediffOfDef(RDFWrappedDefOf.RDF_LatexWrapped);
            if (hediff == null) return false;

            pawn.health.RemoveHediff(hediff);
            MarkGraphicsDirty(pawn);

            if (showMessage)
                Messages.Message(pawn.LabelShortCap + " has been unwrapped.", pawn, MessageTypeDefOf.NeutralEvent, false);
            return true;
        }

        internal static Thing WrappingSpotAt(IntVec3 cell, Map map)
        {
            if (map == null || !cell.InBounds(map)) return null;
            List<Thing> things = cell.GetThingList(map);
            for (int i = 0; i < things.Count; i++)
            {
                Thing thing = things[i];
                if (thing != null && thing.def == RDFWrappedDefOf.RDF_WrappingSpot)
                    return thing;
            }
            return null;
        }

        internal static List<Pawn> WrappablePawnsFor(Pawn wrapper, Thing spot)
        {
            List<Pawn> result = new List<Pawn>();
            if (wrapper == null || spot == null || wrapper.Map == null) return result;

            var pawns = wrapper.Map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn target = pawns[i];
                if (target == wrapper || !CanWrapTarget(target)) continue;
                if (!wrapper.CanReach(target, PathEndMode.Touch, Danger.Deadly)) continue;
                if (!wrapper.CanReach(spot, PathEndMode.Touch, Danger.Deadly)) continue;
                if (!target.CanReach(spot.Position, PathEndMode.OnCell, Danger.Deadly)) continue;
                result.Add(target);
            }
            return result;
        }

        internal static void StartWrapJobs(Pawn wrapper, Pawn target, Thing spot)
        {
            if (!CanActAsWrapper(wrapper) || !CanWrapTarget(target) || spot == null) return;

            Job targetWait = JobMaker.MakeJob(RDFWrappedDefOf.RDF_WaitForWrapping, spot.Position, wrapper);
            target.jobs.TryTakeOrderedJob(targetWait, JobTag.Misc);

            Job wrap = JobMaker.MakeJob(RDFWrappedDefOf.RDF_WrapPawn, target, spot);
            wrapper.jobs.TryTakeOrderedJob(wrap, JobTag.Misc);
        }

        internal static void StartUnwrapJobs(Pawn wrapper, Pawn target)
        {
            if (!CanActAsWrapper(wrapper) || target == null || target == wrapper || !IsWrapped(target)) return;

            Job targetWait = JobMaker.MakeJob(RDFWrappedDefOf.RDF_WaitForUnwrapping, target.Position, wrapper);
            target.jobs.TryTakeOrderedJob(targetWait, JobTag.Misc);

            Job unwrap = JobMaker.MakeJob(RDFWrappedDefOf.RDF_UnwrapPawn, target);
            wrapper.jobs.TryTakeOrderedJob(unwrap, JobTag.Misc);
        }

        internal static bool CanPressContainedTarget(
            Pawn pawn)
        {
            if (pawn == null ||
                pawn.Dead ||
                pawn.Downed)
            {
                return false;
            }

            if (pawn.RaceProps == null ||
                !pawn.RaceProps.Humanlike)
            {
                return false;
            }

            if ((pawn.DevelopmentalStage &
                DevelopmentalStage.Adult) == 0)
            {
                return false;
            }

            if (IsWrapped(pawn) ||
                IsPressedDoll(pawn))
            {
                return false;
            }

            bool playerColonist =
                pawn.Faction == Faction.OfPlayer &&
                !pawn.IsPrisoner;

            bool colonyPrisoner =
                pawn.IsPrisonerOfColony;

            return playerColonist ||
                colonyPrisoner;
        }

        internal static bool CanOperateDollPress(
            Pawn pawn)
        {
            return CanActAsWrapper(pawn);
        }

        internal static List<Pawn> PressablePawnsFor(
            Pawn operatorPawn,
            Building_RDFDollPress press)
        {
            List<Pawn> result =
                new List<Pawn>();

            if (operatorPawn == null ||
                press == null ||
                operatorPawn.Map == null ||
                press.Map != operatorPawn.Map)
            {
                return result;
            }

            var pawns =
                operatorPawn.Map.mapPawns.AllPawnsSpawned;

            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn target = pawns[i];

                if (target == operatorPawn ||
                    !CanPressTarget(target))
                {
                    continue;
                }

                if (!operatorPawn.CanReach(
                    press,
                    PathEndMode.Touch,
                    Danger.Deadly))
                {
                    continue;
                }

                if (!operatorPawn.CanReach(
                    target,
                    PathEndMode.Touch,
                    Danger.Deadly))
                {
                    continue;
                }

                if (!target.CanReach(
                    press.InteractionCell,
                    PathEndMode.OnCell,
                    Danger.Deadly))
                {
                    continue;
                }

                result.Add(target);
            }

            return result;
        }

        internal static void StartDollPressJobs(
            Pawn operatorPawn,
            Pawn target,
            Building_RDFDollPress press)
        {
            if (!CanOperateDollPress(operatorPawn) ||
                !CanPressTarget(target) ||
                press == null ||
                !press.CanStartNewCycle)
            {
                return;
            }

            Job targetWait =
                JobMaker.MakeJob(
                    RDFWrappedDefOf.RDF_WaitForDollPress,
                    press.InteractionCell,
                    operatorPawn);

            targetWait.playerForced = true;

            target.jobs.TryTakeOrderedJob(
                targetWait,
                JobTag.Misc);

            Job operate =
                JobMaker.MakeJob(
                    RDFWrappedDefOf.RDF_OperateDollPress,
                    target,
                    press);

            operate.playerForced = true;

            operatorPawn.jobs.TryTakeOrderedJob(
                operate,
                JobTag.Misc);
        }


        internal static string BodyTypeTextureKey(Pawn pawn)
        {
            if (pawn != null && pawn.story != null && pawn.story.bodyType != null)
            {
                string defName = pawn.story.bodyType.defName;
                if (defName == "Female" || defName == "Male" || defName == "Thin" || defName == "Fat" || defName == "Hulk")
                    return defName;
            }

            if (pawn != null && pawn.gender == Gender.Male) return "Male";
            return "Female";
        }
    }


    // =====================================================================
    // RDF Wrapped v0.1n - THOUGHT PASS
    //
    // Scope intentionally limited to Wrapped thoughts only.
    // No Recreation, no Pressed Doll, no renderer/job/apparel behavior changes.
    //
    // Design:
    // - Physical and mental thoughts are separate.
    // - Pregnancy / belly inflation thoughts are event memories and only fire
    //   when the matching visible-body state is already active at Wrap time or
    //   later becomes active / advances while the pawn remains Wrapped.
    // - Prisoner-at-wrap context is stored so the mental thought does not change
    //   merely because prisoner status changes later.
    // =====================================================================

    public class HediffCompProperties_RDFWrappedThoughtMonitor : HediffCompProperties
    {
        public HediffCompProperties_RDFWrappedThoughtMonitor()
        {
            compClass = typeof(HediffComp_RDFWrappedThoughtMonitor);
        }
    }

    public class HediffComp_RDFWrappedThoughtMonitor : HediffComp
    {
        private bool initialized;
        private bool wasPrisonerAtWrap;
        private int lastPregnancyStage;
        private int lastInflationStage;

        public bool WasPrisonerAtWrap
        {
            get { return initialized ? wasPrisonerAtWrap : (Pawn != null && Pawn.IsPrisoner); }
        }

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_Values.Look(ref initialized, "rdfWrappedThoughtInitialized", false);
            Scribe_Values.Look(ref wasPrisonerAtWrap, "rdfWrappedWasPrisonerAtWrap", false);
            Scribe_Values.Look(ref lastPregnancyStage, "rdfWrappedLastPregnancyStage", 0);
            Scribe_Values.Look(ref lastInflationStage, "rdfWrappedLastInflationStage", 0);
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);

            Pawn pawn = Pawn;
            if (pawn == null || pawn.Dead || pawn.health == null) return;

            // 4 checks per in-game hour is enough for visual-state memories and
            // avoids scanning Hediffs every tick.
            if ((Find.TickManager.TicksGame + pawn.thingIDNumber) % 625 != 0)
                return;

            int pregnancy = RDFWrappedThoughtUtility.PregnancyVisualStage(pawn);
            int inflation = RDFWrappedThoughtUtility.InflationVisualStage(pawn);

            if (!initialized)
            {
                initialized = true;
                wasPrisonerAtWrap = pawn.IsPrisoner;
                lastPregnancyStage = pregnancy;
                lastInflationStage = inflation;

                // If the visible belly state already exists when wrapping
                // finishes, give exactly the matching current memory once.
                if (pregnancy > 0)
                    RDFWrappedThoughtUtility.GainPregnancyMemory(pawn, pregnancy);
                if (inflation > 0)
                    RDFWrappedThoughtUtility.GainInflationMemory(pawn, inflation);
                return;
            }

            if (pregnancy > lastPregnancyStage)
                RDFWrappedThoughtUtility.GainPregnancyMemory(pawn, pregnancy);

            if (inflation > lastInflationStage)
                RDFWrappedThoughtUtility.GainInflationMemory(pawn, inflation);

            // Decreases are remembered too, so a later new rise can trigger
            // again instead of being permanently suppressed.
            lastPregnancyStage = pregnancy;
            lastInflationStage = inflation;
        }
    }

    internal static class RDFWrappedThoughtUtility
    {
        private static bool HasToken(string text, string token)
        {
            return !string.IsNullOrEmpty(text) &&
                text.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static float NormalizedSeverity(Hediff h)
        {
            if (h == null) return 0f;
            float max = 1f;
            if (h.def != null && h.def.maxSeverity > 0.001f)
                max = h.def.maxSeverity;
            return Mathf.Clamp01(h.Severity / max);
        }

        private static int VisualStageFromRatio(float value)
        {
            if (value <= 0.001f) return 0;
            if (value < 0.34f) return 1;
            if (value < 0.67f) return 2;
            return 3;
        }

        internal static int PregnancyVisualStage(Pawn pawn)
        {
            if (pawn == null || pawn.health == null ||
                pawn.health.hediffSet == null ||
                pawn.health.hediffSet.hediffs == null)
                return 0;

            float best = 0f;
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                if (h == null || h.def == null) continue;

                string defName = h.def.defName ?? string.Empty;
                string typeName = h.GetType().Name ?? string.Empty;
                string label = h.def.label ?? string.Empty;

                bool pregnancy =
                    defName == "PregnantHuman" ||
                    HasToken(defName, "pregnan") ||
                    HasToken(typeName, "pregnan") ||
                    HasToken(label, "pregnan");

                if (!pregnancy) continue;

                float value = NormalizedSeverity(h);
                if (value > best) best = value;
            }

            return VisualStageFromRatio(best);
        }

        internal static int InflationVisualStage(Pawn pawn)
        {
            if (pawn == null || pawn.health == null ||
                pawn.health.hediffSet == null ||
                pawn.health.hediffSet.hediffs == null)
                return 0;

            float best = 0f;
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                if (h == null || h.def == null) continue;

                string defName = h.def.defName ?? string.Empty;
                string typeName = h.GetType().Name ?? string.Empty;
                string label = h.def.label ?? string.Empty;

                // RDF Clothes inflatable-device state Hediffs are NOT belly
                // inflation overlays and must never trigger these memories.
                if (defName.StartsWith("RDF_InflatableState_") ||
                    defName.StartsWith("RDF_InflatableAdaptation_"))
                    continue;

                bool inflation =
                    defName == "Cumpilation_Cumflation" ||
                    defName == "RDF_SlimeInflated" ||
                    HasToken(defName, "cumflation") ||
                    HasToken(typeName, "cumflation") ||
                    HasToken(defName, "inflated") ||
                    HasToken(typeName, "inflated") ||
                    HasToken(defName, "inflation") ||
                    HasToken(typeName, "inflation") ||
                    HasToken(label, "cumflation");

                if (!inflation) continue;

                float value = NormalizedSeverity(h);
                if (value > best) best = value;
            }

            return VisualStageFromRatio(best);
        }

        private static void Gain(Pawn pawn, ThoughtDef def)
        {
            if (pawn == null || pawn.Dead || def == null ||
                pawn.RaceProps == null || !pawn.RaceProps.Humanlike ||
                pawn.needs == null || pawn.needs.mood == null ||
                pawn.needs.mood.thoughts == null ||
                pawn.needs.mood.thoughts.memories == null)
                return;

            try
            {
                pawn.needs.mood.thoughts.memories.TryGainMemory(def);
            }
            catch (Exception ex)
            {
                Log.Warning(
                    "[RDF Wrapped] Could not give Wrapped memory " +
                    def.defName + ": " + ex.Message);
            }
        }

        internal static void GainPregnancyMemory(Pawn pawn, int stage)
        {
            ThoughtDef def =
                stage >= 3 ? RDFWrappedDefOf.RDF_WrappedPregnancy_Large :
                stage == 2 ? RDFWrappedDefOf.RDF_WrappedPregnancy_Growing :
                RDFWrappedDefOf.RDF_WrappedPregnancy_Start;
            Gain(pawn, def);
        }

        internal static void GainInflationMemory(Pawn pawn, int stage)
        {
            ThoughtDef def =
                stage >= 3 ? RDFWrappedDefOf.RDF_WrappedInflation_Large :
                stage == 2 ? RDFWrappedDefOf.RDF_WrappedInflation_Growing :
                RDFWrappedDefOf.RDF_WrappedInflation_Start;
            Gain(pawn, def);
        }

        internal static bool WasPrisonerAtWrap(Hediff hediff)
        {
            if (hediff == null) return false;

            HediffWithComps withComps = hediff as HediffWithComps;
            HediffComp_RDFWrappedThoughtMonitor comp =
                withComps == null
                    ? null
                    : withComps.TryGetComp<HediffComp_RDFWrappedThoughtMonitor>();

            if (comp != null) return comp.WasPrisonerAtWrap;
            return hediff.pawn != null && hediff.pawn.IsPrisoner;
        }

        internal static bool WasPrisonerAtWrap(Pawn pawn)
        {
            if (pawn == null || pawn.health == null ||
                pawn.health.hediffSet == null ||
                RDFWrappedDefOf.RDF_LatexWrapped == null)
                return false;

            Hediff h =
                pawn.health.hediffSet.GetFirstHediffOfDef(
                    RDFWrappedDefOf.RDF_LatexWrapped);
            return WasPrisonerAtWrap(h);
        }

        internal static void GainUnwrappedMemory(Pawn pawn, bool forced)
        {
            Gain(
                pawn,
                forced
                    ? RDFWrappedDefOf.RDF_WrappedUnwrappedForced
                    : RDFWrappedDefOf.RDF_WrappedUnwrapped);
        }
    }

    public class ThoughtWorker_RDFWrappedPhysical : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            return RDFWrappedUtility.IsWrapped(p)
                ? ThoughtState.ActiveAtStage(0)
                : ThoughtState.Inactive;
        }
    }

    public class ThoughtWorker_RDFWrappedMental : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            if (!RDFWrappedUtility.IsWrapped(p))
                return ThoughtState.Inactive;

            return ThoughtState.ActiveAtStage(
                RDFWrappedThoughtUtility.WasPrisonerAtWrap(p) ? 1 : 0);
        }
    }

    public class Hediff_RDFLatexWrapped : HediffWithComps
    {
        public override void PostAdd(DamageInfo? dinfo)
        {
            base.PostAdd(dinfo);
            RDFWrappedUtility.DropNormalGear(pawn);
            RDFWrappedUtility.MarkGraphicsDirty(pawn);
        }

        public override void PostRemoved()
        {
            bool wasForced =
                RDFWrappedThoughtUtility.WasPrisonerAtWrap(this);
            RDFWrappedThoughtUtility.GainUnwrappedMemory(pawn, wasForced);
            RDFWrappedUtility.MarkGraphicsDirty(pawn);
            base.PostRemoved();
        }
    }


    // =====================================================================
    // RDF Wrapped v0.1f - CURRENT-GRAPHIC WRAP RENDERER
    //
    // No full-pawn replacement sprite is drawn.
    //
    // This follows the proven RDF Anomaly / RDF Furniture coating strategy:
    //   1) recolor the ACTUAL final Body + Head graphics,
    //   2) recolor the ACTUAL final Sized Apparel breast/genital/belly/
    //      inflation graphics after SA has selected size/bodytype/state,
    //   3) keep anatomy shape and positioning intact,
    //   4) add the Wrapped band pattern through CutoutComplex's mask channel,
    //   5) hide hair/beard/face features under the head wrapping.
    //
    // The underlying Hediffs/anatomy remain untouched and immediately return
    // after Unwrap.
    // =====================================================================

    [StaticConstructorOnStartup]
    internal static class RDFWrappedRenderUtility
    {
        internal static readonly Color LatexPink = new Color(0.95f, 0.18f, 0.55f, 1f);
        internal static readonly Color LatexBand = new Color(0.52f, 0.035f, 0.23f, 1f);

        private static readonly Dictionary<Graphic, Graphic> WrappedGraphicCache =
            new Dictionary<Graphic, Graphic>();

        private static Texture2D bandMask;
        private static Graphic transparentGraphic;
        private static Shader cutoutComplexShader;

        internal static Shader CutoutComplexShader
        {
            get
            {
                if (cutoutComplexShader == null)
                {
                    ShaderTypeDef def = DefDatabase<ShaderTypeDef>.GetNamedSilentFail("CutoutComplex");
                    if (def != null) cutoutComplexShader = def.Shader;
                }
                return cutoutComplexShader;
            }
        }

        internal static Texture2D BandMask
        {
            get
            {
                if (bandMask == null)
                {
                    bandMask = ContentFinder<Texture2D>.Get(
                        "RDF/Wrapped/Patterns/RDF_WrapBandMask", true);
                    if (bandMask != null)
                    {
                        bandMask.wrapMode = TextureWrapMode.Clamp;
                        bandMask.filterMode = FilterMode.Bilinear;
                    }
                }
                return bandMask;
            }
        }

        internal static Graphic TransparentGraphic
        {
            get
            {
                if (transparentGraphic == null)
                {
                    transparentGraphic = GraphicDatabase.Get<Graphic_Single>(
                        "RDF/Wrapped/Internal/Transparent",
                        ShaderDatabase.Cutout,
                        new Vector2(1f, 1f),
                        Color.white);
                }
                return transparentGraphic;
            }
        }

        private static void InstallBandMask(Graphic graphic)
        {
            if (graphic == null || BandMask == null) return;

            Rot4[] rotations = new Rot4[]
            {
                Rot4.South, Rot4.East, Rot4.North, Rot4.West
            };

            for (int i = 0; i < rotations.Length; i++)
            {
                Material mat = null;
                try { mat = graphic.MatAt(rotations[i]); }
                catch { mat = null; }

                if (mat == null) continue;

                try
                {
                    if (mat.HasProperty("_MaskTex"))
                    {
                        mat.SetTexture("_MaskTex", BandMask);
                        mat.SetTextureScale("_MaskTex", Vector2.one);
                        mat.SetTextureOffset("_MaskTex", Vector2.zero);
                    }
                }
                catch { }
            }
        }

        internal static Graphic WrapCurrentGraphic(Graphic source)
        {
            if (source == null) return null;

            Graphic cached;
            if (WrappedGraphicCache.TryGetValue(source, out cached))
                return cached;

            Graphic wrapped = null;
            try
            {
                Shader shader = CutoutComplexShader;
                if (shader != null)
                {
                    // GetColoredVersion preserves the source Graphic class/path/drawSize
                    // and therefore the exact currently selected pawn/anatomy silhouette.
                    wrapped = source.GetColoredVersion(shader, LatexPink, LatexBand);
                    InstallBandMask(wrapped);
                }
            }
            catch
            {
                wrapped = null;
            }

            // Fail-open: preserve exact shape even if a third-party Graphic cannot
            // use CutoutComplex. It is still latex-colored, never replaced by a
            // generic body sprite.
            if (wrapped == null)
            {
                try
                {
                    wrapped = source.GetColoredVersion(
                        source.Shader, LatexPink, LatexPink);
                }
                catch
                {
                    wrapped = source;
                }
            }

            WrappedGraphicCache[source] = wrapped;
            return wrapped;
        }

        internal static void ClearPawnGraphics(Pawn pawn)
        {
            if (pawn != null && pawn.Drawer != null && pawn.Drawer.renderer != null)
                pawn.Drawer.renderer.SetAllGraphicsDirty();
        }
    }

    // -----------------------------------------------------------------
    // Final Body / Head / Hair / Beard graphics
    //
    // Same principle as the runtime-confirmed RDF Anomaly v0.4b0g final
    // graphic hook: modify the exact final graphic instead of drawing a
    // replacement pawn over it.
    // -----------------------------------------------------------------
    [StaticConstructorOnStartup]
    internal static class RDFWrappedFinalGraphicBootstrap
    {
        private static readonly HashSet<MethodBase> Patched =
            new HashSet<MethodBase>();

        static RDFWrappedFinalGraphicBootstrap()
        {
            try
            {
                Harmony harmony = new Harmony(
                    "rdf.rubberdollfactory.wrapped.currentgraphics.v03c1a");

                int patched = 0;
                patched += PatchGraphicFor(harmony, "PawnRenderNode_Body");
                patched += PatchGraphicFor(harmony, "Verse.PawnRenderNode_Body");
                patched += PatchGraphicFor(harmony, "RimWorld.PawnRenderNode_Body");

                // Pressed Doll uses a true full-shell replacement, so unlike
                // Wrapped we also intercept the primary Head graphic and hide it.
                patched += PatchGraphicFor(harmony, "PawnRenderNode_Head");
                patched += PatchGraphicFor(harmony, "Verse.PawnRenderNode_Head");
                patched += PatchGraphicFor(harmony, "RimWorld.PawnRenderNode_Head");

                patched += PatchGraphicFor(harmony, "PawnRenderNode_Hair");
                patched += PatchGraphicFor(harmony, "Verse.PawnRenderNode_Hair");
                patched += PatchGraphicFor(harmony, "RimWorld.PawnRenderNode_Hair");

                patched += PatchGraphicFor(harmony, "PawnRenderNode_Beard");
                patched += PatchGraphicFor(harmony, "Verse.PawnRenderNode_Beard");
                patched += PatchGraphicFor(harmony, "RimWorld.PawnRenderNode_Beard");

                // Tattoos are on top of the body/head. Wrapped latex must hide them.
                patched += PatchGraphicFor(harmony, "PawnRenderNode_Tattoo_Body");
                patched += PatchGraphicFor(harmony, "PawnRenderNode_Tattoo_Head");

                patched += PatchWoundWorker(harmony);

                Log.Message(
                    "[RDF Wrapped] v0.1f current final-graphic wrapping hooks=" +
                    patched + ".");
            }
            catch (Exception ex)
            {
                Log.Warning(
                    "[RDF Wrapped] current final-graphic bootstrap failed: " +
                    ex.Message);
            }
        }

        private static int PatchGraphicFor(Harmony harmony, string typeName)
        {
            Type type = AccessTools.TypeByName(typeName);
            if (type == null) return 0;

            MethodInfo target = type.GetMethod(
                "GraphicFor",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null,
                new Type[] { typeof(Pawn) },
                null);

            MethodInfo postfix = typeof(RDFWrappedFinalGraphicBootstrap).GetMethod(
                "GraphicForPostfix",
                BindingFlags.Static | BindingFlags.NonPublic);

            if (target == null || postfix == null || Patched.Contains(target))
                return 0;

            try
            {
                HarmonyMethod hm = new HarmonyMethod(postfix);
                hm.priority = Priority.Last;
                harmony.Patch(target, null, hm);
                Patched.Add(target);
                return 1;
            }
            catch
            {
                return 0;
            }
        }

        private static int PatchWoundWorker(Harmony harmony)
        {
            Type type = AccessTools.TypeByName("PawnRenderNodeWorker_OverlayWounds");
            if (type == null) type = AccessTools.TypeByName("Verse.PawnRenderNodeWorker_OverlayWounds");
            if (type == null) return 0;

            MethodInfo target = type.GetMethod(
                "GetGraphic",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null,
                new Type[] { typeof(PawnRenderNode), typeof(PawnDrawParms) },
                null);

            MethodInfo postfix = typeof(RDFWrappedFinalGraphicBootstrap).GetMethod(
                "WoundGraphicPostfix",
                BindingFlags.Static | BindingFlags.NonPublic);

            if (target == null || postfix == null) return 0;

            try
            {
                HarmonyMethod hm = new HarmonyMethod(postfix);
                hm.priority = Priority.Last;
                harmony.Patch(target, null, hm);
                return 1;
            }
            catch
            {
                return 0;
            }
        }

        private static void GraphicForPostfix(
            object __instance,
            object[] __args,
            ref Graphic __result)
        {
            if (__instance == null || __args == null || __result == null)
                return;

            Pawn pawn = null;
            for (int i = 0; i < __args.Length; i++)
            {
                pawn = __args[i] as Pawn;
                if (pawn != null) break;
            }

            if (RDFWrappedUtility.IsPressedDoll(pawn))
            {
                // Pressed Doll is deliberately different from Wrapped:
                // the shell IS the visible exterior body, so normal body/head/
                // hair/beard/tattoo graphics are fully suppressed.
                __result = RDFWrappedRenderUtility.TransparentGraphic;
                return;
            }

            if (!RDFWrappedUtility.IsWrapped(pawn)) return;

            string typeName = __instance.GetType().Name ?? string.Empty;

            bool hide =
                typeName.IndexOf("Hair", StringComparison.OrdinalIgnoreCase) >= 0 ||
                typeName.IndexOf("Beard", StringComparison.OrdinalIgnoreCase) >= 0 ||
                typeName.IndexOf("Tattoo", StringComparison.OrdinalIgnoreCase) >= 0;

            if (hide)
            {
                __result = RDFWrappedRenderUtility.TransparentGraphic;
                return;
            }

            bool body =
                typeName.IndexOf("Body", StringComparison.OrdinalIgnoreCase) >= 0;

            // Wrapped head is owned by PawnRenderNode_RDFWrappedHeadOverlay.
            if (!body) return;

            Graphic wrapped =
                RDFWrappedRenderUtility.WrapCurrentGraphic(__result);
            if (wrapped != null) __result = wrapped;
        }

        private static void WoundGraphicPostfix(
            PawnRenderNode node,
            PawnDrawParms parms,
            ref Graphic __result)
        {
            if (parms.pawn != null &&
                (RDFWrappedUtility.IsWrapped(parms.pawn) ||
                 RDFWrappedUtility.IsPressedDoll(parms.pawn)) &&
                __result != null)
            {
                __result = RDFWrappedRenderUtility.TransparentGraphic;
            }
        }
    }

    // -----------------------------------------------------------------
    // Sized Apparel / RJW anatomy current-graphic bridge
    //
    // This is the same proven two-hook layout used by RDF Anomaly:
    //  - SizedApparelRenderNode.GraphicFor catches anatomy render nodes,
    //  - SizedApparelRenderNodeWorker.GetGraphic catches the exact final
    //    breast/genital/belly/inflation graphic after body type, size,
    //    pose and inflation state were already selected.
    //
    // No compile-time Sized Apparel dependency.
    // -----------------------------------------------------------------
    [StaticConstructorOnStartup]
    internal static class RDFWrappedSizedApparelBootstrap
    {
        static RDFWrappedSizedApparelBootstrap()
        {
            try
            {
                Harmony harmony = new Harmony(
                    "rdf.rubberdollfactory.wrapped.sizedapparel.currentgraphic.v03c1a");
                int patched = 0;

                Type nodeType =
                    RDFWrappedOptionalTypeCache.Get(
                        "SizedApparel.SizedApparelRenderNode");
                if (nodeType != null)
                {
                    MethodInfo target = nodeType.GetMethod(
                        "GraphicFor",
                        BindingFlags.Instance | BindingFlags.Public |
                        BindingFlags.NonPublic,
                        null,
                        new Type[] { typeof(Pawn) },
                        null);

                    MethodInfo postfix =
                        typeof(RDFWrappedSizedApparelBootstrap).GetMethod(
                            "GraphicForPostfix",
                            BindingFlags.Static | BindingFlags.NonPublic);

                    if (target != null && postfix != null)
                    {
                        HarmonyMethod hm = new HarmonyMethod(postfix);
                        hm.priority = Priority.Last;
                        harmony.Patch(target, null, hm);
                        patched++;
                    }
                }

                Type workerType =
                    RDFWrappedOptionalTypeCache.Get(
                        "SizedApparel.SizedApparelRenderNodeWorker");
                if (workerType != null)
                {
                    MethodInfo target = workerType.GetMethod(
                        "GetGraphic",
                        BindingFlags.Instance | BindingFlags.Public |
                        BindingFlags.NonPublic,
                        null,
                        new Type[]
                        {
                            typeof(PawnRenderNode),
                            typeof(PawnDrawParms)
                        },
                        null);

                    MethodInfo postfix =
                        typeof(RDFWrappedSizedApparelBootstrap).GetMethod(
                            "WorkerGetGraphicPostfix",
                            BindingFlags.Static | BindingFlags.NonPublic);

                    if (target != null && postfix != null)
                    {
                        HarmonyMethod hm = new HarmonyMethod(postfix);
                        hm.priority = Priority.Last;
                        harmony.Patch(target, null, hm);
                        patched++;
                    }
                }

                if (patched > 0)
                {
                    Log.Message(
                        "[RDF Wrapped] v0.1f Sized Apparel exact-current-graphic " +
                        "wrap coverage active (breasts/genitals/belly/inflation; hooks=" +
                        patched + ").");
                }
            }
            catch (Exception ex)
            {
                Log.Warning(
                    "[RDF Wrapped] Sized Apparel current-graphic bridge failed: " +
                    ex.Message);
            }
        }

        private static void GraphicForPostfix(
            object __instance,
            object[] __args,
            ref Graphic __result)
        {
            if (__result == null || __args == null) return;

            Pawn pawn = null;
            for (int i = 0; i < __args.Length; i++)
            {
                pawn = __args[i] as Pawn;
                if (pawn != null) break;
            }

            Apply(pawn, ref __result);
        }

        private static void WorkerGetGraphicPostfix(
            PawnRenderNode node,
            PawnDrawParms parms,
            ref Graphic __result)
        {
            Apply(parms.pawn, ref __result);
        }

        private static void Apply(Pawn pawn, ref Graphic graphic)
        {
            if (graphic == null) return;

            if (RDFWrappedUtility.IsPressedDoll(pawn))
            {
                // Underlying RJW/Sized Apparel anatomy remains intact in the
                // pawn data, but it is visually inside the permanent shell.
                graphic = RDFWrappedRenderUtility.TransparentGraphic;
                return;
            }

            if (!RDFWrappedUtility.IsWrapped(pawn))
                return;

            Graphic wrapped =
                RDFWrappedRenderUtility.WrapCurrentGraphic(graphic);
            if (wrapped != null) graphic = wrapped;
        }
    }


    // -----------------------------------------------------------------
    // Pressed Doll v0.2a5 - robust FacialAnimation suppression.
    //
    // v0.2a4 Player.log proved both previous face bootstraps aborted because
    // reflection returned inherited base methods. Harmony cannot patch those
    // through the derived type. This implementation only considers methods
    // DECLARED on each FacialAnimation type and catches failures per-method, so
    // one unsuitable method can no longer disable the whole face-hiding pass.
    // -----------------------------------------------------------------
    [StaticConstructorOnStartup]
    internal static class RDFPressedRenderContextBootstrap
    {
        [ThreadStatic]
        internal static Pawn CurrentPawn;

        static RDFPressedRenderContextBootstrap()
        {
            try
            {
                Type rendererType = AccessTools.TypeByName("PawnRenderer");
                if (rendererType == null)
                    rendererType = AccessTools.TypeByName("Verse.PawnRenderer");
                if (rendererType == null)
                {
                    Log.Warning("[RDF Dollpress] v0.2a5 PawnRenderer type not found; render context unavailable.");
                    return;
                }

                Harmony harmony = new Harmony(
                    "rdf.rubberdollfactory.pressed.rendercontext.v02a5");
                MethodInfo prefix = typeof(RDFPressedRenderContextBootstrap).GetMethod(
                    "RenderPrefix", BindingFlags.Static | BindingFlags.NonPublic);
                MethodInfo postfix = typeof(RDFPressedRenderContextBootstrap).GetMethod(
                    "RenderPostfix", BindingFlags.Static | BindingFlags.NonPublic);

                MethodInfo[] methods = rendererType.GetMethods(
                    BindingFlags.Instance | BindingFlags.Public |
                    BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                int patched = 0;
                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo target = methods[i];
                    if (target == null || target.Name != "RenderPawnInternal" || target.IsAbstract)
                        continue;
                    try
                    {
                        HarmonyMethod pre = new HarmonyMethod(prefix);
                        pre.priority = Priority.First;
                        HarmonyMethod post = new HarmonyMethod(postfix);
                        post.priority = Priority.Last;
                        harmony.Patch(target, pre, post);
                        patched++;
                    }
                    catch (Exception ex)
                    {
                        Log.Warning("[RDF Dollpress] v0.2a5 could not patch RenderPawnInternal overload: " + ex.Message);
                    }
                }

                Log.Message("[RDF Dollpress] v0.2a5 render-context hooks=" + patched + ".");
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Dollpress] v0.2a5 render-context bootstrap failed: " + ex.Message);
            }
        }

        private static void RenderPrefix(object __instance, ref Pawn __state)
        {
            __state = CurrentPawn;
            Pawn pawn = RDFPressedFacialAnimationBootstrap.TryFindPawn(__instance, null);
            if (pawn != null)
                CurrentPawn = pawn;
        }

        private static void RenderPostfix(Pawn __state)
        {
            CurrentPawn = __state;
        }
    }

    [StaticConstructorOnStartup]
    internal static class RDFPressedFacialAnimationBootstrap
    {
        private static readonly HashSet<MethodBase> Patched =
            new HashSet<MethodBase>();
        private static readonly HashSet<string> LoggedSuppressedMethods =
            new HashSet<string>();

        static RDFPressedFacialAnimationBootstrap()
        {
            try
            {
                Harmony harmony = new Harmony(
                    "rdf.rubberdollfactory.pressed.facialanimation.declared.v03c1a");
                Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
                int drawHooks = 0;
                int graphicHooks = 0;
                int inspectedTypes = 0;

                MethodInfo drawPrefix = typeof(RDFPressedFacialAnimationBootstrap).GetMethod(
                    "SuppressDrawPrefix", BindingFlags.Static | BindingFlags.NonPublic);
                MethodInfo graphicPostfix = typeof(RDFPressedFacialAnimationBootstrap).GetMethod(
                    "SuppressGraphicPostfix", BindingFlags.Static | BindingFlags.NonPublic);

                for (int a = 0; a < assemblies.Length; a++)
                {
                    Assembly asm = assemblies[a];
                    if (asm == null) continue;
                    string asmName = string.Empty;
                    try { asmName = asm.GetName().Name ?? string.Empty; }
                    catch { }

                    bool facialAssembly =
                        asmName.IndexOf("FacialAnimation", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!facialAssembly) continue;

                    Type[] types;
                    try
                    {
                        types = asm.GetTypes();
                    }
                    catch (ReflectionTypeLoadException ex)
                    {
                        types = ex.Types;
                    }
                    catch
                    {
                        continue;
                    }
                    if (types == null) continue;

                    for (int i = 0; i < types.Length; i++)
                    {
                        Type type = types[i];
                        if (type == null) continue;
                        inspectedTypes++;

                        MethodInfo[] methods;
                        try
                        {
                            methods = type.GetMethods(
                                BindingFlags.Instance | BindingFlags.Static |
                                BindingFlags.Public | BindingFlags.NonPublic |
                                BindingFlags.DeclaredOnly);
                        }
                        catch
                        {
                            continue;
                        }

                        for (int m = 0; m < methods.Length; m++)
                        {
                            MethodInfo target = methods[m];
                            if (target == null || target.IsAbstract ||
                                target.ContainsGenericParameters ||
                                target.IsSpecialName || Patched.Contains(target))
                                continue;

                            string methodName = target.Name ?? string.Empty;
                            string lower = methodName.ToLowerInvariant();
                            string typeLower = (type.FullName ?? type.Name ?? string.Empty).ToLowerInvariant();

                            bool faceType =
                                typeLower.Contains("face") ||
                                typeLower.Contains("eye") ||
                                typeLower.Contains("mouth") ||
                                typeLower.Contains("brow") ||
                                typeLower.Contains("lid") ||
                                typeLower.Contains("head") ||
                                typeLower.Contains("skin") ||
                                typeLower.Contains("emotion");

                            bool drawLike =
                                target.ReturnType == typeof(void) &&
                                (lower.Contains("draw") || lower.Contains("render")) &&
                                faceType;

                            bool graphicLike =
                                typeof(Graphic).IsAssignableFrom(target.ReturnType) &&
                                faceType;

                            if (!drawLike && !graphicLike)
                                continue;

                            try
                            {
                                if (drawLike)
                                {
                                    HarmonyMethod pre = new HarmonyMethod(drawPrefix);
                                    pre.priority = Priority.First;
                                    harmony.Patch(target, pre, null);
                                    drawHooks++;
                                }
                                else
                                {
                                    HarmonyMethod post = new HarmonyMethod(graphicPostfix);
                                    post.priority = Priority.Last;
                                    harmony.Patch(target, null, post);
                                    graphicHooks++;
                                }
                                Patched.Add(target);
                            }
                            catch (Exception ex)
                            {
                                Log.Warning(
                                    "[RDF Dollpress] v0.2a5 skipped FacialAnimation method " +
                                    MethodSignature(target) + ": " + ex.Message);
                            }
                        }
                    }
                }

                Log.Message(
                    "[RDF Dollpress] v0.2b1 FacialAnimation declared-method scan: types=" +
                    inspectedTypes + ", drawHooks=" + drawHooks +
                    ", graphicHooks=" + graphicHooks + ".");
            }
            catch (Exception ex)
            {
                Log.Warning(
                    "[RDF Dollpress] v0.2b1 FacialAnimation declared-method bootstrap failed: " +
                    ex.Message);
            }
        }

        private static bool SuppressDrawPrefix(
            object __instance,
            object[] __args,
            MethodBase __originalMethod)
        {
            Pawn pawn = TryFindPawn(__instance, __args);
            if (pawn == null)
                pawn = RDFPressedRenderContextBootstrap.CurrentPawn;

            if (!RDFWrappedUtility.IsPressedDoll(pawn))
                return true;

            LogSuppressed(__originalMethod, pawn);
            return false;
        }

        private static void SuppressGraphicPostfix(
            object __instance,
            object[] __args,
            MethodBase __originalMethod,
            ref Graphic __result)
        {
            if (__result == null) return;

            Pawn pawn = TryFindPawn(__instance, __args);
            if (pawn == null)
                pawn = RDFPressedRenderContextBootstrap.CurrentPawn;

            if (!RDFWrappedUtility.IsPressedDoll(pawn))
                return;

            __result = RDFWrappedRenderUtility.TransparentGraphic;
            LogSuppressed(__originalMethod, pawn);
        }

        internal static Pawn TryFindPawn(object instance, object[] args)
        {
            Pawn pawn = PawnFromObject(instance);
            if (pawn != null) return pawn;

            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    object arg = args[i];
                    if (arg == null) continue;

                    pawn = arg as Pawn;
                    if (pawn != null) return pawn;

                    if (arg is PawnDrawParms)
                    {
                        PawnDrawParms parms = (PawnDrawParms)arg;
                        if (parms.pawn != null) return parms.pawn;
                    }

                    pawn = PawnFromObject(arg);
                    if (pawn != null) return pawn;
                }
            }

            return null;
        }

        private static Pawn PawnFromObject(object obj)
        {
            if (obj == null) return null;

            Pawn direct = obj as Pawn;
            if (direct != null) return direct;

            ThingComp comp = obj as ThingComp;
            if (comp != null)
            {
                Pawn parentPawn = comp.parent as Pawn;
                if (parentPawn != null) return parentPawn;
            }

            Type type = obj.GetType();
            try
            {
                FieldInfo field = AccessTools.Field(type, "pawn");
                if (field != null)
                {
                    Pawn fieldPawn = field.GetValue(obj) as Pawn;
                    if (fieldPawn != null) return fieldPawn;
                }
            }
            catch { }

            try
            {
                PropertyInfo prop = type.GetProperty(
                    "Pawn",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (prop != null && prop.GetIndexParameters().Length == 0)
                {
                    Pawn propPawn = prop.GetValue(obj, null) as Pawn;
                    if (propPawn != null) return propPawn;
                }
            }
            catch { }

            return null;
        }

        private static string MethodSignature(MethodBase method)
        {
            if (method == null) return "unknown";
            string owner = method.DeclaringType == null
                ? "<no-type>"
                : method.DeclaringType.FullName;
            return owner + "." + method.Name;
        }

        private static void LogSuppressed(MethodBase method, Pawn pawn)
        {
            string sig = MethodSignature(method);
            if (LoggedSuppressedMethods.Contains(sig)) return;
            LoggedSuppressedMethods.Add(sig);
            Log.Message(
                "[RDF Dollpress] v0.2a5 suppressed FacialAnimation path " +
                sig + " for Pressed pawn " +
                (pawn == null ? "<unknown>" : pawn.LabelShort) + ".");
        }
    }

    // -----------------------------------------------------------------
    // NL Facial Animation: hide face component graphics while Wrapped.
    //
    // We intentionally do not patch or alter NLFA data/face types.  We only
    // suppress its final Graphic-returning face parts for the Wrapped pawn.
    // When Unwrap removes the Hediff, the original face immediately returns.
    //
    // No compile-time FacialAnimation dependency.
    // -----------------------------------------------------------------

    /// <summary>
    /// Independent Wrapped head overlay using the same proven architecture as
    /// RDF Conversion Collar v0.1c1.
    ///
    /// It deliberately inherits PawnRenderNode rather than PawnRenderNode_Head.
    /// NL Facial Animation therefore does not treat it as the pawn's primary
    /// head, while PawnRenderNodeWorker_Head still gives it the exact vanilla
    /// head transform / BaseHeadOffsetAt position.
    /// </summary>
    public class PawnRenderNode_RDFWrappedHeadOverlay : PawnRenderNode
    {
        public PawnRenderNode_RDFWrappedHeadOverlay(
            Pawn pawn,
            PawnRenderNodeProperties props,
            PawnRenderTree tree)
            : base(pawn, props, tree)
        {
        }

        public override GraphicMeshSet MeshSetFor(Pawn pawn)
        {
            if (Props.overrideMeshSize.HasValue)
            {
                return MeshPool.GetMeshSetForSize(
                    Props.overrideMeshSize.Value.x,
                    Props.overrideMeshSize.Value.y);
            }

            return HumanlikeMeshPoolUtility.GetHumanlikeHeadSetForPawn(pawn);
        }

        public override Graphic GraphicFor(Pawn pawn)
        {
            if (pawn == null ||
                pawn.health == null ||
                pawn.health.hediffSet == null ||
                !pawn.health.hediffSet.HasHead ||
                !RDFWrappedUtility.IsWrapped(pawn))
            {
                return null;
            }

            Graphic source = null;

            try
            {
                if (pawn.Drawer != null &&
                    pawn.Drawer.renderer != null &&
                    pawn.Drawer.renderer.CurRotDrawMode == RotDrawMode.Dessicated)
                {
                    source = HeadTypeDefOf.Skull.GetGraphic(
                        pawn,
                        Color.white);
                }
                else if (pawn.story != null &&
                         pawn.story.headType != null)
                {
                    source = pawn.story.headType.GetGraphic(
                        pawn,
                        ColorFor(pawn));
                }
            }
            catch
            {
                source = null;
            }

            if (source == null)
                return null;

            return RDFWrappedRenderUtility.WrapCurrentGraphic(source);
        }
    }

    // Same deterministic hair suppression approach used by Conversion Collar:
    // the real hair node remains structurally present, but contributes no graphic
    // while the independent Wrapped head cover is active.
    [HarmonyPatch(typeof(PawnRenderNode_Hair), "GraphicFor")]
    internal static class Patch_RDFWrapped_HideHairUnderHeadWrap
    {
        [HarmonyPriority(Priority.Last)]
        static void Postfix(Pawn pawn, ref Graphic __result)
        {
            if (pawn != null &&
                (RDFWrappedUtility.IsWrapped(pawn) ||
                 RDFWrappedUtility.IsPressedDoll(pawn)))
                __result = null;
        }
    }

    internal static class RDFWrappedOptionalTypeCache
    {
        private static readonly Dictionary<string, Type> Cache =
            new Dictionary<string, Type>();

        internal static Type Get(string fullName)
        {
            if (string.IsNullOrEmpty(fullName)) return null;

            Type cached;
            if (Cache.TryGetValue(fullName, out cached))
                return cached;

            Type found = AccessTools.TypeByName(fullName);
            Cache[fullName] = found;
            return found;
        }
    }


    // =====================================================================
    // RDF Pressed Doll v0.2a CORE
    //
    // Permanent shell state only. No Doll Press building, no owner system,
    // no Pressed Thought matrix and no gameplay reversal yet.
    // =====================================================================

    public class HediffCompProperties_RDFPressedDollData : HediffCompProperties
    {
        public HediffCompProperties_RDFPressedDollData()
        {
            compClass = typeof(HediffComp_RDFPressedDollData);
        }
    }

    public enum RDFPressedControlMode
    {
        OwnerDecides = 0,
        PlayerDecides = 1
    }

    public enum RDFPressedPermissionMode
    {
        Free = 0,
        Permission = 1,
        OrderedOnly = 2
    }

    public enum RDFPressedMovementMode
    {
        FreeRoaming = 0,
        StayNearOwner = 1,
        AssignedArea = 2,
        OrderedOnly = 3
    }

    public enum RDFPressedPermissionRequest
    {
        None = 0,
        Food = 1,
        Sleep = 2,
        Relief = 3,
        Recreation = 4,
        Sex = 5
    }

    // =====================================================================
    // RDF Dollpress v0.3c1a - PRESSED DOLL THOUGHT / MEMORY CORE
    //
    // Deliberately split into:
    //   1. Physical situational thought
    //   2. Mental/control situational thought
    //   3. Owner possession situational thought
    //   4. Event memories (pressing, claiming, permissions, completed RJW sex)
    //
    // This pass establishes the durable event bridge. Precise per-Rubber-part,
    // size mismatch, original anatomy, Ideology and RJW-quirk resolution can
    // build on the same hooks without replacing this core.
    // =====================================================================

    internal enum RDFPressedDisposition
    {
        Negative = -1,
        Neutral = 0,
        Positive = 1
    }


    internal static class RDFPressedThoughtUtility
    {
        private static bool HasTrait(
            Pawn pawn,
            string defName)
        {
            if (pawn == null ||
                pawn.story == null ||
                pawn.story.traits == null ||
                pawn.story.traits.allTraits == null)
            {
                return false;
            }

            List<Trait> traits =
                pawn.story.traits.allTraits;

            for (int i = 0; i < traits.Count; i++)
            {
                Trait t = traits[i];

                if (t != null &&
                    t.def != null &&
                    string.Equals(
                        t.def.defName,
                        defName,
                        StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        internal static RDFPressedDisposition Disposition(
            Pawn pawn)
        {
            int score = 0;

            // Positive: enjoys restrictive sensation/body modification.
            if (HasTrait(pawn, "Masochist")) score += 3;
            if (HasTrait(pawn, "BodyModder")) score += 2;
            if (HasTrait(pawn, "Nudist")) score += 1;

            // Negative: strong discomfort with bodily alteration/restriction.
            if (HasTrait(pawn, "BodyPurist")) score -= 4;
            if (HasTrait(pawn, "Wimp")) score -= 1;
            if (HasTrait(pawn, "Nervous")) score -= 1;
            if (HasTrait(pawn, "Neurotic")) score -= 1;
            if (HasTrait(pawn, "VeryNeurotic")) score -= 2;

            if (score >= 2)
                return RDFPressedDisposition.Positive;

            if (score <= -2)
                return RDFPressedDisposition.Negative;

            return RDFPressedDisposition.Neutral;
        }

        internal static void GainMemory(
            Pawn pawn,
            ThoughtDef def)
        {
            if (pawn == null ||
                pawn.Dead ||
                def == null ||
                pawn.RaceProps == null ||
                !pawn.RaceProps.Humanlike ||
                pawn.needs == null ||
                pawn.needs.mood == null ||
                pawn.needs.mood.thoughts == null ||
                pawn.needs.mood.thoughts.memories == null)
            {
                return;
            }

            try
            {
                pawn.needs.mood.thoughts.memories.TryGainMemory(
                    def);
            }
            catch (Exception ex)
            {
                Log.Warning(
                    "[RDF Dollpress] Could not give Pressed memory " +
                    def.defName +
                    " to " +
                    pawn.LabelShort +
                    ": " +
                    ex.Message);
            }
        }

        internal static ThoughtDef ThoughtByName(
            string defName)
        {
            if (string.IsNullOrEmpty(defName))
                return null;

            return DefDatabase<ThoughtDef>.GetNamedSilentFail(
                defName);
        }

        internal static void GainMemoryByName(
            Pawn pawn,
            string defName)
        {
            GainMemory(
                pawn,
                ThoughtByName(defName));
        }

        internal static string ReactionSuffix(
            RDFPressedDisposition disposition)
        {
            if (disposition == RDFPressedDisposition.Positive)
                return "Positive";

            if (disposition == RDFPressedDisposition.Negative)
                return "Negative";

            return "Neutral";
        }

        internal static void GainConversionMemory(
            Pawn doll,
            HediffComp_RDFPressedDollData data)
        {
            if (doll == null || data == null)
                return;

            ThoughtDef def;

            if (data.WasPrisonerAtPress)
            {
                def = RDFWrappedDefOf.RDF_PressedConversionForced;
            }
            else
            {
                RDFPressedDisposition disposition =
                    Disposition(doll);

                def =
                    disposition == RDFPressedDisposition.Positive
                        ? RDFWrappedDefOf.RDF_PressedConversionPositive
                        : disposition == RDFPressedDisposition.Negative
                            ? RDFWrappedDefOf.RDF_PressedConversionNegative
                            : RDFWrappedDefOf.RDF_PressedConversionNeutral;
            }

            GainMemory(doll, def);
        }

        internal static void GainClaimMemories(
            Pawn owner,
            Pawn doll,
            HediffComp_RDFPressedDollData data)
        {
            if (owner == null ||
                doll == null ||
                data == null)
            {
                return;
            }

            RDFPressedDisposition disposition =
                Disposition(doll);

            ThoughtDef dollDef =
                disposition == RDFPressedDisposition.Positive
                    ? RDFWrappedDefOf.RDF_PressedClaimedPositive
                    : disposition == RDFPressedDisposition.Negative
                        ? RDFWrappedDefOf.RDF_PressedClaimedNegative
                        : RDFWrappedDefOf.RDF_PressedClaimedNeutral;

            GainMemory(doll, dollDef);

            ThoughtDef ownerDef =
                data.OwnerProfile == RDFPressedOwnerProfile.Lenient
                    ? RDFWrappedDefOf.RDF_OwnerClaimedDollLenient
                    : data.OwnerProfile == RDFPressedOwnerProfile.Structured
                        ? RDFWrappedDefOf.RDF_OwnerClaimedDollStructured
                        : data.OwnerProfile == RDFPressedOwnerProfile.Controlling
                            ? RDFWrappedDefOf.RDF_OwnerClaimedDollControlling
                            : RDFWrappedDefOf.RDF_OwnerClaimedDollStrict;

            GainMemory(owner, ownerDef);
        }

        private static ThoughtDef PermissionDollDef(
            RDFPressedPermissionRequest request,
            bool allow)
        {
            if (allow)
            {
                if (request == RDFPressedPermissionRequest.Food)
                    return RDFWrappedDefOf.RDF_PressedAllowedFood;
                if (request == RDFPressedPermissionRequest.Sleep)
                    return RDFWrappedDefOf.RDF_PressedAllowedSleep;
                if (request == RDFPressedPermissionRequest.Relief)
                    return RDFWrappedDefOf.RDF_PressedAllowedRelief;
                if (request == RDFPressedPermissionRequest.Recreation)
                    return RDFWrappedDefOf.RDF_PressedAllowedRecreation;
                if (request == RDFPressedPermissionRequest.Sex)
                    return RDFWrappedDefOf.RDF_PressedAllowedSex;
            }
            else
            {
                if (request == RDFPressedPermissionRequest.Food)
                    return RDFWrappedDefOf.RDF_PressedDeniedFood;
                if (request == RDFPressedPermissionRequest.Sleep)
                    return RDFWrappedDefOf.RDF_PressedDeniedSleep;
                if (request == RDFPressedPermissionRequest.Relief)
                    return RDFWrappedDefOf.RDF_PressedDeniedRelief;
                if (request == RDFPressedPermissionRequest.Recreation)
                    return RDFWrappedDefOf.RDF_PressedDeniedRecreation;
                if (request == RDFPressedPermissionRequest.Sex)
                    return RDFWrappedDefOf.RDF_PressedDeniedSex;
            }

            return null;
        }

        internal static void GainPermissionMemories(
            Pawn owner,
            Pawn doll,
            HediffComp_RDFPressedDollData data,
            RDFPressedPermissionRequest request,
            bool allow)
        {
            GainMemory(
                doll,
                PermissionDollDef(
                    request,
                    allow));

            if (owner == null || data == null)
                return;

            if (allow)
            {
                GainMemory(
                    owner,
                    RDFWrappedDefOf.RDF_OwnerAllowedDollRequest);
                return;
            }

            if (HasTrait(owner, "Kind"))
            {
                GainMemory(
                    owner,
                    RDFWrappedDefOf.RDF_OwnerDeniedDollRequestKind);
            }
            else if (data.OwnerProfile == RDFPressedOwnerProfile.Controlling ||
                data.OwnerProfile == RDFPressedOwnerProfile.Strict)
            {
                GainMemory(
                    owner,
                    RDFWrappedDefOf.RDF_OwnerDeniedDollRequestControlling);
            }
            else
            {
                GainMemory(
                    owner,
                    RDFWrappedDefOf.RDF_OwnerDeniedDollRequestNeutral);
            }
        }

        private static ThoughtDef SexReactionDef(
            RDFPressedDisposition disposition,
            bool ownerPair,
            bool dollSubmissive)
        {
            if (ownerPair)
            {
                if (dollSubmissive)
                {
                    return disposition == RDFPressedDisposition.Positive
                        ? RDFWrappedDefOf.RDF_PressedUsedByOwnerPositive
                        : disposition == RDFPressedDisposition.Negative
                            ? RDFWrappedDefOf.RDF_PressedUsedByOwnerNegative
                            : RDFWrappedDefOf.RDF_PressedUsedByOwnerNeutral;
                }

                return disposition == RDFPressedDisposition.Positive
                    ? RDFWrappedDefOf.RDF_PressedServicedOwnerPositive
                    : disposition == RDFPressedDisposition.Negative
                        ? RDFWrappedDefOf.RDF_PressedServicedOwnerNegative
                        : RDFWrappedDefOf.RDF_PressedServicedOwnerNeutral;
            }

            if (dollSubmissive)
            {
                return disposition == RDFPressedDisposition.Positive
                    ? RDFWrappedDefOf.RDF_PressedUsedByOtherPositive
                    : disposition == RDFPressedDisposition.Negative
                        ? RDFWrappedDefOf.RDF_PressedUsedByOtherNegative
                        : RDFWrappedDefOf.RDF_PressedUsedByOtherNeutral;
            }

            return disposition == RDFPressedDisposition.Positive
                ? RDFWrappedDefOf.RDF_PressedServicedOtherPositive
                : disposition == RDFPressedDisposition.Negative
                    ? RDFWrappedDefOf.RDF_PressedServicedOtherNegative
                    : RDFWrappedDefOf.RDF_PressedServicedOtherNeutral;
        }

        internal static void GainSexEventMemories(
            Pawn doll,
            Pawn other,
            bool ownerPair,
            bool dollSubmissive,
            bool isRape,
            string sexType,
            int orgasms)
        {
            if (doll == null)
                return;

            // Physical reaction / orgasm never changes consent classification.
            // If RJW marks the event as rape, the Doll always receives the
            // unwanted-event memory regardless of pleasure or orgasm count.
            if (isRape)
            {
                GainMemory(
                    doll,
                    RDFWrappedDefOf.RDF_PressedUnwantedSex);
            }
            else
            {
                GainMemory(
                    doll,
                    SexReactionDef(
                        Disposition(doll),
                        ownerPair,
                        dollSubmissive));
            }

            if (ownerPair && other != null)
            {
                GainMemory(
                    other,
                    dollSubmissive
                        ? RDFWrappedDefOf.RDF_OwnerUsedPressedDoll
                        : RDFWrappedDefOf.RDF_OwnerServicedByPressedDoll);
            }

            Log.Message(
                "[RDF Dollpress] Pressed sex memory event: doll=" +
                doll.LabelShort +
                ", other=" +
                (other == null ? "null" : other.LabelShort) +
                ", ownerPair=" +
                ownerPair +
                ", dollSubmissive=" +
                dollSubmissive +
                ", rape=" +
                isRape +
                ", sexType=" +
                (sexType ?? "unknown") +
                ", dollOrgasms=" +
                orgasms +
                ".");
        }

        internal static int MentalStage(Pawn doll)
        {
            if (doll == null)
                return 1;

            RDFPressedDisposition disposition =
                Disposition(doll);

            int offset =
                disposition == RDFPressedDisposition.Negative
                    ? 0
                    : disposition == RDFPressedDisposition.Positive
                        ? 2
                        : 1;

            HediffComp_RDFPressedDollData data =
                RDFWrappedUtility.GetPressedDollData(doll);

            if (data == null || !data.IsClaimed)
                return offset;

            if (data.OwnerProfile == RDFPressedOwnerProfile.Controlling ||
                data.OwnerProfile == RDFPressedOwnerProfile.Strict)
            {
                return 6 + offset;
            }

            return 3 + offset;
        }

        internal static int OwnerStage(Pawn owner)
        {
            if (owner == null)
                return -1;

            int best = -1;

            foreach (Pawn doll in
                RDFWrappedUtility.OwnedPressedDollsOnMap(owner))
            {
                HediffComp_RDFPressedDollData data =
                    RDFWrappedUtility.GetPressedDollData(doll);

                if (data == null)
                    continue;

                int stage =
                    (int)data.OwnerProfile;

                if (stage > best)
                    best = stage;
            }

            return best;
        }
    }


    public class ThoughtWorker_RDFPressedPhysical : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(
            Pawn p)
        {
            if (!RDFWrappedUtility.IsPressedDoll(p))
                return ThoughtState.Inactive;

            RDFPressedDisposition disposition =
                RDFPressedThoughtUtility.Disposition(p);

            return ThoughtState.ActiveAtStage(
                disposition == RDFPressedDisposition.Negative
                    ? 0
                    : disposition == RDFPressedDisposition.Positive
                        ? 2
                        : 1);
        }
    }


    public class ThoughtWorker_RDFPressedMental : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(
            Pawn p)
        {
            if (!RDFWrappedUtility.IsPressedDoll(p))
                return ThoughtState.Inactive;

            return ThoughtState.ActiveAtStage(
                RDFPressedThoughtUtility.MentalStage(p));
        }
    }


    public class ThoughtWorker_RDFOwnerHasPressedDoll : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(
            Pawn p)
        {
            int stage =
                RDFPressedThoughtUtility.OwnerStage(p);

            if (stage < 0)
                return ThoughtState.Inactive;

            return ThoughtState.ActiveAtStage(stage);
        }
    }


    public enum RDFPressedOwnerProfile
    {
        Lenient = 0,
        Structured = 1,
        Controlling = 2,
        Strict = 3
    }

    public enum RDFPressedSleepLocationMode
    {
        Free = 0,
        OwnerBed = 1,
        FloorBesideOwner = 2
    }

    public enum RDFPressedSleepTimingMode
    {
        OwnDiscretion = 0,
        FollowOwnerBedtime = 1
    }

    public enum RDFPressedOwnerServiceMode
    {
        Automatic = 0,
        OwnerUsesDoll = 1,
        DollUsesOwner = 2
    }

    public class HediffComp_RDFPressedDollData : HediffComp
    {
        private bool initialized;
        private bool wasPrisonerAtPress;
        private int pressedAtTick;
        private bool pressedConversionMemoryGiven;

        // v0.3c1a original body snapshot. Captured before shell anatomy is
        // installed for new Dolls. Older saves are migrated by scanning
        // non-RDF sexpart Hediffs only, so the four Rubber parts never count
        // as "original" anatomy.
        private bool originalAnatomyCaptured;
        private int originalGender;
        private bool originalHadPenis;
        private bool originalHadVagina;
        private bool originalHadAnus;
        private bool originalHadBreasts;
        private float originalPenisSize;
        private float originalVaginaSize;
        private float originalAnusSize;
        private float originalBreastSize;

        // Per-shell-part experience. Used for first-use and acclimation
        // memories; the values are persistent and never overwrite the inner
        // anatomy snapshot.
        private int rubberVaginaUses;
        private int rubberAnusUses;
        private int rubberCockUses;
        private int rubberBreastUses;
        private int resolvedSexEvents;

        private int ownerPawnThingId = -1;
        private Pawn ownerPawn;

        private RDFPressedControlMode controlMode =
            RDFPressedControlMode.OwnerDecides;

        private RDFPressedPermissionMode foodPolicy =
            RDFPressedPermissionMode.Free;
        private RDFPressedPermissionMode sleepPolicy =
            RDFPressedPermissionMode.Free;
        private RDFPressedPermissionMode reliefPolicy =
            RDFPressedPermissionMode.Free;
        private RDFPressedPermissionMode recreationPolicy =
            RDFPressedPermissionMode.Free;
        private RDFPressedPermissionMode sexPolicy =
            RDFPressedPermissionMode.Free;
        private RDFPressedMovementMode movementPolicy =
            RDFPressedMovementMode.FreeRoaming;
        private RDFPressedSleepLocationMode sleepLocation =
            RDFPressedSleepLocationMode.Free;
        private RDFPressedSleepTimingMode sleepTiming =
            RDFPressedSleepTimingMode.OwnDiscretion;
        private RDFPressedOwnerProfile ownerProfile =
            RDFPressedOwnerProfile.Structured;

        // One-shot permissions. Used only by Permission mode.
        private bool foodPermission;
        private bool sleepPermission;
        private bool reliefPermission;
        private bool recreationPermission;
        private bool sexPermission;

        // Free per-Doll shell color.
        private float shellColorR = 0.95f;
        private float shellColorG = 0.18f;
        private float shellColorB = 0.55f;

        private int lastOwnerDecisionTick = -999999;

        // Runtime-only permission-use latches. A one-shot Permission remains
        // valid for the whole current job, then clears when that job ends.
        private bool foodPermissionInUse;
        private bool sleepPermissionInUse;
        private bool reliefPermissionInUse;
        private bool recreationPermissionInUse;
        private bool sexPermissionInUse;

        // Existing b1a saves need one automatic owner-color sync.
        private bool ownerFavoriteColorApplied;

        // Real permission-request state.
        private RDFPressedPermissionRequest pendingPermissionRequest =
            RDFPressedPermissionRequest.None;
        private int nextPermissionRequestTick;
        private bool waitingForPlayerPermissionDecision;

        // Optional owner-initiated RJW service command.
        private bool ownerServiceEnabled = true;
        private RDFPressedOwnerServiceMode ownerServiceMode =
            RDFPressedOwnerServiceMode.Automatic;
        private int nextOwnerServiceOrderTick;

        // Runtime-only bridge for RJW's receiver-side GettingQuickie job.
        // RDF starts the owner's Quickie as an explicit owner command, but
        // RJW creates GettingQuickie on the Doll later and does not mark that
        // receiver job playerForced. Without this authorization our standing
        // Sex policy interprets it as autonomous and blocks it.
        private int ownerServiceAuthorizationUntilTick;

        // Claimed Doll only: permits non-owner pawns to initiate service with
        // the Doll. This is intentionally separate from SexPolicy: SexPolicy
        // governs the Doll's own/autonomous need behavior, while this flag
        // governs receiver-side third-party use.
        private bool thirdPartyServiceAllowed;

        public bool WasPrisonerAtPress
        {
            get { return wasPrisonerAtPress; }
        }

        public int PressedAtTick
        {
            get { return pressedAtTick; }
        }

        public int OriginalGenderValue
        {
            get { return originalGender; }
        }

        public bool OriginalHadPenis
        {
            get { return originalHadPenis; }
        }

        public bool OriginalHadVagina
        {
            get { return originalHadVagina; }
        }

        public bool OriginalHadAnus
        {
            get { return originalHadAnus; }
        }

        public bool OriginalHadBreasts
        {
            get { return originalHadBreasts; }
        }

        public float OriginalPenisSize
        {
            get { return originalPenisSize; }
        }

        public float OriginalVaginaSize
        {
            get { return originalVaginaSize; }
        }

        public float OriginalAnusSize
        {
            get { return originalAnusSize; }
        }

        public float OriginalBreastSize
        {
            get { return originalBreastSize; }
        }

        public int ResolvedSexEvents
        {
            get { return resolvedSexEvents; }
        }

        internal int ShellPartUseCount(
            RDFPressedShellPartKind kind)
        {
            if (kind == RDFPressedShellPartKind.Vagina)
                return rubberVaginaUses;

            if (kind == RDFPressedShellPartKind.Anus)
                return rubberAnusUses;

            if (kind == RDFPressedShellPartKind.Cock)
                return rubberCockUses;

            if (kind == RDFPressedShellPartKind.Breasts)
                return rubberBreastUses;

            return 0;
        }

        public void RecordResolvedSexEvent()
        {
            resolvedSexEvents++;
        }

        internal int RecordShellPartUse(
            RDFPressedShellPartKind kind)
        {
            if (kind == RDFPressedShellPartKind.Vagina)
                return ++rubberVaginaUses;

            if (kind == RDFPressedShellPartKind.Anus)
                return ++rubberAnusUses;

            if (kind == RDFPressedShellPartKind.Cock)
                return ++rubberCockUses;

            if (kind == RDFPressedShellPartKind.Breasts)
                return ++rubberBreastUses;

            return 0;
        }

        public void CaptureOriginalAnatomy(
            Pawn pawn)
        {
            if (originalAnatomyCaptured ||
                pawn == null)
            {
                return;
            }

            originalGender = (int)pawn.gender;

            RDFPressedRJWCompatUtility.CaptureOriginalAnatomy(
                pawn,
                out originalHadPenis,
                out originalHadVagina,
                out originalHadAnus,
                out originalHadBreasts,
                out originalPenisSize,
                out originalVaginaSize,
                out originalAnusSize,
                out originalBreastSize);

            originalAnatomyCaptured = true;

            Log.Message(
                "[RDF Dollpress] Original anatomy snapshot for " +
                pawn.LabelShort +
                ": gender=" +
                pawn.gender +
                ", penis=" +
                originalHadPenis +
                "(" +
                originalPenisSize.ToString("0.00") +
                "), vagina=" +
                originalHadVagina +
                "(" +
                originalVaginaSize.ToString("0.00") +
                "), anus=" +
                originalHadAnus +
                "(" +
                originalAnusSize.ToString("0.00") +
                "), breasts=" +
                originalHadBreasts +
                "(" +
                originalBreastSize.ToString("0.00") +
                ").");
        }

        public Pawn OwnerPawn
        {
            get { return ownerPawn; }
        }

        public int OwnerPawnThingId
        {
            get { return ownerPawnThingId; }
        }

        public bool IsClaimed
        {
            get { return ownerPawn != null; }
        }

        public RDFPressedControlMode ControlMode
        {
            get { return controlMode; }
            set
            {
                controlMode = value;
                if (controlMode == RDFPressedControlMode.OwnerDecides)
                {
                    ReevaluateOwnerPolicies(true);
                    ApplyOwnerFavoriteColor();
                }
            }
        }

        public RDFPressedPermissionMode FoodPolicy
        {
            get { return foodPolicy; }
            set { foodPolicy = value; }
        }

        public RDFPressedPermissionMode SleepPolicy
        {
            get { return sleepPolicy; }
            set { sleepPolicy = value; }
        }

        public RDFPressedPermissionMode ReliefPolicy
        {
            get { return reliefPolicy; }
            set { reliefPolicy = value; }
        }

        public RDFPressedPermissionMode RecreationPolicy
        {
            get { return recreationPolicy; }
            set { recreationPolicy = value; }
        }

        public RDFPressedPermissionMode SexPolicy
        {
            get { return sexPolicy; }
            set { sexPolicy = value; }
        }

        public RDFPressedSleepLocationMode SleepLocation
        {
            get { return sleepLocation; }
            set { sleepLocation = value; }
        }

        public RDFPressedSleepTimingMode SleepTiming
        {
            get { return sleepTiming; }
            set { sleepTiming = value; }
        }

        public RDFPressedOwnerProfile OwnerProfile
        {
            get { return ownerProfile; }
        }

        public bool OwnerServiceEnabled
        {
            get { return ownerServiceEnabled; }
            set { ownerServiceEnabled = value; }
        }

        public RDFPressedOwnerServiceMode OwnerServiceMode
        {
            get { return ownerServiceMode; }
            set { ownerServiceMode = value; }
        }

        public bool ThirdPartyServiceAllowed
        {
            get { return thirdPartyServiceAllowed; }
            set { thirdPartyServiceAllowed = value; }
        }

        public bool ThirdPartyServiceReceiverAllowed(
            Job job)
        {
            if (!thirdPartyServiceAllowed ||
                ownerPawn == null ||
                job == null ||
                job.def == null)
            {
                return false;
            }

            // Deliberately narrow: only RJW's receiver-side job created after
            // another pawn has already initiated a Quickie. This does NOT let
            // the Doll autonomously bypass its standing SexPolicy.
            if (!string.Equals(
                job.def.defName,
                "GettingQuickie",
                StringComparison.Ordinal))
            {
                return false;
            }

            Pawn partner = null;

            try
            {
                Pawn p =
                    job.GetTarget(TargetIndex.A).Pawn;

                if (p != null && p != Pawn)
                    partner = p;
            }
            catch
            {
            }

            if (partner == null)
            {
                try
                {
                    Pawn p =
                        job.GetTarget(TargetIndex.B).Pawn;

                    if (p != null && p != Pawn)
                        partner = p;
                }
                catch
                {
                }
            }

            if (partner == null)
            {
                try
                {
                    Pawn p =
                        job.GetTarget(TargetIndex.C).Pawn;

                    if (p != null && p != Pawn)
                        partner = p;
                }
                catch
                {
                }
            }

            // Owner service already has its own authorization bridge and must
            // keep using that path.
            if (partner == ownerPawn)
                return false;

            // Some RJW builds do not keep the partner in the same target slot
            // by the time GettingQuickie reaches StartJob. The job-def check
            // above is narrow enough that missing target metadata can safely
            // fail open for receiver compatibility.
            return true;
        }

        public void AuthorizeOwnerServiceReceiver(
            int durationTicks)
        {
            int now =
                Find.TickManager == null
                    ? 0
                    : Find.TickManager.TicksGame;

            if (durationTicks < 600)
                durationTicks = 600;

            ownerServiceAuthorizationUntilTick =
                now + durationTicks;
        }

        public void CancelOwnerServiceReceiverAuthorization()
        {
            ownerServiceAuthorizationUntilTick = 0;
        }

        public bool OwnerServiceReceiverAllowed(
            Job job)
        {
            if (!ownerServiceEnabled ||
                ownerPawn == null ||
                job == null ||
                job.def == null ||
                Find.TickManager == null ||
                Find.TickManager.TicksGame >
                    ownerServiceAuthorizationUntilTick)
            {
                return false;
            }

            // Deliberately narrow: only RJW's receiver-side Quickie job.
            // This does not bypass the standing policy for unrelated
            // autonomous sex jobs.
            return string.Equals(
                job.def.defName,
                "GettingQuickie",
                StringComparison.Ordinal);
        }

        public RDFPressedMovementMode MovementPolicy
        {
            get { return movementPolicy; }
            set
            {
                movementPolicy = value;

                if (movementPolicy !=
                    RDFPressedMovementMode.AssignedArea)
                {
                    RDFPressedAreaUtility.ClearArea(
                        Pawn);
                }
            }
        }

        public Color ShellColor
        {
            get
            {
                return new Color(
                    Mathf.Clamp01(shellColorR),
                    Mathf.Clamp01(shellColorG),
                    Mathf.Clamp01(shellColorB),
                    1f);
            }
        }

        public bool FoodPermission
        {
            get { return foodPermission; }
        }

        public bool SleepPermission
        {
            get { return sleepPermission; }
        }

        public bool ReliefPermission
        {
            get { return reliefPermission; }
        }

        public bool RecreationPermission
        {
            get { return recreationPermission; }
        }

        public bool SexPermission
        {
            get { return sexPermission; }
        }

        public RDFPressedPermissionRequest PendingPermissionRequest
        {
            get { return pendingPermissionRequest; }
        }

        public bool WaitingForPlayerPermissionDecision
        {
            get { return waitingForPlayerPermissionDecision; }
        }

        public bool TryGetOwnerFavoriteColor(out Color color)
        {
            color = new Color(0.95f, 0.18f, 0.55f, 1f);

            if (ownerPawn == null ||
                ownerPawn.story == null ||
                !ModsConfig.IdeologyActive)
            {
                return false;
            }

            try
            {
                ColorDef favorite = ownerPawn.story.favoriteColor;
                if (favorite == null)
                    return false;

                color = favorite.color;
                color.a = 1f;
                return true;
            }
            catch
            {
                return false;
            }
        }

        public void ApplyOwnerFavoriteColor()
        {
            Color color;
            if (TryGetOwnerFavoriteColor(out color))
            {
                SetShellColor(color);
                ownerFavoriteColorApplied = true;
            }
        }

        public void InitializeFromPawn(Pawn pawn)
        {
            if (initialized || pawn == null) return;

            initialized = true;

            // This runs inside Hediff_RDFPressedDoll.PostAdd before the
            // compatibility postfix installs the four Rubber shell sexparts.
            CaptureOriginalAnatomy(pawn);

            wasPrisonerAtPress = pawn.IsPrisoner;
            pressedAtTick = Find.TickManager == null
                ? 0
                : Find.TickManager.TicksGame;

            ownerPawn = null;
            ownerPawnThingId = -1;

            controlMode = RDFPressedControlMode.OwnerDecides;
            foodPolicy = RDFPressedPermissionMode.Free;
            sleepPolicy = RDFPressedPermissionMode.Free;
            reliefPolicy = RDFPressedPermissionMode.Free;
            recreationPolicy = RDFPressedPermissionMode.Free;
            sexPolicy = RDFPressedPermissionMode.Free;
            movementPolicy = RDFPressedMovementMode.FreeRoaming;
            sleepLocation = RDFPressedSleepLocationMode.Free;
            sleepTiming = RDFPressedSleepTimingMode.OwnDiscretion;
            ownerProfile = RDFPressedOwnerProfile.Structured;

            foodPermission = false;
            sleepPermission = false;
            reliefPermission = false;
            recreationPermission = false;
            sexPermission = false;

            shellColorR = 0.95f;
            shellColorG = 0.18f;
            shellColorB = 0.55f;

            lastOwnerDecisionTick = -999999;
            foodPermissionInUse = false;
            sleepPermissionInUse = false;
            reliefPermissionInUse = false;
            recreationPermissionInUse = false;
            sexPermissionInUse = false;
            ownerFavoriteColorApplied = false;
            pendingPermissionRequest = RDFPressedPermissionRequest.None;
            nextPermissionRequestTick = 0;
            waitingForPlayerPermissionDecision = false;
            ownerServiceEnabled = true;
            ownerServiceMode = RDFPressedOwnerServiceMode.Automatic;
            nextOwnerServiceOrderTick = 0;
            ownerServiceAuthorizationUntilTick = 0;
            thirdPartyServiceAllowed = false;

            pressedConversionMemoryGiven = true;
            RDFPressedThoughtUtility.GainConversionMemory(
                pawn,
                this);
        }

        public void SetOwner(Pawn owner)
        {
            Pawn previousOwner =
                ownerPawn;

            ownerPawn =
                owner;

            ownerPawnThingId =
                owner == null
                    ? -1
                    : owner.thingIDNumber;

            // Ownership changes invalidate all one-shot requests and runtime
            // authorizations from the previous owner.
            foodPermission = false;
            sleepPermission = false;
            reliefPermission = false;
            recreationPermission = false;
            sexPermission = false;

            foodPermissionInUse = false;
            sleepPermissionInUse = false;
            reliefPermissionInUse = false;
            recreationPermissionInUse = false;
            sexPermissionInUse = false;

            pendingPermissionRequest =
                RDFPressedPermissionRequest.None;
            waitingForPlayerPermissionDecision = false;
            nextPermissionRequestTick = 0;

            ownerServiceAuthorizationUntilTick = 0;
            nextOwnerServiceOrderTick = 0;

            if (owner != null)
            {
                controlMode =
                    RDFPressedControlMode.OwnerDecides;

                ReevaluateOwnerPolicies(
                    true);

                ApplyOwnerFavoriteColor();

                if (previousOwner != owner)
                {
                    RDFPressedThoughtUtility.GainClaimMemories(
                        owner,
                        Pawn,
                        this);
                }
            }
            else
            {
                // Unclaimed Dolls return to the established free baseline.
                controlMode =
                    RDFPressedControlMode.OwnerDecides;
                foodPolicy =
                    RDFPressedPermissionMode.Free;
                sleepPolicy =
                    RDFPressedPermissionMode.Free;
                reliefPolicy =
                    RDFPressedPermissionMode.Free;
                recreationPolicy =
                    RDFPressedPermissionMode.Free;
                sexPolicy =
                    RDFPressedPermissionMode.Free;
                movementPolicy =
                    RDFPressedMovementMode.FreeRoaming;
                sleepLocation =
                    RDFPressedSleepLocationMode.Free;
                sleepTiming =
                    RDFPressedSleepTimingMode.OwnDiscretion;

                ownerServiceEnabled = false;
                ownerServiceMode =
                    RDFPressedOwnerServiceMode.Automatic;
                thirdPartyServiceAllowed = false;

                RDFPressedAreaUtility.ClearArea(
                    Pawn);
            }
        }

        public void SetShellColor(Color color)
        {
            shellColorR = Mathf.Clamp01(color.r);
            shellColorG = Mathf.Clamp01(color.g);
            shellColorB = Mathf.Clamp01(color.b);
            ownerFavoriteColorApplied = true;

            Pawn pawn = Pawn;
            if (pawn != null)
                RDFWrappedUtility.MarkGraphicsDirty(pawn);
        }

        public void GrantFoodPermission()
        {
            foodPermission = true;
        }

        public void GrantSleepPermission()
        {
            sleepPermission = true;
        }

        public void GrantReliefPermission()
        {
            reliefPermission = true;
        }

        public void GrantRecreationPermission()
        {
            recreationPermission = true;
        }

        public void GrantSexPermission()
        {
            sexPermission = true;
        }

        public bool ConsumeFoodPermission()
        {
            if (!foodPermission) return false;
            foodPermission = false;
            return true;
        }

        public bool ConsumeSleepPermission()
        {
            if (!sleepPermission) return false;
            sleepPermission = false;
            return true;
        }

        public bool ConsumeReliefPermission()
        {
            if (!reliefPermission) return false;
            reliefPermission = false;
            return true;
        }

        public static string PermissionRequestLabel(
            RDFPressedPermissionRequest request)
        {
            if (request == RDFPressedPermissionRequest.Food)
                return "eat";

            if (request == RDFPressedPermissionRequest.Sleep)
                return "sleep";

            if (request == RDFPressedPermissionRequest.Relief)
                return "relieve itself";

            if (request == RDFPressedPermissionRequest.Recreation)
                return "recreate";

            if (request == RDFPressedPermissionRequest.Sex)
                return "satisfy its sexual need";

            return "act";
        }

        private static InteractionDef RequestInteractionDef(
            RDFPressedPermissionRequest request)
        {
            if (request == RDFPressedPermissionRequest.Food)
                return RDFWrappedDefOf.RDF_RequestFoodPermission;

            if (request == RDFPressedPermissionRequest.Sleep)
                return RDFWrappedDefOf.RDF_RequestSleepPermission;

            if (request == RDFPressedPermissionRequest.Relief)
                return RDFWrappedDefOf.RDF_RequestReliefPermission;

            if (request == RDFPressedPermissionRequest.Recreation)
                return RDFWrappedDefOf.RDF_RequestRecreationPermission;

            if (request == RDFPressedPermissionRequest.Sex)
                return RDFWrappedDefOf.RDF_RequestSexPermission;

            return null;
        }

        private static InteractionDef ResultInteractionDef(
            RDFPressedPermissionRequest request,
            bool allowed)
        {
            if (request == RDFPressedPermissionRequest.Food)
                return allowed
                    ? RDFWrappedDefOf.RDF_AllowFoodPermission
                    : RDFWrappedDefOf.RDF_DenyFoodPermission;

            if (request == RDFPressedPermissionRequest.Sleep)
                return allowed
                    ? RDFWrappedDefOf.RDF_AllowSleepPermission
                    : RDFWrappedDefOf.RDF_DenySleepPermission;

            if (request == RDFPressedPermissionRequest.Relief)
                return allowed
                    ? RDFWrappedDefOf.RDF_AllowReliefPermission
                    : RDFWrappedDefOf.RDF_DenyReliefPermission;

            if (request == RDFPressedPermissionRequest.Recreation)
                return allowed
                    ? RDFWrappedDefOf.RDF_AllowRecreationPermission
                    : RDFWrappedDefOf.RDF_DenyRecreationPermission;

            if (request == RDFPressedPermissionRequest.Sex)
                return allowed
                    ? RDFWrappedDefOf.RDF_AllowSexPermission
                    : RDFWrappedDefOf.RDF_DenySexPermission;

            return null;
        }

        private static void TrySocialInteraction(
            Pawn initiator,
            Pawn recipient,
            InteractionDef interaction)
        {
            if (initiator == null ||
                recipient == null ||
                interaction == null)
            {
                return;
            }

            bool interacted = false;

            try
            {
                if (initiator.interactions != null)
                {
                    interacted =
                        initiator.interactions.TryInteractWith(
                            recipient,
                            interaction);
                }
            }
            catch (Exception ex)
            {
                Log.Warning(
                    "[RDF Dollpress] Permission interaction " +
                    interaction.defName +
                    " failed normally: " +
                    ex.Message);
            }

            // Custom owner-request jobs can be rejected by vanilla social
            // availability/cooldown checks. The request/result must still be
            // represented in the pawn Social Log, so write the same
            // PlayLogEntry_Interaction directly if TryInteractWith did not.
            if (!interacted)
            {
                try
                {
                    if (Find.PlayLog != null)
                    {
                        Find.PlayLog.Add(
                            new PlayLogEntry_Interaction(
                                interaction,
                                initiator,
                                recipient,
                                null));
                    }
                }
                catch (Exception ex)
                {
                    Log.Warning(
                        "[RDF Dollpress] Permission PlayLog fallback failed for " +
                        interaction.defName +
                        ": " +
                        ex.Message);
                }
            }
        }

        public bool PermissionRequestCooldownActive
        {
            get
            {
                int now = Find.TickManager == null
                    ? 0
                    : Find.TickManager.TicksGame;

                return now < nextPermissionRequestTick;
            }
        }

        public bool NeedJobAllowed(
            RDFPressedPermissionRequest request,
            bool playerForced)
        {
            if (playerForced)
                return true;

            if (request == RDFPressedPermissionRequest.Food)
            {
                if (foodPolicy == RDFPressedPermissionMode.Free)
                    return true;

                if (foodPolicy == RDFPressedPermissionMode.Permission)
                    return foodPermission || foodPermissionInUse;

                return false;
            }

            if (request == RDFPressedPermissionRequest.Sleep)
            {
                if (sleepPolicy == RDFPressedPermissionMode.Free)
                    return true;

                if (sleepPolicy == RDFPressedPermissionMode.Permission)
                    return sleepPermission || sleepPermissionInUse;

                return false;
            }

            if (request == RDFPressedPermissionRequest.Relief)
            {
                if (reliefPolicy == RDFPressedPermissionMode.Free)
                    return true;

                if (reliefPolicy == RDFPressedPermissionMode.Permission)
                    return reliefPermission || reliefPermissionInUse;

                return false;
            }

            if (request == RDFPressedPermissionRequest.Recreation)
            {
                if (recreationPolicy == RDFPressedPermissionMode.Free)
                    return true;

                if (recreationPolicy == RDFPressedPermissionMode.Permission)
                    return recreationPermission || recreationPermissionInUse;

                return false;
            }

            if (request == RDFPressedPermissionRequest.Sex)
            {
                if (sexPolicy == RDFPressedPermissionMode.Free)
                    return true;

                if (sexPolicy == RDFPressedPermissionMode.Permission)
                    return sexPermission || sexPermissionInUse;

                return false;
            }

            return true;
        }

        public bool ShouldAskFor(
            RDFPressedPermissionRequest request)
        {
            if (request == RDFPressedPermissionRequest.None ||
                waitingForPlayerPermissionDecision ||
                pendingPermissionRequest != RDFPressedPermissionRequest.None ||
                PermissionRequestCooldownActive)
            {
                return false;
            }

            if (request == RDFPressedPermissionRequest.Food)
            {
                return foodPolicy ==
                    RDFPressedPermissionMode.Permission &&
                    !foodPermission &&
                    !foodPermissionInUse;
            }

            if (request == RDFPressedPermissionRequest.Sleep)
            {
                return sleepPolicy ==
                    RDFPressedPermissionMode.Permission &&
                    !sleepPermission &&
                    !sleepPermissionInUse;
            }

            if (request == RDFPressedPermissionRequest.Relief)
            {
                return reliefPolicy ==
                    RDFPressedPermissionMode.Permission &&
                    !reliefPermission &&
                    !reliefPermissionInUse;
            }

            if (request == RDFPressedPermissionRequest.Recreation)
            {
                return recreationPolicy ==
                    RDFPressedPermissionMode.Permission &&
                    !recreationPermission &&
                    !recreationPermissionInUse;
            }

            if (request == RDFPressedPermissionRequest.Sex)
            {
                return sexPolicy ==
                    RDFPressedPermissionMode.Permission &&
                    !sexPermission &&
                    !sexPermissionInUse;
            }

            return false;
        }

        public void QueuePermissionRequest(
            RDFPressedPermissionRequest request)
        {
            if (request == RDFPressedPermissionRequest.None ||
                controlMode == RDFPressedControlMode.OwnerDecides &&
                ownerPawn == null)
            {
                return;
            }

            int now = Find.TickManager == null
                ? 0
                : Find.TickManager.TicksGame;

            if (waitingForPlayerPermissionDecision ||
                pendingPermissionRequest != RDFPressedPermissionRequest.None ||
                now < nextPermissionRequestTick)
            {
                return;
            }

            pendingPermissionRequest = request;
        }

        private void GrantPermissionFor(
            RDFPressedPermissionRequest request)
        {
            if (request == RDFPressedPermissionRequest.Food)
                GrantFoodPermission();
            else if (request == RDFPressedPermissionRequest.Sleep)
                GrantSleepPermission();
            else if (request == RDFPressedPermissionRequest.Relief)
                GrantReliefPermission();
            else if (request == RDFPressedPermissionRequest.Recreation)
                GrantRecreationPermission();
            else if (request == RDFPressedPermissionRequest.Sex)
                GrantSexPermission();
        }

        private bool OwnerWouldAllow(
            RDFPressedPermissionRequest request)
        {
            Pawn doll = Pawn;
            if (ownerPawn == null || doll == null)
                return false;

            // Safety floor: owner AI will not deliberately drive a basic need
            // into an emergency through Permission mode.
            if (request == RDFPressedPermissionRequest.Food &&
                doll.needs != null &&
                doll.needs.food != null)
            {
                float level = doll.needs.food.CurLevelPercentage;
                if (level <= 0.20f) return true;
            }

            if (request == RDFPressedPermissionRequest.Sleep &&
                doll.needs != null &&
                doll.needs.rest != null)
            {
                float level = doll.needs.rest.CurLevelPercentage;
                if (level <= 0.16f) return true;
            }

            int score = 0;

            try
            {
                if (ownerPawn.relations != null)
                {
                    int opinion = ownerPawn.relations.OpinionOf(doll);
                    if (opinion >= 40) score += 2;
                    else if (opinion >= 10) score += 1;
                    else if (opinion <= -20) score -= 2;
                }
            }
            catch
            {
            }

            if (OwnerHasTrait("Kind")) score += 2;
            if (OwnerHasTrait("Psychopath")) score -= 1;
            if (OwnerHasTrait("Abrasive")) score -= 1;
            if (OwnerHasTrait("Jealous")) score -= 1;

            // The standing owner profile also influences individual requests.
            if (ownerProfile == RDFPressedOwnerProfile.Lenient) score += 1;
            if (ownerProfile == RDFPressedOwnerProfile.Controlling) score -= 1;
            if (ownerProfile == RDFPressedOwnerProfile.Strict) score -= 2;

            // Basic needs are normally granted unless the owner is distinctly
            // controlling/hostile. Relief is treated slightly more strictly.
            if (request == RDFPressedPermissionRequest.Relief)
                return score >= 0;

            if (request == RDFPressedPermissionRequest.Recreation)
                return score >= 0;

            if (request == RDFPressedPermissionRequest.Sex)
                return score >= 1;

            return score >= -1;
        }

        public void PermissionRequestReachedOwner(
            RDFPressedPermissionRequest request)
        {
            Pawn doll = Pawn;

            if (doll == null ||
                ownerPawn == null ||
                request == RDFPressedPermissionRequest.None)
            {
                CancelPermissionRequest(600);
                return;
            }

            TrySocialInteraction(
                doll,
                ownerPawn,
                RequestInteractionDef(request));

            pendingPermissionRequest = RDFPressedPermissionRequest.None;

            if (controlMode == RDFPressedControlMode.PlayerDecides)
            {
                waitingForPlayerPermissionDecision = true;

                Find.WindowStack.Add(
                    new Dialog_RDFPermissionDecision(
                        ownerPawn,
                        doll,
                        request));

                return;
            }

            bool allow = OwnerWouldAllow(request);
            ResolvePermissionDecision(request, allow, false);
        }

        private void NudgeDollAfterPermissionDecision()
        {
            Pawn doll = Pawn;

            if (doll == null ||
                doll.jobs == null ||
                doll.CurJob == null)
            {
                return;
            }

            bool forced = false;

            try
            {
                forced = doll.CurJob.playerForced;
            }
            catch
            {
                forced = false;
            }

            // Never cancel a direct player/owner order.
            if (forced)
                return;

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

        public void ResolvePermissionDecision(
            RDFPressedPermissionRequest request,
            bool allow,
            bool fromPlayer)
        {
            Pawn doll = Pawn;

            waitingForPlayerPermissionDecision = false;
            pendingPermissionRequest = RDFPressedPermissionRequest.None;

            int now = Find.TickManager == null
                ? 0
                : Find.TickManager.TicksGame;

            if (allow)
            {
                GrantPermissionFor(request);

                // Short request cooldown. Once the granted action ends, another
                // request can be made if the need becomes relevant again.
                nextPermissionRequestTick = now + 900;
            }
            else
            {
                // Denied requests wait roughly one in-game hour before asking
                // again, preventing request spam.
                nextPermissionRequestTick = now + 2500;
            }

            if (ownerPawn != null && doll != null)
            {
                RDFPressedThoughtUtility.GainPermissionMemories(
                    ownerPawn,
                    doll,
                    this,
                    request,
                    allow);

                TrySocialInteraction(
                    ownerPawn,
                    doll,
                    ResultInteractionDef(request, allow));

                if (fromPlayer)
                {
                    Messages.Message(
                        ownerPawn.LabelShortCap +
                        (allow ? " allowed " : " denied ") +
                        doll.LabelShortCap +
                        " permission to " +
                        PermissionRequestLabel(request) +
                        ".",
                        doll,
                        MessageTypeDefOf.NeutralEvent,
                        false);
                }
            }

            // Allow: immediately let the AI reconsider and take the now
            // permitted need job.
            // Deny: immediately let the ThinkTree select another allowed job
            // instead of remaining in a stale Wait/idle job.
            NudgeDollAfterPermissionDecision();
        }

        public void CancelPermissionRequest(int cooldownTicks)
        {
            pendingPermissionRequest = RDFPressedPermissionRequest.None;
            waitingForPlayerPermissionDecision = false;

            int now = Find.TickManager == null
                ? 0
                : Find.TickManager.TicksGame;

            nextPermissionRequestTick = now + cooldownTicks;
        }

        private void TryStartPermissionRequestJob(Pawn doll)
        {
            if (doll == null ||
                doll.Downed ||
                doll.jobs == null ||
                pendingPermissionRequest == RDFPressedPermissionRequest.None ||
                waitingForPlayerPermissionDecision ||
                ownerPawn == null ||
                !ownerPawn.Spawned ||
                !doll.Spawned ||
                ownerPawn.Map != doll.Map ||
                RDFWrappedDefOf.RDF_RequestPermission == null)
            {
                return;
            }

            if (doll.CurJob != null &&
                doll.CurJob.def == RDFWrappedDefOf.RDF_RequestPermission)
            {
                return;
            }

            try
            {
                if (!doll.CanReach(
                    ownerPawn,
                    PathEndMode.Touch,
                    Danger.Deadly))
                {
                    CancelPermissionRequest(900);
                    return;
                }

                Job requestJob =
                    JobMaker.MakeJob(
                        RDFWrappedDefOf.RDF_RequestPermission,
                        ownerPawn);

                requestJob.count = (int)pendingPermissionRequest;
                requestJob.playerForced = true;
                requestJob.expiryInterval = 1800;

                doll.jobs.StartJob(
                    requestJob,
                    JobCondition.InterruptForced);
            }
            catch
            {
                CancelPermissionRequest(900);
            }
        }

        private bool OwnerHasTrait(string defName)
        {
            Pawn owner = ownerPawn;
            if (owner == null ||
                owner.story == null ||
                owner.story.traits == null ||
                owner.story.traits.allTraits == null)
            {
                return false;
            }

            List<Trait> traits = owner.story.traits.allTraits;
            for (int i = 0; i < traits.Count; i++)
            {
                Trait trait = traits[i];
                if (trait != null &&
                    trait.def != null &&
                    trait.def.defName == defName)
                {
                    return true;
                }
            }

            return false;
        }

        private static int ClampOwnerProfile(int value)
        {
            if (value < 0) return 0;
            if (value > 3) return 3;
            return value;
        }

        private RDFPressedOwnerProfile DetermineOwnerProfile()
        {
            if (ownerPawn == null)
                return RDFPressedOwnerProfile.Structured;

            // Stable identity baseline. This prevents trait-neutral owners from
            // all collapsing into the same "everything Free" behavior.
            int score = Math.Abs(ownerPawn.thingIDNumber) % 4;

            if (OwnerHasTrait("Kind")) score -= 1;
            if (OwnerHasTrait("Psychopath")) score += 1;
            if (OwnerHasTrait("Abrasive")) score += 1;
            if (OwnerHasTrait("Jealous")) score += 1;

            try
            {
                if (ownerPawn.relations != null)
                {
                    int opinion = ownerPawn.relations.OpinionOf(Pawn);
                    if (opinion >= 45) score -= 1;
                    if (opinion <= -10) score += 1;
                }
            }
            catch
            {
            }

            score = ClampOwnerProfile(score);
            return (RDFPressedOwnerProfile)score;
        }

        public void ReevaluateOwnerPolicies(bool force)
        {
            if (controlMode != RDFPressedControlMode.OwnerDecides ||
                ownerPawn == null ||
                Pawn == null)
            {
                return;
            }

            int now = Find.TickManager == null
                ? 0
                : Find.TickManager.TicksGame;

            if (!force && now - lastOwnerDecisionTick < 60000)
                return;

            lastOwnerDecisionTick = now;
            ownerProfile = DetermineOwnerProfile();

            if (ownerProfile == RDFPressedOwnerProfile.Lenient)
            {
                foodPolicy = RDFPressedPermissionMode.Free;
                sleepPolicy = RDFPressedPermissionMode.Free;
                reliefPolicy = RDFPressedPermissionMode.Free;
                recreationPolicy = RDFPressedPermissionMode.Free;
                sexPolicy = RDFPressedPermissionMode.Free;
                movementPolicy = RDFPressedMovementMode.FreeRoaming;
                sleepLocation = RDFPressedSleepLocationMode.Free;
                sleepTiming = RDFPressedSleepTimingMode.OwnDiscretion;
                ownerServiceEnabled = true;
                ownerServiceMode = RDFPressedOwnerServiceMode.Automatic;
                thirdPartyServiceAllowed = true;
            }
            else if (ownerProfile == RDFPressedOwnerProfile.Structured)
            {
                foodPolicy = RDFPressedPermissionMode.Free;
                sleepPolicy = RDFPressedPermissionMode.Permission;
                reliefPolicy = RDFPressedPermissionMode.Free;
                recreationPolicy = RDFPressedPermissionMode.Permission;
                sexPolicy = RDFPressedPermissionMode.Permission;
                movementPolicy = RDFPressedMovementMode.StayNearOwner;

                int opinion = 0;
                try
                {
                    if (ownerPawn.relations != null)
                        opinion = ownerPawn.relations.OpinionOf(Pawn);
                }
                catch
                {
                }

                sleepLocation =
                    opinion >= 20
                        ? RDFPressedSleepLocationMode.OwnerBed
                        : RDFPressedSleepLocationMode.FloorBesideOwner;
                sleepTiming = RDFPressedSleepTimingMode.FollowOwnerBedtime;

                ownerServiceEnabled = true;
                ownerServiceMode = RDFPressedOwnerServiceMode.Automatic;
                thirdPartyServiceAllowed = true;
            }
            else if (ownerProfile == RDFPressedOwnerProfile.Controlling)
            {
                foodPolicy = RDFPressedPermissionMode.Permission;
                sleepPolicy = RDFPressedPermissionMode.Permission;
                reliefPolicy = RDFPressedPermissionMode.Permission;
                recreationPolicy = RDFPressedPermissionMode.Permission;
                sexPolicy = RDFPressedPermissionMode.OrderedOnly;
                movementPolicy = RDFPressedMovementMode.StayNearOwner;
                sleepLocation = RDFPressedSleepLocationMode.FloorBesideOwner;
                sleepTiming = RDFPressedSleepTimingMode.FollowOwnerBedtime;
                ownerServiceEnabled = true;
                ownerServiceMode = RDFPressedOwnerServiceMode.Automatic;
                thirdPartyServiceAllowed = false;
            }
            else
            {
                foodPolicy = RDFPressedPermissionMode.Permission;
                sleepPolicy = RDFPressedPermissionMode.Permission;
                reliefPolicy = RDFPressedPermissionMode.Permission;
                recreationPolicy = RDFPressedPermissionMode.OrderedOnly;
                sexPolicy = RDFPressedPermissionMode.OrderedOnly;
                movementPolicy = RDFPressedMovementMode.StayNearOwner;
                sleepLocation = RDFPressedSleepLocationMode.FloorBesideOwner;
                sleepTiming = RDFPressedSleepTimingMode.FollowOwnerBedtime;
                ownerServiceEnabled = true;
                ownerServiceMode = RDFPressedOwnerServiceMode.Automatic;
                thirdPartyServiceAllowed = false;
            }

            if (movementPolicy !=
                RDFPressedMovementMode.AssignedArea)
            {
                RDFPressedAreaUtility.ClearArea(
                    Pawn);
            }
        }

        private static bool JobNameHas(string defName, string token)
        {
            return !string.IsNullOrEmpty(defName) &&
                defName.IndexOf(
                    token,
                    StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsFoodJob(Job job)
        {
            if (job == null || job.def == null) return false;
            string n = job.def.defName ?? string.Empty;
            return JobNameHas(n, "Ingest") ||
                JobNameHas(n, "Eat");
        }

        private static bool IsSleepJob(Job job)
        {
            if (job == null || job.def == null) return false;
            string n = job.def.defName ?? string.Empty;
            return JobNameHas(n, "LayDown") ||
                JobNameHas(n, "Sleep");
        }

        private static bool IsReliefJob(Job job)
        {
            if (job == null || job.def == null) return false;
            string n = job.def.defName ?? string.Empty;
            return JobNameHas(n, "Toilet") ||
                JobNameHas(n, "Latrine") ||
                JobNameHas(n, "Urinate") ||
                JobNameHas(n, "Defec") ||
                JobNameHas(n, "Relieve");
        }

        private static bool IsRecreationJob(Job job)
        {
            if (job == null || job.def == null) return false;

            string n = job.def.defName ?? string.Empty;
            string driver =
                job.def.driverClass == null
                    ? string.Empty
                    : job.def.driverClass.FullName;

            return JobNameHas(n, "Joy") ||
                JobNameHas(n, "Recreation") ||
                JobNameHas(driver, "Joy") ||
                JobNameHas(driver, "Recreation");
        }

        private static bool IsSexJob(Job job)
        {
            if (job == null || job.def == null) return false;

            string n = job.def.defName ?? string.Empty;
            string driver =
                job.def.driverClass == null
                    ? string.Empty
                    : job.def.driverClass.FullName;

            bool looksSexual =
                JobNameHas(driver, "rjw") &&
                (JobNameHas(driver, "Sex") ||
                 JobNameHas(driver, "Quick") ||
                 JobNameHas(driver, "Masturb") ||
                 JobNameHas(driver, "Fap") ||
                 JobNameHas(n, "Quickie") ||
                 JobNameHas(n, "Sex") ||
                 JobNameHas(n, "Masturb") ||
                 JobNameHas(n, "Fap"));

            return looksSexual;
        }

        private static bool IsRoamingJob(Job job)
        {
            if (job == null || job.def == null) return false;
            string n = job.def.defName ?? string.Empty;
            return JobNameHas(n, "Wander") ||
                n == "Goto" ||
                n == "Wait_Wander";
        }

        private bool CurrentJobAllowedByPermission(
            RDFPressedPermissionMode policy,
            ref bool permission,
            ref bool permissionInUse,
            bool currentMatches,
            bool playerForced)
        {
            if (!currentMatches)
            {
                // If the permitted job has now ended, clear only the
                // "in use" latch. Do NOT clear a grant which has not started yet.
                if (permissionInUse)
                    permissionInUse = false;

                return true;
            }

            if (playerForced)
                return true;

            if (policy == RDFPressedPermissionMode.Free)
                return true;

            if (policy == RDFPressedPermissionMode.OrderedOnly)
                return false;

            if (permissionInUse)
                return true;

            if (permission)
            {
                // Consume the one-shot grant only when the matching job really
                // starts, then keep it valid for the whole current job.
                permission = false;
                permissionInUse = true;
                return true;
            }

            return false;
        }

        private void FinishBlockedJob(Pawn doll)
        {
            if (doll == null || doll.jobs == null)
                return;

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

        private void EnforceLivePolicies(Pawn doll)
        {
            if (doll == null ||
                doll.Downed ||
                !IsClaimed ||
                doll.jobs == null)
            {
                return;
            }

            Job job = doll.CurJob;
            if (job == null)
                return;

            bool forced = false;
            try
            {
                forced = job.playerForced;
            }
            catch
            {
                forced = false;
            }

            bool foodNow = IsFoodJob(job);
            bool sleepNow = IsSleepJob(job);
            bool reliefNow = IsReliefJob(job);
            bool recreationNow = IsRecreationJob(job);
            bool sexNow = IsSexJob(job);

            bool allowFood = CurrentJobAllowedByPermission(
                foodPolicy,
                ref foodPermission,
                ref foodPermissionInUse,
                foodNow,
                forced);

            bool allowSleep = CurrentJobAllowedByPermission(
                sleepPolicy,
                ref sleepPermission,
                ref sleepPermissionInUse,
                sleepNow,
                forced);

            bool allowRelief = CurrentJobAllowedByPermission(
                reliefPolicy,
                ref reliefPermission,
                ref reliefPermissionInUse,
                reliefNow,
                forced);

            bool allowRecreation = CurrentJobAllowedByPermission(
                recreationPolicy,
                ref recreationPermission,
                ref recreationPermissionInUse,
                recreationNow,
                forced);

            bool ownerServiceReceiverNow =
                sexNow &&
                OwnerServiceReceiverAllowed(job);

            bool thirdPartyServiceReceiverNow =
                sexNow &&
                ThirdPartyServiceReceiverAllowed(job);

            bool allowSex =
                ownerServiceReceiverNow ||
                thirdPartyServiceReceiverNow ||
                CurrentJobAllowedByPermission(
                    sexPolicy,
                    ref sexPermission,
                    ref sexPermissionInUse,
                    sexNow,
                    forced);

            if (thirdPartyServiceReceiverNow)
            {
                Log.Message(
                    "[RDF Dollpress] third-party service receiver retained by live policy: " +
                    job.def.defName +
                    " for " +
                    doll.LabelShort +
                    ".");
            }

            if (foodNow && !allowFood)
            {
                if (foodPolicy == RDFPressedPermissionMode.Permission)
                    QueuePermissionRequest(RDFPressedPermissionRequest.Food);

                FinishBlockedJob(doll);
                return;
            }

            if (sleepNow && !allowSleep)
            {
                if (sleepPolicy == RDFPressedPermissionMode.Permission)
                    QueuePermissionRequest(RDFPressedPermissionRequest.Sleep);

                FinishBlockedJob(doll);
                return;
            }

            if (reliefNow && !allowRelief)
            {
                if (reliefPolicy == RDFPressedPermissionMode.Permission)
                    QueuePermissionRequest(RDFPressedPermissionRequest.Relief);

                FinishBlockedJob(doll);
                return;
            }

            if (recreationNow && !allowRecreation)
            {
                if (recreationPolicy == RDFPressedPermissionMode.Permission)
                    QueuePermissionRequest(RDFPressedPermissionRequest.Recreation);

                FinishBlockedJob(doll);
                return;
            }

            if (sexNow && !allowSex)
            {
                if (sexPolicy == RDFPressedPermissionMode.Permission)
                    QueuePermissionRequest(RDFPressedPermissionRequest.Sex);

                FinishBlockedJob(doll);
                return;
            }

            if (movementPolicy == RDFPressedMovementMode.OrderedOnly &&
                IsRoamingJob(job) &&
                !forced)
            {
                FinishBlockedJob(doll);
            }
        }

        private void EnforceStayNearOwner(Pawn doll)
        {
            if (movementPolicy != RDFPressedMovementMode.StayNearOwner ||
                doll == null ||
                doll.Downed ||
                ownerPawn == null ||
                !ownerPawn.Spawned ||
                !doll.Spawned ||
                ownerPawn.Map != doll.Map)
            {
                return;
            }

            // 7-cell leash. This is intentionally much more visible than b1a.
            if (doll.Position.DistanceToSquared(ownerPawn.Position) <= 49)
                return;

            Job current = doll.CurJob;
            bool forced = false;

            try
            {
                forced = current != null && current.playerForced;
            }
            catch
            {
                forced = false;
            }

            // A direct player/owner order always wins.
            if (forced)
                return;

            // Do not interrupt currently permitted bodily self-care.
            if (IsFoodJob(current) ||
                IsSleepJob(current) ||
                IsReliefJob(current) ||
                IsSexJob(current))
            {
                return;
            }

            JobDef gotoDef =
                DefDatabase<JobDef>.GetNamedSilentFail("Goto");

            if (gotoDef == null || doll.jobs == null)
                return;

            try
            {
                Job follow =
                    JobMaker.MakeJob(
                        gotoDef,
                        ownerPawn.Position);

                follow.playerForced = true;
                follow.expiryInterval = 450;

                doll.jobs.StartJob(
                    follow,
                    JobCondition.InterruptForced);
            }
            catch
            {
            }
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);

            Pawn doll = Pawn;
            if (doll == null || doll.Dead)
                return;

            // Pressed shells suppress violent/Aggro mental states. This also
            // cleans up an already-running violent break when an old save is
            // loaded with one active.
            RDFPressedSafetyUtility.EnforceNonViolentMentalState(doll);

            // v0.3c1a migration: existing Pressed Dolls from older builds get
            // the conversion memory exactly once.
            if (!originalAnatomyCaptured)
            {
                // Older saves already contain the four Rubber parts. The
                // compatibility scanner explicitly ignores RDF_Rubber* defs,
                // so this reconstructs the enclosed body's anatomy rather
                // than accidentally recording the shell.
                CaptureOriginalAnatomy(doll);
            }

            if (!pressedConversionMemoryGiven)
            {
                pressedConversionMemoryGiven = true;
                RDFPressedThoughtUtility.GainConversionMemory(
                    doll,
                    this);
            }

            if (controlMode == RDFPressedControlMode.OwnerDecides)
            {
                ReevaluateOwnerPolicies(false);
            }

            // Real Permission mode: queued requests are converted into a
            // dedicated walk-to-owner social request job.
            if (Find.TickManager != null &&
                (Find.TickManager.TicksGame + doll.thingIDNumber) % 45 == 0)
            {
                TryStartPermissionRequestJob(doll);
            }

            // b1b: enforce the selected rules against the actual current job
            // as a second, reliable layer independent of Harmony StartJob hooks.
            if (Find.TickManager != null &&
                (Find.TickManager.TicksGame + doll.thingIDNumber) % 30 == 0)
            {
                EnforceLivePolicies(doll);
            }

            if (Find.TickManager != null &&
                (Find.TickManager.TicksGame + doll.thingIDNumber) % 120 == 0)
            {
                EnforceStayNearOwner(doll);
            }

            // Owner-initiated RJW service command. No Eat/Sleep direct commands:
            // this is specifically tied to the owner's own RJW Need_Sex.
            if (ownerServiceEnabled &&
                ownerPawn != null &&
                Find.TickManager != null &&
                Find.TickManager.TicksGame >= nextOwnerServiceOrderTick &&
                (Find.TickManager.TicksGame + doll.thingIDNumber) % 250 == 0)
            {
                float sexNeedLevel;

                if (RDFPressedRJWBridge.TryGetSexNeedLevel(
                        ownerPawn,
                        out sexNeedLevel) &&
                    sexNeedLevel <= 0.25f)
                {
                    bool started =
                        RDFPressedRJWBridge.TryIssueOwnerServiceOrder(
                            ownerPawn,
                            doll,
                            ownerServiceMode);

                    nextOwnerServiceOrderTick =
                        Find.TickManager.TicksGame +
                        (started ? 5000 : 900);
                }
            }

            // Existing b1a saves get the owner's favorite color on first tick.
            if (ownerPawn != null &&
                controlMode == RDFPressedControlMode.OwnerDecides &&
                !ownerFavoriteColorApplied)
            {
                ApplyOwnerFavoriteColor();
            }
        }

        public override void CompExposeData()
        {
            base.CompExposeData();

            Scribe_Values.Look(
                ref initialized,
                "rdfPressedInitialized",
                false);

            Scribe_Values.Look(
                ref wasPrisonerAtPress,
                "rdfPressedWasPrisonerAtPress",
                false);

            Scribe_Values.Look(
                ref pressedAtTick,
                "rdfPressedAtTick",
                0);

            Scribe_Values.Look(
                ref pressedConversionMemoryGiven,
                "rdfPressedConversionMemoryGiven",
                false);

            Scribe_Values.Look(
                ref originalAnatomyCaptured,
                "rdfPressedOriginalAnatomyCaptured",
                false);

            Scribe_Values.Look(
                ref originalGender,
                "rdfPressedOriginalGender",
                0);

            Scribe_Values.Look(
                ref originalHadPenis,
                "rdfPressedOriginalHadPenis",
                false);

            Scribe_Values.Look(
                ref originalHadVagina,
                "rdfPressedOriginalHadVagina",
                false);

            Scribe_Values.Look(
                ref originalHadAnus,
                "rdfPressedOriginalHadAnus",
                false);

            Scribe_Values.Look(
                ref originalHadBreasts,
                "rdfPressedOriginalHadBreasts",
                false);

            Scribe_Values.Look(
                ref originalPenisSize,
                "rdfPressedOriginalPenisSize",
                0f);

            Scribe_Values.Look(
                ref originalVaginaSize,
                "rdfPressedOriginalVaginaSize",
                0f);

            Scribe_Values.Look(
                ref originalAnusSize,
                "rdfPressedOriginalAnusSize",
                0f);

            Scribe_Values.Look(
                ref originalBreastSize,
                "rdfPressedOriginalBreastSize",
                0f);

            Scribe_Values.Look(
                ref rubberVaginaUses,
                "rdfPressedRubberVaginaUses",
                0);

            Scribe_Values.Look(
                ref rubberAnusUses,
                "rdfPressedRubberAnusUses",
                0);

            Scribe_Values.Look(
                ref rubberCockUses,
                "rdfPressedRubberCockUses",
                0);

            Scribe_Values.Look(
                ref rubberBreastUses,
                "rdfPressedRubberBreastUses",
                0);

            Scribe_Values.Look(
                ref resolvedSexEvents,
                "rdfPressedResolvedSexEvents",
                0);

            Scribe_Values.Look(
                ref ownerPawnThingId,
                "rdfPressedOwnerPawnThingId",
                -1);

            Scribe_References.Look(
                ref ownerPawn,
                "rdfPressedOwnerPawn");

            Scribe_Values.Look(
                ref controlMode,
                "rdfPressedControlMode",
                RDFPressedControlMode.OwnerDecides);

            Scribe_Values.Look(
                ref foodPolicy,
                "rdfPressedFoodPolicy",
                RDFPressedPermissionMode.Free);

            Scribe_Values.Look(
                ref sleepPolicy,
                "rdfPressedSleepPolicy",
                RDFPressedPermissionMode.Free);

            Scribe_Values.Look(
                ref reliefPolicy,
                "rdfPressedReliefPolicy",
                RDFPressedPermissionMode.Free);

            Scribe_Values.Look(
                ref recreationPolicy,
                "rdfPressedRecreationPolicy",
                RDFPressedPermissionMode.Free);

            Scribe_Values.Look(
                ref sexPolicy,
                "rdfPressedSexPolicy",
                RDFPressedPermissionMode.Free);

            Scribe_Values.Look(
                ref sleepLocation,
                "rdfPressedSleepLocation",
                RDFPressedSleepLocationMode.Free);

            Scribe_Values.Look(
                ref sleepTiming,
                "rdfPressedSleepTiming",
                RDFPressedSleepTimingMode.OwnDiscretion);

            Scribe_Values.Look(
                ref ownerProfile,
                "rdfPressedOwnerProfile",
                RDFPressedOwnerProfile.Structured);

            Scribe_Values.Look(
                ref movementPolicy,
                "rdfPressedMovementPolicy",
                RDFPressedMovementMode.FreeRoaming);

            Scribe_Values.Look(
                ref foodPermission,
                "rdfPressedFoodPermission",
                false);

            Scribe_Values.Look(
                ref sleepPermission,
                "rdfPressedSleepPermission",
                false);

            Scribe_Values.Look(
                ref reliefPermission,
                "rdfPressedReliefPermission",
                false);

            Scribe_Values.Look(
                ref recreationPermission,
                "rdfPressedRecreationPermission",
                false);

            Scribe_Values.Look(
                ref sexPermission,
                "rdfPressedSexPermission",
                false);

            Scribe_Values.Look(
                ref ownerServiceEnabled,
                "rdfPressedOwnerServiceEnabled",
                true);

            Scribe_Values.Look(
                ref ownerServiceMode,
                "rdfPressedOwnerServiceMode",
                RDFPressedOwnerServiceMode.Automatic);

            Scribe_Values.Look(
                ref thirdPartyServiceAllowed,
                "rdfPressedThirdPartyServiceAllowed",
                false);

            Scribe_Values.Look(
                ref nextOwnerServiceOrderTick,
                "rdfPressedNextOwnerServiceOrderTick",
                0);

            Scribe_Values.Look(
                ref shellColorR,
                "rdfPressedShellColorR",
                0.95f);

            Scribe_Values.Look(
                ref shellColorG,
                "rdfPressedShellColorG",
                0.18f);

            Scribe_Values.Look(
                ref shellColorB,
                "rdfPressedShellColorB",
                0.55f);

            Scribe_Values.Look(
                ref lastOwnerDecisionTick,
                "rdfPressedLastOwnerDecisionTick",
                -999999);

            Scribe_Values.Look(
                ref ownerFavoriteColorApplied,
                "rdfPressedOwnerFavoriteColorApplied",
                false);

            Scribe_Values.Look(
                ref pendingPermissionRequest,
                "rdfPressedPendingPermissionRequest",
                RDFPressedPermissionRequest.None);

            Scribe_Values.Look(
                ref nextPermissionRequestTick,
                "rdfPressedNextPermissionRequestTick",
                0);

            Scribe_Values.Look(
                ref waitingForPlayerPermissionDecision,
                "rdfPressedWaitingForPlayerPermissionDecision",
                false);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                ownerPawnThingId =
                    ownerPawn == null
                        ? -1
                        : ownerPawn.thingIDNumber;
            }
        }
    }

    public class Hediff_RDFPressedDoll : HediffWithComps
    {
        public override void PostAdd(DamageInfo? dinfo)
        {
            base.PostAdd(dinfo);

            RDFWrappedUtility.DropNormalGear(pawn);

            HediffComp_RDFPressedDollData data =
                this.TryGetComp<HediffComp_RDFPressedDollData>();
            if (data != null)
                data.InitializeFromPawn(pawn);

            RDFWrappedUtility.MarkGraphicsDirty(pawn);
        }

        public override void PostRemoved()
        {
            // No gameplay system in RDF removes this Hediff. This only keeps
            // DevMode/save editing from leaving stale graphics.
            RDFWrappedUtility.MarkGraphicsDirty(pawn);
            base.PostRemoved();
        }
    }

    [StaticConstructorOnStartup]

    public class PawnRenderNode_RDFPressedDollShell : PawnRenderNode
    {
        private static Graphic shellGraphic;
        private static readonly Dictionary<int, Graphic> tintedGraphics =
            new Dictionary<int, Graphic>();

        private static readonly Vector2 RuntimeDrawSize =
            new Vector2(1.12f, 1.38f);

        private static readonly Color DefaultShellColor =
            new Color(0.95f, 0.18f, 0.55f, 1f);

        public PawnRenderNode_RDFPressedDollShell(
            Pawn pawn,
            PawnRenderNodeProperties props,
            PawnRenderTree tree)
            : base(pawn, props, tree)
        {
        }

        private static bool IsDefaultColor(Color c)
        {
            return Mathf.Abs(c.r - DefaultShellColor.r) < 0.01f &&
                Mathf.Abs(c.g - DefaultShellColor.g) < 0.01f &&
                Mathf.Abs(c.b - DefaultShellColor.b) < 0.01f;
        }

        private static int ColorKey(Color color)
        {
            int r = Mathf.Clamp(
                Mathf.RoundToInt(color.r * 255f),
                0,
                255);
            int g = Mathf.Clamp(
                Mathf.RoundToInt(color.g * 255f),
                0,
                255);
            int b = Mathf.Clamp(
                Mathf.RoundToInt(color.b * 255f),
                0,
                255);

            return r | (g << 8) | (b << 16);
        }

        public override Graphic GraphicFor(Pawn pawn)
        {
            if (!RDFWrappedUtility.IsPressedDoll(pawn))
                return null;

            HediffComp_RDFPressedDollData data =
                RDFWrappedUtility.GetPressedDollData(pawn);

            Color color =
                data == null
                    ? DefaultShellColor
                    : data.ShellColor;

            // Exact approved A7 art remains untouched for default RDF pink.
            if (IsDefaultColor(color))
            {
                if (shellGraphic == null)
                {
                    shellGraphic = GraphicDatabase.Get<Graphic_Multi>(
                        "RDF/DollPress/Pressed/A7/RDFPressedShell",
                        ShaderDatabase.Cutout,
                        RuntimeDrawSize,
                        Color.white);
                }

                return base.primaryGraphic = shellGraphic;
            }

            int key = ColorKey(color);
            Graphic tinted;

            if (!tintedGraphics.TryGetValue(key, out tinted))
            {
                tinted = GraphicDatabase.Get<Graphic_Multi>(
                    "RDF/DollPress/Pressed/A7Tint/RDFPressedShell",
                    ShaderDatabase.Cutout,
                    RuntimeDrawSize,
                    color);

                tintedGraphics[key] = tinted;
            }

            return base.primaryGraphic = tinted;
        }

        protected override IEnumerable<Graphic> GraphicsFor(Pawn pawn)
        {
            Graphic graphic = GraphicFor(pawn);
            if (graphic == null) yield break;
            yield return graphic;
        }
    }

    public class JobDriver_RDFRequestPermission : JobDriver
    {
        private Pawn Owner
        {
            get { return job.GetTarget(TargetIndex.A).Pawn; }
        }

        private RDFPressedPermissionRequest RequestType
        {
            get
            {
                int raw = job.count;

                if (raw < (int)RDFPressedPermissionRequest.Food ||
                    raw > (int)RDFPressedPermissionRequest.Sex)
                {
                    return RDFPressedPermissionRequest.None;
                }

                return (RDFPressedPermissionRequest)raw;
            }
        }

        public override bool TryMakePreToilReservations(
            bool errorOnFailed)
        {
            // The owner is a social target, not a reserved work target.
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);

            this.FailOn(delegate
            {
                return Owner == null ||
                    Owner.Dead ||
                    Owner.Downed ||
                    !RDFWrappedUtility.IsPressedDoll(pawn);
            });

            yield return Toils_Goto.GotoThing(
                TargetIndex.A,
                PathEndMode.Touch);

            Toil ask =
                Toils_General.Wait(
                    90,
                    TargetIndex.A);

            ask.socialMode =
                RandomSocialMode.SuperActive;

            ask.tickAction = delegate
            {
                if (Owner != null)
                {
                    pawn.rotationTracker.FaceTarget(Owner);

                    if (Owner.rotationTracker != null)
                        Owner.rotationTracker.FaceTarget(pawn);
                }
            };

            yield return ask;

            Toil finish =
                ToilMaker.MakeToil(
                    "RDF_FinishPermissionRequest");

            finish.initAction = delegate
            {
                HediffComp_RDFPressedDollData data =
                    RDFWrappedUtility.GetPressedDollData(pawn);

                if (data == null)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }

                data.PermissionRequestReachedOwner(
                    RequestType);
            };

            finish.socialMode =
                RandomSocialMode.SuperActive;

            finish.defaultCompleteMode =
                ToilCompleteMode.Instant;

            yield return finish;
        }
    }


    public class JobDriver_RDFWrapPawn : JobDriver
    {
        private int waitStartTick;

        private Pawn TargetPawn
        {
            get { return job.GetTarget(TargetIndex.A).Pawn; }
        }

        private Thing Spot
        {
            get { return job.GetTarget(TargetIndex.B).Thing; }
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.GetTarget(TargetIndex.A), job, 1, -1, null, errorOnFailed)
                && pawn.Reserve(job.GetTarget(TargetIndex.B), job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOnDespawnedOrNull(TargetIndex.B);
            this.FailOn(delegate { return TargetPawn == null || !RDFWrappedUtility.CanWrapTarget(TargetPawn); });

            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.Touch);

            Toil waitForTarget = ToilMaker.MakeToil("RDF_WaitForTargetAtWrappingSpot");
            waitForTarget.initAction = delegate
            {
                waitStartTick = Find.TickManager.TicksGame;
            };
            waitForTarget.tickAction = delegate
            {
                Pawn target = TargetPawn;
                Thing spot = Spot;
                if (target == null || spot == null)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }

                pawn.rotationTracker.FaceTarget(target);

                if (target.Position == spot.Position)
                {
                    ReadyForNextToil();
                    return;
                }

                if (Find.TickManager.TicksGame - waitStartTick > 1200)
                    EndJobWith(JobCondition.Incompletable);
            };
            waitForTarget.defaultCompleteMode = ToilCompleteMode.Never;
            yield return waitForTarget;

            Toil wrapping = Toils_General.Wait(RDFWrappedUtility.WrapTicks, TargetIndex.A);
            wrapping.WithProgressBarToilDelay(TargetIndex.A, false, -0.5f);
            yield return wrapping;

            Toil finish = ToilMaker.MakeToil("RDF_FinishWrapping");
            finish.initAction = delegate
            {
                Pawn target = TargetPawn;
                if (target == null || !RDFWrappedUtility.ApplyWrapped(target, true))
                    EndJobWith(JobCondition.Incompletable);
            };
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return finish;
        }
    }

    public class JobDriver_RDFWaitForWrapping : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);

            Toil wait = ToilMaker.MakeToil("RDF_TargetWaitForWrapping");
            wait.tickAction = delegate
            {
                if (RDFWrappedUtility.IsWrapped(pawn))
                {
                    pawn.jobs.EndCurrentJob(JobCondition.Succeeded);
                    return;
                }

                Pawn wrapper = job.GetTarget(TargetIndex.B).Pawn;
                if (wrapper == null || wrapper.Dead || wrapper.CurJob == null || wrapper.CurJob.def != RDFWrappedDefOf.RDF_WrapPawn)
                    pawn.jobs.EndCurrentJob(JobCondition.Incompletable);
            };
            wait.defaultCompleteMode = ToilCompleteMode.Never;
            yield return wait;
        }
    }

    public class JobDriver_RDFUnwrapPawn : JobDriver
    {
        private Pawn TargetPawn
        {
            get { return job.GetTarget(TargetIndex.A).Pawn; }
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.GetTarget(TargetIndex.A), job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(delegate { return TargetPawn == null || !RDFWrappedUtility.IsWrapped(TargetPawn); });

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil unwrapping = Toils_General.Wait(RDFWrappedUtility.UnwrapTicks, TargetIndex.A);
            unwrapping.WithProgressBarToilDelay(TargetIndex.A, false, -0.5f);
            yield return unwrapping;

            Toil finish = ToilMaker.MakeToil("RDF_FinishUnwrapping");
            finish.initAction = delegate
            {
                Pawn target = TargetPawn;
                if (target == null || !RDFWrappedUtility.RemoveWrapped(target, true))
                    EndJobWith(JobCondition.Incompletable);
            };
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return finish;
        }
    }

    public class JobDriver_RDFWaitForUnwrapping : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);

            Toil wait = ToilMaker.MakeToil("RDF_TargetWaitForUnwrapping");
            wait.tickAction = delegate
            {
                if (!RDFWrappedUtility.IsWrapped(pawn))
                {
                    pawn.jobs.EndCurrentJob(JobCondition.Succeeded);
                    return;
                }

                Pawn wrapper = job.GetTarget(TargetIndex.B).Pawn;
                if (wrapper == null || wrapper.Dead || wrapper.CurJob == null || wrapper.CurJob.def != RDFWrappedDefOf.RDF_UnwrapPawn)
                    pawn.jobs.EndCurrentJob(JobCondition.Incompletable);
            };
            wait.defaultCompleteMode = ToilCompleteMode.Never;
            yield return wait;
        }
    }


    // RimWorld 1.6 native right-click menu integration.
    // 1.6 discovers FloatMenuOptionProvider subclasses automatically.
    public class FloatMenuOptionProvider_RDFWrapped : FloatMenuOptionProvider
    {
        protected override bool Drafted
        {
            get { return true; }
        }

        protected override bool Undrafted
        {
            get { return true; }
        }

        protected override bool Multiselect
        {
            get { return false; }
        }

        public override bool SelectedPawnValid(Pawn pawn, FloatMenuContext context)
        {
            return base.SelectedPawnValid(pawn, context) && RDFWrappedUtility.CanActAsWrapper(pawn);
        }

        public override IEnumerable<FloatMenuOption> GetOptionsFor(Thing clickedThing, FloatMenuContext context)
        {
            if (clickedThing == null || clickedThing.def != RDFWrappedDefOf.RDF_WrappingSpot)
                yield break;

            Pawn wrapper = context.FirstSelectedPawn;
            if (!RDFWrappedUtility.CanActAsWrapper(wrapper))
                yield break;

            List<Pawn> candidates = RDFWrappedUtility.WrappablePawnsFor(wrapper, clickedThing);

            if (candidates.Count == 0)
            {
                yield return new FloatMenuOption(
                    "RDF: No eligible colonist or prisoner can be wrapped here.",
                    null);
                yield break;
            }

            for (int i = 0; i < candidates.Count; i++)
            {
                Pawn localTarget = candidates[i];

                if (!wrapper.CanReserveAndReach(clickedThing, PathEndMode.Touch, Danger.Deadly))
                {
                    yield return new FloatMenuOption(
                        "RDF: Wrap " + localTarget.LabelShortCap + " (cannot reach wrapping spot)",
                        null);
                    continue;
                }

                if (!wrapper.CanReserveAndReach(localTarget, PathEndMode.Touch, Danger.Deadly))
                {
                    yield return new FloatMenuOption(
                        "RDF: Wrap " + localTarget.LabelShortCap + " (cannot reach target)",
                        null);
                    continue;
                }

                yield return FloatMenuUtility.DecoratePrioritizedTask(
                    new FloatMenuOption(
                        "RDF: Wrap " + localTarget.LabelShortCap,
                        delegate
                        {
                            RDFWrappedUtility.StartWrapJobs(wrapper, localTarget, clickedThing);
                        },
                        MenuOptionPriority.High),
                    wrapper,
                    clickedThing,
                    "ReservedBy");
            }
        }

        public override IEnumerable<FloatMenuOption> GetOptionsFor(Pawn clickedPawn, FloatMenuContext context)
        {
            if (clickedPawn == null || !RDFWrappedUtility.IsWrapped(clickedPawn))
                yield break;

            Pawn wrapper = context.FirstSelectedPawn;
            if (!RDFWrappedUtility.CanActAsWrapper(wrapper))
                yield break;

            // Normal gameplay deliberately requires another colonist.
            if (wrapper == clickedPawn)
                yield break;

            if (!wrapper.CanReserveAndReach(clickedPawn, PathEndMode.Touch, Danger.Deadly))
            {
                yield return new FloatMenuOption(
                    "RDF: Unwrap " + clickedPawn.LabelShortCap + " (cannot reach/reserve)",
                    null);
                yield break;
            }

            Pawn localTarget = clickedPawn;
            yield return FloatMenuUtility.DecoratePrioritizedTask(
                new FloatMenuOption(
                    "RDF: Unwrap " + localTarget.LabelShortCap,
                    delegate
                    {
                        RDFWrappedUtility.StartUnwrapJobs(wrapper, localTarget);
                    },
                    MenuOptionPriority.High),
                wrapper,
                localTarget,
                "ReservedBy");
        }
    }


    internal static class RDFPressedRJWBridge
    {
        private static bool warnedMissingQuickie;

        internal static bool IsAvailable
        {
            get
            {
                return AccessTools.TypeByName("rjw.Need_Sex") != null;
            }
        }

        internal static bool TryGetSexNeedLevel(
            Pawn pawn,
            out float level)
        {
            level = 1f;

            if (pawn == null ||
                pawn.needs == null ||
                pawn.needs.AllNeeds == null)
            {
                return false;
            }

            foreach (Need need in pawn.needs.AllNeeds)
            {
                if (need == null)
                    continue;

                Type t = need.GetType();
                string fullName =
                    t == null
                        ? string.Empty
                        : t.FullName;

                string name =
                    t == null
                        ? string.Empty
                        : t.Name;

                if (string.Equals(
                        fullName,
                        "rjw.Need_Sex",
                        StringComparison.Ordinal) ||
                    string.Equals(
                        name,
                        "Need_Sex",
                        StringComparison.Ordinal))
                {
                    level = need.CurLevelPercentage;
                    return true;
                }
            }

            return false;
        }

        private static JobDef FindQuickieJobDef()
        {
            JobDef exact =
                DefDatabase<JobDef>.GetNamedSilentFail(
                    "Quickie");

            if (exact != null)
                return exact;

            foreach (JobDef def in DefDatabase<JobDef>.AllDefs)
            {
                if (def == null)
                    continue;

                string driver =
                    def.driverClass == null
                        ? string.Empty
                        : def.driverClass.FullName;

                if (driver.IndexOf(
                        "rjw.JobDriver_SexQuick",
                        StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return def;
                }
            }

            return null;
        }

        private static bool BusyWithSex(Pawn pawn)
        {
            if (pawn == null ||
                pawn.jobs == null ||
                pawn.jobs.curDriver == null)
            {
                return false;
            }

            string n =
                pawn.jobs.curDriver.GetType().FullName;

            return !string.IsNullOrEmpty(n) &&
                n.IndexOf(
                    "rjw.JobDriver_Sex",
                    StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool HasPlayerForcedJob(Pawn pawn)
        {
            if (pawn == null || pawn.CurJob == null)
                return false;

            try
            {
                return pawn.CurJob.playerForced;
            }
            catch
            {
                return false;
            }
        }

        private static bool IsOwnerSleeping(Pawn owner)
        {
            if (owner == null)
                return false;

            try
            {
                if (owner.InBed())
                    return true;
            }
            catch
            {
            }

            return RDFPressedSleepSyncUtility.OwnerIsSleeping(
                owner);
        }

        private static RDFPressedOwnerServiceMode ResolveAutomaticMode(
            Pawn owner)
        {
            // If the owner has penetrating anatomy, let the owner be the
            // initiator. Otherwise a vagina-bearing owner is serviced by the
            // Doll's Rubber Cock. RJW still chooses the real interaction.
            if (RDFPressedRJWCompatUtility.HasMaleBits(owner))
                return RDFPressedOwnerServiceMode.OwnerUsesDoll;

            if (RDFPressedRJWCompatUtility.HasVagina(owner))
                return RDFPressedOwnerServiceMode.DollUsesOwner;

            return RDFPressedOwnerServiceMode.OwnerUsesDoll;
        }

        private static bool StartQuickie(
            JobDef quickie,
            Pawn initiator,
            Pawn partner)
        {
            if (quickie == null ||
                initiator == null ||
                partner == null ||
                initiator.jobs == null ||
                partner.jobs == null)
            {
                return false;
            }

            try
            {
                if (!initiator.CanReach(
                    partner,
                    PathEndMode.Touch,
                    Danger.Deadly))
                {
                    return false;
                }
            }
            catch
            {
                return false;
            }

            // Automatic owner service must never overwrite a direct command
            // given to the actual initiator.
            if (HasPlayerForcedJob(initiator))
                return false;

            try
            {
                Job partnerJob = partner.CurJob;

                if (partnerJob != null &&
                    !partnerJob.playerForced)
                {
                    partner.jobs.EndCurrentJob(
                        JobCondition.InterruptForced,
                        true,
                        true);
                }

                Job service =
                    JobMaker.MakeJob(
                        quickie,
                        partner);

                // This represents a direct order from the owner. On a Doll
                // initiator this deliberately passes OrderedOnly/Permission
                // policy gates.
                service.playerForced = true;
                service.expiryInterval = 2500;

                initiator.jobs.StartJob(
                    service,
                    JobCondition.InterruptForced);

                return true;
            }
            catch (Exception ex)
            {
                Log.Warning(
                    "[RDF Dollpress] RJW owner service start failed: " +
                    ex.Message);
                return false;
            }
        }

        internal static bool TryIssueOwnerServiceOrder(
            Pawn owner,
            Pawn doll,
            RDFPressedOwnerServiceMode requestedMode)
        {
            if (!IsAvailable ||
                owner == null ||
                doll == null ||
                owner.Dead ||
                doll.Dead ||
                owner.Downed ||
                doll.Downed ||
                !owner.Spawned ||
                !doll.Spawned ||
                owner.Map != doll.Map ||
                owner.jobs == null ||
                doll.jobs == null ||
                BusyWithSex(owner) ||
                BusyWithSex(doll))
            {
                return false;
            }

            if (owner.Drafted ||
                owner.InMentalState ||
                IsOwnerSleeping(owner))
            {
                return false;
            }

            // The service system now depends on the Pressed Doll's exterior
            // anatomy, not on the original body inside the shell.
            if (!RDFPressedShellAnatomyUtility.EnsureShellAnatomy(
                    doll))
            {
                return false;
            }

            JobDef quickie =
                FindQuickieJobDef();

            if (quickie == null)
            {
                if (!warnedMissingQuickie)
                {
                    warnedMissingQuickie = true;
                    Log.Warning(
                        "[RDF Dollpress] RJW Need_Sex was detected, but no Quickie / JobDriver_SexQuick JobDef was found. Owner service order is disabled for this RJW build.");
                }

                return false;
            }

            RDFPressedOwnerServiceMode mode =
                requestedMode;

            if (mode == RDFPressedOwnerServiceMode.Automatic)
                mode = ResolveAutomaticMode(owner);

            Pawn initiator =
                mode == RDFPressedOwnerServiceMode.DollUsesOwner
                    ? doll
                    : owner;

            Pawn partner =
                initiator == doll
                    ? owner
                    : doll;

            // RJW's JobDriver_SexQuick later creates a separate
            // GettingQuickie job on the receiver. If the Doll is the receiver,
            // pre-authorize exactly that companion job so RDF's own sex-policy
            // gate does not mistake an owner command for autonomous sex.
            HediffComp_RDFPressedDollData dollData =
                RDFWrappedUtility.GetPressedDollData(doll);

            if (dollData != null)
                dollData.AuthorizeOwnerServiceReceiver(12000);

            bool started =
                StartQuickie(
                    quickie,
                    initiator,
                    partner);

            if (!started &&
                dollData != null)
            {
                // Expire immediately after a failed initiator start.
                dollData.CancelOwnerServiceReceiverAuthorization();
            }

            if (started)
            {
                Log.Message(
                    "[RDF Dollpress] Owner service started: owner=" +
                    owner.LabelShortCap +
                    ", doll=" +
                    doll.LabelShortCap +
                    ", mode=" +
                    mode.ToString() +
                    ", initiator=" +
                    initiator.LabelShortCap +
                    ".");
            }

            return started;
        }
    }


    internal static class RDFPressedSleepUtility
    {
        private static readonly int[] OffsetX =
            new int[] { 1, -1, 0, 0, 1, 1, -1, -1 };

        private static readonly int[] OffsetZ =
            new int[] { 0, 0, 1, -1, 1, -1, 1, -1 };

        private static Thing FindOwnerBed(Pawn owner)
        {
            if (owner == null)
                return null;

            try
            {
                object ownership = owner.ownership;

                if (ownership != null)
                {
                    Type t = ownership.GetType();

                    PropertyInfo prop =
                        t.GetProperty(
                            "OwnedBed",
                            BindingFlags.Instance |
                            BindingFlags.Public |
                            BindingFlags.NonPublic);

                    if (prop != null)
                    {
                        Thing bed =
                            prop.GetValue(
                                ownership,
                                null) as Thing;

                        if (bed != null)
                            return bed;
                    }

                    FieldInfo field =
                        t.GetField(
                            "ownedBed",
                            BindingFlags.Instance |
                            BindingFlags.Public |
                            BindingFlags.NonPublic);

                    if (field != null)
                    {
                        Thing bed =
                            field.GetValue(
                                ownership) as Thing;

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
                {
                    Thing target =
                        job.GetTarget(TargetIndex.A).Thing;

                    if (target != null &&
                        target.GetType().Name.IndexOf(
                            "Bed",
                            StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return target;
                    }
                }
            }
            catch
            {
            }

            return null;
        }

        private static int SleepingSlots(Thing bed)
        {
            if (bed == null)
                return 0;

            try
            {
                PropertyInfo p =
                    bed.GetType().GetProperty(
                        "SleepingSlotsCount",
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic);

                if (p != null)
                {
                    object value =
                        p.GetValue(
                            bed,
                            null);

                    if (value is int)
                        return (int)value;
                }
            }
            catch
            {
            }

            return 1;
        }

        private static bool TryFindFloorCell(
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

            IntVec3 center =
                owner.Position;

            Thing bed =
                FindOwnerBed(owner);

            if (bed != null &&
                bed.Spawned &&
                bed.Map == owner.Map)
            {
                center = bed.Position;
            }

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

        internal static Job RedirectRestJob(
            Pawn doll,
            Job original)
        {
            if (doll == null ||
                original == null)
            {
                return original;
            }

            HediffComp_RDFPressedDollData data =
                RDFWrappedUtility.GetPressedDollData(
                    doll);

            if (data == null ||
                !data.IsClaimed ||
                data.SleepLocation ==
                    RDFPressedSleepLocationMode.Free)
            {
                return original;
            }

            Pawn owner =
                data.OwnerPawn;

            if (owner == null ||
                !owner.Spawned ||
                owner.Map != doll.Map)
            {
                return original;
            }

            JobDef layDown =
                DefDatabase<JobDef>.GetNamedSilentFail(
                    "LayDown");

            if (layDown == null)
                return original;

            if (data.SleepLocation ==
                RDFPressedSleepLocationMode.OwnerBed)
            {
                Thing bed =
                    FindOwnerBed(owner);

                if (bed != null &&
                    bed.Spawned &&
                    bed.Map == doll.Map &&
                    SleepingSlots(bed) >= 2)
                {
                    try
                    {
                        if (doll.CanReach(
                            bed,
                            PathEndMode.OnCell,
                            Danger.Deadly))
                        {
                            Job bedJob =
                                JobMaker.MakeJob(
                                    layDown,
                                    bed);

                            bedJob.playerForced = true;
                            bedJob.expiryInterval = 5000;
                            return bedJob;
                        }
                    }
                    catch
                    {
                    }
                }
            }

            IntVec3 floorCell;

            if (TryFindFloorCell(
                doll,
                owner,
                out floorCell))
            {
                Job floorJob =
                    JobMaker.MakeJob(
                        layDown,
                        floorCell);

                floorJob.playerForced = true;
                floorJob.expiryInterval = 5000;
                return floorJob;
            }

            return original;
        }
    }


    [StaticConstructorOnStartup]
    internal static class RDFPressedSleepRedirectBootstrap
    {
        static RDFPressedSleepRedirectBootstrap()
        {
            try
            {
                Type t =
                    AccessTools.TypeByName(
                        "RimWorld.JobGiver_GetRest");

                if (t == null)
                    return;

                MethodInfo method =
                    t.GetMethod(
                        "TryGiveJob",
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic |
                        BindingFlags.DeclaredOnly,
                        null,
                        new Type[] { typeof(Pawn) },
                        null);

                if (method == null ||
                    method.ReturnType != typeof(Job))
                {
                    return;
                }

                MethodInfo postfix =
                    typeof(RDFPressedSleepRedirectBootstrap).GetMethod(
                        "Postfix",
                        BindingFlags.Static |
                        BindingFlags.NonPublic);

                new Harmony(
                    "rdf.rubberdollfactory.pressed.sleepredirect.v03c1a")
                    .Patch(
                        method,
                        null,
                        new HarmonyMethod(postfix));
            }
            catch (Exception ex)
            {
                Log.Warning(
                    "[RDF Dollpress] sleep-location redirect failed: " +
                    ex.Message);
            }
        }

        private static void Postfix(
            Pawn pawn,
            ref Job __result)
        {
            if (__result == null ||
                !RDFWrappedUtility.IsPressedDoll(pawn))
            {
                return;
            }

            __result =
                RDFPressedSleepUtility.RedirectRestJob(
                    pawn,
                    __result);
        }
    }


    internal static class RDFPressedAreaUtility
    {
        private static PropertyInfo areaRestrictionProperty;
        private static FieldInfo areaRestrictionField;
        private static PropertyInfo allAreasProperty;
        private static FieldInfo allAreasField;

        private static object GetAreaRestriction(Pawn pawn)
        {
            if (pawn == null || pawn.playerSettings == null)
                return null;

            Type t = pawn.playerSettings.GetType();

            if (areaRestrictionProperty == null)
            {
                areaRestrictionProperty =
                    t.GetProperty(
                        "AreaRestriction",
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic);
            }

            if (areaRestrictionProperty != null)
            {
                try
                {
                    return areaRestrictionProperty.GetValue(
                        pawn.playerSettings,
                        null);
                }
                catch
                {
                }
            }

            if (areaRestrictionField == null)
            {
                areaRestrictionField =
                    t.GetField(
                        "areaRestriction",
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic);
            }

            if (areaRestrictionField != null)
            {
                try
                {
                    return areaRestrictionField.GetValue(
                        pawn.playerSettings);
                }
                catch
                {
                }
            }

            return null;
        }

        private static void SetAreaRestriction(
            Pawn pawn,
            object area)
        {
            if (pawn == null || pawn.playerSettings == null)
                return;

            Type t = pawn.playerSettings.GetType();

            if (areaRestrictionProperty == null)
            {
                areaRestrictionProperty =
                    t.GetProperty(
                        "AreaRestriction",
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic);
            }

            if (areaRestrictionProperty != null &&
                areaRestrictionProperty.CanWrite)
            {
                try
                {
                    areaRestrictionProperty.SetValue(
                        pawn.playerSettings,
                        area,
                        null);
                    return;
                }
                catch
                {
                }
            }

            if (areaRestrictionField == null)
            {
                areaRestrictionField =
                    t.GetField(
                        "areaRestriction",
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic);
            }

            if (areaRestrictionField != null)
            {
                try
                {
                    areaRestrictionField.SetValue(
                        pawn.playerSettings,
                        area);
                }
                catch
                {
                }
            }
        }

        private static List<object> GetAreas(Pawn pawn)
        {
            List<object> result = new List<object>();

            if (pawn == null ||
                pawn.Map == null ||
                pawn.Map.areaManager == null)
            {
                return result;
            }

            object manager = pawn.Map.areaManager;
            Type t = manager.GetType();
            object all = null;

            if (allAreasProperty == null)
            {
                allAreasProperty =
                    t.GetProperty(
                        "AllAreas",
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic);
            }

            if (allAreasProperty != null)
            {
                try
                {
                    all = allAreasProperty.GetValue(
                        manager,
                        null);
                }
                catch
                {
                }
            }

            if (all == null)
            {
                if (allAreasField == null)
                {
                    allAreasField =
                        t.GetField(
                            "allAreas",
                            BindingFlags.Instance |
                            BindingFlags.Public |
                            BindingFlags.NonPublic);
                }

                if (allAreasField != null)
                {
                    try
                    {
                        all = allAreasField.GetValue(manager);
                    }
                    catch
                    {
                    }
                }
            }

            System.Collections.IEnumerable enumerable =
                all as System.Collections.IEnumerable;

            if (enumerable == null)
                return result;

            foreach (object area in enumerable)
            {
                if (area != null)
                    result.Add(area);
            }

            return result;
        }

        private static string AreaLabel(object area)
        {
            if (area == null)
                return "Unrestricted";

            try
            {
                PropertyInfo p =
                    area.GetType().GetProperty(
                        "Label",
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic);

                if (p != null)
                {
                    object value = p.GetValue(area, null);
                    if (value != null)
                        return value.ToString();
                }
            }
            catch
            {
            }

            return area.ToString();
        }

        internal static string CurrentAreaLabel(Pawn pawn)
        {
            return AreaLabel(GetAreaRestriction(pawn));
        }

        internal static void ClearArea(Pawn pawn)
        {
            SetAreaRestriction(
                pawn,
                null);
        }

        internal static void CycleArea(Pawn pawn)
        {
            if (pawn == null)
                return;

            List<object> areas = GetAreas(pawn);
            object current = GetAreaRestriction(pawn);

            if (areas.Count == 0)
            {
                SetAreaRestriction(pawn, null);
                return;
            }

            if (current == null)
            {
                SetAreaRestriction(pawn, areas[0]);
                return;
            }

            int currentIndex = -1;

            for (int i = 0; i < areas.Count; i++)
            {
                if (object.ReferenceEquals(areas[i], current))
                {
                    currentIndex = i;
                    break;
                }
            }

            if (currentIndex < 0 ||
                currentIndex + 1 >= areas.Count)
            {
                SetAreaRestriction(pawn, null);
                return;
            }

            SetAreaRestriction(
                pawn,
                areas[currentIndex + 1]);
        }
    }


    // -----------------------------------------------------------------
    // v0.2b1 Owner control panel.
    // One owner-side gizmo per owned Doll opens this single dialog.
    // -----------------------------------------------------------------
    public class Dialog_RDFPermissionDecision : Window
    {
        private Pawn owner;
        private Pawn doll;
        private RDFPressedPermissionRequest request;

        public override Vector2 InitialSize
        {
            get { return new Vector2(520f, 250f); }
        }

        public Dialog_RDFPermissionDecision(
            Pawn owner,
            Pawn doll,
            RDFPressedPermissionRequest request)
        {
            this.owner = owner;
            this.doll = doll;
            this.request = request;

            doCloseX = false;
            closeOnClickedOutside = false;
            absorbInputAroundWindow = false;
            draggable = true;
        }

        public override void DoWindowContents(Rect inRect)
        {
            HediffComp_RDFPressedDollData data =
                RDFWrappedUtility.GetPressedDollData(doll);

            if (owner == null ||
                doll == null ||
                data == null ||
                data.OwnerPawn != owner)
            {
                Widgets.Label(
                    inRect,
                    "This permission request is no longer valid.");
                return;
            }

            Listing_Standard listing =
                new Listing_Standard();

            listing.Begin(inRect);

            listing.Label(
                doll.LabelShortCap +
                " has returned to " +
                owner.LabelShortCap +
                " and asks for permission to " +
                HediffComp_RDFPressedDollData.PermissionRequestLabel(request) +
                ".");

            listing.GapLine();

            if (listing.ButtonText("Allow"))
            {
                data.ResolvePermissionDecision(
                    request,
                    true,
                    true);

                Close();
            }

            if (listing.ButtonText("Deny"))
            {
                data.ResolvePermissionDecision(
                    request,
                    false,
                    true);

                Close();
            }

            listing.End();
        }
    }


    public class Dialog_RDFPressedDollControl : Window
    {
        private Pawn owner;
        private Pawn doll;

        // UI working copy. b1a recreated this from saved data every frame,
        // which made slider movement snap back before Apply could be clicked.
        private Color workingShellColor;
        private bool workingShellColorInitialized;

        public override Vector2 InitialSize
        {
            get { return new Vector2(680f, 650f); }
        }

        public Dialog_RDFPressedDollControl(Pawn owner, Pawn doll)
        {
            this.owner = owner;
            this.doll = doll;

            doCloseX = true;
            closeOnClickedOutside = false;
            absorbInputAroundWindow = true;
            draggable = true;
        }

        private static RDFPressedPermissionMode NextPermission(
            RDFPressedPermissionMode value)
        {
            if (value == RDFPressedPermissionMode.Free)
                return RDFPressedPermissionMode.Permission;

            if (value == RDFPressedPermissionMode.Permission)
                return RDFPressedPermissionMode.OrderedOnly;

            return RDFPressedPermissionMode.Free;
        }

        private static RDFPressedMovementMode NextMovement(
            RDFPressedMovementMode value)
        {
            if (value == RDFPressedMovementMode.FreeRoaming)
                return RDFPressedMovementMode.StayNearOwner;

            if (value == RDFPressedMovementMode.StayNearOwner)
                return RDFPressedMovementMode.AssignedArea;

            if (value == RDFPressedMovementMode.AssignedArea)
                return RDFPressedMovementMode.OrderedOnly;

            return RDFPressedMovementMode.FreeRoaming;
        }

        private static string PermissionLabel(
            RDFPressedPermissionMode value)
        {
            if (value == RDFPressedPermissionMode.Free)
                return "Free";

            if (value == RDFPressedPermissionMode.Permission)
                return "Permission";

            return "Ordered only";
        }

        private static RDFPressedSleepLocationMode NextSleepLocation(
            RDFPressedSleepLocationMode value)
        {
            if (value == RDFPressedSleepLocationMode.Free)
                return RDFPressedSleepLocationMode.OwnerBed;

            if (value == RDFPressedSleepLocationMode.OwnerBed)
                return RDFPressedSleepLocationMode.FloorBesideOwner;

            return RDFPressedSleepLocationMode.Free;
        }

        private static string SleepLocationLabel(
            RDFPressedSleepLocationMode value)
        {
            if (value == RDFPressedSleepLocationMode.OwnerBed)
                return "Owner bed";

            if (value == RDFPressedSleepLocationMode.FloorBesideOwner)
                return "Floor beside owner";

            return "Free";
        }

        private static RDFPressedSleepTimingMode NextSleepTiming(
            RDFPressedSleepTimingMode value)
        {
            return value ==
                RDFPressedSleepTimingMode.OwnDiscretion
                    ? RDFPressedSleepTimingMode.FollowOwnerBedtime
                    : RDFPressedSleepTimingMode.OwnDiscretion;
        }

        private static string SleepTimingLabel(
            RDFPressedSleepTimingMode value)
        {
            return value ==
                RDFPressedSleepTimingMode.FollowOwnerBedtime
                    ? "Follow owner bedtime"
                    : "Own discretion";
        }

        private static RDFPressedOwnerServiceMode NextOwnerServiceMode(
            RDFPressedOwnerServiceMode value)
        {
            if (value == RDFPressedOwnerServiceMode.Automatic)
                return RDFPressedOwnerServiceMode.OwnerUsesDoll;

            if (value == RDFPressedOwnerServiceMode.OwnerUsesDoll)
                return RDFPressedOwnerServiceMode.DollUsesOwner;

            return RDFPressedOwnerServiceMode.Automatic;
        }

        private static string OwnerServiceModeLabel(
            RDFPressedOwnerServiceMode value)
        {
            if (value == RDFPressedOwnerServiceMode.OwnerUsesDoll)
                return "Owner uses Doll";

            if (value == RDFPressedOwnerServiceMode.DollUsesOwner)
                return "Doll uses Owner";

            return "Automatic";
        }

        private static string OwnerProfileLabel(
            RDFPressedOwnerProfile value)
        {
            if (value == RDFPressedOwnerProfile.Lenient)
                return "Lenient";

            if (value == RDFPressedOwnerProfile.Structured)
                return "Structured";

            if (value == RDFPressedOwnerProfile.Controlling)
                return "Controlling";

            return "Strict";
        }

        private static string MovementLabel(
            RDFPressedMovementMode value)
        {
            if (value == RDFPressedMovementMode.FreeRoaming)
                return "Free roaming";

            if (value == RDFPressedMovementMode.StayNearOwner)
                return "Stay near owner";

            if (value == RDFPressedMovementMode.AssignedArea)
                return "Assigned area";

            return "Ordered only";
        }

        public override void DoWindowContents(Rect inRect)
        {
            HediffComp_RDFPressedDollData data =
                RDFWrappedUtility.GetPressedDollData(doll);

            if (owner == null ||
                doll == null ||
                data == null ||
                data.OwnerPawn != owner)
            {
                Widgets.Label(
                    inRect,
                    "This Doll is no longer owned by the selected owner.");
                return;
            }

            Listing_Standard listing = new Listing_Standard();
            listing.Begin(inRect);

            listing.Label(
                "RDF Doll Control: " +
                doll.LabelShortCap);

            listing.Label(
                "Owner: " +
                owner.LabelShortCap);

            listing.GapLine();

            string modeLabel =
                data.ControlMode == RDFPressedControlMode.PlayerDecides
                    ? "Control mode: Player decides"
                    : "Control mode: Owner decides";

            if (listing.ButtonText(modeLabel))
            {
                if (data.ControlMode == RDFPressedControlMode.OwnerDecides)
                    data.ControlMode = RDFPressedControlMode.PlayerDecides;
                else
                    data.ControlMode = RDFPressedControlMode.OwnerDecides;
            }

            listing.Gap();

            if (data.ControlMode == RDFPressedControlMode.PlayerDecides)
            {
                listing.Label(
                    "These settings are treated as instructions given by " +
                    owner.LabelShortCap +
                    " to the Doll.");

                if (listing.ButtonText(
                    "Food: " +
                    PermissionLabel(data.FoodPolicy)))
                {
                    data.FoodPolicy =
                        NextPermission(data.FoodPolicy);
                }

                if (listing.ButtonText(
                    "Sleep: " +
                    PermissionLabel(data.SleepPolicy)))
                {
                    data.SleepPolicy =
                        NextPermission(data.SleepPolicy);
                }

                if (listing.ButtonText(
                    "Relief: " +
                    PermissionLabel(data.ReliefPolicy)))
                {
                    data.ReliefPolicy =
                        NextPermission(data.ReliefPolicy);
                }

                if (listing.ButtonText(
                    "Recreation: " +
                    PermissionLabel(data.RecreationPolicy)))
                {
                    data.RecreationPolicy =
                        NextPermission(data.RecreationPolicy);
                }

                if (RDFPressedRJWBridge.IsAvailable)
                {
                    if (listing.ButtonText(
                        "Sex need: " +
                        PermissionLabel(data.SexPolicy)))
                    {
                        data.SexPolicy =
                            NextPermission(data.SexPolicy);
                    }
                }
                else
                {
                    listing.Label("Sex need: RJW not detected");
                }

                if (listing.ButtonText(
                    "Movement: " +
                    MovementLabel(data.MovementPolicy)))
                {
                    data.MovementPolicy =
                        NextMovement(data.MovementPolicy);
                }

                if (listing.ButtonText(
                    "Sleep location: " +
                    SleepLocationLabel(data.SleepLocation)))
                {
                    data.SleepLocation =
                        NextSleepLocation(data.SleepLocation);
                }

                if (listing.ButtonText(
                    "Sleep timing: " +
                    SleepTimingLabel(data.SleepTiming)))
                {
                    data.SleepTiming =
                        NextSleepTiming(data.SleepTiming);
                }

                if (RDFPressedRJWBridge.IsAvailable)
                {
                    if (listing.ButtonText(
                        data.OwnerServiceEnabled
                            ? "Owner service when needy: Enabled"
                            : "Owner service when needy: Disabled"))
                    {
                        data.OwnerServiceEnabled =
                            !data.OwnerServiceEnabled;
                    }

                    if (listing.ButtonText(
                        "Owner service role: " +
                        OwnerServiceModeLabel(
                            data.OwnerServiceMode)))
                    {
                        data.OwnerServiceMode =
                            NextOwnerServiceMode(
                                data.OwnerServiceMode);
                    }

                    if (listing.ButtonText(
                        data.ThirdPartyServiceAllowed
                            ? "Third-party service: Permitted"
                            : "Third-party service: Owner only"))
                    {
                        data.ThirdPartyServiceAllowed =
                            !data.ThirdPartyServiceAllowed;
                    }

                    listing.Label(
                        "Shell anatomy: Rubber Breasts (Large), Rubber Vagina (Small), Rubber Anus (Small), Rubber Cock (Massive).");

                    listing.Label(
                        "Allowed Doll work: " +
                        RDFPressedWorkWhitelist.AllowedSummary +
                        ".");
                }

                if (data.FoodPolicy ==
                    RDFPressedPermissionMode.Permission)
                {
                    if (listing.ButtonText(
                        data.FoodPermission
                            ? "Food permission: GRANTED"
                            : "Grant next food permission"))
                    {
                        data.GrantFoodPermission();
                    }
                }

                if (data.SleepPolicy ==
                    RDFPressedPermissionMode.Permission)
                {
                    if (listing.ButtonText(
                        data.SleepPermission
                            ? "Sleep permission: GRANTED"
                            : "Grant next sleep permission"))
                    {
                        data.GrantSleepPermission();
                    }
                }

                if (data.ReliefPolicy ==
                    RDFPressedPermissionMode.Permission)
                {
                    if (listing.ButtonText(
                        data.ReliefPermission
                            ? "Relief permission: GRANTED"
                            : "Grant next relief permission"))
                    {
                        data.GrantReliefPermission();
                    }
                }

                if (data.RecreationPolicy ==
                    RDFPressedPermissionMode.Permission)
                {
                    if (listing.ButtonText(
                        data.RecreationPermission
                            ? "Recreation permission: GRANTED"
                            : "Grant next recreation permission"))
                    {
                        data.GrantRecreationPermission();
                    }
                }

                if (RDFPressedRJWBridge.IsAvailable &&
                    data.SexPolicy ==
                    RDFPressedPermissionMode.Permission)
                {
                    if (listing.ButtonText(
                        data.SexPermission
                            ? "Sex permission: GRANTED"
                            : "Grant next sex permission"))
                    {
                        data.GrantSexPermission();
                    }
                }
            }
            else
            {
                listing.Label(
                    owner.LabelShortCap +
                    " is choosing the Doll's standing rules.");

                listing.Label(
                    "Owner rule profile: " +
                    OwnerProfileLabel(data.OwnerProfile));

                listing.Label(
                    "Food: " +
                    PermissionLabel(data.FoodPolicy));

                listing.Label(
                    "Sleep: " +
                    PermissionLabel(data.SleepPolicy));

                listing.Label(
                    "Relief: " +
                    PermissionLabel(data.ReliefPolicy));

                listing.Label(
                    "Recreation: " +
                    PermissionLabel(data.RecreationPolicy));

                if (RDFPressedRJWBridge.IsAvailable)
                {
                    listing.Label(
                        "Sex need: " +
                        PermissionLabel(data.SexPolicy));

                    listing.Label(
                        data.OwnerServiceEnabled
                            ? "Owner service: automatic when RJW sex need is low"
                            : "Owner service: disabled");

                    listing.Label(
                        "Owner service role: " +
                        OwnerServiceModeLabel(
                            data.OwnerServiceMode));

                    listing.Label(
                        data.ThirdPartyServiceAllowed
                            ? "Third-party service: permitted by owner"
                            : "Third-party service: owner only");

                    listing.Label(
                        "Shell anatomy: Rubber Breasts (Large), Rubber Vagina (Small), Rubber Anus (Small), Rubber Cock (Massive).");

                    listing.Label(
                        "Allowed Doll work: " +
                        RDFPressedWorkWhitelist.AllowedSummary +
                        ".");
                }

                listing.Label(
                    "Movement: " +
                    MovementLabel(data.MovementPolicy));

                listing.Label(
                    "Sleep location: " +
                    SleepLocationLabel(data.SleepLocation));

                listing.Label(
                    "Sleep timing: " +
                    SleepTimingLabel(data.SleepTiming));

                if (listing.ButtonText(
                    "Owner re-evaluates rules now"))
                {
                    data.ReevaluateOwnerPolicies(true);
                }
            }

            listing.GapLine();
            listing.Label("Shell color");

            if (data.ControlMode == RDFPressedControlMode.OwnerDecides)
            {
                Color favorite;
                if (data.TryGetOwnerFavoriteColor(out favorite))
                {
                    listing.Label(
                        owner.LabelShortCap +
                        "'s favorite color controls the Doll shell.");

                    if (listing.ButtonText(
                        "Apply owner's favorite color now"))
                    {
                        data.ApplyOwnerFavoriteColor();
                        workingShellColorInitialized = false;
                    }
                }
                else
                {
                    listing.Label(
                        "Owner has no available favorite color; RDF pink is retained.");
                }
            }
            else
            {
                if (!workingShellColorInitialized)
                {
                    workingShellColor = data.ShellColor;
                    workingShellColorInitialized = true;
                }

                Rect rRect = listing.GetRect(26f);
                workingShellColor.r = Widgets.HorizontalSlider(
                    rRect,
                    workingShellColor.r,
                    0f,
                    1f);

                listing.Label(
                    "Red: " +
                    Mathf.RoundToInt(workingShellColor.r * 255f));

                Rect gRect = listing.GetRect(26f);
                workingShellColor.g = Widgets.HorizontalSlider(
                    gRect,
                    workingShellColor.g,
                    0f,
                    1f);

                listing.Label(
                    "Green: " +
                    Mathf.RoundToInt(workingShellColor.g * 255f));

                Rect bRect = listing.GetRect(26f);
                workingShellColor.b = Widgets.HorizontalSlider(
                    bRect,
                    workingShellColor.b,
                    0f,
                    1f);

                listing.Label(
                    "Blue: " +
                    Mathf.RoundToInt(workingShellColor.b * 255f));

                if (listing.ButtonText("Apply shell color"))
                    data.SetShellColor(workingShellColor);

                if (listing.ButtonText("Reset RDF pink"))
                {
                    workingShellColor =
                        new Color(
                            0.95f,
                            0.18f,
                            0.55f,
                            1f);

                    data.SetShellColor(workingShellColor);
                }
            }

            listing.Gap();
            listing.Label(
                "Policy-controlled active needs: Food, Sleep, Relief, Recreation" +
                (RDFPressedRJWBridge.IsAvailable ? ", Sex." : ".") +
                " Passive needs such as Comfort/Beauty/Mood do not create a discrete job to gate.");

            if (data.MovementPolicy ==
                RDFPressedMovementMode.AssignedArea)
            {
                if (listing.ButtonText(
                    "Assigned area: " +
                    RDFPressedAreaUtility.CurrentAreaLabel(doll)))
                {
                    RDFPressedAreaUtility.CycleArea(doll);
                }

                listing.Label(
                    "Uses RimWorld's normal pawn areas (Home / Area 1 / Area 2 / ...).");
            }

            listing.End();
        }
    }


    // -----------------------------------------------------------------
    // v0.2b2 Need JobGiver policy filter.
    //
    // Returning null from the specific need JobGiver is critical: it lets the
    // normal ThinkTree continue to another allowed behavior after Deny instead
    // of repeatedly constructing the same forbidden job.
    // -----------------------------------------------------------------
    [StaticConstructorOnStartup]
    internal static class RDFPressedNeedJobGiverFilter
    {
        private static readonly HashSet<string> patched =
            new HashSet<string>();

        static RDFPressedNeedJobGiverFilter()
        {
            try
            {
                Harmony harmony =
                    new Harmony(
                        "rdf.rubberdollfactory.pressed.needjobgiver.v03c1a");

                int count = 0;

                count += PatchNamed(
                    harmony,
                    "RimWorld.JobGiver_GetFood");

                count += PatchNamed(
                    harmony,
                    "RimWorld.JobGiver_GetRest");

                count += PatchNamed(
                    harmony,
                    "RimWorld.JobGiver_GetJoy");

                // Optional DBH relief + RJW sexual providers. Patch only declared
                // Pawn -> Job TryGiveJob methods on clearly named JobGiver types.
                Assembly[] assemblies =
                    AppDomain.CurrentDomain.GetAssemblies();

                for (int a = 0; a < assemblies.Length; a++)
                {
                    Type[] types = null;

                    try
                    {
                        types = assemblies[a].GetTypes();
                    }
                    catch (ReflectionTypeLoadException ex)
                    {
                        types = ex.Types;
                    }
                    catch
                    {
                        types = null;
                    }

                    if (types == null)
                        continue;

                    for (int i = 0; i < types.Length; i++)
                    {
                        Type t = types[i];

                        if (t == null ||
                            string.IsNullOrEmpty(t.FullName))
                        {
                            continue;
                        }

                        string n = t.FullName;

                        if (n.IndexOf(
                                "JobGiver",
                                StringComparison.OrdinalIgnoreCase) < 0)
                        {
                            continue;
                        }

                        bool relief =
                            n.IndexOf("Toilet", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            n.IndexOf("Latrine", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            n.IndexOf("Urinate", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            n.IndexOf("Defec", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            n.IndexOf("Relief", StringComparison.OrdinalIgnoreCase) >= 0;

                        bool rjwSex =
                            n.IndexOf("rjw", StringComparison.OrdinalIgnoreCase) >= 0 &&
                            (n.IndexOf("Quickie", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             n.IndexOf("Sex", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             n.IndexOf("Masturb", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             n.IndexOf("Fap", StringComparison.OrdinalIgnoreCase) >= 0);

                        if (!relief && !rjwSex)
                            continue;

                        count += PatchType(
                            harmony,
                            t);
                    }
                }

                Log.Message(
                    "[RDF Dollpress] v0.3c1a need JobGiver hooks=" +
                    count +
                    ".");
            }
            catch (Exception ex)
            {
                Log.Warning(
                    "[RDF Dollpress] v0.3c1a need JobGiver filter failed: " +
                    ex.Message);
            }
        }

        private static int PatchNamed(
            Harmony harmony,
            string typeName)
        {
            Type t =
                AccessTools.TypeByName(typeName);

            if (t == null)
                return 0;

            return PatchType(
                harmony,
                t);
        }

        private static int PatchType(
            Harmony harmony,
            Type t)
        {
            MethodInfo method =
                t.GetMethod(
                    "TryGiveJob",
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic |
                    BindingFlags.DeclaredOnly,
                    null,
                    new Type[] { typeof(Pawn) },
                    null);

            if (method == null ||
                method.ReturnType != typeof(Job))
            {
                return 0;
            }

            string key =
                method.DeclaringType.FullName +
                "." +
                method.Name;

            if (patched.Contains(key))
                return 0;

            MethodInfo prefix =
                typeof(RDFPressedNeedJobGiverFilter).GetMethod(
                    "TryGiveJobPrefix",
                    BindingFlags.Static |
                    BindingFlags.NonPublic);

            HarmonyMethod hm =
                new HarmonyMethod(prefix);

            hm.priority =
                Priority.First;

            harmony.Patch(
                method,
                hm,
                null);

            patched.Add(key);
            return 1;
        }

        private static RDFPressedPermissionRequest RequestFor(
            MethodBase method)
        {
            string n =
                method == null ||
                method.DeclaringType == null
                    ? string.Empty
                    : method.DeclaringType.FullName;

            if (n.IndexOf(
                    "GetFood",
                    StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return RDFPressedPermissionRequest.Food;
            }

            if (n.IndexOf(
                    "GetRest",
                    StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return RDFPressedPermissionRequest.Sleep;
            }

            if (n.IndexOf(
                    "GetJoy",
                    StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return RDFPressedPermissionRequest.Recreation;
            }

            if (n.IndexOf("rjw", StringComparison.OrdinalIgnoreCase) >= 0 &&
                (n.IndexOf("Quickie", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 n.IndexOf("Sex", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 n.IndexOf("Masturb", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 n.IndexOf("Fap", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return RDFPressedPermissionRequest.Sex;
            }

            if (n.IndexOf("Toilet", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Latrine", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Urinate", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Defec", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Relief", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return RDFPressedPermissionRequest.Relief;
            }

            return RDFPressedPermissionRequest.None;
        }

        private static bool TryGiveJobPrefix(
            Pawn pawn,
            MethodBase __originalMethod,
            ref Job __result)
        {
            if (!RDFWrappedUtility.IsPressedDoll(pawn))
                return true;

            HediffComp_RDFPressedDollData data =
                RDFWrappedUtility.GetPressedDollData(pawn);

            if (data == null ||
                !data.IsClaimed)
            {
                return true;
            }

            RDFPressedPermissionRequest request =
                RequestFor(__originalMethod);

            // Emergency/medical rest is never an owner-permission action. A
            // downed Pressed Doll must remain fully compatible with vanilla
            // Rescue/medical-bed handling.
            if (pawn != null &&
                pawn.Downed &&
                request == RDFPressedPermissionRequest.Sleep)
            {
                return true;
            }

            if (request ==
                RDFPressedPermissionRequest.None)
            {
                return true;
            }

            if (data.NeedJobAllowed(
                request,
                false))
            {
                return true;
            }

            if (data.ShouldAskFor(request))
                data.QueuePermissionRequest(request);

            __result = null;
            return false;
        }
    }


    // -----------------------------------------------------------------
    // v0.2b1 self-care policy gate.
    //
    // We patch Pawn_JobTracker.StartJob by reflection so this remains tolerant
    // of minor RimWorld signature changes. Manual/player-forced jobs count as
    // owner orders and are always allowed.
    // -----------------------------------------------------------------
    [StaticConstructorOnStartup]
    internal static class RDFPressedPolicyJobGate
    {
        private static FieldInfo pawnField;
        private static FieldInfo playerForcedField;
        private static readonly HashSet<string> loggedBlocks =
            new HashSet<string>();

        static RDFPressedPolicyJobGate()
        {
            try
            {
                pawnField = AccessTools.Field(
                    typeof(Pawn_JobTracker),
                    "pawn");

                playerForcedField = AccessTools.Field(
                    typeof(Job),
                    "playerForced");

                MethodInfo prefix =
                    typeof(RDFPressedPolicyJobGate).GetMethod(
                        "StartJobPrefix",
                        BindingFlags.Static |
                        BindingFlags.NonPublic);

                MethodInfo[] methods =
                    typeof(Pawn_JobTracker).GetMethods(
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic);

                Harmony harmony = new Harmony(
                    "rdf.rubberdollfactory.pressed.policygate.v03c1a");

                int patched = 0;

                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo method = methods[i];

                    if (method == null ||
                        method.Name != "StartJob")
                    {
                        continue;
                    }

                    ParameterInfo[] parameters =
                        method.GetParameters();

                    bool hasJob = false;

                    for (int p = 0; p < parameters.Length; p++)
                    {
                        if (parameters[p].ParameterType ==
                            typeof(Job))
                        {
                            hasJob = true;
                            break;
                        }
                    }

                    if (!hasJob)
                        continue;

                    HarmonyMethod hm =
                        new HarmonyMethod(prefix);

                    hm.priority = Priority.First;
                    harmony.Patch(
                        method,
                        hm,
                        null);

                    patched++;
                }

                Log.Message(
                    "[RDF Dollpress] v0.3c1a policy StartJob hooks=" +
                    patched + ".");
            }
            catch (Exception ex)
            {
                Log.Warning(
                    "[RDF Dollpress] v0.3c1a policy job gate failed: " +
                    ex.Message);
            }
        }

        private static bool IsPlayerForced(Job job)
        {
            if (job == null)
                return false;

            try
            {
                if (playerForcedField != null)
                    return (bool)playerForcedField.GetValue(job);
            }
            catch
            {
            }

            return false;
        }

        private static bool HasToken(
            string text,
            string token)
        {
            return !string.IsNullOrEmpty(text) &&
                text.IndexOf(
                    token,
                    StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsFoodJob(string defName)
        {
            return HasToken(defName, "Ingest") ||
                HasToken(defName, "Eat");
        }

        private static bool IsSleepJob(string defName)
        {
            return HasToken(defName, "LayDown") ||
                HasToken(defName, "Sleep");
        }

        private static bool IsReliefJob(string defName)
        {
            return HasToken(defName, "Toilet") ||
                HasToken(defName, "Latrine") ||
                HasToken(defName, "Urinate") ||
                HasToken(defName, "Defec") ||
                HasToken(defName, "Relieve");
        }

        private static bool IsRecreationJob(
            Job job)
        {
            if (job == null || job.def == null)
                return false;

            string defName =
                job.def.defName ?? string.Empty;

            string driver =
                job.def.driverClass == null
                    ? string.Empty
                    : job.def.driverClass.FullName;

            return HasToken(defName, "Joy") ||
                HasToken(defName, "Recreation") ||
                HasToken(driver, "Joy") ||
                HasToken(driver, "Recreation");
        }

        private static bool IsSexJob(
            Job job)
        {
            if (job == null || job.def == null)
                return false;

            string defName =
                job.def.defName ?? string.Empty;

            string driver =
                job.def.driverClass == null
                    ? string.Empty
                    : job.def.driverClass.FullName;

            return HasToken(driver, "rjw") &&
                (HasToken(driver, "Sex") ||
                 HasToken(driver, "Quick") ||
                 HasToken(driver, "Masturb") ||
                 HasToken(driver, "Fap") ||
                 HasToken(defName, "Quickie") ||
                 HasToken(defName, "Sex"));
        }

        private static bool IsRoamingJob(string defName)
        {
            return HasToken(defName, "Wander") ||
                defName == "Goto" ||
                defName == "Wait_Wander";
        }

        private static bool PolicyAllows(
            RDFPressedPermissionMode policy,
            bool permission,
            bool playerForced)
        {
            if (playerForced)
                return true;

            if (policy == RDFPressedPermissionMode.Free)
                return true;

            if (policy == RDFPressedPermissionMode.Permission)
                return permission;

            return false;
        }

        private static bool StartJobPrefix(
            object __instance,
            object[] __args)
        {
            if (__instance == null ||
                __args == null)
            {
                return true;
            }

            Pawn pawn = null;

            try
            {
                if (pawnField != null)
                    pawn =
                        pawnField.GetValue(__instance)
                        as Pawn;
            }
            catch
            {
                pawn = null;
            }

            if (!RDFWrappedUtility.IsPressedDoll(pawn))
                return true;

            HediffComp_RDFPressedDollData data =
                RDFWrappedUtility.GetPressedDollData(pawn);

            if (data == null ||
                !data.IsClaimed)
            {
                return true;
            }

            Job job = null;
            int jobIndex = -1;

            for (int i = 0; i < __args.Length; i++)
            {
                job = __args[i] as Job;

                if (job != null)
                {
                    jobIndex = i;
                    break;
                }
            }

            if (job == null ||
                job.def == null)
            {
                return true;
            }

            if (RDFWrappedDefOf.RDF_RequestPermission != null &&
                job.def == RDFWrappedDefOf.RDF_RequestPermission)
            {
                return true;
            }

            bool playerForced =
                IsPlayerForced(job);

            string defName =
                job.def.defName ?? string.Empty;

            // Rescue/medical rest must never be blocked by the Doll's normal
            // sleep permission. Downed pawns cannot voluntarily exploit this
            // bypass, so every LayDown/Sleep job while downed is treated as
            // emergency recovery.
            if (pawn.Downed && IsSleepJob(defName))
                return true;

            bool block = false;

            if (IsFoodJob(defName))
            {
                if (PolicyAllows(
                    data.FoodPolicy,
                    data.FoodPermission,
                    playerForced))
                {
                    return true;
                }

                if (data.FoodPolicy ==
                    RDFPressedPermissionMode.Permission)
                {
                    data.QueuePermissionRequest(
                        RDFPressedPermissionRequest.Food);
                }

                block = true;
            }
            else if (IsSleepJob(defName))
            {
                if (PolicyAllows(
                    data.SleepPolicy,
                    data.SleepPermission,
                    playerForced))
                {
                    return true;
                }

                if (data.SleepPolicy ==
                    RDFPressedPermissionMode.Permission)
                {
                    data.QueuePermissionRequest(
                        RDFPressedPermissionRequest.Sleep);
                }

                block = true;
            }
            else if (IsReliefJob(defName))
            {
                if (PolicyAllows(
                    data.ReliefPolicy,
                    data.ReliefPermission,
                    playerForced))
                {
                    return true;
                }

                if (data.ReliefPolicy ==
                    RDFPressedPermissionMode.Permission)
                {
                    data.QueuePermissionRequest(
                        RDFPressedPermissionRequest.Relief);
                }

                block = true;
            }
            else if (IsRecreationJob(job))
            {
                if (data.NeedJobAllowed(
                    RDFPressedPermissionRequest.Recreation,
                    playerForced))
                {
                    return true;
                }

                if (data.RecreationPolicy ==
                    RDFPressedPermissionMode.Permission)
                {
                    data.QueuePermissionRequest(
                        RDFPressedPermissionRequest.Recreation);
                }

                block = true;
            }
            else if (IsSexJob(job))
            {
                if (data.OwnerServiceReceiverAllowed(job))
                {
                    Log.Message(
                        "[RDF Dollpress] owner-service receiver authorized " +
                        job.def.defName +
                        " for " +
                        pawn.LabelShort +
                        ".");

                    return true;
                }

                if (data.ThirdPartyServiceReceiverAllowed(job))
                {
                    Log.Message(
                        "[RDF Dollpress] third-party service receiver authorized " +
                        job.def.defName +
                        " for " +
                        pawn.LabelShort +
                        ".");

                    return true;
                }

                if (data.NeedJobAllowed(
                    RDFPressedPermissionRequest.Sex,
                    playerForced))
                {
                    return true;
                }

                if (data.SexPolicy ==
                    RDFPressedPermissionMode.Permission)
                {
                    data.QueuePermissionRequest(
                        RDFPressedPermissionRequest.Sex);
                }

                block = true;
            }
            else if (RDFPressedWorkWhitelist.IsDisallowedWorkJob(job))
            {
                // Hard shell limit: direct/player-forced orders do NOT expand
                // the Doll beyond the approved work whitelist.
                block = true;
            }
            else if (data.MovementPolicy ==
                RDFPressedMovementMode.OrderedOnly &&
                IsRoamingJob(defName) &&
                !playerForced)
            {
                block = true;
            }

            if (!block)
                return true;

            string key =
                pawn.thingIDNumber +
                ":" +
                defName;

            if (!loggedBlocks.Contains(key))
            {
                loggedBlocks.Add(key);

                if (RDFPressedWorkWhitelist.IsDisallowedWorkJob(job))
                {
                    string workType =
                        job.workGiverDef == null ||
                        job.workGiverDef.workType == null
                            ? "unknown"
                            : job.workGiverDef.workType.defName;

                    Log.Message(
                        "[RDF Dollpress] work whitelist blocked " +
                        defName +
                        " (" +
                        workType +
                        ") for " +
                        pawn.LabelShort +
                        ".");
                }
                else
                {
                    Log.Message(
                        "[RDF Dollpress] policy blocked autonomous " +
                        defName +
                        " for " +
                        pawn.LabelShort +
                        ".");
                }
            }

            // Do not inject an artificial Wait job. The dedicated JobGiver
            // filters above let the ThinkTree select the next allowed behavior.
            return false;
        }
    }


    // =================================================================
    // v0.3c1a - ACTUAL RDF DOLL PRESS MACHINE
    //
    // Gameplay path:
    //   select an eligible player colonist/operator
    //   -> right-click RDF Doll Press
    //   -> RDF: Press <adult colonist/prisoner>
    //
    // The second pawn walks to the machine interaction cell. The operator
    // remains at the machine during the full cycle. The target is moved into
    // the machine's ThingOwner container, so no pawn is left visually clipping
    // through the closed/flooded press.
    //
    // Cycle:
    //   Ready/Open -> Seal -> Flood -> Form & Cure -> Opening -> eject
    //   -> ApplyPressedDoll permanently
    //
    // Power loss or machine destruction aborts safely and ejects the original
    // pawn without applying RDF_PressedDoll.
    // =================================================================

    internal enum RDFDollPressStage
    {
        Ready = 0,
        Sealing = 1,
        Flooding = 2,
        Curing = 3,
        Opening = 4
    }


    [StaticConstructorOnStartup]
    public class Building_RDFDollPress :
        Building_Casket,
        IThingHolderWithDrawnPawn
    {
        // v0.3c1a visual rebuild:
        // This machine now deliberately uses the ACTUAL Vanilla Biotech
        // Growth Vat geometry/render stack as its visual foundation.
        //
        // No concept-sheet render is used as an in-game texture.
        //
        // The target is drawn inside the vat exactly in the same broad pattern
        // used by Building_GrowthVat, then a translucent RDF-pink latex fill
        // rises gradually during the Flooding stage, and the real Vanilla
        // GrowthVatTop glass is drawn above it.
        internal const int SealTicks = 180;
        internal const int FloodTicks = 900;
        internal const int CureTicks = 720;
        internal const int OpeningTicks = 180;
        internal const int RequiredLatexPerCycle = 200;
        internal const int TotalCycleTicks =
            SealTicks +
            FloodTicks +
            CureTicks +
            OpeningTicks;

        private const int FillFrameCount = 12;

        private static readonly Vector2 GrowthVatDrawSize =
            new Vector2(1f, 2f);

        private static readonly Vector2 FillDrawSizeVertical =
            new Vector2(0.76f, 1.94f);

        private static readonly Vector2 FillDrawSizeHorizontal =
            new Vector2(1.94f, 0.76f);

        private static readonly Graphic GrowthVatTopGraphic =
            GraphicDatabase.Get<Graphic_Multi>(
                "Things/Building/Misc/GrowthVat/GrowthVatTop",
                ShaderDatabase.Transparent,
                GrowthVatDrawSize,
                Color.white);

        // Programmatic RDF restyle overlays.
        // They preserve the exact Vanilla Growth Vat geometry and merely
        // replace the visual language with glossy black/pink RDF trim.
        private static readonly Graphic RDFChassisTintGraphic =
            GraphicDatabase.Get<Graphic_Single>(
                "RDF/DollPress/Machine/RDFGrowthVat_ChassisTint",
                ShaderDatabase.Transparent,
                GrowthVatDrawSize,
                Color.white);

        private static readonly Graphic RDFChassisFrontGraphic =
            GraphicDatabase.Get<Graphic_Single>(
                "RDF/DollPress/Machine/RDFGrowthVat_ChassisFront",
                ShaderDatabase.Transparent,
                GrowthVatDrawSize,
                Color.white);

        private static readonly Graphic[] FillVertical =
            BuildFillGraphics(
                FillDrawSizeVertical);

        private static readonly Graphic[] FillHorizontal =
            BuildFillGraphics(
                FillDrawSizeHorizontal);

        private bool cycleActive;
        private int cycleTicks;

        private static ThingDef cachedLatexDef;

        private static ThingDef LatexDef
        {
            get
            {
                if (cachedLatexDef == null)
                {
                    cachedLatexDef =
                        DefDatabase<ThingDef>.GetNamedSilentFail(
                            "Latex");
                }

                return cachedLatexDef;
            }
        }

        private static Graphic[] BuildFillGraphics(
            Vector2 drawSize)
        {
            Graphic[] result =
                new Graphic[FillFrameCount];

            for (int i = 0;
                i < FillFrameCount;
                i++)
            {
                string frame =
                    (i + 1).ToString("00");

                result[i] =
                    GraphicDatabase.Get<Graphic_Single>(
                        "RDF/DollPress/Machine/GrowthVatFill_" +
                        frame,
                        ShaderDatabase.Transparent,
                        drawSize,
                        Color.white);
            }

            return result;
        }

        private CompPowerTrader RDFPowerComp
        {
            get
            {
                return GetComp<CompPowerTrader>();
            }
        }

        public float HeldPawnDrawPos_Y
        {
            get
            {
                return DrawPos.y +
                    0.03658537f;
            }
        }

        public float HeldPawnBodyAngle
        {
            get
            {
                return Rotation.AsAngle;
            }
        }

        public PawnPosture HeldPawnPosture
        {
            get
            {
                return PawnPosture.LayingOnGroundFaceUp;
            }
        }

        private Vector3 RDFPawnDrawOffset
        {
            get
            {
                return CompBiosculpterPod.FloatingOffset(
                    Find.TickManager.TicksGame);
            }
        }

        public override bool CanOpen
        {
            get { return false; }
        }

        internal Pawn ContainedPawn
        {
            get
            {
                return ContainedThing as Pawn;
            }
        }

        internal bool PowerAvailable
        {
            get
            {
                CompPowerTrader comp =
                    RDFPowerComp;

                return comp == null ||
                    comp.PowerOn;
            }
        }

        internal bool CanStartNewCycle
        {
            get
            {
                return Spawned &&
                    !cycleActive &&
                    !HasAnyContents &&
                    PowerAvailable;
            }
        }

        internal int AvailableLatex
        {
            get
            {
                ThingDef latexDef =
                    LatexDef;

                if (Map == null ||
                    latexDef == null ||
                    Map.listerThings == null)
                {
                    return 0;
                }

                List<Thing> stacks =
                    Map.listerThings.ThingsOfDef(
                        latexDef);

                int total = 0;

                for (int i = 0;
                    i < stacks.Count;
                    i++)
                {
                    Thing stack =
                        stacks[i];

                    if (stack == null ||
                        stack.Destroyed ||
                        !stack.Spawned)
                    {
                        continue;
                    }

                    total +=
                        stack.stackCount;
                }

                return total;
            }
        }

        internal bool HasRequiredLatex
        {
            get
            {
                return LatexDef != null &&
                    AvailableLatex >=
                        RequiredLatexPerCycle;
            }
        }

        private bool ConsumeRequiredLatex()
        {
            ThingDef latexDef =
                LatexDef;

            if (Map == null ||
                latexDef == null ||
                AvailableLatex <
                    RequiredLatexPerCycle)
            {
                return false;
            }

            List<Thing> stacks =
                new List<Thing>(
                    Map.listerThings.ThingsOfDef(
                        latexDef));

            int remaining =
                RequiredLatexPerCycle;

            for (int i = stacks.Count - 1;
                i >= 0 && remaining > 0;
                i--)
            {
                Thing stack =
                    stacks[i];

                if (stack == null ||
                    stack.Destroyed ||
                    !stack.Spawned ||
                    stack.stackCount <= 0)
                {
                    continue;
                }

                int take =
                    Math.Min(
                        remaining,
                        stack.stackCount);

                Thing consumed =
                    stack.SplitOff(
                        take);

                if (consumed != null &&
                    !consumed.Destroyed)
                {
                    consumed.Destroy(
                        DestroyMode.Vanish);
                }

                remaining -=
                    take;
            }

            if (remaining > 0)
            {
                int consumedCount =
                    RequiredLatexPerCycle -
                    remaining;

                RefundLatex(
                    consumedCount);

                return false;
            }

            Log.Message(
                "[RDF Dollpress] Doll Press consumed " +
                RequiredLatexPerCycle +
                " Latex for a new cycle.");

            return true;
        }

        private void RefundLatex(
            int amount)
        {
            ThingDef latexDef =
                LatexDef;

            if (amount <= 0 ||
                Map == null ||
                latexDef == null)
            {
                return;
            }

            int remaining =
                amount;

            while (remaining > 0)
            {
                Thing stack =
                    ThingMaker.MakeThing(
                        latexDef);

                int count =
                    Math.Min(
                        remaining,
                        latexDef.stackLimit);

                stack.stackCount =
                    count;

                if (!GenPlace.TryPlaceThing(
                    stack,
                    InteractionCell,
                    Map,
                    ThingPlaceMode.Near))
                {
                    stack.Destroy(
                        DestroyMode.Vanish);

                    Log.Error(
                        "[RDF Dollpress] Could not refund " +
                        count +
                        " Latex near Doll Press.");
                }

                remaining -=
                    count;
            }
        }

        internal float CycleProgress
        {
            get
            {
                if (!cycleActive)
                    return 0f;

                return Mathf.Clamp01(
                    cycleTicks /
                    (float)TotalCycleTicks);
            }
        }

        internal float FillProgress
        {
            get
            {
                if (!cycleActive ||
                    cycleTicks <= SealTicks)
                {
                    return 0f;
                }

                if (cycleTicks >=
                    SealTicks + FloodTicks)
                {
                    return 1f;
                }

                return Mathf.Clamp01(
                    (cycleTicks - SealTicks) /
                    (float)FloodTicks);
            }
        }

        internal RDFDollPressStage CurrentStage
        {
            get
            {
                if (!cycleActive)
                    return RDFDollPressStage.Ready;

                if (cycleTicks < SealTicks)
                    return RDFDollPressStage.Sealing;

                if (cycleTicks <
                    SealTicks + FloodTicks)
                {
                    return RDFDollPressStage.Flooding;
                }

                if (cycleTicks <
                    SealTicks +
                    FloodTicks +
                    CureTicks)
                {
                    return RDFDollPressStage.Curing;
                }

                return RDFDollPressStage.Opening;
            }
        }

        public override bool Accepts(
            Thing thing)
        {
            Pawn pawn =
                thing as Pawn;

            return pawn != null &&
                !HasAnyContents &&
                RDFWrappedUtility.CanPressContainedTarget(
                    pawn);
        }

        internal bool TryStartCycle(
            Pawn target)
        {
            if (!CanStartNewCycle ||
                target == null ||
                !target.Spawned ||
                !RDFWrappedUtility.CanPressTarget(target) ||
                target.Map != Map)
            {
                return false;
            }

            Map map =
                target.Map;

            if (!ConsumeRequiredLatex())
            {
                Messages.Message(
                    "RDF Doll Press requires " +
                    RequiredLatexPerCycle +
                    " Latex. Available: " +
                    AvailableLatex +
                    ".",
                    this,
                    MessageTypeDefOf.RejectInput,
                    false);

                return false;
            }

            // The Doll Press strips worn apparel before the target enters the
            // chamber. Apparel is physically dropped around the pawn's current
            // cell so it never travels invisibly inside the vat.
            RDFWrappedUtility.DropWornApparelOnly(
                target);

            try
            {
                if (target.jobs != null &&
                    target.CurJob != null)
                {
                    target.jobs.EndCurrentJob(
                        JobCondition.Succeeded);
                }
            }
            catch
            {
            }

            try
            {
                target.DeSpawn(
                    DestroyMode.Vanish);
            }
            catch (Exception ex)
            {
                Log.Warning(
                    "[RDF Dollpress] Could not place " +
                    target.LabelShort +
                    " into Doll Press: " +
                    ex.Message);

                RefundLatex(
                    RequiredLatexPerCycle);

                return false;
            }

            if (!TryAcceptThing(
                target,
                false))
            {
                try
                {
                    GenSpawn.Spawn(
                        target,
                        InteractionCell,
                        map,
                        WipeMode.Vanish);
                }
                catch
                {
                }

                RefundLatex(
                    RequiredLatexPerCycle);

                return false;
            }

            cycleTicks = 0;
            cycleActive = true;

            Log.Message(
                "[RDF Dollpress] Growth-Vat Doll Press cycle started: target=" +
                target.LabelShort +
                ", press=" +
                thingIDNumber +
                ".");

            return true;
        }

        internal void AbortCycle(
            string reason,
            bool showMessage)
        {
            Pawn target =
                ContainedPawn;

            cycleActive = false;
            cycleTicks = 0;

            if (HasAnyContents &&
                Spawned)
            {
                try
                {
                    EjectContents();
                }
                catch (Exception ex)
                {
                    Log.Warning(
                        "[RDF Dollpress] Doll Press safe eject failed: " +
                        ex.Message);
                }
            }

            if (showMessage &&
                target != null)
            {
                Messages.Message(
                    target.LabelShortCap +
                    "'s Doll Press cycle was aborted" +
                    (string.IsNullOrEmpty(reason)
                        ? "."
                        : " (" + reason + ")."),
                    target,
                    MessageTypeDefOf.NeutralEvent,
                    false);
            }

            if (!string.IsNullOrEmpty(reason))
            {
                Log.Message(
                    "[RDF Dollpress] Doll Press cycle aborted: " +
                    reason +
                    ".");
            }
        }

        private void FinishCycle()
        {
            Pawn target =
                ContainedPawn;

            cycleActive = false;
            cycleTicks = 0;

            if (target == null)
                return;

            try
            {
                EjectContents();
            }
            catch (Exception ex)
            {
                Log.Error(
                    "[RDF Dollpress] Doll Press could not eject completed target: " +
                    ex);

                return;
            }

            if (!target.Spawned ||
                !RDFWrappedUtility.ApplyPressedDoll(
                    target,
                    true))
            {
                Log.Error(
                    "[RDF Dollpress] Doll Press ejected " +
                    target.LabelShort +
                    " but permanent Pressed Doll conversion failed.");

                return;
            }

            Log.Message(
                "[RDF Dollpress] Growth-Vat Doll Press cycle complete: " +
                target.LabelShort +
                " is now permanently Pressed.");
        }

        protected override void Tick()
        {
            base.Tick();

            if (!cycleActive)
                return;

            Pawn target =
                ContainedPawn;

            if (target == null)
            {
                cycleActive = false;
                cycleTicks = 0;
                return;
            }

            if (!PowerAvailable)
            {
                AbortCycle(
                    "power loss",
                    true);
                return;
            }

            cycleTicks++;

            if (cycleTicks >=
                TotalCycleTicks)
            {
                FinishCycle();
            }
        }

        private void DrawRDFChassisTint(
            Vector3 drawLoc)
        {
            if (RDFChassisTintGraphic == null)
                return;

            RDFChassisTintGraphic.Draw(
                drawLoc +
                    Altitudes.AltIncVect *
                    0.65f,
                Rotation,
                this);
        }

        private void DrawLatexFillForeground(
            Vector3 drawLoc)
        {
            float fill =
                FillProgress;

            if (fill <= 0f)
                return;

            int index =
                Mathf.Clamp(
                    Mathf.CeilToInt(
                        fill *
                        FillFrameCount) - 1,
                    0,
                    FillFrameCount - 1);

            Graphic[] set =
                Rotation.IsHorizontal
                    ? FillHorizontal
                    : FillVertical;

            Graphic liquid =
                set[index];

            if (liquid == null)
                return;

            // IMPORTANT v0.3c1a:
            // DrawPhase.Draw happens after the full contained-pawn renderer.
            // The liquid is also deliberately placed several AltInc layers
            // above the pawn and now spans the complete Growth Vat chamber,
            // so body/head/FacialAnimation are all visually below the latex.
            liquid.Draw(
                drawLoc +
                    Altitudes.AltIncVect *
                    6f,
                Rot4.North,
                this);
        }

        private void DrawGrowthVatGlassAndRDFFront(
            Vector3 drawLoc)
        {
            // Real Vanilla Growth Vat glass remains the chamber geometry.
            if (GrowthVatTopGraphic != null)
            {
                GrowthVatTopGraphic.Draw(
                    drawLoc +
                        Altitudes.AltIncVect *
                        7f,
                    Rotation,
                    this);
            }

            // Final black/pink RDF frame goes above glass/pawn/liquid, but its
            // transparent center keeps the occupant fully visible.
            if (RDFChassisFrontGraphic != null)
            {
                RDFChassisFrontGraphic.Draw(
                    drawLoc +
                        Altitudes.AltIncVect *
                        8f,
                    Rotation,
                    this);
            }
        }

        // Vanilla Growth Vat pattern: while occupied, render the held pawn
        // dynamically inside the vat rather than hiding it completely.
        public override void DynamicDrawPhaseAt(
            DrawPhase phase,
            Vector3 drawLoc,
            bool flip = false)
        {
            Pawn target =
                ContainedPawn;

            if (cycleActive &&
                target != null &&
                innerContainer.Contains(target))
            {
                target.Drawer.renderer.DynamicDrawPhaseAt(
                    phase,
                    drawLoc + RDFPawnDrawOffset,
                    null,
                    neverAimWeapon: true);
            }

            base.DynamicDrawPhaseAt(
                phase,
                drawLoc,
                flip);

            if (phase == DrawPhase.Draw)
            {
                // Final foreground order:
                // pawn/face -> liquid latex -> glass -> RDF frame.
                DrawLatexFillForeground(
                    drawLoc);

                DrawGrowthVatGlassAndRDFFront(
                    drawLoc);
            }
        }

        protected override void DrawAt(
            Vector3 drawLoc,
            bool flip = false)
        {
            // Keep the exact Vanilla Biotech Growth Vat body/geometry.
            base.DrawAt(
                drawLoc,
                flip);

            // Re-style that body without replacing it with unrelated concept
            // art. This darkens the vanilla casing and adds RDF black/pink
            // visual language while retaining the proven Growth Vat shape.
            DrawRDFChassisTint(
                drawLoc);
        }

        public override string GetInspectString()
        {
            string text =
                base.GetInspectString();

            string state;

            if (!cycleActive)
            {
                state =
                    PowerAvailable
                        ? "Ready / empty growth vat"
                        : "No power";
            }
            else
            {
                RDFDollPressStage stage =
                    CurrentStage;

                state =
                    stage == RDFDollPressStage.Sealing
                        ? "Sealing vat"
                        : stage == RDFDollPressStage.Flooding
                            ? "Filling with liquid latex (" +
                                Mathf.RoundToInt(
                                    FillProgress * 100f) +
                                "%)"
                            : stage == RDFDollPressStage.Curing
                                ? "Latex full - forming and curing shell"
                                : "Opening vat";

                state +=
                    " | cycle " +
                    Mathf.RoundToInt(
                        CycleProgress * 100f) +
                    "%";
            }

            if (!text.NullOrEmpty())
                text += "\n";

            text +=
                "RDF Doll Press: " +
                state;

            text +=
                "\nLatex stock: " +
                AvailableLatex +
                " / " +
                RequiredLatexPerCycle +
                " required per press";

            return text;
        }

        public override void ExposeData()
        {
            base.ExposeData();

            Scribe_Values.Look(
                ref cycleActive,
                "rdfDollPressCycleActive",
                false);

            Scribe_Values.Look(
                ref cycleTicks,
                "rdfDollPressCycleTicks",
                0);
        }

        public override void Destroy(
            DestroyMode mode =
                DestroyMode.Vanish)
        {
            if (HasAnyContents)
            {
                AbortCycle(
                    "machine destroyed",
                    false);
            }

            base.Destroy(mode);
        }


    }

    public class JobDriver_RDFOperateDollPress :
        JobDriver
    {
        private int waitStartTick;

        private Pawn TargetPawn
        {
            get
            {
                return job.GetTarget(
                    TargetIndex.A).Pawn;
            }
        }

        private Building_RDFDollPress Press
        {
            get
            {
                return job.GetTarget(
                    TargetIndex.B).Thing
                    as Building_RDFDollPress;
            }
        }

        public override bool TryMakePreToilReservations(
            bool errorOnFailed)
        {
            return pawn.Reserve(
                    job.GetTarget(TargetIndex.B),
                    job,
                    1,
                    -1,
                    null,
                    errorOnFailed) &&
                pawn.Reserve(
                    job.GetTarget(TargetIndex.A),
                    job,
                    1,
                    -1,
                    null,
                    errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(
                TargetIndex.B);

            yield return Toils_Goto.GotoThing(
                TargetIndex.B,
                PathEndMode.Touch);

            Toil waitForTarget =
                ToilMaker.MakeToil(
                    "RDF_WaitForDollPressTarget");

            waitForTarget.initAction =
                delegate
                {
                    waitStartTick =
                        Find.TickManager.TicksGame;
                };

            waitForTarget.tickAction =
                delegate
                {
                    Pawn target = TargetPawn;
                    Building_RDFDollPress press =
                        Press;

                    if (target == null ||
                        press == null ||
                        !target.Spawned ||
                        !RDFWrappedUtility.CanPressTarget(
                            target))
                    {
                        EndJobWith(
                            JobCondition.Incompletable);
                        return;
                    }

                    pawn.rotationTracker.FaceTarget(
                        press);

                    if (target.Position ==
                        press.InteractionCell)
                    {
                        ReadyForNextToil();
                        return;
                    }

                    if (Find.TickManager.TicksGame -
                        waitStartTick > 1800)
                    {
                        EndJobWith(
                            JobCondition.Incompletable);
                    }
                };

            waitForTarget.defaultCompleteMode =
                ToilCompleteMode.Never;

            yield return waitForTarget;

            Toil start =
                ToilMaker.MakeToil(
                    "RDF_StartDollPressCycle");

            start.initAction =
                delegate
                {
                    Building_RDFDollPress press =
                        Press;

                    Pawn target =
                        TargetPawn;

                    if (press == null ||
                        target == null ||
                        !press.TryStartCycle(target))
                    {
                        EndJobWith(
                            JobCondition.Incompletable);
                    }
                };

            start.defaultCompleteMode =
                ToilCompleteMode.Instant;

            yield return start;

            Toil operate =
                ToilMaker.MakeToil(
                    "RDF_OperateDollPressCycle");

            operate.tickAction =
                delegate
                {
                    Building_RDFDollPress press =
                        Press;

                    Pawn target =
                        TargetPawn;

                    if (press == null)
                    {
                        EndJobWith(
                            JobCondition.Incompletable);
                        return;
                    }

                    pawn.rotationTracker.FaceTarget(
                        press);

                    if (press.CycleProgress > 0f)
                        return;

                    if (target != null &&
                        RDFWrappedUtility.IsPressedDoll(
                            target))
                    {
                        EndJobWith(
                            JobCondition.Succeeded);
                    }
                    else
                    {
                        EndJobWith(
                            JobCondition.Incompletable);
                    }
                };

            operate.defaultCompleteMode =
                ToilCompleteMode.Never;

            yield return operate;
        }
    }


    public class JobDriver_RDFWaitForDollPress :
        JobDriver
    {
        public override bool TryMakePreToilReservations(
            bool errorOnFailed)
        {
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            yield return Toils_Goto.GotoCell(
                TargetIndex.A,
                PathEndMode.OnCell);

            Toil wait =
                ToilMaker.MakeToil(
                    "RDF_TargetWaitForDollPress");

            wait.tickAction =
                delegate
                {
                    Pawn operatorPawn =
                        job.GetTarget(
                            TargetIndex.B).Pawn;

                    if (operatorPawn == null ||
                        operatorPawn.Dead ||
                        operatorPawn.CurJob == null ||
                        operatorPawn.CurJob.def !=
                            RDFWrappedDefOf.RDF_OperateDollPress)
                    {
                        pawn.jobs.EndCurrentJob(
                            JobCondition.Incompletable);
                    }
                };

            wait.defaultCompleteMode =
                ToilCompleteMode.Never;

            yield return wait;
        }
    }


    public class FloatMenuOptionProvider_RDFDollPress :
        FloatMenuOptionProvider
    {
        protected override bool Drafted
        {
            get { return true; }
        }

        protected override bool Undrafted
        {
            get { return true; }
        }

        protected override bool Multiselect
        {
            get { return false; }
        }

        public override bool SelectedPawnValid(
            Pawn pawn,
            FloatMenuContext context)
        {
            return base.SelectedPawnValid(
                    pawn,
                    context) &&
                RDFWrappedUtility.CanOperateDollPress(
                    pawn);
        }

        public override IEnumerable<FloatMenuOption> GetOptionsFor(
            Thing clickedThing,
            FloatMenuContext context)
        {
            Building_RDFDollPress press =
                clickedThing
                as Building_RDFDollPress;

            if (press == null ||
                clickedThing.def !=
                    RDFWrappedDefOf.RDF_DollPress)
            {
                yield break;
            }

            Pawn operatorPawn =
                context.FirstSelectedPawn;

            if (!RDFWrappedUtility.CanOperateDollPress(
                operatorPawn))
            {
                yield break;
            }

            if (!press.PowerAvailable)
            {
                yield return new FloatMenuOption(
                    "RDF: Doll Press has no power.",
                    null);

                yield break;
            }

            if (!press.CanStartNewCycle)
            {
                yield return new FloatMenuOption(
                    "RDF: Doll Press is already occupied or running.",
                    null);

                yield break;
            }

            if (!press.HasRequiredLatex)
            {
                yield return new FloatMenuOption(
                    "RDF: Doll Press needs " +
                    Building_RDFDollPress.RequiredLatexPerCycle +
                    " Latex (" +
                    press.AvailableLatex +
                    " available).",
                    null);

                yield break;
            }

            List<Pawn> candidates =
                RDFWrappedUtility.PressablePawnsFor(
                    operatorPawn,
                    press);

            if (candidates.Count == 0)
            {
                yield return new FloatMenuOption(
                    "RDF: No eligible adult colonist or prisoner can be pressed.",
                    null);

                yield break;
            }

            for (int i = 0;
                i < candidates.Count;
                i++)
            {
                Pawn localTarget =
                    candidates[i];

                if (!operatorPawn.CanReserveAndReach(
                    press,
                    PathEndMode.Touch,
                    Danger.Deadly))
                {
                    yield return new FloatMenuOption(
                        "RDF: Press " +
                        localTarget.LabelShortCap +
                        " (cannot reach press)",
                        null);

                    continue;
                }

                if (!operatorPawn.CanReserveAndReach(
                    localTarget,
                    PathEndMode.Touch,
                    Danger.Deadly))
                {
                    yield return new FloatMenuOption(
                        "RDF: Press " +
                        localTarget.LabelShortCap +
                        " (cannot reach target)",
                        null);

                    continue;
                }

                Pawn localOperator =
                    operatorPawn;

                yield return
                    FloatMenuUtility.DecoratePrioritizedTask(
                        new FloatMenuOption(
                            "RDF: Permanently press " +
                            localTarget.LabelShortCap,
                            delegate
                            {
                                RDFWrappedUtility.StartDollPressJobs(
                                    localOperator,
                                    localTarget,
                                    press);
                            },
                            MenuOptionPriority.High),
                        localOperator,
                        press,
                        "ReservedBy");
            }
        }
    }


    // -----------------------------------------------------------------
    // v0.2b Pressed Doll ownership.
    //
    // Normal gameplay:
    //   select an eligible player colonist -> right-click an UNCLAIMED
    //   Pressed Doll -> RDF: Claim ownership
    //
    // Claiming is immediate in this first ownership-core pass. Owner policy
    // enforcement/settings are v0.2b1 and are deliberately not invented here.
    // -----------------------------------------------------------------
    public class FloatMenuOptionProvider_RDFPressedOwnership :
        FloatMenuOptionProvider
    {
        protected override bool Drafted
        {
            get { return true; }
        }

        protected override bool Undrafted
        {
            get { return true; }
        }

        protected override bool Multiselect
        {
            get { return false; }
        }

        public override bool SelectedPawnValid(
            Pawn pawn,
            FloatMenuContext context)
        {
            return base.SelectedPawnValid(pawn, context) &&
                RDFWrappedUtility.CanOwnPressedDoll(pawn);
        }

        private static void OpenTransferMenu(
            Pawn currentOwner,
            Pawn doll)
        {
            List<FloatMenuOption> options =
                new List<FloatMenuOption>();

            if (currentOwner == null ||
                doll == null ||
                currentOwner.Map == null)
            {
                return;
            }

            IReadOnlyList<Pawn> pawns =
                currentOwner.Map.mapPawns.AllPawnsSpawned;

            for (int i = 0;
                i < pawns.Count;
                i++)
            {
                Pawn candidate =
                    pawns[i];

                if (candidate == currentOwner ||
                    candidate == doll ||
                    !RDFWrappedUtility.CanOwnPressedDoll(
                        candidate))
                {
                    continue;
                }

                Pawn localNewOwner =
                    candidate;

                options.Add(
                    new FloatMenuOption(
                        "Transfer to " +
                        localNewOwner.LabelShortCap,
                        delegate
                        {
                            RDFWrappedUtility.TransferPressedDollOwnership(
                                currentOwner,
                                localNewOwner,
                                doll,
                                true);
                        }));
            }

            if (options.Count == 0)
            {
                options.Add(
                    new FloatMenuOption(
                        "No eligible new owner on this map",
                        null));
            }

            Find.WindowStack.Add(
                new FloatMenu(options));
        }

        public override IEnumerable<FloatMenuOption> GetOptionsFor(
            Pawn clickedPawn,
            FloatMenuContext context)
        {
            if (clickedPawn == null ||
                !RDFWrappedUtility.IsPressedDoll(clickedPawn))
            {
                yield break;
            }

            Pawn selected =
                context.FirstSelectedPawn;

            if (!RDFWrappedUtility.CanOwnPressedDoll(
                selected))
            {
                yield break;
            }

            HediffComp_RDFPressedDollData data =
                RDFWrappedUtility.GetPressedDollData(
                    clickedPawn);

            if (data == null)
                yield break;

            Pawn currentOwner =
                data.OwnerPawn;

            if (currentOwner != null)
            {
                if (currentOwner != selected)
                {
                    yield return new FloatMenuOption(
                        "RDF: " +
                        clickedPawn.LabelShortCap +
                        " is owned by " +
                        currentOwner.LabelShortCap,
                        null);

                    yield break;
                }

                Pawn localOwner =
                    currentOwner;
                Pawn localDoll =
                    clickedPawn;

                yield return new FloatMenuOption(
                    "RDF: Transfer ownership of " +
                    localDoll.LabelShortCap +
                    "...",
                    delegate
                    {
                        OpenTransferMenu(
                            localOwner,
                            localDoll);
                    },
                    MenuOptionPriority.High);

                yield break;
            }

            Pawn claimOwner =
                selected;
            Pawn claimDoll =
                clickedPawn;

            yield return new FloatMenuOption(
                "RDF: Claim ownership of " +
                claimDoll.LabelShortCap,
                delegate
                {
                    RDFWrappedUtility.ClaimPressedDoll(
                        claimOwner,
                        claimDoll,
                        true);
                },
                MenuOptionPriority.High);
        }
    }

    internal static class RDFPressedSaleUtility
    {
        internal static IEnumerable<Pawn> AppendSellablePressedDolls(
            IEnumerable<Pawn> original,
            Map map)
        {
            HashSet<Pawn> seen =
                new HashSet<Pawn>();

            if (original != null)
            {
                foreach (Pawn pawn in original)
                {
                    if (pawn == null)
                        continue;

                    if (seen.Add(pawn))
                        yield return pawn;
                }
            }

            if (map == null)
                yield break;

            IReadOnlyList<Pawn> pawns =
                map.mapPawns.AllPawnsSpawned;

            for (int i = 0;
                i < pawns.Count;
                i++)
            {
                Pawn pawn =
                    pawns[i];

                if (pawn == null ||
                    pawn.Dead ||
                    pawn.Downed ||
                    !pawn.Spawned ||
                    pawn.Faction != Faction.OfPlayer ||
                    !RDFWrappedUtility.IsPressedDoll(pawn) ||
                    seen.Contains(pawn))
                {
                    continue;
                }

                seen.Add(pawn);
                yield return pawn;
            }
        }
    }


    [HarmonyPatch(
        typeof(TradeUtility),
        "AllSellableColonyPawns")]
    internal static class Patch_TradeUtility_AllSellableColonyPawns_RDFPressed
    {
        private static void Postfix(
            Map map,
            ref IEnumerable<Pawn> __result)
        {
            __result =
                RDFPressedSaleUtility.AppendSellablePressedDolls(
                    __result,
                    map);
        }
    }


    [HarmonyPatch(
        typeof(Pawn),
        "PreTraded")]
    internal static class Patch_Pawn_PreTraded_RDFPressedSale
    {
        private static void Postfix(
            Pawn __instance,
            TradeAction action)
        {
            if (action != TradeAction.PlayerSells ||
                __instance == null ||
                !RDFWrappedUtility.IsPressedDoll(
                    __instance))
            {
                return;
            }

            HediffComp_RDFPressedDollData data =
                RDFWrappedUtility.GetPressedDollData(
                    __instance);

            if (data == null)
                return;

            Pawn previousOwner =
                data.OwnerPawn;

            data.SetOwner(
                null);

            Log.Message(
                "[RDF Dollpress] Pressed Doll sold through vanilla trade: doll=" +
                __instance.LabelShort +
                ", previousOwner=" +
                (previousOwner == null
                    ? "none"
                    : previousOwner.LabelShort) +
                ".");
        }
    }


    // -----------------------------------------------------------------
    // Wrapped pawns must not repeatedly generate vanilla outfit-upgrade jobs.
    //
    // The existing Pawn_ApparelTracker.Wear patch is only the final safety
    // barrier.  Without this AI-level guard, JobGiver_OptimizeApparel can keep
    // finding clothing, walk to it, and fail at the Wear step forever.
    //
    // This mirrors the already proven RDF Clothes OptimizeApparel integration:
    // prevent the job/candidate from being selected in the first place.
    // -----------------------------------------------------------------
    // -----------------------------------------------------------------
    // v0.3c1a Pressed Doll work/action whitelist.
    //
    // The shell may perform ONLY these normal colony work categories:
    //   - Childcare
    //   - Hauling
    //   - Cleaning
    //
    // Rescue is explicitly allowed as a non-WorkType emergency action.
    // Owner-authorized RJW service remains governed by the existing Sex /
    // Owner Service policy system and is not treated as normal colony work.
    //
    // Everything else remains unavailable even if the player attempts to
    // issue the work order manually. This is a hard shell capability limit,
    // not merely a work-priority preference.
    // -----------------------------------------------------------------
    internal static class RDFPressedWorkWhitelist
    {
        internal static bool IsAllowedWorkType(
            WorkTypeDef workType)
        {
            if (workType == null)
                return false;

            string n =
                workType.defName ?? string.Empty;

            return string.Equals(
                    n,
                    "Childcare",
                    StringComparison.Ordinal) ||
                string.Equals(
                    n,
                    "Hauling",
                    StringComparison.Ordinal) ||
                string.Equals(
                    n,
                    "Cleaning",
                    StringComparison.Ordinal);
        }

        internal static bool IsRescueJob(
            Job job)
        {
            if (job == null ||
                job.def == null)
            {
                return false;
            }

            return string.Equals(
                job.def.defName,
                "Rescue",
                StringComparison.Ordinal);
        }

        internal static bool IsAllowedWorkJob(
            Job job)
        {
            if (job == null ||
                job.def == null)
            {
                return false;
            }

            if (IsRescueJob(job))
                return true;

            WorkGiverDef giver =
                job.workGiverDef;

            if (giver == null)
                return false;

            return IsAllowedWorkType(
                giver.workType);
        }

        internal static bool IsDisallowedWorkJob(
            Job job)
        {
            if (job == null ||
                job.def == null ||
                IsRescueJob(job))
            {
                return false;
            }

            WorkGiverDef giver =
                job.workGiverDef;

            if (giver == null)
                return false;

            return !IsAllowedWorkType(
                giver.workType);
        }

        internal static string AllowedSummary
        {
            get
            {
                return "Childcare, Rescue, Hauling, Cleaning, plus owner-authorized service";
            }
        }
    }


    [HarmonyPatch(typeof(JobGiver_OptimizeApparel), "TryGiveJob")]
    internal static class Patch_RDFWrapped_NoOptimizeApparelJob
    {
        [HarmonyPriority(Priority.First)]
        static bool Prefix(Pawn pawn, ref Job __result)
        {
            if (!RDFWrappedUtility.IsWrapped(pawn) &&
                !RDFWrappedUtility.IsPressedDoll(pawn))
                return true;

            __result = null;
            return false;
        }
    }

    [HarmonyPatch(typeof(JobGiver_OptimizeApparel), "ApparelScoreRaw")]
    internal static class Patch_RDFWrapped_NoOptimizeApparelScore
    {
        [HarmonyPriority(Priority.Last)]
        static void Postfix(Pawn pawn, Apparel ap, ref float __result)
        {
            if (RDFWrappedUtility.IsWrapped(pawn) ||
                RDFWrappedUtility.IsPressedDoll(pawn))
                __result = -100000f;
        }
    }

    [HarmonyPatch(typeof(Pawn_ApparelTracker), "Wear")]
    internal static class Patch_RDFWrapped_BlockApparel
    {
        static bool Prefix(Pawn_ApparelTracker __instance)
        {
            return __instance == null || (!RDFWrappedUtility.IsWrapped(__instance.pawn) && !RDFWrappedUtility.IsPressedDoll(__instance.pawn));
        }
    }

    [HarmonyPatch(typeof(Pawn_EquipmentTracker), "AddEquipment")]
    internal static class Patch_RDFWrapped_BlockEquipment
    {
        static bool Prefix(Pawn_EquipmentTracker __instance)
        {
            return __instance == null || (!RDFWrappedUtility.IsWrapped(__instance.pawn) && !RDFWrappedUtility.IsPressedDoll(__instance.pawn));
        }
    }

    [HarmonyPatch(typeof(Pawn), "WorkTagIsDisabled")]
    internal static class Patch_RDFWrapped_WorkTagIsDisabled
    {
        static void Postfix(
            Pawn __instance,
            WorkTags __0,
            ref bool __result)
        {
            if (RDFWrappedUtility.IsPressedDoll(__instance))
            {
                // Pressed Doll remains completely non-violent. Do NOT blanket
                // disable all WorkTags here: v0.3c1a needs Childcare, Hauling
                // and Cleaning to reach their normal WorkGivers. Exact normal
                // work availability is restricted by WorkTypeIsDisabled below.
                if ((__0 & WorkTags.Violent) != 0)
                    __result = true;

                return;
            }

            if (RDFWrappedUtility.IsWrapped(__instance) &&
                (__0 & WorkTags.Violent) != 0)
            {
                __result = true;
            }
        }
    }

    [HarmonyPatch(typeof(Pawn), "get_CombinedDisabledWorkTags")]
    internal static class Patch_RDFWrapped_CombinedDisabledWorkTags
    {
        static void Postfix(
            Pawn __instance,
            ref WorkTags __result)
        {
            if (RDFWrappedUtility.IsPressedDoll(__instance))
            {
                // Preserve any pre-existing incapabilities but add the absolute
                // RDF prohibition on violence. Do not return WorkTags(-1), or
                // the approved v0.3c1a WorkTypes can never generate jobs.
                __result |= WorkTags.Violent;
                return;
            }

            if (RDFWrappedUtility.IsWrapped(__instance))
                __result |= WorkTags.Violent;
        }
    }

    [HarmonyPatch(typeof(Pawn), "WorkTypeIsDisabled")]
    internal static class Patch_RDFPressed_WorkTypeWhitelist
    {
        [HarmonyPriority(Priority.Last)]
        static void Postfix(
            Pawn __instance,
            WorkTypeDef __0,
            ref bool __result)
        {
            if (!RDFWrappedUtility.IsPressedDoll(__instance))
                return;

            if (!RDFPressedWorkWhitelist.IsAllowedWorkType(__0))
            {
                // Hard maximum: every normal WorkType outside the four approved
                // action families remains disabled.
                __result = true;
                return;
            }

            // For an allowed WorkType, preserve genuine non-RDF incapabilities
            // from the pawn/race/backstory. The RDF blanket WorkTags(-1) was
            // removed above, so valid allowed types can naturally be enabled.
        }
    }

    [HarmonyPatch(typeof(Pawn), "GetGizmos")]
    internal static class Patch_RDFPressed_OwnerControlGizmos
    {
        static void Postfix(Pawn __instance, ref IEnumerable<Gizmo> __result)
        {
            __result = Append(__result, __instance);
        }

        private static IEnumerable<Gizmo> Append(IEnumerable<Gizmo> original, Pawn pawn)
        {
            if (original != null)
            {
                foreach (Gizmo gizmo in original)
                    yield return gizmo;
            }

            // Normal gameplay Owner control gizmos.
            if (pawn != null &&
                pawn.RaceProps != null &&
                pawn.RaceProps.Humanlike &&
                pawn.Faction == Faction.OfPlayer &&
                !pawn.IsPrisoner &&
                !RDFWrappedUtility.IsPressedDoll(pawn) &&
                !RDFWrappedUtility.IsWrapped(pawn))
            {
                foreach (Pawn ownedDoll in
                    RDFWrappedUtility.OwnedPressedDollsOnMap(pawn))
                {
                    Pawn localOwner = pawn;
                    Pawn localDoll = ownedDoll;

                    HediffComp_RDFPressedDollData data =
                        RDFWrappedUtility.GetPressedDollData(
                            localDoll);

                    if (data == null)
                        continue;

                    Command_Action control =
                        new Command_Action();

                    control.defaultLabel =
                        "RDF: " +
                        localDoll.LabelShortCap +
                        " - " +
                        (data.ControlMode ==
                            RDFPressedControlMode.PlayerDecides
                            ? "Player decides"
                            : "Owner decides");

                    control.defaultDesc =
                        "Open the control panel for " +
                        localDoll.LabelShortCap +
                        ". Configure whether the owner chooses the rules or the player gives the owner's instructions.";

                    control.action = delegate
                    {
                        RDFWrappedUtility.OpenPressedDollSettings(
                            localOwner,
                            localDoll);
                    };

                    yield return control;
                }
            }


        }
    }
}

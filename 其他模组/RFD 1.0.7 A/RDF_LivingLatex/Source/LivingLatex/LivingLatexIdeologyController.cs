#nullable disable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;

namespace LivingLatex
{
    public sealed class LivingLatexIdeologyPawnState : IExposable
    {
        public int lastCatsuitSeenTick = -1;
        public int nextFirstBondingConsumeTick = -1;
        public int nextIdeologyUpdateTick = -1;
        public int lastRoleWarningTick = -1;
        public int firstBondingSubjectUntilTick = -1;

        public void ExposeData()
        {
            Scribe_Values.Look(ref lastCatsuitSeenTick, "lastCatsuitSeenTick", -1);
            Scribe_Values.Look(ref nextFirstBondingConsumeTick, "nextFirstBondingConsumeTick", -1);
            Scribe_Values.Look(ref nextIdeologyUpdateTick, "nextIdeologyUpdateTick", -1);
            Scribe_Values.Look(ref lastRoleWarningTick, "lastRoleWarningTick", -1);
            Scribe_Values.Look(ref firstBondingSubjectUntilTick, "firstBondingSubjectUntilTick", -1);
        }
    }

    public sealed class LivingLatexIdeologyGameComponent : GameComponent
    {
        private const int TickInterval = 250;
        private const int TicksPerDay = 60000;
        private const int GraceTicks = 20000;
        private const float StandardPerDay = 0.10f;
        private const float TransparentPerDay = 1f / 12f;
        private const float MatchingFullSetFactor = 1.20f;

        private const string DollMasterRoleDefName = "LL_IdeoRole_DollMaster";
        private const string RubberDollRoleDefName = "LL_IdeoRole_RubberDoll";
        private const string FirstBondingPreceptDefName = "LL_Ritual_FirstBonding";
        private const string FirstBondingBehaviorDefName = "LL_RitualBehavior_FirstBonding";
        private const string FirstBondingPatternDefName = "LL_RitualPattern_FirstBonding";
        private const string FirstBondingSubjectRoleId = "subject";

        private Dictionary<int, LivingLatexIdeologyPawnState> states = new Dictionary<int, LivingLatexIdeologyPawnState>();

        private static ThingDef StandardCatsuit => DefDatabase<ThingDef>.GetNamedSilentFail("LL_LivingLatexCatsuit");
        private static ThingDef StandardHarness => DefDatabase<ThingDef>.GetNamedSilentFail("LL_LivingLatexHarness");
        private static ThingDef StandardMask => DefDatabase<ThingDef>.GetNamedSilentFail("LL_LivingLatexKittenMask");
        private static ThingDef TransparentCatsuit => DefDatabase<ThingDef>.GetNamedSilentFail("LL_TransparentLivingLatexCatsuit");
        private static ThingDef TransparentHarness => DefDatabase<ThingDef>.GetNamedSilentFail("LL_TransparentLivingLatexHarness");
        private static ThingDef TransparentMask => DefDatabase<ThingDef>.GetNamedSilentFail("LL_TransparentLivingLatexKittenMask");

        private static HediffDef StandardBonding => DefDatabase<HediffDef>.GetNamedSilentFail("LL_LivingLatexBonding");
        private static HediffDef TransparentBonding => DefDatabase<HediffDef>.GetNamedSilentFail("LL_TransparentLivingLatexBonding");
        private static HediffDef OralIntegration => DefDatabase<HediffDef>.GetNamedSilentFail("LL_LatexOralIntegration");
        private static HediffDef RearIntegration => DefDatabase<HediffDef>.GetNamedSilentFail("LL_LatexAnalIntegration");
        private static HediffDef VaginalIntegration => DefDatabase<HediffDef>.GetNamedSilentFail("LL_LatexVaginalIntegration");
        private static HediffDef PenileIntegration => DefDatabase<HediffDef>.GetNamedSilentFail("LL_LatexPenileIntegration");
        private static HediffDef RubberDollSymbiosis => DefDatabase<HediffDef>.GetNamedSilentFail("LL_RubberDollSymbiosis");
        private static GeneDef RubberDollGene => DefDatabase<GeneDef>.GetNamedSilentFail("LL_RubberDoll");

        private static ThoughtDef IdeoTransformationThought => DefDatabase<ThoughtDef>.GetNamedSilentFail("LL_Memory_IdeoTransformation");
        private static ThoughtDef IdeoApparelThought => DefDatabase<ThoughtDef>.GetNamedSilentFail("LL_Memory_IdeoApparel");
        private static ThoughtDef IdeoAdaptationThought => DefDatabase<ThoughtDef>.GetNamedSilentFail("LL_Memory_IdeoAdaptation");
        private static ThoughtDef IdeoRubberEnvironmentThought => DefDatabase<ThoughtDef>.GetNamedSilentFail("LL_Memory_IdeoRubberEnvironment");

        private static ThoughtDef FirstBondingAwkward => DefDatabase<ThoughtDef>.GetNamedSilentFail("LL_FirstBonding_Awkward");
        private static ThoughtDef FirstBondingOrdinary => DefDatabase<ThoughtDef>.GetNamedSilentFail("LL_FirstBonding_Ordinary");
        private static ThoughtDef FirstBondingHarmonious => DefDatabase<ThoughtDef>.GetNamedSilentFail("LL_FirstBonding_Harmonious");
        private static ThoughtDef FirstBondingPerfect => DefDatabase<ThoughtDef>.GetNamedSilentFail("LL_FirstBonding_Perfect");

        private static ThingDef RitualCushion => DefDatabase<ThingDef>.GetNamedSilentFail("LL_LivingLatexRitualCushion");
        private static ThingDef CommunionSeat => DefDatabase<ThingDef>.GetNamedSilentFail("LL_LatexCommunionSeat");
        private static ThingDef SymbiosisAltar => DefDatabase<ThingDef>.GetNamedSilentFail("LL_SymbiosisAltar");
        private static ThingDef SymbiosisIdeogram => DefDatabase<ThingDef>.GetNamedSilentFail("LL_LivingSymbiosisIdeogram");

        public LivingLatexIdeologyGameComponent(Game game) { }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref states, "livingLatexIdeologyStates", LookMode.Value, LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.LoadingVars && states == null)
                states = new Dictionary<int, LivingLatexIdeologyPawnState>();
        }

        public override void GameComponentTick()
        {
            base.GameComponentTick();
            if (!ModsConfig.IdeologyActive)
                return;

            int now = Find.TickManager.TicksGame;
            if (now % TickInterval != 0)
                return;

            TrackActiveFirstBondingSubjects(now);

            IReadOnlyList<Pawn> pawns = LivingLatexPerformanceCache.EligiblePawns(now);
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                try
                {
                    ProcessPawn(pawn, now);
                }
                catch (Exception ex)
                {
                    Log.ErrorOnce("[Living Latex] Ideology controller failed for " + pawn.LabelShort + ": " + ex, 0x4C4C04B0 ^ pawn.thingIDNumber);
                }
            }
        }

        private static bool Eligible(Pawn pawn)
        {
            return pawn != null && !pawn.Dead && pawn.RaceProps != null && pawn.RaceProps.Humanlike
                && pawn.health != null && pawn.apparel != null;
        }

        private LivingLatexIdeologyPawnState StateFor(Pawn pawn)
        {
            LivingLatexIdeologyPawnState state;
            if (!states.TryGetValue(pawn.thingIDNumber, out state) || state == null)
            {
                state = new LivingLatexIdeologyPawnState();
                states[pawn.thingIDNumber] = state;
            }
            return state;
        }

        private void ProcessPawn(Pawn pawn, int now)
        {
            LivingLatexIdeologyPawnState state = StateFor(pawn);

            LivingLatexWornSnapshot worn = LivingLatexPerformanceCache.Worn(pawn, now);
            Apparel stdSuit = worn.standardCatsuit;
            Apparel trSuit = worn.transparentCatsuit;
            Apparel stdHarness = worn.standardHarness;
            Apparel trHarness = worn.transparentHarness;
            Apparel stdMask = worn.standardMask;
            Apparel trMask = worn.transparentMask;

            bool suitActive = stdSuit != null || trSuit != null;
            bool maskActive = stdMask != null || trMask != null;
            bool transparentSuitActive = trSuit != null;
            bool transparentMaskActive = trMask != null;
            if (suitActive)
                state.lastCatsuitSeenTick = now;

            bool matchingStandardSet = IsMatchingSet(stdSuit, stdHarness, stdMask);
            bool matchingTransparentSet = IsMatchingSet(trSuit, trHarness, trMask);
            float setFactor = (matchingStandardSet || matchingTransparentSet) ? MatchingFullSetFactor : 1f;

            ProcessFirstBondingRitualBoost(pawn, state, now, suitActive, transparentSuitActive, maskActive, transparentMaskActive, setFactor);

            if (state.nextIdeologyUpdateTick < 0 || now >= state.nextIdeologyUpdateTick)
            {
                UpdateLivingSymbiosisThoughts(pawn, stdSuit, stdHarness, stdMask, trSuit, trHarness, trMask);
                EnforceRoleEligibility(pawn, state, suitActive, now);
                state.nextIdeologyUpdateTick = now + 1000;
            }
        }

        private void TrackActiveFirstBondingSubjects(int now)
        {
            // The XML role is a normal RitualRoleColonist. We intentionally use
            // reflection only for the active LordJob/assignment lookup so this
            // remains tolerant of small RimWorld ritual API layout changes.
            foreach (Map map in Find.Maps)
            {
                if (map == null)
                    continue;

                foreach (object lord in EnumerateMemberCollection(map, "lord"))
                {
                    if (lord == null)
                        continue;

                    object ritualJob = FindRitualJobObject(lord);
                    if (ritualJob == null || !ObjectGraphContainsAnyDefName(
                        ritualJob,
                        new[] { FirstBondingPreceptDefName, FirstBondingBehaviorDefName, FirstBondingPatternDefName },
                        3))
                        continue;

                    object assignments = FindAssignmentsObject(ritualJob);
                    if (assignments == null)
                        assignments = FindAssignmentsObject(lord);
                    if (assignments == null)
                        continue;

                    foreach (Pawn subject in GetAssignedPawnsForRole(assignments, FirstBondingSubjectRoleId))
                    {
                        if (subject == null || subject.Dead)
                            continue;

                        LivingLatexIdeologyPawnState state = StateFor(subject);

                        // Refresh this throughout the active ritual and retain
                        // it for one in-game day so the result memory can be
                        // consumed after Lord cleanup/order-of-operations.
                        state.firstBondingSubjectUntilTick = now + TicksPerDay;
                    }
                }
            }
        }

        private static object FindRitualJobObject(object lord)
        {
            if (lord == null)
                return null;

            // Sometimes the Lord itself exposes the job, sometimes a private
            // member does. Find any immediate member whose runtime type name
            // includes LordJob_Ritual.
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            foreach (FieldInfo field in lord.GetType().GetFields(flags))
            {
                try
                {
                    object value = field.GetValue(lord);
                    if (value != null && value.GetType().Name.Contains("LordJob_Ritual"))
                        return value;
                }
                catch { }
            }

            foreach (PropertyInfo prop in lord.GetType().GetProperties(flags))
            {
                if (!prop.CanRead || prop.GetIndexParameters().Length != 0)
                    continue;

                try
                {
                    object value = prop.GetValue(lord, null);
                    if (value != null && value.GetType().Name.Contains("LordJob_Ritual"))
                        return value;
                }
                catch { }
            }

            if (lord.GetType().Name.Contains("LordJob_Ritual"))
                return lord;

            return null;
        }

        private static object FindAssignmentsObject(object owner)
        {
            if (owner == null)
                return null;

            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            foreach (FieldInfo field in owner.GetType().GetFields(flags))
            {
                if (!field.Name.ToLowerInvariant().Contains("assign"))
                    continue;

                try
                {
                    object value = field.GetValue(owner);
                    if (value != null && value.GetType().Name.Contains("RitualRoleAssignments"))
                        return value;
                }
                catch { }
            }

            foreach (PropertyInfo prop in owner.GetType().GetProperties(flags))
            {
                if (!prop.CanRead || prop.GetIndexParameters().Length != 0
                    || !prop.Name.ToLowerInvariant().Contains("assign"))
                    continue;

                try
                {
                    object value = prop.GetValue(owner, null);
                    if (value != null && value.GetType().Name.Contains("RitualRoleAssignments"))
                        return value;
                }
                catch { }
            }

            return null;
        }

        private static IEnumerable<Pawn> GetAssignedPawnsForRole(object assignments, string roleId)
        {
            if (assignments == null || string.IsNullOrEmpty(roleId))
                yield break;

            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            // RimWorld 1.6 exposes AssignedPawns; invoke whichever overload is
            // compatible, without hard-coding its exact signature.
            foreach (MethodInfo method in assignments.GetType().GetMethods(flags)
                .Where(m => m.Name == "AssignedPawns"))
            {
                ParameterInfo[] pars = method.GetParameters();
                object[] args = new object[pars.Length];
                bool compatible = true;

                for (int i = 0; i < pars.Length; i++)
                {
                    Type t = pars[i].ParameterType;
                    if (t == typeof(string))
                    {
                        args[i] = roleId;
                    }
                    else if (pars[i].HasDefaultValue)
                    {
                        args[i] = pars[i].DefaultValue;
                    }
                    else
                    {
                        compatible = false;
                        break;
                    }
                }

                if (!compatible)
                    continue;

                object result = null;
                try { result = method.Invoke(assignments, args); } catch { }

                IEnumerable enumerable = result as IEnumerable;
                if (enumerable == null)
                    continue;

                foreach (object item in enumerable)
                    if (item is Pawn pawn)
                        yield return pawn;

                yield break;
            }

            // Fallback: scan the assignment object graph for a collection entry
            // where the role/id is "subject" and a Pawn is stored alongside it.
            foreach (object candidate in EnumerateMemberCollection(assignments, "assign"))
            {
                if (candidate == null)
                    continue;

                if (!ObjectGraphContainsString(candidate, roleId, 2))
                    continue;

                Pawn pawn = FindPawnInObjectGraph(candidate, 2);
                if (pawn != null)
                    yield return pawn;
            }
        }

        private static bool ObjectGraphContainsAnyDefName(object obj, IEnumerable<string> defNames, int depth)
        {
            if (obj == null || depth < 0)
                return false;

            HashSet<string> wanted = new HashSet<string>(defNames);
            HashSet<object> visited = new HashSet<object>();
            return ObjectGraphContainsAnyDefNameInner(obj, wanted, depth, visited);
        }

        private static bool ObjectGraphContainsAnyDefNameInner(object obj, HashSet<string> wanted, int depth, HashSet<object> visited)
        {
            if (obj == null || depth < 0 || visited.Contains(obj))
                return false;

            visited.Add(obj);

            string dn = GetDefName(obj);
            if (!string.IsNullOrEmpty(dn) && wanted.Contains(dn))
                return true;

            if (depth == 0 || obj is string || obj.GetType().IsPrimitive)
                return false;

            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            foreach (FieldInfo field in obj.GetType().GetFields(flags))
            {
                object value = null;
                try { value = field.GetValue(obj); } catch { }
                if (ValueGraphContainsDefName(value, wanted, depth - 1, visited))
                    return true;
            }

            foreach (PropertyInfo prop in obj.GetType().GetProperties(flags))
            {
                if (!prop.CanRead || prop.GetIndexParameters().Length != 0)
                    continue;

                object value = null;
                try { value = prop.GetValue(obj, null); } catch { }
                if (ValueGraphContainsDefName(value, wanted, depth - 1, visited))
                    return true;
            }

            return false;
        }

        private static bool ValueGraphContainsDefName(object value, HashSet<string> wanted, int depth, HashSet<object> visited)
        {
            if (value == null)
                return false;

            IEnumerable enumerable = value as IEnumerable;
            if (enumerable != null && !(value is string))
            {
                int checkedCount = 0;
                foreach (object item in enumerable)
                {
                    if (++checkedCount > 64)
                        break;
                    if (ObjectGraphContainsAnyDefNameInner(item, wanted, depth, visited))
                        return true;
                }
                return false;
            }

            return ObjectGraphContainsAnyDefNameInner(value, wanted, depth, visited);
        }

        private static bool ObjectGraphContainsString(object obj, string wanted, int depth)
        {
            if (obj == null || depth < 0)
                return false;
            if (obj is string s)
                return s == wanted;

            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (FieldInfo field in obj.GetType().GetFields(flags))
            {
                try
                {
                    object value = field.GetValue(obj);
                    if (value is string fs && fs == wanted)
                        return true;
                    if (depth > 0 && value != null && !(value is string) && ObjectGraphContainsString(value, wanted, depth - 1))
                        return true;
                }
                catch { }
            }
            foreach (PropertyInfo prop in obj.GetType().GetProperties(flags))
            {
                if (!prop.CanRead || prop.GetIndexParameters().Length != 0)
                    continue;
                try
                {
                    object value = prop.GetValue(obj, null);
                    if (value is string ps && ps == wanted)
                        return true;
                }
                catch { }
            }
            return false;
        }

        private static Pawn FindPawnInObjectGraph(object obj, int depth)
        {
            if (obj == null || depth < 0)
                return null;
            if (obj is Pawn directPawn)
                return directPawn;

            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (FieldInfo field in obj.GetType().GetFields(flags))
            {
                try
                {
                    object value = field.GetValue(obj);
                    if (value is Pawn pawn)
                        return pawn;

                    IEnumerable enumerable = value as IEnumerable;
                    if (depth > 0 && enumerable != null && !(value is string))
                    {
                        foreach (object item in enumerable)
                        {
                            Pawn found = FindPawnInObjectGraph(item, depth - 1);
                            if (found != null)
                                return found;
                        }
                    }
                }
                catch { }
            }
            return null;
        }

        private void ProcessFirstBondingRitualBoost(Pawn pawn, LivingLatexIdeologyPawnState state, int now,
            bool suitActive, bool transparentSuitActive, bool maskActive, bool transparentMaskActive, float setFactor)
        {
            if (pawn.needs?.mood == null || HasHediff(pawn, RubberDollSymbiosis) || state.nextFirstBondingConsumeTick > now)
                return;

            // v0.6a: only the pawn explicitly selected as the First Bonding
            // subject may consume the ritual's transformation-progress bonus.
            if (state.firstBondingSubjectUntilTick < now)
                return;

            MemoryThoughtHandler memories = pawn.needs.mood.thoughts.memories;
            float days;
            if (FirstBondingPerfect != null && memories.NumMemoriesOfDef(FirstBondingPerfect) > 0) days = 1.5f;
            else if (FirstBondingHarmonious != null && memories.NumMemoriesOfDef(FirstBondingHarmonious) > 0) days = 1.0f;
            else if (FirstBondingOrdinary != null && memories.NumMemoriesOfDef(FirstBondingOrdinary) > 0) days = 0.5f;
            else if (FirstBondingAwkward != null && memories.NumMemoriesOfDef(FirstBondingAwkward) > 0) days = 0f;
            else return;

            if (days <= 0f)
            {
                state.nextFirstBondingConsumeTick = now + (int)(5.9f * TicksPerDay);
                state.firstBondingSubjectUntilTick = -1;
                return;
            }

            // The core transformation GameComponent may run before or after this
            // component on a given controller tick. If a worn piece has not yet
            // produced its matching Hediff, wait for the next tick rather than
            // consuming the ritual bonus too early.
            Hediff pendingMain = suitActive ? GetHediff(pawn, transparentSuitActive ? TransparentBonding : StandardBonding) : null;
            Hediff pendingOral = maskActive ? GetHediff(pawn, OralIntegration) : null;
            if ((suitActive && pendingMain == null) || (maskActive && pendingOral == null))
                return;

            state.nextFirstBondingConsumeTick = now + (int)(5.9f * TicksPerDay);
            state.firstBondingSubjectUntilTick = -1;

            if (suitActive)
            {
                float rate = transparentSuitActive ? TransparentPerDay : StandardPerDay;
                Hediff main = pendingMain;
                BoostByDays(main, days, rate, setFactor);
                BoostByDays(GetHediff(pawn, RearIntegration), days, rate, setFactor);
                BoostByDays(GetHediff(pawn, VaginalIntegration), days, rate, setFactor);
                BoostByDays(GetHediff(pawn, PenileIntegration), days, rate, setFactor);
            }

            if (maskActive)
            {
                float rate = transparentMaskActive ? TransparentPerDay : StandardPerDay;
                BoostByDays(GetHediff(pawn, OralIntegration), days, rate, setFactor);
            }
        }

        private static void BoostByDays(Hediff hediff, float days, float perDay, float setFactor)
        {
            if (hediff == null || hediff.Severity >= 1f) return;
            hediff.Severity = Mathf.Clamp01(hediff.Severity + days * perDay * setFactor);
        }

        private void UpdateLivingSymbiosisThoughts(Pawn pawn, Apparel stdSuit, Apparel stdHarness, Apparel stdMask,
            Apparel trSuit, Apparel trHarness, Apparel trMask)
        {
            if (pawn.needs?.mood == null)
                return;

            MemoryThoughtHandler memories = pawn.needs.mood.thoughts.memories;
            if (!HasLivingSymbiosisIdeology(pawn))
            {
                RemoveIdeologyMemories(memories);
                return;
            }

            bool completed = HasHediff(pawn, RubberDollSymbiosis) && HasGene(pawn, RubberDollGene);
            float severity = completed ? 1f : GetMainSeverity(pawn);

            if (IdeoTransformationThought != null)
            {
                if (severity > 0f) memories.TryGainMemoryFast(IdeoTransformationThought, StageIndexForSeverity(severity));
                else memories.RemoveMemoriesOfDef(IdeoTransformationThought);
            }

            bool anyPiece = stdSuit != null || stdHarness != null || stdMask != null || trSuit != null || trHarness != null || trMask != null;
            bool standardFull = stdSuit != null && stdHarness != null && stdMask != null;
            bool transparentFull = trSuit != null && trHarness != null && trMask != null;
            if (IdeoApparelThought != null)
            {
                if (transparentFull) memories.TryGainMemoryFast(IdeoApparelThought, 3);
                else if (standardFull) memories.TryGainMemoryFast(IdeoApparelThought, 2);
                else if (stdSuit != null || trSuit != null) memories.TryGainMemoryFast(IdeoApparelThought, 1);
                else if (anyPiece) memories.TryGainMemoryFast(IdeoApparelThought, 0);
                else memories.RemoveMemoriesOfDef(IdeoApparelThought);
            }

            if (IdeoAdaptationThought != null)
            {
                if (completed) memories.TryGainMemoryFast(IdeoAdaptationThought, 2);
                else if (severity >= 0.60f) memories.TryGainMemoryFast(IdeoAdaptationThought, 1);
                else if (severity >= 0.40f) memories.TryGainMemoryFast(IdeoAdaptationThought, 0);
                else memories.RemoveMemoriesOfDef(IdeoAdaptationThought);
            }

            UpdateRubberEnvironmentThought(pawn, memories);
        }

        private static void UpdateRubberEnvironmentThought(Pawn pawn, MemoryThoughtHandler memories)
        {
            if (IdeoRubberEnvironmentThought == null || pawn?.Map == null || memories == null) return;
            int score = 0;
            score += NearbyScore(pawn, RitualCushion, 1);
            score += NearbyScore(pawn, CommunionSeat, 3);
            score += NearbyScore(pawn, SymbiosisAltar, 4);
            score += NearbyScore(pawn, SymbiosisIdeogram, 4);

            if (score >= 8) memories.TryGainMemoryFast(IdeoRubberEnvironmentThought, 2);
            else if (score >= 4) memories.TryGainMemoryFast(IdeoRubberEnvironmentThought, 1);
            else if (score >= 1) memories.TryGainMemoryFast(IdeoRubberEnvironmentThought, 0);
            else memories.RemoveMemoriesOfDef(IdeoRubberEnvironmentThought);
        }

        private static int NearbyScore(Pawn pawn, ThingDef def, int points)
        {
            if (pawn?.Map == null || def == null) return 0;
            int count = 0;
            List<Thing> list = pawn.Map.listerThings.ThingsOfDef(def);
            for (int i = 0; i < list.Count; i++)
            {
                Thing t = list[i];
                if (t != null && t.Spawned && pawn.Position.DistanceToSquared(t.Position) <= 121) count++;
            }
            return count * points;
        }

        private static void RemoveIdeologyMemories(MemoryThoughtHandler memories)
        {
            if (memories == null) return;
            if (IdeoTransformationThought != null) memories.RemoveMemoriesOfDef(IdeoTransformationThought);
            if (IdeoApparelThought != null) memories.RemoveMemoriesOfDef(IdeoApparelThought);
            if (IdeoAdaptationThought != null) memories.RemoveMemoriesOfDef(IdeoAdaptationThought);
            if (IdeoRubberEnvironmentThought != null) memories.RemoveMemoriesOfDef(IdeoRubberEnvironmentThought);
        }

        private void EnforceRoleEligibility(Pawn pawn, LivingLatexIdeologyPawnState state, bool suitActive, int now)
        {
            if (!HasLivingSymbiosisIdeology(pawn))
                return;

            object role = FindCurrentLivingLatexRole(pawn);
            if (role == null)
                return;

            string roleDefName = GetDefName(role);
            if (roleDefName != DollMasterRoleDefName && roleDefName != RubberDollRoleDefName)
                return;

            bool withinStripGrace = state.lastCatsuitSeenTick >= 0 && now - state.lastCatsuitSeenTick <= GraceTicks;
            bool valid = (suitActive || withinStripGrace) && HasHediff(pawn, RubberDollSymbiosis) && HasGene(pawn, RubberDollGene);
            if (valid)
                return;

            if (TryUnassignRole(role, pawn))
            {
                if (state.lastRoleWarningTick < 0 || now - state.lastRoleWarningTick > TicksPerDay)
                {
                    string roleLabel = roleDefName == DollMasterRoleDefName ? "Doll Master" : "Rubber Doll";
                    Messages.Message(pawn.LabelShortCap + " cannot hold the " + roleLabel + " role without completed Rubber Doll symbiosis, the Rubber Doll xenogene, and a Living Latex catsuit.", pawn, MessageTypeDefOf.RejectInput, false);
                    state.lastRoleWarningTick = now;
                }
            }
            else
            {
                Log.WarningOnce("[Living Latex] Could not enforce custom eligibility for role " + roleDefName + ". The appointment UI remains available, but no compatible runtime Unassign method was found.", 0x4C4C04B1 ^ pawn.thingIDNumber);
            }
        }

        private static bool HasLivingSymbiosisIdeology(Pawn pawn)
        {
            object ideo = pawn?.Ideo;
            if (ideo == null) return false;
            if (ObjectCollectionContainsDefName(ideo, "meme", "LL_LivingSymbiosis")) return true;
            string[] precepts = { "LL_Precept_Transformation_Embraced", "LL_Precept_Apparel_Preferred", "LL_Precept_Adaptation_Revered", "LL_Precept_RubberEnvironment_Desired" };
            return precepts.Any(x => ObjectCollectionContainsDefName(ideo, "precept", x));
        }

        private static object FindCurrentLivingLatexRole(Pawn pawn)
        {
            object ideo = pawn?.Ideo;
            if (ideo == null) return null;
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            foreach (MethodInfo method in ideo.GetType().GetMethods(flags))
            {
                if (!method.Name.ToLowerInvariant().Contains("role")) continue;
                ParameterInfo[] pars = method.GetParameters();
                if (pars.Length != 1 || pars[0].ParameterType != typeof(Pawn)) continue;
                try
                {
                    object result = method.Invoke(ideo, new object[] { pawn });
                    string dn = GetDefName(result);
                    if (dn == DollMasterRoleDefName || dn == RubberDollRoleDefName) return result;
                }
                catch { }
            }

            foreach (object precept in EnumerateMemberCollection(ideo, "precept"))
            {
                string dn = GetDefName(precept);
                if ((dn == DollMasterRoleDefName || dn == RubberDollRoleDefName) && ObjectContainsPawn(precept, pawn))
                    return precept;
            }
            return null;
        }

        private static bool TryUnassignRole(object role, Pawn pawn)
        {
            if (role == null || pawn == null) return false;
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (MethodInfo method in role.GetType().GetMethods(flags).Where(m => m.Name == "Unassign").OrderBy(m => m.GetParameters().Length))
            {
                ParameterInfo[] pars = method.GetParameters();
                object[] args = new object[pars.Length];
                bool compatible = true;
                for (int i = 0; i < pars.Length; i++)
                {
                    Type t = pars[i].ParameterType;
                    if (t == typeof(Pawn)) args[i] = pawn;
                    else if (t == typeof(bool)) args[i] = true;
                    else if (pars[i].HasDefaultValue) args[i] = pars[i].DefaultValue;
                    else { compatible = false; break; }
                }
                if (!compatible) continue;
                try { method.Invoke(role, args); return true; } catch { }
            }
            return false;
        }

        private static bool ObjectContainsPawn(object obj, Pawn pawn)
        {
            if (obj == null || pawn == null) return false;
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (FieldInfo field in obj.GetType().GetFields(flags))
            {
                try
                {
                    object value = field.GetValue(obj);
                    if (ReferenceEquals(value, pawn)) return true;
                    IEnumerable e = value as IEnumerable;
                    if (e != null && !(value is string)) foreach (object item in e) if (ReferenceEquals(item, pawn)) return true;
                }
                catch { }
            }
            foreach (PropertyInfo prop in obj.GetType().GetProperties(flags))
            {
                if (!prop.CanRead || prop.GetIndexParameters().Length != 0) continue;
                try
                {
                    object value = prop.GetValue(obj, null);
                    if (ReferenceEquals(value, pawn)) return true;
                    IEnumerable e = value as IEnumerable;
                    if (e != null && !(value is string)) foreach (object item in e) if (ReferenceEquals(item, pawn)) return true;
                }
                catch { }
            }
            return false;
        }

        private static bool ObjectCollectionContainsDefName(object owner, string memberNameHint, string defName)
        {
            foreach (object item in EnumerateMemberCollection(owner, memberNameHint))
                if (GetDefName(item) == defName) return true;
            return false;
        }

        private static IEnumerable<object> EnumerateMemberCollection(object owner, string memberNameHint)
        {
            if (owner == null) yield break;
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            string hint = memberNameHint.ToLowerInvariant();
            foreach (FieldInfo field in owner.GetType().GetFields(flags))
            {
                if (!field.Name.ToLowerInvariant().Contains(hint)) continue;
                object value = null; try { value = field.GetValue(owner); } catch { }
                IEnumerable e = value as IEnumerable;
                if (e == null || value is string) continue;
                foreach (object item in e) if (item != null) yield return item;
            }
            foreach (PropertyInfo prop in owner.GetType().GetProperties(flags))
            {
                if (!prop.CanRead || prop.GetIndexParameters().Length != 0 || !prop.Name.ToLowerInvariant().Contains(hint)) continue;
                object value = null; try { value = prop.GetValue(owner, null); } catch { }
                IEnumerable e = value as IEnumerable;
                if (e == null || value is string) continue;
                foreach (object item in e) if (item != null) yield return item;
            }
        }

        private static string GetDefName(object obj)
        {
            if (obj == null) return null;
            Def d = obj as Def;
            if (d != null) return d.defName;
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (string name in new[] { "def", "Def" })
            {
                FieldInfo field = obj.GetType().GetField(name, flags);
                if (field != null) { try { Def x = field.GetValue(obj) as Def; if (x != null) return x.defName; } catch { } }
                PropertyInfo prop = obj.GetType().GetProperty(name, flags);
                if (prop != null && prop.CanRead && prop.GetIndexParameters().Length == 0) { try { Def x = prop.GetValue(obj, null) as Def; if (x != null) return x.defName; } catch { } }
            }
            return null;
        }

        private static Apparel FindWorn(Pawn pawn, ThingDef def)
        {
            if (pawn?.apparel == null || def == null) return null;
            return pawn.apparel.WornApparel.FirstOrDefault(a => a.def == def);
        }

        private static Hediff GetHediff(Pawn pawn, HediffDef def)
        {
            if (pawn?.health == null || def == null) return null;
            return pawn.health.hediffSet.hediffs.FirstOrDefault(h => h.def == def);
        }

        private static bool HasHediff(Pawn pawn, HediffDef def) => GetHediff(pawn, def) != null;

        private static bool HasGene(Pawn pawn, GeneDef def)
        {
            return ModsConfig.BiotechActive && pawn?.genes != null && def != null && pawn.genes.GenesListForReading.Any(g => g.def == def);
        }

        private static float GetMainSeverity(Pawn pawn)
        {
            Hediff tr = GetHediff(pawn, TransparentBonding);
            if (tr != null) return tr.Severity;
            Hediff std = GetHediff(pawn, StandardBonding);
            return std?.Severity ?? 0f;
        }

        private static int StageIndexForSeverity(float severity)
        {
            if (severity >= 1f) return 4;
            if (severity >= 0.60f) return 3;
            if (severity >= 0.40f) return 2;
            if (severity >= 0.20f) return 1;
            return 0;
        }

        private static bool IsMatchingSet(Apparel catsuit, Apparel harness, Apparel mask)
        {
            if (catsuit == null || harness == null || mask == null) return false;
            return SameColor(catsuit.DrawColor, harness.DrawColor) && SameColor(catsuit.DrawColor, mask.DrawColor);
        }

        private static bool SameColor(Color a, Color b)
        {
            const float eps = 0.015f;
            return Mathf.Abs(a.r - b.r) <= eps && Mathf.Abs(a.g - b.g) <= eps && Mathf.Abs(a.b - b.b) <= eps && Mathf.Abs(a.a - b.a) <= eps;
        }
    }
}

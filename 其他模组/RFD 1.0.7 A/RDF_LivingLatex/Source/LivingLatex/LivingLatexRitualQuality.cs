#nullable disable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace LivingLatex
{
    [StaticConstructorOnStartup]
    public static class LivingLatexHarmonyStartup
    {
        static LivingLatexHarmonyStartup()
        {
            try
            {
                new Harmony("OpenAI.LivingLatex.RitualQuality").PatchAll();
                if (Prefs.DevMode)
                    Log.Message("[Living Latex] v0.6b ritual-quality integration active.");
            }
            catch (Exception ex)
            {
                Log.Error("[Living Latex] Failed to initialize ritual-quality integration: " + ex);
            }
        }
    }

    [HarmonyPatch]
    public static class Patch_RitualOutcomeEffectWorker_FromQuality_GetQuality
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            return typeof(RitualOutcomeEffectWorker_FromQuality)
                .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(m => m.Name == "GetQuality" && m.ReturnType == typeof(float));
        }

        static void Postfix(object __instance, object[] __args, ref float __result)
        {
            try
            {
                float bonus = LivingLatexRitualQualityUtility.CalculateBonus(__instance, __args);
                if (bonus > 0f)
                    __result = Mathf.Clamp(__result + bonus, -1f, 1.25f);
            }
            catch (Exception ex)
            {
                Log.ErrorOnce("[Living Latex] Ritual-quality bonus failed safely: " + ex, 0x4C4C06B0);
            }
        }
    }

    public static class LivingLatexRitualQualityUtility
    {
        private const string FirstBondingOutcome = "LL_RitualOutcome_FirstBonding";
        private const string CommunionOutcome = "LL_RitualOutcome_LatexCommunion";

        private static ThingDef StandardCatsuit => DefDatabase<ThingDef>.GetNamedSilentFail("LL_LivingLatexCatsuit");
        private static ThingDef StandardHarness => DefDatabase<ThingDef>.GetNamedSilentFail("LL_LivingLatexHarness");
        private static ThingDef StandardMask => DefDatabase<ThingDef>.GetNamedSilentFail("LL_LivingLatexKittenMask");
        private static ThingDef TransparentCatsuit => DefDatabase<ThingDef>.GetNamedSilentFail("LL_TransparentLivingLatexCatsuit");
        private static ThingDef TransparentHarness => DefDatabase<ThingDef>.GetNamedSilentFail("LL_TransparentLivingLatexHarness");
        private static ThingDef TransparentMask => DefDatabase<ThingDef>.GetNamedSilentFail("LL_TransparentLivingLatexKittenMask");

        private static ThingDef RitualCushion => DefDatabase<ThingDef>.GetNamedSilentFail("LL_LivingLatexRitualCushion");
        private static ThingDef CommunionSeat => DefDatabase<ThingDef>.GetNamedSilentFail("LL_LatexCommunionSeat");
        private static ThingDef SymbiosisAltar => DefDatabase<ThingDef>.GetNamedSilentFail("LL_SymbiosisAltar");
        private static ThingDef SymbiosisIdeogram => DefDatabase<ThingDef>.GetNamedSilentFail("LL_LivingSymbiosisIdeogram");

        private static HediffDef RubberDollSymbiosis => DefDatabase<HediffDef>.GetNamedSilentFail("LL_RubberDollSymbiosis");
        private static GeneDef RubberDollGene => DefDatabase<GeneDef>.GetNamedSilentFail("LL_RubberDoll");

        public static float CalculateBonus(object worker, object[] args)
        {
            string outcomeDef = FindOutcomeDefName(worker);
            if (outcomeDef != FirstBondingOutcome && outcomeDef != CommunionOutcome)
                return 0f;

            object assignments = FindObjectByTypeName(args, "RitualRoleAssignments", 4);
            List<Pawn> participants = CollectPawns(assignments, 5);

            Pawn subject = FirstPawnForRole(assignments, "subject");
            Pawn guide = FirstPawnForRole(assignments, "guide");

            Thing target = FindLivingLatexRitualTarget(args, 5);
            Map map = target?.Map ?? subject?.Map ?? guide?.Map ?? participants.FirstOrDefault(p => p?.Map != null)?.Map;
            IntVec3 center = target != null ? target.Position :
                subject != null ? subject.Position :
                guide != null ? guide.Position :
                participants.Count > 0 ? participants[0].Position : IntVec3.Invalid;

            if (outcomeDef == FirstBondingOutcome)
                return CalculateFirstBondingBonus(map, center, target, subject, guide);

            return CalculateCommunionBonus(map, center, target, participants);
        }

        private static float CalculateFirstBondingBonus(Map map, IntVec3 center, Thing target, Pawn subject, Pawn guide)
        {
            float bonus = 0f;

            // Dedicated ritual focus.
            if (target?.def == SymbiosisAltar)
                bonus += 0.15f;
            else if (target?.def == SymbiosisIdeogram)
                bonus += 0.10f;
            else if (target?.def == CommunionSeat)
                bonus += 0.04f;

            // Up to four ritual cushions near the focus / subject.
            int cushions = CountNearby(map, center, RitualCushion, 8, 4);
            bonus += cushions * 0.025f; // max +0.10

            // The initiate's apparel matters.
            if (subject != null)
            {
                SetState set = GetSetState(subject);
                if (set.TransparentFull)
                    bonus += set.MatchingColor ? 0.12f : 0.08f;
                else if (set.StandardFull)
                    bonus += set.MatchingColor ? 0.10f : 0.06f;
            }

            // XML already contributes +0.08 for the formal guide role.
            // This extra +0.04 rewards the guide also being a genuine completed
            // Rubber Doll, without making the first-ever ceremony impossible.
            if (guide != null && IsCompletedRubberDoll(guide))
                bonus += 0.04f;

            return Mathf.Min(bonus, 0.35f);
        }

        private static float CalculateCommunionBonus(Map map, IntVec3 center, Thing target, List<Pawn> participants)
        {
            float bonus = 0f;

            // Preferred / supporting ritual focuses.
            if (target?.def == CommunionSeat)
                bonus += 0.18f;
            else if (target?.def == SymbiosisAltar)
                bonus += 0.10f;
            else if (target?.def == SymbiosisIdeogram)
                bonus += 0.08f;

            // Ritual cushions matter, but spam is capped.
            int cushions = CountNearby(map, center, RitualCushion, 9, 6);
            bonus += Mathf.Min(0.12f, cushions * 0.02f);

            // A nearby altar/ideogram supports a communion even when another
            // object is the selected focus.
            if (target?.def != SymbiosisAltar && CountNearby(map, center, SymbiosisAltar, 10, 1) > 0)
                bonus += 0.05f;
            if (target?.def != SymbiosisIdeogram && CountNearby(map, center, SymbiosisIdeogram, 10, 1) > 0)
                bonus += 0.04f;

            float apparelBonus = 0f;
            float rubberDollBonus = 0f;
            float fullSetBonus = 0f;

            foreach (Pawn pawn in participants.Distinct())
            {
                if (pawn == null || pawn.Dead)
                    continue;

                SetState set = GetSetState(pawn);

                if (set.AnyPiece)
                    apparelBonus += 0.01f;

                if (IsCompletedRubberDoll(pawn))
                    rubberDollBonus += 0.02f;

                if (set.TransparentFull)
                    fullSetBonus += set.MatchingColor ? 0.05f : 0.03f;
                else if (set.StandardFull)
                    fullSetBonus += set.MatchingColor ? 0.035f : 0.02f;
            }

            bonus += Mathf.Min(apparelBonus, 0.08f);
            bonus += Mathf.Min(rubberDollBonus, 0.10f);
            bonus += Mathf.Min(fullSetBonus, 0.12f);

            return Mathf.Min(bonus, 0.40f);
        }

        private static bool IsCompletedRubberDoll(Pawn pawn)
        {
            if (pawn == null)
                return false;

            bool hediff = RubberDollSymbiosis != null &&
                pawn.health?.hediffSet?.hediffs?.Any(h => h.def == RubberDollSymbiosis) == true;

            bool gene = !ModsConfig.BiotechActive || RubberDollGene == null || pawn.genes == null ||
                pawn.genes.GenesListForReading.Any(g => g.def == RubberDollGene);

            return hediff && gene;
        }

        private struct SetState
        {
            public bool AnyPiece;
            public bool StandardFull;
            public bool TransparentFull;
            public bool MatchingColor;
        }

        private static SetState GetSetState(Pawn pawn)
        {
            SetState state = new SetState();
            if (pawn?.apparel == null)
                return state;

            Apparel sc = FindWorn(pawn, StandardCatsuit);
            Apparel sh = FindWorn(pawn, StandardHarness);
            Apparel sm = FindWorn(pawn, StandardMask);
            Apparel tc = FindWorn(pawn, TransparentCatsuit);
            Apparel th = FindWorn(pawn, TransparentHarness);
            Apparel tm = FindWorn(pawn, TransparentMask);

            state.AnyPiece = sc != null || sh != null || sm != null || tc != null || th != null || tm != null;
            state.StandardFull = sc != null && sh != null && sm != null;
            state.TransparentFull = tc != null && th != null && tm != null;

            if (state.TransparentFull)
                state.MatchingColor = SameColor(tc.DrawColor, th.DrawColor) && SameColor(tc.DrawColor, tm.DrawColor);
            else if (state.StandardFull)
                state.MatchingColor = SameColor(sc.DrawColor, sh.DrawColor) && SameColor(sc.DrawColor, sm.DrawColor);

            return state;
        }

        private static Apparel FindWorn(Pawn pawn, ThingDef def)
        {
            if (pawn?.apparel == null || def == null)
                return null;
            return pawn.apparel.WornApparel.FirstOrDefault(a => a.def == def);
        }

        private static bool SameColor(Color a, Color b)
        {
            const float eps = 0.015f;
            return Mathf.Abs(a.r - b.r) <= eps &&
                   Mathf.Abs(a.g - b.g) <= eps &&
                   Mathf.Abs(a.b - b.b) <= eps &&
                   Mathf.Abs(a.a - b.a) <= eps;
        }

        private static int CountNearby(Map map, IntVec3 center, ThingDef def, int radius, int cap)
        {
            if (map == null || !center.IsValid || def == null)
                return 0;

            int count = 0;
            int radiusSq = radius * radius;
            List<Thing> things = map.listerThings.ThingsOfDef(def);
            for (int i = 0; i < things.Count; i++)
            {
                Thing thing = things[i];
                if (thing != null && thing.Spawned && center.DistanceToSquared(thing.Position) <= radiusSq)
                {
                    count++;
                    if (count >= cap)
                        break;
                }
            }
            return count;
        }

        private static string FindOutcomeDefName(object worker)
        {
            if (worker == null)
                return null;

            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            foreach (FieldInfo field in worker.GetType().GetFields(flags))
            {
                if (!field.Name.ToLowerInvariant().Contains("def"))
                    continue;
                try
                {
                    if (field.GetValue(worker) is Def def)
                        return def.defName;
                }
                catch { }
            }

            foreach (PropertyInfo prop in worker.GetType().GetProperties(flags))
            {
                if (!prop.CanRead || prop.GetIndexParameters().Length != 0 ||
                    !prop.Name.ToLowerInvariant().Contains("def"))
                    continue;
                try
                {
                    if (prop.GetValue(worker, null) is Def def)
                        return def.defName;
                }
                catch { }
            }

            return null;
        }

        private static object FindObjectByTypeName(object[] roots, string typeNameFragment, int depth)
        {
            if (roots == null)
                return null;

            HashSet<object> visited = new HashSet<object>(ReferenceEqualityComparer.Instance);
            foreach (object root in roots)
            {
                object found = FindObjectByTypeName(root, typeNameFragment, depth, visited);
                if (found != null)
                    return found;
            }
            return null;
        }

        private static object FindObjectByTypeName(object obj, string fragment, int depth, HashSet<object> visited)
        {
            if (obj == null || depth < 0)
                return null;

            Type type = obj.GetType();
            if (type.Name.Contains(fragment))
                return obj;

            if (ShouldStop(type, obj) || !visited.Add(obj))
                return null;

            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            foreach (FieldInfo field in type.GetFields(flags))
            {
                object value = null;
                try { value = field.GetValue(obj); } catch { }
                object found = SearchValueForType(value, fragment, depth - 1, visited);
                if (found != null) return found;
            }

            foreach (PropertyInfo prop in type.GetProperties(flags))
            {
                if (!prop.CanRead || prop.GetIndexParameters().Length != 0)
                    continue;
                object value = null;
                try { value = prop.GetValue(obj, null); } catch { }
                object found = SearchValueForType(value, fragment, depth - 1, visited);
                if (found != null) return found;
            }

            return null;
        }

        private static object SearchValueForType(object value, string fragment, int depth, HashSet<object> visited)
        {
            if (value == null)
                return null;

            if (value is IEnumerable enumerable && !(value is string))
            {
                int checkedCount = 0;
                foreach (object item in enumerable)
                {
                    if (++checkedCount > 64) break;
                    object found = FindObjectByTypeName(item, fragment, depth, visited);
                    if (found != null) return found;
                }
                return null;
            }

            return FindObjectByTypeName(value, fragment, depth, visited);
        }

        private static Thing FindLivingLatexRitualTarget(object[] args, int depth)
        {
            if (args == null)
                return null;

            HashSet<object> visited = new HashSet<object>(ReferenceEqualityComparer.Instance);
            foreach (object arg in args)
            {
                Thing found = FindTargetThing(arg, depth, visited);
                if (found != null)
                    return found;
            }
            return null;
        }

        private static Thing FindTargetThing(object obj, int depth, HashSet<object> visited)
        {
            if (obj == null || depth < 0)
                return null;

            if (obj is Thing thing)
            {
                if (thing.def == RitualCushion || thing.def == CommunionSeat ||
                    thing.def == SymbiosisAltar || thing.def == SymbiosisIdeogram)
                    return thing;
                return null;
            }

            Type type = obj.GetType();
            if (ShouldStop(type, obj) || !visited.Add(obj))
                return null;

            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            foreach (FieldInfo field in type.GetFields(flags))
            {
                string n = field.Name.ToLowerInvariant();
                if (!(n.Contains("target") || n.Contains("focus") || n.Contains("obligation") ||
                      n.Contains("thing") || n.Contains("spot")))
                    continue;

                object value = null;
                try { value = field.GetValue(obj); } catch { }
                Thing found = SearchValueForTarget(value, depth - 1, visited);
                if (found != null) return found;
            }

            foreach (PropertyInfo prop in type.GetProperties(flags))
            {
                if (!prop.CanRead || prop.GetIndexParameters().Length != 0)
                    continue;

                string n = prop.Name.ToLowerInvariant();
                if (!(n.Contains("target") || n.Contains("focus") || n.Contains("obligation") ||
                      n.Contains("thing") || n.Contains("spot")))
                    continue;

                object value = null;
                try { value = prop.GetValue(obj, null); } catch { }
                Thing found = SearchValueForTarget(value, depth - 1, visited);
                if (found != null) return found;
            }

            return null;
        }

        private static Thing SearchValueForTarget(object value, int depth, HashSet<object> visited)
        {
            if (value == null)
                return null;

            if (value is IEnumerable enumerable && !(value is string))
            {
                int checkedCount = 0;
                foreach (object item in enumerable)
                {
                    if (++checkedCount > 64) break;
                    Thing found = FindTargetThing(item, depth, visited);
                    if (found != null) return found;
                }
                return null;
            }

            return FindTargetThing(value, depth, visited);
        }

        private static List<Pawn> CollectPawns(object root, int depth)
        {
            List<Pawn> result = new List<Pawn>();
            HashSet<object> visited = new HashSet<object>(ReferenceEqualityComparer.Instance);
            CollectPawns(root, depth, visited, result);
            return result.Distinct().ToList();
        }

        private static void CollectPawns(object obj, int depth, HashSet<object> visited, List<Pawn> result)
        {
            if (obj == null || depth < 0)
                return;

            if (obj is Pawn pawn)
            {
                result.Add(pawn);
                return;
            }

            Type type = obj.GetType();
            if (ShouldStop(type, obj) || !visited.Add(obj))
                return;

            if (obj is IEnumerable enumerable && !(obj is string))
            {
                int count = 0;
                foreach (object item in enumerable)
                {
                    if (++count > 128) break;
                    CollectPawns(item, depth - 1, visited, result);
                }
                return;
            }

            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (FieldInfo field in type.GetFields(flags))
            {
                object value = null;
                try { value = field.GetValue(obj); } catch { }
                CollectPawns(value, depth - 1, visited, result);
            }
        }

        private static Pawn FirstPawnForRole(object assignments, string roleId)
        {
            if (assignments == null)
                return null;

            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            foreach (MethodInfo method in assignments.GetType().GetMethods(flags).Where(m => m.Name == "AssignedPawns"))
            {
                ParameterInfo[] pars = method.GetParameters();
                object[] args = new object[pars.Length];
                bool compatible = true;

                for (int i = 0; i < pars.Length; i++)
                {
                    if (pars[i].ParameterType == typeof(string))
                        args[i] = roleId;
                    else if (pars[i].HasDefaultValue)
                        args[i] = pars[i].DefaultValue;
                    else
                    {
                        compatible = false;
                        break;
                    }
                }

                if (!compatible)
                    continue;

                try
                {
                    if (method.Invoke(assignments, args) is IEnumerable enumerable)
                    {
                        foreach (object item in enumerable)
                            if (item is Pawn pawn)
                                return pawn;
                    }
                }
                catch { }
            }

            return null;
        }

        private static bool ShouldStop(Type type, object obj)
        {
            if (obj == null)
                return true;

            return obj is string || obj is Def || obj is Map || obj is Pawn || obj is Thing ||
                   type.IsPrimitive || type.IsEnum || type == typeof(Type);
        }

        private sealed class ReferenceEqualityComparer : IEqualityComparer<object>
        {
            public static readonly ReferenceEqualityComparer Instance = new ReferenceEqualityComparer();
            public new bool Equals(object x, object y) => ReferenceEquals(x, y);
            public int GetHashCode(object obj) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
        }
    }
}

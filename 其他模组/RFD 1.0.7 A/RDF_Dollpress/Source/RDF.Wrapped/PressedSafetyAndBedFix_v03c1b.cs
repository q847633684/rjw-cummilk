using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RDF.Wrapped
{
    /// <summary>
    /// v0.3c1b hard safety layer for permanent Pressed Dolls.
    ///
    /// Pressing does not remove mood or non-violent mental breaks, but the
    /// shell must never enter a violent/Aggro mental state (Berserk,
    /// Slaughterer, MurderousRage, Tantrum, SocialFighting, modded Aggro
    /// states, etc.).  The patch is definition-category based so it also
    /// covers compatible modded mental states without a hard-coded list.
    /// </summary>
    [StaticConstructorOnStartup]
    internal static class RDFPressedSafetyUtility
    {
        private static FieldInfo handlerPawnField;
        private static PropertyInfo pawnMentalStateDefProperty;
        private static PropertyInfo handlerCurStateDefProperty;
        private static PropertyInfo handlerCurStateProperty;
        private static FieldInfo handlerCurStateField;
        private static MethodInfo recoverMethod;
        private static readonly HashSet<string> loggedSuppressed =
            new HashSet<string>();

        static RDFPressedSafetyUtility()
        {
            int patched = 0;

            try
            {
                Type handlerType = typeof(MentalStateHandler);
                handlerPawnField = AccessTools.Field(handlerType, "pawn");
                pawnMentalStateDefProperty =
                    AccessTools.Property(typeof(Pawn), "MentalStateDef");
                handlerCurStateDefProperty =
                    AccessTools.Property(handlerType, "CurStateDef");
                handlerCurStateProperty =
                    AccessTools.Property(handlerType, "CurState");
                handlerCurStateField =
                    AccessTools.Field(handlerType, "curState");

                recoverMethod = handlerType.GetMethod(
                    "RecoverFromMentalState",
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic,
                    null,
                    Type.EmptyTypes,
                    null);

                MethodInfo prefix =
                    typeof(RDFPressedSafetyUtility).GetMethod(
                        "TryStartMentalStatePrefix",
                        BindingFlags.Static |
                        BindingFlags.NonPublic);

                Harmony harmony = new Harmony(
                    "rdf.rubberdollfactory.pressed.nonviolent.v03c1b");

                MethodInfo[] methods = handlerType.GetMethods(
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);

                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo method = methods[i];
                    if (method == null ||
                        method.Name != "TryStartMentalState" ||
                        method.ReturnType != typeof(bool))
                    {
                        continue;
                    }

                    ParameterInfo[] parameters = method.GetParameters();
                    bool hasMentalStateDef = false;
                    for (int p = 0; p < parameters.Length; p++)
                    {
                        if (parameters[p].ParameterType == typeof(MentalStateDef))
                        {
                            hasMentalStateDef = true;
                            break;
                        }
                    }

                    if (!hasMentalStateDef)
                        continue;

                    HarmonyMethod hm = new HarmonyMethod(prefix);
                    hm.priority = Priority.First;
                    harmony.Patch(method, hm, null);
                    patched++;
                }

                Log.Message(
                    "[RDF Dollpress] v0.3c1b violent mental-state suppression hooks=" +
                    patched + ".");
            }
            catch (Exception ex)
            {
                Log.Warning(
                    "[RDF Dollpress] v0.3c1b mental safety bootstrap failed: " +
                    ex.Message);
            }
        }

        private static bool HasToken(string text, string token)
        {
            return !string.IsNullOrEmpty(text) &&
                text.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        internal static bool IsViolentMentalState(MentalStateDef def)
        {
            if (def == null)
                return false;

            // Vanilla and Anomaly violent states use category=Aggro. Read the
            // category reflectively so minor API changes do not break compile.
            try
            {
                FieldInfo categoryField =
                    AccessTools.Field(def.GetType(), "category");

                object category = categoryField == null
                    ? null
                    : categoryField.GetValue(def);

                if (category != null &&
                    string.Equals(
                        category.ToString(),
                        "Aggro",
                        StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            catch
            {
            }

            // Fallback for unusual/modded definitions that omit category but
            // still expose a clearly violent state name/class.
            string defName = def.defName ?? string.Empty;
            string stateClass = string.Empty;
            try
            {
                FieldInfo f = AccessTools.Field(def.GetType(), "stateClass");
                object value = f == null ? null : f.GetValue(def);
                if (value != null)
                    stateClass = value.ToString();
            }
            catch
            {
            }

            return HasToken(defName, "Berserk") ||
                HasToken(defName, "Slaughter") ||
                HasToken(defName, "Murder") ||
                HasToken(defName, "Tantrum") ||
                HasToken(defName, "Manhunter") ||
                HasToken(defName, "SocialFight") ||
                HasToken(stateClass, "Berserk") ||
                HasToken(stateClass, "Slaughter") ||
                HasToken(stateClass, "Murder") ||
                HasToken(stateClass, "Tantrum") ||
                HasToken(stateClass, "Manhunter") ||
                HasToken(stateClass, "SocialFight");
        }

        private static bool TryStartMentalStatePrefix(
            object __instance,
            object[] __args,
            ref bool __result)
        {
            if (__instance == null || __args == null)
                return true;

            Pawn pawn = null;
            try
            {
                if (handlerPawnField != null)
                    pawn = handlerPawnField.GetValue(__instance) as Pawn;
            }
            catch
            {
                pawn = null;
            }

            if (!RDFWrappedUtility.IsPressedDoll(pawn))
                return true;

            MentalStateDef stateDef = null;
            for (int i = 0; i < __args.Length; i++)
            {
                stateDef = __args[i] as MentalStateDef;
                if (stateDef != null)
                    break;
            }

            if (!IsViolentMentalState(stateDef))
                return true;

            __result = false;

            string key = stateDef == null
                ? "unknown"
                : (stateDef.defName ?? "unknown");

            if (loggedSuppressed.Add(key))
            {
                Log.Message(
                    "[RDF Dollpress] Suppressed violent mental state " +
                    key + " on Pressed Doll " + pawn.LabelShort + ".");
            }

            return false;
        }

        private static object MentalStateHandlerObject(Pawn pawn)
        {
            if (pawn == null || pawn.mindState == null)
                return null;

            try
            {
                object mindState = pawn.mindState;
                FieldInfo f =
                    AccessTools.Field(
                        mindState.GetType(),
                        "mentalStateHandler");

                if (f != null)
                    return f.GetValue(mindState);

                PropertyInfo p =
                    AccessTools.Property(
                        mindState.GetType(),
                        "MentalStateHandler");

                if (p != null)
                    return p.GetValue(mindState, null);
            }
            catch
            {
            }

            return null;
        }

        private static MentalStateDef CurrentMentalStateDef(Pawn pawn)
        {
            if (pawn == null)
                return null;

            try
            {
                if (pawnMentalStateDefProperty != null)
                {
                    MentalStateDef byPawn =
                        pawnMentalStateDefProperty.GetValue(pawn, null)
                        as MentalStateDef;
                    if (byPawn != null)
                        return byPawn;
                }
            }
            catch
            {
            }

            object handler = MentalStateHandlerObject(pawn);

            if (handler == null)
                return null;

            try
            {
                if (handlerCurStateDefProperty != null)
                {
                    MentalStateDef direct =
                        handlerCurStateDefProperty.GetValue(handler, null)
                        as MentalStateDef;
                    if (direct != null)
                        return direct;
                }
            }
            catch
            {
            }

            try
            {
                object state = null;

                if (handlerCurStateProperty != null)
                    state = handlerCurStateProperty.GetValue(handler, null);

                if (state == null && handlerCurStateField != null)
                    state = handlerCurStateField.GetValue(handler);

                if (state != null)
                {
                    FieldInfo defField =
                        AccessTools.Field(state.GetType(), "def");
                    if (defField != null)
                        return defField.GetValue(state) as MentalStateDef;

                    PropertyInfo defProperty =
                        AccessTools.Property(state.GetType(), "Def");
                    if (defProperty != null)
                        return defProperty.GetValue(state, null)
                            as MentalStateDef;
                }
            }
            catch
            {
            }

            return null;
        }

        internal static void EnforceNonViolentMentalState(Pawn pawn)
        {
            if (pawn == null ||
                pawn.Dead ||
                !RDFWrappedUtility.IsPressedDoll(pawn) ||
                !pawn.InMentalState)
            {
                return;
            }

            MentalStateDef current = CurrentMentalStateDef(pawn);
            if (!IsViolentMentalState(current))
                return;

            try
            {
                object handler = MentalStateHandlerObject(pawn);

                if (handler != null && recoverMethod != null)
                {
                    recoverMethod.Invoke(handler, null);
                    Log.Message(
                        "[RDF Dollpress] Ended active violent mental state " +
                        (current == null ? "unknown" : current.defName) +
                        " on Pressed Doll " + pawn.LabelShort + ".");
                }
            }
            catch (Exception ex)
            {
                Log.Warning(
                    "[RDF Dollpress] Could not end violent mental state on " +
                    pawn.LabelShort + ": " + ex.Message);
            }
        }
    }
}

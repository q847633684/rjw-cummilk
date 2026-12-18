using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;
using Verse.Sound;

namespace RDF.Anomaly
{
    // Kept for save compatibility with v0.2a3 pawns. New Mimics use Verse.Pawn again;
    // the actual command injection below targets every pawn by DefName, including old saves.
    public class Pawn_LatexMimic : Pawn
    {
    }

    internal static class MimicDefCache
    {
        private static ThingDef mimicIdol;
        private static JobDef beOnahole;
        private static HediffDef cumflation;
        private static HediffDef slimeInflated;
        private static ThingDef mimicSlime;
        private static ThingDef livingLatex;
        private static HediffDef onaholeBond;
        private static HediffDef onaholeVaginalMachine;
        private static HediffDef onaholeAnalMachine;
        private static HediffDef onaholeSexMachine;
        private static JobDef carryToExtractionTank;

        public static ThingDef MimicIdol
        {
            get
            {
                if (mimicIdol == null) mimicIdol = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MimicIdol");
                if (mimicIdol == null) mimicIdol = DefDatabase<ThingDef>.GetNamedSilentFail("OnaholeGoddessStatue");
                return mimicIdol;
            }
        }
        public static JobDef BeOnahole { get { if (beOnahole == null) beOnahole = DefDatabase<JobDef>.GetNamedSilentFail("BeOnahole"); return beOnahole; } }
        public static HediffDef Cumflation { get { if (cumflation == null) cumflation = DefDatabase<HediffDef>.GetNamedSilentFail("Cumpilation_Cumflation"); return cumflation; } }
        public static HediffDef SlimeInflated { get { if (slimeInflated == null) slimeInflated = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_SlimeInflated"); return slimeInflated; } }
        public static ThingDef MimicSlime { get { if (mimicSlime == null) mimicSlime = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MimicSlime"); return mimicSlime; } }
        public static ThingDef LivingLatex { get { if (livingLatex == null) livingLatex = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_LivingLatex"); return livingLatex; } }
        public static HediffDef OnaholeBond { get { if (onaholeBond == null) onaholeBond = DefDatabase<HediffDef>.GetNamedSilentFail("OnaholeBond"); return onaholeBond; } }
        public static HediffDef OnaholeVaginalMachine { get { if (onaholeVaginalMachine == null) onaholeVaginalMachine = DefDatabase<HediffDef>.GetNamedSilentFail("OnaholeVaginalSexMachine"); return onaholeVaginalMachine; } }
        public static HediffDef OnaholeAnalMachine { get { if (onaholeAnalMachine == null) onaholeAnalMachine = DefDatabase<HediffDef>.GetNamedSilentFail("OnaholeAnalSexMachine"); return onaholeAnalMachine; } }
        public static HediffDef OnaholeSexMachine { get { if (onaholeSexMachine == null) onaholeSexMachine = DefDatabase<HediffDef>.GetNamedSilentFail("OnaholeSexMachine"); return onaholeSexMachine; } }
        public static JobDef CarryToExtractionTank { get { if (carryToExtractionTank == null) carryToExtractionTank = DefDatabase<JobDef>.GetNamedSilentFail("RDF_CarryToMimicExtractionTank"); return carryToExtractionTank; } }
    }

    internal static class MimicObeliskThoughtUtility
    {
        private static ThoughtDef mimicCaptured;
        private static ThoughtDef mimicVoluntaryUse;
        private static ThoughtDef obeliskCaptured;
        private static ThoughtDef obeliskFullCapture;

        private static ThoughtDef MimicCaptured { get { if (mimicCaptured == null) mimicCaptured = DefDatabase<ThoughtDef>.GetNamedSilentFail("RDF_MimicThought_Captured"); return mimicCaptured; } }
        private static ThoughtDef MimicVoluntaryUse { get { if (mimicVoluntaryUse == null) mimicVoluntaryUse = DefDatabase<ThoughtDef>.GetNamedSilentFail("RDF_MimicThought_VoluntaryUse"); return mimicVoluntaryUse; } }
        private static ThoughtDef ObeliskCaptured { get { if (obeliskCaptured == null) obeliskCaptured = DefDatabase<ThoughtDef>.GetNamedSilentFail("RDF_ObeliskThought_Captured"); return obeliskCaptured; } }
        private static ThoughtDef ObeliskFullCapture { get { if (obeliskFullCapture == null) obeliskFullCapture = DefDatabase<ThoughtDef>.GetNamedSilentFail("RDF_ObeliskThought_FullCapture"); return obeliskFullCapture; } }

        private static void Gain(Pawn pawn, ThoughtDef def, Pawn otherPawn = null)
        {
            if (pawn == null || pawn.Dead || def == null || pawn.RaceProps == null || !pawn.RaceProps.Humanlike ||
                (pawn.DevelopmentalStage & DevelopmentalStage.Adult) == 0 || pawn.needs == null || pawn.needs.mood == null ||
                pawn.needs.mood.thoughts == null || pawn.needs.mood.thoughts.memories == null) return;
            try { pawn.needs.mood.thoughts.memories.TryGainMemory(def, otherPawn); } catch { }
        }

        public static void OnMimicCaptured(Pawn victim) { Gain(victim, MimicCaptured); }
        public static void OnMimicVoluntaryUseCompleted(Pawn user, Pawn mimic) { Gain(user, MimicVoluntaryUse, mimic); }
        public static void OnObeliskCaptured(Pawn victim, bool fullActivation) { Gain(victim, fullActivation ? ObeliskFullCapture : ObeliskCaptured); }
    }

    internal static class MimicSlimeInflationState
    {
        public static void Add(Pawn pawn, float severity)
        {
            if (pawn == null || pawn.health == null || severity <= 0f) return;
            float exact = MimicExtractionUtility.GetExactMimicFluidSeverity(pawn);
            if (exact <= 0.001f) return;
            HediffDef def = MimicDefCache.SlimeInflated;
            if (def == null) return;
            Hediff hediff = pawn.health.hediffSet.GetFirstHediffOfDef(def);
            if (hediff == null)
            {
                hediff = HediffMaker.MakeHediff(def, pawn);
                pawn.health.AddHediff(hediff);
            }
            float desired = Math.Min(hediff.Severity + severity, exact);
            hediff.Severity = Mathf.Clamp(desired, 0.01f, def.maxSeverity > 0f ? def.maxSeverity : 3f);
        }

        public static void Set(Pawn pawn, float severity)
        {
            if (pawn == null || pawn.health == null) return;
            HediffDef def = MimicDefCache.SlimeInflated;
            if (def == null) return;
            Hediff hediff = pawn.health.hediffSet.GetFirstHediffOfDef(def);
            if (severity <= 0.001f)
            {
                if (hediff != null) pawn.health.RemoveHediff(hediff);
                return;
            }
            float exact = MimicExtractionUtility.GetExactMimicFluidSeverity(pawn);
            if (exact <= 0.001f)
            {
                if (hediff != null) pawn.health.RemoveHediff(hediff);
                return;
            }
            if (hediff == null)
            {
                hediff = HediffMaker.MakeHediff(def, pawn);
                pawn.health.AddHediff(hediff);
            }
            hediff.Severity = Mathf.Clamp(Math.Min(severity, exact), 0.01f, def.maxSeverity > 0f ? def.maxSeverity : 3f);
        }

        public static void Reduce(Pawn pawn, float severity)
        {
            if (pawn == null || pawn.health == null || severity <= 0f) return;
            HediffDef def = MimicDefCache.SlimeInflated;
            if (def == null) return;
            Hediff hediff = pawn.health.hediffSet.GetFirstHediffOfDef(def);
            if (hediff == null) return;
            float next = Math.Max(0f, hediff.Severity - severity);
            if (next <= 0.001f) pawn.health.RemoveHediff(hediff);
            else hediff.Severity = next;
        }

        // v0.3c0a: RDF_SlimeInflated is semantic Mimic state, not a synonym for
        // generic Cumpilation_Cumflation.  It may only mirror severity that can
        // still be backed by an exact RDF_MimicSlimeFluid source.
        public static void SyncFromExactMimicFluid(Pawn pawn, float trackedMimicSeverity)
        {
            if (pawn == null || pawn.health == null) return;
            float exact = MimicExtractionUtility.GetExactMimicFluidSeverity(pawn);
            float tracked = Math.Max(0f, trackedMimicSeverity);
            float semantic = Math.Min(tracked, Math.Max(0f, exact));
            Set(pawn, semantic);
        }
    }

    internal static class MimicOptionalTypeCache
    {
        private static readonly Dictionary<string, Type> cache = new Dictionary<string, Type>();
        private static readonly HashSet<string> misses = new HashSet<string>();

        public static Type Get(string fullName)
        {
            if (string.IsNullOrEmpty(fullName)) return null;
            Type found;
            if (cache.TryGetValue(fullName, out found)) return found;
            if (misses.Contains(fullName)) return null;
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                found = assemblies[i].GetType(fullName, false);
                if (found != null)
                {
                    cache[fullName] = found;
                    return found;
                }
            }
            misses.Add(fullName);
            return null;
        }
    }


    internal static class MimicSessionOnaholeUtility
    {
        private static readonly HashSet<int> activeDeviceIds = new HashSet<int>();

        public static void LockExternalUse(Thing device)
        {
            if (device == null) return;
            activeDeviceIds.Add(device.thingIDNumber);
            try
            {
                if (device.Faction != Faction.OfPlayer) device.SetFaction(Faction.OfPlayer);
                FieldInfo field = device.GetType().GetField("useRestriction", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                object restriction = field == null ? null : field.GetValue(device);
                if (restriction == null) return;
                MethodInfo forbidAll = restriction.GetType().GetMethod("ForbidAll", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                if (forbidAll != null) forbidAll.Invoke(restriction, null);
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Could not lock Mimic Idol external use: " + ex.Message);
            }
        }

        public static void ClearMimicSessionHediffs(Pawn pawn)
        {
            if (pawn == null || pawn.health == null) return;
            HediffDef[] defs = new HediffDef[]
            {
                MimicDefCache.OnaholeBond,
                MimicDefCache.OnaholeVaginalMachine,
                MimicDefCache.OnaholeAnalMachine,
                MimicDefCache.OnaholeSexMachine
            };
            for (int i = 0; i < defs.Length; i++)
            {
                HediffDef def = defs[i];
                if (def == null) continue;
                Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(def);
                if (h != null && pawn.health.hediffSet.hediffs.Contains(h)) pawn.health.RemoveHediff(h);
            }
            if (pawn.Drawer != null && pawn.Drawer.renderer != null) pawn.Drawer.renderer.SetAllGraphicsDirty();
        }

        public static void Unregister(Thing device)
        {
            if (device != null) activeDeviceIds.Remove(device.thingIDNumber);
        }

        public static bool IsMimicSessionDevice(Thing thing)
        {
            if (thing == null) return false;
            if (activeDeviceIds.Contains(thing.thingIDNumber)) return true;
            return thing.def != null && thing.def.defName == "RDF_MimicIdol";
        }
    }

    [StaticConstructorOnStartup]
    internal static class MimicPawnGizmoBootstrap
    {
        static MimicPawnGizmoBootstrap()
        {
            try
            {
                MethodInfo target = typeof(Pawn).GetMethod("GetGizmos", BindingFlags.Instance | BindingFlags.Public);
                MethodInfo postfix = typeof(MimicPawnGizmoBootstrap).GetMethod("GetGizmosPostfix", BindingFlags.Static | BindingFlags.NonPublic);
                if (target == null || postfix == null)
                {
                    Log.Error("[RDF Anomaly] v0.2b7h could not resolve Pawn.GetGizmos hook.");
                    return;
                }
                Harmony harmony = new Harmony("rdf.rubberdollfactory.anomaly.mimicgizmos.v02b6");
                harmony.Patch(target, null, new HarmonyMethod(postfix));
                int filteredProviders = PatchMimicFloatMenuProviders(harmony);
                bool inspectHook = PatchPawnInspectString(harmony);
                bool externalUseHook = PatchOnaholeJobGiver(harmony);
                bool cumflationVisibilityHook = PatchCumflationVisibility(harmony);
                bool extractionRenderHooks = PatchExtractionRenderHooks(harmony);
                bool exactPenisAnchorHook = PatchSizedApparelPenisAnchor(harmony);
                Log.Message("[RDF Anomaly] v0.2c1b Mimic hooks installed; generic entity-action filters=" + filteredProviders + ", inspect=" + inspectHook + ", external-use guard=" + externalUseHook + ", hidden-Mimic-Cumflation=" + cumflationVisibilityHook + ", extraction-render=" + extractionRenderHooks + ", exact-penis-anchor=" + exactPenisAnchorHook + ".");
            }
            catch (Exception ex)
            {
                Log.Error("[RDF Anomaly] v0.2c1b Mimic pawn gizmo hook failed: " + ex);
            }
        }

        private static bool PatchSizedApparelPenisAnchor(Harmony harmony)
        {
            try
            {
                Type workerType = MimicOptionalTypeCache.Get("SizedApparel.SizedApparelRenderNodeWorker");
                if (workerType == null) return false;
                MethodInfo target = workerType.GetMethod("CanDrawNow", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly,
                    null, new Type[] { typeof(PawnRenderNode), typeof(PawnDrawParms) }, null);
                MethodInfo postfix = typeof(MimicPawnGizmoBootstrap).GetMethod("SizedApparelCanDrawNowPostfix",
                    BindingFlags.Static | BindingFlags.NonPublic);
                if (target == null || postfix == null) return false;
                harmony.Patch(target, null, new HarmonyMethod(postfix));
                return true;
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Could not install exact Sized Apparel penis-anchor hook: " + ex.Message);
                return false;
            }
        }

        private static void SizedApparelCanDrawNowPostfix(PawnRenderNode node, PawnDrawParms parms, bool __result)
        {
            MimicExactPenisVisualAnchor.Capture(node, parms, __result);
        }

        private static int PatchMimicFloatMenuProviders(Harmony harmony)
        {
            int count = 0;
            try
            {
                MethodInfo postfix = typeof(MimicPawnGizmoBootstrap).GetMethod("FilterFloatMenuProviderPostfix", BindingFlags.Static | BindingFlags.NonPublic);
                if (postfix == null) return 0;
                Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
                for (int a = 0; a < assemblies.Length; a++)
                {
                    Type[] types;
                    try { types = assemblies[a].GetTypes(); }
                    catch (ReflectionTypeLoadException ex) { types = ex.Types; }
                    catch { continue; }
                    if (types == null) continue;
                    for (int t = 0; t < types.Length; t++)
                    {
                        Type type = types[t];
                        if (type == null || type.IsAbstract) continue;
                        if (type.Name.IndexOf("FloatMenuOptionProvider", StringComparison.OrdinalIgnoreCase) < 0) continue;
                        MethodInfo[] methods;
                        try { methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly); }
                        catch { continue; }
                        for (int m = 0; m < methods.Length; m++)
                        {
                            MethodInfo method = methods[m];
                            if (method == null || method.Name != "GetOptionsFor") continue;
                            if (method.ReturnType != typeof(IEnumerable<FloatMenuOption>)) continue;
                            ParameterInfo[] parameters = method.GetParameters();
                            bool hasThingArgument = false;
                            for (int i = 0; i < parameters.Length; i++)
                            {
                                if (typeof(Thing).IsAssignableFrom(parameters[i].ParameterType)) { hasThingArgument = true; break; }
                            }
                            if (!hasThingArgument) continue;
                            HarmonyMethod hm = new HarmonyMethod(postfix);
                            hm.priority = Priority.Last;
                            harmony.Patch(method, null, hm);
                            count++;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Mimic generic float-menu filter setup failed: " + ex.Message);
            }
            return count;
        }

        private static bool PatchPawnInspectString(Harmony harmony)
        {
            try
            {
                MethodInfo postfix = typeof(MimicPawnGizmoBootstrap).GetMethod("ThingInspectStringPostfix", BindingFlags.Static | BindingFlags.NonPublic);
                if (postfix == null) return false;
                int count = 0;
                Type type = typeof(Pawn);
                while (type != null && typeof(Thing).IsAssignableFrom(type))
                {
                    MethodInfo target = type.GetMethod("GetInspectString", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
                    if (target != null)
                    {
                        HarmonyMethod hm = new HarmonyMethod(postfix);
                        hm.priority = Priority.Last;
                        harmony.Patch(target, null, hm);
                        count++;
                    }
                    type = type.BaseType;
                }
                return count > 0;
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Cumflation inspect hook setup failed: " + ex.Message);
                return false;
            }
        }

        private static bool PatchCumflationVisibility(Harmony harmony)
        {
            try
            {
                PropertyInfo prop = typeof(Hediff).GetProperty("Visible", BindingFlags.Instance | BindingFlags.Public);
                MethodInfo target = prop == null ? null : prop.GetGetMethod();
                MethodInfo postfix = typeof(MimicPawnGizmoBootstrap).GetMethod("CumflationVisiblePostfix", BindingFlags.Static | BindingFlags.NonPublic);
                if (target == null || postfix == null) return false;
                HarmonyMethod hm = new HarmonyMethod(postfix);
                hm.priority = Priority.Last;
                harmony.Patch(target, null, hm);
                return true;
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Mimic Cumflation visibility hook setup failed: " + ex.Message);
                return false;
            }
        }

        private static void CumflationVisiblePostfix(Hediff __instance, ref bool __result)
        {
            if (!__result || __instance == null) return;
            Pawn pawn = __instance.pawn;
            if (pawn == null || pawn.health == null) return;

            HediffDef slimeDef = MimicDefCache.SlimeInflated;
            if (slimeDef != null && __instance.def == slimeDef)
            {
                // Old/stale saves cannot present ordinary Cumflation as Mimic Slime.
                // No map scan: validate only when RimWorld asks this Hediff to render.
                if (MimicExtractionUtility.GetExactMimicFluidSeverity(pawn) <= 0.001f) __result = false;
                return;
            }

            if (__instance.def != MimicDefCache.Cumflation) return;
            if (slimeDef == null || !pawn.health.hediffSet.HasHediff(slimeDef)) return;
            if (MimicExtractionUtility.GetExactMimicFluidSeverity(pawn) <= 0.001f) return;

            // Keep Cumpilation as a hidden rendering/volume backend only for PURE
            // Mimic inflation. Any ordinary Cum or Obelisk source keeps its normal
            // Cumflation health entry visible as a separate state.
            if (!MimicExtractionUtility.HasNonMimicCumpilationSource(pawn)) __result = false;
        }



        private static bool PatchExtractionRenderHooks(Harmony harmony)
        {
            int patched = 0;
            try
            {
                MethodInfo drawPosTarget = AccessTools.PropertyGetter(typeof(Pawn), "DrawPos");
                MethodInfo drawPosPostfix = typeof(Patch_Pawn_DrawPos_RDFMimicExtractionTank).GetMethod("Postfix", BindingFlags.Static | BindingFlags.Public);
                if (drawPosTarget != null && drawPosPostfix != null)
                {
                    harmony.Patch(drawPosTarget, null, new HarmonyMethod(drawPosPostfix));
                    patched++;
                }

                MethodInfo postureTarget = typeof(Pawn).GetMethod("GetPosture", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                MethodInfo posturePostfix = typeof(Patch_Pawn_GetPosture_RDFMimicExtractionTank).GetMethod("Postfix", BindingFlags.Static | BindingFlags.Public);
                if (postureTarget != null && posturePostfix != null)
                {
                    harmony.Patch(postureTarget, null, new HarmonyMethod(posturePostfix));
                    patched++;
                }

                // v0.2b7i: do not force PawnRenderer.BodyAngle.  That only rotated part of
                // the 1.6 render tree while the head/apparel remained upright.  The tank
                // occupant now uses a real laying posture plus East rotation instead.
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Extraction render hook setup failed: " + ex.Message);
            }
            // DrawPos is mandatory. BodyAngle/posture are normalization helpers and may
            // vary slightly between RimWorld 1.6 builds, so one successfully patched
            // hook is enough to report installation instead of aborting the entire mod.
            return patched > 0;
        }

        private static bool PatchOnaholeJobGiver(Harmony harmony)
        {
            try
            {
                Type targetType = null;
                Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < assemblies.Length && targetType == null; i++)
                    targetType = assemblies[i].GetType("RJW_Onahole.Jobs.JobGiver_UseOnahole", false);
                if (targetType == null) return false;
                MethodInfo target = targetType.GetMethod("TryGiveJob", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                MethodInfo postfix = typeof(MimicPawnGizmoBootstrap).GetMethod("OnaholeJobGiverPostfix", BindingFlags.Static | BindingFlags.NonPublic);
                if (target == null || postfix == null) return false;
                HarmonyMethod hm = new HarmonyMethod(postfix);
                hm.priority = Priority.Last;
                harmony.Patch(target, null, hm);
                return true;
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Mimic external Onahole-use guard setup failed: " + ex.Message);
                return false;
            }
        }

        private static void OnaholeJobGiverPostfix(ref Job __result)
        {
            if (__result == null) return;
            Thing device = __result.GetTarget(TargetIndex.B).Thing;
            if (MimicSessionOnaholeUtility.IsMimicSessionDevice(device)) __result = null;
        }

        private static void ThingInspectStringPostfix(Thing __instance, ref string __result)
        {
            Pawn pawn = __instance as Pawn;
            if (pawn == null || pawn.Dead || pawn.MapHeld == null) return;

            string statueLine = GoldenPlugStatueUtility.StatusLine(pawn);
            if (!string.IsNullOrEmpty(statueLine) && (string.IsNullOrEmpty(__result) || __result.IndexOf("Golden statue:", StringComparison.Ordinal) < 0))
            {
                if (string.IsNullOrEmpty(__result)) __result = statueLine;
                else __result += "\n" + statueLine;
            }

            MapComponent_LatexMimicCaptures component = pawn.MapHeld.GetComponent<MapComponent_LatexMimicCaptures>();
            if (component == null) return;
            float current;
            float mimicRemaining;
            if (!component.TryGetMimicInflationStatus(pawn, out current, out mimicRemaining)) return;
            if (!string.IsNullOrEmpty(__result) && __result.IndexOf("Mimic inflation:", StringComparison.Ordinal) >= 0) return;
            HediffDef def = MimicDefCache.Cumflation;
            float maximum = def != null && def.maxSeverity > 0f ? def.maxSeverity : 3f;
            string line = "Mimic inflation: " + current.ToString("0.000") + " / " + maximum.ToString("0.000") + "  (Mimic-origin remaining: " + mimicRemaining.ToString("0.000") + ")";
            if (string.IsNullOrEmpty(__result)) __result = line;
            else __result += "\n" + line;
        }

        private static void FilterFloatMenuProviderPostfix(object[] __args, ref IEnumerable<FloatMenuOption> __result)
        {
            if (__args == null || __result == null) return;
            Pawn mimic = null;
            for (int i = 0; i < __args.Length; i++)
            {
                Pawn pawn = __args[i] as Pawn;
                if (pawn != null && pawn.def != null && pawn.def.defName == "RDF_LatexMimic") { mimic = pawn; break; }
                Thing thing = __args[i] as Thing;
                Pawn thingPawn = thing as Pawn;
                if (thingPawn != null && thingPawn.def != null && thingPawn.def.defName == "RDF_LatexMimic") { mimic = thingPawn; break; }
            }
            if (mimic == null) return;
            __result = FilterMimicGenericOptions(__result);
        }

        private static IEnumerable<FloatMenuOption> FilterMimicGenericOptions(IEnumerable<FloatMenuOption> original)
        {
            if (original == null) yield break;
            foreach (FloatMenuOption option in original)
            {
                if (option == null) continue;
                string label = option.Label;
                if (!string.IsNullOrEmpty(label))
                {
                    string lower = label.ToLowerInvariant();
                    // RJW's generic contained-entity action is not the RDF controlled-use path.
                    // Suppress only rape-labelled generic actions for this Def; ordinary Anomaly
                    // study/transfer/release controls and every non-Mimic target remain untouched.
                    if (lower.IndexOf("rape", StringComparison.Ordinal) >= 0) continue;
                }
                yield return option;
            }
        }

        private static void GetGizmosPostfix(Pawn __instance, ref IEnumerable<Gizmo> __result)
        {
            if (__instance == null) return;
            IEnumerable<Gizmo> result = __result;
            if (__instance.def != null && __instance.def.defName == "RDF_LatexMimic")
                result = AppendMimicGizmos(__instance, result);
            result = GoldenPlugStatueGizmos.Append(__instance, result);
            __result = result;
        }

        private static IEnumerable<Gizmo> AppendMimicGizmos(Pawn mimic, IEnumerable<Gizmo> original)
        {
            if (original != null)
            {
                foreach (Gizmo gizmo in original) yield return gizmo;
            }

            Command_Action command = CompMimicContainedUse.MakeUseCommand(mimic);
            if (command != null) yield return command;
        }
    }

    internal static class MimicContainmentUtility
    {
        public static bool IsContained(Pawn pawn)
        {
            if (pawn == null || pawn.Dead) return false;

            // A pawn secured by an Anomaly holding spot/platform is moved into the platform's
            // ThingOwner. Such a pawn is selectable but is no longer Spawned and pawn.Map is null.
            // The holding-target comp remains the authoritative vanilla containment state.
            CompHoldingPlatformTarget holding = pawn.TryGetComp<CompHoldingPlatformTarget>();
            if (holding != null && holding.CurrentlyHeldOnPlatform) return true;

            // MapHeld / PositionHeld follow the ThingOwner chain and therefore also work while
            // the contained entity itself is despawned inside Building_HoldingPlatform.
            Map map = pawn.MapHeld;
            if (map == null) return false;
            IntVec3 center = pawn.PositionHeld;
            if (!center.InBounds(map)) return false;

            // Fallback for basic Holding Spots and unusual holder-state transitions.
            for (int dx = -2; dx <= 2; dx++)
            {
                for (int dz = -2; dz <= 2; dz++)
                {
                    IntVec3 cell = new IntVec3(center.x + dx, center.y, center.z + dz);
                    if (!cell.InBounds(map)) continue;
                    List<Thing> things = cell.GetThingList(map);
                    for (int i = 0; i < things.Count; i++)
                    {
                        Thing thing = things[i];
                        if (thing == null || thing.def == null) continue;
                        string name = thing.def.defName;
                        if (name == "HoldingSpot" || name == "HoldingPlatform") return true;
                    }
                }
            }
            return false;
        }
    }

    // Exact visual anchor capture for the male Sized Apparel render node.
    // b7l deliberately records the final render-tree matrix of the visible Penis node
    // while that one node is already being evaluated by Sized Apparel.  This avoids
    // converting between Onahole module-local and pawn/skeleton-local coordinate spaces.
    internal static class MimicExactPenisVisualAnchor
    {
        private static readonly Dictionary<int, Vector3> positions = new Dictionary<int, Vector3>();
        private static FieldInfo sizedNodePartField;
        private static FieldInfo sizedPartKindField;
        private static MethodInfo tryGetMatrixMethod;
        private static bool reflectionResolved;

        private static void ResolveReflection(PawnRenderNode node)
        {
            if (reflectionResolved) return;
            reflectionResolved = true;
            if (node != null)
            {
                Type nodeType = node.GetType();
                sizedNodePartField = nodeType.GetField("part", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (sizedNodePartField != null)
                {
                    sizedPartKindField = sizedNodePartField.FieldType.GetField("bodyPartOf", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                }
            }

            MethodInfo[] methods = typeof(PawnRenderTree).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo method = methods[i];
                if (method.Name != "TryGetMatrix") continue;
                ParameterInfo[] p = method.GetParameters();
                if (p.Length != 3) continue;
                if (p[0].ParameterType != typeof(PawnRenderNode)) continue;
                tryGetMatrixMethod = method;
                break;
            }
        }

        private static bool IsPenisNode(PawnRenderNode node)
        {
            if (node == null || node.GetType().FullName != "SizedApparel.SizedApparelRenderNode") return false;
            ResolveReflection(node);
            if (sizedNodePartField == null || sizedPartKindField == null) return false;
            try
            {
                object part = sizedNodePartField.GetValue(node);
                if (part == null) return false;
                object kind = sizedPartKindField.GetValue(part);
                return kind != null && string.Equals(kind.ToString(), "Penis", StringComparison.Ordinal);
            }
            catch { return false; }
        }

        public static void Capture(PawnRenderNode node, PawnDrawParms parms, bool canDraw)
        {
            if (!canDraw || node == null || parms.pawn == null || parms.Portrait) return;
            Pawn pawn = parms.pawn;
            if (pawn.health == null) return;
            HediffDef maleDef = MimicDefCache.OnaholeSexMachine;
            if (maleDef == null || pawn.health.hediffSet.GetFirstHediffOfDef(maleDef) == null) return;
            Building_Bed bed = pawn.CurrentBed();
            if (bed == null || bed.def == null || bed.def.defName != "RDF_MimicIdol") return;
            if (!IsPenisNode(node) || tryGetMatrixMethod == null || node.tree == null) return;

            try
            {
                object[] args = new object[] { node, parms, default(Matrix4x4) };
                object result = tryGetMatrixMethod.Invoke(node.tree, args);
                if (!(result is bool) || !(bool)result) return;
                Matrix4x4 matrix = (Matrix4x4)args[2];
                Vector3 pos = matrix.GetColumn(3);
                Vector3 diff = pos - pawn.DrawPos;
                if (new Vector2(diff.x, diff.z).sqrMagnitude > 4f) return;
                positions[pawn.thingIDNumber] = pos;
            }
            catch { }
        }

        public static bool TryGet(Pawn pawn, out Vector3 pos)
        {
            pos = Vector3.zero;
            if (pawn == null) return false;
            Building_Bed bed = pawn.CurrentBed();
            if (bed == null || bed.def == null || bed.def.defName != "RDF_MimicIdol") return false;
            return positions.TryGetValue(pawn.thingIDNumber, out pos);
        }
    }

    // RDF-only male module arm for the temporary Mimic Idol.
    // b7l uses the final world-space matrix of Sized Apparel's visible Penis render node
    // as the primary contact anchor.  This avoids the b7k mistake of translating from
    // the Onahole SexMachine graphic center between incompatible local coordinate spaces.
    // The canister remains a separate overlay and bobs around that exact visual anchor.
    public class CompProperties_MimicIdolArmOverlay : CompProperties
    {
        public Vector2 drawSize = new Vector2(1.75f, 1.75f);
        public Vector2 canisterDrawSize = new Vector2(0.34f, 0.26f);
        public int frameCount = 16;
        public float framesPerSecond = 16f;
        public float canisterBob = 0.18f;
        public CompProperties_MimicIdolArmOverlay() { compClass = typeof(CompMimicIdolArmOverlay); }
    }

    internal static class MimicIdolMaleArmAnchorUtility
    {
        private static PropertyInfo pawnProperty;
        private static bool pawnPropertyResolved;

        private static MethodInfo getRegisteredPositionMethod;
        private static bool positionMethodResolved;

        private static MethodInfo pawnTransformDataMethod;
        private static bool transformMethodResolved;
        private static FieldInfo transformOffsetField;
        private static FieldInfo transformSeparationField;

        // Sized Apparel is optional.  When present, use the exact per-pawn Penis
        // skeleton/bone offset instead of treating the center of Onahole's
        // SexMachine render node as if it were the genital position.
        private static bool sizedApparelResolved;
        private static Type sizedApparelCompType;
        private static PropertyInfo sizedSkeletonProperty;
        private static FieldInfo sizedBodyWidthField;
        private static MethodInfo sizedFindBoneMethod;
        private static FieldInfo boneNorthField;
        private static FieldInfo boneEastField;
        private static FieldInfo boneSouthField;
        private static FieldInfo boneWestField;
        private static FieldInfo boneTransformInitialPositionField;

        public static Pawn BoundPawn(Thing thing)
        {
            if (thing == null) return null;
            if (!pawnPropertyResolved)
            {
                pawnPropertyResolved = true;
                Type current = thing.GetType();
                while (current != null && pawnProperty == null)
                {
                    pawnProperty = current.GetProperty("Pawn", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                    current = current.BaseType;
                }
            }
            if (pawnProperty == null) return null;
            try { return pawnProperty.GetValue(thing, null) as Pawn; }
            catch { return null; }
        }

        private static void ResolvePositionMethod()
        {
            if (positionMethodResolved) return;
            positionMethodResolved = true;
            Type type = MimicOptionalTypeCache.Get("RJW_Onahole.Utilities.PositionUtility");
            if (type == null) return;
            getRegisteredPositionMethod = type.GetMethod("GetPosition", BindingFlags.Static | BindingFlags.Public, null,
                new Type[] { typeof(Pawn), typeof(HediffDef), typeof(bool) }, null);
        }

        private static void ResolveTransformMethod()
        {
            if (transformMethodResolved) return;
            transformMethodResolved = true;
            Type type = MimicOptionalTypeCache.Get("RJW_Onahole.Utilities.TransformUtility");
            if (type == null) return;
            pawnTransformDataMethod = type.GetMethod("PawnTransformData", BindingFlags.Static | BindingFlags.Public, null,
                new Type[] { typeof(Pawn), typeof(HediffDef), typeof(bool), typeof(bool) }, null);
        }

        private static void ResolveSizedApparel()
        {
            if (sizedApparelResolved) return;
            sizedApparelResolved = true;

            sizedApparelCompType = MimicOptionalTypeCache.Get("SizedApparel.ApparelRecorderComp");
            if (sizedApparelCompType == null) return;

            sizedSkeletonProperty = sizedApparelCompType.GetProperty("Skeleton",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            sizedBodyWidthField = sizedApparelCompType.GetField("bodyWidth",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (sizedSkeletonProperty == null) return;

            Type skeletonType = sizedSkeletonProperty.PropertyType;
            sizedFindBoneMethod = skeletonType.GetMethod("FindBone",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null,
                new Type[] { typeof(string) }, null);
            if (sizedFindBoneMethod == null) return;

            Type boneType = sizedFindBoneMethod.ReturnType;
            boneNorthField = boneType.GetField("north", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            boneEastField = boneType.GetField("east", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            boneSouthField = boneType.GetField("south", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            boneWestField = boneType.GetField("west", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            FieldInfo sampleTransformField = boneEastField ?? boneSouthField ?? boneNorthField ?? boneWestField;
            if (sampleTransformField != null)
            {
                boneTransformInitialPositionField = sampleTransformField.FieldType.GetField("InitialPosition",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            }
        }

        private static object SizedApparelComp(Pawn pawn)
        {
            ResolveSizedApparel();
            if (pawn == null || sizedApparelCompType == null || pawn.AllComps == null) return null;

            for (int i = 0; i < pawn.AllComps.Count; i++)
            {
                ThingComp comp = pawn.AllComps[i];
                if (comp != null && sizedApparelCompType.IsInstanceOfType(comp)) return comp;
            }
            return null;
        }

        private static bool TrySizedApparelPenisLocal(Pawn pawn, out Vector3 local)
        {
            local = Vector3.zero;
            object comp = SizedApparelComp(pawn);
            if (comp == null || sizedSkeletonProperty == null || sizedFindBoneMethod == null ||
                boneTransformInitialPositionField == null) return false;

            try
            {
                object skeleton = sizedSkeletonProperty.GetValue(comp, null);
                if (skeleton == null) return false;
                object bone = sizedFindBoneMethod.Invoke(skeleton, new object[] { "Penis" });
                if (bone == null) return false;

                FieldInfo transformField;
                bool mirrorX = false;
                Rot4 facing = pawn.Rotation;
                if (facing == Rot4.North) transformField = boneNorthField;
                else if (facing == Rot4.East) transformField = boneEastField;
                else if (facing == Rot4.West)
                {
                    transformField = boneWestField;
                    if (transformField == null)
                    {
                        transformField = boneEastField;
                        mirrorX = true;
                    }
                }
                else transformField = boneSouthField;

                if (transformField == null) return false;
                object transform = transformField.GetValue(bone);
                if (transform == null && facing == Rot4.West && boneEastField != null)
                {
                    transform = boneEastField.GetValue(bone);
                    mirrorX = true;
                }
                if (transform == null) return false;

                Vector3 initial = (Vector3)boneTransformInitialPositionField.GetValue(transform);
                if (mirrorX) initial.x = -initial.x;

                float bodyWidth = 1f;
                if (sizedBodyWidthField != null)
                {
                    object widthValue = sizedBodyWidthField.GetValue(comp);
                    if (widthValue is float) bodyWidth = (float)widthValue;
                }
                if (bodyWidth < 0.05f || bodyWidth > 5f) bodyWidth = 1f;

                local = initial * bodyWidth;
                return new Vector2(local.x, local.z).sqrMagnitude <= 4f;
            }
            catch
            {
                return false;
            }
        }

        private static bool TryOnaholeMachineLocal(Pawn pawn, HediffDef sexMachineDef, out Vector3 local)
        {
            local = Vector3.zero;
            ResolveTransformMethod();
            if (pawnTransformDataMethod == null) return false;

            try
            {
                object data = pawnTransformDataMethod.Invoke(null, new object[] { pawn, sexMachineDef, false, false });
                if (data == null) return false;

                Type dataType = data.GetType();
                if (transformOffsetField == null)
                    transformOffsetField = dataType.GetField("Offset", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (transformSeparationField == null)
                    transformSeparationField = dataType.GetField("Separation", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                Vector3 offset = transformOffsetField == null ? Vector3.zero : (Vector3)transformOffsetField.GetValue(data);
                float separation = transformSeparationField == null ? 0f : (float)transformSeparationField.GetValue(data);
                local = new Vector3(separation, 0f, offset.z);
                return new Vector2(local.x, local.z).sqrMagnitude <= 8f;
            }
            catch
            {
                return false;
            }
        }

        private static bool TryRegisteredMachinePosition(Pawn pawn, HediffDef sexMachineDef, out Vector3 position)
        {
            position = Vector3.zero;
            ResolvePositionMethod();
            if (getRegisteredPositionMethod == null) return false;

            try
            {
                object boxed = getRegisteredPositionMethod.Invoke(null, new object[] { pawn, sexMachineDef, false });
                if (boxed == null || boxed.GetType() != typeof(Vector3)) return false;

                Vector3 registered = (Vector3)boxed;
                Vector3 diff = registered - pawn.DrawPos;
                if (new Vector2(diff.x, diff.z).sqrMagnitude > 8f) return false;

                position = registered;
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool TryMaleAnchor(Pawn pawn, float bodyAngleDegrees, out Vector3 position)
        {
            position = Vector3.zero;
            if (pawn == null || pawn.health == null) return false;

            HediffDef sexMachineDef = MimicDefCache.OnaholeSexMachine;
            if (sexMachineDef == null) return false;
            Hediff sexMachine = pawn.health.hediffSet.GetFirstHediffOfDef(sexMachineDef);
            if (sexMachine == null) return false;

            // Preferred b7l path: this is the final world-space center of the exact
            // visible Sized Apparel Penis render node.  No Onahole/module coordinate
            // conversion and no guessed world offset is involved.
            if (MimicExactPenisVisualAnchor.TryGet(pawn, out position)) return true;

            Vector3 genitalLocal;
            bool haveGenitalLocal = TrySizedApparelPenisLocal(pawn, out genitalLocal);
            Quaternion bodyRotation = Quaternion.Euler(0f, bodyAngleDegrees, 0f);

            // First-frame fallback before the penis render node has been captured.
            // Use the pawn's actual DrawPos plus the Sized Apparel bone only; do NOT
            // rebase this through the SexMachine graphic center (the b7k error).
            if (haveGenitalLocal)
            {
                position = pawn.DrawPos + bodyRotation * genitalLocal;
                return true;
            }

            // Sized Apparel is optional.  Retain the Onahole machine position only as
            // a last fallback when there is no penis render node/bone available.
            Vector3 registeredMachine;
            if (TryRegisteredMachinePosition(pawn, sexMachineDef, out registeredMachine))
            {
                position = registeredMachine;
                return true;
            }

            Vector3 machineLocal;
            if (TryOnaholeMachineLocal(pawn, sexMachineDef, out machineLocal)
                )
            {
                position = pawn.DrawPos + bodyRotation * machineLocal;
                return true;
            }

            return false;
        }
    }

    [StaticConstructorOnStartup]

    public class CompMimicIdolArmOverlay : ThingComp
    {
        private static Graphic[] graphics;
        private static Graphic canisterGraphic;
        private static bool graphicsInitialized;
        private static readonly float[] SocketX = new float[] { 251.7f,251.7f,258.6f,258.6f,268.7f,268.7f,264.8f,264.8f,264.8f,264.8f,268.7f,268.7f,258.6f,258.6f,251.7f,251.7f };
        private static readonly float[] SocketY = new float[] { 292.0f,292.0f,289.0f,289.0f,291.2f,291.2f,278.2f,278.2f,278.2f,278.2f,291.2f,291.2f,289.0f,289.0f,292.0f,292.0f };
        public CompProperties_MimicIdolArmOverlay Props { get { return (CompProperties_MimicIdolArmOverlay)props; } }

        private void EnsureGraphics()
        {
            if (graphicsInitialized) return;
            graphicsInitialized = true;
            int count = Math.Max(1, Props.frameCount);
            graphics = new Graphic[count];
            for (int i = 0; i < count; i++)
            {
                string path = "RDF/Anomaly/Animations/MimicIdolMaleArm_" + i.ToString("00");
                graphics[i] = GraphicDatabase.Get<Graphic_Single>(path, ShaderDatabase.Cutout, Props.drawSize, Color.white, 0);
            }
            canisterGraphic = GraphicDatabase.Get<Graphic_Single>("RDF/Anomaly/Animations/MimicIdolMaleCanister", ShaderDatabase.Cutout,
                Props.canisterDrawSize, Color.white, 0);
        }

        public override void PostDraw()
        {
            base.PostDraw();
            if (parent == null || parent.Destroyed) return;
            Pawn pawn = MimicIdolMaleArmAnchorUtility.BoundPawn(parent);
            Vector3 maleAnchor;
            // RDF_MimicIdol uses the same fixed 280 degree body angle as its
            // Onahole CompForceRotation.  The anchor utility applies that angle
            // to the local machine-to-genital correction.
            if (!MimicIdolMaleArmAnchorUtility.TryMaleAnchor(pawn, 280f, out maleAnchor)) return;

            EnsureGraphics();
            if (graphics == null || graphics.Length == 0) return;
            int ticks = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            float fps = Props.framesPerSecond <= 0.01f ? 16f : Props.framesPerSecond;
            int ticksPerFrame = Math.Max(1, Mathf.RoundToInt(60f / fps));
            int frame = (ticks / ticksPerFrame) % graphics.Length;
            Graphic graphic = graphics[frame];
            if (graphic == null) return;

            // Align the socket that originally held the canister to the corrected
            // male-genital contact anchor.  b7l prefers the final matrix position of
            // Sized Apparel's actual visible Penis render node.
            float socketX = frame < SocketX.Length ? SocketX[frame] : 256f;
            float socketY = frame < SocketY.Length ? SocketY[frame] : 292f;
            float localX = (socketX - 256f) / 512f * Props.drawSize.x;
            float localZ = (256f - socketY) / 512f * Props.drawSize.y;

            float phase = ((float)frame / (float)Math.Max(1, graphics.Length)) * Mathf.PI * 2f;
            float bob = Mathf.Sin(phase) * Props.canisterBob;
            Vector3 socketTarget = maleAnchor;
            // Keep the tentacle socket centered on the male module.  The separate
            // canister below is the moving piece; this prevents the whole arm from
            // sagging down with the stroke.

            Vector3 pos = socketTarget;
            pos.x -= localX;
            pos.z -= localZ;
            pos.y = AltitudeLayer.PawnRope.AltitudeFor() + 0.003f;
            graphic.Draw(pos, Rot4.North, parent, 0f);

            if (canisterGraphic != null)
            {
                Vector3 canisterPos = maleAnchor;
                canisterPos.z += bob;
                canisterPos.y = AltitudeLayer.MoteOverhead.AltitudeFor() + 0.004f;
                canisterGraphic.Draw(canisterPos, Rot4.North, parent, 0f);
            }
        }
    }

    public class CompProperties_MimicProduction : CompProperties
    {
        public int intervalTicks = 120000;
        public int latexAmount = 12;
        public int livingLatexAmount = 5;
        public CompProperties_MimicProduction() { compClass = typeof(CompMimicProduction); }
    }

    public class CompMimicProduction : ThingComp
    {
        private int nextProduceTick;
        public CompProperties_MimicProduction Props { get { return (CompProperties_MimicProduction)props; } }
        public override void PostExposeData() { base.PostExposeData(); Scribe_Values.Look(ref nextProduceTick, "rdfNextMimicProduceTick", 0); }
        public override void CompTickRare()
        {
            base.CompTickRare();
            Pawn pawn = parent as Pawn;
            if (pawn == null || pawn.Dead) return;
            if (!IsOnHoldingPlatform(pawn))
            {
                // Production is a containment benefit, not an elapsed-world timer. Escaping or
                // being released resets the batch timer; a newly secured Mimic starts a fresh cycle.
                nextProduceTick = 0;
                return;
            }
            Map heldMap = pawn.MapHeld;
            if (heldMap == null) return;
            IntVec3 heldPos = pawn.PositionHeld;
            if (!heldPos.InBounds(heldMap)) return;
            int now = Find.TickManager.TicksGame;
            if (nextProduceTick <= 0) nextProduceTick = now + Props.intervalTicks;
            if (now < nextProduceTick) return;
            nextProduceTick = now + Props.intervalTicks;
            SpawnResource("Latex", Props.latexAmount, heldPos, heldMap);
            SpawnResource("RDF_LivingLatex", Props.livingLatexAmount, heldPos, heldMap);
        }
        public override string CompInspectStringExtra()
        {
            Pawn pawn = parent as Pawn;
            if (pawn == null || !MimicContainmentUtility.IsContained(pawn)) return null;
            int now = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            int remaining = nextProduceTick > now ? nextProduceTick - now : Props.intervalTicks;
            float days = remaining / 60000f;
            return "Contained production: " + Props.latexAmount + " Latex + " + Props.livingLatexAmount + " Living Latex in " + days.ToString("0.0") + " day(s).";
        }

        private static bool IsOnHoldingPlatform(Pawn pawn)
        {
            return MimicContainmentUtility.IsContained(pawn);
        }
        private static void SpawnResource(string defName, int amount, IntVec3 cell, Map map)
        {
            if (amount <= 0 || map == null) return;
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (def == null) { Log.Warning("[RDF Anomaly] Missing resource def " + defName + "; Mimic production skipped for that resource."); return; }
            Thing thing = ThingMaker.MakeThing(def); thing.stackCount = Math.Min(amount, def.stackLimit); GenPlace.TryPlaceThing(thing, cell, map, ThingPlaceMode.Near);
        }
    }

    internal sealed class MimicDisguiseSpec
    {
        public readonly string sourceDefName;
        public readonly string mimicDefName;
        public readonly bool workstation;
        public readonly string fallbackStuffDefName;
        public readonly string[] allowedRoomRoles;

        public MimicDisguiseSpec(string sourceDefName, string mimicDefName, bool workstation, string fallbackStuffDefName, params string[] allowedRoomRoles)
        {
            this.sourceDefName = sourceDefName;
            this.mimicDefName = mimicDefName;
            this.workstation = workstation;
            this.fallbackStuffDefName = fallbackStuffDefName;
            this.allowedRoomRoles = allowedRoomRoles;
        }
    }

    internal sealed class MimicDisguiseChoice
    {
        public MimicDisguiseSpec spec;
        public ThingDef def;
        public ThingDef stuff;
        public IntVec3 placementNear;
        public Rot4 rotation;
        // v0.2c1b: placement is locked to the same real RimWorld RoomRoleDef that
        // selected the disguise. This prevents a 3x1 bench chosen for a workshop
        // from spilling across a wall/door into an adjacent kitchen, laboratory, etc.
        public string roomRoleDefName;
    }

    internal static class MimicRoomUtility
    {
        public static string RoleDefNameAt(Map map, IntVec3 cell)
        {
            if (map == null || !cell.IsValid || !cell.InBounds(map)) return null;
            try
            {
                Room room = cell.GetRoom(map);
                RoomRoleDef role = room == null ? null : room.Role;
                return role == null ? null : role.defName;
            }
            catch { return null; }
        }

        public static bool SameRole(Map map, IntVec3 cell, string requiredRole)
        {
            if (string.IsNullOrEmpty(requiredRole)) return true;
            return string.Equals(RoleDefNameAt(map, cell), requiredRole, StringComparison.Ordinal);
        }

        public static bool IsWorkRoom(string role)
        {
            return role == "Kitchen" || role == "Workshop" || role == "Laboratory";
        }
    }

    // Exact Core-def disguise catalog. No texture copies are used: every RDF disguise
    // references the same texPath/GraphicClass as the corresponding loaded Core ThingDef.
    // v0.2c1b additionally uses RimWorld's real RoomRoleDef, not room labels or guessed names.
    internal static class MimicDisguiseCatalog
    {
        private static readonly MimicDisguiseSpec[] specs = new MimicDisguiseSpec[]
        {
            new MimicDisguiseSpec("DiningChair",         "RDF_LatexMimicDisguiseChair",               false, "WoodLog", "DiningRoom", "RecRoom", "Bedroom", "Barracks", "PrisonCell", "PrisonBarracks", "Hospital", "Room"),
            // Stool is the safe one-cell fallback and is plausible in utility/work rooms too.
            new MimicDisguiseSpec("Stool",               "RDF_LatexMimicDisguiseStool",               false, "WoodLog", "DiningRoom", "RecRoom", "Bedroom", "Barracks", "PrisonCell", "PrisonBarracks", "Hospital", "Room", "Kitchen", "Workshop", "Laboratory", "Storeroom", "Barn"),
            new MimicDisguiseSpec("Armchair",            "RDF_LatexMimicDisguiseArmchair",            false, "Cloth",   "DiningRoom", "RecRoom", "Bedroom", "Barracks", "Room"),
            new MimicDisguiseSpec("TableSculpting",      "RDF_LatexMimicDisguiseWork_ArtBench",       true,  "WoodLog", "Workshop"),
            // Butcher tables belong to kitchens for Mimic-disguise purposes even though Core's
            // ThingDef does not itself force a workTableRoomRole.
            new MimicDisguiseSpec("TableButcher",        "RDF_LatexMimicDisguiseWork_ButcherTable",   true,  "WoodLog", "Kitchen"),
            new MimicDisguiseSpec("HandTailoringBench",  "RDF_LatexMimicDisguiseWork_HandTailor",     true,  "WoodLog", "Workshop"),
            new MimicDisguiseSpec("TableStonecutter",    "RDF_LatexMimicDisguiseWork_Stonecutter",    true,  "WoodLog", "Workshop"),
            new MimicDisguiseSpec("SimpleResearchBench", "RDF_LatexMimicDisguiseWork_ResearchBench",  true,  "WoodLog", "Laboratory")
        };

        private sealed class Candidate
        {
            public MimicDisguiseSpec spec;
            public Building model;
            public float distance;
            public string roomRoleDefName;
        }

        public static bool IsWorkstationDef(ThingDef def)
        {
            if (def == null || def.defName == null) return false;
            return def.defName.StartsWith("RDF_LatexMimicDisguiseWork_", StringComparison.Ordinal);
        }

        public static bool AllowsRoomRole(MimicDisguiseSpec spec, string roomRoleDefName)
        {
            if (spec == null) return false;
            if (string.IsNullOrEmpty(roomRoleDefName)) return !spec.workstation;
            string[] roles = spec.allowedRoomRoles;
            if (roles == null || roles.Length == 0) return true;
            for (int i = 0; i < roles.Length; i++)
                if (string.Equals(roles[i], roomRoleDefName, StringComparison.Ordinal)) return true;
            return false;
        }

        public static MimicDisguiseChoice Choose(Map map, IntVec3 near, Rot4 fallbackRotation)
        {
            string nearRole = MimicRoomUtility.RoleDefNameAt(map, near);
            List<Candidate> valid = new List<Candidate>();
            List<Candidate> sameRoleWork = new List<Candidate>();
            List<Candidate> sameRoleSeats = new List<Candidate>();

            if (map != null && map.listerBuildings != null)
            {
                List<Building> buildings = map.listerBuildings.allBuildingsColonist;
                if (buildings != null)
                {
                    for (int i = 0; i < buildings.Count; i++)
                    {
                        Building building = buildings[i];
                        if (building == null || building.Destroyed || !building.Spawned || building.def == null) continue;
                        MimicDisguiseSpec spec = FindBySourceDef(building.def.defName);
                        if (spec == null) continue;
                        string modelRole = MimicRoomUtility.RoleDefNameAt(map, building.Position);
                        if (!AllowsRoomRole(spec, modelRole)) continue;

                        Candidate candidate = new Candidate();
                        candidate.spec = spec;
                        candidate.model = building;
                        candidate.distance = building.Position.DistanceToSquared(near);
                        candidate.roomRoleDefName = modelRole;
                        valid.Add(candidate);

                        if (!string.IsNullOrEmpty(nearRole) && string.Equals(modelRole, nearRole, StringComparison.Ordinal))
                        {
                            if (spec.workstation) sameRoleWork.Add(candidate);
                            else sameRoleSeats.Add(candidate);
                        }
                    }
                }
            }

            Candidate selected = null;
            if (!string.IsNullOrEmpty(nearRole))
            {
                // In Kitchen/Workshop/Laboratory, prefer a workstation that actually belongs
                // to that room role. In social/private rooms, prefer seating.
                if (MimicRoomUtility.IsWorkRoom(nearRole))
                {
                    selected = PickNear(sameRoleWork);
                    if (selected == null) selected = PickNear(sameRoleSeats);
                }
                else
                {
                    selected = PickNear(sameRoleSeats);
                }
            }

            // If the escaped Mimic is currently in a room but that exact room contains no
            // catalog model, choose a disguise class that is semantically valid for the role.
            MimicDisguiseSpec chosenSpec = selected == null ? PickSpecForRole(nearRole) : selected.spec;
            string chosenRole = selected == null ? nearRole : selected.roomRoleDefName;

            // Outdoors/corridors/undefined room role: follow the nearest already-existing
            // plausible model, preserving the old behavior without placing a workshop bench in a kitchen.
            if (chosenSpec == null)
            {
                selected = PickNear(valid);
                if (selected != null)
                {
                    chosenSpec = selected.spec;
                    chosenRole = selected.roomRoleDefName;
                }
            }

            if (chosenSpec == null)
            {
                chosenSpec = specs[1]; // stool: safest one-cell visual fallback
                chosenRole = nearRole;
            }

            ThingDef mimicDef = DefDatabase<ThingDef>.GetNamedSilentFail(chosenSpec.mimicDefName);
            if (mimicDef == null)
            {
                chosenSpec = specs[1];
                mimicDef = DefDatabase<ThingDef>.GetNamedSilentFail(chosenSpec.mimicDefName);
            }
            if (mimicDef == null) return null;

            MimicDisguiseChoice result = new MimicDisguiseChoice();
            result.spec = chosenSpec;
            result.def = mimicDef;
            result.roomRoleDefName = chosenRole;
            result.rotation = selected != null && selected.model != null ? selected.model.Rotation : fallbackRotation;
            result.placementNear = selected != null && selected.model != null ? selected.model.Position : near;
            result.stuff = selected != null && selected.model != null ? selected.model.Stuff : null;
            if (result.stuff == null && !string.IsNullOrEmpty(chosenSpec.fallbackStuffDefName))
                result.stuff = DefDatabase<ThingDef>.GetNamedSilentFail(chosenSpec.fallbackStuffDefName);
            return result;
        }

        private static MimicDisguiseSpec PickSpecForRole(string role)
        {
            if (string.IsNullOrEmpty(role)) return null;
            List<MimicDisguiseSpec> work = new List<MimicDisguiseSpec>();
            List<MimicDisguiseSpec> seats = new List<MimicDisguiseSpec>();
            for (int i = 0; i < specs.Length; i++)
            {
                if (!AllowsRoomRole(specs[i], role)) continue;
                if (specs[i].workstation) work.Add(specs[i]); else seats.Add(specs[i]);
            }
            List<MimicDisguiseSpec> pool = MimicRoomUtility.IsWorkRoom(role) && work.Count > 0 ? work : seats;
            if (pool == null || pool.Count == 0) return null;
            return pool[Rand.Range(0, pool.Count)];
        }

        private static MimicDisguiseSpec FindBySourceDef(string defName)
        {
            if (string.IsNullOrEmpty(defName)) return null;
            for (int i = 0; i < specs.Length; i++)
                if (specs[i].sourceDefName == defName) return specs[i];
            return null;
        }

        private static Candidate PickNear(List<Candidate> candidates)
        {
            if (candidates == null || candidates.Count == 0) return null;
            candidates.Sort(delegate(Candidate a, Candidate b) { return a.distance.CompareTo(b.distance); });
            int count = Math.Min(8, candidates.Count);
            return candidates[Rand.Range(0, count)];
        }
    }

    internal static class MimicWorkstationRegistry
    {
        private static readonly Dictionary<Map, HashSet<Thing>> byMap = new Dictionary<Map, HashSet<Thing>>();

        public static void Register(Thing thing)
        {
            if (thing == null || thing.Map == null) return;
            HashSet<Thing> set;
            if (!byMap.TryGetValue(thing.Map, out set))
            {
                set = new HashSet<Thing>();
                byMap.Add(thing.Map, set);
            }
            set.Add(thing);
        }

        public static void Deregister(Thing thing, Map map)
        {
            if (thing == null || map == null) return;
            HashSet<Thing> set;
            if (!byMap.TryGetValue(map, out set)) return;
            set.Remove(thing);
            if (set.Count == 0) byMap.Remove(map);
        }

        public static IEnumerable<Thing> Things(Map map)
        {
            HashSet<Thing> set;
            if (map == null || !byMap.TryGetValue(map, out set)) yield break;
            foreach (Thing thing in set)
                if (thing != null && !thing.Destroyed && thing.Spawned) yield return thing;
        }

        public static bool Any(Map map)
        {
            HashSet<Thing> set;
            return map != null && byMap.TryGetValue(map, out set) && set.Count > 0;
        }
    }

    public class CompProperties_MimicUsageTrap : CompProperties
    {
        public CompProperties_MimicUsageTrap() { compClass = typeof(CompMimicUsageTrap); }
    }

    // Workstation trap state is local to the disguised Thing. Registration is event-driven;
    // the fake-work WorkGiver never scans the map or the pawn list.
    public class CompMimicUsageTrap : ThingComp
    {
        private Pawn currentUser;
        private int useTicks;
        private bool triggering;
        private int armedAtTick;
        private int lureReadyTick;

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            MimicWorkstationRegistry.Register(parent);
            if (!respawningAfterLoad && armedAtTick <= 0) ArmAfterTicks(0);
        }

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            MimicWorkstationRegistry.Deregister(parent, map);
            base.PostDeSpawn(map);
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref armedAtTick, "rdfMimicWorkstationArmedAtTick", 0);
            Scribe_Values.Look(ref lureReadyTick, "rdfMimicWorkstationLureReadyTick", 0);
        }

        public void ArmAfterTicks(int ticks)
        {
            int now = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            armedAtTick = now + Math.Max(0, ticks);
            // A short randomized pause keeps a newly appeared bench from instantly stealing
            // the first available worker while still letting it act as a convincing workstation.
            lureReadyTick = armedAtTick + Rand.Range(300, 901);
            currentUser = null;
            useTicks = 0;
            triggering = false;
        }

        public bool ReadyForFakeWork
        {
            get
            {
                int now = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
                return !triggering && parent != null && parent.Spawned && now >= armedAtTick && now >= lureReadyTick;
            }
        }

        public override void CompTick()
        {
            base.CompTick();
            if (triggering || parent == null || !parent.Spawned || parent.Map == null) return;
            int now = Find.TickManager.TicksGame;
            if (now < armedAtTick) return;
            if ((now + parent.thingIDNumber) % 10 != 0) return;

            Building building = parent as Building;
            if (building == null) return;
            IntVec3 cell = building.def != null && building.def.hasInteractionCell ? building.InteractionCell : building.Position;
            Pawn user = FindEligibleUser(cell, building);
            if (user == null)
            {
                currentUser = null;
                useTicks = 0;
                return;
            }
            if (currentUser != user)
            {
                currentUser = user;
                useTicks = 0;
                return;
            }
            useTicks += 10;
            if (useTicks >= 30)
            {
                triggering = true;
                Building_LatexMimicGoddessTrap.TriggerFromDisguise(parent, user);
            }
        }

        private static Pawn FindEligibleUser(IntVec3 cell, Building building)
        {
            Map map = building == null ? null : building.Map;
            if (map == null || !cell.InBounds(map)) return null;
            List<Thing> things = cell.GetThingList(map);
            for (int i = 0; i < things.Count; i++)
            {
                Pawn p = things[i] as Pawn;
                if (p == null || p.Dead || p.Downed || p.RaceProps == null || !p.RaceProps.Humanlike) continue;
                if ((p.DevelopmentalStage & DevelopmentalStage.Adult) == 0) continue;
                if (p.pather != null && p.pather.Moving) continue;
                if (p.CurJob == null) continue;
                // Only spring while this exact fake bench is the pawn's job target.
                // This avoids catching a colonist who merely pauses on the interaction cell.
                Thing targetA = p.CurJob.targetA.Thing;
                Thing targetB = p.CurJob.targetB.Thing;
                Thing targetC = p.CurJob.targetC.Thing;
                if (targetA != building && targetB != building && targetC != building) continue;
                return p;
            }
            return null;
        }
    }

    public class WorkGiver_MimicFakeWorkstation : WorkGiver_Scanner
    {
        public override PathEndMode PathEndMode { get { return PathEndMode.InteractionCell; } }

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            return pawn == null || pawn.Map == null || !MimicWorkstationRegistry.Any(pawn.Map);
        }

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            if (pawn == null) yield break;
            foreach (Thing thing in MimicWorkstationRegistry.Things(pawn.Map)) yield return thing;
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (pawn == null || t == null || t.Destroyed || !t.Spawned) return false;
            if (pawn.Faction != Faction.OfPlayer || t.Faction != pawn.Faction) return false;
            if (pawn.RaceProps == null || !pawn.RaceProps.Humanlike || (pawn.DevelopmentalStage & DevelopmentalStage.Adult) == 0) return false;
            ThingWithComps twc = t as ThingWithComps;
            CompMimicUsageTrap comp = twc == null ? null : twc.TryGetComp<CompMimicUsageTrap>();
            if (comp == null || !comp.ReadyForFakeWork) return false;
            if (!pawn.CanReserve(t, 1, -1, null, forced)) return false;
            return pawn.CanReach(t, PathEndMode.InteractionCell, Danger.Some);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            JobDef def = DefDatabase<JobDef>.GetNamedSilentFail("RDF_FakeWorkAtMimicWorkstation");
            return def == null ? null : JobMaker.MakeJob(def, t);
        }
    }

    public class JobDriver_FakeWorkAtMimicWorkstation : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);
            Toil work = Toils_General.Wait(180, TargetIndex.A);
            work.WithProgressBarToilDelay(TargetIndex.A);
            yield return work;
        }
    }

    public class CompProperties_MimicDisguise : CompProperties
    {
        public int delayTicks = 450;
        public CompProperties_MimicDisguise() { compClass = typeof(CompMimicDisguise); }
    }

    public class CompMimicDisguise : ThingComp
    {
        private int eligibleSince;
        private int nextCheckTick;
        private int notBeforeTick;
        public CompProperties_MimicDisguise Props { get { return (CompProperties_MimicDisguise)props; } }
        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref eligibleSince, "rdfMimicEligibleSince", 0);
            Scribe_Values.Look(ref nextCheckTick, "rdfMimicNextHideCheckTick", 0);
            Scribe_Values.Look(ref notBeforeTick, "rdfMimicHideNotBeforeTick", 0);
        }
        public void DelayRehide(int ticks)
        {
            int now = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            notBeforeTick = Math.Max(notBeforeTick, now + Math.Max(0, ticks));
            eligibleSince = 0;
        }

        public override void CompTick()
        {
            base.CompTick();
            Pawn pawn = parent as Pawn;
            if (pawn == null || pawn.Dead) return;
            int now = Find.TickManager.TicksGame;
            if (now < nextCheckTick) return;
            nextCheckTick = now + 120;
            if (now < notBeforeTick) return;

            // Per-Mimic scheduled check only. No map-wide Pawn/Thing scan occurs here.
            if (!pawn.Spawned || pawn.Map == null || pawn.Downed || IsOnHoldingPlatform(pawn))
            {
                eligibleSince = 0;
                return;
            }
            if (eligibleSince <= 0)
            {
                eligibleSince = now;
                return;
            }
            if (now - eligibleSince < Props.delayTicks) return;

            Map map = pawn.Map;
            IntVec3 pos = pawn.Position;
            Rot4 rot = pawn.Rotation;
            pawn.DeSpawn(DestroyMode.Vanish);
            pawn.Destroy(DestroyMode.Vanish);
            Building_LatexMimicGoddessTrap.SpawnDisguise(map, pos, rot, 0);
        }
        private static bool IsOnHoldingPlatform(Pawn pawn)
        {
            return MimicContainmentUtility.IsContained(pawn);
        }
    }


    public class CompProperties_MimicContainedUse : CompProperties
    {
        public CompProperties_MimicContainedUse() { compClass = typeof(CompMimicContainedUse); }
    }

    public class CompMimicContainedUse : ThingComp
    {
        private int nextAutoUseTick;
        private int nextContainmentCheckTick;
        private const int ContainmentCheckIntervalTicks = 120;
        private const int AutoUseMinIntervalTicks = 30000; // 12 Rim-hours
        private const int AutoUseMaxIntervalTicks = 60000; // 24 Rim-hours
        private const float AutoUseChancePerCheck = 0.35f;
        private const float AutoUseMaxJoy = 0.65f;
        private const float AutoUseMaxDistanceSquared = 625f; // 25 cells

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref nextAutoUseTick, "rdfMimicNextAutoUseTick", 0);
            Scribe_Values.Look(ref nextContainmentCheckTick, "rdfMimicNextContainmentCheckTick", 0);
        }

        public override void CompTick()
        {
            base.CompTick();
            Pawn mimic = parent as Pawn;
            if (mimic == null || mimic.Dead || mimic.MapHeld == null)
            {
                nextAutoUseTick = 0;
                nextContainmentCheckTick = 0;
                return;
            }

            int now = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;

            // Containment used to perform a holding-platform lookup (plus a 5x5 fallback
            // cell scan) every single pawn tick. Auto-use itself only happens every 12-24
            // Rim-hours, so validate containment at a short 120-tick cadence instead.
            // A due auto-use check always forces an immediate containment validation.
            if (now < nextContainmentCheckTick && (nextAutoUseTick <= 0 || now < nextAutoUseTick)) return;
            nextContainmentCheckTick = now + ContainmentCheckIntervalTicks;
            if (!MimicContainmentUtility.IsContained(mimic))
            {
                nextAutoUseTick = 0;
                return;
            }

            if (nextAutoUseTick <= 0)
            {
                nextAutoUseTick = now + Rand.RangeInclusive(AutoUseMinIntervalTicks, AutoUseMaxIntervalTicks);
                return;
            }
            if (now < nextAutoUseTick) return;
            nextAutoUseTick = now + Rand.RangeInclusive(AutoUseMinIntervalTicks, AutoUseMaxIntervalTicks);
            if (Rand.Value > AutoUseChancePerCheck) return;
            TryStartAutoUse(mimic, false);
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            // Pawn comp gizmos are not surfaced reliably for contained Anomaly entities in this
            // setup. The stable Pawn.GetGizmos Harmony hook below exposes the commands instead.
            foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        }

        public static Command_Action MakeUseCommand(Pawn mimic)
        {
            if (mimic == null || mimic.Dead || mimic.MapHeld == null) return null;
            if (mimic.def == null || mimic.def.defName != "RDF_LatexMimic") return null;
            if (!MimicContainmentUtility.IsContained(mimic)) return null;
            if (MimicDefCache.MimicIdol == null) return null;

            Command_Action command = new Command_Action();
            command.defaultLabel = "Use contained mimic";
            command.defaultDesc = "Choose an adult colonist for a controlled session with this contained Latex Mimic. The Mimic remains secured on its Anomaly holding spot/platform. On successful completion, RDF applies a dedicated Slime Inflated state while Cumpilation/RJW (when present) continue to drive the established body and womb inflation visuals. Only Mimic-origin fluid is tracked for extraction.";
            command.icon = ContentFinder<Texture2D>.Get("UI/Commands/RDF/UseContainedMimic", false);
            if (command.icon == null) command.icon = ContentFinder<Texture2D>.Get("UI/CodexEntries/RDF/LatexMimic", false);
            command.action = delegate { OpenPawnMenu(mimic); };
            return command;
        }

        private static void OpenPawnMenu(Pawn mimic)
        {
            if (mimic == null || mimic.MapHeld == null) return;
            Map map = mimic.MapHeld;
            IntVec3 targetCell = mimic.PositionHeld;
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            IEnumerable<Pawn> pawns = map.mapPawns.FreeColonistsSpawned;
            foreach (Pawn pawn in pawns)
            {
                if (!IsEligibleAdultHumanlike(pawn)) continue;
                if (!pawn.CanReach(targetCell, PathEndMode.Touch, Danger.Some)) continue;
                Pawn selected = pawn;
                options.Add(new FloatMenuOption("Use mimic: " + selected.LabelShort, delegate { TryStartContainedUse(mimic, selected, false); }));
            }
            if (options.Count == 0) options.Add(new FloatMenuOption("No eligible adult colonist can reach the mimic", null));
            Find.WindowStack.Add(new FloatMenu(options));
        }

        public static bool TryStartAutoUse(Pawn mimic, bool devForced)
        {
            if (mimic == null || mimic.Dead || mimic.MapHeld == null || !MimicContainmentUtility.IsContained(mimic)) return false;
            Map map = mimic.MapHeld;
            MapComponent_LatexMimicCaptures component = map.GetComponent<MapComponent_LatexMimicCaptures>();
            if (component != null && component.HasActiveContainedUse(mimic)) return false;

            List<Pawn> candidates = new List<Pawn>();
            foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
            {
                if (!IsAutoUseCandidate(pawn, mimic, devForced)) continue;
                candidates.Add(pawn);
            }
            if (candidates.Count == 0) return false;

            Pawn user = candidates[Rand.Range(0, candidates.Count)];
            bool started = TryStartContainedUse(mimic, user, true);
            if (started)
            {
                Messages.Message(user.LabelShort + " has chosen to use the contained Latex Mimic.", user, MessageTypeDefOf.NeutralEvent, false);
                Log.Message("[RDF Anomaly] Autonomous contained-Mimic use started for " + user.LabelShort + ".");
            }
            return started;
        }

        private static bool IsAutoUseCandidate(Pawn pawn, Pawn mimic, bool devForced)
        {
            if (!IsEligibleAdultHumanlike(pawn) || pawn.Map != mimic.MapHeld || pawn.InMentalState) return false;
            if (pawn.drafter != null && pawn.drafter.Drafted) return false;
            if (pawn.CurJob != null && pawn.CurJob.playerForced) return false;
            if (!pawn.CanReach(mimic.PositionHeld, PathEndMode.Touch, Danger.Some)) return false;
            if (pawn.Position.DistanceToSquared(mimic.PositionHeld) > AutoUseMaxDistanceSquared && !devForced) return false;

            if (!devForced)
            {
                Need_Joy joy = pawn.needs == null ? null : pawn.needs.TryGetNeed<Need_Joy>();
                if (joy != null && joy.CurLevelPercentage > AutoUseMaxJoy) return false;

                // Natural autonomous use is allowed to replace leisure/idle wandering, not productive work.
                if (pawn.CurJobDef != null)
                {
                    string jobName = pawn.CurJobDef.defName ?? string.Empty;
                    bool leisureOrIdle = jobName.IndexOf("Wander", StringComparison.OrdinalIgnoreCase) >= 0
                        || jobName.IndexOf("Wait", StringComparison.OrdinalIgnoreCase) >= 0
                        || jobName.IndexOf("Relax", StringComparison.OrdinalIgnoreCase) >= 0
                        || jobName.IndexOf("Joy", StringComparison.OrdinalIgnoreCase) >= 0
                        || jobName.IndexOf("Watch", StringComparison.OrdinalIgnoreCase) >= 0
                        || jobName.IndexOf("ViewArt", StringComparison.OrdinalIgnoreCase) >= 0
                        || jobName.IndexOf("Recreation", StringComparison.OrdinalIgnoreCase) >= 0
                        || jobName.IndexOf("Meditate", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!leisureOrIdle) return false;
                }
            }
            return true;
        }

        private static bool TryStartContainedUse(Pawn mimic, Pawn user, bool autonomous)
        {
            if (mimic == null || mimic.MapHeld == null || !MimicContainmentUtility.IsContained(mimic) || !IsEligibleAdultHumanlike(user)) return false;
            Map map = mimic.MapHeld;
            MapComponent_LatexMimicCaptures existing = map.GetComponent<MapComponent_LatexMimicCaptures>();
            if (existing != null && existing.HasActiveContainedUse(mimic)) return false;
            IntVec3 mimicCell = mimic.PositionHeld;
            IntVec3 cell;
            bool found = RCellFinder.TryFindRandomCellNearWith(mimicCell,
                delegate(IntVec3 c)
                {
                    if (!c.InBounds(map) || !c.Standable(map) || c.Fogged(map)) return false;
                    if (c.DistanceToSquared(mimicCell) < 2f) return false;
                    List<Thing> things = c.GetThingList(map);
                    for (int j = 0; j < things.Count; j++)
                    {
                        Thing thing = things[j];
                        if (thing is Building || thing is Pawn || thing is Blueprint || thing is Frame) return false;
                    }
                    return true;
                }, map, out cell, 5);
            if (!found)
            {
                if (!autonomous) Messages.Message("No free space near the holding platform for the Mimic interaction.", mimic, MessageTypeDefOf.RejectInput, false);
                return false;
            }

            ThingDef goddessDef = MimicDefCache.MimicIdol;
            JobDef beOnahole = MimicDefCache.BeOnahole;
            if (goddessDef == null || beOnahole == null)
            {
                if (!autonomous) Messages.Message("Mimic Idol / Onahole integration is unavailable.", mimic, MessageTypeDefOf.RejectInput, false);
                return false;
            }

            Thing goddess = ThingMaker.MakeThing(goddessDef);
            GenSpawn.Spawn(goddess, cell, map, mimic.Rotation, WipeMode.Vanish);
            MimicSessionOnaholeUtility.LockExternalUse(goddess);
            Building_Bed bed = goddess as Building_Bed;
            if (bed == null)
            {
                if (!goddess.Destroyed) goddess.Destroy(DestroyMode.Vanish);
                return false;
            }

            try
            {
                user.Position = bed.Position;
                RestUtility.TuckIntoBed(bed, user, user, false);
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Contained Mimic native Onahole binding failed: " + ex);
            }
            if (user.CurJobDef == null || user.CurJobDef.defName != beOnahole.defName)
            {
                if (!goddess.Destroyed) goddess.Destroy(DestroyMode.Vanish);
                if (!autonomous) Messages.Message("The Mimic interaction could not start.", mimic, MessageTypeDefOf.RejectInput, false);
                return false;
            }

            Building_LatexMimicGoddessTrap.EnableNativeGoddessMachinesForSession(goddess);
            MapComponent_LatexMimicCaptures component = map.GetComponent<MapComponent_LatexMimicCaptures>();
            if (component != null)
            {
                // The real Cumpilation aftermath and voluntary-use mood memory are success-gated.
                component.RegisterContainedUse(user, goddess, mimic, cell, mimic.Rotation);
            }
            return true;
        }

        private static bool IsEligibleAdultHumanlike(Pawn p)
        {
            return p != null && !p.Dead && !p.Downed && p.RaceProps != null && p.RaceProps.Humanlike
                && (p.DevelopmentalStage & DevelopmentalStage.Adult) != 0;
        }

        private static bool IsOnHoldingPlatform(Pawn pawn)
        {
            return MimicContainmentUtility.IsContained(pawn);
        }
    }

    internal static class MimicCumflationUtility
    {
        private const string MimicFluidDefName = "RDF_MimicSlimeFluid";
        private const string MimicFluidLabel = "Mimic Slime";

        public static bool TryMaxInflate(Pawn pawn, Pawn sourceMimic, MapComponent_LatexMimicCaptures component)
        {
            if (pawn == null || pawn.health == null) return false;
            HediffDef cumflationDef = MimicDefCache.Cumflation;
            if (cumflationDef == null) return false;
            try
            {
                Type utilityType = FindLoadedType("Cumpilation.Cumflation.CumflationUtility");
                if (utilityType == null) return false;
                MethodInfo method = utilityType.GetMethod("GetOrCreateCumflationHediff", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(Pawn) }, null);
                if (method == null) return false;

                Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(cumflationDef);
                float before = existing == null ? 0f : Math.Max(0f, existing.Severity);
                Hediff hediff = method.Invoke(null, new object[] { pawn }) as Hediff;
                if (hediff == null) return false;

                float maximum = cumflationDef.maxSeverity > 0f ? cumflationDef.maxSeverity : 3f;
                hediff.Severity = maximum;
                float after = Math.Max(0f, hediff.Severity);
                float mimicAdded = Math.Max(0f, after - before);
                if (component != null) component.RegisterMimicInflation(pawn, before, after);

                // v0.2b3: use the real RJW SexFluidDef + Cumpilation source-storage path.
                // Only the severity actually added by this Mimic becomes Mimic Slime volume.
                float mimicVolume = 0f;
                bool sourceStored = false;
                bool menstruationInjected = false;
                object mimicFluid = FindDefByName("rjw.SexFluidDef", MimicFluidDefName);
                if (mimicAdded > 0.0001f && mimicFluid != null)
                {
                    mimicVolume = CalculateFluidVolume(utilityType, pawn, mimicFluid, mimicAdded);
                    if (mimicVolume > 0f)
                    {
                        sourceStored = TryStoreCumpilationSource(hediff, sourceMimic, mimicFluid, mimicVolume);
                        menstruationInjected = TryInjectMenstruationFluid(pawn, sourceMimic, mimicVolume);
                    }
                }

                // Only exact Mimic-fluid identity is allowed to create RDF_SlimeInflated.
                // Ordinary Cum/Obelisk fluid can share the Cumpilation backend without
                // ever creating or increasing this RDF-specific Hediff.
                MimicSlimeInflationState.SyncFromExactMimicFluid(pawn, mimicAdded);

                // RDF owns the visible/semantic state for Mimic inflation. Cumpilation stays
                // underneath only as the proven body-inflation/source-storage backend, so the
                // generic "overinflated with cum" thought is intentionally not granted here.

                Log.Message("[RDF Anomaly] Mimic Cumpilation applied to " + pawn.LabelShort + ": before=" + before.ToString("0.000") + ", after=" + after.ToString("0.000") + ", mimicAdded=" + mimicAdded.ToString("0.000") + ".");
                if (mimicAdded > 0.0001f)
                {
                    Log.Message("[RDF Anomaly] Mimic fluid bridge for " + pawn.LabelShort + ": volume=" + mimicVolume.ToString("0.0") + " ml, CumpilationSourceStored=" + sourceStored + ", RJWMenstruationInjected=" + menstruationInjected + ".");
                }
                if (pawn.MapHeld != null)
                {
                    Messages.Message("Mimic inflation applied: " + after.ToString("0.00") + " / " + maximum.ToString("0.00") + ".", pawn, MessageTypeDefOf.NeutralEvent, false);
                }
                return true;
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Cumpilation Mimic inflation/fluid bridge failed: " + ex);
                return false;
            }
        }

        private static object FindDefByName(string defTypeName, string defName)
        {
            try
            {
                Type defType = FindLoadedType(defTypeName);
                if (defType == null) return null;
                Type databaseType = typeof(DefDatabase<>).MakeGenericType(defType);
                MethodInfo getNamed = databaseType.GetMethod("GetNamedSilentFail", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(string) }, null);
                if (getNamed == null) return null;
                return getNamed.Invoke(null, new object[] { defName });
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Could not resolve optional Def " + defName + " (" + defTypeName + "): " + ex.Message);
                return null;
            }
        }

        private static float CalculateFluidVolume(Type cumflationUtilityType, Pawn pawn, object fluidDef, float severityAdded)
        {
            if (cumflationUtilityType == null || pawn == null || fluidDef == null || severityAdded <= 0f) return 0f;
            Type fluidType = fluidDef.GetType();
            MethodInfo amountMethod = cumflationUtilityType.GetMethod("FluidAmountRequiredToCumflatePawn", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(Pawn), fluidType }, null);
            if (amountMethod == null)
            {
                // The runtime object may be a subclass; use the declared RJW SexFluidDef type.
                Type declaredFluidType = FindLoadedType("rjw.SexFluidDef");
                if (declaredFluidType != null)
                    amountMethod = cumflationUtilityType.GetMethod("FluidAmountRequiredToCumflatePawn", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(Pawn), declaredFluidType }, null);
            }
            if (amountMethod == null) return 0f;
            object raw = amountMethod.Invoke(null, new object[] { pawn, fluidDef });
            float perSeverity = raw == null ? 0f : Convert.ToSingle(raw);
            return Math.Max(0f, perSeverity * severityAdded);
        }

        private static bool TryStoreCumpilationSource(Hediff hediff, Pawn sourceMimic, object fluidDef, float amount)
        {
            if (hediff == null || fluidDef == null || amount <= 0f) return false;
            try
            {
                Type fluidUtilityType = FindLoadedType("Cumpilation.Common.FluidUtility");
                Type sexFluidType = FindLoadedType("rjw.SexFluidDef");
                if (fluidUtilityType == null || sexFluidType == null) return false;
                MethodInfo store = fluidUtilityType.GetMethod("StoreFluidSource", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(Hediff), typeof(Pawn), sexFluidType, typeof(float) }, null);
                if (store == null) return false;
                store.Invoke(null, new object[] { hediff, sourceMimic, fluidDef, amount });
                return true;
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Cumpilation Mimic fluid-source storage failed: " + ex.Message);
                return false;
            }
        }

        private static bool TryInjectMenstruationFluid(Pawn pawn, Pawn sourceMimic, float amount)
        {
            if (pawn == null || amount <= 0f) return false;
            try
            {
                Type utilityType = FindLoadedType("RJW_Menstruation.MenstruationUtility");
                if (utilityType == null) return false;
                MethodInfo getFirst = utilityType.GetMethod("GetFirstMenstruationComp", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(Pawn) }, null);
                if (getFirst == null) return false;
                object comp = getFirst.Invoke(null, new object[] { pawn });
                if (comp == null) return false;

                Type compType = comp.GetType();
                MethodInfo cumIn = compType.GetMethod("CumIn", BindingFlags.Public | BindingFlags.Instance, null, new Type[] { typeof(Pawn), typeof(float), typeof(string), typeof(float), typeof(ThingDef) }, null);
                if (cumIn == null) return false;

                // RJW Menstruation's native non-cum storage is what drives both the Cum list and
                // the womb fill overlay.  A high decay resistance keeps the anomalous fluid
                // distinguishable without changing the mod's normal leakage rules yet.
                cumIn.Invoke(comp, new object[] { sourceMimic, amount, MimicFluidLabel, 0.90f, null });

                MethodInfo getNotCum = compType.GetMethod("GetNotCum", BindingFlags.Public | BindingFlags.Instance, null, new Type[] { typeof(string) }, null);
                object storedFluid = getNotCum == null ? null : getNotCum.Invoke(comp, new object[] { MimicFluidLabel });
                if (storedFluid != null)
                {
                    PropertyInfo color = storedFluid.GetType().GetProperty("Color", BindingFlags.Public | BindingFlags.Instance);
                    if (color != null && color.CanWrite)
                    {
                        // Approved Mimic-fluid direction: vivid metallic hot magenta/purple.
                        color.SetValue(storedFluid, new Color(0.82f, 0.08f, 0.95f, 1f), null);
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] RJW Menstruation Mimic-fluid bridge failed: " + ex.Message);
                return false;
            }
        }

        private static Type FindLoadedType(string fullName)
        {
            return MimicOptionalTypeCache.Get(fullName);
        }
    }

    public class ThoughtWorker_LivingLatexApparel : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            if (p == null || p.apparel == null) return ThoughtState.Inactive;
            ThingDef living = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_LivingLatex");
            if (living == null) return ThoughtState.Inactive;
            List<Apparel> worn = p.apparel.WornApparel;
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel apparel = worn[i];
                if (apparel != null && apparel.Stuff == living) return ThoughtState.ActiveAtStage(0);
            }
            return ThoughtState.Inactive;
        }
    }

    public class ThoughtWorker_LivingLatexFurniture : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            if (p == null || !p.Spawned || p.Map == null) return ThoughtState.Inactive;
            ThingDef living = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_LivingLatex");
            if (living == null) return ThoughtState.Inactive;

            Building_Bed bed = p.CurrentBed();
            if (bed != null && bed.Stuff == living) return ThoughtState.ActiveAtStage(0);

            if (p.pather != null && p.pather.Moving) return ThoughtState.Inactive;
            List<Thing> things = p.Position.GetThingList(p.Map);
            for (int i = 0; i < things.Count; i++)
            {
                Building building = things[i] as Building;
                if (building != null && building.Stuff == living && building.def != null && building.def.building != null && building.def.building.isSittable)
                    return ThoughtState.ActiveAtStage(0);
            }
            return ThoughtState.Inactive;
        }
    }


    internal static class MimicDisguisePlacementUtility
    {
        public static bool FindPlacement(Map map, MimicDisguiseChoice choice, IntVec3 fallbackNear, out IntVec3 result, out Rot4 rotation)
        {
            result = fallbackNear;
            rotation = choice == null ? Rot4.South : choice.rotation;
            if (map == null || choice == null || choice.def == null) return false;
            if (!choice.spec.workstation)
            {
                MimicChairPlacementUtility.FindPlacement(map, fallbackNear, fallbackNear, rotation, choice.roomRoleDefName, out result, out rotation);
                return MimicRoomUtility.SameRole(map, result, choice.roomRoleDefName);
            }

            IntVec3 near = choice.placementNear.IsValid ? choice.placementNear : fallbackNear;
            Rot4 preferred = rotation;
            IntVec3 found;
            bool ok = RCellFinder.TryFindRandomCellNearWith(near,
                delegate(IntVec3 c) { return CanPlaceAt(map, choice, c, preferred); },
                map, out found, 10);
            if (!ok) return false;
            result = found;
            rotation = preferred;
            return true;
        }

        private static bool CanPlaceAt(Map map, MimicDisguiseChoice choice, IntVec3 cell, Rot4 rot)
        {
            ThingDef def = choice == null ? null : choice.def;
            if (map == null || def == null || !cell.InBounds(map) || cell.Fogged(map)) return false;
            CellRect rect = GenAdj.OccupiedRect(cell, rot, def.Size);
            foreach (IntVec3 c in rect)
            {
                if (!c.InBounds(map) || c.Fogged(map) || !c.Standable(map)) return false;
                if (!MimicRoomUtility.SameRole(map, c, choice.roomRoleDefName)) return false;
                List<Thing> things = c.GetThingList(map);
                for (int i = 0; i < things.Count; i++)
                {
                    Thing thing = things[i];
                    if (thing is Building || thing is Pawn || thing is Blueprint || thing is Frame) return false;
                }
            }
            return true;
        }
    }

    internal static class MimicChairPlacementUtility
    {
        private class ChairSpot
        {
            public IntVec3 cell;
            public Rot4 rotation;
            public ChairSpot(IntVec3 cell, Rot4 rotation) { this.cell = cell; this.rotation = rotation; }
        }

        public static void FindPlacement(Map map, IntVec3 near, IntVec3 avoid, Rot4 fallbackRotation, out IntVec3 result, out Rot4 rotation)
        {
            FindPlacement(map, near, avoid, fallbackRotation, null, out result, out rotation);
        }

        public static void FindPlacement(Map map, IntVec3 near, IntVec3 avoid, Rot4 fallbackRotation, string requiredRoomRoleDefName, out IntVec3 result, out Rot4 rotation)
        {
            result = near;
            rotation = fallbackRotation;
            if (map == null) return;

            List<ChairSpot> dining = new List<ChairSpot>();
            List<ChairSpot> work = new List<ChairSpot>();
            List<Building> buildings = map.listerBuildings.allBuildingsColonist;
            if (buildings != null)
            {
                for (int i = 0; i < buildings.Count; i++)
                {
                    Building building = buildings[i];
                    if (building == null || building.Destroyed || !building.Spawned || building.def == null) continue;

                    // Dining tables are the preferred disguise location because a colonist
                    // will naturally sit on a chair placed cardinally adjacent to an Eat surface.
                    if (building.def.surfaceType == SurfaceType.Eat)
                    {
                        AddDiningSpots(map, building, avoid, dining);
                        continue;
                    }

                    // Workstations are a secondary useful location: a sittable chair on the
                    // interaction cell is naturally occupied while a pawn performs work.
                    if (building.def.hasInteractionCell)
                    {
                        IntVec3 cell = building.InteractionCell;
                        if (IsFreeChairCell(map, cell, avoid) && MimicRoomUtility.SameRole(map, cell, requiredRoomRoleDefName))
                        {
                            work.Add(new ChairSpot(cell, building.Rotation));
                        }
                    }
                }
            }

            if (!string.IsNullOrEmpty(requiredRoomRoleDefName))
            {
                dining.RemoveAll(delegate(ChairSpot spot) { return !MimicRoomUtility.SameRole(map, spot.cell, requiredRoomRoleDefName); });
                work.RemoveAll(delegate(ChairSpot spot) { return !MimicRoomUtility.SameRole(map, spot.cell, requiredRoomRoleDefName); });
            }

            ChairSpot chosen = PickSpot(dining, near);
            if (chosen == null) chosen = PickSpot(work, near);
            if (chosen != null)
            {
                result = chosen.cell;
                rotation = chosen.rotation;
                return;
            }

            // If the colony has no useful free dining/work seat, at least avoid recreating
            // directly on the previous capture cell when another nearby legal cell exists.
            IntVec3 fallback;
            bool found = RCellFinder.TryFindRandomCellNearWith(near,
                delegate(IntVec3 c) { return IsFreeChairCell(map, c, avoid) && MimicRoomUtility.SameRole(map, c, requiredRoomRoleDefName); },
                map, out fallback, 12);
            if (found) result = fallback;
        }

        private static ChairSpot PickSpot(List<ChairSpot> spots, IntVec3 near)
        {
            if (spots == null || spots.Count == 0) return null;

            // Prefer one of the eight nearest valid seats, but randomize within that group
            // so the Mimic does not always return to the exact same table/chair location.
            for (int i = 0; i < spots.Count - 1; i++)
            {
                int best = i;
                float bestDist = spots[i].cell.DistanceToSquared(near);
                for (int j = i + 1; j < spots.Count; j++)
                {
                    float dist = spots[j].cell.DistanceToSquared(near);
                    if (dist < bestDist)
                    {
                        best = j;
                        bestDist = dist;
                    }
                }
                if (best != i)
                {
                    ChairSpot temp = spots[i];
                    spots[i] = spots[best];
                    spots[best] = temp;
                }
            }
            int count = Math.Min(8, spots.Count);
            return spots[Rand.Range(0, count)];
        }

        private static void AddDiningSpots(Map map, Building table, IntVec3 avoid, List<ChairSpot> spots)
        {
            CellRect rect = table.OccupiedRect();
            int x;
            int z;
            for (x = rect.minX; x <= rect.maxX; x++)
            {
                AddSpotIfFree(map, new IntVec3(x, 0, rect.minZ - 1), avoid, Rot4.North, spots);
                AddSpotIfFree(map, new IntVec3(x, 0, rect.maxZ + 1), avoid, Rot4.South, spots);
            }
            for (z = rect.minZ; z <= rect.maxZ; z++)
            {
                AddSpotIfFree(map, new IntVec3(rect.minX - 1, 0, z), avoid, Rot4.East, spots);
                AddSpotIfFree(map, new IntVec3(rect.maxX + 1, 0, z), avoid, Rot4.West, spots);
            }
        }

        private static void AddSpotIfFree(Map map, IntVec3 cell, IntVec3 avoid, Rot4 rotation, List<ChairSpot> spots)
        {
            if (IsFreeChairCell(map, cell, avoid)) spots.Add(new ChairSpot(cell, rotation));
        }

        private static bool IsFreeChairCell(Map map, IntVec3 cell, IntVec3 avoid)
        {
            if (map == null || !cell.InBounds(map) || !cell.Standable(map) || cell.Fogged(map)) return false;
            if (avoid.IsValid && cell == avoid) return false;
            List<Thing> things = cell.GetThingList(map);
            for (int i = 0; i < things.Count; i++)
            {
                Thing thing = things[i];
                if (thing == null) continue;
                if (thing is Pawn || thing is Building || thing is Blueprint || thing is Frame) return false;
            }
            return true;
        }
    }


    public class CompProperties_MimicInvestigation : CompProperties
    {
        public CompProperties_MimicInvestigation() { compClass = typeof(CompMimicInvestigation); }
    }

    // v0.2c1b: a ThingComp supplies the float-menu option for every disguise, including
    // Building_WorkTable / Building_ResearchBench variants. This avoids depending on one
    // furniture subclass and keeps the detection mechanic identical across all disguises.
    public class CompMimicInvestigation : ThingComp
    {
        public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
        {
            if (selPawn == null || parent == null || !parent.Spawned) yield break;
            if (selPawn.Dead || selPawn.Downed || selPawn.Faction != Faction.OfPlayer) yield break;
            if (selPawn.RaceProps == null || !selPawn.RaceProps.Humanlike || (selPawn.DevelopmentalStage & DevelopmentalStage.Adult) == 0) yield break;

            string furnitureLabel = parent.def == null || string.IsNullOrEmpty(parent.def.label) ? "furniture" : parent.def.label;
            string inspectLabel = "Investigate suspicious " + furnitureLabel;
            if (!selPawn.CanReach(parent, PathEndMode.Touch, Danger.Some))
            {
                yield return new FloatMenuOption(inspectLabel + " (no path)", null);
                yield break;
            }

            FloatMenuOption investigate = new FloatMenuOption(inspectLabel, delegate
            {
                JobDef investigateDef = DefDatabase<JobDef>.GetNamedSilentFail("RDF_InvestigateLatexMimicChair");
                if (investigateDef == null)
                {
                    Log.Warning("[RDF Anomaly] Investigate Mimic JobDef missing.");
                    return;
                }
                Job job = JobMaker.MakeJob(investigateDef, parent);
                job.playerForced = true;
                bool accepted = selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                Log.Message("[RDF Anomaly] Investigate requested: pawn=" + selPawn.LabelShort + ", disguise=" + furnitureLabel + ", accepted=" + accepted + ".");
            }, MenuOptionPriority.High);
            yield return FloatMenuUtility.DecoratePrioritizedTask(investigate, selPawn, parent);
        }
    }

    // Onahole-linked disguise trap. This class deliberately does not reference
    // RJW_Onahole types at compile time. When the conditional Onahole defs are
    // loaded it resolves the real Goddess Statue and real BeOnahole JobDef by
    // their authoritative DefNames and hands control to Onahole itself.
    public class Building_LatexMimicGoddessTrap : Building
    {
        private Pawn currentUser;
        private int useTicks;
        private bool triggering;
        private int armedAtTick;

        public void ArmAfterTicks(int ticks)
        {
            armedAtTick = Find.TickManager.TicksGame + Math.Max(0, ticks);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref armedAtTick, "rdfMimicChairArmedAtTick", 0);
        }

        public void RevealForCapture()
        {
            if (!triggering) RevealMimic();
        }

        protected override void Tick()
        {
            base.Tick();
            if (triggering || !Spawned || Map == null) return;
            if (armedAtTick > 0 && Find.TickManager.TicksGame < armedAtTick) return;
            if ((Find.TickManager.TicksGame + thingIDNumber) % 10 != 0) return;

            // The disguise is furniture, not a vanilla trap. Detect a pawn actually
            // stopping on/using the chair cell so claiming or reinstalling it does
            // not disarm the Mimic through friendly-trap logic.
            Pawn user = FindEligibleUser();
            if (user == null)
            {
                currentUser = null;
                useTicks = 0;
                return;
            }

            if (currentUser != user)
            {
                currentUser = user;
                useTicks = 0;
                return;
            }

            useTicks += 10;
            if (useTicks >= 30)
            {
                triggering = true;
                TriggerMimic(user);
            }
        }

        private Pawn FindEligibleUser()
        {
            List<Thing> things = Position.GetThingList(Map);
            for (int i = 0; i < things.Count; i++)
            {
                Pawn p = things[i] as Pawn;
                if (!IsEligibleAdultHumanlike(p)) continue;
                if (p.pather != null && p.pather.Moving) continue;
                if (p.CurJob == null) continue;
                return p;
            }
            return null;
        }

        private static bool IsEligibleAdultHumanlike(Pawn p)
        {
            return p != null && !p.Dead && !p.Downed && p.RaceProps != null
                && p.RaceProps.Humanlike
                && (p.DevelopmentalStage & DevelopmentalStage.Adult) != 0;
        }

        private void TriggerMimic(Pawn p)
        {
            if (!IsEligibleAdultHumanlike(p) || Map == null)
            {
                triggering = false;
                return;
            }
            TriggerFromDisguise(this, p);
        }

        internal static void TriggerFromDisguise(Thing disguise, Pawn p)
        {
            if (disguise == null || disguise.Destroyed || disguise.Map == null || !IsEligibleAdultHumanlike(p)) return;

            ThingDef goddessDef = MimicDefCache.MimicIdol;
            JobDef beOnahole = MimicDefCache.BeOnahole;
            ThingDef markerDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_LatexMimicRescueMarker");
            if (goddessDef == null || beOnahole == null || markerDef == null)
            {
                RevealMimicThing(disguise);
                return;
            }

            Map map = disguise.Map;
            IntVec3 origin = disguise.Position;
            Rot4 rot = disguise.Rotation;

            disguise.Destroy(DestroyMode.Vanish);

            Thing goddess = ThingMaker.MakeThing(goddessDef);
            GenSpawn.Spawn(goddess, origin, map, rot, WipeMode.Vanish);
            MimicSessionOnaholeUtility.LockExternalUse(goddess);

            Building_Bed bed = goddess as Building_Bed;
            if (bed == null)
            {
                Log.Warning("[RDF Anomaly] RDF Mimic Idol is not a Building_Bed; restoring Mimic disguise.");
                if (!goddess.Destroyed) goddess.Destroy(DestroyMode.Vanish);
                SpawnDisguise(map, origin, rot, 600);
                return;
            }

            // Use the exact native path used by Onahole's own AutoCapture:
            // TuckIntoBed -> Onahole Harmony postfix -> Notify_PawnBind -> BeOnahole.
            // Directly starting BeOnahole is invalid because the driver requires
            // Building_OnaholeBed.BoundPawn == pawn from its first end-condition check.
            try
            {
                p.Position = bed.Position;
                RestUtility.TuckIntoBed(bed, p, p, false);
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Native Mimic Idol/Onahole binding failed: " + ex);
            }

            if (p.CurJobDef == null || p.CurJobDef.defName != beOnahole.defName)
            {
                Log.Warning("[RDF Anomaly] Mimic Idol did not enter BeOnahole after native TuckIntoBed; restoring disguise.");
                if (!goddess.Destroyed) goddess.Destroy(DestroyMode.Vanish);
                SpawnDisguise(map, origin, rot, 600);
                return;
            }

            // Goddess machine modules are disabled by default in Onahole. The Mimic
            // encounter intentionally enables the native anal/vaginal/penile machine
            // comps so the bound pawn receives Onahole's own self-running stimulation
            // without requiring a second pawn to use the statue.
            EnableNativeGoddessMachinesForSession(goddess);

            Building_LatexMimicRescueMarker marker = ThingMaker.MakeThing(markerDef) as Building_LatexMimicRescueMarker;
            if (marker != null)
            {
                GenSpawn.Spawn(marker, origin, map, rot);
                marker.Bind(p, goddess);
            }

            MapComponent_LatexMimicCaptures component = map.GetComponent<MapComponent_LatexMimicCaptures>();
            if (component != null)
            {
                // Wild Mimic sessions use the same success-gated aftermath as deliberate
                // contained sessions. Rescue before completion therefore avoids the inflation.
                component.Register(p, goddess, marker, origin, rot);
            }
        }

        internal static void EnableNativeGoddessMachinesForSession(Thing goddess)
        {
            ThingWithComps thingWithComps = goddess as ThingWithComps;
            if (thingWithComps == null || thingWithComps.AllComps == null) return;
            string[] wanted = new string[]
            {
                "RJW_Onahole.Comps.CompSexMachine_Vaginal",
                "RJW_Onahole.Comps.CompSexMachine_Anal",
                "RJW_Onahole.Comps.CompSexMachine_Penile"
            };
            for (int i = 0; i < thingWithComps.AllComps.Count; i++)
            {
                ThingComp comp = thingWithComps.AllComps[i];
                if (comp == null) continue;
                string fullName = comp.GetType().FullName;
                bool match = false;
                for (int j = 0; j < wanted.Length; j++)
                {
                    if (fullName == wanted[j]) { match = true; break; }
                }
                if (!match) continue;
                try
                {
                    PropertyInfo prop = comp.GetType().GetProperty("IsEnabled", BindingFlags.Instance | BindingFlags.Public);
                    if (prop != null && prop.CanWrite) prop.SetValue(comp, true, null);
                }
                catch (Exception ex)
                {
                    Log.Warning("[RDF Anomaly] Could not enable native Goddess machine comp " + fullName + ": " + ex.Message);
                }
            }
        }

        private static object cachedMimicIdolArmAnimationDef;

        private static object ResolveMimicIdolArmAnimationDef(Type animationDefType)
        {
            if (cachedMimicIdolArmAnimationDef != null) return cachedMimicIdolArmAnimationDef;
            if (animationDefType == null) return null;
            try
            {
                Type databaseType = typeof(DefDatabase<>).MakeGenericType(animationDefType);

                // RimWorld/Verse changed GetNamedSilentFail overloads between builds.
                // Avoid relying on a particular signature: read the already-loaded
                // DefDatabase list once and cache the exact RDF animation Def.
                PropertyInfo allDefsProp = databaseType.GetProperty("AllDefsListForReading", BindingFlags.Static | BindingFlags.Public);
                IEnumerable defs = allDefsProp == null ? null : allDefsProp.GetValue(null, null) as IEnumerable;
                if (defs == null) return null;
                foreach (object entry in defs)
                {
                    Def def = entry as Def;
                    if (def != null && def.defName == "RDF_MimicIdolArm")
                    {
                        cachedMimicIdolArmAnimationDef = entry;
                        return entry;
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Could not resolve RDF Mimic Idol arm animation Def: " + ex.Message);
            }
            return null;
        }

        internal static void ApplyMimicIdolAnimationOverride(Thing goddess)
        {
            ThingWithComps thingWithComps = goddess as ThingWithComps;
            if (thingWithComps == null || thingWithComps.AllComps == null) return;
            try
            {
                Type animationDefType = MimicOptionalTypeCache.Get("RJW_Onahole.Data.InstancedAnimationDef");
                object rdfArmDef = ResolveMimicIdolArmAnimationDef(animationDefType);
                if (rdfArmDef == null)
                {
                    Log.Warning("[RDF Anomaly] RDF_MimicIdolArm animation Def was not found; native Goddess arm would otherwise be used.");
                    return;
                }

                int changed = 0;
                for (int i = 0; i < thingWithComps.AllComps.Count; i++)
                {
                    ThingComp comp = thingWithComps.AllComps[i];
                    if (comp == null || comp.GetType().FullName != "RJW_Onahole.Comps.CompExtraSexAnimation") continue;
                    Type current = comp.GetType();
                    FieldInfo animationDefField = null;
                    while (current != null && animationDefField == null)
                    {
                        animationDefField = current.GetField("animationDef", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                        current = current.BaseType;
                    }
                    if (animationDefField != null)
                    {
                        animationDefField.SetValue(comp, rdfArmDef);
                        changed++;
                    }
                }
                if (changed == 0)
                    Log.Warning("[RDF Anomaly] No CompExtraSexAnimation instance accepted the RDF Mimic Idol arm override.");
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Could not apply RDF Mimic Idol arm animation override: " + ex.Message);
            }
        }

        internal static Thing SpawnDisguise(Map map, IntVec3 pos, Rot4 rot, int armDelayTicks)
        {
            if (map == null) return null;
            MimicDisguiseChoice choice = MimicDisguiseCatalog.Choose(map, pos, rot);
            if (choice == null || choice.def == null) return null;

            IntVec3 chosenPos;
            Rot4 chosenRot;
            if (!MimicDisguisePlacementUtility.FindPlacement(map, choice, pos, out chosenPos, out chosenRot))
            {
                // Keep the room identity even when a large workbench cannot fit. A one-cell
                // vanilla stool is plausible in kitchens/workshops/labs and cannot leak a
                // Workshop disguise into an adjacent Kitchen through the fallback path.
                ThingDef stoolDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_LatexMimicDisguiseStool");
                if (stoolDef == null) return null;
                MimicChairPlacementUtility.FindPlacement(map, pos, pos, rot, choice.roomRoleDefName, out chosenPos, out chosenRot);
                if (!MimicRoomUtility.SameRole(map, chosenPos, choice.roomRoleDefName)) return null;
                choice.def = stoolDef;
                choice.stuff = DefDatabase<ThingDef>.GetNamedSilentFail("WoodLog");
            }

            Thing thing = null;
            try
            {
                thing = ThingMaker.MakeThing(choice.def, choice.stuff);
            }
            catch
            {
                thing = ThingMaker.MakeThing(choice.def);
            }
            if (thing == null) return null;
            GenSpawn.Spawn(thing, chosenPos, map, chosenRot);
            thing.SetFaction(Faction.OfPlayer);

            Building_LatexMimicGoddessTrap seatTrap = thing as Building_LatexMimicGoddessTrap;
            if (seatTrap != null && armDelayTicks > 0) seatTrap.ArmAfterTicks(armDelayTicks);
            ThingWithComps twc = thing as ThingWithComps;
            CompMimicUsageTrap workTrap = twc == null ? null : twc.TryGetComp<CompMimicUsageTrap>();
            if (workTrap != null) workTrap.ArmAfterTicks(armDelayTicks);
            return thing;
        }

        private void RevealMimic()
        {
            RevealMimicThing(this);
        }

        internal static void RevealMimicThing(Thing disguise)
        {
            if (disguise == null || !disguise.Spawned || disguise.Map == null) return;
            Map map = disguise.Map;
            IntVec3 pos = disguise.Position;
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail("RDF_LatexMimic");
            if (kind == null) return;
            FactionDef entitiesDef = DefDatabase<FactionDef>.GetNamedSilentFail("Entities");
            Faction faction = entitiesDef == null ? null : Find.FactionManager.FirstFactionOfDef(entitiesDef);
            disguise.Destroy(DestroyMode.Vanish);
            Pawn pawn = PawnGenerator.GeneratePawn(kind, faction);
            GenSpawn.Spawn(pawn, pos, map);
            CompMimicDisguise disguiseComp = pawn.TryGetComp<CompMimicDisguise>();
            if (disguiseComp != null) disguiseComp.DelayRehide(2500);
        }
    }

    public class JobDriver_InvestigateMimicChair : JobDriver
    {
        private Thing Disguise { get { return job.targetA.Thing; } }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            Toil inspect = Toils_General.Wait(180, TargetIndex.A);
            inspect.WithProgressBarToilDelay(TargetIndex.A);
            yield return inspect;
            Toil reveal = ToilMaker.MakeToil("RDF_InvestigateMimicReveal");
            reveal.initAction = delegate
            {
                Thing disguise = Disguise;
                if (disguise != null && disguise.Spawned)
                {
                    Log.Message("[RDF Anomaly] Investigate completed; revealing disguise " + disguise.LabelShort + ".");
                    Building_LatexMimicGoddessTrap.RevealMimicThing(disguise);
                }
            };
            reveal.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return reveal;
        }
    }

    public class Building_LatexMimicRescueMarker : Building
    {
        private Pawn victim;
        private Thing goddess;

        public void Bind(Pawn newVictim, Thing newGoddess)
        {
            victim = newVictim;
            goddess = newGoddess;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref victim, "rdfMimicVictim");
            Scribe_References.Look(ref goddess, "rdfMimicGoddess");
        }

        public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn selPawn)
        {
            foreach (FloatMenuOption option in base.GetFloatMenuOptions(selPawn)) yield return option;
            if (victim == null || victim.Dead || goddess == null || goddess.Destroyed
                || selPawn == null || selPawn.Dead || selPawn.Downed || selPawn.Faction != Faction.OfPlayer)
            {
                yield break;
            }
            if (selPawn.RaceProps == null || !selPawn.RaceProps.Humanlike
                || (selPawn.DevelopmentalStage & DevelopmentalStage.Adult) == 0)
            {
                yield break;
            }
            if (!selPawn.CanReach(this, PathEndMode.Touch, Danger.Some))
            {
                yield return new FloatMenuOption("Rescue from latex mimic (no path)", null);
                yield break;
            }

            yield return new FloatMenuOption("Rescue " + victim.LabelShort + " from latex mimic", delegate
            {
                JobDef def = DefDatabase<JobDef>.GetNamedSilentFail("RDF_RescueFromLatexMimicGoddess");
                if (def == null) return;
                Job job = JobMaker.MakeJob(def, this, victim);
                selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            });
        }

        public Pawn Victim { get { return victim; } }
        public Thing Goddess { get { return goddess; } }
    }

    public class JobDriver_RescueFromMimicGoddess : JobDriver
    {
        private Building_LatexMimicRescueMarker Marker { get { return job.targetA.Thing as Building_LatexMimicRescueMarker; } }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            Toil wait = Toils_General.Wait(240, TargetIndex.A);
            wait.WithProgressBarToilDelay(TargetIndex.A);
            yield return wait;
            Toil release = ToilMaker.MakeToil("RDF_RescueFromMimicGoddessRelease");
            release.initAction = delegate
            {
                Building_LatexMimicRescueMarker marker = Marker;
                if (marker == null || marker.Map == null) return;
                MapComponent_LatexMimicCaptures component = marker.Map.GetComponent<MapComponent_LatexMimicCaptures>();
                if (component != null) component.ReleaseFor(marker.Victim, true);
            };
            release.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return release;
        }
    }

    public class LatexMimicCaptureRecord : IExposable
    {
        public Pawn victim;
        public Thing goddess;
        public Building_LatexMimicRescueMarker marker;
        public IntVec3 origin;
        public Rot4 rotation;
        public int startTick;
        public int releaseAtTick;
        public float protectedCertainty = -1f;
        public Pawn sourceMimic;
        public bool returnToDisguise = true;
        public bool fallbackSlimeOnFinish;
        public bool applyMimicInflationOnSuccess = true;

        public void ExposeData()
        {
            Scribe_References.Look(ref victim, "victim");
            Scribe_References.Look(ref goddess, "goddess");
            Scribe_References.Look(ref marker, "marker");
            Scribe_Values.Look(ref origin, "origin");
            Scribe_Values.Look(ref rotation, "rotation");
            Scribe_Values.Look(ref startTick, "startTick", 0);
            Scribe_Values.Look(ref releaseAtTick, "releaseAtTick", 0);
            Scribe_Values.Look(ref protectedCertainty, "protectedCertainty", -1f);
            Scribe_References.Look(ref sourceMimic, "sourceMimic");
            Scribe_Values.Look(ref returnToDisguise, "returnToDisguise", true);
            Scribe_Values.Look(ref fallbackSlimeOnFinish, "fallbackSlimeOnFinish", false);
            Scribe_Values.Look(ref applyMimicInflationOnSuccess, "applyMimicInflationOnSuccess", true);
        }
    }


    public class MimicInflationRecord : IExposable
    {
        public Pawn pawn;
        public float lastSeverity;
        public float baselineSeverity;
        public float mimicSeverityRemaining;
        public float slimeCarry;

        public void ExposeData()
        {
            Scribe_References.Look(ref pawn, "pawn");
            Scribe_Values.Look(ref lastSeverity, "lastSeverity", 0f);
            Scribe_Values.Look(ref baselineSeverity, "baselineSeverity", -1f);
            Scribe_Values.Look(ref mimicSeverityRemaining, "mimicSeverityRemaining", 0f);
            Scribe_Values.Look(ref slimeCarry, "slimeCarry", 0f);
        }
    }

    public class MapComponent_LatexMimicCaptures : MapComponent
    {
        private List<LatexMimicCaptureRecord> captures = new List<LatexMimicCaptureRecord>();
        private List<MimicInflationRecord> inflations = new List<MimicInflationRecord>();

        public MapComponent_LatexMimicCaptures(Map map) : base(map) { }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref captures, "rdfLatexMimicCaptures", LookMode.Deep);
            Scribe_Collections.Look(ref inflations, "rdfLatexMimicInflations", LookMode.Deep);
            if (captures == null) captures = new List<LatexMimicCaptureRecord>();
            if (inflations == null) inflations = new List<MimicInflationRecord>();
        }

        public void Register(Pawn victim, Thing goddess, Building_LatexMimicRescueMarker marker, IntVec3 origin, Rot4 rotation)
        {
            LatexMimicCaptureRecord record = new LatexMimicCaptureRecord();
            record.victim = victim;
            record.goddess = goddess;
            record.marker = marker;
            record.origin = origin;
            record.rotation = rotation;
            record.startTick = Find.TickManager.TicksGame;
            record.releaseAtTick = record.startTick + 7500;
            if (ModsConfig.IdeologyActive && victim != null && victim.ideo != null)
            {
                record.protectedCertainty = victim.ideo.Certainty;
            }
            record.returnToDisguise = true;
            captures.Add(record);
            MimicObeliskThoughtUtility.OnMimicCaptured(victim);
        }

        public void RegisterContainedUse(Pawn victim, Thing goddess, Pawn sourceMimic, IntVec3 origin, Rot4 rotation)
        {
            LatexMimicCaptureRecord record = new LatexMimicCaptureRecord();
            record.victim = victim;
            record.goddess = goddess;
            record.marker = null;
            record.sourceMimic = sourceMimic;
            record.origin = origin;
            record.rotation = rotation;
            record.startTick = Find.TickManager.TicksGame;
            record.releaseAtTick = record.startTick + 6000;
            record.returnToDisguise = false;
            if (ModsConfig.IdeologyActive && victim != null && victim.ideo != null) record.protectedCertainty = victim.ideo.Certainty;
            captures.Add(record);
        }

        public bool HasActiveContainedUse(Pawn sourceMimic)
        {
            if (sourceMimic == null || captures == null) return false;
            for (int i = 0; i < captures.Count; i++)
            {
                LatexMimicCaptureRecord record = captures[i];
                if (record != null && record.sourceMimic == sourceMimic && !record.returnToDisguise) return true;
            }
            return false;
        }

        public void MarkContainedUseNeedsFallbackSlime(Pawn victim)
        {
            if (captures == null || victim == null) return;
            for (int i = captures.Count - 1; i >= 0; i--)
            {
                LatexMimicCaptureRecord record = captures[i];
                if (record != null && record.victim == victim && !record.returnToDisguise)
                {
                    record.fallbackSlimeOnFinish = true;
                    return;
                }
            }
        }

        public void RegisterMimicInflation(Pawn pawn, float beforeSeverity, float afterSeverity)
        {
            if (pawn == null || afterSeverity <= 0f) return;
            float added = Math.Max(0f, afterSeverity - Math.Max(0f, beforeSeverity));
            for (int i = 0; i < inflations.Count; i++)
            {
                MimicInflationRecord existing = inflations[i];
                if (existing != null && existing.pawn == pawn)
                {
                    if (existing.baselineSeverity < 0f) existing.baselineSeverity = Math.Max(0f, beforeSeverity);
                    existing.lastSeverity = afterSeverity;
                    existing.mimicSeverityRemaining += added;
                    return;
                }
            }
            MimicInflationRecord record = new MimicInflationRecord();
            record.pawn = pawn;
            record.lastSeverity = afterSeverity;
            record.baselineSeverity = Math.Max(0f, beforeSeverity);
            record.mimicSeverityRemaining = added;
            record.slimeCarry = 0f;
            inflations.Add(record);
        }

        public bool TryGetMimicInflationStatus(Pawn pawn, out float currentSeverity, out float mimicRemaining)
        {
            currentSeverity = 0f;
            mimicRemaining = 0f;
            if (pawn == null || inflations == null) return false;
            HediffDef cumflationDef = MimicDefCache.Cumflation;
            for (int i = 0; i < inflations.Count; i++)
            {
                MimicInflationRecord record = inflations[i];
                if (record == null || record.pawn != pawn) continue;
                Hediff current = cumflationDef == null || pawn.health == null ? null : pawn.health.hediffSet.GetFirstHediffOfDef(cumflationDef);
                currentSeverity = current == null ? 0f : Math.Max(0f, current.Severity);
                mimicRemaining = Math.Max(0f, record.mimicSeverityRemaining);
                return true;
            }
            return false;
        }

        public void NotifyMimicExtraction(Pawn pawn, float severityRemoved)
        {
            if (pawn == null || inflations == null || severityRemoved <= 0f) return;
            HediffDef cumflationDef = MimicDefCache.Cumflation;
            for (int i = inflations.Count - 1; i >= 0; i--)
            {
                MimicInflationRecord record = inflations[i];
                if (record == null || record.pawn != pawn) continue;
                if (record.baselineSeverity < 0f) record.baselineSeverity = Math.Max(0f, record.lastSeverity - record.mimicSeverityRemaining);
                record.mimicSeverityRemaining = Math.Max(0f, record.mimicSeverityRemaining - severityRemoved);
                MimicSlimeInflationState.SyncFromExactMimicFluid(pawn, record.mimicSeverityRemaining);
                Hediff current = cumflationDef == null || pawn.health == null ? null : pawn.health.hediffSet.GetFirstHediffOfDef(cumflationDef);
                record.lastSeverity = current == null ? 0f : Math.Max(0f, current.Severity);
                if (record.mimicSeverityRemaining <= 0.001f)
                {
                    MimicSlimeInflationState.Set(pawn, 0f);
                    // Only force-remove Cumpilation when the Mimic was the sole source.
                    // This preserves unrelated pre-existing/new cum inflation.
                    if (record.baselineSeverity <= 0.001f && !MimicExtractionUtility.HasNonMimicCumpilationSource(pawn))
                    {
                        if (current != null && pawn.health.hediffSet.hediffs.Contains(current)) pawn.health.RemoveHediff(current);
                    }
                    inflations.RemoveAt(i);
                }
                return;
            }
        }

        public void NotifyMimicExtractionCompleted(Pawn pawn)
        {
            if (pawn == null || inflations == null) return;
            HediffDef cumflationDef = MimicDefCache.Cumflation;
            for (int i = inflations.Count - 1; i >= 0; i--)
            {
                MimicInflationRecord record = inflations[i];
                if (record == null || record.pawn != pawn) continue;
                if (record.baselineSeverity < 0f) record.baselineSeverity = Math.Max(0f, record.lastSeverity - record.mimicSeverityRemaining);
                record.mimicSeverityRemaining = 0f;
                MimicSlimeInflationState.Set(pawn, 0f);
                Hediff current = cumflationDef == null || pawn.health == null ? null : pawn.health.hediffSet.GetFirstHediffOfDef(cumflationDef);
                if (record.baselineSeverity <= 0.001f && !MimicExtractionUtility.HasNonMimicCumpilationSource(pawn))
                {
                    if (current != null && pawn.health.hediffSet.hediffs.Contains(current)) pawn.health.RemoveHediff(current);
                }
                inflations.RemoveAt(i);
                return;
            }
            MimicSlimeInflationState.Set(pawn, 0f);
        }

        public override void MapComponentTick()
        {
            base.MapComponentTick();
            int now = Find.TickManager.TicksGame;

            if (now % 60 == 0 && captures != null && captures.Count > 0)
            {
                for (int i = captures.Count - 1; i >= 0; i--)
                {
                    LatexMimicCaptureRecord record = captures[i];
                    if (record == null || record.victim == null || record.victim.Dead)
                    {
                        Cleanup(record, false, false);
                        captures.RemoveAt(i);
                        continue;
                    }

                    ProtectMimicCertainty(record);
                    bool timedOut = record.releaseAtTick > 0 && now >= record.releaseAtTick;
                    bool jobFinished = now - record.startTick > 300 && !IsRealOnaholeJob(record.victim.CurJobDef);
                    if (timedOut || jobFinished)
                    {
                        bool successfulSession = now - record.startTick >= 300;
                        Cleanup(record, true, successfulSession);
                        captures.RemoveAt(i);
                    }
                }
            }

            if (inflations != null && inflations.Count > 0 && now % 600 == 0) TickMimicInflations();
        }

        private void TickMimicInflations()
        {
            if (inflations == null || inflations.Count == 0) return;
            HediffDef cumflationDef = MimicDefCache.Cumflation;
            if (cumflationDef == null) return;

            for (int i = inflations.Count - 1; i >= 0; i--)
            {
                MimicInflationRecord record = inflations[i];
                if (record == null || record.pawn == null || record.pawn.Dead)
                {
                    inflations.RemoveAt(i);
                    continue;
                }
                if (record.baselineSeverity < 0f) record.baselineSeverity = Math.Max(0f, record.lastSeverity - record.mimicSeverityRemaining);

                // v0.3c0a: never infer Mimic Slime loss/gain from TOTAL Cumflation
                // severity. Ordinary Cum and Obelisk fluid are separate sources and may
                // change that shared body-inflation Hediff independently. Only exact
                // RDF_MimicSlimeFluid storage is allowed to bound the RDF semantic state.
                float exactMimicSeverity = MimicExtractionUtility.GetExactMimicFluidSeverity(record.pawn);
                record.mimicSeverityRemaining = Math.Min(Math.Max(0f, record.mimicSeverityRemaining), Math.Max(0f, exactMimicSeverity));
                MimicSlimeInflationState.SyncFromExactMimicFluid(record.pawn, record.mimicSeverityRemaining);

                Hediff current = record.pawn.health == null ? null : record.pawn.health.hediffSet.GetFirstHediffOfDef(cumflationDef);
                record.lastSeverity = current == null ? 0f : Math.Max(0f, current.Severity);

                if (record.mimicSeverityRemaining <= 0.001f || exactMimicSeverity <= 0.001f)
                {
                    MimicSlimeInflationState.Set(record.pawn, 0f);
                    inflations.RemoveAt(i);
                }
            }
        }

        private static void SpawnMimicSlime(int amount, IntVec3 cell, Map map)
        {
            if (amount <= 0 || map == null) return;
            ThingDef slimeDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MimicSlime");
            if (slimeDef == null) return;
            int remaining = amount;
            while (remaining > 0)
            {
                Thing slime = ThingMaker.MakeThing(slimeDef);
                slime.stackCount = Math.Min(remaining, slimeDef.stackLimit);
                remaining -= slime.stackCount;
                GenPlace.TryPlaceThing(slime, cell, map, ThingPlaceMode.Near);
            }
        }

        public void ReleaseFor(Pawn victim, bool rescued)
        {
            if (captures == null || victim == null) return;
            for (int i = captures.Count - 1; i >= 0; i--)
            {
                LatexMimicCaptureRecord record = captures[i];
                if (record != null && record.victim == victim)
                {
                    int elapsed = Find.TickManager.TicksGame - record.startTick;
                    Cleanup(record, true, !rescued && elapsed >= 300);
                    captures.RemoveAt(i);
                    return;
                }
            }
        }

        private static void ProtectMimicCertainty(LatexMimicCaptureRecord record)
        {
            if (record == null || record.victim == null || !ModsConfig.IdeologyActive || record.victim.ideo == null) return;
            float current = record.victim.ideo.Certainty;
            if (record.protectedCertainty < 0f)
            {
                record.protectedCertainty = current;
                return;
            }
            if (current < record.protectedCertainty)
            {
                record.victim.ideo.OffsetCertainty(record.protectedCertainty - current);
            }
            else if (current > record.protectedCertainty)
            {
                // Keep genuine certainty gains; only losses are suppressed during Mimic capture.
                record.protectedCertainty = current;
            }
        }

        private static bool IsRealOnaholeJob(JobDef def)
        {
            return def != null && def.defName == "BeOnahole";
        }

        private void Cleanup(LatexMimicCaptureRecord record, bool respawnMimic, bool successfulSession)
        {
            if (record == null) return;
            ProtectMimicCertainty(record);
            Pawn victim = record.victim;
            if (victim != null && !victim.Dead && victim.jobs != null && IsRealOnaholeJob(victim.CurJobDef))
            {
                victim.jobs.EndCurrentJob(JobCondition.InterruptForced);
            }
            // The temporary Mimic Idol can be destroyed before Onahole's normal cleanup finishes.
            // Explicitly clear only the Mimic-session restraint/module Hediffs so the victim is
            // not left permanently downed by a leaked OnaholeBond.
            MimicSessionOnaholeUtility.ClearMimicSessionHediffs(victim);
            if (record.marker != null && !record.marker.Destroyed) record.marker.Destroy(DestroyMode.Vanish);
            if (record.goddess != null) MimicSessionOnaholeUtility.Unregister(record.goddess);
            if (record.goddess != null && !record.goddess.Destroyed) record.goddess.Destroy(DestroyMode.Vanish);

            bool usedCumflation = false;
            if (successfulSession && record.applyMimicInflationOnSuccess && victim != null && !victim.Dead)
            {
                usedCumflation = MimicCumflationUtility.TryMaxInflate(victim, record.sourceMimic, this);
            }

            // The old fallback remains only for deliberate contained use when Cumpilation is not
            // present. It is not used when real Cumpilation inflation succeeds.
            bool deliberateUse = record.sourceMimic != null && !record.returnToDisguise;
            if (successfulSession && deliberateUse && victim != null && !victim.Dead)
                MimicObeliskThoughtUtility.OnMimicVoluntaryUseCompleted(victim, record.sourceMimic);
            if (successfulSession && deliberateUse && !usedCumflation && victim != null && victim.Spawned && victim.Map == map)
            {
                SpawnMimicSlime(3, victim.Position, map);
            }

            if (respawnMimic && record.returnToDisguise && map != null)
            {
                IntVec3 cell = record.origin.InBounds(map) ? record.origin : map.Center;
                // A completed/rescued wild encounter returns directly to the harmless
                // furniture disguise. A deliberately used contained Mimic remains secured.
                Building_LatexMimicGoddessTrap.SpawnDisguise(map, cell, record.rotation, 600);
            }
        }
    }

    // v0.4b0l1/c11 - Anomaly-native Metallic creature raids (c11 adds Bloom Runner).
    // Pure single-species groups enter from the map edge under the Entities faction,
    // use their existing Fleshbeast AI/abilities, and receive a simple assault duty.
    public abstract class IncidentWorker_MetallicCreatureRaidBase : IncidentWorker
    {
        protected abstract string PawnKindDefName { get; }
        protected abstract float PointsFactor { get; }
        protected abstract float CombatPowerForScaling { get; }
        protected abstract int MinimumCount { get; }
        protected abstract int MaximumCount { get; }

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!ModsConfig.AnomalyActive) return false;
            Map map = parms.target as Map;
            if (map == null || map.mapPawns == null || map.mapPawns.FreeColonistsSpawnedCount <= 0) return false;
            return base.CanFireNowSub(parms);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (map == null) return false;

            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(PawnKindDefName);
            Faction faction = Faction.OfEntities;
            if (kind == null || faction == null) return false;

            parms.faction = faction;
            parms.raidArrivalMode = PawnsArrivalModeDefOf.EdgeWalkIn;
            if (parms.raidArrivalMode == null || parms.raidArrivalMode.Worker == null) return false;
            if (!parms.raidArrivalMode.Worker.TryResolveRaidSpawnCenter(parms)) return false;

            float points = parms.points;
            if (points < 1f) points = CombatPowerForScaling * MinimumCount;
            int count = Mathf.RoundToInt((points * PointsFactor) / CombatPowerForScaling);
            if (count < MinimumCount) count = MinimumCount;
            if (count > MaximumCount) count = MaximumCount;

            List<Pawn> pawns = new List<Pawn>();
            for (int i = 0; i < count; i++)
            {
                Pawn pawn = PawnGenerator.GeneratePawn(kind, faction);
                if (pawn != null) pawns.Add(pawn);
            }
            if (pawns.Count == 0) return false;

            parms.raidArrivalMode.Worker.Arrive(pawns, parms);
            LordMaker.MakeNewLord(faction, new LordJob_MetallicCreatureRaid(), map, pawns);

            if (AnomalyIncidentUtility.IncidentShardChance(parms.points))
            {
                AnomalyIncidentUtility.PawnShardOnDeath(pawns.RandomElement());
            }

            SendStandardLetter(def.letterLabel, def.letterText, def.letterDef, parms, pawns);
            return true;
        }
    }

    public class IncidentWorker_MetallicSlimeRaid : IncidentWorker_MetallicCreatureRaidBase
    {
        protected override string PawnKindDefName { get { return "RDF_MetallicSlime"; } }
        protected override float PointsFactor { get { return 0.60f; } }
        protected override float CombatPowerForScaling { get { return 35f; } }
        protected override int MinimumCount { get { return 4; } }
        protected override int MaximumCount { get { return 36; } }
    }

    public class IncidentWorker_MetallicSpiderRaid : IncidentWorker_MetallicCreatureRaidBase
    {
        protected override string PawnKindDefName { get { return "RDF_MetallicSpiderSlime"; } }
        protected override float PointsFactor { get { return 0.65f; } }
        protected override float CombatPowerForScaling { get { return 70f; } }
        protected override int MinimumCount { get { return 2; } }
        protected override int MaximumCount { get { return 20; } }
    }

    public class IncidentWorker_MetallicArachneRaid : IncidentWorker_MetallicCreatureRaidBase
    {
        protected override string PawnKindDefName { get { return "RDF_MetallicSlimeArachne"; } }
        protected override float PointsFactor { get { return 0.70f; } }
        protected override float CombatPowerForScaling { get { return 180f; } }
        protected override int MinimumCount { get { return 1; } }
        protected override int MaximumCount { get { return 8; } }
    }

    public class IncidentWorker_BloomRunnerRaid : IncidentWorker_MetallicCreatureRaidBase
    {
        protected override string PawnKindDefName { get { return "RDF_BloomRunner"; } }
        protected override float PointsFactor { get { return 0.72f; } }
        protected override float CombatPowerForScaling { get { return 300f; } }
        protected override int MinimumCount { get { return 1; } }
        protected override int MaximumCount { get { return 6; } }
    }

    public class LordJob_MetallicCreatureRaid : LordJob
    {
        public override StateGraph CreateGraph()
        {
            StateGraph graph = new StateGraph();
            graph.AddToil(new LordToil_MetallicCreatureRaid());
            return graph;
        }

        public override bool ShouldRemovePawn(Pawn pawn, PawnLostCondition reason)
        {
            if (reason == PawnLostCondition.Incapped) return false;
            return true;
        }
    }

    public class LordToil_MetallicCreatureRaid : LordToil
    {
        public override void UpdateAllDuties()
        {
            DutyDef duty = DefDatabase<DutyDef>.GetNamedSilentFail("RDF_MetallicRaidAssault");
            if (duty == null)
            {
                Log.Error("[RDF Anomaly] RDF_MetallicRaidAssault DutyDef is missing; Metallic raid pawns cannot receive their assault duty.");
                return;
            }

            foreach (Pawn pawn in lord.ownedPawns)
            {
                if (pawn != null && pawn.mindState != null) pawn.mindState.duty = new PawnDuty(duty);
            }
        }
    }

    // RDF 1.0.7A: normal Anomaly/storyteller entry for the existing Metallic Heart.
    // Vanilla remains authoritative for placement, threat-point handoff, delayed
    // ground emergence and the standard incident letter. During only these base
    // calls, the Vanilla Heart + HeartSpawner DefOf references are redirected to
    // their RDF equivalents and restored immediately afterwards.
    public class IncidentWorker_MetallicFleshmassHeart : IncidentWorker_FleshmassHeart
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!ModsConfig.AnomalyActive) return false;
            if (DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MetallicFleshmassHeart") == null ||
                DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MetallicFleshmassHeartSpawner") == null) return false;

            MetallicHeartDefSwapState state = MetallicHeartVanillaBridge.BeginIncident();
            if (!state.Active) return false;
            try { return base.CanFireNowSub(parms); }
            finally { MetallicHeartVanillaBridge.End(state); }
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            MetallicHeartDefSwapState state = MetallicHeartVanillaBridge.BeginIncident();
            if (!state.Active) return false;
            try { return base.TryExecuteWorker(parms); }
            finally { MetallicHeartVanillaBridge.End(state); }
        }
    }

    public class IncidentWorker_LatexMimic : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms) { Map map = parms.target as Map; return map != null && map.mapPawns != null && map.mapPawns.FreeColonistsSpawnedCount > 0; }
        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map; if (map == null) return false;
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail("RDF_LatexMimic"); if (kind == null) return false;
            FactionDef entitiesDef = DefDatabase<FactionDef>.GetNamedSilentFail("Entities"); Faction faction = entitiesDef == null ? null : Find.FactionManager.FirstFactionOfDef(entitiesDef);
            Pawn pawn = PawnGenerator.GeneratePawn(kind, faction);
            IntVec3 cell; if (!RCellFinder.TryFindRandomCellNearWith(map.Center, c => c.InBounds(map) && c.Standable(map) && !c.Fogged(map), map, out cell, 35)) cell = map.Center;
            GenSpawn.Spawn(pawn, cell, map);
            SendStandardLetter(parms, pawn); return true;
        }
    }

    // Stable-final: automatic Anomaly acquisition for the two remaining RDF anomaly objects.
    public class IncidentWorker_GoldenPlugArrival : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!ModsConfig.AnomalyActive) return false;
            Map map = parms.target as Map;
            if (map == null || map.mapPawns == null || map.mapPawns.FreeColonistsSpawnedCount <= 0) return false;
            return DefDatabase<ThingDef>.GetNamedSilentFail("RDF_GoldenLargeAnalPlug") != null && base.CanFireNowSub(parms);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            ThingDef plugDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_GoldenLargeAnalPlug");
            if (map == null || plugDef == null) return false;
            IntVec3 cell;
            if (!RCellFinder.TryFindRandomCellNearWith(map.Center, c => c.InBounds(map) && c.Standable(map) && !c.Fogged(map), map, out cell, 35)) cell = map.Center;
            Thing plug = ThingMaker.MakeThing(plugDef);
            if (plug == null || !GenPlace.TryPlaceThing(plug, cell, map, ThingPlaceMode.Near)) return false;
            SendStandardLetter(parms, plug);
            return true;
        }
    }

    public class IncidentWorker_LivingLatexObeliskArrival : IncidentWorker_Obelisk
    {
        public override ThingDef ObeliskDef
        {
            get { return DefDatabase<ThingDef>.GetNamedSilentFail("RDF_LivingLatexObelisk"); }
        }

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!ModsConfig.AnomalyActive || ObeliskDef == null) return false;
            return base.CanFireNowSub(parms);
        }
    }



    // Visual positioning for the extraction tank occupant. This mirrors the proven
    // RDF Furniture DrawPos approach: the pawn stays on the tank root cell for job
    // logic, while only its rendered position is redirected to the chamber center.
    // No map/pawn scan is performed; a dictionary contains only currently active
    // extraction occupants.
    internal static class MimicExtractionRenderRegistry
    {
        private static readonly Dictionary<int, Thing> tanksByPawnId = new Dictionary<int, Thing>();

        public static void Register(Pawn pawn, Thing tank)
        {
            if (pawn == null || tank == null) return;
            tanksByPawnId[pawn.thingIDNumber] = tank;
        }

        public static void Unregister(Pawn pawn)
        {
            if (pawn == null) return;
            tanksByPawnId.Remove(pawn.thingIDNumber);
        }

        public static bool TryGetTank(Pawn pawn, out Thing tank)
        {
            tank = null;
            if (pawn == null) return false;
            if (!tanksByPawnId.TryGetValue(pawn.thingIDNumber, out tank)) return false;
            if (tank == null || tank.Destroyed || tank.Map == null)
            {
                tanksByPawnId.Remove(pawn.thingIDNumber);
                tank = null;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch]
    public static class Patch_Pawn_DrawPos_RDFMimicExtractionTank
    {
        public static MethodBase TargetMethod()
        {
            return AccessTools.PropertyGetter(typeof(Pawn), "DrawPos");
        }

        public static void Postfix(Pawn __instance, ref Vector3 __result)
        {
            Thing tank;
            if (!MimicExtractionRenderRegistry.TryGetTank(__instance, out tank)) return;
            Vector3 center = tank.DrawPos;
            __result.x = center.x;
            // Measured against the actual 768x512 tank artwork: the visible
            // horizontal chamber center sits about 0.28 cell north of DrawPos.
            __result.z = center.z + 0.28f;
        }
    }

    // The extraction tank is not a Building_Bed. Forcing LayingInBedFaceUp on a
    // non-bed makes RimWorld add its own laying-position offset after DrawPos, which
    // is why the pawn was rendered across the lower machine housing. Normalize only
    // registered extraction occupants to a ground-laying posture. This rotates the full
    // 1.6 pawn render tree (body, head, hair and apparel) instead of only BodyAngle. Logical health/downed state is untouched.
    [HarmonyPatch(typeof(Pawn), "GetPosture")]
    public static class Patch_Pawn_GetPosture_RDFMimicExtractionTank
    {
        public static void Postfix(Pawn __instance, ref PawnPosture __result)
        {
            Thing tank;
            if (!MimicExtractionRenderRegistry.TryGetTank(__instance, out tank)) return;
            __result = PawnPosture.LayingOnGroundFaceUp;
        }
    }

    [HarmonyPatch(typeof(PawnRenderer))]
    public static class Patch_PawnRenderer_BodyAngle_RDFMimicExtractionTank
    {
        private static readonly FieldInfo PawnField = AccessTools.Field(typeof(PawnRenderer), "pawn");

        [HarmonyPostfix]
        [HarmonyPatch("BodyAngle")]
        public static void Postfix(PawnRenderer __instance, ref float __result)
        {
            if (__instance == null || PawnField == null) return;
            Pawn renderedPawn = PawnField.GetValue(__instance) as Pawn;
            Thing tank;
            if (!MimicExtractionRenderRegistry.TryGetTank(renderedPawn, out tank)) return;
            __result = 90f;
        }
    }

    public class CompProperties_MimicExtractionTank : CompProperties
    {
        public CompProperties_MimicExtractionTank()
        {
            compClass = typeof(CompMimicExtractionTank);
        }
    }

    [StaticConstructorOnStartup]

    public class CompMimicExtractionTank : ThingComp
    {
        private const float MlPerSlimeItem = 16.66f;
        private float reservoirMl;

        // Visual-only extraction state. Jobs push progress into the tank; the tank never
        // searches the map for occupants, preserving the TPS rule used by the rest of RDF.
        private bool visualExtractionActive;
        private float visualFill01;
        private static Graphic glassGraphic;
        private static Graphic[] fillGraphics;
        private static bool visualGraphicsInitialized;
        private static readonly Vector2 TankVisualDrawSize = new Vector2(4.2f, 2.8f);

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref reservoirMl, "rdfMimicExtractionReservoirMl", 0f);
        }

        public bool PowerAvailable
        {
            get
            {
                CompPowerTrader power = parent.GetComp<CompPowerTrader>();
                return power == null || power.PowerOn;
            }
        }

        private void EnsureVisualGraphics()
        {
            if (visualGraphicsInitialized) return;
            visualGraphicsInitialized = true;
            glassGraphic = GraphicDatabase.Get<Graphic_Single>("RDF/Anomaly/MimicExtractionTank_Glass", ShaderDatabase.Transparent, TankVisualDrawSize, Color.white, 0);
            fillGraphics = new Graphic[8];
            string[] suffix = new string[] { "12", "25", "37", "50", "62", "75", "87", "100" };
            for (int i = 0; i < suffix.Length; i++)
            {
                fillGraphics[i] = GraphicDatabase.Get<Graphic_Single>("RDF/Anomaly/MimicExtractionTank_Fill_" + suffix[i], ShaderDatabase.Transparent, TankVisualDrawSize, Color.white, 0);
            }
        }

        public void BeginVisualSession(float initialMl)
        {
            visualExtractionActive = initialMl > 0.05f;
            visualFill01 = 0f;
        }

        public void UpdateVisualProgress(float initialMl, float remainingMl)
        {
            if (initialMl <= 0.001f)
            {
                visualFill01 = 1f;
                return;
            }
            visualExtractionActive = true;
            visualFill01 = Mathf.Clamp01(1f - remainingMl / initialMl);
        }

        public void EndVisualSession()
        {
            visualExtractionActive = false;
            visualFill01 = 0f;
        }

        public override void PostDraw()
        {
            base.PostDraw();
            if (parent == null || parent.Destroyed) return;
            EnsureVisualGraphics();

            Vector3 pos = parent.DrawPos;
            // The fill is an interior layer below the pawn.  Only the faint trimmed
            // glass highlight is foreground.  This keeps the occupant clearly visible
            // while still reading as being behind the chamber window.
            if (visualExtractionActive && fillGraphics != null && fillGraphics.Length == 8 && visualFill01 > 0.001f)
            {
                int index = Mathf.Clamp(Mathf.CeilToInt(visualFill01 * 8f) - 1, 0, 7);
                Graphic fill = fillGraphics[index];
                if (fill != null)
                {
                    Vector3 fillPos = pos;
                    // The generated fill texture is already clipped to the lower chamber
                    // band. Draw it as a foreground fluid layer so the fill progression is
                    // actually visible, while leaving the pawn's upper silhouette readable.
                    fillPos.y = AltitudeLayer.MoteOverhead.AltitudeFor() - 0.006f;
                    fill.Draw(fillPos, parent.Rotation, parent, 0f);
                }
            }

            // The base tank sprite already contains the chamber glass/frame.
            // A second foreground glass sprite caused visible edge misalignment at
            // different zoom levels, so it is intentionally not redrawn here.
        }

        public override string CompInspectStringExtra()
        {
            string text = "Mimic extraction reservoir: " + reservoirMl.ToString("0.0") + " ml";
            if (!PowerAvailable) text += "\nNo power";
            return text;
        }

        public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
        {
            if (selPawn == null || selPawn.Dead || parent == null || parent.Map == null) yield break;
            if (!PowerAvailable)
            {
                yield return new FloatMenuOption("Extract Mimic Slime (no power)", null);
                yield break;
            }

            // Normal self-use remains the shortest path for mobile pawns.
            float ownAvailable = MimicExtractionUtility.GetAvailableMimicFluidMl(selPawn);
            if (!selPawn.Downed && ownAvailable > 0.05f)
            {
                JobDef jobDef = DefDatabase<JobDef>.GetNamedSilentFail("RDF_ExtractMimicSlime");
                if (jobDef != null)
                {
                    FloatMenuOption selfOption = new FloatMenuOption("Extract Mimic Slime (" + ownAvailable.ToString("0") + " ml)", delegate
                    {
                        Job job = JobMaker.MakeJob(jobDef, parent);
                        selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                    });
                    yield return FloatMenuUtility.DecoratePrioritizedTask(selfOption, selPawn, parent);
                }
            }

            // A healthy colonist can load a downed/bondaged Slime-Inflated pawn. This scan only
            // runs while the player opens this float menu; it is not a ticking map-wide search.
            if (!selPawn.Downed && selPawn.Faction == Faction.OfPlayer && selPawn.RaceProps != null && selPawn.RaceProps.Humanlike)
            {
                JobDef carryJob = MimicDefCache.CarryToExtractionTank;
                if (carryJob != null)
                {
                    IReadOnlyList<Pawn> pawns = parent.Map.mapPawns.AllPawnsSpawned;
                    for (int i = 0; i < pawns.Count; i++)
                    {
                        Pawn patient = pawns[i];
                        if (patient == null || patient == selPawn || patient.Dead || patient.Faction != Faction.OfPlayer) continue;
                        float available = MimicExtractionUtility.GetAvailableMimicFluidMl(patient);
                        if (available <= 0.05f || !NeedsAssistedExtraction(patient)) continue;
                        if (!selPawn.CanReach(patient, PathEndMode.ClosestTouch, Danger.Deadly)) continue;
                        Pawn capturedPatient = patient;
                        float capturedAvailable = available;
                        FloatMenuOption carryOption = new FloatMenuOption("Carry " + capturedPatient.LabelShort + " to tank for Mimic extraction (" + capturedAvailable.ToString("0") + " ml)", delegate
                        {
                            Job job = JobMaker.MakeJob(carryJob, parent, capturedPatient);
                            selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                        });
                        yield return FloatMenuUtility.DecoratePrioritizedTask(carryOption, selPawn, capturedPatient);
                    }
                }
            }

            if (ownAvailable <= 0.05f)
                yield return new FloatMenuOption("Extract Mimic Slime (selected pawn has no Mimic fluid)", null);
        }

        private static bool NeedsAssistedExtraction(Pawn patient)
        {
            if (patient == null || patient.Dead) return false;
            if (patient.Downed) return true;
            try
            {
                if (patient.health != null && patient.health.capacities != null && !patient.health.capacities.CapableOf(PawnCapacityDefOf.Moving)) return true;
                HediffDef bond = MimicDefCache.OnaholeBond;
                if (bond != null && patient.health != null && patient.health.hediffSet.GetFirstHediffOfDef(bond) != null) return true;
            }
            catch { }
            return false;
        }

        public void AcceptExtractedFluid(float amountMl)
        {
            if (amountMl <= 0f || parent == null || parent.Map == null) return;
            reservoirMl += amountMl;
            ThingDef slimeDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MimicSlime");
            if (slimeDef == null) return;

            int make = 0;
            while (reservoirMl + 0.0001f >= MlPerSlimeItem)
            {
                reservoirMl -= MlPerSlimeItem;
                make++;
            }
            if (make <= 0) return;

            int remaining = make;
            while (remaining > 0)
            {
                Thing slime = ThingMaker.MakeThing(slimeDef);
                slime.stackCount = Math.Min(remaining, slimeDef.stackLimit);
                remaining -= slime.stackCount;
                GenPlace.TryPlaceThing(slime, parent.Position, parent.Map, ThingPlaceMode.Near);
            }
        }
    }

    public class JobDriver_ExtractMimicSlime : JobDriver
    {
        private int ticksUntilPulse = 60;
        private int completionHoldTicks;
        private float pulseAmountMl;
        private float initialAvailableMl;
        private float totalExtractedMl;
        private IntVec3 exitCell = IntVec3.Invalid;

        // The extraction tank is a horizontal chamber. Keep the pawn visibly lying
        // along the tube while the job owns them, matching RDF Furniture's proven
        // held-device positioning approach.
        public override Rot4 ForcedLayingRotation
        {
            get { return Rot4.East; }
        }

        private CompMimicExtractionTank TankComp
        {
            get
            {
                ThingWithComps thing = TargetA.Thing as ThingWithComps;
                return thing == null ? null : thing.GetComp<CompMimicExtractionTank>();
            }
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(TargetA.Thing, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);

            AddFinishAction(delegate
            {
                CompMimicExtractionTank visualTank = TankComp;
                if (visualTank != null) visualTank.EndVisualSession();
                MimicExtractionRenderRegistry.Unregister(pawn);
                Thing tankThing = TargetA.Thing;
                Map map = tankThing == null ? null : tankThing.Map;
                if (pawn != null && pawn.Spawned && map != null)
                {
                    IntVec3 release = exitCell;
                    if (!release.IsValid || !release.InBounds(map) || !release.Standable(map))
                    {
                        IntVec3 found;
                        bool ok = RCellFinder.TryFindRandomCellNearWith(tankThing.Position,
                            c => c.InBounds(map) && c.Standable(map) && !c.GetThingList(map).Contains(tankThing),
                            map, out found, 4);
                        if (ok) release = found;
                    }
                    if (release.IsValid && release.InBounds(map) && release.Standable(map))
                        pawn.Position = release;

                    if (pawn.jobs != null) pawn.jobs.posture = PawnPosture.Standing;
                    pawn.Rotation = Rot4.South;
                    PortraitsCache.SetDirty(pawn);
                    GlobalTextureAtlasManager.TryMarkPawnFrameSetDirty(pawn);
                }
            });

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil enter = ToilMaker.MakeToil("RDF_EnterMimicExtractionTank");
            enter.defaultCompleteMode = ToilCompleteMode.Instant;
            enter.initAction = delegate
            {
                Thing tankThing = TargetA.Thing;
                if (tankThing == null || tankThing.Map == null)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }

                exitCell = pawn.Position;
                if (pawn.pather != null) pawn.pather.StopDead();

                // Keep the pawn logically on the root cell. The DrawPos patch above
                // moves only the rendered pawn to the exact chamber center.
                pawn.Position = tankThing.Position;
                MimicExtractionRenderRegistry.Register(pawn, tankThing);
                pawn.Rotation = Rot4.East;
                if (pawn.jobs != null) pawn.jobs.posture = PawnPosture.LayingOnGroundFaceUp;
                PortraitsCache.SetDirty(pawn);
                GlobalTextureAtlasManager.TryMarkPawnFrameSetDirty(pawn);
            };
            yield return enter;

            Toil extract = ToilMaker.MakeToil("RDF_MimicExtraction");
            extract.initAction = delegate
            {
                initialAvailableMl = MimicExtractionUtility.GetAvailableMimicFluidMl(pawn);
                totalExtractedMl = 0f;
                ticksUntilPulse = 30;
                completionHoldTicks = 0;
                pulseAmountMl = Mathf.Max(0.1f, initialAvailableMl / 8f);
                CompMimicExtractionTank tank = TankComp;
                if (tank != null) tank.BeginVisualSession(initialAvailableMl);
            };
            extract.tickAction = delegate
            {
                CompMimicExtractionTank tank = TankComp;
                Thing tankThing = TargetA.Thing;
                if (tank == null || tankThing == null || tankThing.Map == null || !tank.PowerAvailable)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }

                if (pawn.pather != null) pawn.pather.StopDead();
                if (pawn.Position != tankThing.Position) pawn.Position = tankThing.Position;
                MimicExtractionRenderRegistry.Register(pawn, tankThing);
                pawn.Rotation = Rot4.East;
                if (pawn.jobs != null) pawn.jobs.posture = PawnPosture.LayingOnGroundFaceUp;

                if (completionHoldTicks > 0)
                {
                    completionHoldTicks--;
                    if (completionHoldTicks <= 0) ReadyForNextToil();
                    return;
                }

                ticksUntilPulse--;
                if (ticksUntilPulse > 0) return;
                ticksUntilPulse = 60;

                float extracted;
                float severityRemoved;
                if (!MimicExtractionUtility.TryExtractMimicFluid(pawn, pulseAmountMl, out extracted, out severityRemoved) || extracted <= 0.001f)
                {
                    ReadyForNextToil();
                    return;
                }

                totalExtractedMl += extracted;
                tank.AcceptExtractedFluid(extracted);
                float visualRemaining = MimicExtractionUtility.GetAvailableMimicFluidMl(pawn);
                tank.UpdateVisualProgress(initialAvailableMl, visualRemaining);

                if (visualRemaining <= 0.05f)
                {
                    // Keep the 100% reservoir frame visible for 1.5 seconds before release.
                    tank.UpdateVisualProgress(initialAvailableMl, 0f);
                    completionHoldTicks = 90;
                }
            };
            extract.defaultCompleteMode = ToilCompleteMode.Never;
            extract.PlaySustainerOrSound(delegate { return SoundDefOf.Recipe_Surgery; });
            extract.WithProgressBar(TargetIndex.A, delegate
            {
                if (initialAvailableMl <= 0.001f) return 1f;
                float left = MimicExtractionUtility.GetAvailableMimicFluidMl(pawn);
                return Mathf.Clamp01(1f - left / initialAvailableMl);
            });
            yield return extract;

            Toil finish = ToilMaker.MakeToil("RDF_MimicExtractionFinish");
            finish.initAction = delegate
            {
                float remaining = MimicExtractionUtility.GetAvailableMimicFluidMl(pawn);
                if (remaining <= 0.05f) MimicExtractionUtility.FinalizeMimicExtraction(pawn);
                if (totalExtractedMl > 0.01f)
                {
                    Log.Message("[RDF Anomaly] Mimic extraction completed for " + pawn.LabelShort + ": extracted=" + totalExtractedMl.ToString("0.0") + " ml, remaining=" + remaining.ToString("0.0") + " ml.");
                    Messages.Message("Extracted " + totalExtractedMl.ToString("0") + " ml of Mimic Slime.", pawn, MessageTypeDefOf.NeutralEvent, false);
                }
            };
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return finish;
        }
    }

    public class JobDriver_CarryToMimicExtractionTank : JobDriver
    {
        private int ticksUntilPulse = 60;
        private int completionHoldTicks;
        private float pulseAmountMl;
        private float initialAvailableMl;
        private float totalExtractedMl;
        private IntVec3 releaseCell = IntVec3.Invalid;

        private Pawn Patient { get { return TargetB.Pawn; } }
        private CompMimicExtractionTank TankComp
        {
            get
            {
                ThingWithComps thing = TargetA.Thing as ThingWithComps;
                return thing == null ? null : thing.GetComp<CompMimicExtractionTank>();
            }
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            Pawn patient = Patient;
            if (patient == null) return false;
            // StartCarryThing expects the carried pawn to be reserved by the carrier.
            // v0.2b6a used this exact reservation pair and the assisted carry path worked.
            // Reserve both the tank and the patient; job cleanup releases them normally.
            return pawn.Reserve(TargetA.Thing, job, 1, -1, null, errorOnFailed)
                && pawn.Reserve(patient, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOnDestroyedOrNull(TargetIndex.B);

            AddFinishAction(delegate
            {
                CompMimicExtractionTank visualTank = TankComp;
                if (visualTank != null) visualTank.EndVisualSession();
                Pawn patient = Patient;
                MimicExtractionRenderRegistry.Unregister(patient);
                Thing tankThing = TargetA.Thing;
                Map map = tankThing == null ? null : tankThing.Map;
                if (pawn != null && pawn.carryTracker != null && patient != null && pawn.carryTracker.CarriedThing == patient)
                {
                    Thing dropped;
                    pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Direct, out dropped);
                }
                if (patient != null && !patient.Dead && patient.Spawned && map != null)
                {
                    IntVec3 release = releaseCell;
                    if (!release.IsValid || !release.InBounds(map) || !release.Standable(map))
                    {
                        IntVec3 found;
                        bool ok = RCellFinder.TryFindRandomCellNearWith(tankThing.Position,
                            c => c.InBounds(map) && c.Standable(map) && !c.GetThingList(map).Contains(tankThing),
                            map, out found, 4);
                        if (ok) release = found;
                    }
                    if (release.IsValid && release.InBounds(map) && release.Standable(map)) patient.Position = release;
                    patient.Rotation = Rot4.South;
                    PortraitsCache.SetDirty(patient);
                    GlobalTextureAtlasManager.TryMarkPawnFrameSetDirty(patient);
                }
            });

            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch);
            yield return Toils_Haul.StartCarryThing(TargetIndex.B, false, false, false, true);
            Toil gotoTank = Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            gotoTank.FailOn(() => Patient == null || pawn.carryTracker == null || pawn.carryTracker.CarriedThing != Patient);
            yield return gotoTank;

            Toil insert = ToilMaker.MakeToil("RDF_CarryIntoMimicExtractionTank");
            insert.defaultCompleteMode = ToilCompleteMode.Instant;
            insert.initAction = delegate
            {
                Pawn patient = Patient;
                Thing tankThing = TargetA.Thing;
                if (patient == null || tankThing == null || tankThing.Map == null || pawn.carryTracker == null)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                releaseCell = pawn.Position;
                Thing dropped;
                if (!pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Direct, out dropped))
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                Pawn droppedPawn = dropped as Pawn;
                if (droppedPawn != null) patient = droppedPawn;
                if (!patient.Spawned)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                patient.Position = tankThing.Position;
                MimicExtractionRenderRegistry.Register(patient, tankThing);
                patient.Rotation = Rot4.East;
                if (patient.jobs != null) patient.jobs.posture = PawnPosture.LayingOnGroundFaceUp;
                PortraitsCache.SetDirty(patient);
                GlobalTextureAtlasManager.TryMarkPawnFrameSetDirty(patient);
            };
            yield return insert;

            Toil extract = ToilMaker.MakeToil("RDF_AssistedMimicExtraction");
            extract.initAction = delegate
            {
                initialAvailableMl = MimicExtractionUtility.GetAvailableMimicFluidMl(Patient);
                totalExtractedMl = 0f;
                ticksUntilPulse = 30;
                completionHoldTicks = 0;
                pulseAmountMl = Mathf.Max(0.1f, initialAvailableMl / 8f);
                CompMimicExtractionTank tank = TankComp;
                if (tank != null) tank.BeginVisualSession(initialAvailableMl);
            };
            extract.tickAction = delegate
            {
                Pawn patient = Patient;
                CompMimicExtractionTank tank = TankComp;
                Thing tankThing = TargetA.Thing;
                if (patient == null || patient.Dead || tank == null || tankThing == null || tankThing.Map == null || !tank.PowerAvailable)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                if (patient.Spawned)
                {
                    if (patient.Position != tankThing.Position) patient.Position = tankThing.Position;
                    MimicExtractionRenderRegistry.Register(patient, tankThing);
                    patient.Rotation = Rot4.East;
                    if (patient.jobs != null) patient.jobs.posture = PawnPosture.LayingOnGroundFaceUp;
                    }
                if (pawn.pather != null) pawn.pather.StopDead();

                if (completionHoldTicks > 0)
                {
                    completionHoldTicks--;
                    if (completionHoldTicks <= 0) ReadyForNextToil();
                    return;
                }

                ticksUntilPulse--;
                if (ticksUntilPulse > 0) return;
                ticksUntilPulse = 60;
                float extracted;
                float severityRemoved;
                if (!MimicExtractionUtility.TryExtractMimicFluid(patient, pulseAmountMl, out extracted, out severityRemoved) || extracted <= 0.001f)
                {
                    ReadyForNextToil();
                    return;
                }
                totalExtractedMl += extracted;
                tank.AcceptExtractedFluid(extracted);
                float visualRemaining = MimicExtractionUtility.GetAvailableMimicFluidMl(patient);
                tank.UpdateVisualProgress(initialAvailableMl, visualRemaining);
                if (visualRemaining <= 0.05f)
                {
                    tank.UpdateVisualProgress(initialAvailableMl, 0f);
                    completionHoldTicks = 90;
                }
            };
            extract.defaultCompleteMode = ToilCompleteMode.Never;
            extract.PlaySustainerOrSound(delegate { return SoundDefOf.Recipe_Surgery; });
            extract.WithProgressBar(TargetIndex.A, delegate
            {
                Pawn patient = Patient;
                if (patient == null || initialAvailableMl <= 0.001f) return 1f;
                float left = MimicExtractionUtility.GetAvailableMimicFluidMl(patient);
                return Mathf.Clamp01(1f - left / initialAvailableMl);
            });
            yield return extract;

            Toil finish = ToilMaker.MakeToil("RDF_AssistedMimicExtractionFinish");
            finish.initAction = delegate
            {
                Pawn patient = Patient;
                if (patient == null) return;
                float remaining = MimicExtractionUtility.GetAvailableMimicFluidMl(patient);
                if (remaining <= 0.05f) MimicExtractionUtility.FinalizeMimicExtraction(patient);
                if (totalExtractedMl > 0.01f)
                {
                    Log.Message("[RDF Anomaly] Assisted Mimic extraction completed for " + patient.LabelShort + ": extracted=" + totalExtractedMl.ToString("0.0") + " ml, remaining=" + remaining.ToString("0.0") + " ml.");
                    Messages.Message("Extracted " + totalExtractedMl.ToString("0") + " ml of Mimic Slime from " + patient.LabelShort + ".", patient, MessageTypeDefOf.NeutralEvent, false);
                }
            };
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return finish;
        }
    }

    internal static class MimicExtractionUtility
    {
        private const string MimicFluidDefName = "RDF_MimicSlimeFluid";
        private const string MimicFluidLabel = "Mimic Slime";

        public static void FinalizeMimicExtraction(Pawn pawn)
        {
            if (pawn == null) return;
            Map map = pawn.MapHeld;
            if (map == null) return;
            MapComponent_LatexMimicCaptures component = map.GetComponent<MapComponent_LatexMimicCaptures>();
            if (component != null) component.NotifyMimicExtractionCompleted(pawn);
        }

        public static float GetAvailableMimicFluidMl(Pawn pawn)
        {
            if (pawn == null || pawn.Dead) return 0f;

            float severityMl = GetTrackedMimicSeverityMl(pawn);
            float wombMl = GetMenstruationMimicFluidMl(pawn);
            float sourceMl = GetCumpilationMimicSourceMl(pawn);

            // The tank physically extracts what RJW Menstruation still has stored.  The
            // Cumpilation tracker/source values are caps, not substitutes, so naturally leaked
            // fluid cannot be recovered a second time as physical Mimic Slime.
            if (wombMl <= 0f) return 0f;
            float available = wombMl;
            if (severityMl > 0f) available = Math.Min(available, severityMl);
            if (sourceMl > 0f) available = Math.Min(available, sourceMl);
            return Math.Max(0f, available);
        }

        // Exact identity bridge used by RDF_SlimeInflated.  Generic Cumflation
        // severity is deliberately ignored here.  Prefer Cumpilation's typed
        // SourceStorage; fall back to the explicitly-labelled RJW Menstruation
        // Mimic entry only when the source bucket is unavailable.
        public static float GetExactMimicFluidSeverity(Pawn pawn)
        {
            if (pawn == null || pawn.Dead) return 0f;
            float sourceMl = GetCumpilationMimicSourceMl(pawn);
            float wombMl = GetMenstruationMimicFluidMl(pawn);
            float exactMl;
            if (sourceMl > 0.001f && wombMl > 0.001f) exactMl = Math.Min(sourceMl, wombMl);
            else exactMl = Math.Max(sourceMl, wombMl);
            if (exactMl <= 0.001f) return 0f;
            float perSeverity = GetMlPerCumflationSeverity(pawn);
            if (perSeverity <= 0.001f) return 0f;
            return Math.Max(0f, exactMl / perSeverity);
        }

        public static bool TryExtractMimicFluid(Pawn pawn, float requestedMl, out float extractedMl, out float severityRemoved)
        {
            extractedMl = 0f;
            severityRemoved = 0f;
            if (pawn == null || pawn.health == null || requestedMl <= 0f) return false;

            float available = GetAvailableMimicFluidMl(pawn);
            if (available <= 0.001f) return false;
            float requested = Math.Min(requestedMl, available);

            float wombRemoved = ExtractMenstruationMimicFluid(pawn, requested);
            if (wombRemoved <= 0.001f) return false;

            // SourceStorage identifies which part of the Cumpilation belongs to the Mimic.
            // Reduce it explicitly; Cumpilation's stock bucket selects sources by amount but does
            // not decrement those source records itself.
            ReduceCumpilationMimicSources(pawn, wombRemoved);

            float perSeverity = GetMlPerCumflationSeverity(pawn);
            if (perSeverity > 0.001f)
            {
                severityRemoved = wombRemoved / perSeverity;
                HediffDef def = MimicDefCache.Cumflation;
                Hediff hediff = def == null ? null : pawn.health.hediffSet.GetFirstHediffOfDef(def);
                if (hediff != null)
                {
                    float before = Math.Max(0f, hediff.Severity);
                    float after = Math.Max(0f, before - severityRemoved);
                    severityRemoved = Math.Max(0f, before - after);
                    hediff.Severity = after;
                    if (after <= 0.001f && pawn.health.hediffSet.hediffs.Contains(hediff))
                        pawn.health.RemoveHediff(hediff);
                }
            }

            Map map = pawn.MapHeld;
            if (map != null && severityRemoved > 0f)
            {
                MapComponent_LatexMimicCaptures component = map.GetComponent<MapComponent_LatexMimicCaptures>();
                if (component != null) component.NotifyMimicExtraction(pawn, severityRemoved);
            }

            extractedMl = wombRemoved;
            return extractedMl > 0.001f;
        }

        private static float GetTrackedMimicSeverityMl(Pawn pawn)
        {
            Map map = pawn == null ? null : pawn.MapHeld;
            if (map == null) return 0f;
            MapComponent_LatexMimicCaptures component = map.GetComponent<MapComponent_LatexMimicCaptures>();
            if (component == null) return 0f;
            float current;
            float mimicRemaining;
            if (!component.TryGetMimicInflationStatus(pawn, out current, out mimicRemaining) || mimicRemaining <= 0f) return 0f;
            return mimicRemaining * GetMlPerCumflationSeverity(pawn);
        }

        private static float GetMlPerCumflationSeverity(Pawn pawn)
        {
            if (pawn == null) return 0f;
            try
            {
                Type utilityType = FindLoadedType("Cumpilation.Cumflation.CumflationUtility");
                Type sexFluidType = FindLoadedType("rjw.SexFluidDef");
                object fluid = FindDefByName(sexFluidType, MimicFluidDefName);
                if (utilityType == null || sexFluidType == null || fluid == null) return 0f;
                MethodInfo method = utilityType.GetMethod("FluidAmountRequiredToCumflatePawn", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(Pawn), sexFluidType }, null);
                if (method == null) return 0f;
                object raw = method.Invoke(null, new object[] { pawn, fluid });
                return raw == null ? 0f : Math.Max(0f, Convert.ToSingle(raw));
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Mimic extraction could not calculate Cumflation volume: " + ex.Message);
                return 0f;
            }
        }

        private static float GetCumpilationMimicSourceMl(Pawn pawn)
        {
            if (pawn == null || pawn.health == null) return 0f;
            HediffDef def = MimicDefCache.Cumflation;
            Hediff hediff = def == null ? null : pawn.health.hediffSet.GetFirstHediffOfDef(def);
            if (hediff == null) return 0f;
            object storage = GetDynamicHediffComp(hediff, "Cumpilation.Cumflation.HediffComp_SourceStorage");
            if (storage == null) return 0f;
            FieldInfo sourcesField = storage.GetType().GetField("sources", BindingFlags.Public | BindingFlags.Instance);
            IEnumerable sources = sourcesField == null ? null : sourcesField.GetValue(storage) as IEnumerable;
            if (sources == null) return 0f;
            float total = 0f;
            foreach (object source in sources)
            {
                if (source == null) continue;
                object fluid = GetFieldOrProperty(source, "fluid");
                if (!IsDefNamed(fluid, MimicFluidDefName)) continue;
                object amount = GetFieldOrProperty(source, "amount");
                if (amount != null) total += Math.Max(0f, Convert.ToSingle(amount));
            }
            return total;
        }

        public static bool HasNonMimicCumpilationSource(Pawn pawn)
        {
            if (pawn == null || pawn.health == null) return false;
            try
            {
                HediffDef def = MimicDefCache.Cumflation;
                Hediff hediff = def == null ? null : pawn.health.hediffSet.GetFirstHediffOfDef(def);
                if (hediff == null) return false;
                object storage = GetDynamicHediffComp(hediff, "Cumpilation.Cumflation.HediffComp_SourceStorage");
                if (storage == null) return false;
                FieldInfo sourcesField = storage.GetType().GetField("sources", BindingFlags.Public | BindingFlags.Instance);
                IEnumerable sources = sourcesField == null ? null : sourcesField.GetValue(storage) as IEnumerable;
                if (sources == null) return false;
                foreach (object source in sources)
                {
                    if (source == null) continue;
                    object amountObj = GetFieldOrProperty(source, "amount");
                    float amount = amountObj == null ? 0f : Math.Max(0f, Convert.ToSingle(amountObj));
                    if (amount <= 0.001f) continue;
                    object fluid = GetFieldOrProperty(source, "fluid");
                    if (!IsDefNamed(fluid, MimicFluidDefName)) return true;
                }
            }
            catch { }
            return false;
        }

        private static void ReduceCumpilationMimicSources(Pawn pawn, float amountMl)
        {
            if (pawn == null || pawn.health == null || amountMl <= 0f) return;
            try
            {
                HediffDef def = MimicDefCache.Cumflation;
                Hediff hediff = def == null ? null : pawn.health.hediffSet.GetFirstHediffOfDef(def);
                if (hediff == null) return;
                object storage = GetDynamicHediffComp(hediff, "Cumpilation.Cumflation.HediffComp_SourceStorage");
                if (storage == null) return;
                FieldInfo sourcesField = storage.GetType().GetField("sources", BindingFlags.Public | BindingFlags.Instance);
                IList sources = sourcesField == null ? null : sourcesField.GetValue(storage) as IList;
                if (sources == null) return;
                float remaining = amountMl;
                for (int i = sources.Count - 1; i >= 0 && remaining > 0.001f; i--)
                {
                    object source = sources[i];
                    if (source == null) continue;
                    object fluid = GetFieldOrProperty(source, "fluid");
                    if (!IsDefNamed(fluid, MimicFluidDefName)) continue;
                    FieldInfo amountField = source.GetType().GetField("amount", BindingFlags.Public | BindingFlags.Instance);
                    if (amountField == null) continue;
                    float oldAmount = Math.Max(0f, Convert.ToSingle(amountField.GetValue(source)));
                    float remove = Math.Min(oldAmount, remaining);
                    float newAmount = Math.Max(0f, oldAmount - remove);
                    amountField.SetValue(source, newAmount);
                    remaining -= remove;
                    if (newAmount <= 0.001f) sources.RemoveAt(i);
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Mimic extraction could not update Cumpilation SourceStorage: " + ex.Message);
            }
        }

        private static float GetMenstruationMimicFluidMl(Pawn pawn)
        {
            object comp = GetMenstruationComp(pawn);
            IList fluids = GetMenstruationFluidList(comp);
            if (fluids == null) return 0f;
            float total = 0f;
            for (int i = 0; i < fluids.Count; i++)
            {
                object fluid = fluids[i];
                if (!IsMimicMenstruationFluid(fluid)) continue;
                object volume = GetFieldOrProperty(fluid, "Volume");
                if (volume != null) total += Math.Max(0f, Convert.ToSingle(volume));
            }
            return total;
        }

        private static float ExtractMenstruationMimicFluid(Pawn pawn, float requestedMl)
        {
            object comp = GetMenstruationComp(pawn);
            IList fluids = GetMenstruationFluidList(comp);
            if (comp == null || fluids == null || requestedMl <= 0f) return 0f;
            float remaining = requestedMl;
            float removedTotal = 0f;

            for (int i = fluids.Count - 1; i >= 0 && remaining > 0.001f; i--)
            {
                object fluid = fluids[i];
                if (!IsMimicMenstruationFluid(fluid)) continue;
                Type fluidType = fluid.GetType();
                PropertyInfo volumeProp = fluidType.GetProperty("Volume", BindingFlags.Public | BindingFlags.Instance);
                PropertyInfo decayProp = fluidType.GetProperty("DecayResist", BindingFlags.Public | BindingFlags.Instance);
                MethodInfo dismiss = fluidType.GetMethod("DismishForce", BindingFlags.Public | BindingFlags.Instance, null, new Type[] { typeof(float), typeof(float) }, null);
                MethodInfo shouldRemove = fluidType.GetMethod("ShouldRemove", BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null);
                if (volumeProp == null || dismiss == null) continue;

                float volume = Math.Max(0f, Convert.ToSingle(volumeProp.GetValue(fluid, null)));
                if (volume <= 0f) continue;
                float desired = Math.Min(volume, remaining);
                float decay = decayProp == null ? 0f : Convert.ToSingle(decayProp.GetValue(fluid, null));
                float factor = Math.Max(0.01f, 1f - decay / 10f);
                float portion = desired / volume / factor;
                object rawRemoved = dismiss.Invoke(fluid, new object[] { portion, 1f });
                float removed = rawRemoved == null ? 0f : Math.Max(0f, Convert.ToSingle(rawRemoved));
                removedTotal += removed;
                remaining -= removed;

                bool removeEntry = shouldRemove != null && Convert.ToBoolean(shouldRemove.Invoke(fluid, null));
                if (removeEntry) fluids.RemoveAt(i);
            }
            return removedTotal;
        }

        private static object GetMenstruationComp(Pawn pawn)
        {
            if (pawn == null) return null;
            try
            {
                Type utilityType = FindLoadedType("RJW_Menstruation.MenstruationUtility");
                if (utilityType == null) return null;
                MethodInfo method = utilityType.GetMethod("GetFirstMenstruationComp", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(Pawn) }, null);
                return method == null ? null : method.Invoke(null, new object[] { pawn });
            }
            catch { return null; }
        }

        private static IList GetMenstruationFluidList(object comp)
        {
            if (comp == null) return null;
            Type type = comp.GetType();
            while (type != null)
            {
                FieldInfo field = type.GetField("cums", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (field != null) return field.GetValue(comp) as IList;
                type = type.BaseType;
            }
            return null;
        }

        private static bool IsMimicMenstruationFluid(object fluid)
        {
            if (fluid == null) return false;
            object notcum = GetFieldOrProperty(fluid, "notcum");
            if (notcum == null || !Convert.ToBoolean(notcum)) return false;
            object label = GetFieldOrProperty(fluid, "notcumLabel");
            return label != null && string.Equals(Convert.ToString(label), MimicFluidLabel, StringComparison.Ordinal);
        }

        private static object GetDynamicHediffComp(Hediff hediff, string fullTypeName)
        {
            if (hediff == null) return null;
            Type compType = FindLoadedType(fullTypeName);
            if (compType == null) return null;
            MethodInfo[] methods = hediff.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo method = methods[i];
                if (method.Name != "TryGetComp" || !method.IsGenericMethodDefinition || method.GetGenericArguments().Length != 1 || method.GetParameters().Length != 0) continue;
                try { return method.MakeGenericMethod(compType).Invoke(hediff, null); }
                catch { }
            }
            return null;
        }

        private static object FindDefByName(Type defType, string defName)
        {
            if (defType == null || string.IsNullOrEmpty(defName)) return null;
            try
            {
                Type dbType = typeof(DefDatabase<>).MakeGenericType(defType);
                MethodInfo getNamed = dbType.GetMethod("GetNamedSilentFail", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(string) }, null);
                return getNamed == null ? null : getNamed.Invoke(null, new object[] { defName });
            }
            catch { return null; }
        }

        private static bool IsDefNamed(object def, string defName)
        {
            Def verseDef = def as Def;
            return verseDef != null && verseDef.defName == defName;
        }

        private static object GetFieldOrProperty(object obj, string name)
        {
            if (obj == null) return null;
            Type type = obj.GetType();
            PropertyInfo prop = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null) return prop.GetValue(obj, null);
            FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return field == null ? null : field.GetValue(obj);
        }

        private static Type FindLoadedType(string fullName)
        {
            return MimicOptionalTypeCache.Get(fullName);
        }
    }

    // ============================================================================
    // RDF Anomaly v0.3c0a - Living Latex Obelisk render + Mimic-fluid isolation follow-up
    // Mechanics intentionally reuse the installed Onahole/Cumpilation backends via
    // reflection/Defs. No hard DLL dependency is introduced by this assembly.
    // ============================================================================

    internal static class ObeliskDefCache
    {
        private static ThingDef captureAnchor;
        private static HediffDef capturedMarker;
        private static HediffDef cumflation;
        private static JobDef beOnahole;

        public static ThingDef CaptureAnchor
        {
            get
            {
                if (captureAnchor == null) captureAnchor = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_ObeliskCaptureAnchor");
                return captureAnchor;
            }
        }

        public static HediffDef CapturedMarker
        {
            get
            {
                if (capturedMarker == null) capturedMarker = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_ObeliskCaptured");
                return capturedMarker;
            }
        }

        public static HediffDef Cumflation
        {
            get
            {
                if (cumflation == null) cumflation = DefDatabase<HediffDef>.GetNamedSilentFail("Cumpilation_Cumflation");
                return cumflation;
            }
        }

        public static JobDef BeOnahole
        {
            get
            {
                if (beOnahole == null) beOnahole = DefDatabase<JobDef>.GetNamedSilentFail("BeOnahole");
                return beOnahole;
            }
        }
    }

    public class Hediff_ObeliskCaptured : Hediff
    {
        public override bool Visible { get { return false; } }
    }

    internal static class ObeliskCaptureState
    {
        public static bool IsCaptured(Pawn pawn)
        {
            HediffDef marker;
            if (pawn == null || pawn.health == null) return false;
            marker = ObeliskDefCache.CapturedMarker;
            return marker != null && pawn.health.hediffSet.GetFirstHediffOfDef(marker) != null;
        }

        public static void AddMarker(Pawn pawn)
        {
            HediffDef marker;
            Hediff hediff;
            if (pawn == null || pawn.health == null) return;
            marker = ObeliskDefCache.CapturedMarker;
            if (marker == null) return;
            if (pawn.health.hediffSet.GetFirstHediffOfDef(marker) != null) return;
            hediff = HediffMaker.MakeHediff(marker, pawn);
            pawn.health.AddHediff(hediff);
        }

        public static void RemoveMarker(Pawn pawn)
        {
            HediffDef marker;
            Hediff hediff;
            if (pawn == null || pawn.health == null) return;
            marker = ObeliskDefCache.CapturedMarker;
            if (marker == null) return;
            hediff = pawn.health.hediffSet.GetFirstHediffOfDef(marker);
            if (hediff != null && pawn.health.hediffSet.hediffs.Contains(hediff)) pawn.health.RemoveHediff(hediff);
        }
    }

    internal static class ObeliskNeutralVisitorDiplomacy
    {
        // Pawns from neutral/allied non-player factions are registered for the whole
        // Obelisk session. This lets us suppress Vanilla's explicit member-captured
        // hostility callback even if it is raised after the initial bind call.
        private static readonly Dictionary<int, Faction> protectedPawns = new Dictionary<int, Faction>();
        private static Faction scopedFaction;
        private static int scopedDepth;

        public static bool RegisterIfNonHostileVisitor(Pawn pawn)
        {
            if (pawn == null || pawn.Faction == null || pawn.Faction == Faction.OfPlayer) return false;
            if (pawn.Faction.HostileTo(Faction.OfPlayer)) return false;
            protectedPawns[pawn.thingIDNumber] = pawn.Faction;
            return true;
        }

        public static void Unregister(Pawn pawn)
        {
            if (pawn == null) return;
            protectedPawns.Remove(pawn.thingIDNumber);
        }

        public static bool IsProtected(Pawn pawn)
        {
            Faction faction;
            if (pawn == null) return false;
            if (!protectedPawns.TryGetValue(pawn.thingIDNumber, out faction)) return false;
            return faction != null && faction != Faction.OfPlayer;
        }

        public static bool IsProtectedForFaction(Pawn pawn, Faction faction)
        {
            Faction stored;
            if (pawn == null || faction == null) return false;
            return protectedPawns.TryGetValue(pawn.thingIDNumber, out stored) && stored == faction;
        }

        public static void BeginBindScope(Pawn pawn)
        {
            Faction stored;
            if (pawn == null || !protectedPawns.TryGetValue(pawn.thingIDNumber, out stored) || stored == null) return;
            if (scopedDepth == 0) scopedFaction = stored;
            scopedDepth++;
        }

        public static void EndBindScope()
        {
            if (scopedDepth <= 0) return;
            scopedDepth--;
            if (scopedDepth == 0) scopedFaction = null;
        }

        public static bool ShouldBlockScopedGoodwill(Faction first, Faction second, int goodwillChange)
        {
            if (scopedDepth <= 0 || scopedFaction == null || goodwillChange >= 0) return false;
            if (first == null || second == null) return false;
            return (first == scopedFaction && second == Faction.OfPlayer) ||
                   (second == scopedFaction && first == Faction.OfPlayer);
        }
    }

    [StaticConstructorOnStartup]
    internal static class ObeliskOnaholeGuardBootstrap
    {
        private static bool logged;

        static ObeliskOnaholeGuardBootstrap()
        {
            try
            {
                Harmony harmony = new Harmony("rdf.rubberdollfactory.anomaly.obeliskcapture.v03c1b");
                int patched = 0;
                patched += PatchStaticPawnExtension(harmony, "RJW_Onahole.Utilities.GuestUtility", "ReduceCertainty", "SkipCapturedPawnExtensionPrefix");
                patched += PatchStaticPawnExtension(harmony, "RJW_Onahole.Extensions.PawnExt", "TryMakePrisoner", "SkipCapturedPawnExtensionPrefix");
                patched += PatchStaticPawnBoolFalse(harmony, "RJW_Onahole.Extensions.OnaholeExt", "IsFreeOnahole");
                patched += PatchStaticPawnBoolFalse(harmony, "RJW_Onahole.Extensions.OnaholeExt", "IsFreeOnaholeFast");
                patched += PatchUseOnaholeReservations(harmony);
                patched += PatchVanillaNeutralVisitorDiplomacy(harmony);
                Log.Message("[RDF Anomaly] v0.3c1f Obelisk capture guards installed; optional guard patches=" + patched + ".");
                logged = true;
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] v0.3c1f Obelisk guard bootstrap failed: " + ex);
            }
        }

        private static int PatchVanillaNeutralVisitorDiplomacy(Harmony harmony)
        {
            int patched = 0;
            try
            {
                MethodInfo captured = typeof(Faction).GetMethod("Notify_MemberCaptured", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null, new Type[] { typeof(Pawn), typeof(Faction) }, null);
                MethodInfo capturedPrefix = typeof(ObeliskOnaholeGuardBootstrap).GetMethod("NotifyMemberCapturedPrefix", BindingFlags.Static | BindingFlags.NonPublic);
                if (captured != null && capturedPrefix != null)
                {
                    harmony.Patch(captured, new HarmonyMethod(capturedPrefix), null, null);
                    patched++;
                }

                MethodInfo[] methods = typeof(Faction).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                MethodInfo goodwillPrefix = typeof(ObeliskOnaholeGuardBootstrap).GetMethod("TryAffectGoodwillPrefix", BindingFlags.Static | BindingFlags.NonPublic);
                if (goodwillPrefix != null)
                {
                    for (int i = 0; i < methods.Length; i++)
                    {
                        MethodInfo method = methods[i];
                        if (method == null || method.Name != "TryAffectGoodwillWith" || method.ReturnType != typeof(bool)) continue;
                        ParameterInfo[] p = method.GetParameters();
                        if (p.Length < 2 || p[0].ParameterType != typeof(Faction) || p[1].ParameterType != typeof(int)) continue;
                        harmony.Patch(method, new HarmonyMethod(goodwillPrefix), null, null);
                        patched++;
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Neutral-visitor diplomacy guard patch failed: " + ex.Message);
            }
            return patched;
        }

        private static bool NotifyMemberCapturedPrefix(Faction __instance, Pawn member, Faction violator)
        {
            if (member == null || violator != Faction.OfPlayer) return true;
            if (!ObeliskCaptureState.IsCaptured(member)) return true;
            if (!ObeliskNeutralVisitorDiplomacy.IsProtectedForFaction(member, __instance)) return true;
            Log.Message("[RDF Anomaly] Suppressed Obelisk capture hostility for non-hostile visitor " + member.LabelShort + " from " + (__instance == null ? "unknown faction" : __instance.Name) + ".");
            return false;
        }

        private static bool TryAffectGoodwillPrefix(Faction __instance, object[] __args, ref bool __result)
        {
            if (__args == null || __args.Length < 2) return true;
            Faction other = __args[0] as Faction;
            if (!(__args[1] is int)) return true;
            int change = (int)__args[1];
            if (!ObeliskNeutralVisitorDiplomacy.ShouldBlockScopedGoodwill(__instance, other, change)) return true;
            __result = false;
            Log.Message("[RDF Anomaly] Suppressed " + change + " goodwill from Obelisk binding/stripping of a non-hostile visitor.");
            return false;
        }

        private static int PatchStaticPawnExtension(Harmony harmony, string typeName, string methodName, string prefixName)
        {
            Type type = MimicOptionalTypeCache.Get(typeName);
            MethodInfo prefix;
            MethodInfo[] methods;
            int patched = 0;
            int i;
            if (type == null) return 0;
            prefix = typeof(ObeliskOnaholeGuardBootstrap).GetMethod(prefixName, BindingFlags.Static | BindingFlags.NonPublic);
            if (prefix == null) return 0;
            methods = type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            for (i = 0; i < methods.Length; i++)
            {
                MethodInfo method = methods[i];
                ParameterInfo[] parameters;
                if (method == null || method.Name != methodName) continue;
                parameters = method.GetParameters();
                if (parameters.Length < 1 || parameters[0].ParameterType != typeof(Pawn)) continue;
                harmony.Patch(method, new HarmonyMethod(prefix), null, null);
                patched++;
            }
            return patched;
        }

        // Used for Onahole extension methods whose first argument is the target Pawn.
        // During an Obelisk session this suppresses only the unwanted side effects:
        // ideology certainty loss and prisoner conversion. Stripping intentionally remains native.
        private static bool SkipCapturedPawnExtensionPrefix(object[] __args)
        {
            Pawn pawn;
            if (__args == null || __args.Length == 0) return true;
            pawn = __args[0] as Pawn;
            return !ObeliskCaptureState.IsCaptured(pawn);
        }

        private static int PatchStaticPawnBoolFalse(Harmony harmony, string typeName, string methodName)
        {
            Type type = MimicOptionalTypeCache.Get(typeName);
            MethodInfo prefix;
            MethodInfo[] methods;
            int patched = 0;
            int i;
            if (type == null) return 0;
            prefix = typeof(ObeliskOnaholeGuardBootstrap).GetMethod("CapturedPawnBoolFalsePrefix", BindingFlags.Static | BindingFlags.NonPublic);
            if (prefix == null) return 0;
            methods = type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            for (i = 0; i < methods.Length; i++)
            {
                MethodInfo method = methods[i];
                ParameterInfo[] parameters;
                if (method == null || method.Name != methodName || method.ReturnType != typeof(bool)) continue;
                parameters = method.GetParameters();
                if (parameters.Length < 1 || parameters[0].ParameterType != typeof(Pawn)) continue;
                harmony.Patch(method, new HarmonyMethod(prefix), null, null);
                patched++;
            }
            return patched;
        }

        // Hard exclusivity while captured: the Pawn is not a free Onahole target
        // for any external autonomous/manual user.  The internal BeOnahole machine
        // stimulation does not call this availability gate and continues normally.
        private static bool CapturedPawnBoolFalsePrefix(object[] __args, ref bool __result)
        {
            Pawn pawn;
            if (__args == null || __args.Length == 0) return true;
            pawn = __args[0] as Pawn;
            if (!ObeliskCaptureState.IsCaptured(pawn) && !GoldenPlugStatueUtility.IsStatue(pawn)) return true;
            __result = false;
            return false;
        }

        private static int PatchUseOnaholeReservations(Harmony harmony)
        {
            Type type = MimicOptionalTypeCache.Get("RJW_Onahole.Jobs.JobDriver_UseOnahole");
            MethodInfo target;
            MethodInfo prefix;
            if (type == null) return 0;
            target = type.GetMethod("TryMakePreToilReservations", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            prefix = typeof(ObeliskOnaholeGuardBootstrap).GetMethod("UseOnaholeReservationsPrefix", BindingFlags.Static | BindingFlags.NonPublic);
            if (target == null || prefix == null) return 0;
            harmony.Patch(target, new HarmonyMethod(prefix), null, null);
            return 1;
        }

        private static bool UseOnaholeReservationsPrefix(object __instance, ref bool __result)
        {
            JobDriver driver = __instance as JobDriver;
            Pawn target;
            if (driver == null || driver.job == null) return true;
            target = driver.job.GetTarget(TargetIndex.A).Thing as Pawn;
            if (!ObeliskCaptureState.IsCaptured(target) && !GoldenPlugStatueUtility.IsStatue(target)) return true;
            __result = false;
            return false;
        }

    }

    internal static class ObeliskCumflationUtility
    {
        private const string ObeliskFluidDefName = "RDF_ObeliskFluid";
        private const string ObeliskFluidLabel = "Obelisk Fluid";

        private static Type utilityType;
        private static Type fluidUtilityType;
        private static Type sexFluidType;
        private static MethodInfo getOrCreateMethod;
        private static MethodInfo determineSeverityMethod;
        private static MethodInfo storeSourceMethod;
        private static MethodInfo thoughtsMethod;
        private static MethodInfo overflowMethod;
        private static object obeliskFluidDef;
        private static bool resolved;
        private static bool warnedFluidFallback;

        private static void Resolve()
        {
            if (resolved) return;
            resolved = true;
            try
            {
                utilityType = MimicOptionalTypeCache.Get("Cumpilation.Cumflation.CumflationUtility");
                fluidUtilityType = MimicOptionalTypeCache.Get("Cumpilation.Common.FluidUtility");
                sexFluidType = MimicOptionalTypeCache.Get("rjw.SexFluidDef");
                if (utilityType != null)
                {
                    getOrCreateMethod = utilityType.GetMethod("GetOrCreateCumflationHediff", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(Pawn) }, null);
                    if (sexFluidType != null)
                    {
                        determineSeverityMethod = utilityType.GetMethod("DetermineCumflationSeverity", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(Pawn), typeof(float), sexFluidType }, null);
                    }
                    thoughtsMethod = utilityType.GetMethod("GiveCumflationThoughts", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(Pawn) }, null);
                    overflowMethod = utilityType.GetMethod("TryQueueOverflowingCumflation", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(Pawn) }, null);
                }
                if (fluidUtilityType != null && sexFluidType != null)
                {
                    storeSourceMethod = fluidUtilityType.GetMethod("StoreFluidSource", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(Hediff), typeof(Pawn), sexFluidType, typeof(float) }, null);
                }

                if (sexFluidType != null)
                {
                    obeliskFluidDef = FindDefByName(sexFluidType, ObeliskFluidDefName);
                    if (obeliskFluidDef == null)
                    {
                        // Defensive fallback for an incomplete conditional XML load.  The
                        // test build should normally resolve RDF_ObeliskFluid.
                        obeliskFluidDef = FindDefByName(sexFluidType, "Cum");
                        if (!warnedFluidFallback)
                        {
                            warnedFluidFallback = true;
                            Log.Warning("[RDF Anomaly] RDF_ObeliskFluid was not resolved; Cumpilation is temporarily falling back to normal Cum for the Obelisk session.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Obelisk fluid/Cumpilation reflection setup failed: " + ex.Message);
            }
        }

        public static bool AddNormalCum(Pawn pawn, float amountMl)
        {
            bool cumpilationApplied = false;
            bool menstruationInjected = false;
            Hediff hediff = null;
            float before = 0f;
            float addedSeverity = 0f;

            if (pawn == null || pawn.health == null || amountMl <= 0f) return false;
            Resolve();

            // Cumpilation owns the normal body-inflation Hediff/overlay.  The custom
            // RDF_ObeliskFluid is tagged CanCumflate, so it follows the same volume ->
            // severity path as ordinary cum instead of RDF inventing a second scale.
            if (getOrCreateMethod != null && determineSeverityMethod != null && obeliskFluidDef != null)
            {
                try
                {
                    object raw;
                    hediff = getOrCreateMethod.Invoke(null, new object[] { pawn }) as Hediff;
                    if (hediff != null)
                    {
                        before = Math.Max(0f, hediff.Severity);
                        raw = determineSeverityMethod.Invoke(null, new object[] { pawn, amountMl, obeliskFluidDef });
                        addedSeverity = raw == null ? 0f : Convert.ToSingle(raw);
                        if (addedSeverity > 0f)
                        {
                            hediff.Severity = before + addedSeverity;
                            if (storeSourceMethod != null)
                            {
                                // The Obelisk is a building, not a Pawn fluid donor. Null is
                                // therefore the correct source identity; the SexFluidDef still
                                // records the actual fluid type/volume for Cumpilation.
                                storeSourceMethod.Invoke(null, new object[] { hediff, null, obeliskFluidDef, amountMl });
                            }
                            if (hediff.Severity >= 0.6f && thoughtsMethod != null) thoughtsMethod.Invoke(null, new object[] { pawn });
                            if (before <= 1.01f && hediff.Severity > 1.01f && overflowMethod != null) overflowMethod.Invoke(null, new object[] { pawn });
                            cumpilationApplied = true;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Log.Warning("[RDF Anomaly] Obelisk +1000 ml Cumpilation step failed for " + pawn.LabelShort + ": " + ex.Message);
                }
            }

            // RJW Menstruation owns the visible womb-fluid storage/uterus-fill overlay.
            // This is intentionally a second write of the SAME 1000 ml event into that
            // mod's storage backend, not another gameplay dose.
            menstruationInjected = TryInjectMenstruationFluid(pawn, amountMl);

            if (pawn.Drawer != null && pawn.Drawer.renderer != null) pawn.Drawer.renderer.SetAllGraphicsDirty();
            if (cumpilationApplied || menstruationInjected)
            {
                Log.Message("[RDF Anomaly] Obelisk hourly fluid step for " + pawn.LabelShort + ": " + amountMl.ToString("0") + " ml, Cumpilation=" + cumpilationApplied + ", WombStorage=" + menstruationInjected + ".");
            }
            return cumpilationApplied || menstruationInjected;
        }

        private static bool TryInjectMenstruationFluid(Pawn pawn, float amountMl)
        {
            try
            {
                Type menstruationUtility = MimicOptionalTypeCache.Get("RJW_Menstruation.MenstruationUtility");
                MethodInfo getFirst;
                object comp;
                Type compType;
                MethodInfo cumIn;
                ThingDef filthDef;

                if (menstruationUtility == null) return false;
                getFirst = menstruationUtility.GetMethod("GetFirstMenstruationComp", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(Pawn) }, null);
                if (getFirst == null) return false;
                comp = getFirst.Invoke(null, new object[] { pawn });
                if (comp == null) return false;

                compType = comp.GetType();
                cumIn = compType.GetMethod("CumIn", BindingFlags.Public | BindingFlags.Instance, null,
                    new Type[] { typeof(Pawn), typeof(float), typeof(string), typeof(float), typeof(ThingDef) }, null);
                if (cumIn == null) return false;

                filthDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_ObeliskFluidFilth");
                // Use the native non-cum fluid overload so the Obelisk cannot create
                // fertility/pregnancy side effects or a fake semen-donor Pawn. The native
                // RJW Menstruation storage still drives its womb fill overlay.
                cumIn.Invoke(comp, new object[] { null, amountMl, ObeliskFluidLabel, 0f, filthDef });

                // Give the stored fluid a pale creamy tint while leaving the texture/
                // fill-level selection entirely to RJW Menstruation.
                MethodInfo getNotCum = compType.GetMethod("GetNotCum", BindingFlags.Public | BindingFlags.Instance, null, new Type[] { typeof(string) }, null);
                object storedFluid = getNotCum == null ? null : getNotCum.Invoke(comp, new object[] { ObeliskFluidLabel });
                if (storedFluid != null)
                {
                    PropertyInfo colorProp = storedFluid.GetType().GetProperty("Color", BindingFlags.Public | BindingFlags.Instance);
                    if (colorProp != null && colorProp.CanWrite)
                    {
                        colorProp.SetValue(storedFluid, new Color(0.94f, 0.89f, 0.82f, 1f), null);
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] RJW Menstruation Obelisk-fluid bridge failed for " + pawn.LabelShort + ": " + ex.Message);
                return false;
            }
        }

        private static object FindDefByName(Type defType, string defName)
        {
            try
            {
                Type dbType;
                MethodInfo getNamed;
                if (defType == null) return null;
                dbType = typeof(DefDatabase<>).MakeGenericType(defType);
                getNamed = dbType.GetMethod("GetNamedSilentFail", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(string) }, null);
                return getNamed == null ? null : getNamed.Invoke(null, new object[] { defName });
            }
            catch { return null; }
        }
    }

    internal static class ObeliskCaptureRenderRegistry
    {
        private static readonly Dictionary<int, Pawn> pawnByAnchor = new Dictionary<int, Pawn>();

        public static void Register(Thing anchor, Pawn pawn)
        {
            if (anchor == null || pawn == null) return;
            pawnByAnchor[anchor.thingIDNumber] = pawn;
        }

        public static void Unregister(Thing anchor)
        {
            if (anchor == null) return;
            pawnByAnchor.Remove(anchor.thingIDNumber);
        }

        public static bool TryGetPawn(Thing anchor, out Pawn pawn)
        {
            pawn = null;
            if (anchor == null) return false;
            return pawnByAnchor.TryGetValue(anchor.thingIDNumber, out pawn) && pawn != null;
        }
    }

    internal static class ObeliskNativeOnaholeUtility
    {
        private static MethodInfo stripSafeMethod;
        private static bool resolvedStrip;

        private static void ResolveStripSafe()
        {
            if (resolvedStrip) return;
            resolvedStrip = true;
            Type pawnExt = MimicOptionalTypeCache.Get("RJW_Onahole.Extensions.PawnExt");
            if (pawnExt == null) return;
            MethodInfo[] methods = pawnExt.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo method = methods[i];
                if (method == null || method.Name != "StripSafe") continue;
                ParameterInfo[] parameters = method.GetParameters();
                if (parameters.Length == 1 && parameters[0].ParameterType == typeof(Pawn))
                {
                    stripSafeMethod = method;
                    return;
                }
            }
        }

        public static void StripUsingOnahole(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || !pawn.Spawned) return;
            ResolveStripSafe();
            try
            {
                if (stripSafeMethod != null)
                {
                    stripSafeMethod.Invoke(null, new object[] { pawn });
                    return;
                }
                Log.Warning("[RDF Anomaly] Onahole StripSafe could not be resolved for " + pawn.LabelShort + "; capture continues without forced stripping.");
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Native Onahole strip failed for " + pawn.LabelShort + ": " + ex.Message);
            }
        }
    }

    [StaticConstructorOnStartup]

    internal static class ObeliskCaptureRenderAssets
    {
        private const int ChannelFrameCount = 16;
        private const int MouthFrameCount = 8;
        private const int FrameTicks = 8;

        private static Graphic restraintsGraphic;
        private static Graphic lowerEntryTentacleGraphic;
        private static Graphic[] channelFrames;
        private static Graphic[] mouthFrames;

        // First clean positioning pass.  The restraint uses the same 2-cell visual
        // scale as Onahole's standing Metal Frame, while the channel is a body overlay.
        private static readonly Vector2 RestraintsSize = new Vector2(1.12f, 1.18f);
        private static readonly Vector2 ChannelSize = new Vector2(0.44f, 0.64f);
        private static readonly Vector2 MouthSize = new Vector2(0.21f, 0.21f);
        private static readonly Vector2 LowerTentacleSize = new Vector2(0.20f, 0.40f);

        private static void Ensure()
        {
            if (restraintsGraphic == null)
                restraintsGraphic = GraphicDatabase.Get<Graphic_Single>("RDF/Anomaly/Obelisk/Capture/ObeliskRestraints_User", ShaderDatabase.Cutout, RestraintsSize, Color.white, 0);
            if (lowerEntryTentacleGraphic == null)
                lowerEntryTentacleGraphic = GraphicDatabase.Get<Graphic_Single>("RDF/Anomaly/Obelisk/Capture/ObeliskLowerEntryTentacle", ShaderDatabase.Transparent, LowerTentacleSize, Color.white, 0);
            if (channelFrames == null)
            {
                channelFrames = new Graphic[ChannelFrameCount];
                for (int i = 0; i < ChannelFrameCount; i++)
                    channelFrames[i] = GraphicDatabase.Get<Graphic_Single>("RDF/Anomaly/Obelisk/Capture/ObeliskChannel_" + i.ToString("00"), ShaderDatabase.Transparent, ChannelSize, Color.white, 0);
            }
            if (mouthFrames == null)
            {
                mouthFrames = new Graphic[MouthFrameCount];
                for (int i = 0; i < MouthFrameCount; i++)
                    mouthFrames[i] = GraphicDatabase.Get<Graphic_Single>("RDF/Anomaly/Obelisk/Capture/ObeliskMouthRing_" + i.ToString("00"), ShaderDatabase.Transparent, MouthSize, Color.white, 0);
            }
        }

        private static int Phase(Pawn pawn)
        {
            int seed = pawn == null ? 0 : pawn.thingIDNumber;
            int phase = ((Find.TickManager.TicksGame / FrameTicks) + (seed & 3)) % (ChannelFrameCount + MouthFrameCount);
            if (phase < 0) phase += ChannelFrameCount + MouthFrameCount;
            return phase;
        }

        public static void DrawBodyCapture(Pawn pawn, Thing sourceThing)
        {
            if (pawn == null || sourceThing == null || pawn.Destroyed || !pawn.Spawned) return;
            Ensure();
            Vector3 basePos = pawn.DrawPos;
            int phase = Phase(pawn);
            int channelFrame = phase < ChannelFrameCount ? phase : ChannelFrameCount - 1;

            // The four-arm holder is physically behind the pawn. Its vertical placement
            // intentionally mirrors Onahole Metal Frame's +0.5 cell draw offset.
            if (restraintsGraphic != null)
            {
                Vector3 pos = basePos;
                // c1e: keep the authored four-arm restraint immediately behind the Pawn
                // instead of on the low bed/ground altitude.  This preserves correct
                // occlusion while making the shoulder/hip arms visible around large body
                // and Sized Apparel silhouettes.  Position is visual-only; native Metal
                // Frame chain anchors still own the actual suspension geometry.
                pos.z += 0.10f;
                // v0.4a0r1: the c1e 0.012 altitude gap was not enough to keep the
                // large authored holder behind every pawn/body render layer.  Reuse
                // the already user-approved rear altitude basis of the lower entry
                // tentacle so the entire holder is unambiguously behind the pawn.
                // Keep the approved c1e size and z alignment unchanged.
                pos.y = sourceThing.DrawPos.y - 0.09f;
                restraintsGraphic.Draw(pos, Rot4.North, sourceThing, 0f);
            }

            // Dedicated lower glossy tentacle.  It is a render-only element and ends
            // under the body/channel overlay; no anatomy/damage gameplay is attached.
            if (lowerEntryTentacleGraphic != null)
            {
                Vector3 pos = basePos;
                pos.z -= 0.20f;
                // This entry tentacle should disappear behind the pawn instead of sitting
                // over the body.  Put it clearly below pawn altitude.
                pos.y = sourceThing.DrawPos.y - 0.09f;
                lowerEntryTentacleGraphic.Draw(pos, Rot4.North, sourceThing, 0f);
            }

            // User-authored 16-frame channel sheet is intentionally ABOVE the pawn.
            if (channelFrames != null && channelFrame >= 0 && channelFrame < channelFrames.Length && channelFrames[channelFrame] != null)
            {
                Vector3 pos = basePos;
                pos.z += 0.075f;
                pos.y = basePos.y + 0.070f;
                channelFrames[channelFrame].Draw(pos, Rot4.North, sourceThing, 0f);
            }

            // If NL Facial Animation is available, the ring is drawn from its own
            // DrawGraphics hook at the live mouth anchor.  Only use this fallback when
            // that integration was not resolved at startup.
            if (!ObeliskNLFacialMouthAnchor.IntegrationActive)
            {
                Vector3 approximateMouth = basePos;
                approximateMouth.z += 0.53f;
                approximateMouth.y = basePos.y + 0.090f;
                DrawMouthRingAt(pawn, approximateMouth, sourceThing);
            }
        }

        public static void DrawMouthRingAt(Pawn pawn, Vector3 mouthAnchor, Thing sourceThing)
        {
            if (pawn == null || sourceThing == null) return;
            Ensure();
            int phase = Phase(pawn);
            int frame = phase < ChannelFrameCount ? 0 : Mathf.Clamp(phase - ChannelFrameCount, 0, MouthFrameCount - 1);
            if (mouthFrames == null || frame < 0 || frame >= mouthFrames.Length || mouthFrames[frame] == null) return;

            Vector3 pos = mouthAnchor;
            // In the 444x444 source frames the ring center lies ~78 px below the image
            // center. Compensate so the actual ring opening, not the canvas midpoint,
            // lands on the NL Facial Animation mouth coordinate.
            // NL Facial Animation already gives a live mouth anchor; keep only a tiny
            // sprite compensation so the ring opening lands directly on the mouth.
            pos.z -= 0.040f;
            pos.y += 0.010f;
            mouthFrames[frame].Draw(pos, Rot4.North, sourceThing, 0f);
        }
    }

    public class CompProperties_ObeliskCaptureRender : CompProperties
    {
        public CompProperties_ObeliskCaptureRender()
        {
            compClass = typeof(CompObeliskCaptureRender);
        }
    }

    public class CompObeliskCaptureRender : ThingComp
    {
        public override void PostDraw()
        {
            base.PostDraw();
            Pawn pawn;
            if (parent == null || !ObeliskCaptureRenderRegistry.TryGetPawn(parent, out pawn)) return;
            ObeliskCaptureRenderAssets.DrawBodyCapture(pawn, parent);
        }
    }

    // Exact NL Facial Animation mouth-anchor bridge.  No NL DLL is referenced by the
    // compiler or redistributed.  At runtime, when NL FA is present, patch its own
    // DrawFaceGraphicsComp.DrawGraphics and use the headOrigin/quaternion that NL FA is
    // actually rendering.  The current mouthOffset is read/captured by reflection.
    [StaticConstructorOnStartup]
    internal static class ObeliskNLFacialMouthAnchor
    {
        private static readonly Dictionary<int, Vector3> controllerMouthOffsets = new Dictionary<int, Vector3>();
        private static bool integrationActive;
        private static int headOriginArgIndex = -1;
        private static int quaternionArgIndex = -1;
        private static int portraitArgIndex = -1;
        private static FieldInfo drawCompMouthOffsetField;
        private static PropertyInfo drawCompMouthOffsetProperty;

        public static bool IntegrationActive { get { return integrationActive; } }

        static ObeliskNLFacialMouthAnchor()
        {
            try
            {
                Type drawType = MimicOptionalTypeCache.Get("FacialAnimation.DrawFaceGraphicsComp");
                if (drawType == null) return;
                MethodInfo draw = drawType.GetMethod("DrawGraphics", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (draw == null) return;

                ParameterInfo[] p = draw.GetParameters();
                for (int i = 0; i < p.Length; i++)
                {
                    if (p[i].ParameterType == typeof(Vector3) && (p[i].Name == "headOrigin" || headOriginArgIndex < 0)) headOriginArgIndex = i;
                    if (p[i].ParameterType == typeof(Quaternion) && quaternionArgIndex < 0) quaternionArgIndex = i;
                    if (p[i].ParameterType == typeof(bool) && p[i].Name == "portrait") portraitArgIndex = i;
                }
                drawCompMouthOffsetField = drawType.GetField("mouthOffset", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                drawCompMouthOffsetProperty = drawType.GetProperty("mouthOffset", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                Harmony harmony = new Harmony("rdf.rubberdollfactory.anomaly.obelisk.nlfa.mouth.v03c1a");
                MethodInfo postfix = typeof(ObeliskNLFacialMouthAnchor).GetMethod("DrawGraphicsPostfix", BindingFlags.Static | BindingFlags.NonPublic);
                HarmonyMethod hm = new HarmonyMethod(postfix);
                hm.priority = Priority.Last;
                harmony.Patch(draw, null, hm);

                Type mouthType = MimicOptionalTypeCache.Get("FacialAnimation.MouthControllerComp");
                int offsetPatches = 0;
                if (mouthType != null)
                {
                    MethodInfo offsetPostfix = typeof(ObeliskNLFacialMouthAnchor).GetMethod("MouthOffsetPostfix", BindingFlags.Static | BindingFlags.NonPublic);
                    MethodInfo[] methods = mouthType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                    for (int i = 0; i < methods.Length; i++)
                    {
                        MethodInfo m = methods[i];
                        if (m == null || m.ReturnType != typeof(Vector3)) continue;
                        if (m.Name.IndexOf("GetOffset", StringComparison.OrdinalIgnoreCase) < 0) continue;
                        try
                        {
                            HarmonyMethod om = new HarmonyMethod(offsetPostfix);
                            om.priority = Priority.Last;
                            harmony.Patch(m, null, om);
                            offsetPatches++;
                        }
                        catch { }
                    }
                }

                integrationActive = headOriginArgIndex >= 0 && quaternionArgIndex >= 0;
                Log.Message("[RDF Anomaly] v0.3c1b NL Facial Animation mouth anchor: active=" + integrationActive + ", mouth-offset hooks=" + offsetPatches + ".");
            }
            catch (Exception ex)
            {
                integrationActive = false;
                Log.Warning("[RDF Anomaly] v0.3c1b NL Facial Animation mouth-anchor setup failed: " + ex.Message);
            }
        }

        private static Pawn PawnFromComp(object instance)
        {
            ThingComp comp = instance as ThingComp;
            return comp == null ? null : comp.parent as Pawn;
        }

        private static void MouthOffsetPostfix(object __instance, ref Vector3 __result)
        {
            Pawn pawn = PawnFromComp(__instance);
            if (!ObeliskCaptureState.IsCaptured(pawn)) return;
            if (__result.sqrMagnitude > 1f) return;
            controllerMouthOffsets[pawn.thingIDNumber] = __result;
        }

        private static bool TryReadDrawCompMouthOffset(object instance, out Vector3 offset)
        {
            offset = Vector3.zero;
            try
            {
                object raw = null;
                if (drawCompMouthOffsetField != null) raw = drawCompMouthOffsetField.GetValue(instance);
                else if (drawCompMouthOffsetProperty != null && drawCompMouthOffsetProperty.CanRead) raw = drawCompMouthOffsetProperty.GetValue(instance, null);
                if (raw is Vector3)
                {
                    offset = (Vector3)raw;
                    return offset.sqrMagnitude <= 1f;
                }
                if (raw is Vector2)
                {
                    Vector2 v = (Vector2)raw;
                    offset = new Vector3(v.x, 0f, v.y);
                    return offset.sqrMagnitude <= 1f;
                }
            }
            catch { }
            return false;
        }

        private static void DrawGraphicsPostfix(object __instance, object[] __args)
        {
            Pawn pawn = PawnFromComp(__instance);
            if (!ObeliskCaptureState.IsCaptured(pawn) || __args == null) return;
            if (portraitArgIndex >= 0 && portraitArgIndex < __args.Length && __args[portraitArgIndex] is bool && (bool)__args[portraitArgIndex]) return;
            if (headOriginArgIndex < 0 || quaternionArgIndex < 0 || headOriginArgIndex >= __args.Length || quaternionArgIndex >= __args.Length) return;
            if (!(__args[headOriginArgIndex] is Vector3) || !(__args[quaternionArgIndex] is Quaternion)) return;

            Vector3 headOrigin = (Vector3)__args[headOriginArgIndex];
            Quaternion quaternion = (Quaternion)__args[quaternionArgIndex];
            Vector3 localOffset;
            if (!TryReadDrawCompMouthOffset(__instance, out localOffset))
            {
                if (!controllerMouthOffsets.TryGetValue(pawn.thingIDNumber, out localOffset))
                {
                    // Only a fallback for the very first frame before NL FA reports its
                    // mouth controller offset.  South-facing mouth sits just below head center.
                    localOffset = new Vector3(0f, 0f, -0.11f);
                }
            }
            Vector3 mouth = headOrigin + quaternion * localOffset;
            ObeliskCaptureRenderAssets.DrawMouthRingAt(pawn, mouth, pawn);
        }
    }

    // Manual Harmony installation is used here because the RDF assembly intentionally
    // does not call PatchAll().  These hooks run AFTER Onahole's graphics patch so its
    // bed angle cannot turn the captured pawn horizontal again.
    // v0.3c1b intentionally does NOT override Pawn posture, BodyAngle or render-node
    // visibility.  The Onahole Metal Frame path already provides South rotation and a
    // zero-degree body angle when no CompForceRotation is present.  This avoids fighting
    // the native render tree and, importantly, avoids hiding Sized Apparel body nodes.
    [StaticConstructorOnStartup]
    internal static class ObeliskCaptureStandingRenderBootstrap
    {
        static ObeliskCaptureStandingRenderBootstrap()
        {
            Log.Message("[RDF Anomaly] v0.4a0r1 Obelisk rear-holder hotfix: authored four-arm restraint forced behind pawn; c1e size/alignment preserved.");
        }
    }

    public class ObeliskCaptureSession : IExposable
    {
        public Pawn pawn;
        public Thing anchor;
        public Building_Bed originalOwnedBed;
        public int startTick;
        public int releaseTick;
        public int minEndTick;
        public int nextFluidTick;
        public float startRest;
        public bool sleepless;
        public bool fullActivation;

        public void ExposeData()
        {
            Scribe_References.Look(ref pawn, "pawn");
            Scribe_References.Look(ref anchor, "anchor");
            Scribe_References.Look(ref originalOwnedBed, "originalOwnedBed");
            Scribe_Values.Look(ref startTick, "startTick", 0);
            Scribe_Values.Look(ref releaseTick, "releaseTick", 0);
            Scribe_Values.Look(ref minEndTick, "minEndTick", 0);
            Scribe_Values.Look(ref nextFluidTick, "nextFluidTick", 0);
            Scribe_Values.Look(ref startRest, "startRest", 0f);
            Scribe_Values.Look(ref sleepless, "sleepless", false);
            Scribe_Values.Look(ref fullActivation, "fullActivation", false);
        }
    }

    public class CompObelisk_LivingLatex : CompObelisk
    {
        // Preserve the vanilla Obelisk lifecycle/gizmos without adding the vanilla
        // random interaction-effect roll during routine study/suppression. The dev
        // gizmo still calls TriggerInteractionEffect directly.
        protected override float InteractionEffectChanceMTBDays { get { return float.PositiveInfinity; } }

        public override void TriggerInteractionEffect(Pawn interactor, bool triggeredByPlayer = false)
        {
            if (interactor == null || parent == null || parent.Destroyed) return;
            CompLivingLatexObeliskCapture capture = parent.TryGetComp<CompLivingLatexObeliskCapture>();
            if (capture != null && capture.TriggerInteractionCapture(interactor))
                lastInteractionEffectTick = Find.TickManager != null ? Find.TickManager.TicksGame : lastInteractionEffectTick;
        }
    }

    public class CompProperties_LivingLatexObeliskCapture : CompProperties
    {
        public CompProperties_LivingLatexObeliskCapture()
        {
            compClass = typeof(CompLivingLatexObeliskCapture);
        }
    }

    [StaticConstructorOnStartup]

    public class CompLivingLatexObeliskCapture : ThingComp
    {
        private const int TicksPerHour = 2500;
        private const int MinNormalTicks = TicksPerHour;
        private const int MinFullTicks = TicksPerHour * 6;
        private const int MaxSessionTicks = TicksPerHour * 12;
        private const float CumPerHourMl = 1000f;
        private const int LogicInterval = 60;
        private const int MidMinCaptureDelay = TicksPerHour * 6;
        private const int MidMaxCaptureDelay = TicksPerHour * 12;
        private const int HighMinCaptureDelay = TicksPerHour * 2;
        private const int HighMaxCaptureDelay = TicksPerHour * 5;

        private List<ObeliskCaptureSession> sessions = new List<ObeliskCaptureSession>();
        private int nextLogicTick;
        private int nextCaptureTick;
        private int lastActivityTier = -1;
        private bool fullActivationTriggered;
        private bool waitingToVanishAfterFullActivation;

        private ThingComp activityComp;
        private MemberInfo activityMember;
        private MemberInfo activityWriteMember;
        private MethodInfo activityWriteMethod;
        private bool activityReaderResolved;
        private bool activityWriterResolved;
        private bool activityReaderFailureLogged;
        private bool activityWriterFailureLogged;

        private static Graphic activeGraphic;
        private static Graphic damagedGraphic;

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Collections.Look(ref sessions, "rdfLivingLatexObeliskSessions", LookMode.Deep);
            Scribe_Values.Look(ref nextLogicTick, "rdfLivingLatexObeliskNextLogicTick", 0);
            Scribe_Values.Look(ref nextCaptureTick, "rdfLivingLatexObeliskNextCaptureTick", 0);
            Scribe_Values.Look(ref lastActivityTier, "rdfLivingLatexObeliskLastActivityTier", -1);
            Scribe_Values.Look(ref fullActivationTriggered, "rdfLivingLatexObeliskFullTriggered", false);
            Scribe_Values.Look(ref waitingToVanishAfterFullActivation, "rdfLivingLatexObeliskWaitingToVanish", false);
            if (sessions == null) sessions = new List<ObeliskCaptureSession>();
            activityReaderResolved = false;
            activityWriterResolved = false;
            activityComp = null;
            activityMember = null;
            activityWriteMember = null;
            activityWriteMethod = null;
        }

        public override void CompTick()
        {
            int now;
            base.CompTick();
            if (parent == null || parent.Destroyed || parent.Map == null) return;
            now = Find.TickManager.TicksGame;
            if (now < nextLogicTick) return;
            nextLogicTick = now + LogicInterval;
            TickSessions(now);
            if (parent == null || parent.Destroyed || parent.Map == null) return;
            TickActivity(now);
        }

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            int i;
            base.PostDeSpawn(map, mode);
            if (sessions == null) return;
            for (i = sessions.Count - 1; i >= 0; i--) CleanupSession(sessions[i], false);
            sessions.Clear();
        }

        public bool TriggerInteractionCapture(Pawn pawn)
        {
            if (pawn == null || parent == null || parent.Destroyed || parent.Map == null) return false;
            if (!IsEligible(pawn)) return false;
            return StartCapture(pawn, false);
        }

        public override string CompInspectStringExtra()
        {
            float activity = 0f;
            string value;
            string stage;
            CompStudyUnlocks study = parent == null ? null : parent.TryGetComp<CompStudyUnlocks>();
            int progress = study == null ? 0 : study.Progress;
            value = TryReadActivity(out activity) ? (activity * 100f).ToString("0") + "%" : "unresolved";
            stage = ActivityStageLabel(activity);
            return "RDF_LivingLatexObelisk_Activity".Translate(value, stage) + "\n"
                + "RDF_LivingLatexObelisk_StudyProgress".Translate(progress, 30) + "\n"
                + "RDF_LivingLatexObelisk_ActiveCaptures".Translate(sessions == null ? 0 : sessions.Count) + "\n"
                + "RDF_LivingLatexObelisk_CaptureRules".Translate();
        }

        public override void PostDraw()
        {
            float activity;
            Graphic overlay = null;
            Vector3 pos;
            base.PostDraw();
            if (parent == null || parent.Destroyed) return;
            EnsureStateGraphics();
            if (parent.HitPoints > 0 && parent.MaxHitPoints > 0 && parent.HitPoints <= parent.MaxHitPoints * 0.45f) overlay = damagedGraphic;
            else if (TryReadActivity(out activity) && activity >= 0.60f) overlay = activeGraphic;
            if (overlay == null) return;
            pos = parent.DrawPos;
            pos.z += 0.30f;
            pos.y += 0.003f;
            overlay.Draw(pos, parent.Rotation, parent, 0f);
        }

        private static void EnsureStateGraphics()
        {
            if (activeGraphic == null)
                activeGraphic = GraphicDatabase.Get<Graphic_Single>("RDF/Anomaly/Obelisk/LivingLatexObelisk_Active", ShaderDatabase.Cutout, new Vector2(5f, 5f), Color.white, 0);
            if (damagedGraphic == null)
                damagedGraphic = GraphicDatabase.Get<Graphic_Single>("RDF/Anomaly/Obelisk/LivingLatexObelisk_Damaged", ShaderDatabase.Cutout, new Vector2(5f, 5f), Color.white, 0);
        }

        private void TickActivity(int now)
        {
            float activity;
            int tier;
            if (fullActivationTriggered)
            {
                // The Vanilla Obelisk activity worker normally owns the type-specific
                // catastrophe at 100%.  Our custom full-map capture replaces that effect,
                // so hold CompActivity just below its terminal worker threshold until the
                // full activation sessions finish and this Obelisk vanishes.
                if (TryReadActivity(out activity) && activity >= 0.995f) TryWriteActivity(0.99f);
                if (waitingToVanishAfterFullActivation && (sessions == null || sessions.Count == 0))
                {
                    waitingToVanishAfterFullActivation = false;
                    if (parent != null && !parent.Destroyed) parent.Destroy(DestroyMode.Vanish);
                }
                return;
            }
            if (!TryReadActivity(out activity)) return;
            if (activity >= 0.999f)
            {
                TriggerFullActivation();
                return;
            }
            tier = ActivityTier(activity);
            if (tier != lastActivityTier)
            {
                lastActivityTier = tier;
                nextCaptureTick = 0;
            }
            if (tier <= 0)
            {
                nextCaptureTick = 0;
                return;
            }
            if (nextCaptureTick <= 0) ScheduleNextCapture(now, tier);
            if (now < nextCaptureTick) return;
            TryCaptureRandom(false);
            ScheduleNextCapture(now, tier);
        }

        private void ScheduleNextCapture(int now, int tier)
        {
            if (tier == 1) nextCaptureTick = now + Rand.RangeInclusive(MidMinCaptureDelay, MidMaxCaptureDelay);
            else if (tier >= 2) nextCaptureTick = now + Rand.RangeInclusive(HighMinCaptureDelay, HighMaxCaptureDelay);
            else nextCaptureTick = 0;
        }

        private int ActivityTier(float activity)
        {
            if (activity >= 0.80f && activity < 1f) return 2;
            if (activity >= 0.60f) return 1;
            return 0;
        }

        private string ActivityStageLabel(float activity)
        {
            if (activity >= 0.999f) return "full activation";
            if (activity >= 0.80f) return "high capture frequency";
            if (activity >= 0.60f) return "occasional capture";
            return "no capture";
        }

        private bool TryCaptureRandom(bool fullActivation)
        {
            List<Pawn> candidates;
            IReadOnlyList<Pawn> all;
            int i;
            if (parent == null || parent.Map == null) return false;
            candidates = new List<Pawn>();
            all = parent.Map.mapPawns.AllPawnsSpawned;
            for (i = 0; i < all.Count; i++)
            {
                Pawn pawn = all[i];
                if (IsEligible(pawn)) candidates.Add(pawn);
            }
            if (candidates.Count == 0) return false;
            return StartCapture(candidates[Rand.Range(0, candidates.Count)], fullActivation);
        }

        private bool IsEligible(Pawn pawn)
        {
            JobDef beOnahole;
            if (pawn == null || pawn.Dead || !pawn.Spawned || pawn.Map != parent.Map || pawn.jobs == null) return false;
            if (pawn.RaceProps == null || !pawn.RaceProps.Humanlike) return false;
            if ((pawn.DevelopmentalStage & DevelopmentalStage.Adult) == 0) return false;
            if (ObeliskCaptureState.IsCaptured(pawn)) return false;
            beOnahole = ObeliskDefCache.BeOnahole;
            if (beOnahole != null && pawn.CurJobDef == beOnahole) return false;
            return true;
        }

        private bool IsSleeplessPawn(Pawn pawn, Need_Rest rest)
        {
            int i;
            StatDef restFallRateFactor;
            if (rest == null) return true;
            if (pawn == null) return false;

            // Explicit RDF + vanilla/commonly-used sleepless gene names.  This is
            // intentionally a soft lookup and does not create a Biotech dependency.
            if (ModsConfig.BiotechActive && pawn.genes != null && pawn.genes.GenesListForReading != null)
            {
                for (i = 0; i < pawn.genes.GenesListForReading.Count; i++)
                {
                    Gene gene = pawn.genes.GenesListForReading[i];
                    string name;
                    if (gene == null || !gene.Active || gene.def == null) continue;
                    name = gene.def.defName;
                    if (name == "RDF_Gene_SleeplessDoll" || name == "NeverSleep") return true;
                }
            }

            // Generic fallback for mods that keep the Rest need visible but set its
            // fall-rate factor to zero instead of removing the need entirely.
            restFallRateFactor = DefDatabase<StatDef>.GetNamedSilentFail("RestFallRateFactor");
            if (restFallRateFactor != null)
            {
                try
                {
                    if (pawn.GetStatValue(restFallRateFactor, true) <= 0.001f) return true;
                }
                catch { }
            }
            return false;
        }

        private bool StartCapture(Pawn pawn, bool fullActivation)
        {
            ThingDef anchorDef;
            JobDef beOnahole;
            Thing anchor;
            Building_Bed bed;
            ObeliskCaptureSession record;
            Need_Rest rest;
            int now;
            int minimum;
            int duration;
            float startRest;
            IntVec3 cell;
            Map map;

            if (!IsEligible(pawn)) return false;
            anchorDef = ObeliskDefCache.CaptureAnchor;
            beOnahole = ObeliskDefCache.BeOnahole;
            if (anchorDef == null || beOnahole == null)
            {
                Log.Warning("[RDF Anomaly] Living Latex Obelisk capture requires the Mod-Basis Onahole integration; RDF_ObeliskCaptureAnchor or BeOnahole is missing.");
                return false;
            }

            map = pawn.Map;
            cell = pawn.Position;
            now = Find.TickManager.TicksGame;
            rest = pawn.needs == null ? null : pawn.needs.TryGetNeed<Need_Rest>();
            startRest = rest == null ? 0f : Mathf.Clamp01(rest.CurLevelPercentage);
            minimum = fullActivation ? MinFullTicks : MinNormalTicks;
            bool sleepless = IsSleeplessPawn(pawn, rest);
            duration = sleepless ? MaxSessionTicks : Mathf.Clamp(Mathf.RoundToInt(startRest * MaxSessionTicks), minimum, MaxSessionTicks);

            record = new ObeliskCaptureSession();
            record.pawn = pawn;
            record.originalOwnedBed = pawn.ownership == null ? null : pawn.ownership.OwnedBed;
            record.startTick = now;
            record.releaseTick = now + duration;
            record.minEndTick = now + minimum;
            record.nextFluidTick = now + TicksPerHour;
            record.startRest = startRest;
            record.sleepless = sleepless;
            record.fullActivation = fullActivation;

            // The marker is applied BEFORE native TuckIntoBed. The guard suppresses
            // prisoner conversion/certainty loss only. Stripping deliberately follows
            // Onahole's native StripSafe path for this capture.
            ObeliskCaptureState.AddMarker(pawn);
            bool protectNeutralVisitor = ObeliskNeutralVisitorDiplomacy.RegisterIfNonHostileVisitor(pawn);

            try
            {
                if (protectNeutralVisitor) ObeliskNeutralVisitorDiplomacy.BeginBindScope(pawn);
                anchor = ThingMaker.MakeThing(anchorDef);
                GenSpawn.Spawn(anchor, cell, map, Rot4.North, WipeMode.VanishOrMoveAside);
                record.anchor = anchor;
                MimicSessionOnaholeUtility.LockExternalUse(anchor);
                bed = anchor as Building_Bed;
                if (bed == null) throw new InvalidOperationException("RDF_ObeliskCaptureAnchor is not a Building_Bed.");

                // The anchor is spawned on the Pawn's CURRENT cell.  Do not assign
                // pawn.Position here: the Obelisk never teleports or relocates its victim.
                RestUtility.TuckIntoBed(bed, pawn, pawn, false);
                if (pawn.CurJobDef == null || pawn.CurJobDef.defName != beOnahole.defName)
                    throw new InvalidOperationException("Onahole did not enter BeOnahole after native TuckIntoBed.");

                Building_LatexMimicGoddessTrap.EnableNativeGoddessMachinesForSession(anchor);
                pawn.Rotation = Rot4.South;
                ObeliskNativeOnaholeUtility.StripUsingOnahole(pawn);
                sessions.Add(record);
                ObeliskCaptureRenderRegistry.Register(anchor, pawn);
                MimicObeliskThoughtUtility.OnObeliskCaptured(pawn, fullActivation);
                if (protectNeutralVisitor) ObeliskNeutralVisitorDiplomacy.EndBindScope();
                Log.Message("[RDF Anomaly] Living Latex Obelisk captured " + pawn.LabelShort + " in place at " + cell + "; startRest=" + startRest.ToString("0.000") + ", duration=" + (duration / (float)TicksPerHour).ToString("0.0") + "h, full=" + fullActivation + ".");
                return true;
            }
            catch (Exception ex)
            {
                if (protectNeutralVisitor) ObeliskNeutralVisitorDiplomacy.EndBindScope();
                Log.Warning("[RDF Anomaly] Living Latex Obelisk capture failed for " + pawn.LabelShort + ": " + ex);
                CleanupSession(record, false);
                return false;
            }
        }

        private void TickSessions(int now)
        {
            int i;
            if (sessions == null || sessions.Count == 0) return;
            for (i = sessions.Count - 1; i >= 0; i--)
            {
                ObeliskCaptureSession record = sessions[i];
                Pawn pawn;
                Need_Rest rest;
                bool release;
                if (record == null || record.pawn == null || record.pawn.Dead)
                {
                    CleanupSession(record, false);
                    sessions.RemoveAt(i);
                    continue;
                }
                pawn = record.pawn;
                pawn.Rotation = Rot4.South;
                if (record.anchor != null && !record.anchor.Destroyed) ObeliskCaptureRenderRegistry.Register(record.anchor, pawn);
                EnsureOnaholeJob(record);

                while (record.nextFluidTick > 0 && record.nextFluidTick <= now && record.nextFluidTick <= record.releaseTick)
                {
                    ObeliskCumflationUtility.AddNormalCum(pawn, CumPerHourMl);
                    record.nextFluidTick += TicksPerHour;
                }

                rest = pawn.needs == null ? null : pawn.needs.TryGetNeed<Need_Rest>();
                if (!record.sleepless && rest != null)
                {
                    float progress = record.releaseTick <= record.startTick ? 1f : Mathf.Clamp01((now - record.startTick) / (float)(record.releaseTick - record.startTick));
                    float targetRest = Mathf.Max(0f, record.startRest * (1f - progress));
                    if (rest.CurLevel > targetRest) rest.CurLevel = targetRest;
                }

                release = now >= record.releaseTick;
                if (!release && now >= record.minEndTick && !record.sleepless && rest != null && rest.CurLevelPercentage <= 0.0005f) release = true;
                if (!release) continue;

                if (!record.sleepless && rest != null) rest.CurLevel = 0f;
                CleanupSession(record, true);
                sessions.RemoveAt(i);
            }
        }

        private void EnsureOnaholeJob(ObeliskCaptureSession record)
        {
            Pawn pawn;
            Building_Bed bed;
            JobDef beOnahole;
            if (record == null || record.anchor == null || record.anchor.Destroyed) return;
            pawn = record.pawn;
            if (pawn == null || pawn.Dead || !pawn.Spawned || pawn.jobs == null) return;
            beOnahole = ObeliskDefCache.BeOnahole;
            if (beOnahole == null || pawn.CurJobDef == beOnahole) return;
            bed = record.anchor as Building_Bed;
            if (bed == null) return;
            try
            {
                // Anchor remains on the Pawn's original cell; never relocate the Pawn.
                RestUtility.TuckIntoBed(bed, pawn, pawn, false);
                pawn.Rotation = Rot4.South;
                Building_LatexMimicGoddessTrap.EnableNativeGoddessMachinesForSession(record.anchor);
            }
            catch { }
        }

        private void CleanupSession(ObeliskCaptureSession record, bool restoreOriginalBed)
        {
            Pawn pawn;
            Thing anchor;
            Building_Bed original;
            if (record == null) return;
            pawn = record.pawn;
            anchor = record.anchor;
            original = record.originalOwnedBed;

            if (pawn != null && !pawn.Dead && pawn.jobs != null && ObeliskDefCache.BeOnahole != null && pawn.CurJobDef == ObeliskDefCache.BeOnahole)
            {
                // Use a normal successful end here.  Native BeOnahole finalizes/unbinds
                // synchronously for Succeeded, which avoids its delayed interrupt/rebind
                // callback unclaiming the Pawn's original bed after we restore it.
                pawn.jobs.EndCurrentJob(JobCondition.Succeeded);
            }
            MimicSessionOnaholeUtility.ClearMimicSessionHediffs(pawn);
            if (anchor != null) MimicSessionOnaholeUtility.Unregister(anchor);
            ObeliskCaptureRenderRegistry.Unregister(anchor);
            if (anchor != null && !anchor.Destroyed) anchor.Destroy(DestroyMode.Vanish);
            ObeliskNeutralVisitorDiplomacy.Unregister(pawn);
            ObeliskCaptureState.RemoveMarker(pawn);

            if (restoreOriginalBed && pawn != null && !pawn.Dead && pawn.ownership != null && pawn.ownership.OwnedBed == null && original != null && !original.Destroyed && original.Spawned)
            {
                try { pawn.ownership.ClaimBedIfNonMedical(original); }
                catch { }
            }
            if (pawn != null && pawn.Drawer != null && pawn.Drawer.renderer != null) pawn.Drawer.renderer.SetAllGraphicsDirty();
        }

        private void TriggerFullActivation()
        {
            IReadOnlyList<Pawn> all;
            List<Pawn> targets;
            int i;
            int now;
            if (fullActivationTriggered || parent == null || parent.Map == null) return;
            fullActivationTriggered = true;
            waitingToVanishAfterFullActivation = true;
            nextCaptureTick = 0;
            now = Find.TickManager.TicksGame;

            // Prevent Vanilla ObeliskActivityWorker from firing a different vanilla
            // Obelisk catastrophe after RDF's own terminal activation has started.
            if (!TryWriteActivity(0.99f))
                Log.Warning("[RDF Anomaly] Living Latex Obelisk could not clamp Vanilla CompActivity below 100% during custom full activation; please send Player.log if a vanilla Obelisk effect also fires.");

            // Pawns already held by a 60/80% capture count as full-activation
            // victims too.  Upgrade those sessions so every affected Pawn receives
            // at least six more hours of the full event, without exceeding the
            // full event's 12-hour window from this activation point.
            if (sessions != null)
            {
                for (i = 0; i < sessions.Count; i++)
                {
                    ObeliskCaptureSession existing = sessions[i];
                    int fullMin;
                    int fullMax;
                    if (existing == null || existing.pawn == null || existing.pawn.Dead) continue;
                    existing.fullActivation = true;
                    fullMin = now + MinFullTicks;
                    fullMax = now + MaxSessionTicks;
                    if (existing.minEndTick < fullMin) existing.minEndTick = fullMin;
                    if (existing.releaseTick < existing.minEndTick) existing.releaseTick = existing.minEndTick;
                    if (existing.releaseTick > fullMax) existing.releaseTick = fullMax;
                }
            }

            targets = new List<Pawn>();
            all = parent.Map.mapPawns.AllPawnsSpawned;
            for (i = 0; i < all.Count; i++)
            {
                Pawn pawn = all[i];
                if (IsEligible(pawn)) targets.Add(pawn);
            }
            for (i = 0; i < targets.Count; i++) StartCapture(targets[i], true);
            Messages.Message("The living latex obelisk has fully activated. Every eligible adult humanlike on the map is seized in place.", parent, MessageTypeDefOf.ThreatBig, true);
            Log.Message("[RDF Anomaly] Living Latex Obelisk FULL activation started; new targets=" + targets.Count + ", total active=" + (sessions == null ? 0 : sessions.Count) + ". The Obelisk will vanish after all capture sessions end.");
            if ((sessions == null || sessions.Count == 0) && parent != null && !parent.Destroyed) parent.Destroy(DestroyMode.Vanish);
        }

        private void DevSetActivity(float value)
        {
            bool written = TryWriteActivity(value);
            Messages.Message(written ? "Obelisk activity set to " + (value * 100f).ToString("0") + "%" + "." : "Could not write vanilla CompActivity by reflection; use the direct DEV capture gizmos instead.", parent, written ? MessageTypeDefOf.NeutralEvent : MessageTypeDefOf.RejectInput, false);
            TickActivity(Find.TickManager.TicksGame);
        }

        private bool TryReadActivity(out float value)
        {
            object raw;
            value = 0f;
            ResolveActivityReader();
            if (activityComp == null || activityMember == null) return false;
            try
            {
                PropertyInfo prop = activityMember as PropertyInfo;
                FieldInfo field = activityMember as FieldInfo;
                raw = prop != null ? prop.GetValue(activityComp, null) : (field == null ? null : field.GetValue(activityComp));
                if (raw == null) return false;
                value = Mathf.Clamp01(Convert.ToSingle(raw));
                return true;
            }
            catch { return false; }
        }

        private bool TryWriteActivity(float value)
        {
            object boxed;
            ResolveActivityReader();
            ResolveActivityWriter();
            if (activityComp == null) return false;
            value = Mathf.Clamp01(value);
            try
            {
                if (activityWriteMethod != null)
                {
                    Type parameterType = activityWriteMethod.GetParameters()[0].ParameterType;
                    boxed = parameterType == typeof(double) ? (object)(double)value : value;
                    activityWriteMethod.Invoke(activityComp, new object[] { boxed });
                    return VerifyActivityWrite(value);
                }

                PropertyInfo prop = activityWriteMember as PropertyInfo;
                FieldInfo field = activityWriteMember as FieldInfo;
                if (prop != null && prop.CanWrite)
                {
                    boxed = prop.PropertyType == typeof(double) ? (object)(double)value : value;
                    prop.SetValue(activityComp, boxed, null);
                    return VerifyActivityWrite(value);
                }
                if (field != null && !field.IsInitOnly)
                {
                    boxed = field.FieldType == typeof(double) ? (object)(double)value : value;
                    field.SetValue(activityComp, boxed);
                    return VerifyActivityWrite(value);
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Vanilla CompActivity write failed: " + ex.Message);
            }
            return false;
        }

        private bool VerifyActivityWrite(float expected)
        {
            float readBack;
            if (!TryReadActivity(out readBack)) return true;
            return Mathf.Abs(readBack - expected) <= 0.02f;
        }

        private void ResolveActivityWriter()
        {
            Type type;
            PropertyInfo readProp;
            FieldInfo readField;
            string[] fieldNames;
            string[] methodNames;
            int i;

            if (activityWriterResolved) return;
            activityWriterResolved = true;
            ResolveActivityReader();
            if (activityComp == null) return;
            type = activityComp.GetType();

            // If the member used for reading is itself writable, use it.
            readProp = activityMember as PropertyInfo;
            readField = activityMember as FieldInfo;
            if (readProp != null && readProp.CanWrite)
            {
                activityWriteMember = readProp;
                return;
            }
            if (readField != null && !readField.IsInitOnly)
            {
                activityWriteMember = readField;
                return;
            }

            // RimWorld has changed CompActivity's public/private surface across minor
            // versions. Resolve the underlying value independently from the read-only
            // public property. Auto-property backing-field names are included explicitly.
            fieldNames = new string[]
            {
                "activityLevel", "activity", "currentActivity", "activityLevelInt",
                "<ActivityLevel>k__BackingField", "<Activity>k__BackingField",
                "<CurrentActivity>k__BackingField"
            };
            for (i = 0; i < fieldNames.Length; i++)
            {
                FieldInfo field = type.GetField(fieldNames[i], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (field == null || field.IsInitOnly) continue;
                if (field.FieldType != typeof(float) && field.FieldType != typeof(double)) continue;
                activityWriteMember = field;
                return;
            }

            // Prefer a real setter method if the runtime exposes one.
            methodNames = new string[]
            {
                "SetActivityLevel", "SetActivity", "SetCurrentActivity",
                "SetActivityTo", "SetActivityLevelDirect"
            };
            MethodInfo[] methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (i = 0; i < methodNames.Length; i++)
            {
                int j;
                for (j = 0; j < methods.Length; j++)
                {
                    MethodInfo method = methods[j];
                    ParameterInfo[] parameters;
                    if (method == null || method.Name != methodNames[i]) continue;
                    parameters = method.GetParameters();
                    if (parameters.Length != 1) continue;
                    if (parameters[0].ParameterType != typeof(float) && parameters[0].ParameterType != typeof(double)) continue;
                    activityWriteMethod = method;
                    return;
                }
            }

            // Last conservative fallback: another numeric member that clearly names the
            // level/value itself. Deliberately ignore rates, suppression targets, factors,
            // warnings, min/max settings, etc.
            FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (i = 0; i < fields.Length; i++)
            {
                FieldInfo field = fields[i];
                string n;
                if (field == null || field.IsInitOnly || field.IsStatic) continue;
                if (field.FieldType != typeof(float) && field.FieldType != typeof(double)) continue;
                n = field.Name == null ? string.Empty : field.Name.ToLowerInvariant();
                if (n.IndexOf("activ") < 0) continue;
                if (n.IndexOf("rate") >= 0 || n.IndexOf("change") >= 0 || n.IndexOf("factor") >= 0 ||
                    n.IndexOf("warning") >= 0 || n.IndexOf("target") >= 0 || n.IndexOf("min") >= 0 ||
                    n.IndexOf("max") >= 0 || n.IndexOf("last") >= 0) continue;
                activityWriteMember = field;
                return;
            }

            if (!activityWriterFailureLogged)
            {
                activityWriterFailureLogged = true;
                Log.Warning("[RDF Anomaly] Found vanilla CompActivity and can read it, but no safe writable activity-level member/setter was resolved. DEV 61/81% buttons cannot alter the vanilla bar on this runtime.");
            }
        }

        private void ResolveActivityReader()
        {
            int i;
            if (activityReaderResolved) return;
            activityReaderResolved = true;
            if (parent == null || parent.AllComps == null) return;
            for (i = 0; i < parent.AllComps.Count; i++)
            {
                ThingComp comp = parent.AllComps[i];
                Type type;
                if (comp == null) continue;
                type = comp.GetType();
                if (type.Name == "CompActivity" || (type.FullName != null && type.FullName.EndsWith(".CompActivity", StringComparison.Ordinal)))
                {
                    activityComp = comp;
                    activityMember = FindActivityMember(type);
                    break;
                }
            }
            if (activityComp != null && activityMember == null && !activityReaderFailureLogged)
            {
                activityReaderFailureLogged = true;
                Log.Warning("[RDF Anomaly] Found vanilla CompActivity but could not resolve its activity float member. DEV direct capture gizmos remain available for this basis test.");
            }
        }

        private MemberInfo FindActivityMember(Type type)
        {
            string[] preferred = new string[] { "ActivityLevel", "activityLevel", "Activity", "activity", "CurrentActivity", "currentActivity", "activityLevelInt" };
            int i;
            for (i = 0; i < preferred.Length; i++)
            {
                PropertyInfo p = type.GetProperty(preferred[i], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (p != null && (p.PropertyType == typeof(float) || p.PropertyType == typeof(double))) return p;
                FieldInfo f = type.GetField(preferred[i], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null && (f.FieldType == typeof(float) || f.FieldType == typeof(double))) return f;
            }
            PropertyInfo[] props = type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (i = 0; i < props.Length; i++)
            {
                PropertyInfo p = props[i];
                if (p == null || p.Name.IndexOf("activ", StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (p.PropertyType == typeof(float) || p.PropertyType == typeof(double)) return p;
            }
            FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (i = 0; i < fields.Length; i++)
            {
                FieldInfo f = fields[i];
                if (f == null || f.Name.IndexOf("activ", StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (f.FieldType == typeof(float) || f.FieldType == typeof(double)) return f;
            }
            return null;
        }
    }


    // ---------------------------------------------------------------------
    // RDF Anomaly v0.4a1r1 - Golden Plug auto sculpting + statue stasis + Golden Coating
    // ---------------------------------------------------------------------

    internal static class GoldenPlugDefCache
    {
        private static ThingDef plug;
        private static HediffDef interest;
        private static HediffDef withdrawal;
        private static HediffDef temporaryStatue;
        private static HediffDef persistentStatue;
        private static JobDef buildSculpture;
        private static JobDef gildPawn;
        private static JobDef freeStatue;
        private static MentalStateDef sculptingMentalState;
        private static MentalStateDef gildingMentalState;
        private static readonly ThingDef[] sculptureDefs = new ThingDef[3];

        public static ThingDef Plug { get { if (plug == null) plug = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_GoldenLargeAnalPlug"); return plug; } }
        public static HediffDef Interest { get { if (interest == null) interest = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_GoldenPlugInterest"); return interest; } }
        public static HediffDef Withdrawal { get { if (withdrawal == null) withdrawal = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_GoldenPlugWithdrawal"); return withdrawal; } }
        public static HediffDef TemporaryStatue { get { if (temporaryStatue == null) temporaryStatue = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_GoldenPlugStatueTemporary"); return temporaryStatue; } }
        public static HediffDef PersistentStatue { get { if (persistentStatue == null) persistentStatue = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_GoldenPlugStatuePersistent"); return persistentStatue; } }
        public static JobDef BuildSculpture { get { if (buildSculpture == null) buildSculpture = DefDatabase<JobDef>.GetNamedSilentFail("RDF_BuildGoldenPlugSculpture"); return buildSculpture; } }
        public static JobDef GildPawn { get { if (gildPawn == null) gildPawn = DefDatabase<JobDef>.GetNamedSilentFail("RDF_GoldenPlugGildPawn"); return gildPawn; } }
        public static JobDef FreeStatue { get { if (freeStatue == null) freeStatue = DefDatabase<JobDef>.GetNamedSilentFail("RDF_FreeGoldenPlugStatue"); return freeStatue; } }
        public static MentalStateDef SculptingMentalState { get { if (sculptingMentalState == null) sculptingMentalState = DefDatabase<MentalStateDef>.GetNamedSilentFail("RDF_GoldenPlugSculpting"); return sculptingMentalState; } }
        public static MentalStateDef GildingMentalState { get { if (gildingMentalState == null) gildingMentalState = DefDatabase<MentalStateDef>.GetNamedSilentFail("RDF_GoldenPlugGilding"); return gildingMentalState; } }

        public static ThingDef Sculpture(int index)
        {
            index = Mathf.Clamp(index, 0, 2);
            if (sculptureDefs[index] == null)
                sculptureDefs[index] = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_GoldenPlugSculpture_" + (char)('A' + index));
            return sculptureDefs[index];
        }
    }

    internal static class GoldenPlugThoughtUtility
    {
        private static ThoughtDef sculptureSatisfaction;
        private static ThoughtDef obsessorTemporary;
        private static ThoughtDef obsessorPersistent;
        private static ThoughtDef victimTemporary;
        private static ThoughtDef victimPersistent;

        private static ThoughtDef SculptureSatisfaction { get { if (sculptureSatisfaction == null) sculptureSatisfaction = DefDatabase<ThoughtDef>.GetNamedSilentFail("RDF_GoldenPlugThought_SculptureSatisfaction"); return sculptureSatisfaction; } }
        private static ThoughtDef ObsessorTemporary { get { if (obsessorTemporary == null) obsessorTemporary = DefDatabase<ThoughtDef>.GetNamedSilentFail("RDF_GoldenPlugThought_ObsessorTemporary"); return obsessorTemporary; } }
        private static ThoughtDef ObsessorPersistent { get { if (obsessorPersistent == null) obsessorPersistent = DefDatabase<ThoughtDef>.GetNamedSilentFail("RDF_GoldenPlugThought_ObsessorPersistent"); return obsessorPersistent; } }
        private static ThoughtDef VictimTemporary { get { if (victimTemporary == null) victimTemporary = DefDatabase<ThoughtDef>.GetNamedSilentFail("RDF_GoldenPlugThought_VictimTemporary"); return victimTemporary; } }
        private static ThoughtDef VictimPersistent { get { if (victimPersistent == null) victimPersistent = DefDatabase<ThoughtDef>.GetNamedSilentFail("RDF_GoldenPlugThought_VictimPersistent"); return victimPersistent; } }

        private static void Gain(Pawn pawn, ThoughtDef def, Pawn otherPawn = null)
        {
            if (pawn == null || pawn.Dead || def == null || pawn.RaceProps == null || !pawn.RaceProps.Humanlike || pawn.DevelopmentalStage != DevelopmentalStage.Adult ||
                pawn.needs == null || pawn.needs.mood == null || pawn.needs.mood.thoughts == null || pawn.needs.mood.thoughts.memories == null) return;
            try { pawn.needs.mood.thoughts.memories.TryGainMemory(def, otherPawn); } catch { }
        }

        public static void OnSculptureCompleted(Pawn pawn)
        {
            Gain(pawn, SculptureSatisfaction);
        }

        public static void OnPawnGilded(Pawn victim, Pawn obsessor, bool persistent)
        {
            Gain(victim, persistent ? VictimPersistent : VictimTemporary, obsessor);
            if (obsessor != null && obsessor != victim) Gain(obsessor, persistent ? ObsessorPersistent : ObsessorTemporary, victim);
        }
    }

    internal static class GoldenPlugUtility
    {
        public const float InitialInterest = 0.10f;
        public const float SculptureThreshold = 0.33f;
        public const float TemporaryStatueThreshold = 0.66f;
        public const float PersistentStatueThreshold = 0.85f;
        public const int VanillaPlayIntervalTicks = 60000; // Golden Cube is roughly daily.
        public const int TemporaryStatueMinTicks = 15000; // 6 Rim-hours.
        public const int TemporaryStatueMaxTicks = 30000; // 12 Rim-hours.
        private const int ReequipCheckTicks = 2500;
        private const int SculptureActionMinTicks = 45000;
        private const int SculptureActionMaxTicks = 75000;
        private const int TemporaryGildActionMinTicks = 60000;
        private const int TemporaryGildActionMaxTicks = 90000;
        private const int PersistentGildActionMinTicks = 75000;
        private const int PersistentGildActionMaxTicks = 120000;

        public static bool IsGoldenPlug(Apparel apparel)
        {
            ThingDef def = GoldenPlugDefCache.Plug;
            return apparel != null && def != null && apparel.def == def;
        }

        public static bool IsWearingGoldenPlug(Pawn pawn)
        {
            if (pawn == null || pawn.apparel == null) return false;
            List<Apparel> worn = pawn.apparel.WornApparel;
            for (int i = 0; i < worn.Count; i++)
                if (IsGoldenPlug(worn[i])) return true;
            return false;
        }

        public static Hediff_GoldenPlugInterest GetInterest(Pawn pawn)
        {
            HediffDef def = GoldenPlugDefCache.Interest;
            if (pawn == null || pawn.health == null || def == null) return null;
            return pawn.health.hediffSet.GetFirstHediffOfDef(def) as Hediff_GoldenPlugInterest;
        }

        public static Hediff_GoldenPlugInterest EnsureInterest(Pawn pawn, float minimumSeverity)
        {
            if (pawn == null || pawn.health == null || GoldenPlugDefCache.Interest == null) return null;
            Hediff_GoldenPlugInterest h = GetInterest(pawn);
            if (h == null)
            {
                h = HediffMaker.MakeHediff(GoldenPlugDefCache.Interest, pawn) as Hediff_GoldenPlugInterest;
                if (h == null) return null;
                pawn.health.AddHediff(h);
            }
            if (h.Severity < minimumSeverity) h.Severity = minimumSeverity;
            return h;
        }

        public static Hediff GetWithdrawal(Pawn pawn)
        {
            HediffDef def = GoldenPlugDefCache.Withdrawal;
            if (pawn == null || pawn.health == null || def == null) return null;
            return pawn.health.hediffSet.GetFirstHediffOfDef(def);
        }

        public static Hediff EnsureWithdrawal(Pawn pawn)
        {
            Hediff h = GetWithdrawal(pawn);
            if (h != null) return h;
            if (pawn == null || pawn.health == null || GoldenPlugDefCache.Withdrawal == null) return null;
            h = HediffMaker.MakeHediff(GoldenPlugDefCache.Withdrawal, pawn);
            pawn.health.AddHediff(h);
            return h;
        }

        public static void ClearWithdrawal(Pawn pawn)
        {
            Hediff h = GetWithdrawal(pawn);
            if (h != null && pawn != null && pawn.health != null) pawn.health.RemoveHediff(h);
        }

        public static void TickSeparatedPawn(Pawn pawn, float interestSeverity)
        {
            if (pawn == null || pawn.Dead) return;
            Hediff withdrawal = EnsureWithdrawal(pawn);
            if (withdrawal != null)
            {
                // Vanilla withdrawal worsens faster at advanced cube interest.  Keep that
                // same relationship while the exact plug-specific rate remains isolated
                // here for easy retuning after the first playtest.
                float perDay = Mathf.Lerp(0.10f, 0.30f, Mathf.Clamp01(interestSeverity));
                withdrawal.Severity = Mathf.Min(1f, withdrawal.Severity + perDay * (250f / 60000f));
            }

            if (pawn.Spawned && pawn.Map != null && pawn.jobs != null && pawn.IsHashIntervalTick(ReequipCheckTicks))
                TryStartWearJob(pawn);
        }

        public static bool TryStartWearJob(Pawn pawn)
        {
            ThingDef def = GoldenPlugDefCache.Plug;
            if (pawn == null || def == null || pawn.Dead || !pawn.Spawned || pawn.Map == null || pawn.jobs == null || pawn.apparel == null) return false;
            if (IsWearingGoldenPlug(pawn)) return false;
            Thing closest = GenClosest.ClosestThingReachable(
                pawn.Position,
                pawn.Map,
                ThingRequest.ForDef(def),
                PathEndMode.Touch,
                TraverseParms.For(pawn),
                9999f,
                delegate(Thing t) { return t != null && !t.IsForbidden(pawn) && pawn.CanReserve(t); });
            Apparel apparel = closest as Apparel;
            if (apparel == null) return false;
            Job job = JobMaker.MakeJob(JobDefOf.Wear, apparel);
            pawn.jobs.StartJob(job, JobCondition.InterruptForced);
            return true;
        }

        public static bool StartSculptureJob(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || !pawn.Spawned || pawn.Map == null || pawn.jobs == null) return false;
            Hediff_GoldenPlugInterest interest = GetInterest(pawn);
            if (interest == null || interest.Severity < SculptureThreshold) return false;
            JobDef jobDef = GoldenPlugDefCache.BuildSculpture;
            if (jobDef == null) return false;
            IntVec3 cell = FindSafeSculptureCell(pawn);
            if (!cell.IsValid) return false;
            Job job = JobMaker.MakeJob(jobDef, cell);
            job.count = Rand.RangeInclusive(0, 2);
            pawn.jobs.StartJob(job, JobCondition.InterruptForced);
            return true;
        }

        private static IntVec3 FindSafeSculptureCell(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null) return IntVec3.Invalid;
            Map map = pawn.Map;
            List<IntVec3> candidates = new List<IntVec3>();
            foreach (IntVec3 c in GenRadial.RadialCellsAround(pawn.Position, 5f, true))
            {
                if (!c.InBounds(map) || !c.Standable(map) || c.GetEdifice(map) != null) continue;
                if (!pawn.CanReach(c, PathEndMode.OnCell, Danger.Some)) continue;
                List<Thing> things = c.GetThingList(map);
                bool blocked = false;
                for (int i = 0; i < things.Count; i++)
                {
                    Thing t = things[i];
                    if (t == pawn) continue;
                    if (t is Pawn || t is Building || t is Blueprint || t is Frame) { blocked = true; break; }
                }
                if (!blocked) candidates.Add(c);
            }
            return candidates.Count == 0 ? IntVec3.Invalid : candidates[Rand.Range(0, candidates.Count)];
        }

        public static int ActionDelayForSeverity(float severity)
        {
            if (severity >= PersistentStatueThreshold) return Rand.RangeInclusive(PersistentGildActionMinTicks, PersistentGildActionMaxTicks);
            if (severity >= TemporaryStatueThreshold) return Rand.RangeInclusive(TemporaryGildActionMinTicks, TemporaryGildActionMaxTicks);
            return Rand.RangeInclusive(SculptureActionMinTicks, SculptureActionMaxTicks);
        }

        public static bool TryStartAutomaticObsessionAction(Pawn pawn, float severity)
        {
            if (pawn == null || pawn.Dead || !pawn.Spawned || pawn.Map == null || pawn.mindState == null) return false;
            if (GoldenPlugStatueUtility.IsStatue(pawn) || pawn.InMentalState) return false;
            MentalStateDef state = severity >= TemporaryStatueThreshold ? GoldenPlugDefCache.GildingMentalState : GoldenPlugDefCache.SculptingMentalState;
            if (state == null) return false;
            return pawn.mindState.mentalStateHandler.TryStartMentalState(state);
        }

        public static Pawn FindGildingTarget(Pawn actor)
        {
            if (actor == null || actor.Map == null) return null;
            IReadOnlyList<Pawn> all = actor.Map.mapPawns.AllPawnsSpawned;
            List<Pawn> candidates = new List<Pawn>();
            for (int i = 0; i < all.Count; i++)
            {
                Pawn target = all[i];
                if (target == null || target == actor || target.Dead || target.Downed || !target.Spawned) continue;
                if (target.RaceProps == null || !target.RaceProps.Humanlike) continue;
                if ((target.DevelopmentalStage & DevelopmentalStage.Adult) == 0) continue;
                if (target.Faction != Faction.OfPlayer || !target.IsColonist) continue;
                if (GoldenPlugStatueUtility.IsStatue(target)) continue;
                if (!actor.CanReach(target, PathEndMode.Touch, Danger.Some)) continue;
                candidates.Add(target);
            }
            return candidates.Count == 0 ? null : candidates[Rand.Range(0, candidates.Count)];
        }

        public static bool StartGildPawnJob(Pawn actor, Pawn target, bool persistent)
        {
            if (actor == null || target == null || GoldenPlugDefCache.GildPawn == null || actor.jobs == null) return false;
            if (GoldenPlugStatueUtility.IsStatue(target) || target.Dead || target.Downed || !target.Spawned) return false;
            Job job = JobMaker.MakeJob(GoldenPlugDefCache.GildPawn, target);
            job.count = persistent ? 1 : 0;
            actor.jobs.StartJob(job, JobCondition.InterruptForced);
            return true;
        }

        public static bool CanFreeStatue(Pawn rescuer, Pawn statue, out string reason)
        {
            reason = null;
            if (statue == null || statue.Map == null || !GoldenPlugStatueUtility.IsPersistentStatue(statue)) { reason = "Target is not a persistent golden statue."; return false; }
            if (rescuer == null || rescuer == statue || rescuer.Dead || !rescuer.Spawned || rescuer.Map != statue.Map) { reason = "Another spawned colonist must perform the release."; return false; }
            if (!rescuer.IsColonist || rescuer.Faction != Faction.OfPlayer || rescuer.RaceProps == null || !rescuer.RaceProps.Humanlike) { reason = "Only a player colonist can free the statue."; return false; }
            if (GoldenPlugStatueUtility.IsStatue(rescuer) || rescuer.jobs == null) { reason = "This colonist cannot perform the release."; return false; }
            if (!rescuer.CanReach(statue, PathEndMode.Touch, Danger.Some)) { reason = "No path to the golden statue."; return false; }
            if (GoldenPlugDefCache.FreeStatue == null) { reason = "Release job is unavailable."; return false; }
            return true;
        }

        public static bool TryStartFreeStatueJob(Pawn statue, Pawn rescuer)
        {
            string reason;
            if (!CanFreeStatue(rescuer, statue, out reason)) return false;
            Job job = JobMaker.MakeJob(GoldenPlugDefCache.FreeStatue, statue);
            return rescuer.jobs.TryTakeOrderedJob(job, JobTag.Misc);
        }

        public static bool TryStartFreeStatueJob(Pawn statue)
        {
            if (statue == null || statue.Map == null || !GoldenPlugStatueUtility.IsPersistentStatue(statue) || GoldenPlugDefCache.FreeStatue == null) return false;
            IReadOnlyList<Pawn> all = statue.Map.mapPawns.AllPawnsSpawned;
            Pawn best = null;
            float bestDist = 999999f;
            for (int i = 0; i < all.Count; i++)
            {
                Pawn rescuer = all[i];
                string reason;
                if (!CanFreeStatue(rescuer, statue, out reason)) continue;
                float dist = rescuer.Position.DistanceToSquared(statue.Position);
                if (dist < bestDist) { bestDist = dist; best = rescuer; }
            }
            return best != null && TryStartFreeStatueJob(statue, best);
        }

        public static bool SpawnPlugNear(Pawn pawn)
        {
            ThingDef def = GoldenPlugDefCache.Plug;
            if (pawn == null || def == null || !pawn.Spawned || pawn.Map == null) return false;
            Thing thing = ThingMaker.MakeThing(def);
            GenPlace.TryPlaceThing(thing, pawn.Position, pawn.Map, ThingPlaceMode.Near);
            return thing.Spawned;
        }

        public static void SetInterest(Pawn pawn, float severity)
        {
            Hediff_GoldenPlugInterest h = EnsureInterest(pawn, Mathf.Clamp01(severity));
            if (h != null) h.Severity = Mathf.Clamp01(severity);
        }
    }

    public class Hediff_GoldenPlugInterest : Hediff
    {
        private int nextSatisfactionTick;
        private int nextObsessionActionTick;
        private int lastStageBucket = -1;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref nextSatisfactionTick, "rdfGoldenPlugNextSatisfactionTick", 0);
            Scribe_Values.Look(ref nextObsessionActionTick, "rdfGoldenPlugNextObsessionActionTick", 0);
            Scribe_Values.Look(ref lastStageBucket, "rdfGoldenPlugLastStageBucket", -1);
        }

        public override void Tick()
        {
            base.Tick();
            if (pawn == null || pawn.Dead || !pawn.IsHashIntervalTick(250)) return;
            int now = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            bool wearing = GoldenPlugUtility.IsWearingGoldenPlug(pawn);

            if (wearing)
            {
                GoldenPlugUtility.ClearWithdrawal(pawn);
                if (nextSatisfactionTick <= 0) nextSatisfactionTick = now + GoldenPlugUtility.VanillaPlayIntervalTicks;
                if (now >= nextSatisfactionTick)
                {
                    // The Vanilla Golden Cube raises interest by roughly 6-9 percentage
                    // points per play interaction. Continuous wearing acts as that daily
                    // interaction for the Golden Plug.
                    Severity = Mathf.Min(1f, Severity + Rand.Range(0.06f, 0.09f));
                    nextSatisfactionTick = now + GoldenPlugUtility.VanillaPlayIntervalTicks;
                }
            }
            else
            {
                GoldenPlugUtility.TickSeparatedPawn(pawn, Severity);
            }

            if (Severity >= GoldenPlugUtility.SculptureThreshold && pawn.Spawned && pawn.Map != null && !GoldenPlugStatueUtility.IsStatue(pawn))
            {
                if (nextObsessionActionTick <= 0) nextObsessionActionTick = now + GoldenPlugUtility.ActionDelayForSeverity(Severity);
                if (now >= nextObsessionActionTick)
                {
                    GoldenPlugUtility.TryStartAutomaticObsessionAction(pawn, Severity);
                    nextObsessionActionTick = now + GoldenPlugUtility.ActionDelayForSeverity(Severity);
                }
            }
            else nextObsessionActionTick = 0;

            int bucket = Severity >= GoldenPlugUtility.PersistentStatueThreshold ? 3 :
                         Severity >= GoldenPlugUtility.TemporaryStatueThreshold ? 2 :
                         Severity >= GoldenPlugUtility.SculptureThreshold ? 1 : 0;
            if (bucket != lastStageBucket)
            {
                lastStageBucket = bucket;
                nextObsessionActionTick = bucket <= 0 ? 0 : now + GoldenPlugUtility.ActionDelayForSeverity(Severity);
                if (PawnUtility.ShouldSendNotificationAbout(pawn))
                {
                    string msg = bucket == 0 ? pawn.LabelShort + " is drawn to the golden plug." :
                                 bucket == 1 ? pawn.LabelShort + " has become fascinated with golden plug sculptures." :
                                 bucket == 2 ? pawn.LabelShort + " has reached the temporary gilding phase." :
                                               pawn.LabelShort + " has reached the terminal gilding phase.";
                    Messages.Message(msg, pawn, MessageTypeDefOf.NeutralEvent, false);
                }
            }
        }
    }

    public class JobDriver_BuildGoldenPlugSculpture : JobDriver
    {
        private const int WorkTicks = 5000; // Vanilla CubeSculptureBase WorkToMake.

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(delegate { return pawn == null || pawn.Dead || pawn.Map == null || !TargetA.Cell.InBounds(pawn.Map); });
            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);
            Toil work = Toils_General.Wait(WorkTicks);
            work.WithProgressBarToilDelay(TargetIndex.A);
            yield return work;

            Toil finish = ToilMaker.MakeToil("RDF_BuildGoldenPlugSculpture_Finish");
            finish.initAction = delegate
            {
                if (pawn == null || pawn.Map == null) return;
                IntVec3 cell = TargetA.Cell;
                if (!cell.InBounds(pawn.Map)) return;
                ThingDef sculptDef = GoldenPlugDefCache.Sculpture(Mathf.Clamp(job.count, 0, 2));
                if (sculptDef == null) return;
                Thing sculpture = ThingMaker.MakeThing(sculptDef);
                GenSpawn.Spawn(sculpture, cell, pawn.Map, Rot4.North, WipeMode.Vanish);
                if (pawn.Faction != null) sculpture.SetFaction(pawn.Faction);
                CompQuality quality = sculpture.TryGetComp<CompQuality>();
                if (quality != null) quality.SetQuality(QualityCategory.Normal, ArtGenerationContext.Colony);
                CompArt art = sculpture.TryGetComp<CompArt>();
                if (art != null)
                {
                    try
                    {
                        MethodInfo created = art.GetType().GetMethod("JustCreatedBy", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (created != null) created.Invoke(art, new object[] { pawn });
                    }
                    catch { }
                }
                Messages.Message(pawn.LabelShort + " has completed a golden plug sculpture.", sculpture, MessageTypeDefOf.NeutralEvent, false);
                GoldenPlugThoughtUtility.OnSculptureCompleted(pawn);
                if (pawn.InMentalState && pawn.MentalState is MentalState_GoldenPlugSculpting) pawn.MentalState.RecoverFromState();
            };
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return finish;
        }
    }


    public class MentalState_GoldenPlugSculpting : MentalState
    {
        private bool startedJob;

        public override void PreStart()
        {
            base.PreStart();
            startedJob = false;
        }

        public override void MentalStateTick(int delta)
        {
            base.MentalStateTick(delta);
            if (pawn == null || pawn.Dead) { RecoverFromState(); return; }
            if (!startedJob)
            {
                startedJob = GoldenPlugUtility.StartSculptureJob(pawn);
                if (!startedJob) RecoverFromState();
                return;
            }
            if (pawn.IsHashIntervalTick(250, delta) && (pawn.jobs == null || pawn.CurJobDef != GoldenPlugDefCache.BuildSculpture)) RecoverFromState();
        }
    }

    public class MentalState_GoldenPlugGilding : MentalState
    {
        private bool startedJob;

        public override void PreStart()
        {
            base.PreStart();
            startedJob = false;
        }

        public override void MentalStateTick(int delta)
        {
            base.MentalStateTick(delta);
            if (pawn == null || pawn.Dead) { RecoverFromState(); return; }
            if (!startedJob)
            {
                Hediff_GoldenPlugInterest interest = GoldenPlugUtility.GetInterest(pawn);
                bool persistent = interest != null && interest.Severity >= GoldenPlugUtility.PersistentStatueThreshold;
                Pawn target = GoldenPlugUtility.FindGildingTarget(pawn);
                startedJob = target != null && GoldenPlugUtility.StartGildPawnJob(pawn, target, persistent);
                if (!startedJob) RecoverFromState();
                return;
            }
            if (pawn.IsHashIntervalTick(250, delta) && (pawn.jobs == null || pawn.CurJobDef != GoldenPlugDefCache.GildPawn)) RecoverFromState();
        }
    }

    public class JobDriver_GoldenPlugGildPawn : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            Pawn target = TargetA.Pawn;
            return target != null && pawn.Reserve(target, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(delegate { Pawn p = TargetA.Pawn; return p == null || p.Dead || p.Downed || GoldenPlugStatueUtility.IsStatue(p); });
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            Toil wait = Toils_General.Wait(600);
            wait.WithProgressBarToilDelay(TargetIndex.A);
            yield return wait;
            Toil finish = ToilMaker.MakeToil("RDF_GoldenPlugGildPawn_Finish");
            finish.initAction = delegate
            {
                Pawn target = TargetA.Pawn;
                if (target == null || target.Dead || target.Downed) return;
                bool persistent = job.count > 0;

                // A Golden Statue is always an upright visible pawn on a clear floor cell.
                // Sleeping/laying targets are moved beside their bed before the coating is
                // applied; the Pawn object and all attached data remain unchanged.
                if (!GoldenPlugStatueUtility.PrepareStandingStatueTarget(pawn, target))
                {
                    Messages.Message("Could not find a clear floor tile for " + target.LabelShort + "'s golden statue.", target, MessageTypeDefOf.RejectInput, false);
                    if (pawn.InMentalState && pawn.MentalState is MentalState_GoldenPlugGilding) pawn.MentalState.RecoverFromState();
                    return;
                }

                if (!GoldenPlugStatueUtility.ApplyStatue(target, persistent, pawn))
                {
                    Messages.Message("Could not apply the golden statue state to " + target.LabelShort + ".", target, MessageTypeDefOf.RejectInput, false);
                    if (pawn.InMentalState && pawn.MentalState is MentalState_GoldenPlugGilding) pawn.MentalState.RecoverFromState();
                    return;
                }

                Messages.Message(target.LabelShort + (persistent ? " has been sealed into a persistent golden statue." : " has been temporarily frozen as a golden statue."), target, MessageTypeDefOf.NeutralEvent, false);
                if (pawn.InMentalState && pawn.MentalState is MentalState_GoldenPlugGilding) pawn.MentalState.RecoverFromState();
            };
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return finish;
        }
    }

    public class JobDriver_FreeGoldenPlugStatue : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) { return TargetA.Pawn != null; }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(delegate { Pawn p = TargetA.Pawn; return p == null || !GoldenPlugStatueUtility.IsPersistentStatue(p); });
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            Toil work = Toils_General.Wait(1200);
            work.WithProgressBarToilDelay(TargetIndex.A);
            yield return work;
            Toil finish = ToilMaker.MakeToil("RDF_FreeGoldenPlugStatue_Finish");
            finish.initAction = delegate
            {
                Pawn target = TargetA.Pawn;
                if (target == null) return;
                GoldenPlugStatueUtility.ReleaseStatue(target, true);
                Messages.Message(pawn.LabelShort + " freed " + target.LabelShort + " from the golden statue.", target, MessageTypeDefOf.PositiveEvent, false);
            };
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return finish;
        }
    }

    public class GoldenPlugStatueRecord : IExposable
    {
        public Pawn pawn;
        public bool persistent;
        public int releaseTick;

        public void ExposeData()
        {
            Scribe_References.Look(ref pawn, "pawn");
            Scribe_Values.Look(ref persistent, "persistent", false);
            Scribe_Values.Look(ref releaseTick, "releaseTick", 0);
        }
    }

    public class MapComponent_GoldenPlugStatues : MapComponent, IThingHolder
    {
        private List<GoldenPlugStatueRecord> records = new List<GoldenPlugStatueRecord>();

        // Exact apparel preservation for Golden Statue stasis.  The pawn is visually
        // stripped before the statue Hediff is applied, while the same Apparel instances
        // remain safely owned by the map component until temporary thaw or manual release.
        private ThingOwner<Thing> strippedApparelContainer;
        private List<string> strippedApparelPawnIds = new List<string>();
        private List<Apparel> strippedApparelItems = new List<Apparel>();

        public MapComponent_GoldenPlugStatues(Map map) : base(map) { }

        private ThingOwner<Thing> StrippedApparelContainer
        {
            get
            {
                if (strippedApparelContainer == null)
                    strippedApparelContainer = new ThingOwner<Thing>(this, LookMode.Deep, removeContentsIfDestroyed: false);
                return strippedApparelContainer;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref records, "rdfGoldenPlugStatues", LookMode.Deep);
            Scribe_Collections.Look(ref strippedApparelPawnIds, "rdfGoldenPlugStatueApparelPawnIds", LookMode.Value);
            Scribe_Collections.Look(ref strippedApparelItems, "rdfGoldenPlugStatueApparelItems", LookMode.Reference);
            Scribe_Deep.Look(ref strippedApparelContainer, "rdfGoldenPlugStatueApparelContainer", this);
            if (records == null) records = new List<GoldenPlugStatueRecord>();
            if (strippedApparelPawnIds == null) strippedApparelPawnIds = new List<string>();
            if (strippedApparelItems == null) strippedApparelItems = new List<Apparel>();
            if (strippedApparelContainer == null)
                strippedApparelContainer = new ThingOwner<Thing>(this, LookMode.Deep, removeContentsIfDestroyed: false);
        }

        public bool StripApparelForStatue(Pawn pawn)
        {
            if (pawn == null || pawn.apparel == null || pawn.apparel.WornApparel == null) return true;
            string key = pawn.GetUniqueLoadID();
            if (string.IsNullOrEmpty(key)) return false;

            // Re-applying/testing the statue state must not duplicate stored apparel.
            for (int i = 0; i < strippedApparelPawnIds.Count; i++)
                if (strippedApparelPawnIds[i] == key) return true;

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
                if (!StrippedApparelContainer.TryAdd(apparel))
                {
                    try { pawn.apparel.Wear(apparel, false); } catch { }
                    RestoreApparelForStatue(pawn);
                    return false;
                }
                strippedApparelPawnIds.Add(key);
                strippedApparelItems.Add(apparel);
            }

            GoldenPlugStatueUtility.MarkGraphicsDirty(pawn);
            return true;
        }

        public void RestoreApparelForStatue(Pawn pawn)
        {
            if (pawn == null || pawn.apparel == null) return;
            string key = pawn.GetUniqueLoadID();
            if (string.IsNullOrEmpty(key)) return;

            for (int i = strippedApparelItems.Count - 1; i >= 0; i--)
            {
                if (i >= strippedApparelPawnIds.Count || strippedApparelPawnIds[i] != key) continue;
                Apparel apparel = strippedApparelItems[i];
                strippedApparelItems.RemoveAt(i);
                strippedApparelPawnIds.RemoveAt(i);
                if (apparel == null) continue;

                Thing taken = StrippedApparelContainer.Take(apparel);
                Apparel toWear = taken as Apparel;
                if (toWear == null) continue;
                try
                {
                    pawn.apparel.Wear(toWear, false);
                }
                catch
                {
                    if (pawn.Spawned && pawn.Map != null)
                        GenPlace.TryPlaceThing(toWear, pawn.Position, pawn.Map, ThingPlaceMode.Near);
                    else
                    {
                        StrippedApparelContainer.TryAdd(toWear);
                        strippedApparelPawnIds.Add(key);
                        strippedApparelItems.Add(toWear);
                    }
                }
            }
            GoldenPlugStatueUtility.MarkGraphicsDirty(pawn);
        }

        // This map component is a root IThingHolder.  The stored apparel is owned
        // directly by this component, so there is no parent holder above it.
        public IThingHolder ParentHolder
        {
            get { return null; }
        }

        public ThingOwner GetDirectlyHeldThings()
        {
            return StrippedApparelContainer;
        }

        public void GetChildHolders(List<IThingHolder> outChildren)
        {
            ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());
        }

        public void Register(Pawn pawn, bool persistent, int releaseTick)
        {
            if (pawn == null) return;
            for (int i = records.Count - 1; i >= 0; i--) if (records[i] == null || records[i].pawn == pawn) records.RemoveAt(i);
            records.Add(new GoldenPlugStatueRecord { pawn = pawn, persistent = persistent, releaseTick = releaseTick });
        }

        public void Unregister(Pawn pawn)
        {
            if (pawn == null) return;
            for (int i = records.Count - 1; i >= 0; i--) if (records[i] == null || records[i].pawn == pawn) records.RemoveAt(i);
        }

        public bool TryGet(Pawn pawn, out bool persistent, out int releaseTick)
        {
            persistent = false; releaseTick = 0;
            if (pawn == null) return false;
            for (int i = 0; i < records.Count; i++)
            {
                GoldenPlugStatueRecord r = records[i];
                if (r != null && r.pawn == pawn) { persistent = r.persistent; releaseTick = r.releaseTick; return true; }
            }
            return false;
        }

        public override void MapComponentTick()
        {
            base.MapComponentTick();
            if (Find.TickManager == null || Find.TickManager.TicksGame % 60 != 0) return;
            int now = Find.TickManager.TicksGame;
            for (int i = records.Count - 1; i >= 0; i--)
            {
                GoldenPlugStatueRecord r = records[i];
                if (r == null || r.pawn == null || r.pawn.Destroyed)
                {
                    records.RemoveAt(i);
                    continue;
                }
                Pawn statue = r.pawn;
                if (!GoldenPlugStatueUtility.IsStatue(statue)) { records.RemoveAt(i); continue; }
                GoldenPlugStatueUtility.EnsureFrozen(statue);
                if (!r.persistent && r.releaseTick > 0 && now >= r.releaseTick)
                {
                    GoldenPlugStatueUtility.ReleaseStatue(statue, false);
                    records.RemoveAt(i);
                    if (PawnUtility.ShouldSendNotificationAbout(statue)) Messages.Message(statue.LabelShort + " has thawed out of the temporary golden statue state.", statue, MessageTypeDefOf.PositiveEvent, false);
                }
            }
        }
    }

    internal static class GoldenPlugStatueUtility
    {
        private static int removalScopeDepth;
        public static bool StatueRemovalAllowed { get { return removalScopeDepth > 0; } }
        public static void BeginStatueRemovalScope() { removalScopeDepth++; }
        public static void EndStatueRemovalScope() { if (removalScopeDepth > 0) removalScopeDepth--; }

        public static bool IsStatueDef(HediffDef def)
        {
            if (def == null) return false;
            return def == GoldenPlugDefCache.TemporaryStatue || def == GoldenPlugDefCache.PersistentStatue;
        }

        public static bool IsStatue(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null) return false;

            // TPS pass: this predicate sits on several hot Pawn tracker hooks.
            // Scan the Hediff list once and test both statue defs instead of doing
            // two independent GetFirstHediffOfDef linear searches per call.
            HediffDef temporary = GoldenPlugDefCache.TemporaryStatue;
            HediffDef persistent = GoldenPlugDefCache.PersistentStatue;
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                HediffDef def = h == null ? null : h.def;
                if ((temporary != null && def == temporary) ||
                    (persistent != null && def == persistent))
                    return true;
            }
            return false;
        }

        public static bool IsPersistentStatue(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null ||
                GoldenPlugDefCache.PersistentStatue == null)
                return false;

            HediffDef persistent = GoldenPlugDefCache.PersistentStatue;
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                if (h != null && h.def == persistent)
                    return true;
            }
            return false;
        }

        public static bool ApplyStatue(Pawn pawn, bool persistent, Pawn obsessor = null)
        {
            if (pawn == null || pawn.Dead || pawn.Downed || pawn.health == null || !pawn.Spawned || pawn.Map == null) return false;
            MapComponent_GoldenPlugStatues component = pawn.Map.GetComponent<MapComponent_GoldenPlugStatues>();
            if (component == null || !component.StripApparelForStatue(pawn)) return false;

            RemoveStatueHediffs(pawn);
            HediffDef def = persistent ? GoldenPlugDefCache.PersistentStatue : GoldenPlugDefCache.TemporaryStatue;
            if (def == null)
            {
                component.RestoreApparelForStatue(pawn);
                return false;
            }
            try { pawn.health.AddHediff(HediffMaker.MakeHediff(def, pawn)); }
            catch
            {
                component.RestoreApparelForStatue(pawn);
                return false;
            }
            int releaseTick = persistent ? 0 : Find.TickManager.TicksGame + Rand.RangeInclusive(GoldenPlugUtility.TemporaryStatueMinTicks, GoldenPlugUtility.TemporaryStatueMaxTicks);
            component.Register(pawn, persistent, releaseTick);
            GoldenPlugThoughtUtility.OnPawnGilded(pawn, obsessor, persistent);
            EnsureFrozen(pawn);
            MarkGraphicsDirty(pawn);
            return true;
        }

        public static void ReleaseStatue(Pawn pawn, bool unregister)
        {
            if (pawn == null || pawn.health == null) return;
            Map map = pawn.MapHeld;
            MapComponent_GoldenPlugStatues component = map == null ? null : map.GetComponent<MapComponent_GoldenPlugStatues>();
            RemoveStatueHediffs(pawn);
            if (component != null) component.RestoreApparelForStatue(pawn);
            if (unregister && component != null) component.Unregister(pawn);
            try { pawn.Rotation = Rot4.South; } catch { }
            MarkGraphicsDirty(pawn);
        }


        // v0.4b0d: direct copy of the cache-invalidation strategy used by the
        // user-confirmed RDF Furniture coating. Sized Apparel caches nude anatomy
        // separately from RimWorld's render tree, so SetAllGraphicsDirty alone is
        // not enough after a Hediff with renderNodeProperties is added/changed.
        public static void ResetSizedApparelCaches(Pawn pawn)
        {
            if (pawn == null || pawn.AllComps == null) return;
            for (int i = 0; i < pawn.AllComps.Count; i++)
            {
                ThingComp comp = pawn.AllComps[i];
                if (comp == null || comp.GetType() == null ||
                    comp.GetType().FullName != "SizedApparel.ApparelRecorderComp")
                    continue;
                try
                {
                    Type t = comp.GetType();
                    MethodInfo resetSkeleton = t.GetMethod("ResetSkeleton",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    MethodInfo resetBody = t.GetMethod("ResetBodyAddons",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (resetSkeleton != null) resetSkeleton.Invoke(comp, null);
                    if (resetBody != null) resetBody.Invoke(comp, null);
                }
                catch (Exception ex)
                {
                    Log.WarningOnce("[RDF Anomaly] Sized Apparel cache reset failed: " + ex.Message, 90416027);
                }
                break;
            }
        }

        // v0.4b0h: NL Facial Animation keeps its own cached face graphics.
        // Force that cache dirty whenever Golden Statue / Metallic Coating changes.
        public static void ResetNLFacialAnimationCache(Pawn pawn)
        {
            if (pawn == null || pawn.AllComps == null) return;
            for (int i = 0; i < pawn.AllComps.Count; i++)
            {
                ThingComp comp = pawn.AllComps[i];
                if (comp == null || comp.GetType() == null ||
                    comp.GetType().FullName != "FacialAnimation.DrawFaceGraphicsComp")
                    continue;
                try
                {
                    Type t = comp.GetType();
                    MethodInfo setDirty = t.GetMethod("SetDirty", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                        null, Type.EmptyTypes, null);
                    MethodInfo repaint = t.GetMethod("RepaintAllGraphic", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                        null, Type.EmptyTypes, null);
                    if (setDirty != null) setDirty.Invoke(comp, null);
                    else if (repaint != null) repaint.Invoke(comp, null);
                }
                catch (Exception ex)
                {
                    Log.WarningOnce("[RDF Anomaly] NL Facial Animation face-cache reset failed: " + ex.Message, 90416028);
                }
                break;
            }
        }


        public static void MarkGraphicsDirty(Pawn pawn)
        {
            ResetSizedApparelCaches(pawn);
            ResetNLFacialAnimationCache(pawn);
            try { if (pawn != null && pawn.Drawer != null && pawn.Drawer.renderer != null) pawn.Drawer.renderer.SetAllGraphicsDirty(); } catch { }
        }

        public static bool PrepareStandingStatueTarget(Pawn actor, Pawn target)
        {
            if (target == null || target.Dead || target.Downed || !target.Spawned || target.Map == null) return false;
            Map map = target.Map;

            // Stop sleep/laying/wander jobs before relocation. This occurs before the
            // statue Hediff is added so normal Pawn cleanup can complete normally.
            try { if (target.pather != null && target.pather.Moving) target.pather.StopDead(); } catch { }
            try
            {
                if (target.jobs != null && target.CurJob != null) target.jobs.EndCurrentJob(JobCondition.InterruptForced, false, false);
            }
            catch { }

            bool inBed = false;
            try { inBed = target.CurrentBed() != null; } catch { }
            bool standing = false;
            try { standing = target.GetPosture() == PawnPosture.Standing; } catch { }
            bool clearFloor = IsClearStandingFloorCell(target.Position, map, target, actor);

            if (inBed || !standing || !clearFloor)
            {
                IntVec3 floor = FindStandingFloorCell(target, actor);
                if (!floor.IsValid) return false;
                target.Position = floor;
            }

            try { if (target.jobs != null) target.jobs.posture = PawnPosture.Standing; } catch { }
            try { target.Rotation = Rot4.South; } catch { }
            return true;
        }

        private static IntVec3 FindStandingFloorCell(Pawn target, Pawn actor)
        {
            if (target == null || target.Map == null) return IntVec3.Invalid;
            Map map = target.Map;
            IntVec3 origin = target.Position;

            // Prefer a cell directly around the target/bed and only widen to four cells.
            // This produces the requested "take them out of bed and stand them beside it"
            // behavior without moving the victim across the room.
            for (int radius = 1; radius <= 4; radius++)
            {
                foreach (IntVec3 c in GenRadial.RadialCellsAround(origin, radius, false))
                {
                    if (!IsClearStandingFloorCell(c, map, target, actor)) continue;
                    if (actor != null && actor.Map == map && !actor.CanReach(c, PathEndMode.Touch, Danger.Some)) continue;
                    return c;
                }
            }
            return IntVec3.Invalid;
        }

        private static bool IsClearStandingFloorCell(IntVec3 c, Map map, Pawn target, Pawn actor)
        {
            if (map == null || !c.IsValid || !c.InBounds(map) || !c.Standable(map) || c.Fogged(map)) return false;
            if (c.GetEdifice(map) != null) return false;
            List<Thing> things = c.GetThingList(map);
            for (int i = 0; i < things.Count; i++)
            {
                Thing thing = things[i];
                if (thing == null || thing == target || thing == actor) continue;
                if (thing is Pawn || thing is Building || thing is Blueprint || thing is Frame) return false;
            }
            return true;
        }

        private static void RemoveStatueHediffs(Pawn pawn)
        {
            if (pawn == null || pawn.health == null) return;
            BeginStatueRemovalScope();
            try
            {
                Hediff h;
                if (GoldenPlugDefCache.TemporaryStatue != null)
                {
                    h = pawn.health.hediffSet.GetFirstHediffOfDef(GoldenPlugDefCache.TemporaryStatue);
                    if (h != null) pawn.health.RemoveHediff(h);
                }
                if (GoldenPlugDefCache.PersistentStatue != null)
                {
                    h = pawn.health.hediffSet.GetFirstHediffOfDef(GoldenPlugDefCache.PersistentStatue);
                    if (h != null) pawn.health.RemoveHediff(h);
                }
            }
            finally { EndStatueRemovalScope(); }
        }

        public static void EnsureFrozen(Pawn pawn)
        {
            if (pawn == null || pawn.Dead) return;
            try { if (pawn.drafter != null && pawn.drafter.Drafted) pawn.drafter.Drafted = false; } catch { }
            try { if (pawn.pather != null && pawn.pather.Moving) pawn.pather.StopDead(); } catch { }
            try
            {
                if (pawn.jobs != null && pawn.CurJob != null) pawn.jobs.EndCurrentJob(JobCondition.InterruptForced, false, false);
            }
            catch { }
            // Keep the spawned statue upright and always facing South/front toward the
            // player.  Do not inherit the victim's or gilding pawn's previous direction.
            try { if (pawn.jobs != null) pawn.jobs.posture = PawnPosture.Standing; } catch { }
            try { pawn.Rotation = Rot4.South; } catch { }
        }

        public static string StatusLine(Pawn pawn)
        {
            if (!IsStatue(pawn)) return null;
            if (IsPersistentStatue(pawn)) return "Golden statue: persistent stasis (requires another colonist to free)";
            Map map = pawn.MapHeld;
            bool persistent; int releaseTick;
            if (map != null && map.GetComponent<MapComponent_GoldenPlugStatues>().TryGet(pawn, out persistent, out releaseTick) && releaseTick > 0)
            {
                int left = Math.Max(0, releaseTick - Find.TickManager.TicksGame);
                return "Golden statue: temporary stasis (" + (left / 2500f).ToString("0.0") + "h remaining)";
            }
            return "Golden statue: temporary stasis";
        }
    }

    internal static class GoldenPlugStatueGizmos
    {
        public static IEnumerable<Gizmo> Append(Pawn pawn, IEnumerable<Gizmo> original)
        {
            if (pawn == null || !GoldenPlugStatueUtility.IsStatue(pawn))
            {
                if (original != null) foreach (Gizmo g in original) yield return g;
                yield break;
            }

            // Frozen victims are visible/inspectable but not normally controllable.
            // The persistent state exposes only the dedicated release command.
            if (!GoldenPlugStatueUtility.IsPersistentStatue(pawn) || pawn.Faction != Faction.OfPlayer) yield break;
            Command_Action free = new Command_Action();
            free.defaultLabel = "Free from golden statue";
            free.defaultDesc = "Orders another available colonist to break the persistent golden statue stasis.";
            free.action = delegate
            {
                if (!GoldenPlugUtility.TryStartFreeStatueJob(pawn)) Messages.Message("No available colonist can reach the golden statue.", pawn, MessageTypeDefOf.RejectInput, false);
            };
            yield return free;
        }
    }


    [StaticConstructorOnStartup]
    internal static class GoldenPlugStatueFloatMenuBootstrap
    {
        static GoldenPlugStatueFloatMenuBootstrap()
        {
            try
            {
                MethodInfo target = typeof(Pawn).GetMethod("GetFloatMenuOptions", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null, new Type[] { typeof(Pawn) }, null);
                if (target == null)
                    target = typeof(Thing).GetMethod("GetFloatMenuOptions", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                        null, new Type[] { typeof(Pawn) }, null);
                MethodInfo postfix = typeof(GoldenPlugStatueFloatMenuBootstrap).GetMethod("GetFloatMenuOptionsPostfix", BindingFlags.Static | BindingFlags.NonPublic);
                if (target != null && postfix != null)
                {
                    new Harmony("rdf.rubberdollfactory.anomaly.goldenplug.statuefloatmenu.v04a1r1").Patch(target, null, new HarmonyMethod(postfix));
                    Log.Message("[RDF Anomaly] v0.4a1r1 persistent Golden Statue right-click release hook installed.");
                }
                else Log.Warning("[RDF Anomaly] Could not resolve Pawn/Thing.GetFloatMenuOptions for Golden Statue release.");
            }
            catch (Exception ex) { Log.Warning("[RDF Anomaly] Golden Statue right-click release hook failed: " + ex.Message); }
        }

        private static void GetFloatMenuOptionsPostfix(Thing __instance, object[] __args, ref IEnumerable<FloatMenuOption> __result)
        {
            Pawn statue = __instance as Pawn;
            if (!GoldenPlugStatueUtility.IsPersistentStatue(statue)) return;
            Pawn rescuer = null;
            if (__args != null)
                for (int i = 0; i < __args.Length; i++)
                {
                    rescuer = __args[i] as Pawn;
                    if (rescuer != null) break;
                }
            __result = AppendReleaseOption(statue, rescuer, __result);
        }

        private static IEnumerable<FloatMenuOption> AppendReleaseOption(Pawn statue, Pawn rescuer, IEnumerable<FloatMenuOption> original)
        {
            if (original != null)
                foreach (FloatMenuOption option in original) yield return option;

            string reason;
            if (!GoldenPlugUtility.CanFreeStatue(rescuer, statue, out reason))
            {
                // Do not show an irrelevant disabled command when right-clicking with a non-colonist.
                if (rescuer != null && rescuer.Faction == Faction.OfPlayer)
                    yield return new FloatMenuOption("Free from golden statue (" + reason + ")", null);
                yield break;
            }

            yield return new FloatMenuOption("Free " + statue.LabelShort + " from golden statue", delegate
            {
                if (!GoldenPlugUtility.TryStartFreeStatueJob(statue, rescuer))
                    Messages.Message("Could not start the golden-statue release job.", statue, MessageTypeDefOf.RejectInput, false);
            });
        }
    }

    // Golden Statue visual: deliberately copies only the proven rendering strategy from
    // RDF Furniture's locked final Liquid Latex Coating renderer. It does NOT use the
    // RDF_LiquidLatexCoating Hediff and therefore cannot inherit coating buffs, mood,
    // shower removal or Decon behavior. The statue Hediff owns these render nodes directly.
    internal static class GoldenPlugStatueRenderUtility
    {
        public static readonly Color Gold = new Color(0.96f, 0.66f, 0.10f, 1f);

        public static Graphic RecoloredGold(Graphic source)
        {
            if (source == null) return null;
            try { return source.GetColoredVersion(ShaderTypeDefOf.Transparent.Shader, Gold, Gold); }
            catch { return null; }
        }

        public static Graphic BodyGraphic(Pawn pawn, PawnRenderTree tree)
        {
            if (pawn == null || tree == null) return null;
            PawnRenderNode node;
            return tree.TryGetNodeByTag(PawnRenderNodeTagDefOf.Body, out node) && node != null ? node.GraphicFor(pawn) : null;
        }

        public static Graphic HeadGraphic(Pawn pawn, PawnRenderTree tree)
        {
            if (pawn == null || tree == null) return null;
            PawnRenderNode node;
            return tree.TryGetNodeByTag(PawnRenderNodeTagDefOf.Head, out node) && node != null ? node.GraphicFor(pawn) : null;
        }

        public static Graphic HairGraphic(Pawn pawn, PawnRenderTree tree)
        {
            if (pawn == null || tree == null || tree.rootNode == null) return null;
            PawnRenderNode node = FindHair(tree.rootNode);
            return node == null ? null : node.GraphicFor(pawn);
        }

        private static PawnRenderNode FindHair(PawnRenderNode node)
        {
            if (node == null) return null;
            if (node is PawnRenderNode_Hair) return node;
            if (node.children != null)
                for (int i = 0; i < node.children.Length; i++)
                {
                    PawnRenderNode found = FindHair(node.children[i]);
                    if (found != null) return found;
                }
            return null;
        }

        public static string BodyGlossPath(Pawn pawn)
        {
            string type = "Female";
            try
            {
                if (pawn != null && pawn.story != null && pawn.story.bodyType != null && !string.IsNullOrEmpty(pawn.story.bodyType.defName))
                    type = pawn.story.bodyType.defName;
            }
            catch { type = "Female"; }
            if (type != "Male" && type != "Thin" && type != "Fat" && type != "Hulk") type = "Female";
            return "RDF/Anomaly/GoldenPlug/Coating/BodyTypeGloss/" + type;
        }

        public static Graphic SheenGraphic(string path, Graphic source)
        {
            if (source == null || string.IsNullOrEmpty(path)) return null;
            try { return GraphicDatabase.Get<Graphic_Multi>(path, ShaderDatabase.TransparentPostLight, source.drawSize, Color.white); }
            catch
            {
                try { return GraphicDatabase.Get<Graphic_Multi>(path, ShaderTypeDefOf.Transparent.Shader, source.drawSize, Color.white); }
                catch { return null; }
            }
        }

        public static Graphic RecolorOptionalOverlay(Graphic source, Pawn pawn)
        {
            return GoldenPlugStatueUtility.IsStatue(pawn) ? RecoloredGold(source) : source;
        }
    }

    public class PawnRenderNode_GoldenStatueBody : PawnRenderNode
    {
        public PawnRenderNode_GoldenStatueBody(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree) : base(pawn, props, tree) { }
        public override Graphic GraphicFor(Pawn pawn) { return GoldenPlugStatueRenderUtility.RecoloredGold(GoldenPlugStatueRenderUtility.BodyGraphic(pawn, tree)); }
    }

    public class PawnRenderNode_GoldenStatueBodySheen : PawnRenderNode
    {
        public PawnRenderNode_GoldenStatueBodySheen(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree) : base(pawn, props, tree) { }
        public override Graphic GraphicFor(Pawn pawn)
        {
            return GoldenPlugStatueRenderUtility.SheenGraphic(GoldenPlugStatueRenderUtility.BodyGlossPath(pawn), GoldenPlugStatueRenderUtility.BodyGraphic(pawn, tree));
        }
    }

    public class PawnRenderNode_GoldenStatueHead : PawnRenderNode
    {
        public PawnRenderNode_GoldenStatueHead(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree) : base(pawn, props, tree) { }
        public override Graphic GraphicFor(Pawn pawn) { return GoldenPlugStatueRenderUtility.RecoloredGold(GoldenPlugStatueRenderUtility.HeadGraphic(pawn, tree)); }
    }

    public class PawnRenderNode_GoldenStatueHeadSheen : PawnRenderNode
    {
        public PawnRenderNode_GoldenStatueHeadSheen(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree) : base(pawn, props, tree) { }
        public override Graphic GraphicFor(Pawn pawn)
        {
            return GoldenPlugStatueRenderUtility.SheenGraphic("RDF/Anomaly/GoldenPlug/Coating/HeadGloss", GoldenPlugStatueRenderUtility.HeadGraphic(pawn, tree));
        }
    }

    public class PawnRenderNode_GoldenStatueHair : PawnRenderNode
    {
        public PawnRenderNode_GoldenStatueHair(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree) : base(pawn, props, tree) { }
        public override Graphic GraphicFor(Pawn pawn) { return GoldenPlugStatueRenderUtility.RecoloredGold(GoldenPlugStatueRenderUtility.HairGraphic(pawn, tree)); }
    }

    public class PawnRenderNodeWorker_GoldenStatue : PawnRenderNodeWorker
    {
        public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
        {
            return base.CanDrawNow(node, parms) && GoldenPlugStatueUtility.IsStatue(parms.pawn);
        }
    }

    [StaticConstructorOnStartup]
    internal static class GoldenPlugStatueSizedApparelBootstrap
    {
        static GoldenPlugStatueSizedApparelBootstrap()
        {
            try
            {
                Harmony harmony = new Harmony("rdf.rubberdollfactory.anomaly.goldenplug.statue.sizedapparel.v04a1r3");
                int patched = 0;

                // Copy the proven two-hook strategy from the locked RDF Furniture coating
                // bridge. GraphicFor catches SA anatomy nodes directly; worker GetGraphic
                // catches the final exact breast/genital/belly/inflation graphic after SA
                // has chosen size, pose, body type and inflation state.
                Type nodeType = MimicOptionalTypeCache.Get("SizedApparel.SizedApparelRenderNode");
                if (nodeType != null)
                {
                    MethodInfo target = nodeType.GetMethod("GraphicFor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                        null, new Type[] { typeof(Pawn) }, null);
                    MethodInfo postfix = typeof(GoldenPlugStatueSizedApparelBootstrap).GetMethod("GraphicForPostfix", BindingFlags.Static | BindingFlags.NonPublic);
                    if (target != null && postfix != null)
                    {
                        HarmonyMethod hm = new HarmonyMethod(postfix); hm.priority = Priority.Last;
                        harmony.Patch(target, null, hm);
                        patched++;
                    }
                }

                Type workerType = MimicOptionalTypeCache.Get("SizedApparel.SizedApparelRenderNodeWorker");
                if (workerType != null)
                {
                    MethodInfo workerTarget = workerType.GetMethod("GetGraphic", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                        null, new Type[] { typeof(PawnRenderNode), typeof(PawnDrawParms) }, null);
                    MethodInfo workerPostfix = typeof(GoldenPlugStatueSizedApparelBootstrap).GetMethod("WorkerGetGraphicPostfix", BindingFlags.Static | BindingFlags.NonPublic);
                    if (workerTarget != null && workerPostfix != null)
                    {
                        HarmonyMethod hm = new HarmonyMethod(workerPostfix); hm.priority = Priority.Last;
                        harmony.Patch(workerTarget, null, hm);
                        patched++;
                    }
                }

                if (patched > 0)
                    Log.Message("[RDF Anomaly] v0.4a1r3 Golden Statue Sized Apparel gold coverage active (breasts/genitals/belly/inflation; hooks=" + patched + ").");
            }
            catch (Exception ex) { Log.Warning("[RDF Anomaly] Golden Statue Sized Apparel tint bridge failed: " + ex.Message); }
        }

        private static void GraphicForPostfix(object[] __args, ref Graphic __result)
        {
            if (__result == null || __args == null) return;
            Pawn pawn = null;
            for (int i = 0; i < __args.Length; i++) { pawn = __args[i] as Pawn; if (pawn != null) break; }
            ApplyGold(pawn, ref __result);
        }

        private static void WorkerGetGraphicPostfix(PawnRenderNode node, PawnDrawParms parms, ref Graphic __result)
        {
            ApplyGold(parms.pawn, ref __result);
        }

        private static void ApplyGold(Pawn pawn, ref Graphic graphic)
        {
            if (graphic == null || !GoldenPlugStatueUtility.IsStatue(pawn)) return;
            Graphic gold = GoldenPlugStatueRenderUtility.RecoloredGold(graphic);
            if (gold != null) graphic = gold;
        }
    }

    [StaticConstructorOnStartup]
    internal static class GoldenPlugStatueStasisBootstrap
    {
        private static readonly FieldInfo HealthPawnField = AccessTools.Field(typeof(Pawn_HealthTracker), "pawn");
        private static readonly FieldInfo NeedsPawnField = AccessTools.Field(typeof(Pawn_NeedsTracker), "pawn");
        private static readonly FieldInfo JobsPawnField = AccessTools.Field(typeof(Pawn_JobTracker), "pawn");
        private static readonly FieldInfo AgePawnField = AccessTools.Field(typeof(Pawn_AgeTracker), "pawn");

        static GoldenPlugStatueStasisBootstrap()
        {
            try
            {
                Harmony harmony = new Harmony("rdf.rubberdollfactory.anomaly.goldenplug.statues.v04a1r3");
                int patched = 0;
                MethodInfo takeDamage = typeof(Thing).GetMethod("TakeDamage", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[] { typeof(DamageInfo) }, null);
                if (takeDamage != null) { harmony.Patch(takeDamage, new HarmonyMethod(typeof(GoldenPlugStatueStasisBootstrap), "TakeDamagePrefix")); patched++; }
                MethodInfo threat = typeof(Pawn).GetMethod("ThreatDisabled", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[] { typeof(Pawn) }, null);
                if (threat != null) { harmony.Patch(threat, new HarmonyMethod(typeof(GoldenPlugStatueStasisBootstrap), "ThreatDisabledPrefix")); patched++; }
                MethodInfo posture = typeof(Pawn).GetMethod("GetPosture", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                MethodInfo posturePostfix = typeof(GoldenPlugStatueStasisBootstrap).GetMethod("PosturePostfix", BindingFlags.Static | BindingFlags.NonPublic);
                if (posture != null && posturePostfix != null) { harmony.Patch(posture, null, new HarmonyMethod(posturePostfix)); patched++; }
                patched += PatchTickMethods(harmony, typeof(Pawn_HealthTracker), "HealthTick", "HealthTickPrefix");
                patched += PatchTickMethods(harmony, typeof(Pawn_NeedsTracker), "NeedsTrackerTick", "NeedsTickPrefix");
                patched += PatchTickMethods(harmony, typeof(Pawn_JobTracker), "JobTrackerTick", "JobsTickPrefix");
                MethodInfo addPrefix = typeof(GoldenPlugStatueStasisBootstrap).GetMethod("AddHediffPrefix", BindingFlags.Static | BindingFlags.NonPublic);
                MethodInfo removePrefix = typeof(GoldenPlugStatueStasisBootstrap).GetMethod("RemoveHediffPrefix", BindingFlags.Static | BindingFlags.NonPublic);
                MethodInfo[] healthMethods = typeof(Pawn_HealthTracker).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                for (int i = 0; i < healthMethods.Length; i++)
                {
                    MethodInfo m = healthMethods[i];
                    if (m == null) continue;
                    if (m.Name == "AddHediff" && addPrefix != null) { harmony.Patch(m, new HarmonyMethod(addPrefix)); patched++; }
                    else if (m.Name == "RemoveHediff" && removePrefix != null) { harmony.Patch(m, new HarmonyMethod(removePrefix)); patched++; }
                }
                MethodInfo reservationPrefix = typeof(GoldenPlugStatueStasisBootstrap).GetMethod("ReservationPrefix", BindingFlags.Static | BindingFlags.NonPublic);
                MethodInfo[] reservationMethods = typeof(ReservationUtility).GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                for (int i = 0; i < reservationMethods.Length; i++)
                {
                    MethodInfo m = reservationMethods[i];
                    if (m != null && m.Name == "CanReserve" && m.ReturnType == typeof(bool) && reservationPrefix != null)
                    {
                        harmony.Patch(m, new HarmonyMethod(reservationPrefix));
                        patched++;
                    }
                }
                MethodInfo[] pawnMethods = typeof(Pawn).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                for (int i = 0; i < pawnMethods.Length; i++)
                {
                    if (pawnMethods[i].Name == "Kill") { harmony.Patch(pawnMethods[i], new HarmonyMethod(typeof(GoldenPlugStatueStasisBootstrap), "KillPrefix")); patched++; }
                }
                MethodInfo[] ageMethods = typeof(Pawn_AgeTracker).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                for (int i = 0; i < ageMethods.Length; i++)
                {
                    if (ageMethods[i].Name.IndexOf("AgeTick", StringComparison.Ordinal) >= 0) { harmony.Patch(ageMethods[i], new HarmonyMethod(typeof(GoldenPlugStatueStasisBootstrap), "AgeTickPrefix")); patched++; }
                }
                patched += PatchCarryTracker(harmony);
                patched += PatchOptionalRjw(harmony);
                Log.Message("[RDF Anomaly] v0.4a1r3 Golden Plug upright/front statue stasis guards installed; patches=" + patched + ".");
            }
            catch (Exception ex) { Log.Warning("[RDF Anomaly] Golden Plug statue stasis bootstrap failed: " + ex); }
        }

        private static int PatchTickMethods(Harmony harmony, Type type, string stem, string prefixName)
        {
            MethodInfo prefix = typeof(GoldenPlugStatueStasisBootstrap).GetMethod(prefixName, BindingFlags.Static | BindingFlags.NonPublic);
            if (prefix == null) return 0;
            int count = 0;
            MethodInfo[] methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo m = methods[i];
                if (m == null || m.Name.IndexOf(stem, StringComparison.Ordinal) < 0) continue;
                harmony.Patch(m, new HarmonyMethod(prefix));
                count++;
            }
            return count;
        }

        private static int PatchCarryTracker(Harmony harmony)
        {
            MethodInfo prefix = typeof(GoldenPlugStatueStasisBootstrap).GetMethod("CarryPrefix", BindingFlags.Static | BindingFlags.NonPublic);
            if (prefix == null) return 0;
            int count = 0;
            MethodInfo[] methods = typeof(Pawn_CarryTracker).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo m = methods[i];
                if (m == null || m.Name != "TryStartCarry" || m.ReturnType != typeof(bool)) continue;
                harmony.Patch(m, new HarmonyMethod(prefix));
                count++;
            }
            return count;
        }

        private static bool CarryPrefix(object[] __args, ref bool __result)
        {
            if (__args == null) return true;
            for (int i = 0; i < __args.Length; i++)
            {
                Pawn pawn = __args[i] as Pawn;
                if (pawn == null) { Thing thing = __args[i] as Thing; pawn = thing as Pawn; }
                if (!GoldenPlugStatueUtility.IsStatue(pawn)) continue;
                __result = false;
                return false;
            }
            return true;
        }

        private static int PatchOptionalRjw(Harmony harmony)
        {
            Type xxx = MimicOptionalTypeCache.Get("rjw.xxx");
            if (xxx == null) return 0;
            MethodInfo prefix = typeof(GoldenPlugStatueStasisBootstrap).GetMethod("RjwPawnEligibilityPrefix", BindingFlags.Static | BindingFlags.NonPublic);
            int count = 0;
            string[] names = new string[] { "IsTargetPawnOkay", "is_healthy", "is_healthy_enough", "is_not_dying", "can_fuck", "can_be_fucked" };
            MethodInfo[] methods = xxx.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo m = methods[i];
                if (m == null || m.ReturnType != typeof(bool)) continue;
                bool wanted = false;
                for (int n = 0; n < names.Length; n++) if (m.Name == names[n]) { wanted = true; break; }
                if (!wanted) continue;
                ParameterInfo[] pars = m.GetParameters();
                if (pars.Length == 0 || pars[0].ParameterType != typeof(Pawn)) continue;
                harmony.Patch(m, new HarmonyMethod(prefix));
                count++;
            }
            return count;
        }

        private static bool TakeDamagePrefix(Thing __instance, ref DamageWorker.DamageResult __result)
        {
            Pawn pawn = __instance as Pawn;
            if (!GoldenPlugStatueUtility.IsStatue(pawn)) return true;
            __result = new DamageWorker.DamageResult();
            return false;
        }

        private static bool KillPrefix(Pawn __instance) { return !GoldenPlugStatueUtility.IsStatue(__instance); }

        private static bool ThreatDisabledPrefix(Pawn __instance, ref bool __result)
        {
            if (!GoldenPlugStatueUtility.IsStatue(__instance)) return true;
            __result = true;
            return false;
        }

        private static void PosturePostfix(Pawn __instance, ref PawnPosture __result)
        {
            if (GoldenPlugStatueUtility.IsStatue(__instance)) __result = PawnPosture.Standing;
        }

        // Harmony can inject the private tracker field directly via ___pawn.
        // This removes FieldInfo.GetValue from Health/Needs/Jobs/Age hot paths.
        private static bool HealthTickPrefix(Pawn ___pawn)
        {
            return !GoldenPlugStatueUtility.IsStatue(___pawn);
        }

        private static bool NeedsTickPrefix(Pawn ___pawn)
        {
            return !GoldenPlugStatueUtility.IsStatue(___pawn);
        }

        private static bool JobsTickPrefix(Pawn ___pawn)
        {
            return !GoldenPlugStatueUtility.IsStatue(___pawn);
        }

        private static bool AgeTickPrefix(Pawn ___pawn)
        {
            return !GoldenPlugStatueUtility.IsStatue(___pawn);
        }

        private static bool AddHediffPrefix(Pawn ___pawn, object[] __args)
        {
            if (!GoldenPlugStatueUtility.IsStatue(___pawn)) return true;
            // A statue's health state is frozen. Existing injuries remain exactly as they
            // were, but new injuries/diseases/foreign Hediffs cannot be added during stasis.
            return false;
        }

        private static bool RemoveHediffPrefix(Pawn ___pawn, object[] __args)
        {
            if (GoldenPlugStatueUtility.StatueRemovalAllowed) return true;
            // Visible in-place stasis preserves the exact health record. Nothing may
            // cure/remove an existing Hediff until the dedicated thaw/release scope runs.
            if (GoldenPlugStatueUtility.IsStatue(___pawn)) return false;
            return true;
        }

        private static bool ReservationPrefix(object[] __args, ref bool __result)
        {
            if (__args == null) return true;
            for (int i = 0; i < __args.Length; i++)
            {
                Pawn direct = __args[i] as Pawn;
                if (GoldenPlugStatueUtility.IsStatue(direct)) { __result = false; return false; }
                if (__args[i] is LocalTargetInfo)
                {
                    LocalTargetInfo target = (LocalTargetInfo)__args[i];
                    Pawn targetPawn = target.Thing as Pawn;
                    if (GoldenPlugStatueUtility.IsStatue(targetPawn)) { __result = false; return false; }
                }
            }
            return true;
        }

        private static bool RjwPawnEligibilityPrefix(object[] __args, ref bool __result)
        {
            if (__args == null || __args.Length == 0) return true;
            for (int i = 0; i < __args.Length; i++)
            {
                Pawn pawn = __args[i] as Pawn;
                if (!GoldenPlugStatueUtility.IsStatue(pawn)) continue;
                __result = false;
                return false;
            }
            return true;
        }
    }

    [StaticConstructorOnStartup]
    internal static class GoldenPlugWearBootstrap
    {
        private static readonly FieldInfo ApparelTrackerPawnField = AccessTools.Field(typeof(Pawn_ApparelTracker), "pawn");

        static GoldenPlugWearBootstrap()
        {
            try
            {
                Harmony harmony = new Harmony("rdf.rubberdollfactory.anomaly.goldenplug.v04a1r1");
                MethodInfo postfix = typeof(GoldenPlugWearBootstrap).GetMethod("WearPostfix", BindingFlags.Static | BindingFlags.NonPublic);
                MethodInfo[] methods = typeof(Pawn_ApparelTracker).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                int patched = 0;
                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo m = methods[i];
                    if (m == null || m.Name != "Wear") continue;
                    ParameterInfo[] p = m.GetParameters();
                    if (p.Length == 0 || p[0].ParameterType != typeof(Apparel)) continue;
                    harmony.Patch(m, null, new HarmonyMethod(postfix));
                    patched++;
                }
                Log.Message("[RDF Anomaly] v0.4a1r1 Golden Plug native RJW-apparel bridge ready; Pawn_ApparelTracker.Wear overloads patched=" + patched + ".");
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Golden Plug wear bridge failed: " + ex);
            }
        }

        private static void WearPostfix(Pawn_ApparelTracker __instance, object[] __args)
        {
            if (__instance == null || __args == null || __args.Length == 0) return;
            Apparel apparel = __args[0] as Apparel;
            if (!GoldenPlugUtility.IsGoldenPlug(apparel)) return;
            Pawn pawn = ApparelTrackerPawnField == null ? null : ApparelTrackerPawnField.GetValue(__instance) as Pawn;
            if (pawn == null || apparel.Wearer != pawn) return;
            Hediff_GoldenPlugInterest h = GoldenPlugUtility.EnsureInterest(pawn, GoldenPlugUtility.InitialInterest);
            GoldenPlugUtility.ClearWithdrawal(pawn);
            if (h != null && PawnUtility.ShouldSendNotificationAbout(pawn))
                Messages.Message(pawn.LabelShort + " feels an immediate attachment to the golden plug.", pawn, MessageTypeDefOf.NeutralEvent, false);
        }
    }

    // =====================================================================
    // RDF Anomaly v0.4b0b - Metallic Heart FLOOR / MISSING / COATING TEST
    //
    // Vanilla Anomaly remains authoritative for tendril growth. This bridge
    // redirects only the RDF Heart's Fleshmass/Flesh targets, suppresses the
    // Vanilla special-mass + fleshbeast outputs in this foundation phase, and
    // leaves the later RDF Slime/Spider/Arachne escalation for its own pass.
    // =====================================================================

    internal sealed class MetallicHeartDefSwapState
    {
        public readonly List<MetallicHeartDefSwapEntry> Entries = new List<MetallicHeartDefSwapEntry>();
        public bool Active;
        public object Owner;
    }

    internal sealed class MetallicHeartDefSwapEntry
    {
        public FieldInfo Field;
        public object Previous;
    }

    internal static class MetallicHeartVanillaBridge
    {
        private static readonly object cacheLock = new object();
        private static List<FieldInfo> candidateFields;
        private static ThingDef metallicHeart;
        private static ThingDef metallicHeartSpawner;
        private static ThingDef metallicMass;
        private static ThingDef metallicMassActive;
        private static TerrainDef metallicFlesh;
        private static readonly HashSet<string> defenderAccumulatorLog = new HashSet<string>();
        [ThreadStatic] private static int scopedDepth;

        public static int ScopedDepth { get { return scopedDepth; } }

        private static ThingDef MetallicHeart { get { if (metallicHeart == null) metallicHeart = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MetallicFleshmassHeart"); return metallicHeart; } }
        private static ThingDef MetallicHeartSpawner { get { if (metallicHeartSpawner == null) metallicHeartSpawner = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MetallicFleshmassHeartSpawner"); return metallicHeartSpawner; } }
        private static ThingDef MetallicMass { get { if (metallicMass == null) metallicMass = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MetallicFleshmass"); return metallicMass; } }
        private static ThingDef MetallicMassActive { get { if (metallicMassActive == null) metallicMassActive = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MetallicFleshmass_Active"); return metallicMassActive; } }
        private static TerrainDef MetallicFlesh { get { if (metallicFlesh == null) metallicFlesh = DefDatabase<TerrainDef>.GetNamedSilentFail("RDF_MetallicFlesh"); return metallicFlesh; } }

        public static bool IsMetallicContext(object instance)
        {
            Thing thing = instance as Thing;
            if (thing == null)
            {
                ThingComp comp = instance as ThingComp;
                if (comp != null) thing = comp.parent;
            }
            if (thing == null || thing.def == null) return false;
            string n = thing.def.defName;
            return n == "RDF_MetallicFleshmassHeart" || n == "RDF_MetallicFleshmass" || n == "RDF_MetallicFleshmass_Active";
        }

        public static TerrainDef ResolveMetallicTerrain(TerrainDef terrain)
        {
            if (terrain != null && terrain.defName == "Flesh" && ScopedDepth > 0 && MetallicFlesh != null) return MetallicFlesh;
            return terrain;
        }

        // Vanilla keeps an internal fleshbeast accumulator in CompFleshmassHeart.
        // The XML point curve is already zero; this additionally clears any runtime
        // accumulator/threshold state so dev-growth and save state cannot leak Vanilla
        // defenders into the RDF foundation test.
        public static void SuppressVanillaDefenderAccumulator(object instance)
        {
            if (!IsMetallicContext(instance) || instance == null) return;
            Type type = instance.GetType();
            FieldInfo[] fields;
            try { fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic); }
            catch { return; }
            for (int i = 0; i < fields.Length; i++)
            {
                FieldInfo field = fields[i];
                if (field == null || field.IsInitOnly) continue;
                string lower = (field.Name ?? string.Empty).ToLowerInvariant();
                if (lower.IndexOf("fleshbeast", StringComparison.Ordinal) < 0 && lower.IndexOf("defender", StringComparison.Ordinal) < 0) continue;
                try
                {
                    bool threshold = lower.IndexOf("threshold", StringComparison.Ordinal) >= 0;
                    if (field.FieldType == typeof(float)) field.SetValue(instance, threshold ? 999999f : 0f);
                    else if (field.FieldType == typeof(double)) field.SetValue(instance, threshold ? 999999d : 0d);
                    else if (field.FieldType == typeof(int)) field.SetValue(instance, threshold ? 999999 : 0);
                    else continue;
                    string key = type.FullName + "." + field.Name;
                    if (defenderAccumulatorLog.Add(key)) Log.Message("[RDF Anomaly] Metallic Heart foundation suppresses Vanilla defender runtime field " + key + ".");
                }
                catch { }
            }
        }

        private static void EnsureCandidateFields()
        {
            if (candidateFields != null) return;
            lock (cacheLock)
            {
                if (candidateFields != null) return;
                List<FieldInfo> found = new List<FieldInfo>();
                Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
                for (int a = 0; a < assemblies.Length; a++)
                {
                    Type[] types;
                    try { types = assemblies[a].GetTypes(); }
                    catch (ReflectionTypeLoadException rtl) { types = rtl.Types; }
                    catch { continue; }
                    if (types == null) continue;
                    for (int t = 0; t < types.Length; t++)
                    {
                        Type type = types[t]; if (type == null) continue;
                        FieldInfo[] fields;
                        try { fields = type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic); }
                        catch { continue; }
                        for (int f = 0; f < fields.Length; f++)
                        {
                            FieldInfo field = fields[f];
                            if (field == null || field.IsLiteral || field.IsInitOnly) continue;
                            if (field.FieldType == typeof(ThingDef) && (field.Name == "Fleshmass" || field.Name == "Fleshmass_Active" || field.Name == "FleshmassHeart" || field.Name == "FleshmassHeartSpawner")) found.Add(field);
                            else if (field.FieldType == typeof(TerrainDef) && field.Name == "Flesh") found.Add(field);
                        }
                    }
                }
                candidateFields = found;
            }
        }

        public static MetallicHeartDefSwapState Begin(object instance)
        {
            return BeginScoped(instance, false);
        }

        // RDF 1.0.7A: Vanilla IncidentWorker_FleshmassHeart first creates a
        // FleshmassHeartSpawner.  The incident scope therefore redirects both
        // the Heart and its delayed ground-spawner only for this one execution.
        // Vanilla defs are restored immediately afterwards.
        public static MetallicHeartDefSwapState BeginIncident()
        {
            return BeginScoped(null, true);
        }

        private static MetallicHeartDefSwapState BeginScoped(object instance, bool incidentScope)
        {
            MetallicHeartDefSwapState state = new MetallicHeartDefSwapState();
            state.Owner = instance;
            if (!incidentScope && !IsMetallicContext(instance)) return state;
            if (instance != null) SuppressVanillaDefenderAccumulator(instance);
            EnsureCandidateFields();
            if (MetallicHeart == null || MetallicMass == null || MetallicMassActive == null || MetallicFlesh == null) return state;
            if (incidentScope && MetallicHeartSpawner == null) return state;

            for (int i = 0; i < candidateFields.Count; i++)
            {
                FieldInfo field = candidateFields[i]; object replacement = null;
                if (field.FieldType == typeof(ThingDef))
                {
                    if (field.Name == "Fleshmass") replacement = MetallicMass;
                    else if (field.Name == "Fleshmass_Active") replacement = MetallicMassActive;
                    else if (field.Name == "FleshmassHeart") replacement = MetallicHeart;
                    else if (field.Name == "FleshmassHeartSpawner" && MetallicHeartSpawner != null) replacement = MetallicHeartSpawner;
                }
                else if (field.FieldType == typeof(TerrainDef) && field.Name == "Flesh") replacement = MetallicFlesh;
                if (replacement == null) continue;
                try
                {
                    MetallicHeartDefSwapEntry entry = new MetallicHeartDefSwapEntry(); entry.Field = field; entry.Previous = field.GetValue(null);
                    state.Entries.Add(entry); field.SetValue(null, replacement);
                }
                catch (Exception ex) { Log.Warning("[RDF Anomaly] Metallic Heart could not redirect " + field.DeclaringType.FullName + "." + field.Name + ": " + ex.Message); }
            }
            state.Active = true; scopedDepth++; return state;
        }

        public static void End(MetallicHeartDefSwapState state)
        {
            if (state == null || !state.Active) return;
            SuppressVanillaDefenderAccumulator(state.Owner);
            for (int i = state.Entries.Count - 1; i >= 0; i--)
            {
                try { state.Entries[i].Field.SetValue(null, state.Entries[i].Previous); }
                catch (Exception ex) { Log.Warning("[RDF Anomaly] Metallic Heart could not restore DefOf field: " + ex.Message); }
            }
            scopedDepth = Math.Max(0, scopedDepth - 1); state.Active = false;
        }

        public static bool IsVanillaFleshbeastDefender(Pawn pawn)
        {
            if (pawn == null || pawn.kindDef == null) return false;
            string n = pawn.kindDef.defName;
            return n == "Fingerspike" || n == "Toughspike" || n == "Trispike" || n == "Bulbfreak";
        }

        public static int CandidateFieldCount { get { EnsureCandidateFields(); return candidateFields == null ? 0 : candidateFields.Count; } }
    }

    // v0.4b0c: Vanilla Anomaly's Fleshmass Heart does not place TerrainDefOf.Flesh
    // during normal tendril growth. RDF therefore attaches its bloom terrain directly
    // to the VANILLA-created RDF wall segment spawn. This does not create a second
    // growth timer/pathfinder; it only paints the floor around the segment Vanilla just grew.
    internal static class MetallicHeartBloomUtility
    {
        private static TerrainDef metallicFlesh;
        private static TerrainDef MetallicFlesh
        {
            get
            {
                if (metallicFlesh == null) metallicFlesh = DefDatabase<TerrainDef>.GetNamedSilentFail("RDF_MetallicFlesh");
                return metallicFlesh;
            }
        }

        public static bool IsMetallicMassOrHeart(Thing thing)
        {
            if (thing == null || thing.def == null) return false;
            string n = thing.def.defName;
            return n == "RDF_MetallicFleshmass" || n == "RDF_MetallicFleshmass_Active" || n == "RDF_MetallicFleshmassHeart";
        }

        public static void PaintForSpawnedThing(Thing thing)
        {
            if (!IsMetallicMassOrHeart(thing) || !thing.Spawned || thing.Map == null || MetallicFlesh == null) return;
            Map map = thing.Map;
            CellRect rect = thing.OccupiedRect();
            int radius = thing.def.defName == "RDF_MetallicFleshmassHeart" ? 2 : 1;
            int minX = rect.minX - radius;
            int maxX = rect.maxX + radius;
            int minZ = rect.minZ - radius;
            int maxZ = rect.maxZ + radius;
            for (int x = minX; x <= maxX; x++)
            {
                for (int z = minZ; z <= maxZ; z++)
                {
                    IntVec3 c = new IntVec3(x, 0, z);
                    if (!c.InBounds(map)) continue;
                    // Keep other edifices authoritative. The growing RDF mass itself and
                    // open floor receive the bloom, making it visible along the tendril edge.
                    Thing edifice = c.GetEdifice(map);
                    if (edifice != null && !IsMetallicMassOrHeart(edifice)) continue;
                    try
                    {
                        if (map.terrainGrid.TerrainAt(c) != MetallicFlesh)
                            map.terrainGrid.SetTerrain(c, MetallicFlesh);
                    }
                    catch (Exception ex)
                    {
                        Log.WarningOnce("[RDF Anomaly] Metallic bloom could not set terrain: " + ex.Message, 90416021);
                    }
                }
            }
        }
    }


    public class RDFMetallicCaptureDecayThingRecord : IExposable
    {
        public Thing thing;
        public int removeTick;

        public void ExposeData()
        {
            Scribe_References.Look(ref thing, "thing");
            Scribe_Values.Look(ref removeTick, "removeTick", 0);
        }
    }

    public class RDFMetallicCaptureDecayTerrainRecord : IExposable
    {
        public int x;
        public int z;
        public int removeTick;

        public void ExposeData()
        {
            Scribe_Values.Look(ref x, "x", 0);
            Scribe_Values.Look(ref z, "z", 0);
            Scribe_Values.Look(ref removeTick, "removeTick", 0);
        }
    }

    public class RDFMetallicCaptureDecayBatch : IExposable
    {
        public int startTick;
        public int endTick;
        public List<RDFMetallicCaptureDecayThingRecord> things = new List<RDFMetallicCaptureDecayThingRecord>();
        public List<RDFMetallicCaptureDecayTerrainRecord> terrain = new List<RDFMetallicCaptureDecayTerrainRecord>();

        public void ExposeData()
        {
            Scribe_Values.Look(ref startTick, "startTick", 0);
            Scribe_Values.Look(ref endTick, "endTick", 0);
            Scribe_Collections.Look(ref things, "things", LookMode.Deep);
            Scribe_Collections.Look(ref terrain, "terrain", LookMode.Deep);
            if (things == null) things = new List<RDFMetallicCaptureDecayThingRecord>();
            if (terrain == null) terrain = new List<RDFMetallicCaptureDecayTerrainRecord>();
        }
    }

    public class MapComponent_RDFMetallicHeartCaptureDecay : MapComponent
    {
        private List<RDFMetallicCaptureDecayBatch> batches = new List<RDFMetallicCaptureDecayBatch>();
        private static TerrainDef bloomDef;
        private static ThingDef massDef;
        private static ThingDef activeMassDef;
        private static ThingDef nodeDef;
        private static ThingDef sinkholeDef;

        public MapComponent_RDFMetallicHeartCaptureDecay(Map map) : base(map) { }

        private static TerrainDef BloomDef
        {
            get { if (bloomDef == null) bloomDef = DefDatabase<TerrainDef>.GetNamedSilentFail("RDF_MetallicFlesh"); return bloomDef; }
        }
        private static ThingDef MassDef
        {
            get { if (massDef == null) massDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MetallicFleshmass"); return massDef; }
        }
        private static ThingDef ActiveMassDef
        {
            get { if (activeMassDef == null) activeMassDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MetallicFleshmass_Active"); return activeMassDef; }
        }
        private static ThingDef NodeDef
        {
            get { if (nodeDef == null) nodeDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MetallicCoatingNode"); return nodeDef; }
        }
        private static ThingDef SinkholeDef
        {
            get { if (sinkholeDef == null) sinkholeDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MetallicSinkhole"); return sinkholeDef; }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref batches, "rdfMetallicHeartCaptureDecayBatches", LookMode.Deep);
            if (batches == null) batches = new List<RDFMetallicCaptureDecayBatch>();
        }

        public bool IsThingDecaying(Thing thing)
        {
            if (thing == null || batches == null) return false;
            for (int i = 0; i < batches.Count; i++)
            {
                RDFMetallicCaptureDecayBatch batch = batches[i];
                if (batch == null || batch.things == null) continue;
                for (int j = 0; j < batch.things.Count; j++)
                {
                    RDFMetallicCaptureDecayThingRecord record = batch.things[j];
                    if (record != null && record.thing == thing) return true;
                }
            }
            return false;
        }

        public void BeginFromCapturedHeart(Thing heart, int durationTicks)
        {
            if (heart == null || !heart.Spawned || heart.Map != map || BloomDef == null) return;
            durationTicks = Math.Max(2500, durationTicks);
            HashSet<IntVec3> networkCells = CollectConnectedBloom(heart);
            if (networkCells.Count == 0)
            {
                if (Prefs.DevMode) Log.Warning("[RDF Anomaly] Captured Heart decay found no connected metallic bloom cells; no cleanup batch was created.");
                return;
            }

            int now = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            RDFMetallicCaptureDecayBatch batch = new RDFMetallicCaptureDecayBatch();
            batch.startTick = now;
            batch.endTick = now + durationTicks;
            HashSet<Thing> tracked = new HashSet<Thing>();

            AddTrackedThings(batch, tracked, networkCells, MassDef, now, durationTicks);
            AddTrackedThings(batch, tracked, networkCells, ActiveMassDef, now, durationTicks);
            AddTrackedThings(batch, tracked, networkCells, NodeDef, now, durationTicks);
            AddTrackedThings(batch, tracked, networkCells, SinkholeDef, now, durationTicks);

            foreach (IntVec3 cell in networkCells)
            {
                RDFMetallicCaptureDecayTerrainRecord record = new RDFMetallicCaptureDecayTerrainRecord();
                record.x = cell.x;
                record.z = cell.z;
                record.removeTick = RandomDecayTick(now, durationTicks);
                batch.terrain.Add(record);
            }

            if (batch.things.Count == 0 && batch.terrain.Count == 0) return;
            batches.Add(batch);

            Messages.Message("With the living latex heart captured, its abandoned metallic bloom has begun to die back. The connected mass, nodes and sinkholes will fade away over about 5 RimWorld days.", new TargetInfo(heart.Position, map), MessageTypeDefOf.PositiveEvent, false);
            if (Prefs.DevMode)
                Log.Message("[RDF Anomaly] v0.4b0k5 capture decay started: " + batch.things.Count + " tracked structures, " + batch.terrain.Count + " bloom cells, duration=" + durationTicks + " ticks.");
        }

        private HashSet<IntVec3> CollectConnectedBloom(Thing heart)
        {
            HashSet<IntVec3> cells = new HashSet<IntVec3>();
            Queue<IntVec3> queue = new Queue<IntVec3>();
            CellRect rect = heart.OccupiedRect();
            for (int x = rect.minX - 3; x <= rect.maxX + 3; x++)
            {
                for (int z = rect.minZ - 3; z <= rect.maxZ + 3; z++)
                {
                    IntVec3 cell = new IntVec3(x, 0, z);
                    if (!IsBloomCell(cell) || !cells.Add(cell)) continue;
                    queue.Enqueue(cell);
                }
            }

            while (queue.Count > 0)
            {
                IntVec3 current = queue.Dequeue();
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        IntVec3 next = new IntVec3(current.x + dx, 0, current.z + dz);
                        if (!IsBloomCell(next) || !cells.Add(next)) continue;
                        queue.Enqueue(next);
                    }
                }
            }
            return cells;
        }

        private bool IsBloomCell(IntVec3 cell)
        {
            return cell.InBounds(map) && map.terrainGrid.TerrainAt(cell) == BloomDef;
        }

        private static int RandomDecayTick(int startTick, int durationTicks)
        {
            int earliest = startTick + 250;
            int latest = startTick + Math.Max(250, durationTicks);
            return Rand.RangeInclusive(earliest, latest);
        }

        private static bool TouchesNetwork(Thing thing, HashSet<IntVec3> networkCells)
        {
            if (thing == null || !thing.Spawned || networkCells == null || networkCells.Count == 0) return false;
            CellRect rect = thing.OccupiedRect();
            for (int x = rect.minX - 1; x <= rect.maxX + 1; x++)
            {
                for (int z = rect.minZ - 1; z <= rect.maxZ + 1; z++)
                {
                    if (networkCells.Contains(new IntVec3(x, 0, z))) return true;
                }
            }
            return false;
        }

        private void AddTrackedThings(RDFMetallicCaptureDecayBatch batch, HashSet<Thing> tracked, HashSet<IntVec3> networkCells, ThingDef def, int now, int durationTicks)
        {
            if (batch == null || tracked == null || networkCells == null || def == null) return;
            List<Thing> list = map.listerThings.ThingsOfDef(def);
            if (list == null) return;
            for (int i = 0; i < list.Count; i++)
            {
                Thing thing = list[i];
                if (thing == null || thing.Destroyed || !thing.Spawned || !TouchesNetwork(thing, networkCells) || !tracked.Add(thing)) continue;
                Building_RDFMetallicSinkhole sinkhole = thing as Building_RDFMetallicSinkhole;
                if (sinkhole != null) sinkhole.DisarmForCapturedHeartDecay();
                RDFMetallicCaptureDecayThingRecord record = new RDFMetallicCaptureDecayThingRecord();
                record.thing = thing;
                record.removeTick = RandomDecayTick(now, durationTicks);
                batch.things.Add(record);
            }
        }

        public override void MapComponentTick()
        {
            base.MapComponentTick();
            if (batches == null || batches.Count == 0 || Find.TickManager == null) return;
            int now = Find.TickManager.TicksGame;
            if (now % 250 != 0) return;

            for (int i = batches.Count - 1; i >= 0; i--)
            {
                RDFMetallicCaptureDecayBatch batch = batches[i];
                if (batch == null)
                {
                    batches.RemoveAt(i);
                    continue;
                }
                ProcessThingDecay(batch, now);
                ProcessTerrainDecay(batch, now);
                if ((batch.things == null || batch.things.Count == 0) && (batch.terrain == null || batch.terrain.Count == 0))
                    batches.RemoveAt(i);
            }
        }

        private void ProcessThingDecay(RDFMetallicCaptureDecayBatch batch, int now)
        {
            if (batch.things == null) return;
            for (int i = batch.things.Count - 1; i >= 0; i--)
            {
                RDFMetallicCaptureDecayThingRecord record = batch.things[i];
                Thing thing = record == null ? null : record.thing;
                if (thing == null || thing.Destroyed || !thing.Spawned || thing.Map != map)
                {
                    batch.things.RemoveAt(i);
                    continue;
                }
                if (now < record.removeTick) continue;
                thing.Destroy(DestroyMode.Vanish);
                batch.things.RemoveAt(i);
            }
        }

        private void ProcessTerrainDecay(RDFMetallicCaptureDecayBatch batch, int now)
        {
            if (batch.terrain == null || BloomDef == null) return;
            for (int i = batch.terrain.Count - 1; i >= 0; i--)
            {
                RDFMetallicCaptureDecayTerrainRecord record = batch.terrain[i];
                if (record == null)
                {
                    batch.terrain.RemoveAt(i);
                    continue;
                }
                IntVec3 cell = new IntVec3(record.x, 0, record.z);
                if (!cell.InBounds(map) || map.terrainGrid.TerrainAt(cell) != BloomDef)
                {
                    batch.terrain.RemoveAt(i);
                    continue;
                }
                if (now < record.removeTick) continue;
                if (map.terrainGrid.CanRemoveTopLayerAt(cell)) map.terrainGrid.RemoveTopLayer(cell, false);
                else map.terrainGrid.SetTerrain(cell, TerrainDefOf.Soil);
                batch.terrain.RemoveAt(i);
            }
        }
    }

    internal static class MetallicHeartCaptureDecayUtility
    {
        public const int FiveRimWorldDays = 300000;

        public static void Begin(Thing heart)
        {
            if (heart == null || !heart.Spawned || heart.Map == null) return;
            MapComponent_RDFMetallicHeartCaptureDecay component = heart.Map.GetComponent<MapComponent_RDFMetallicHeartCaptureDecay>();
            if (component != null) component.BeginFromCapturedHeart(heart, FiveRimWorldDays);
        }
    }

    [StaticConstructorOnStartup]
    internal static class MetallicHeartCaptureDecayNodeBootstrap
    {
        static MetallicHeartCaptureDecayNodeBootstrap()
        {
            try
            {
                MethodInfo target = AccessTools.Method(typeof(Building_TurretGun), "Tick");
                MethodInfo prefix = typeof(MetallicHeartCaptureDecayNodeBootstrap).GetMethod("Prefix", BindingFlags.Static | BindingFlags.NonPublic);
                if (target != null && prefix != null)
                    new Harmony("rdf.rubberdollfactory.anomaly.metallicheart.capturedecay.v04b0k5").Patch(target, new HarmonyMethod(prefix), null);
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Captured Heart coating-node shutdown hook failed: " + ex.Message);
            }
        }

        private static bool Prefix(Building_TurretGun __instance)
        {
            if (__instance == null || __instance.def == null || __instance.def.defName != "RDF_MetallicCoatingNode" || !__instance.Spawned || __instance.Map == null) return true;
            MapComponent_RDFMetallicHeartCaptureDecay component = __instance.Map.GetComponent<MapComponent_RDFMetallicHeartCaptureDecay>();
            return component == null || !component.IsThingDecaying(__instance);
        }
    }

    [StaticConstructorOnStartup]
    internal static class MetallicHeartVanillaBridgeBootstrap
    {
        private static readonly HashSet<MethodBase> patched = new HashSet<MethodBase>();
        private static bool loggedSuppressedDefender;

        static MetallicHeartVanillaBridgeBootstrap()
        {
            try
            {
                Harmony harmony = new Harmony("rdf.rubberdollfactory.anomaly.metallicheart.v04b0g");
                int count = 0;
                count += PatchGrowthMethods(harmony, "RimWorld.Building_FleshmassHeart");
                count += PatchGrowthMethods(harmony, "RimWorld.CompFleshmassHeart");
                count += PatchGrowthMethods(harmony, "RimWorld.CompGrowsFleshmassTendrils");
                count += PatchGrowthMethods(harmony, "RimWorld.CompFleshmass");
                count += PatchGrowthMethods(harmony, "RimWorld.CompFleshmassBase");
                int terrain = 0; // v0.4b0c: Vanilla Heart growth does not set Flesh terrain; bloom is attached to RDF segment spawn.
                int special = PatchSpecialMass(harmony);
                int defender = PatchGenSpawn(harmony);
                int draw = PatchHeartDraw(harmony);
                Log.Message("[RDF Anomaly] v0.4b0g Metallic Heart bridge installed; execution=" + count + ", terrain=" + terrain + ", special-mass suppress=" + special + ", Vanilla-defender suppress=" + defender + ", draw=" + draw + ", bridge fields=" + MetallicHeartVanillaBridge.CandidateFieldCount + ".");
            }
            catch (Exception ex) { Log.Error("[RDF Anomaly] v0.4b0b Metallic Heart bridge failed: " + ex); }
        }

        private static int PatchGrowthMethods(Harmony harmony, string typeName)
        {
            Type type = AccessTools.TypeByName(typeName); if (type == null) return 0;
            MethodInfo prefix = typeof(MetallicHeartVanillaBridgeBootstrap).GetMethod("ExecutionPrefix", BindingFlags.Static | BindingFlags.NonPublic);
            MethodInfo finalizer = typeof(MetallicHeartVanillaBridgeBootstrap).GetMethod("ExecutionFinalizer", BindingFlags.Static | BindingFlags.NonPublic);
            if (prefix == null || finalizer == null) return 0;
            int count = 0;
            MethodInfo[] methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo method = methods[i]; if (method == null || method.IsAbstract || method.ContainsGenericParameters || patched.Contains(method)) continue;
                string lower = (method.Name ?? string.Empty).ToLowerInvariant();
                bool wanted = lower.Contains("tick") || lower.Contains("grow") || lower.Contains("spawn") || lower.Contains("notify");
                if (!wanted) continue;
                try { harmony.Patch(method, new HarmonyMethod(prefix), null, null, new HarmonyMethod(finalizer)); patched.Add(method); count++; }
                catch (Exception ex) { Log.Warning("[RDF Anomaly] Metallic Heart skipped Vanilla growth hook " + typeName + "." + method.Name + ": " + ex.Message); }
            }
            return count;
        }

        private static bool ExecutionPrefix(object __instance, MethodBase __originalMethod, ref MetallicHeartDefSwapState __state)
        {
            if (MetallicHeartRecoveryUtility.ShouldSuppressVanillaGrowth(__instance))
            {
                string lower = __originalMethod == null || __originalMethod.Name == null ? string.Empty : __originalMethod.Name.ToLowerInvariant();
                // Only stop actual growth/ticking/spawning. Notification methods are
                // allowed to run so Vanilla lifecycle bookkeeping is not accidentally
                // suppressed while the Heart is in its defeated window.
                if (lower.Contains("tick") || lower.Contains("grow") || lower.Contains("spawn"))
                {
                    __state = new MetallicHeartDefSwapState();
                    return false;
                }
            }
            __state = MetallicHeartVanillaBridge.Begin(__instance);
            return true;
        }
        private static Exception ExecutionFinalizer(Exception __exception, MetallicHeartDefSwapState __state) { MetallicHeartVanillaBridge.End(__state); return __exception; }

        private static int PatchTerrainSetter(Harmony harmony)
        {
            MethodInfo target = AccessTools.Method(typeof(TerrainGrid), "SetTerrain", new Type[] { typeof(IntVec3), typeof(TerrainDef) });
            MethodInfo prefix = typeof(MetallicHeartVanillaBridgeBootstrap).GetMethod("TerrainSetPrefix", BindingFlags.Static | BindingFlags.NonPublic);
            if (target == null || prefix == null) return 0;
            try { harmony.Patch(target, new HarmonyMethod(prefix), null, null); return 1; }
            catch (Exception ex) { Log.Warning("[RDF Anomaly] Metallic Heart terrain hook failed: " + ex.Message); return 0; }
        }
        private static void TerrainSetPrefix(ref TerrainDef __1) { __1 = MetallicHeartVanillaBridge.ResolveMetallicTerrain(__1); }

        private static int PatchSpecialMass(Harmony harmony)
        {
            Type type = AccessTools.TypeByName("RimWorld.CompFleshmassHeart"); if (type == null) return 0;
            MethodInfo prefix = typeof(MetallicHeartVanillaBridgeBootstrap).GetMethod("SpecialMassPrefix", BindingFlags.Static | BindingFlags.NonPublic);
            if (prefix == null) return 0; int count = 0;
            MethodInfo[] methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            for (int i = 0; i < methods.Length; i++)
            {
                if (methods[i] == null || methods[i].Name != "TrySpawnSpecialMass") continue;
                try { harmony.Patch(methods[i], new HarmonyMethod(prefix), null); count++; }
                catch (Exception ex) { Log.Warning("[RDF Anomaly] Could not suppress Vanilla TrySpawnSpecialMass: " + ex.Message); }
            }
            return count;
        }
        private static bool SpecialMassPrefix(object __instance)
        {
            // false = skip only for our Heart. Vanilla Anomaly hearts remain untouched.
            return !MetallicHeartVanillaBridge.IsMetallicContext(__instance);
        }

        private static int PatchGenSpawn(Harmony harmony)
        {
            MethodInfo postfix = typeof(MetallicHeartVanillaBridgeBootstrap).GetMethod("GenSpawnPostfix", BindingFlags.Static | BindingFlags.NonPublic);
            if (postfix == null) return 0; int count = 0;
            MethodInfo[] methods = typeof(GenSpawn).GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo method = methods[i]; if (method == null || method.Name != "Spawn" || method.ReturnType != typeof(Thing)) continue;
                ParameterInfo[] ps = method.GetParameters(); if (ps.Length == 0 || !typeof(Thing).IsAssignableFrom(ps[0].ParameterType)) continue;
                try { harmony.Patch(method, null, new HarmonyMethod(postfix)); count++; }
                catch { }
            }
            return count;
        }
        private static void GenSpawnPostfix(ref Thing __result)
        {
            if (__result == null) return;

            // Floor bloom is keyed to the actual RDF segment spawned by Vanilla growth,
            // so it also works when no Vanilla TerrainDef.Flesh call exists.
            if (MetallicHeartBloomUtility.IsMetallicMassOrHeart(__result))
            {
                MetallicHeartBloomUtility.PaintForSpawnedThing(__result);

                // v0.4b0g: an active tendril piece is the actual Vanilla growth event.
                // Notify the nearest RDF heart directly so organic defense growth is
                // tied to successful tendril expansion rather than only a free-running timer.
                if (__result.def != null && __result.def.defName == "RDF_MetallicFleshmass_Active")
                    CompMetallicHeartDefense.NotifyActiveTendrilSpawned(__result);
            }

            if (MetallicHeartVanillaBridge.ScopedDepth <= 0) return;
            Pawn pawn = __result as Pawn;
            if (!MetallicHeartVanillaBridge.IsVanillaFleshbeastDefender(pawn)) return;
            try
            {
                if (pawn.Spawned) pawn.Destroy(DestroyMode.Vanish);
                if (!loggedSuppressedDefender)
                {
                    loggedSuppressedDefender = true;
                    Log.Message("[RDF Anomaly] v0.4b0c suppressed a Vanilla Fleshmass fleshbeast defender during RDF Heart growth. RDF creature escalation is intentionally not active in this foundation build.");
                }
            }
            catch (Exception ex) { Log.Warning("[RDF Anomaly] Could not remove leaked Vanilla Fleshmass defender: " + ex.Message); }
        }

        private static int PatchHeartDraw(Harmony harmony)
        {
            Type type = AccessTools.TypeByName("RimWorld.Building_FleshmassHeart"); if (type == null) return 0;
            MethodInfo target = AccessTools.Method(type, "DrawAt");
            MethodInfo prefix = typeof(MetallicHeartVanillaBridgeBootstrap).GetMethod("HeartDrawPrefix", BindingFlags.Static | BindingFlags.NonPublic);
            if (target == null || prefix == null) return 0;
            try { harmony.Patch(target, new HarmonyMethod(prefix), null, null); return 1; }
            catch (Exception ex) { Log.Warning("[RDF Anomaly] Metallic Heart draw hook failed: " + ex.Message); return 0; }
        }
        private static bool HeartDrawPrefix(object __instance, object[] __args)
        {
            Thing heart = __instance as Thing;
            if (heart == null || heart.def == null || heart.def.defName != "RDF_MetallicFleshmassHeart") return true;
            Vector3 drawLoc = heart.DrawPos;
            if (__args != null && __args.Length > 0 && __args[0] is Vector3) drawLoc = (Vector3)__args[0];
            MetallicHeartRenderUtility.Draw(heart, drawLoc); return false;
        }
    }

    [StaticConstructorOnStartup]
    internal static class MetallicHeartRenderUtility
    {
        private static readonly Graphic Left = GraphicDatabase.Get<Graphic_Single>("RDF/Anomaly/MetallicHeart/Heart/FleshmassHeart_LeftPart", ShaderTypeDefOf.Cutout.Shader, new Vector2(2.15f, 2.15f), Color.white);
        private static readonly Graphic Center = GraphicDatabase.Get<Graphic_Single>("RDF/Anomaly/MetallicHeart/Heart/FleshmassHeart_CentralPart", ShaderTypeDefOf.Cutout.Shader, new Vector2(2.45f, 2.45f), Color.white);
        private static readonly Graphic Right = GraphicDatabase.Get<Graphic_Single>("RDF/Anomaly/MetallicHeart/Heart/FleshmassHeart_RightPart", ShaderTypeDefOf.Cutout.Shader, new Vector2(2.15f, 2.15f), Color.white);
        public static void Draw(Thing heart, Vector3 drawLoc)
        {
            if (heart == null) return;
            Left.Draw(drawLoc + new Vector3(-0.72f, 0.010f, 0f), Rot4.North, heart, 0f);
            Center.Draw(drawLoc + new Vector3(0f, 0.012f, 0f), Rot4.North, heart, 0f);
            Right.Draw(drawLoc + new Vector3(0.72f, 0.011f, 0f), Rot4.North, heart, 0f);
        }
    }

    // =====================================================================
    // Metallic Living Latex Coating - v0.4b0c
    //
    // Render structure is directly adapted from the user-confirmed working
    // RDF Furniture v0.17g16 coating pipeline:
    // - 15 coverage stages
    // - CURRENT pawn body/head/hair graphics remain authoritative
    // - body coating below apparel
    // - BodyType-aligned gloss
    // - Sized Apparel final-current-graphic tinting (incl. belly/inflation)
    // - head/hair only at stages 14-15
    //
    // The mechanics remain specific to Metallic Heart coating: strong movement
    // slow, optional RJW Vulnerability, no natural decay, removal by another pawn.
    // =====================================================================

    internal static class MetallicCoatingDefCache
    {
        private static HediffDef coating;
        private static JobDef peelJob;
        private static FleckDef impact;
        public static HediffDef Coating { get { if (coating == null) coating = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_MetallicLivingLatexCoating"); return coating; } }
        public static JobDef PeelJob { get { if (peelJob == null) peelJob = DefDatabase<JobDef>.GetNamedSilentFail("RDF_PeelMetallicLivingLatex"); return peelJob; } }
        public static FleckDef Impact { get { if (impact == null) impact = DefDatabase<FleckDef>.GetNamedSilentFail("RDF_MetallicCoatingImpact"); return impact; } }
    }

    internal static class MetallicCoatingUtility
    {
        public const int MaxStages = 15;

        // Metallic coating is queried from several render/AI/sinkhole hooks in one tick.
        // Keep one Hediff resolution per pawn/tick; Dirty() invalidates same-tick changes.
        private static readonly Dictionary<Pawn, Hediff> coatingCache = new Dictionary<Pawn, Hediff>();
        private static int coatingCacheTick = int.MinValue;

        private static void PrepareCoatingCache()
        {
            int tick = Find.TickManager != null ? Find.TickManager.TicksGame : int.MinValue;
            if (tick != coatingCacheTick)
            {
                coatingCacheTick = tick;
                coatingCache.Clear();
            }
        }

        private static void InvalidateCoatingCache(Pawn pawn)
        {
            if (pawn != null)
                coatingCache.Remove(pawn);
        }

        public static bool IsEligible(Pawn pawn)
        {
            return pawn != null && !pawn.Dead && pawn.RaceProps != null && pawn.RaceProps.Humanlike && (pawn.DevelopmentalStage & DevelopmentalStage.Adult) != 0;
        }
        public static Hediff Get(Pawn pawn)
        {
            HediffDef def = MetallicCoatingDefCache.Coating;
            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null || def == null)
                return null;

            PrepareCoatingCache();
            Hediff cached;
            if (coatingCache.TryGetValue(pawn, out cached))
                return cached;

            Hediff resolved = pawn.health.hediffSet.GetFirstHediffOfDef(def);
            coatingCache[pawn] = resolved;
            return resolved;
        }
        public static bool Has(Pawn pawn) { return Get(pawn) != null; }
        public static int CoverageStage(Pawn pawn)
        {
            Hediff h = Get(pawn);
            if (h == null || h.Severity <= 0f) return 0;
            int stage = (int)Math.Floor(h.Severity + 0.0001f);
            if (stage < 1) stage = 1;
            if (stage > MaxStages) stage = MaxStages;
            return stage;
        }
        public static void ApplyHit(Pawn pawn, float amount)
        {
            if (!IsEligible(pawn) || pawn.health == null || MetallicCoatingDefCache.Coating == null) return;
            if (amount <= 0f) amount = 1f;
            Hediff h = Get(pawn);
            if (h == null)
            {
                h = HediffMaker.MakeHediff(MetallicCoatingDefCache.Coating, pawn);
                h.Severity = Math.Min((float)MaxStages, Math.Max(1f, amount));
                pawn.health.AddHediff(h);
            }
            else h.Severity = Math.Min((float)MaxStages, Math.Max(1f, h.Severity + amount));
            Dirty(pawn);
        }
        public static void Remove(Pawn pawn)
        {
            Hediff h = Get(pawn); if (h == null || pawn == null || pawn.health == null) return;
            pawn.health.RemoveHediff(h); Dirty(pawn);
        }
        public static void Dirty(Pawn pawn)
        {
            InvalidateCoatingCache(pawn);
            GoldenPlugStatueUtility.ResetSizedApparelCaches(pawn);
            GoldenPlugStatueUtility.ResetNLFacialAnimationCache(pawn);
            try { if (pawn != null && pawn.Drawer != null && pawn.Drawer.renderer != null) pawn.Drawer.renderer.SetAllGraphicsDirty(); } catch { }
        }
        public static bool CanPeel(Pawn actor, Pawn target, out string reason)
        {
            reason = null;
            if (actor == null || target == null) { reason = "missing pawn"; return false; }
            if (actor == target) { reason = "another pawn must remove it"; return false; }
            if (!Has(target)) { reason = "not coated"; return false; }
            if (MetallicSinkholeUtility.TrapForCurrentOccupant(target) != null) { reason = "free them from the sinkhole first"; return false; }
            if (actor.Dead || actor.Downed || actor.InMentalState) { reason = "unable to work"; return false; }
            if (actor.Faction != Faction.OfPlayer) { reason = "not a player pawn"; return false; }
            if (!actor.Spawned || !target.Spawned || actor.Map != target.Map) { reason = "not reachable"; return false; }
            if (!actor.CanReach(target, PathEndMode.Touch, Danger.Deadly)) { reason = "no path"; return false; }
            return true;
        }
        public static bool TryStartPeel(Pawn actor, Pawn target)
        {
            string reason; if (!CanPeel(actor, target, out reason) || MetallicCoatingDefCache.PeelJob == null) return false;
            Job job = JobMaker.MakeJob(MetallicCoatingDefCache.PeelJob, target);
            actor.jobs.TryTakeOrderedJob(job, JobTag.Misc); return true;
        }
    }

    public class JobDriver_PeelMetallicLivingLatex : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) { return TargetA.Pawn != null; }
        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(delegate { Pawn p = TargetA.Pawn; return p == null || !MetallicCoatingUtility.Has(p); });
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            Toil work = Toils_General.Wait(1200); work.WithProgressBarToilDelay(TargetIndex.A); yield return work;
            Toil finish = ToilMaker.MakeToil("RDF_PeelMetallicLivingLatex_Finish");
            finish.initAction = delegate
            {
                Pawn target = TargetA.Pawn; if (target == null) return;
                MetallicCoatingUtility.Remove(target);
                Messages.Message(pawn.LabelShort + " peeled the metallic living latex from " + target.LabelShort + ".", target, MessageTypeDefOf.PositiveEvent, false);
            };
            finish.defaultCompleteMode = ToilCompleteMode.Instant; yield return finish;
        }
    }

    [StaticConstructorOnStartup]
    internal static class MetallicCoatingFloatMenuBootstrap
    {
        static MetallicCoatingFloatMenuBootstrap()
        {
            try
            {
                MethodInfo target = typeof(Pawn).GetMethod("GetFloatMenuOptions", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[] { typeof(Pawn) }, null);
                if (target == null) target = typeof(Thing).GetMethod("GetFloatMenuOptions", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[] { typeof(Pawn) }, null);
                MethodInfo postfix = typeof(MetallicCoatingFloatMenuBootstrap).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic);
                if (target != null && postfix != null) new Harmony("rdf.rubberdollfactory.anomaly.metalliccoating.peel.v04b0g").Patch(target, null, new HarmonyMethod(postfix));
            }
            catch (Exception ex) { Log.Warning("[RDF Anomaly] Metallic coating peel menu hook failed: " + ex.Message); }
        }
        private static void Postfix(Thing __instance, object[] __args, ref IEnumerable<FloatMenuOption> __result)
        {
            Pawn target = __instance as Pawn; if (!MetallicCoatingUtility.Has(target)) return;
            Pawn actor = null;
            if (__args != null) for (int i = 0; i < __args.Length; i++) { actor = __args[i] as Pawn; if (actor != null) break; }
            __result = Append(actor, target, __result);
        }
        private static IEnumerable<FloatMenuOption> Append(Pawn actor, Pawn target, IEnumerable<FloatMenuOption> original)
        {
            if (original != null) foreach (FloatMenuOption option in original) yield return option;
            if (actor == null || actor == target) yield break;
            string reason;
            if (!MetallicCoatingUtility.CanPeel(actor, target, out reason))
            {
                if (actor.Faction == Faction.OfPlayer) yield return new FloatMenuOption("Peel metallic latex (" + reason + ")", null);
                yield break;
            }
            yield return new FloatMenuOption("Peel metallic latex from " + target.LabelShort, delegate { MetallicCoatingUtility.TryStartPeel(actor, target); });
        }
    }

    // Directly follows the proven RDF Furniture coating opacity ramp.
    internal static class MetallicCoatingRenderUtility
    {
        public static readonly Color Silver = new Color(0.73f, 0.77f, 0.80f, 1f);
        public static readonly Color Gold = new Color(0.95f, 0.68f, 0.16f, 1f);

        public static int Stage(Pawn pawn) { return MetallicCoatingUtility.CoverageStage(pawn); }
        public static float BodyOpacityForStage(int stage)
        {
            if (stage <= 0) return 0f;
            if (stage <= 3) return 0.22f;
            if (stage <= 6) return 0.38f;
            if (stage <= 9) return 0.55f;
            if (stage <= 12) return 0.72f;
            if (stage == 13) return 0.82f;
            if (stage == 14) return 0.90f;
            return 0.98f;
        }
        public static float HeadOpacityForStage(int stage) { return stage < 14 ? 0f : 1f; }
        public static float SheenOpacityForStage(int stage)
        {
            if (stage <= 0) return 0f;
            if (stage <= 3) return 0.28f;
            if (stage <= 6) return 0.42f;
            if (stage <= 9) return 0.58f;
            if (stage <= 12) return 0.74f;
            if (stage == 13) return 0.84f;
            if (stage == 14) return 0.93f;
            return 1f;
        }

        public static Graphic BodyGraphic(Pawn pawn, PawnRenderTree tree)
        {
            if (pawn == null || tree == null) return null;
            PawnRenderNode node;
            if (tree.TryGetNodeByTag(PawnRenderNodeTagDefOf.Body, out node) && node != null) return node.GraphicFor(pawn);
            return null;
        }
        public static Graphic HeadGraphic(Pawn pawn, PawnRenderTree tree)
        {
            if (pawn == null || tree == null) return null;
            PawnRenderNode node;
            if (tree.TryGetNodeByTag(PawnRenderNodeTagDefOf.Head, out node) && node != null) return node.GraphicFor(pawn);
            return null;
        }
        public static Graphic HairGraphic(Pawn pawn, PawnRenderTree tree)
        {
            if (pawn == null || tree == null || tree.rootNode == null) return null;
            PawnRenderNode hair = FindFirstHairNode(tree.rootNode);
            return hair == null ? null : hair.GraphicFor(pawn);
        }
        private static PawnRenderNode FindFirstHairNode(PawnRenderNode node)
        {
            if (node == null) return null;
            if (node is PawnRenderNode_Hair) return node;
            if (node.children != null)
            {
                for (int i = 0; i < node.children.Length; i++)
                {
                    PawnRenderNode result = FindFirstHairNode(node.children[i]);
                    if (result != null) return result;
                }
            }
            return null;
        }

        public static Graphic RecoloredTransparent(Graphic source, float opacity)
        {
            if (source == null || opacity <= 0f) return null;
            Color silver = Silver; silver.a = Mathf.Clamp01(opacity);
            try { return source.GetColoredVersion(ShaderTypeDefOf.Transparent.Shader, silver, silver); }
            catch { return null; }
        }
        public static Graphic RecoloredOpaqueBlend(Graphic source, float blend)
        {
            if (source == null || blend <= 0f) return source;
            try
            {
                float t = Mathf.Clamp01(blend);
                Color c1 = Color.Lerp(source.Color, Silver, t);
                Color c2 = Color.Lerp(source.ColorTwo, Gold, t);
                c1.a = 1f; c2.a = 1f;
                return source.GetColoredVersion(source.Shader, c1, c2);
            }
            catch { return source; }
        }
        public static string BodyGlossPath(Pawn pawn)
        {
            string type = "Female";
            try { if (pawn != null && pawn.story != null && pawn.story.bodyType != null && !string.IsNullOrEmpty(pawn.story.bodyType.defName)) type = pawn.story.bodyType.defName; } catch { type = "Female"; }
            if (type != "Male" && type != "Thin" && type != "Fat" && type != "Hulk") type = "Female";
            return "RDF/Anomaly/MetallicHeart/Coating/BodyTypeGloss/" + type;
        }
        public static Graphic SheenGraphic(string path, Graphic source, float opacity)
        {
            if (source == null || opacity <= 0f || string.IsNullOrEmpty(path)) return null;
            Color gold = Gold; gold.a = Mathf.Clamp01(opacity);
            try { return GraphicDatabase.Get<Graphic_Multi>(path, ShaderDatabase.TransparentPostLight, source.drawSize, gold); }
            catch { try { return GraphicDatabase.Get<Graphic_Multi>(path, ShaderTypeDefOf.Transparent.Shader, source.drawSize, gold); } catch { return null; } }
        }
    }

    public abstract class PawnRenderNode_MetallicCoatingBase : PawnRenderNode
    {
        protected PawnRenderNode_MetallicCoatingBase(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree) : base(pawn, props, tree) { }
        protected abstract Graphic SourceGraphic(Pawn pawn);
        protected abstract float Opacity(Pawn pawn);
        public override Graphic GraphicFor(Pawn pawn) { return MetallicCoatingRenderUtility.RecoloredTransparent(SourceGraphic(pawn), Opacity(pawn)); }
    }
    public class PawnRenderNode_MetallicCoatingBody : PawnRenderNode_MetallicCoatingBase
    {
        public PawnRenderNode_MetallicCoatingBody(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree) : base(pawn, props, tree) { }
        protected override Graphic SourceGraphic(Pawn pawn) { return MetallicCoatingRenderUtility.BodyGraphic(pawn, tree); }
        protected override float Opacity(Pawn pawn) { return MetallicCoatingRenderUtility.BodyOpacityForStage(MetallicCoatingRenderUtility.Stage(pawn)); }
    }
    public class PawnRenderNode_MetallicCoatingBodySheen : PawnRenderNode
    {
        public PawnRenderNode_MetallicCoatingBodySheen(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree) : base(pawn, props, tree) { }
        public override Graphic GraphicFor(Pawn pawn)
        {
            int stage = MetallicCoatingRenderUtility.Stage(pawn);
            return MetallicCoatingRenderUtility.SheenGraphic(MetallicCoatingRenderUtility.BodyGlossPath(pawn), MetallicCoatingRenderUtility.BodyGraphic(pawn, tree), MetallicCoatingRenderUtility.SheenOpacityForStage(stage));
        }
    }
    public class PawnRenderNode_MetallicCoatingHead : PawnRenderNode_MetallicCoatingBase
    {
        public PawnRenderNode_MetallicCoatingHead(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree) : base(pawn, props, tree) { }
        protected override Graphic SourceGraphic(Pawn pawn) { return MetallicCoatingRenderUtility.HeadGraphic(pawn, tree); }
        protected override float Opacity(Pawn pawn) { return MetallicCoatingRenderUtility.HeadOpacityForStage(MetallicCoatingRenderUtility.Stage(pawn)); }
        public override Graphic GraphicFor(Pawn pawn)
        {
            if (pawn == null || MetallicCoatingRenderUtility.Stage(pawn) < 14) return null;
            return base.GraphicFor(pawn);
        }
    }
    public class PawnRenderNode_MetallicCoatingHair : PawnRenderNode_MetallicCoatingBase
    {
        public PawnRenderNode_MetallicCoatingHair(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree) : base(pawn, props, tree) { }
        protected override Graphic SourceGraphic(Pawn pawn) { return MetallicCoatingRenderUtility.HairGraphic(pawn, tree); }
        protected override float Opacity(Pawn pawn) { return MetallicCoatingRenderUtility.HeadOpacityForStage(MetallicCoatingRenderUtility.Stage(pawn)); }
    }
    public class PawnRenderNode_MetallicCoatingHeadSheen : PawnRenderNode
    {
        public PawnRenderNode_MetallicCoatingHeadSheen(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree) : base(pawn, props, tree) { }
        public override Graphic GraphicFor(Pawn pawn)
        {
            int stage = MetallicCoatingRenderUtility.Stage(pawn); if (stage < 14) return null;
            return MetallicCoatingRenderUtility.SheenGraphic("RDF/Anomaly/MetallicHeart/Coating/HeadGloss/HeadGloss", MetallicCoatingRenderUtility.HeadGraphic(pawn, tree), MetallicCoatingRenderUtility.SheenOpacityForStage(stage));
        }
    }
    public class PawnRenderNodeWorker_MetallicCoatingBody : PawnRenderNodeWorker
    {
        public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms) { return base.CanDrawNow(node, parms) && parms.pawn != null && MetallicCoatingRenderUtility.Stage(parms.pawn) > 0; }
    }
    public class PawnRenderNodeWorker_MetallicCoatingHead : PawnRenderNodeWorker
    {
        public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms) { return base.CanDrawNow(node, parms) && parms.pawn != null && MetallicCoatingRenderUtility.Stage(parms.pawn) >= 14; }
    }

    [StaticConstructorOnStartup]
    internal static class MetallicCoatingSizedApparelBootstrap
    {
        static MetallicCoatingSizedApparelBootstrap()
        {
            try
            {
                Harmony harmony = new Harmony("rdf.rubberdollfactory.anomaly.metalliccoating.sizedapparel.v04b0g"); int patched = 0;
                Type nodeType = MimicOptionalTypeCache.Get("SizedApparel.SizedApparelRenderNode");
                if (nodeType != null)
                {
                    MethodInfo target = nodeType.GetMethod("GraphicFor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[] { typeof(Pawn) }, null);
                    MethodInfo postfix = typeof(MetallicCoatingSizedApparelBootstrap).GetMethod("GraphicForPostfix", BindingFlags.Static | BindingFlags.NonPublic);
                    if (target != null && postfix != null) { HarmonyMethod hm = new HarmonyMethod(postfix); hm.priority = Priority.Last; harmony.Patch(target, null, hm); patched++; }
                }
                Type workerType = MimicOptionalTypeCache.Get("SizedApparel.SizedApparelRenderNodeWorker");
                if (workerType != null)
                {
                    MethodInfo target = workerType.GetMethod("GetGraphic", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[] { typeof(PawnRenderNode), typeof(PawnDrawParms) }, null);
                    MethodInfo postfix = typeof(MetallicCoatingSizedApparelBootstrap).GetMethod("WorkerGetGraphicPostfix", BindingFlags.Static | BindingFlags.NonPublic);
                    if (target != null && postfix != null) { HarmonyMethod hm = new HarmonyMethod(postfix); hm.priority = Priority.Last; harmony.Patch(target, null, hm); patched++; }
                }
                if (patched > 0) Log.Message("[RDF Anomaly] v0.4b0g Metallic Coating Sized Apparel current-graphic coverage active; hooks=" + patched + ".");
            }
            catch (Exception ex) { Log.Warning("[RDF Anomaly] Metallic Coating Sized Apparel bridge failed: " + ex.Message); }
        }
        private static void GraphicForPostfix(object __instance, object[] __args, ref Graphic __result)
        {
            if (__result == null || __args == null) return; Pawn pawn = null;
            for (int i = 0; i < __args.Length; i++) { pawn = __args[i] as Pawn; if (pawn != null) break; }
            Apply(pawn, ref __result);
        }
        private static void WorkerGetGraphicPostfix(PawnRenderNode node, PawnDrawParms parms, ref Graphic __result) { Apply(parms.pawn, ref __result); }
        private static void Apply(Pawn pawn, ref Graphic graphic)
        {
            if (graphic == null || !MetallicCoatingUtility.Has(pawn)) return;
            int stage = MetallicCoatingUtility.CoverageStage(pawn);
            float blend = MetallicCoatingRenderUtility.BodyOpacityForStage(stage);
            graphic = MetallicCoatingRenderUtility.RecoloredOpaqueBlend(graphic, blend);
        }
    }

    [StaticConstructorOnStartup]
    internal static class MetallicCoatingProjectileBootstrap
    {
        static MetallicCoatingProjectileBootstrap()
        {
            try
            {
                Harmony harmony = new Harmony("rdf.rubberdollfactory.anomaly.metalliccoating.projectile.v04b0g");
                Type bulletType = AccessTools.TypeByName("Verse.Bullet"); if (bulletType == null) bulletType = AccessTools.TypeByName("RimWorld.Bullet");
                if (bulletType == null) { Log.Warning("[RDF Anomaly] Metallic coating projectile could not find Bullet type."); return; }
                MethodInfo target = bulletType.GetMethod("Impact", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                MethodInfo postfix = typeof(MetallicCoatingProjectileBootstrap).GetMethod("ImpactPostfix", BindingFlags.Static | BindingFlags.NonPublic);
                if (target != null && postfix != null) harmony.Patch(target, null, new HarmonyMethod(postfix));
                else Log.Warning("[RDF Anomaly] Metallic coating projectile could not resolve Bullet.Impact.");
            }
            catch (Exception ex) { Log.Warning("[RDF Anomaly] Metallic coating projectile hook failed: " + ex.Message); }
        }
        private static void ImpactPostfix(object __instance, object[] __args)
        {
            Projectile projectile = __instance as Projectile;
            if (projectile == null || projectile.def == null || projectile.def.defName != "RDF_MetallicCoatingProjectile") return;
            bool blocked = false; Thing hit = null;
            if (__args != null)
            {
                for (int i = 0; i < __args.Length; i++)
                {
                    if (__args[i] is Thing && hit == null) hit = (Thing)__args[i];
                    else if (__args[i] is bool && (bool)__args[i]) blocked = true;
                }
            }
            if (blocked) return;
            Pawn pawn = hit as Pawn; if (pawn != null) MetallicCoatingUtility.ApplyHit(pawn, 1f);
            try
            {
                FleckDef fleck = MetallicCoatingDefCache.Impact;
                if (fleck != null && projectile.Map != null) FleckMaker.Static(projectile.ExactPosition, projectile.Map, fleck, 1f);
            }
            catch { }
        }
    }


    // =====================================================================
    // RDF Anomaly v0.4b0g
    // FINAL-GRAPHIC COATING / GOLD STATUE TINTING
    //
    // The former Hediff renderNodeProperties added replacement body/head
    // graphics above the pawn. That hid final Sized Apparel / anatomy graphics.
    // v0.4b0g removes those replacement nodes from XML and instead recolors the
    // actual final core body/head/hair graphics, while the already-proven
    // Sized Apparel postfixes continue recoloring their exact selected graphics.
    // =====================================================================

    [StaticConstructorOnStartup]
    internal static class RDFCoatingFinalGraphicBootstrap
    {
        private static readonly HashSet<MethodBase> patchedMethods = new HashSet<MethodBase>();

        static RDFCoatingFinalGraphicBootstrap()
        {
            try
            {
                Harmony harmony = new Harmony("rdf.rubberdollfactory.anomaly.finalgraphiccoating.v04b0g");
                int patched = 0;
                patched += PatchGraphicFor(harmony, "PawnRenderNode_Body");
                patched += PatchGraphicFor(harmony, "Verse.PawnRenderNode_Body");
                patched += PatchGraphicFor(harmony, "RimWorld.PawnRenderNode_Body");
                patched += PatchGraphicFor(harmony, "PawnRenderNode_Head");
                patched += PatchGraphicFor(harmony, "Verse.PawnRenderNode_Head");
                patched += PatchGraphicFor(harmony, "RimWorld.PawnRenderNode_Head");
                patched += PatchGraphicFor(harmony, "PawnRenderNode_Hair");
                patched += PatchGraphicFor(harmony, "Verse.PawnRenderNode_Hair");
                patched += PatchGraphicFor(harmony, "RimWorld.PawnRenderNode_Hair");
                Log.Message("[RDF Anomaly] v0.4b0g final-graphic coating/statue tint hooks=" + patched + ".");
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] v0.4b0g final-graphic coating bootstrap failed: " + ex.Message);
            }
        }

        private static int PatchGraphicFor(Harmony harmony, string typeName)
        {
            Type type = AccessTools.TypeByName(typeName);
            if (type == null) return 0;
            MethodInfo target = type.GetMethod("GraphicFor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, new Type[] { typeof(Pawn) }, null);
            MethodInfo postfix = typeof(RDFCoatingFinalGraphicBootstrap).GetMethod("GraphicForPostfix",
                BindingFlags.Static | BindingFlags.NonPublic);
            if (target == null || postfix == null || patchedMethods.Contains(target)) return 0;
            try
            {
                HarmonyMethod hm = new HarmonyMethod(postfix);
                hm.priority = Priority.Last;
                harmony.Patch(target, null, hm);
                patchedMethods.Add(target);
                return 1;
            }
            catch { return 0; }
        }

        private static void GraphicForPostfix(object __instance, object[] __args, ref Graphic __result)
        {
            Pawn pawn = null;
            if (__args != null)
            {
                for (int i = 0; i < __args.Length; i++)
                {
                    pawn = __args[i] as Pawn;
                    if (pawn != null) break;
                }
            }
            if (pawn == null || __result == null || __instance == null) return;

            string typeName = __instance.GetType().Name ?? string.Empty;
            bool isHair = typeName.IndexOf("Hair", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isHead = typeName.IndexOf("Head", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isBody = typeName.IndexOf("Body", StringComparison.OrdinalIgnoreCase) >= 0;
            if (!isHair && !isHead && !isBody) return;

            // Golden Statue takes precedence if a pawn somehow has both states.
            if (GoldenPlugStatueUtility.IsStatue(pawn))
            {
                Graphic gold = GoldenPlugStatueRenderUtility.RecoloredGold(__result);
                if (gold != null) __result = gold;
                return;
            }

            if (!MetallicCoatingUtility.Has(pawn)) return;
            int stage = MetallicCoatingUtility.CoverageStage(pawn);
            if ((isHead || isHair) && stage < 14) return;

            float blend = isBody
                ? MetallicCoatingRenderUtility.BodyOpacityForStage(stage)
                : MetallicCoatingRenderUtility.HeadOpacityForStage(stage);
            Graphic metallic = MetallicCoatingRenderUtility.RecoloredOpaqueBlend(__result, blend);
            if (metallic != null) __result = metallic;
        }
    }



    // =====================================================================
    // RDF Anomaly v0.4b0h - direct Pawn_StoryTracker skin-color bridge
    //
    // NL Facial Animation ultimately takes the base face skin tint from
    // Pawn_StoryTracker.SkinColor.  Patch that actual source rather than
    // guessing which NLFA helper will be used by a given texture pack.
    // This preserves NLFA eyes/mouth/brows/expression textures while changing
    // the skin beneath them.
    // =====================================================================
    [StaticConstructorOnStartup]
    internal static class RDFCoatingPawnStorySkinColorBootstrap
    {
        static RDFCoatingPawnStorySkinColorBootstrap()
        {
            try
            {
                Type storyType = AccessTools.TypeByName("RimWorld.Pawn_StoryTracker");
                if (storyType == null) return;

                MethodInfo postfix = typeof(RDFCoatingPawnStorySkinColorBootstrap).GetMethod(
                    "SkinColorPostfix", BindingFlags.Static | BindingFlags.NonPublic);
                if (postfix == null) return;

                Harmony harmony = new Harmony("rdf.rubberdollfactory.anomaly.storyskin.coating.v04b0h");
                int patched = 0;

                PropertyInfo prop = storyType.GetProperty("SkinColor",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (prop != null && prop.GetGetMethod(true) != null && prop.PropertyType == typeof(Color))
                {
                    HarmonyMethod hm = new HarmonyMethod(postfix);
                    hm.priority = Priority.Last;
                    harmony.Patch(prop.GetGetMethod(true), null, hm);
                    patched++;
                }

                // Fallback for versions/texture pipelines that read SkinColorBase directly.
                // Only install when SkinColor was unavailable, avoiding double blending.
                if (patched == 0)
                {
                    PropertyInfo baseProp = storyType.GetProperty("SkinColorBase",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (baseProp != null && baseProp.GetGetMethod(true) != null && baseProp.PropertyType == typeof(Color))
                    {
                        HarmonyMethod hm = new HarmonyMethod(postfix);
                        hm.priority = Priority.Last;
                        harmony.Patch(baseProp.GetGetMethod(true), null, hm);
                        patched++;
                    }
                }

                Log.Message("[RDF Anomaly] v0.4b0h Pawn_StoryTracker face-skin hooks=" + patched + ".");
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Pawn_StoryTracker coating skin bridge failed: " + ex.Message);
            }
        }

        private static Pawn PawnFromStory(object instance)
        {
            if (instance == null) return null;
            try
            {
                Type t = instance.GetType();
                FieldInfo f = t.GetField("pawn", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null) return f.GetValue(instance) as Pawn;
                PropertyInfo p = t.GetProperty("Pawn", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (p != null && p.GetIndexParameters().Length == 0) return p.GetValue(instance, null) as Pawn;
            }
            catch { }
            return null;
        }

        private static void SkinColorPostfix(object __instance, ref Color __result)
        {
            Pawn pawn = PawnFromStory(__instance);
            if (pawn == null) return;

            if (GoldenPlugStatueUtility.IsStatue(pawn))
            {
                Color gold = GoldenPlugStatueRenderUtility.Gold;
                gold.a = __result.a;
                __result = gold;
                return;
            }

            if (!MetallicCoatingUtility.Has(pawn)) return;
            int stage = MetallicCoatingUtility.CoverageStage(pawn);
            if (stage < 14) return;

            float blend = MetallicCoatingRenderUtility.BodyOpacityForStage(stage);
            Color silver = MetallicCoatingRenderUtility.Silver;
            Color result = Color.Lerp(__result, silver, blend);
            result.a = __result.a;
            __result = result;
        }
    }

    // =====================================================================
    // RDF Anomaly v0.4b0h - NL Facial Animation skin-color bridge
    //
    // NL Facial Animation draws its own facial skin above RimWorld's normal
    // Head graphic. Recolor NLFA's own skin-color result, not its eyes/mouth/
    // expression graphics, so facial animation remains visible while the face
    // itself participates in Golden Statue / Metallic Coating.
    // =====================================================================
    [StaticConstructorOnStartup]
    internal static class RDFCoatingNLFASkinColorBootstrap
    {
        static RDFCoatingNLFASkinColorBootstrap()
        {
            try
            {
                Type anchor = MimicOptionalTypeCache.Get("FacialAnimation.DrawFaceGraphicsComp");
                if (anchor == null) return;

                Harmony harmony = new Harmony("rdf.rubberdollfactory.anomaly.nlfa.coatingskin.v04b0h");
                MethodInfo postfix = typeof(RDFCoatingNLFASkinColorBootstrap).GetMethod(
                    "SkinColorPostfix", BindingFlags.Static | BindingFlags.NonPublic);
                if (postfix == null) return;

                int patched = 0;
                Type[] types;
                try { types = anchor.Assembly.GetTypes(); }
                catch (ReflectionTypeLoadException ex) { types = ex.Types; }

                if (types != null)
                {
                    for (int t = 0; t < types.Length; t++)
                    {
                        Type type = types[t];
                        if (type == null || type.Namespace == null ||
                            !type.Namespace.StartsWith("FacialAnimation", StringComparison.Ordinal))
                            continue;

                        MethodInfo[] methods;
                        try { methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly); }
                        catch { continue; }

                        for (int m = 0; m < methods.Length; m++)
                        {
                            MethodInfo method = methods[m];
                            if (method == null || method.IsAbstract || method.ContainsGenericParameters ||
                                method.ReturnType != typeof(Color))
                                continue;

                            string name = method.Name ?? string.Empty;
                            if (name.IndexOf("SkinColor", StringComparison.OrdinalIgnoreCase) < 0)
                                continue;

                            try
                            {
                                HarmonyMethod hm = new HarmonyMethod(postfix);
                                hm.priority = Priority.Last;
                                harmony.Patch(method, null, hm);
                                patched++;
                            }
                            catch { }
                        }
                    }
                }

                Log.Message("[RDF Anomaly] v0.4b0h NL Facial Animation coating skin-color hooks=" + patched + ".");
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] NL Facial Animation coating skin bridge failed: " + ex.Message);
            }
        }

        private static Pawn PawnFrom(object instance, object[] args)
        {
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    Pawn direct = args[i] as Pawn;
                    if (direct != null) return direct;
                    ThingComp tc = args[i] as ThingComp;
                    if (tc != null && tc.parent is Pawn) return (Pawn)tc.parent;
                }
            }

            ThingComp comp = instance as ThingComp;
            if (comp != null) return comp.parent as Pawn;
            if (instance == null) return null;

            Type type = instance.GetType();
            string[] names = new string[] { "pawn", "Pawn", "parent", "Parent" };
            for (int i = 0; i < names.Length; i++)
            {
                try
                {
                    FieldInfo f = type.GetField(names[i], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (f != null)
                    {
                        object value = f.GetValue(instance);
                        Pawn p = value as Pawn;
                        if (p != null) return p;
                        ThingComp c = value as ThingComp;
                        if (c != null && c.parent is Pawn) return (Pawn)c.parent;
                    }
                    PropertyInfo prop = type.GetProperty(names[i], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (prop != null && prop.GetIndexParameters().Length == 0)
                    {
                        object value = prop.GetValue(instance, null);
                        Pawn p = value as Pawn;
                        if (p != null) return p;
                        ThingComp c = value as ThingComp;
                        if (c != null && c.parent is Pawn) return (Pawn)c.parent;
                    }
                }
                catch { }
            }
            return null;
        }

        private static void SkinColorPostfix(object __instance, object[] __args, ref Color __result)
        {
            Pawn pawn = PawnFrom(__instance, __args);
            if (pawn == null) return;

            if (GoldenPlugStatueUtility.IsStatue(pawn))
            {
                Color gold = GoldenPlugStatueRenderUtility.Gold;
                gold.a = __result.a;
                __result = gold;
                return;
            }

            if (!MetallicCoatingUtility.Has(pawn)) return;
            int stage = MetallicCoatingUtility.CoverageStage(pawn);
            if (stage < 14) return;

            float blend = MetallicCoatingRenderUtility.BodyOpacityForStage(stage);
            Color silver = MetallicCoatingRenderUtility.Silver;
            Color result = Color.Lerp(__result, silver, blend);
            result.a = __result.a;
            __result = result;
        }
    }

    // =====================================================================
    // RDF Anomaly v0.4b0k1 - Metallic Heart defeated/recovery decision bridge
    // =====================================================================

    internal static class MetallicHeartRecoveryUtility
    {
        private static Type vanillaHeartCompType;
        private static MethodInfo startGrowthCycleMethod;
        private static ThingDef metallicHeartDef;
        private static ThingDef MetallicHeartDef { get { if (metallicHeartDef == null) metallicHeartDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MetallicFleshmassHeart"); return metallicHeartDef; } }

        private static Thing ThingFrom(object instance)
        {
            Thing thing = instance as Thing;
            if (thing != null) return thing;
            ThingComp comp = instance as ThingComp;
            return comp == null ? null : comp.parent;
        }

        private static CompMetallicHeartDefense DefenseComp(Thing heart)
        {
            ThingWithComps twc = heart as ThingWithComps;
            return twc == null ? null : twc.GetComp<CompMetallicHeartDefense>();
        }

        public static bool ShouldSuppressVanillaGrowth(object instance)
        {
            Thing thing = ThingFrom(instance);
            if (thing == null || thing.def == null || thing.def.defName != "RDF_MetallicFleshmassHeart") return false;
            CompMetallicHeartDefense comp = DefenseComp(thing);
            return comp != null && comp.IsDefeated;
        }

        public static bool TryRestartVanillaGrowth(Thing heart)
        {
            ThingWithComps twc = heart as ThingWithComps;
            if (twc == null) return false;
            try
            {
                if (vanillaHeartCompType == null) vanillaHeartCompType = AccessTools.TypeByName("RimWorld.CompFleshmassHeart");
                if (vanillaHeartCompType == null) return false;
                if (startGrowthCycleMethod == null) startGrowthCycleMethod = vanillaHeartCompType.GetMethod("StartGrowthCycle", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                if (startGrowthCycleMethod == null) return false;
                if (twc.AllComps == null) return false;
                for (int i = 0; i < twc.AllComps.Count; i++)
                {
                    ThingComp comp = twc.AllComps[i];
                    if (comp == null || !vanillaHeartCompType.IsAssignableFrom(comp.GetType())) continue;
                    startGrowthCycleMethod.Invoke(comp, null);
                    if (Prefs.DevMode) Log.Message("[RDF Anomaly] v0.4b0k1 restarted Vanilla CompFleshmassHeart.StartGrowthCycle after recovery.");
                    return true;
                }
            }
            catch (Exception ex) { Log.WarningOnce("[RDF Anomaly] Metallic Heart could not restart Vanilla growth cycle after recovery: " + ex.Message, 90416401); }
            return false;
        }
    }

    [StaticConstructorOnStartup]
    internal static class MetallicHeartDamageBootstrap
    {
        static MetallicHeartDamageBootstrap()
        {
            try
            {
                MethodInfo target = typeof(Thing).GetMethod("TakeDamage", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[] { typeof(DamageInfo) }, null);
                MethodInfo prefix = typeof(MetallicHeartDamageBootstrap).GetMethod("Prefix", BindingFlags.Static | BindingFlags.NonPublic);
                MethodInfo postfix = typeof(MetallicHeartDamageBootstrap).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic);
                if (target != null && prefix != null && postfix != null) new Harmony("rdf.rubberdollfactory.anomaly.metallicheart.defeated.v04b0k1").Patch(target, new HarmonyMethod(prefix), new HarmonyMethod(postfix));
            }
            catch (Exception ex) { Log.Warning("[RDF Anomaly] Metallic Heart defeated-state damage hook failed: " + ex.Message); }
        }

        private static CompMetallicHeartDefense CompFor(Thing thing)
        {
            if (thing == null || thing.def == null || thing.def.defName != "RDF_MetallicFleshmassHeart") return null;
            ThingWithComps twc = thing as ThingWithComps;
            return twc == null ? null : twc.GetComp<CompMetallicHeartDefense>();
        }

        private static bool Prefix(Thing __instance, ref DamageInfo dinfo, ref DamageWorker.DamageResult __result)
        {
            CompMetallicHeartDefense comp = CompFor(__instance);
            if (comp == null) return true;
            comp.NotifyIncomingDamage();
            if (comp.IsDefeated || __instance.HitPoints <= 1)
            {
                if (!comp.IsDefeated) comp.EnterDefeatedState();
                __result = new DamageWorker.DamageResult();
                return false;
            }
            float maxDamage = Math.Max(0f, __instance.HitPoints - 1f);
            if (dinfo.Amount >= maxDamage) dinfo.SetAmount(maxDamage);
            return true;
        }

        private static void Postfix(Thing __instance)
        {
            CompMetallicHeartDefense comp = CompFor(__instance);
            if (comp != null && !comp.IsDefeated && !__instance.Destroyed && __instance.HitPoints <= 1) comp.EnterDefeatedState();
        }
    }

    internal static class MetallicHeartDecisionDefCache
    {
        private static JobDef captureJob;
        private static JobDef destroyJob;
        private static ThingDef storageDef;
        private static ThingDef capturedCoreDef;
        public static JobDef CaptureJob { get { if (captureJob == null) captureJob = DefDatabase<JobDef>.GetNamedSilentFail("RDF_CaptureMetallicHeart"); return captureJob; } }
        public static JobDef DestroyJob { get { if (destroyJob == null) destroyJob = DefDatabase<JobDef>.GetNamedSilentFail("RDF_DestroyMetallicHeart"); return destroyJob; } }
        public static ThingDef StorageDef { get { if (storageDef == null) storageDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_LivingHeartStorage"); return storageDef; } }
        public static ThingDef CapturedCoreDef { get { if (capturedCoreDef == null) capturedCoreDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_CapturedMetallicHeartCore"); return capturedCoreDef; } }
    }

    public class CompProperties_LivingHeartStorageProduction : CompProperties
    {
        public int productionIntervalTicks = 15000;
        public int livingLatexPerBatch = 5;
        public int destroyedRecoveryMinTicks = 5000;
        public int destroyedRecoveryMaxTicks = 10000;
        public CompProperties_LivingHeartStorageProduction() { compClass = typeof(CompLivingHeartStorageProduction); }
    }

    public class CompLivingHeartStorageProduction : ThingComp
    {
        private int nextProduceTick;
        public CompProperties_LivingHeartStorageProduction Props { get { return (CompProperties_LivingHeartStorageProduction)props; } }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref nextProduceTick, "rdfLivingHeartStorageNextProduceTick", 0);
        }

        public void NotifyHeartInserted()
        {
            int now = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            nextProduceTick = now + Math.Max(250, Props.productionIntervalTicks);
        }

        public override void CompTickRare()
        {
            base.CompTickRare();
            Building_RDFLivingHeartStorage storage = parent as Building_RDFLivingHeartStorage;
            if (storage == null || !storage.Spawned || !storage.HasHeart)
            {
                nextProduceTick = 0;
                return;
            }
            int now = Find.TickManager.TicksGame;
            int interval = Math.Max(250, Props.productionIntervalTicks);
            if (nextProduceTick <= 0) nextProduceTick = now + interval;
            if (now < nextProduceTick) return;
            nextProduceTick = now + interval;
            SpawnLivingLatex(storage, Math.Max(1, Props.livingLatexPerBatch));
        }

        private static void SpawnLivingLatex(Building_RDFLivingHeartStorage storage, int amount)
        {
            if (storage == null || storage.Map == null || amount <= 0) return;
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_LivingLatex");
            if (def == null)
            {
                Log.WarningOnce("[RDF Anomaly] Living Heart Storage cannot produce RDF_LivingLatex because the Def is missing.", 90416510);
                return;
            }
            int remaining = amount;
            while (remaining > 0)
            {
                Thing thing = ThingMaker.MakeThing(def);
                int count = Math.Min(remaining, Math.Max(1, def.stackLimit));
                thing.stackCount = count;
                GenPlace.TryPlaceThing(thing, storage.InteractionCell, storage.Map, ThingPlaceMode.Near);
                remaining -= count;
            }
        }

        public override string CompInspectStringExtra()
        {
            Building_RDFLivingHeartStorage storage = parent as Building_RDFLivingHeartStorage;
            if (storage == null) return null;
            if (!storage.HasHeart) return "Empty - awaiting a captured living latex heart.";
            int now = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            int interval = Math.Max(250, Props.productionIntervalTicks);
            int remaining = nextProduceTick > now ? nextProduceTick - now : interval;
            float hours = remaining / 2500f;
            float perDay = Props.livingLatexPerBatch * (60000f / interval);
            return "Heart contained\nLiving Latex production: " + perDay.ToString("0") + "/day\nNext batch: " + Props.livingLatexPerBatch + " in " + hours.ToString("0.0") + " hour(s).";
        }
    }

    public class Building_RDFLivingHeartStorage : Building, IThingHolder
    {
        private ThingOwner<Thing> heartContainer;
        private bool heartReleaseHandled;
        private Graphic heartGraphic;
        private Graphic heartGlowGraphic;

        private ThingOwner<Thing> HeartContainer
        {
            get
            {
                if (heartContainer == null) heartContainer = new ThingOwner<Thing>(this, LookMode.Deep, removeContentsIfDestroyed: false);
                return heartContainer;
            }
        }

        public bool HasHeart
        {
            get
            {
                if (HeartContainer.Count <= 0) return false;
                Thing thing = HeartContainer[0];
                return thing != null && thing.def != null && thing.def.defName == "RDF_CapturedMetallicHeartCore";
            }
        }

        public bool CanAcceptHeart { get { return Spawned && !Destroyed && !HasHeart; } }

        private CompLivingHeartStorageProduction ProductionComp
        {
            get { return this.GetComp<CompLivingHeartStorageProduction>(); }
        }

        private CompProperties_LivingHeartStorageProduction ProductionProps
        {
            get
            {
                CompLivingHeartStorageProduction comp = ProductionComp;
                return comp == null ? null : comp.Props;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look(ref heartContainer, "rdfLivingHeartStorageHeartContainer", this);
            if (heartContainer == null) heartContainer = new ThingOwner<Thing>(this, LookMode.Deep, removeContentsIfDestroyed: false);
        }

        public bool TryAcceptHeartFromCarrier(Pawn carrier)
        {
            if (!CanAcceptHeart || carrier == null || carrier.carryTracker == null || carrier.Map != Map) return false;
            Thing carried = carrier.carryTracker.CarriedThing;
            ThingDef coreDef = MetallicHeartDecisionDefCache.CapturedCoreDef;
            if (carried == null || coreDef == null || carried.def != coreDef) return false;
            Thing dropped;
            if (!carrier.carryTracker.TryDropCarriedThing(carrier.Position, ThingPlaceMode.Direct, out dropped) || dropped == null) return false;
            Map map = Map;
            IntVec3 fallback = carrier.Position;
            if (dropped.Spawned) dropped.DeSpawn();
            if (!HeartContainer.TryAdd(dropped))
            {
                if (map != null && !dropped.Spawned) GenSpawn.Spawn(dropped, fallback, map);
                return false;
            }
            CompLivingHeartStorageProduction production = ProductionComp;
            if (production != null) production.NotifyHeartInserted();
            return true;
        }

        public ThingOwner GetDirectlyHeldThings() { return HeartContainer; }
        public void GetChildHolders(List<IThingHolder> outChildren) { ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings()); }

        private void EnsureOverlayGraphics()
        {
            if (heartGraphic == null)
                heartGraphic = GraphicDatabase.Get<Graphic_Single>("RDF/Anomaly/MetallicHeart/Heart/FleshmassHeart_CentralPart", ShaderDatabase.Cutout, new Vector2(0.72f, 0.72f), Color.white);
            if (heartGlowGraphic == null)
                heartGlowGraphic = GraphicDatabase.Get<Graphic_Single>("RDF/Anomaly/MetallicHeart/Heart/FleshmassHeart_CentralPart", ShaderDatabase.Transparent, new Vector2(0.92f, 0.92f), new Color(0.38f, 0.08f, 0.48f, 0.48f));
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            base.DrawAt(drawLoc, flip);
            if (!HasHeart) return;
            EnsureOverlayGraphics();
            Vector3 pos = drawLoc;
            pos.z += 0.08f;
            pos.y += 0.020f;
            int ticks = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            float pulse = 1f + 0.035f * Mathf.Sin(ticks * 0.035f);
            if (heartGlowGraphic != null)
            {
                Vector3 glowPos = pos;
                glowPos.y -= 0.002f;
                heartGlowGraphic.Draw(glowPos, Rot4.North, this, 0f);
            }
            if (heartGraphic != null)
            {
                Vector3 heartPos = pos;
                heartPos.z += 0.01f * pulse;
                heartGraphic.Draw(heartPos, Rot4.North, this, 0f);
            }
        }

        private static bool HeartFitsAt(IntVec3 cell, Map map, ThingDef heartDef)
        {
            if (map == null || heartDef == null || !cell.InBounds(map)) return false;
            CellRect rect = GenAdj.OccupiedRect(cell, Rot4.North, heartDef.Size);
            foreach (IntVec3 c in rect)
            {
                if (!c.InBounds(map)) return false;
                List<Thing> things = c.GetThingList(map);
                for (int i = 0; i < things.Count; i++)
                {
                    Thing t = things[i];
                    if (t is Building || t is Blueprint || t is Frame) return false;
                }
            }
            return true;
        }

        private static Faction EntitiesFaction()
        {
            FactionDef def = DefDatabase<FactionDef>.GetNamedSilentFail("Entities");
            return def == null || Find.FactionManager == null ? null : Find.FactionManager.FirstFactionOfDef(def);
        }

        private static void SpawnReleasedHeart(Map map, IntVec3 origin, int minRecoveryTicks, int maxRecoveryTicks)
        {
            if (map == null) return;
            ThingDef heartDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MetallicFleshmassHeart");
            if (heartDef == null) return;
            IntVec3 spawnCell;
            bool found = RCellFinder.TryFindRandomCellNearWith(origin,
                delegate(IntVec3 c) { return HeartFitsAt(c, map, heartDef); },
                map, out spawnCell, 8);
            if (!found) spawnCell = origin;
            Thing heart = ThingMaker.MakeThing(heartDef);
            Faction faction = EntitiesFaction();
            if (faction != null) heart.SetFaction(faction);
            try
            {
                GenSpawn.Spawn(heart, spawnCell, map);
                ThingWithComps twc = heart as ThingWithComps;
                CompMetallicHeartDefense comp = twc == null ? null : twc.GetComp<CompMetallicHeartDefense>();
                if (comp != null) comp.EnterDefeatedStateWithRecoveryWindow(minRecoveryTicks, maxRecoveryTicks, false);
                Messages.Message("Living Heart Storage breached. The captured Heart has re-emerged in a defeated state and will begin recovering in 2-4 RimWorld hours.", heart, MessageTypeDefOf.ThreatBig, false);
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Living Heart Storage could not release its captured Heart: " + ex.Message);
            }
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            Map map = Map;
            IntVec3 origin = Position;
            bool release = !heartReleaseHandled && HasHeart && map != null;
            int minRecovery = 5000;
            int maxRecovery = 10000;
            CompProperties_LivingHeartStorageProduction props = ProductionProps;
            if (props != null)
            {
                minRecovery = Math.Max(1, props.destroyedRecoveryMinTicks);
                maxRecovery = Math.Max(minRecovery, props.destroyedRecoveryMaxTicks);
            }
            if (release)
            {
                heartReleaseHandled = true;
                Thing core = HeartContainer.Count > 0 ? HeartContainer[0] : null;
                if (core != null)
                {
                    Thing taken = HeartContainer.Take(core);
                    if (taken != null && !taken.Destroyed) taken.Destroy(DestroyMode.Vanish);
                }
            }
            base.DeSpawn(mode);
            if (release) SpawnReleasedHeart(map, origin, minRecovery, maxRecovery);
        }
    }

    internal static class MetallicHeartStorageUtility
    {
        public static bool TryFindAvailableStorage(Pawn actor, Thing heart, out Building_RDFLivingHeartStorage storage, out string reason)
        {
            storage = null;
            reason = null;
            ThingDef storageDef = MetallicHeartDecisionDefCache.StorageDef;
            if (storageDef == null)
            {
                reason = "Living Heart Storage unavailable (Biotech required)";
                return false;
            }
            if (actor == null || heart == null || actor.Map == null || heart.Map != actor.Map)
            {
                reason = "heart/storage map unavailable";
                return false;
            }
            List<Thing> things = actor.Map.listerThings.ThingsOfDef(storageDef);
            if (things == null || things.Count == 0)
            {
                reason = "need an empty Living Heart Storage";
                return false;
            }
            float bestDistance = float.MaxValue;
            for (int i = 0; i < things.Count; i++)
            {
                Building_RDFLivingHeartStorage candidate = things[i] as Building_RDFLivingHeartStorage;
                if (candidate == null || !candidate.CanAcceptHeart) continue;
                if (candidate.Faction != null && candidate.Faction != Faction.OfPlayer) continue;
                if (!actor.CanReach(candidate, PathEndMode.InteractionCell, Danger.Deadly)) continue;
                float distance = heart.Position.DistanceToSquared(candidate.Position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    storage = candidate;
                }
            }
            if (storage == null)
            {
                reason = "need a reachable empty Living Heart Storage";
                return false;
            }
            return true;
        }
    }

    public class JobDriver_CaptureMetallicHeart : JobDriver
    {
        private bool corePrepared;
        private bool inserted;
        private Thing Heart { get { return job == null ? null : job.GetTarget(TargetIndex.A).Thing; } }
        private Building_RDFLivingHeartStorage Storage { get { return job == null ? null : job.GetTarget(TargetIndex.B).Thing as Building_RDFLivingHeartStorage; } }
        private Thing CapturedCore { get { return job == null ? null : job.GetTarget(TargetIndex.C).Thing; } }
        private CompMetallicHeartDefense HeartComp { get { ThingWithComps twc = Heart as ThingWithComps; return twc == null ? null : twc.GetComp<CompMetallicHeartDefense>(); } }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            Thing heart = Heart;
            Building_RDFLivingHeartStorage storage = Storage;
            return heart != null && storage != null
                && pawn.Reserve(heart, job, 1, -1, null, errorOnFailed)
                && pawn.Reserve(storage, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.B);
            this.FailOn(delegate { Building_RDFLivingHeartStorage s = Storage; return !inserted && (s == null || !s.CanAcceptHeart); });
            AddFinishAction(delegate
            {
                if (inserted || pawn == null || pawn.carryTracker == null) return;
                Thing core = CapturedCore;
                if (core != null && pawn.carryTracker.CarriedThing == core)
                {
                    Thing dropped;
                    pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out dropped);
                }
            });

            Toil gotoHeart = Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            gotoHeart.FailOn(new Func<bool>(delegate { CompMetallicHeartDefense c = HeartComp; return c == null || !c.IsDefeated; }));
            yield return gotoHeart;

            Toil work = Toils_General.Wait(600, TargetIndex.A);
            work.WithProgressBarToilDelay(TargetIndex.A);
            work.FailOn(new Func<bool>(delegate { CompMetallicHeartDefense c = HeartComp; return c == null || !c.IsDefeated; }));
            yield return work;

            Toil prepareCore = ToilMaker.MakeToil("RDF_CaptureMetallicHeart_PrepareCore");
            prepareCore.initAction = delegate
            {
                CompMetallicHeartDefense c = HeartComp;
                Thing core;
                if (c == null || !c.TryCreateCapturedHeartCore(pawn, out core) || core == null)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                job.targetC = core;
                corePrepared = true;
                pawn.Reserve(core, job, 1, -1, null, false);
            };
            prepareCore.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return prepareCore;

            Toil gotoCore = Toils_Goto.GotoThing(TargetIndex.C, PathEndMode.ClosestTouch);
            gotoCore.FailOn(new Func<bool>(delegate { return !corePrepared || CapturedCore == null || CapturedCore.Destroyed; }));
            yield return gotoCore;
            yield return Toils_Haul.StartCarryThing(TargetIndex.C, false, false, false, true);

            Toil gotoStorage = Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.InteractionCell);
            gotoStorage.FailOn(new Func<bool>(delegate { return Storage == null || !Storage.CanAcceptHeart || CapturedCore == null || pawn.carryTracker == null || pawn.carryTracker.CarriedThing != CapturedCore; }));
            yield return gotoStorage;

            Toil insert = ToilMaker.MakeToil("RDF_CaptureMetallicHeart_InsertStorage");
            insert.initAction = delegate
            {
                Building_RDFLivingHeartStorage storage = Storage;
                Thing core = CapturedCore;
                if (storage == null || core == null || pawn.carryTracker == null || pawn.carryTracker.CarriedThing != core || !storage.TryAcceptHeartFromCarrier(pawn))
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                inserted = true;
                Messages.Message(pawn.LabelShort + " secured the captured living latex heart in " + storage.LabelShort + ". It will now produce 20 Living Latex per RimWorld day.", storage, MessageTypeDefOf.PositiveEvent, false);
            };
            insert.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return insert;
        }
    }

    public class JobDriver_DestroyMetallicHeart : JobDriver
    {
        private Thing Heart { get { return job == null ? null : job.GetTarget(TargetIndex.A).Thing; } }
        private CompMetallicHeartDefense HeartComp { get { ThingWithComps twc = Heart as ThingWithComps; return twc == null ? null : twc.GetComp<CompMetallicHeartDefense>(); } }
        public override bool TryMakePreToilReservations(bool errorOnFailed) { return Heart != null && pawn.Reserve(Heart, job, 1, -1, null, errorOnFailed); }
        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(delegate { CompMetallicHeartDefense c = HeartComp; return c == null || !c.IsDefeated; });
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            Toil work = Toils_General.Wait(600, TargetIndex.A); work.WithProgressBarToilDelay(TargetIndex.A); yield return work;
            Toil finish = ToilMaker.MakeToil("RDF_DestroyMetallicHeart_Finish");
            finish.initAction = delegate { CompMetallicHeartDefense c = HeartComp; if (c != null) c.TryDestroyDefeatedHeart(pawn); };
            finish.defaultCompleteMode = ToilCompleteMode.Instant; yield return finish;
        }
    }

    // v0.4b0k2b: the old MetallicHeartDecisionFloatMenuBootstrap Harmony hook was
    // removed.  CompMetallicHeartDefense.CompFloatMenuOptions now supplies the
    // building's decision options through RimWorld's native ThingComp menu path.

    // =====================================================================
    // RDF Anomaly v0.4b0g - Metallic Heart organic defense growth
    //
    // The Heart keeps Vanilla Anomaly tendril growth. This comp only grows RDF
    // defense organs/creatures on already-created Metallic Bloom.
    // =====================================================================

    public class CompProperties_MetallicHeartDefense : CompProperties
    {
        public int maxNodes = 4;
        public int maxCreatures = 7;
        public int firstNodeMinTicks = 12000;
        public int firstNodeMaxTicks = 24000;
        public int nodeMinTicks = 45000;
        public int nodeMaxTicks = 75000;
        public int firstCreatureMinTicks = 18000;
        public int firstCreatureMaxTicks = 32000;
        public int creatureMinTicks = 42000;
        public int creatureMaxTicks = 70000;

        // v0.4b0j2: exact Furniture-style organic Metallic Sinkholes grown on the middle Bloom ring.
        public int maxSinkholes = 5;
        public int firstSinkholeMinTicks = 25000;
        public int firstSinkholeMaxTicks = 40000;
        public int sinkholeMinTicks = 55000;
        public int sinkholeMaxTicks = 80000;
        public int sinkholePulseMinCooldown = 30000;
        public int sinkholePulseMaxCooldown = 45000;
        public int sinkholeArmMinTicks = 30000;
        public int sinkholeArmMaxTicks = 45000;
        public float sinkholePulseChance = 0.30f;

        // v0.4b0k1: Vanilla-inspired network regeneration and defeated-heart decision state.
        // 2500 ticks = one RimWorld hour; 30000~60000 = 12~24 hours.
        public int regenerationIntervalTicks = 250;
        public int regenerationDamageDelayTicks = 2500;
        public int regenerationWeakMass = 6;
        public int regenerationMediumMass = 12;
        public int regenerationStrongMass = 20;
        public int regenerationWeakHitPoints = 3;
        public int regenerationMediumHitPoints = 8;
        public int regenerationStrongHitPoints = 18;
        public int defeatedDecisionMinTicks = 30000;
        public int defeatedDecisionMaxTicks = 60000;
        public int recoveryHitPoints = 200;

        public CompProperties_MetallicHeartDefense()
        {
            compClass = typeof(CompMetallicHeartDefense);
        }
    }

    public class CompMetallicHeartDefense : ThingComp
    {
        private int nextNodeTick;
        private int nextCreatureTick;
        private int nextSinkholeTick;
        private int nextSinkholePulseTick;
        private int nextRegenerationTick;
        private int regenerationBlockedUntilTick;
        private int lastHeartHitPoints;
        private int tendrilGrowthUntilNode;
        private bool defeated;
        private int defeatedRecoveryTick;
        private IntVec3 lastGrowthCell = IntVec3.Invalid;
        private int lastGrowthTick = -1;
        private static ThingDef heartDef;
        private static ThingDef nodeDef;
        private static ThingDef massDef;
        private static ThingDef activeMassDef;
        private static ThingDef sinkholeDef;
        private static SoundDef heartThrobSound;
        private static TerrainDef bloomDef;
        private static PawnKindDef slimeKind;
        private static PawnKindDef spiderKind;
        private static PawnKindDef arachneKind;
        private static FactionDef entitiesFactionDef;
        private bool arachneThresholdTriggered;

        public CompProperties_MetallicHeartDefense Props
        {
            get { return (CompProperties_MetallicHeartDefense)props; }
        }

        // v0.4b0k2b: native ThingComp float-menu path for the Heart building.
        // The older Harmony hook targeted Pawn.GetFloatMenuOptions first, so it
        // never reliably contributed options to Building_FleshmassHeart.  Supplying
        // the choices directly from the Heart's existing ThingComp is the same
        // proven RimWorld pattern already used by RDF Mimic furniture/tanks.
        public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
        {
            if (selPawn == null || parent == null || !parent.Spawned || !defeated) yield break;
            if (selPawn.Dead || selPawn.Downed || selPawn.Faction != Faction.OfPlayer) yield break;

            string reason;
            if (!CanDecisionInteract(selPawn, out reason))
            {
                yield return new FloatMenuOption("Capture Heart (" + reason + ")", null);
                yield return new FloatMenuOption("Destroy Heart (" + reason + ")", null);
                yield break;
            }

            Building_RDFLivingHeartStorage storage = null;
            string storageReason = null;
            JobDef captureJob = MetallicHeartDecisionDefCache.CaptureJob;
            if (captureJob != null && MetallicHeartStorageUtility.TryFindAvailableStorage(selPawn, parent, out storage, out storageReason))
            {
                Building_RDFLivingHeartStorage chosenStorage = storage;
                FloatMenuOption capture = new FloatMenuOption("Capture Heart", delegate
                {
                    Job job = JobMaker.MakeJob(captureJob, parent, chosenStorage);
                    job.playerForced = true;
                    selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                }, MenuOptionPriority.High);
                yield return FloatMenuUtility.DecoratePrioritizedTask(capture, selPawn, parent);
            }
            else
            {
                if (string.IsNullOrEmpty(storageReason)) storageReason = "need an empty Living Heart Storage";
                yield return new FloatMenuOption("Capture Heart (" + storageReason + ")", null);
            }

            JobDef destroyJob = MetallicHeartDecisionDefCache.DestroyJob;
            if (destroyJob != null)
            {
                FloatMenuOption destroy = new FloatMenuOption("Destroy Heart", delegate
                {
                    Job job = JobMaker.MakeJob(destroyJob, parent);
                    job.playerForced = true;
                    selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                }, MenuOptionPriority.High);
                yield return FloatMenuUtility.DecoratePrioritizedTask(destroy, selPawn, parent);
            }
        }

        private static ThingDef HeartDef
        {
            get { if (heartDef == null) heartDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MetallicFleshmassHeart"); return heartDef; }
        }
        private static ThingDef NodeDef
        {
            get { if (nodeDef == null) nodeDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MetallicCoatingNode"); return nodeDef; }
        }
        private static ThingDef MassDef
        {
            get { if (massDef == null) massDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MetallicFleshmass"); return massDef; }
        }
        private static ThingDef ActiveMassDef
        {
            get { if (activeMassDef == null) activeMassDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MetallicFleshmass_Active"); return activeMassDef; }
        }
        private static ThingDef SinkholeDef
        {
            get { if (sinkholeDef == null) sinkholeDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MetallicSinkhole"); return sinkholeDef; }
        }
        private static SoundDef HeartThrobSound
        {
            get { if (heartThrobSound == null) heartThrobSound = DefDatabase<SoundDef>.GetNamedSilentFail("FleshmassHeart_Throb"); return heartThrobSound; }
        }
        private static TerrainDef BloomDef
        {
            get { if (bloomDef == null) bloomDef = DefDatabase<TerrainDef>.GetNamedSilentFail("RDF_MetallicFlesh"); return bloomDef; }
        }
        private static PawnKindDef SlimeKind
        {
            get { if (slimeKind == null) slimeKind = DefDatabase<PawnKindDef>.GetNamedSilentFail("RDF_MetallicSlime"); return slimeKind; }
        }
        private static PawnKindDef SpiderKind
        {
            get { if (spiderKind == null) spiderKind = DefDatabase<PawnKindDef>.GetNamedSilentFail("RDF_MetallicSpiderSlime"); return spiderKind; }
        }
        private static PawnKindDef ArachneKind
        {
            get { if (arachneKind == null) arachneKind = DefDatabase<PawnKindDef>.GetNamedSilentFail("RDF_MetallicSlimeArachne"); return arachneKind; }
        }
        private static Faction EntitiesFaction
        {
            get
            {
                if (entitiesFactionDef == null)
                    entitiesFactionDef = DefDatabase<FactionDef>.GetNamedSilentFail("Entities");
                return entitiesFactionDef == null ? null : Find.FactionManager.FirstFactionOfDef(entitiesFactionDef);
            }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref nextNodeTick, "rdfMetallicHeartNextNodeTick", 0);
            Scribe_Values.Look(ref nextCreatureTick, "rdfMetallicHeartNextCreatureTick", 0);
            Scribe_Values.Look(ref nextSinkholeTick, "rdfMetallicHeartNextSinkholeTick", 0);
            Scribe_Values.Look(ref nextSinkholePulseTick, "rdfMetallicHeartNextSinkholePulseTick", 0);
            Scribe_Values.Look(ref nextRegenerationTick, "rdfMetallicHeartNextRegenerationTick", 0);
            Scribe_Values.Look(ref regenerationBlockedUntilTick, "rdfMetallicHeartRegenerationBlockedUntilTick", 0);
            Scribe_Values.Look(ref lastHeartHitPoints, "rdfMetallicHeartLastHitPoints", 0);
            Scribe_Values.Look(ref tendrilGrowthUntilNode, "rdfMetallicHeartGrowthUntilNode", 0);
            Scribe_Values.Look(ref arachneThresholdTriggered, "rdfMetallicHeartArachneTriggered", false);
            Scribe_Values.Look(ref defeated, "rdfMetallicHeartDefeated", false);
            Scribe_Values.Look(ref defeatedRecoveryTick, "rdfMetallicHeartDefeatedRecoveryTick", 0);
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            if (respawningAfterLoad) return;
            int now = Find.TickManager.TicksGame;
            nextNodeTick = now + Rand.RangeInclusive(Props.firstNodeMinTicks, Props.firstNodeMaxTicks);
            nextCreatureTick = now + Rand.RangeInclusive(Props.firstCreatureMinTicks, Props.firstCreatureMaxTicks);
            nextSinkholeTick = now + Rand.RangeInclusive(Props.firstSinkholeMinTicks, Props.firstSinkholeMaxTicks);
            nextSinkholePulseTick = now;
            nextRegenerationTick = now + Props.regenerationIntervalTicks;
            regenerationBlockedUntilTick = 0;
            lastHeartHitPoints = parent == null ? 0 : parent.HitPoints;
            tendrilGrowthUntilNode = Rand.RangeInclusive(5, 8);
            defeated = false;
            defeatedRecoveryTick = 0;
        }

        public override void CompTick()
        {
            base.CompTick();
            if (parent == null || !parent.Spawned || parent.Map == null) return;
            int now = Find.TickManager.TicksGame;

            if (!defeated && parent.HitPoints <= 1) EnterDefeatedState();
            if (defeated)
            {
                if (parent.HitPoints != 1) parent.HitPoints = 1;
                lastHeartHitPoints = 1;
                // Save/load safety for an old/corrupt defeated state that lacks a deadline.
                if (defeatedRecoveryTick <= 0)
                    defeatedRecoveryTick = now + Rand.RangeInclusive(Props.defeatedDecisionMinTicks, Props.defeatedDecisionMaxTicks);
                if (now >= defeatedRecoveryTick) RecoverFromDefeat();
                return;
            }

            if (nextNodeTick <= 0) nextNodeTick = now + Rand.RangeInclusive(Props.firstNodeMinTicks, Props.firstNodeMaxTicks);
            if (nextCreatureTick <= 0) nextCreatureTick = now + Rand.RangeInclusive(Props.firstCreatureMinTicks, Props.firstCreatureMaxTicks);
            if (nextSinkholeTick <= 0) nextSinkholeTick = now + Rand.RangeInclusive(Props.firstSinkholeMinTicks, Props.firstSinkholeMaxTicks);
            if (nextRegenerationTick <= 0) nextRegenerationTick = now + Props.regenerationIntervalTicks;
            if (tendrilGrowthUntilNode <= 0) tendrilGrowthUntilNode = Rand.RangeInclusive(5, 8);

            TrySinkholeDamagePulse(now);
            TryRegenerateFromBloom(now);
            TryTriggerArachneThreshold();

            if (now >= nextNodeTick)
            {
                TryGrowNode();
                nextNodeTick = now + Rand.RangeInclusive(Props.nodeMinTicks, Props.nodeMaxTicks);
            }
            if (now >= nextCreatureTick)
            {
                TryGrowCreature();
                nextCreatureTick = now + Rand.RangeInclusive(Props.creatureMinTicks, Props.creatureMaxTicks);
            }
            if (now >= nextSinkholeTick)
            {
                TryGrowSinkhole(false);
                nextSinkholeTick = now + Rand.RangeInclusive(Props.sinkholeMinTicks, Props.sinkholeMaxTicks);
            }
        }

        private int CountNearbyThing(ThingDef def, float radius)
        {
            if (def == null || parent == null || parent.Map == null) return 0;
            List<Thing> list = parent.Map.listerThings.ThingsOfDef(def);
            if (list == null) return 0;
            float r2 = radius * radius;
            int count = 0;
            for (int i = 0; i < list.Count; i++)
            {
                Thing t = list[i];
                if (t != null && t.Spawned && t.Position.DistanceToSquared(parent.Position) <= r2)
                    count++;
            }
            return count;
        }

        private int NearbyMassCount()
        {
            return CountNearbyThing(MassDef, 30f) + CountNearbyThing(ActiveMassDef, 30f);
        }

        public bool IsDefeated { get { return defeated; } }
        public int DefeatedRecoveryTick { get { return defeatedRecoveryTick; } }

        public void NotifyIncomingDamage()
        {
            if (Find.TickManager == null) return;
            int now = Find.TickManager.TicksGame;
            regenerationBlockedUntilTick = Math.Max(regenerationBlockedUntilTick, now + Props.regenerationDamageDelayTicks);
        }

        public void EnterDefeatedState()
        {
            EnterDefeatedStateWithRecoveryWindow(Props.defeatedDecisionMinTicks, Props.defeatedDecisionMaxTicks, true);
        }

        public void EnterDefeatedStateWithRecoveryWindow(int minTicks, int maxTicks, bool notifyPlayer)
        {
            if (parent == null || parent.Destroyed) return;
            minTicks = Math.Max(1, minTicks);
            maxTicks = Math.Max(minTicks, maxTicks);
            defeated = true;
            parent.HitPoints = 1;
            int now = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            defeatedRecoveryTick = now + Rand.RangeInclusive(minTicks, maxTicks);
            regenerationBlockedUntilTick = defeatedRecoveryTick;
            nextRegenerationTick = defeatedRecoveryTick;
            lastHeartHitPoints = 1;
            if (notifyPlayer && parent.Spawned)
                Messages.Message("The living latex heart has collapsed into a critical state. It is immune to further damage. Right-click it with a colonist to capture or destroy it before it recovers.", parent, MessageTypeDefOf.ThreatBig, false);
        }

        private void ResetDefenseTimersAfterRecovery(int now)
        {
            nextNodeTick = now + Rand.RangeInclusive(Props.firstNodeMinTicks, Props.firstNodeMaxTicks);
            nextCreatureTick = now + Rand.RangeInclusive(Props.firstCreatureMinTicks, Props.firstCreatureMaxTicks);
            nextSinkholeTick = now + Rand.RangeInclusive(Props.firstSinkholeMinTicks, Props.firstSinkholeMaxTicks);
            nextSinkholePulseTick = now + Rand.RangeInclusive(Props.sinkholePulseMinCooldown, Props.sinkholePulseMaxCooldown);
            tendrilGrowthUntilNode = Rand.RangeInclusive(5, 8);
        }

        public void RecoverFromDefeat()
        {
            if (!defeated || parent == null || parent.Destroyed) return;
            int now = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            defeated = false;
            defeatedRecoveryTick = 0;
            int recoveryHp = Math.Max(2, Props.recoveryHitPoints);
            if (parent.MaxHitPoints > 0) recoveryHp = Math.Min(recoveryHp, parent.MaxHitPoints);
            parent.HitPoints = recoveryHp;
            lastHeartHitPoints = recoveryHp;
            regenerationBlockedUntilTick = now + Props.regenerationDamageDelayTicks;
            nextRegenerationTick = regenerationBlockedUntilTick;
            ResetDefenseTimersAfterRecovery(now);
            MetallicHeartRecoveryUtility.TryRestartVanillaGrowth(parent);
            if (parent.Spawned)
                Messages.Message("The living latex heart has recovered. It is extending metallic tendrils again; regeneration will strengthen as its bloom network returns.", parent, MessageTypeDefOf.ThreatBig, false);
        }

        private int RegenerationHitPointsForMass(int mass)
        {
            if (mass >= Props.regenerationStrongMass) return Props.regenerationStrongHitPoints;
            if (mass >= Props.regenerationMediumMass) return Props.regenerationMediumHitPoints;
            if (mass >= Props.regenerationWeakMass) return Props.regenerationWeakHitPoints;
            return 0;
        }

        private string RegenerationTierLabel(int mass)
        {
            if (mass >= Props.regenerationStrongMass) return "strong";
            if (mass >= Props.regenerationMediumMass) return "medium";
            if (mass >= Props.regenerationWeakMass) return "weak";
            return "none";
        }

        private void TryRegenerateFromBloom(int now)
        {
            if (defeated || parent == null || parent.Destroyed || parent.MaxHitPoints <= 0) return;
            if (parent.HitPoints >= parent.MaxHitPoints) return;
            if (now < regenerationBlockedUntilTick || now < nextRegenerationTick) return;
            nextRegenerationTick = now + Math.Max(60, Props.regenerationIntervalTicks);
            int mass = NearbyMassCount();
            int heal = RegenerationHitPointsForMass(mass);
            if (heal <= 0) return;
            parent.HitPoints = Math.Min(parent.MaxHitPoints, parent.HitPoints + heal);
            lastHeartHitPoints = parent.HitPoints;
        }

        public bool CanDecisionInteract(Pawn actor, out string reason)
        {
            reason = null;
            if (!defeated) { reason = "heart is not defeated"; return false; }
            if (parent == null || !parent.Spawned || parent.Map == null) { reason = "heart is unavailable"; return false; }
            if (actor == null || actor.Dead || actor.Downed || actor.Faction != Faction.OfPlayer || actor.RaceProps == null || !actor.RaceProps.Humanlike)
            { reason = "requires a conscious colonist"; return false; }
            if (actor.Map != parent.Map || !actor.CanReach(parent, PathEndMode.Touch, Danger.Deadly)) { reason = "no path"; return false; }
            return true;
        }

        public bool TryCreateCapturedHeartCore(Pawn actor, out Thing captured)
        {
            captured = null;
            string reason;
            if (!CanDecisionInteract(actor, out reason)) return false;
            Map map = parent.Map;
            IntVec3 cell = parent.Position;
            ThingDef capturedDef = MetallicHeartDecisionDefCache.CapturedCoreDef;
            if (capturedDef == null)
            {
                Messages.Message("Capture failed: captured heart core Def is missing.", parent, MessageTypeDefOf.RejectInput, false);
                return false;
            }
            captured = ThingMaker.MakeThing(capturedDef);
            // Capture severs the old network from its Heart. Snapshot the connected
            // bloom before the Heart leaves the map, then let that abandoned network
            // decay independently over five RimWorld days.
            MetallicHeartCaptureDecayUtility.Begin(parent);
            parent.Destroy(DestroyMode.Vanish);
            GenSpawn.Spawn(captured, cell, map);
            return true;
        }

        public bool TryCaptureDefeatedHeart(Pawn actor)
        {
            Thing captured;
            if (!TryCreateCapturedHeartCore(actor, out captured)) return false;
            Messages.Message(actor.LabelShort + " captured the living latex heart core alive.", captured, MessageTypeDefOf.PositiveEvent, false);
            return true;
        }

        public bool TryDestroyDefeatedHeart(Pawn actor)
        {
            string reason;
            if (!CanDecisionInteract(actor, out reason)) return false;
            string actorName = actor.LabelShort;
            IntVec3 cell = parent.Position;
            Map map = parent.Map;
            parent.Destroy(DestroyMode.Vanish);
            Messages.Message(actorName + " destroyed the defeated living latex heart.", new TargetInfo(cell, map), MessageTypeDefOf.PositiveEvent, false);
            return true;
        }

        private int NearbyCreatureCount()
        {
            if (parent == null || parent.Map == null) return 0;
            IReadOnlyList<Pawn> pawns = parent.Map.mapPawns.AllPawnsSpawned;
            if (pawns == null) return 0;
            int count = 0;
            float r2 = 35f * 35f;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn p = pawns[i];
                if (p == null || p.kindDef == null || p.Position.DistanceToSquared(parent.Position) > r2) continue;
                string n = p.kindDef.defName;
                if (n == "RDF_MetallicSlime" || n == "RDF_MetallicSpiderSlime" || n == "RDF_MetallicSlimeArachne") count++;
            }
            return count;
        }

        private bool TryFindBloomCell(float minRadius, float maxRadius, out IntVec3 result)
        {
            result = IntVec3.Invalid;
            if (parent == null || parent.Map == null || BloomDef == null) return false;
            Map map = parent.Map;
            List<IntVec3> candidates = new List<IntVec3>();
            float min2 = minRadius * minRadius;
            float max2 = maxRadius * maxRadius;

            foreach (IntVec3 cell in GenRadial.RadialCellsAround(parent.Position, maxRadius, true))
            {
                if (!cell.InBounds(map)) continue;
                float d2 = cell.DistanceToSquared(parent.Position);
                if (d2 < min2 || d2 > max2) continue;
                if (map.terrainGrid.TerrainAt(cell) != BloomDef) continue;
                if (!cell.Standable(map)) continue;
                if (cell.GetEdifice(map) != null) continue;
                List<Thing> things = cell.GetThingList(map);
                bool hasPawn = false;
                if (things != null)
                {
                    for (int i = 0; i < things.Count; i++)
                    {
                        if (things[i] is Pawn) { hasPawn = true; break; }
                    }
                }
                if (hasPawn) continue;
                candidates.Add(cell);
            }

            if (candidates.Count == 0) return false;
            result = candidates[Rand.Range(0, candidates.Count)];
            return result.IsValid;
        }

        private bool TryFindSinkholeBloomCell(out IntVec3 result)
        {
            result = IntVec3.Invalid;
            if (parent == null || parent.Map == null || BloomDef == null) return false;
            Map map = parent.Map;
            List<IntVec3> candidates = new List<IntVec3>();
            const float minRadius = 7f;
            const float maxRadius = 15f;
            float min2 = minRadius * minRadius;
            float max2 = maxRadius * maxRadius;

            foreach (IntVec3 center in GenRadial.RadialCellsAround(parent.Position, maxRadius, true))
            {
                if (!center.InBounds(map)) continue;
                float d2 = center.DistanceToSquared(parent.Position);
                if (d2 < min2 || d2 > max2) continue;

                bool valid = map.terrainGrid.TerrainAt(center) == BloomDef && center.Standable(map) && center.GetEdifice(map) == null;
                if (valid)
                {
                    List<Thing> things = center.GetThingList(map);
                    if (things != null)
                    {
                        for (int i = 0; i < things.Count; i++)
                        {
                            Thing thing = things[i];
                            if (thing is Pawn || thing is Building || thing is Blueprint || thing is Frame) { valid = false; break; }
                        }
                    }
                }
                if (valid) candidates.Add(center);
            }

            if (candidates.Count == 0) return false;
            result = candidates[Rand.Range(0, candidates.Count)];
            return result.IsValid;
        }

        private bool TryFindSinkholeDebugCell(out IntVec3 result)
        {
            // DEV-only fallback: prefer the normal fully-bloomed 1x1 trap cell, but
            // allow a clear single cell near the Heart so mechanics can be tested
            // before the bloom reaches the normal defensive ring.
            if (TryFindSinkholeBloomCell(out result)) return true;
            result = IntVec3.Invalid;
            if (parent == null || parent.Map == null) return false;
            Map map = parent.Map;
            List<IntVec3> bloomCandidates = new List<IntVec3>();
            List<IntVec3> fallbackCandidates = new List<IntVec3>();
            const float minRadius = 4f;
            const float maxRadius = 18f;
            float min2 = minRadius * minRadius;
            float max2 = maxRadius * maxRadius;

            foreach (IntVec3 center in GenRadial.RadialCellsAround(parent.Position, maxRadius, true))
            {
                if (!center.InBounds(map)) continue;
                float d2 = center.DistanceToSquared(parent.Position);
                if (d2 < min2 || d2 > max2) continue;

                bool valid = center.Standable(map) && center.GetEdifice(map) == null;
                if (valid)
                {
                    List<Thing> things = center.GetThingList(map);
                    if (things != null)
                    {
                        for (int i = 0; i < things.Count; i++)
                        {
                            Thing thing = things[i];
                            if (thing is Pawn || thing is Building || thing is Blueprint || thing is Frame) { valid = false; break; }
                        }
                    }
                }
                if (!valid) continue;

                if (BloomDef != null && map.terrainGrid.TerrainAt(center) == BloomDef) bloomCandidates.Add(center);
                else fallbackCandidates.Add(center);
            }

            List<IntVec3> chosen = bloomCandidates.Count > 0 ? bloomCandidates : fallbackCandidates;
            if (chosen.Count == 0) return false;
            result = chosen[Rand.Range(0, chosen.Count)];
            return result.IsValid;
        }

        private int NearbySinkholeCount()
        {
            return CountNearbyThing(SinkholeDef, 20f);
        }

        private int NearbyArmedSinkholeCount()
        {
            if (SinkholeDef == null || parent == null || parent.Map == null) return 0;
            List<Thing> list = parent.Map.listerThings.ThingsOfDef(SinkholeDef);
            if (list == null) return 0;
            int count = 0;
            float r2 = 20f * 20f;
            for (int i = 0; i < list.Count; i++)
            {
                Thing t = list[i];
                if (t == null || !t.Spawned || t.Position.DistanceToSquared(parent.Position) > r2) continue;
                Building_RDFMetallicSinkhole hole = t as Building_RDFMetallicSinkhole;
                if (hole != null && hole.IsArmed) count++;
            }
            return count;
        }

        private bool TryGrowSinkhole(bool armImmediately)
        {
            return TryGrowSinkholeInternal(armImmediately, false);
        }

        private bool TryGrowSinkholeDebug(bool armImmediately)
        {
            return TryGrowSinkholeInternal(armImmediately, true);
        }

        private bool TryGrowSinkholeInternal(bool armImmediately, bool debugForce)
        {
            if (SinkholeDef == null || parent == null || parent.Map == null)
            {
                if (debugForce && parent != null) Messages.Message("DEV: Metallic Sinkhole spawn failed: sinkhole Def, Heart, or Map is unavailable.", parent, MessageTypeDefOf.RejectInput, false);
                return false;
            }
            if (!debugForce && NearbyMassCount() < 8) return false;
            if (!debugForce && NearbySinkholeCount() >= Props.maxSinkholes) return false;

            IntVec3 cell;
            bool found = debugForce ? TryFindSinkholeDebugCell(out cell) : TryFindSinkholeBloomCell(out cell);
            if (!found)
            {
                if (debugForce) Messages.Message("DEV: Metallic Sinkhole spawn failed: no clear 1x1 trap cell was found within 18 cells of the Heart.", parent, MessageTypeDefOf.RejectInput, false);
                return false;
            }
            try
            {
                Thing thing = ThingMaker.MakeThing(SinkholeDef);
                Faction faction = EntitiesFaction;
                if (faction != null) thing.SetFaction(faction);
                GenSpawn.Spawn(thing, cell, parent.Map);
                Building_RDFMetallicSinkhole hole = thing as Building_RDFMetallicSinkhole;
                if (hole != null && armImmediately)
                    hole.ArmFor(Rand.RangeInclusive(Props.sinkholeArmMinTicks, Props.sinkholeArmMaxTicks));
                if (debugForce)
                {
                    string state = armImmediately ? "ARMED" : "dormant";
                    Messages.Message("DEV: " + state + " Metallic Sinkhole spawned at " + cell.ToString() + ". Dev glow is forced visible while Dev Mode is enabled.", thing, MessageTypeDefOf.PositiveEvent, false);
                }
                return true;
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[RDF Anomaly] Metallic Heart could not grow a sinkhole: " + ex.Message, 90416310);
                if (debugForce) Messages.Message("DEV: Metallic Sinkhole spawn threw an exception. Check Player.log: " + ex.Message, parent, MessageTypeDefOf.RejectInput, false);
                return false;
            }
        }

        private bool TryArmExistingSinkhole()
        {
            if (SinkholeDef == null || parent == null || parent.Map == null) return false;
            List<Thing> list = parent.Map.listerThings.ThingsOfDef(SinkholeDef);
            if (list == null || list.Count == 0) return false;
            List<Building_RDFMetallicSinkhole> candidates = new List<Building_RDFMetallicSinkhole>();
            float r2 = 20f * 20f;
            for (int i = 0; i < list.Count; i++)
            {
                Building_RDFMetallicSinkhole hole = list[i] as Building_RDFMetallicSinkhole;
                if (hole == null || !hole.Spawned || hole.Position.DistanceToSquared(parent.Position) > r2) continue;
                if (hole.IsArmed || hole.HasVictim) continue;
                candidates.Add(hole);
            }
            if (candidates.Count == 0) return false;
            Building_RDFMetallicSinkhole chosen = candidates[Rand.Range(0, candidates.Count)];
            chosen.ArmFor(Rand.RangeInclusive(Props.sinkholeArmMinTicks, Props.sinkholeArmMaxTicks));
            return true;
        }

        private bool TryArmOrCreateSinkhole()
        {
            if (TryArmExistingSinkhole()) return true;
            return TryGrowSinkhole(true);
        }

        private bool TryArmOrCreateSinkholeDebug()
        {
            if (TryArmExistingSinkhole())
            {
                if (Prefs.DevMode) Messages.Message("DEV: Existing Metallic Sinkhole armed. Dev glow is forced visible while Dev Mode is enabled.", parent, MessageTypeDefOf.PositiveEvent, false);
                return true;
            }
            return TryGrowSinkholeDebug(true);
        }

        private void PlayDefensiveHeartbeatFeedback()
        {
            if (parent == null || !parent.Spawned || parent.Map == null) return;
            SoundDef sound = HeartThrobSound;
            if (sound == null) return;
            try { sound.PlayOneShot(new TargetInfo(parent.Position, parent.Map)); }
            catch (Exception ex) { Log.WarningOnce("[RDF Anomaly] Metallic Heart defensive heartbeat sound failed: " + ex.Message, 90416341); }
        }

        private void TrySinkholeDamagePulse(int now)
        {
            if (parent == null || parent.Destroyed || defeated) return;
            int hp = parent.HitPoints;
            if (lastHeartHitPoints <= 0)
            {
                lastHeartHitPoints = hp;
                return;
            }
            bool damaged = hp < lastHeartHitPoints;
            if (damaged) regenerationBlockedUntilTick = Math.Max(regenerationBlockedUntilTick, now + Props.regenerationDamageDelayTicks);
            lastHeartHitPoints = hp;
            if (!damaged || now < nextSinkholePulseTick) return;
            if (!Rand.Chance(Props.sinkholePulseChance)) return;
            if (TryArmOrCreateSinkhole())
            {
                PlayDefensiveHeartbeatFeedback();
                nextSinkholePulseTick = now + Rand.RangeInclusive(Props.sinkholePulseMinCooldown, Props.sinkholePulseMaxCooldown);
                if (Prefs.DevMode) Messages.Message("DEV: Metallic Heart defensive heartbeat armed a hidden sinkhole.", parent, MessageTypeDefOf.ThreatSmall, false);
            }
        }

        private bool TryGrowNode()
        {
            if (NodeDef == null || parent == null || parent.Map == null) return false;
            if (NearbyMassCount() < 6) return false;
            if (CountNearbyThing(NodeDef, 18f) >= Props.maxNodes) return false;

            IntVec3 cell;
            if (!TryFindBloomCell(4f, 10f, out cell)) return false;
            try
            {
                Thing node = ThingMaker.MakeThing(NodeDef);
                Faction faction = EntitiesFaction;
                if (faction != null) node.SetFaction(faction);
                GenSpawn.Spawn(node, cell, parent.Map);
                return true;
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[RDF Anomaly] Metallic Heart could not grow a coating node: " + ex.Message, 90416031);
                return false;
            }
        }

        public void NotifyTendrilGrowth(IntVec3 growthCell)
        {
            if (parent == null || !parent.Spawned || parent.Map == null) return;
            int now = Find.TickManager.TicksGame;

            // Ignore duplicate notifications from the same Vanilla spawn operation.
            if (lastGrowthTick == now && lastGrowthCell == growthCell) return;
            lastGrowthTick = now;
            lastGrowthCell = growthCell;

            if (tendrilGrowthUntilNode <= 0)
                tendrilGrowthUntilNode = Rand.RangeInclusive(5, 8);

            tendrilGrowthUntilNode--;
            if (tendrilGrowthUntilNode > 0) return;

            bool grown = TryGrowNode();
            // Successful nodes become progressively more sparse. If there was no
            // valid bloom cell yet, retry after only a couple of real growth events.
            tendrilGrowthUntilNode = grown ? Rand.RangeInclusive(8, 12) : Rand.RangeInclusive(2, 3);
        }

        public static void NotifyActiveTendrilSpawned(Thing activeMass)
        {
            if (activeMass == null || !activeMass.Spawned || activeMass.Map == null || HeartDef == null) return;
            List<Thing> hearts = activeMass.Map.listerThings.ThingsOfDef(HeartDef);
            if (hearts == null || hearts.Count == 0) return;

            Thing nearest = null;
            float best = 45f * 45f;
            for (int i = 0; i < hearts.Count; i++)
            {
                Thing heart = hearts[i];
                if (heart == null || !heart.Spawned) continue;
                float d2 = heart.Position.DistanceToSquared(activeMass.Position);
                if (d2 > best) continue;
                best = d2;
                nearest = heart;
            }
            ThingWithComps twc = nearest as ThingWithComps;
            if (twc == null) return;
            CompMetallicHeartDefense comp = twc.GetComp<CompMetallicHeartDefense>();
            if (comp != null) comp.NotifyTendrilGrowth(activeMass.Position);
        }

        private float HeartHealthFraction()
        {
            if (parent == null || parent.MaxHitPoints <= 0) return 1f;
            return Mathf.Clamp01((float)parent.HitPoints / (float)parent.MaxHitPoints);
        }

        private void TryTriggerArachneThreshold()
        {
            if (arachneThresholdTriggered || parent == null || !parent.Spawned || parent.Map == null || ArachneKind == null)
                return;
            if (HeartHealthFraction() > 0.20f) return;

            int wanted = Rand.RangeInclusive(1, 2);
            int spawned = 0;
            for (int i = 0; i < wanted; i++)
            {
                if (TrySpawnCreatureKind(ArachneKind)) spawned++;
            }

            // Lock only after at least one Arachne actually made it onto the map.
            // If all valid bloom cells were temporarily blocked, the next tick may retry.
            if (spawned > 0)
            {
                arachneThresholdTriggered = true;
                Messages.Message("The wounded living latex heart has formed " +
                    (spawned == 1 ? "a metallic slime arachne." : spawned + " metallic slime arachnes."),
                    parent, MessageTypeDefOf.ThreatBig, false);
            }
        }

        private void TryGrowCreature()
        {
            if (parent.Map == null || SlimeKind == null) return;
            int mass = NearbyMassCount();
            if (mass < 8 || NearbyCreatureCount() >= Props.maxCreatures) return;

            // v0.4b0g: final selector is Heart health, no longer bloom-maturity proxy.
            // High health = Slime; mid health = mixed; low health = mostly Spider Slime.
            float health = HeartHealthFraction();
            float spiderChance = 0f;
            if (health <= 0.20f) spiderChance = 0.80f;
            else if (health <= 0.35f) spiderChance = 0.70f;
            else if (health <= 0.65f) spiderChance = 0.35f;

            PawnKindDef kind = (SpiderKind != null && Rand.Chance(spiderChance)) ? SpiderKind : SlimeKind;
            TrySpawnCreatureKind(kind);
        }

        private bool TrySpawnCreatureKind(PawnKindDef kind)
        {
            if (kind == null || parent == null || parent.Map == null) return false;
            IntVec3 cell;
            if (!TryFindBloomCell(5f, 13f, out cell)) return false;
            try
            {
                Pawn pawn = PawnGenerator.GeneratePawn(kind, EntitiesFaction);
                GenSpawn.Spawn(pawn, cell, parent.Map);
                return true;
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[RDF Anomaly] Metallic Heart could not grow a slime defender: " + ex.Message, 90416032);
                return false;
            }
        }

        public override string CompInspectStringExtra()
        {
            if (parent == null || !parent.Spawned) return null;
            int now = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            if (defeated)
            {
                int ticksLeft = Math.Max(0, defeatedRecoveryTick - now);
                float hoursLeft = ticksLeft / 2500f;
                return "CRITICAL / DEFEATED - immune to damage\nDecision window: " + hoursLeft.ToString("0.0") + " RimWorld hours remaining\nRight-click with a colonist: Capture Heart or Destroy Heart";
            }
            if (!Prefs.DevMode) return null;
            int mass = NearbyMassCount();
            int regen = RegenerationHitPointsForMass(mass);
            int pulseTicksLeft = Math.Max(0, nextSinkholePulseTick - now);
            string pulseStatus = pulseTicksLeft <= 0 ? "ready" : (pulseTicksLeft / 2500f).ToString("0.0") + "h";
            return "RDF Heart health: " + Mathf.RoundToInt(HeartHealthFraction() * 100f) + "%; regeneration: " + RegenerationTierLabel(mass) +
                " (" + regen + " HP/" + Props.regenerationIntervalTicks + " ticks); defense: " +
                CountNearbyThing(NodeDef, 18f) + "/" + Props.maxNodes +
                " coating nodes, " + NearbyCreatureCount() + "/" + Props.maxCreatures +
                " slime defenders, " + NearbySinkholeCount() + "/" + Props.maxSinkholes +
                " sinkholes (" + NearbyArmedSinkholeCount() + " armed); heartbeat pulse " + pulseStatus + "; Arachne threshold " + (arachneThresholdTriggered ? "spent" : "armed") +
                "; nearby metallic mass " + mass + ".\nSinkhole DEV hook: b0j1d ACTIVE";
        }

        private void DebugSinkholeButton(bool armed)
        {
            try
            {
                Log.Message("[RDF Anomaly] b0j1d DEV sinkhole button fired; armed=" + armed + ", parent=" + (parent == null ? "null" : parent.LabelCap.ToString()));
                if (parent != null)
                    Messages.Message("DEV b0j1d: sinkhole button fired. Attempting guaranteed test spawn now.", parent, MessageTypeDefOf.NeutralEvent, false);

                bool ok = TryGrowSinkholeDebug(armed);
                if (!ok && parent != null)
                    Messages.Message("DEV b0j1d: force-spawn returned FALSE. See the immediately preceding rejection message and Player.log.", parent, MessageTypeDefOf.RejectInput, false);
            }
            catch (Exception ex)
            {
                Log.Error("[RDF Anomaly] b0j1d DEV sinkhole button threw: " + ex);
                if (parent != null)
                    Messages.Message("DEV b0j1d: sinkhole button threw an exception: " + ex.Message, parent, MessageTypeDefOf.RejectInput, false);
            }
        }

    }



    // =====================================================================
    // RDF Anomaly v0.4b0m - egg hatchlings become true wild animals.
    // RJW 6.0.3 copies the implanter faction into CompHatcher.hatcheeFaction;
    // for the two dedicated RDF wild PawnKinds we explicitly clear that value
    // immediately before hatch. Vanilla taming then assigns the successful
    // tamer's faction normally (player colonist or any player-faction handler).
    // =====================================================================
    [StaticConstructorOnStartup]
    internal static class MetallicWildEggHatchBootstrap
    {
        static MetallicWildEggHatchBootstrap()
        {
            try
            {
                MethodInfo target = AccessTools.Method(typeof(CompHatcher), "Hatch");
                MethodInfo prefix = AccessTools.Method(typeof(MetallicWildEggHatchBootstrap), "HatchPrefix");
                if (target != null && prefix != null)
                {
                    new Harmony("rdf.rubberdollfactory.anomaly.metallicwildhatch.v04b0m")
                        .Patch(target, new HarmonyMethod(prefix), null);
                    Log.Message("[RDF Anomaly] v0.4b0m wild egg-hatch faction guard installed.");
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Wild egg-hatch faction guard failed: " + ex.Message);
            }
        }

        public static void HatchPrefix(CompHatcher __instance)
        {
            if (__instance == null || __instance.Props == null || __instance.Props.hatcherPawn == null) return;
            string n = __instance.Props.hatcherPawn.defName;
            if (n == "RDF_MetallicSpiderSlime_Wild" || n == "RDF_MetallicSlimeArachne_Wild")
                __instance.hatcheeFaction = null;
        }
    }

    // =====================================================================
    // RDF Anomaly v0.4b0i6a - multi-prey RimVore + native RJW lifecycle + route-aware long-incubation eggs
    //
    // No RJW or RimVore assembly is referenced at compile time.  Every
    // optional integration is resolved only after its Defs/types are present.
    // =====================================================================

    internal static class MetallicCreatureBehaviorUtility
    {
        private static readonly Dictionary<int, int> nextGrappleAttempt = new Dictionary<int, int>();
        private static readonly Dictionary<int, int> nextBloomRunnerCaptureAttempt = new Dictionary<int, int>();
        private static readonly Dictionary<int, int> nextVoreAttempt = new Dictionary<int, int>();
        private static readonly HashSet<int> transferredGrappleVictims = new HashSet<int>();
        private static JobDef bloomRunnerCaptureJob;
        private static JobDef metallicGrappleJob;

        private static JobDef BloomRunnerCaptureJob
        {
            get
            {
                if (bloomRunnerCaptureJob == null)
                    bloomRunnerCaptureJob = DefDatabase<JobDef>.GetNamedSilentFail("RDF_BloomRunnerCaptureGrapple");
                return bloomRunnerCaptureJob;
            }
        }

        private static JobDef MetallicGrappleJob
        {
            get
            {
                if (metallicGrappleJob == null)
                    metallicGrappleJob = DefDatabase<JobDef>.GetNamedSilentFail("RDF_MetallicSlimeGrapple");
                return metallicGrappleJob;
            }
        }

        public static bool IsMetallicSlime(Pawn pawn)
        {
            return pawn != null && pawn.def != null && pawn.def.defName == "RDF_MetallicSlime";
        }

        public static bool IsSpiderOrArachne(Pawn pawn)
        {
            // Hostile Entity/Heart variants only. This method is intentionally
            // kept narrow because it gates the special combat grapple override.
            if (pawn == null || pawn.def == null) return false;
            string n = pawn.def.defName;
            return n == "RDF_MetallicSpiderSlime" || n == "RDF_MetallicSlimeArachne";
        }

        public static bool IsWildSpiderOrArachne(Pawn pawn)
        {
            if (pawn == null || pawn.def == null) return false;
            string n = pawn.def.defName;
            return n == "RDF_MetallicSpiderSlime_Wild" || n == "RDF_MetallicSlimeArachne_Wild";
        }

        public static bool IsAnySpiderOrArachne(Pawn pawn)
        {
            return IsSpiderOrArachne(pawn) || IsWildSpiderOrArachne(pawn);
        }

        public static bool IsBloomRunner(Pawn pawn)
        {
            return pawn != null && pawn.def != null && pawn.def.defName == "RDF_BloomRunner";
        }

        private static bool IsMetallicCreature(Pawn pawn)
        {
            return IsMetallicSlime(pawn) || IsAnySpiderOrArachne(pawn) || IsBloomRunner(pawn);
        }

        private static BodyPartRecord FindPart(Pawn pawn, string defName)
        {
            if (pawn == null || pawn.RaceProps == null || pawn.RaceProps.body == null || string.IsNullOrEmpty(defName)) return null;
            List<BodyPartRecord> parts = pawn.RaceProps.body.AllParts;
            for (int i = 0; i < parts.Count; i++)
            {
                BodyPartRecord p = parts[i];
                if (p != null && p.def != null && p.def.defName == defName) return p;
            }
            return null;
        }

        private static void EnsurePart(Pawn pawn, string hediffDefName, string bodyPartDefName, float severity)
        {
            if (pawn == null || pawn.health == null || string.IsNullOrEmpty(hediffDefName)) return;
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(hediffDefName);
            if (def == null) return; // RJW is absent or the current Def is unavailable.
            if (pawn.health.hediffSet.GetFirstHediffOfDef(def) != null) return;
            BodyPartRecord bodyPart = FindPart(pawn, bodyPartDefName);
            if (bodyPart == null) return;
            try
            {
                Hediff h = HediffMaker.MakeHediff(def, pawn, bodyPart);
                if (h == null) return;
                h.Severity = severity;
                pawn.health.AddHediff(h, bodyPart);
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[RDF Anomaly] Optional RJW anatomy could not add " + hediffDefName + " to " + pawn.def.defName + ": " + ex.Message,
                    90416210 + hediffDefName.GetHashCode());
            }
        }

        public static void EnsureRjwAnatomy(Pawn pawn)
        {
            if (!IsMetallicCreature(pawn) || pawn.Dead) return;

            // Bloom Runner is deliberately dual-anatomy regardless of gender.
            // Exact RJW 6.0.3 / 1.6 HediffDef names verified against the supplied source:
            // HorsePenis and HorseVagina. Both are attached to Genitals.
            // No Bloom Runner texture is changed by this integration.
            if (IsBloomRunner(pawn))
            {
                EnsurePart(pawn, "HorsePenis", "Genitals", 0.50f);
                EnsurePart(pawn, "HorseVagina", "Genitals", 0.50f);
                // RJW 6.0.3 Equine_Group uses the standard Anus Hediff; there is no HorseAnus Def.
                EnsurePart(pawn, "Anus", "Anus", 0.50f);
                return;
            }

            // Existing Metallic Slime / Spider / Arachne anatomy remains unchanged.
            EnsurePart(pawn, "SlimeTentacles", "Genitals", 0.50f);
            EnsurePart(pawn, "SlimeVagina", "Genitals", 0.50f);
            EnsurePart(pawn, "SlimeAnus", "Anus", 0.50f);
            if (pawn.def.defName == "RDF_MetallicSlimeArachne" || pawn.def.defName == "RDF_MetallicSlimeArachne_Wild")
                EnsurePart(pawn, "SlimeBreasts", "Chest", 0.50f);
        }

        private static bool IsAdultHumanTarget(Pawn attacker, Pawn target, float maxDistance)
        {
            if (attacker == null || target == null || target == attacker || target.Dead || target.Downed || !target.Spawned) return false;
            if (target.RaceProps == null || !target.RaceProps.Humanlike) return false;
            if ((target.DevelopmentalStage & DevelopmentalStage.Adult) == 0) return false;
            if (target.Map != attacker.Map) return false;
            if (attacker.Position.DistanceToSquared(target.Position) > maxDistance * maxDistance) return false;
            if (!attacker.CanReserveAndReach(target, PathEndMode.Touch, Danger.Deadly, 1, 0)) return false;
            return true;
        }

        private static bool IsAdultPlayerHumanTarget(Pawn attacker, Pawn target, float maxDistance)
        {
            if (!IsAdultHumanTarget(attacker, target, maxDistance)) return false;
            return target.Faction == Faction.OfPlayer;
        }

        private static Pawn FindAdultPlayerHumanTarget(Pawn attacker, float maxDistance)
        {
            if (attacker == null || attacker.Map == null) return null;
            IReadOnlyList<Pawn> pawns = attacker.Map.mapPawns.AllPawnsSpawned;
            Pawn best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn candidate = pawns[i];
                if (!IsAdultPlayerHumanTarget(attacker, candidate, maxDistance)) continue;
                float d = attacker.Position.DistanceToSquared(candidate.Position);
                if (d < bestDist) { bestDist = d; best = candidate; }
            }
            return best;
        }

        private static Pawn FindAdultHumanTarget(Pawn attacker, float maxDistance)
        {
            if (attacker == null || attacker.Map == null) return null;
            IReadOnlyList<Pawn> pawns = attacker.Map.mapPawns.AllPawnsSpawned;
            Pawn best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn candidate = pawns[i];
                if (!IsAdultHumanTarget(attacker, candidate, maxDistance)) continue;
                float d = attacker.Position.DistanceToSquared(candidate.Position);
                if (d < bestDist) { bestDist = d; best = candidate; }
            }
            return best;
        }

        private static bool CooldownElapsed(Dictionary<int, int> cache, Pawn pawn)
        {
            int next;
            return pawn != null && (!cache.TryGetValue(pawn.thingIDNumber, out next) || Find.TickManager.TicksGame >= next);
        }

        private static void ArmCooldown(Dictionary<int, int> cache, Pawn pawn, int minTicks, int maxTicks)
        {
            if (pawn == null) return;
            cache[pawn.thingIDNumber] = Find.TickManager.TicksGame + Rand.RangeInclusive(minTicks, maxTicks);
        }

        private static Pawn CombatHumanTarget(Pawn attacker, Job current, float maxDistance)
        {
            // Prefer the pawn the vanilla combat AI was actually about to attack.  This keeps
            // RDF special behavior on the same hostile target instead of selecting an unrelated
            // nearby humanlike pawn.
            Pawn direct = current == null ? null : current.targetA.Pawn;
            if (IsAdultHumanTarget(attacker, direct, maxDistance)) return direct;
            Pawn tracked = attacker != null && attacker.mindState != null ? attacker.mindState.enemyTarget as Pawn : null;
            if (IsAdultHumanTarget(attacker, tracked, maxDistance)) return tracked;
            return FindAdultHumanTarget(attacker, maxDistance);
        }

        private static Pawn CombatPlayerHumanTarget(Pawn attacker, Job current, float maxDistance)
        {
            Pawn direct = current == null ? null : current.targetA.Pawn;
            if (IsAdultPlayerHumanTarget(attacker, direct, maxDistance)) return direct;
            Pawn tracked = attacker != null && attacker.mindState != null ? attacker.mindState.enemyTarget as Pawn : null;
            if (IsAdultPlayerHumanTarget(attacker, tracked, maxDistance)) return tracked;
            return FindAdultPlayerHumanTarget(attacker, maxDistance);
        }

        private static bool IsOrdinaryMeleeCombatJob(Job job)
        {
            if (job == null || job.def == null) return false;
            // Fleshbeasts normally use AttackMelee. AttackStatic is accepted as a defensive
            // fallback. Some Anomaly/addon branches keep a custom JobDef while still using an
            // AttackMelee-derived driver, so also recognize that driver name instead of tying
            // RDF behavior to one specific ThinkTree/JobDef.
            string n = job.def.defName;
            if (n == "AttackMelee" || n == "AttackStatic") return true;

            Type driver = job.def.driverClass;
            if (driver == null) return false;
            string driverName = driver.FullName ?? driver.Name;
            return driverName.IndexOf("AttackMelee", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static void TryOverrideActiveCombat(Pawn pawn)
        {
            // Run below the ThinkTree/JobGiver layer. TPS pass 2 keeps the global
            // compatibility hook but rejects every non-RDF special creature before
            // touching the current job, anatomy bridge, cooldown dictionaries or target search.
            if (pawn == null || pawn.Dead || pawn.Downed || !pawn.Spawned || pawn.Map == null || pawn.jobs == null) return;

            bool isBloomRunner = IsBloomRunner(pawn);
            bool isSpiderOrArachne = IsSpiderOrArachne(pawn);
            bool isMetallicSlime = IsMetallicSlime(pawn);
            if (!isBloomRunner && !isSpiderOrArachne && !isMetallicSlime) return;

            Job current = pawn.CurJob;
            if (!IsOrdinaryMeleeCombatJob(current)) return;

            // RJW anatomy is established at SpawnSetup and repaired on Pawn.TickRare.
            // Do not rescan anatomy during every active-combat special-action probe.

            if (isBloomRunner)
            {
                // The aggressive mobile capture exists only while the Bloom Runner is not player-tamed.
                if (pawn.Faction == Faction.OfPlayer) return;

                CompBloomRunnerMobileCapture capture = pawn.TryGetComp<CompBloomRunnerMobileCapture>();
                if (capture == null || capture.HasOccupant) return;

                if (!CooldownElapsed(nextBloomRunnerCaptureAttempt, pawn)) return;
                JobDef captureJob = BloomRunnerCaptureJob;
                if (captureJob == null) return;
                Pawn target = CombatPlayerHumanTarget(pawn, current, 16f);
                if (target == null) return;

                // First-pass balance mirrors the established Spider/Arachne special-attack roll.
                if (!Rand.Chance(0.55f))
                {
                    ArmCooldown(nextBloomRunnerCaptureAttempt, pawn, 90, 180);
                    return;
                }

                Job special = JobMaker.MakeJob(captureJob, target);
                try
                {
                    pawn.jobs.StartJob(special, JobCondition.InterruptForced);
                    if (pawn.CurJob != null && pawn.CurJob.def == captureJob)
                    {
                        ArmCooldown(nextBloomRunnerCaptureAttempt, pawn, 1200, 2400);
                        return;
                    }
                }
                catch (Exception ex)
                {
                    Log.WarningOnce("[RDF Anomaly] Bloom Runner mobile capture grapple failed to start: " + ex.Message, 90416261);
                }
                ArmCooldown(nextBloomRunnerCaptureAttempt, pawn, 90, 180);
                return;
            }

            if (isSpiderOrArachne)
            {
                if (!CooldownElapsed(nextGrappleAttempt, pawn)) return;
                JobDef grapple = MetallicGrappleJob;
                if (grapple == null) return;
                Pawn target = CombatHumanTarget(pawn, current, 14f);
                if (target == null) return;

                if (!Rand.Chance(0.55f))
                {
                    // Keep the requested 55% roll, but a miss retries quickly instead of burning
                    // the old 20-40 second success cooldown.  This matters for the harder-hitting
                    // Arachne, which could otherwise down the colonist before getting a real roll.
                    ArmCooldown(nextGrappleAttempt, pawn, 90, 180);
                    return;
                }

                Job special = JobMaker.MakeJob(grapple, target);
                try
                {
                    pawn.jobs.StartJob(special, JobCondition.InterruptForced);
                    if (pawn.CurJob != null && pawn.CurJob.def == grapple)
                    {
                        ArmCooldown(nextGrappleAttempt, pawn, 1200, 2400);
                        return;
                    }
                }
                catch (Exception ex)
                {
                    Log.WarningOnce("[RDF Anomaly] Grapple combat override failed: " + ex.Message, 90416241);
                }
                ArmCooldown(nextGrappleAttempt, pawn, 90, 180);
                return;
            }

            if (isMetallicSlime)
            {
                // NO Grapple and NO Predator branch.  The Metallic Slime can only replace its
                // ordinary combat job with RimVore's RV2_VoreInitAsPrey job.
                if (!CooldownElapsed(nextVoreAttempt, pawn)) return;
                Pawn target = CombatHumanTarget(pawn, current, 12f);
                if (target == null) return;

                Job preyJob = RimVoreSoftBridge.TryMakeSlimePreyJob(pawn, target);
                if (preyJob == null)
                {
                    ArmCooldown(nextVoreAttempt, pawn, 90, 180);
                    return;
                }

                try
                {
                    pawn.jobs.StartJob(preyJob, JobCondition.InterruptForced);
                    if (pawn.CurJob == preyJob || (pawn.CurJob != null && pawn.CurJob.def == preyJob.def))
                    {
                        ArmCooldown(nextVoreAttempt, pawn, 1800, 3600);
                        Log.Message("[RDF Anomaly] Metallic Slime started forced RimVore PREY attack: " + pawn.LabelShortCap + " -> predator/container " + target.LabelShortCap);
                        return;
                    }
                }
                catch (Exception ex)
                {
                    Log.WarningOnce("[RDF Anomaly] Metallic Slime PREY combat override failed: " + ex.Message, 90416242);
                }
                ArmCooldown(nextVoreAttempt, pawn, 90, 180);
            }
        }

        public static void ApplyGrapple(Pawn target)
        {
            if (target == null || target.health == null) return;
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_MetallicSlimeGrappled");
            if (def == null) return;
            Hediff existing = target.health.hediffSet.GetFirstHediffOfDef(def);
            if (existing == null) target.health.AddHediff(def);
        }

        public static bool HasGrapple(Pawn target)
        {
            if (target == null || target.health == null) return false;
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_MetallicSlimeGrappled");
            return def != null && target.health.hediffSet.GetFirstHediffOfDef(def) != null;
        }

        public static void MarkGrappleTransferred(Pawn target)
        {
            if (target != null) transferredGrappleVictims.Add(target.thingIDNumber);
        }

        public static bool IsGrappleTransferred(Pawn target)
        {
            return target != null && transferredGrappleVictims.Contains(target.thingIDNumber);
        }

        public static void ReleaseGrapple(Pawn target)
        {
            if (target == null) return;
            transferredGrappleVictims.Remove(target.thingIDNumber);
            if (target.health == null) return;
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_MetallicSlimeGrappled");
            if (def == null) return;
            Hediff h = target.health.hediffSet.GetFirstHediffOfDef(def);
            if (h != null) target.health.RemoveHediff(h);
        }
    }


    public class CompProperties_BloomRunnerHorseGenitalOverlay : CompProperties
    {
        public CompProperties_BloomRunnerHorseGenitalOverlay()
        {
            compClass = typeof(CompBloomRunnerHorseGenitalOverlay);
        }
    }

    // c8: side-only horny equine anatomy for the Bloom Runner. The source artwork is the exact
    // SA0/RJW Horny/HorsePenis_4 + Balls/HorsePenis_4 bodypart pair from the user's Mod Basis.
    // SA0 renders these bodypart graphics at Vector2.one, so 2.0 x 2.0 is an exact 200%
    // scale pass for the deliberately oversized Bloom Runner.
    [StaticConstructorOnStartup]
    public class CompBloomRunnerHorseGenitalOverlay : ThingComp
    {
        private static Graphic horseGenitalGraphic;
        private static HediffDef horsePenisDef;

        private static Graphic HorseGenitalGraphic
        {
            get
            {
                if (horseGenitalGraphic == null)
                {
                    horseGenitalGraphic = GraphicDatabase.Get<Graphic_Multi>(
                        "RDF/Anomaly/MetallicHeart/Creatures/BloomRunner/BloomRunnerHorseGenitals",
                        ShaderDatabase.Cutout, new Vector2(2.0f, 2.0f), Color.white);
                }
                return horseGenitalGraphic;
            }
        }

        private static HediffDef HorsePenisDef
        {
            get
            {
                if (horsePenisDef == null)
                    horsePenisDef = DefDatabase<HediffDef>.GetNamedSilentFail("HorsePenis");
                return horsePenisDef;
            }
        }

        private static bool HasHorsePenis(Pawn runner)
        {
            HediffDef def = HorsePenisDef;
            return runner != null && runner.health != null && def != null &&
                   runner.health.hediffSet.GetFirstHediffOfDef(def) != null;
        }

        private static Vector3 GenitalOffset(Rot4 rot)
        {
            // c10 screenshot-driven side anchor: move the 2x SA0 horny-equine graphic
            // rearward onto the visible flank while keeping it close to the underside.
            // North/South remain hidden in PostDraw, so only the side offsets matter.
            if (rot == Rot4.East) return new Vector3(-0.40f, 0f, -0.08f);
            if (rot == Rot4.West) return new Vector3(0.40f, 0f, -0.08f);
            return Vector3.zero;
        }

        private static float GenitalExtraRotation(Rot4 rot)
        {
            // Match the user's green side-view guide: the shaft angles down from the flank
            // instead of staying horizontal. Mirror the angle between East and West.
            if (rot == Rot4.East) return 55f;
            if (rot == Rot4.West) return -55f;
            return 0f;
        }

        public override void PostDraw()
        {
            base.PostDraw();
            Pawn runner = parent as Pawn;
            if (runner == null || !runner.Spawned || runner.Dead || !HasHorsePenis(runner))
                return;

            // c8: genital anatomy is intentionally visible from East/West only.
            // North/South are hidden completely per the approved Bloom Runner pass.
            if (!runner.Rotation.IsHorizontal) return;

            try
            {
                Graphic graphic = HorseGenitalGraphic;
                if (graphic == null) return;
                Vector3 loc = runner.DrawPos + GenitalOffset(runner.Rotation);
                // Above the native animal body, below the c6/c7 captive (0.120) and leg overlay.
                loc.y = runner.DrawPos.y + 0.060f;
                graphic.Draw(loc, runner.Rotation, runner, GenitalExtraRotation(runner.Rotation));
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[RDF Anomaly] Bloom Runner horse-genital overlay failed: " + ex.Message, 90416264);
            }
        }
    }

    public class CompProperties_BloomRunnerMobileCapture : CompProperties
    {
        public CompProperties_BloomRunnerMobileCapture()
        {
            compClass = typeof(CompBloomRunnerMobileCapture);
        }
    }

    // First mobile-anchor pass: the Bloom Runner itself owns one captured pawn.
    // The captive is held inside the runner rather than left as a second pathing pawn,
    // so the runner can move normally while the occupant remains attached to it.
    // Onahole integration is deliberately soft: when OnaholeBond exists, the mobile
    // capture adds that native Onahole restraint marker, but does not start BeOnahole
    // because that native job requires a stationary bed/building anchor.
    [StaticConstructorOnStartup]
    public class CompBloomRunnerMobileCapture : ThingComp, IThingHolder, IThingHolderWithDrawnPawn
    {
        IThingHolder IThingHolder.ParentHolder { get { return parent as IThingHolder; } }

        private ThingOwner<Thing> innerContainer;
        private bool addedOnaholeBond;
        private bool addedOnaholeAnalMachine;
        private bool voluntaryRecreationSession;
        private int voluntaryRecreationTicksLeft;
        private List<Apparel> voluntaryRecreationApparel;
        private List<bool> voluntaryRecreationApparelLocked;
        private const int VoluntaryRecreationDurationTicks = 5000;
        // Mobile analogue of the native Onahole anal-machine progression.
        // Exact native first-cycle defaults from RJW JobDriver_Sex / JobDriver_BeOnahole:
        // sex_ticks=1000, orgasmstick=180. BeOnahole does not call setup_ticks() before
        // its first infinite toil. After the first machine orgasm, SetupOrgasmTicks() uses
        // duration=5000, need=(1 + rjw.xxx.need_some_sex(pawn)) and Rand.Range(0.75, 0.90).
        private int mobileAnalSexTicks = 1000;
        private int mobileAnalOrgasmTick = 180;
        // Retained only for save compatibility with the pre-QA c8 worktree; runtime cadence
        // now mirrors native pawn.IsHashIntervalTick(60) directly.
        private int nextMobileAnalStimTick;
        private static MethodInfo rjwSexSatisfactionMethod;
        private static bool searchedRjwSexSatisfactionMethod;
        private static MethodInfo rjwNeedSomeSexMethod;
        private static bool searchedRjwNeedSomeSexMethod;

        private static Graphic captiveForegroundGraphic;
        private static Graphic analMachineBackgroundGraphic;
        private static Graphic[] analMachineAnusFrames;
        private static Graphic[] analMachinePistonFrames;

        private static Graphic CaptiveForegroundGraphic
        {
            get
            {
                if (captiveForegroundGraphic == null)
                {
                    captiveForegroundGraphic = GraphicDatabase.Get<Graphic_Multi>(
                        "RDF/Anomaly/MetallicHeart/Creatures/BloomRunner/BloomRunnerForeground",
                        ShaderDatabase.Cutout, new Vector2(5.10f, 5.10f), Color.white);
                }
                return captiveForegroundGraphic;
            }
        }


        private static void EnsureAnalMachineGraphics()
        {
            if (analMachineBackgroundGraphic == null)
            {
                analMachineBackgroundGraphic = GraphicDatabase.Get<Graphic_Single>(
                    "RDF/Anomaly/MetallicHeart/Creatures/BloomRunner/AnalMachine/AnusBackground",
                    ShaderDatabase.Transparent, new Vector2(0.50f, 0.50f), Color.white);
            }

            if (analMachineAnusFrames == null)
            {
                analMachineAnusFrames = new Graphic[16];
                for (int i = 0; i < analMachineAnusFrames.Length; i++)
                {
                    analMachineAnusFrames[i] = GraphicDatabase.Get<Graphic_Single>(
                        "RDF/Anomaly/MetallicHeart/Creatures/BloomRunner/AnalMachine/Anus/Anus_" + i.ToString("00"),
                        ShaderDatabase.Transparent, new Vector2(0.50f, 0.50f), Color.white);
                }
            }

            if (analMachinePistonFrames == null)
            {
                analMachinePistonFrames = new Graphic[16];
                for (int i = 0; i < analMachinePistonFrames.Length; i++)
                {
                    analMachinePistonFrames[i] = GraphicDatabase.Get<Graphic_Single>(
                        "RDF/Anomaly/MetallicHeart/Creatures/BloomRunner/AnalMachine/Piston/Piston_" + i.ToString("00"),
                        ShaderDatabase.Transparent, new Vector2(0.50f, 0.50f), Color.white);
                }
            }
        }

        private static float GetRjwSexSatisfaction(Pawn pawn)
        {
            try
            {
                if (!searchedRjwSexSatisfactionMethod)
                {
                    searchedRjwSexSatisfactionMethod = true;
                    Type xxxType = MimicOptionalTypeCache.Get("rjw.xxx");
                    if (xxxType != null)
                    {
                        rjwSexSatisfactionMethod = xxxType.GetMethod(
                            "get_sex_satisfaction",
                            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                            null, new Type[] { typeof(Pawn) }, null);
                    }
                }

                if (rjwSexSatisfactionMethod != null)
                {
                    object value = rjwSexSatisfactionMethod.Invoke(null, new object[] { pawn });
                    if (value != null) return Math.Max(Convert.ToSingle(value), 0.1f);
                }
            }
            catch { }
            return 1f;
        }

        private static void ApplyMobileAnalMachineSatisfaction(Pawn victim)
        {
            if (victim == null || victim.needs == null || victim.needs.AllNeeds == null) return;
            for (int i = 0; i < victim.needs.AllNeeds.Count; i++)
            {
                Need need = victim.needs.AllNeeds[i];
                if (need == null || need.def == null || need.def.defName != "Sex") continue;
                // Mirrors JobDriver_BeOnahole.MachineSatisfy(): 0.4 * max(RJW sex satisfaction, 0.1).
                need.CurLevel += 0.40f * GetRjwSexSatisfaction(victim);
                break;
            }
        }

        private static float GetRjwNeedSomeSex(Pawn pawn)
        {
            try
            {
                if (!searchedRjwNeedSomeSexMethod)
                {
                    searchedRjwNeedSomeSexMethod = true;
                    Type xxxType = MimicOptionalTypeCache.Get("rjw.xxx");
                    if (xxxType != null)
                    {
                        rjwNeedSomeSexMethod = xxxType.GetMethod(
                            "need_some_sex",
                            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                            null, new Type[] { typeof(Pawn) }, null);
                    }
                }

                if (rjwNeedSomeSexMethod != null)
                {
                    object value = rjwNeedSomeSexMethod.Invoke(null, new object[] { pawn });
                    if (value != null) return Convert.ToSingle(value);
                }
            }
            catch { }
            return 0f;
        }

        private void ResetMobileAnalProgress()
        {
            // Exact BeOnahole first-cycle defaults. The native override does not call
            // JobDriver_SexBaseReciever.DoSetup(), so setup_ticks() is skipped initially.
            mobileAnalSexTicks = 1000;
            mobileAnalOrgasmTick = 180;
            nextMobileAnalStimTick = 0;
        }

        private void SetupNextMobileAnalOrgasmTicks(Pawn victim)
        {
            // Mirrors RJW JobDriver_Sex.SetupOrgasmTicks() after MachineOrgasm():
            //   need = 1 + need_some_sex(pawn) for human pawns
            //   orgasmstick = 180
            //   sex_ticks = (duration / need) * Rand.Range(0.75, 0.90)
            // JobDriver_BeOnahole never initializes duration through setup_ticks(), so its
            // inherited class default duration remains 5000 for these subsequent cycles.
            float need = 1f + GetRjwNeedSomeSex(victim);
            if (need < 0.1f) need = 1f;
            mobileAnalOrgasmTick = 180;
            mobileAnalSexTicks = (int)((5000f / need) * Rand.Range(0.75f, 0.90f));
        }

        private void TickMobileAnalMachine(Pawn victim)
        {
            if (victim == null || victim.Dead || victim.health == null) return;

            // Exact native HediffComp_OnaholeBase cadence: pawn.IsHashIntervalTick(interval),
            // with interval=60 from OnaholeAnalSexMachine. Check the cadence before touching
            // the HediffSet so 59/60 runner ticks avoid the anatomy-state lookup entirely.
            if (!victim.IsHashIntervalTick(60)) return;

            HediffDef analDef = MimicDefCache.OnaholeAnalMachine;
            if (analDef == null || victim.health.hediffSet.GetFirstHediffOfDef(analDef) == null) return;

            // Exact HediffComp_SexMachines effect + JobDriver_BeOnahole.AddOrgasmProgress():
            // orgasmstick += RandomInRange(5..10); sex_ticks -= the same amount.
            int added = Rand.RangeInclusive(5, 10);
            mobileAnalOrgasmTick += added;
            mobileAnalSexTicks -= added;

            if (mobileAnalSexTicks <= mobileAnalOrgasmTick)
            {
                ApplyMobileAnalMachineSatisfaction(victim);
                SetupNextMobileAnalOrgasmTicks(victim);
            }
        }

        private static bool HasAnalMachineState(Pawn victim)
        {
            HediffDef analDef = MimicDefCache.OnaholeAnalMachine;
            return victim != null && victim.health != null && analDef != null &&
                   victim.health.hediffSet.GetFirstHediffOfDef(analDef) != null;
        }

        private void DrawAnalMachineFloatingOverlay(Pawn runner, Pawn victim, Vector3 captiveDrawLoc)
        {
            if (runner == null || victim == null || !runner.Rotation.IsHorizontal || !HasAnalMachineState(victim))
                return;

            EnsureAnalMachineGraphics();
            int frame = Mathf.FloorToInt((Find.TickManager.TicksGame * 16f) / 60f) % 16;

            // c10 keeps the actual Onahole cross-section transform from c9 but re-anchors it
            // approximation. Native FullFunctionOnaholeBed uses a common +0.91 overlay
            // origin, then Background/Anus -0.51 and Piston -0.40, producing an exact
            // 0.11-tile piston offset. The bed is forced North, so all three source graphics
            // must be drawn North; drawing them South rotates the individual 256px canvases
            // by 180 degrees and breaks their internal registration.
            //
            // For the mobile Bloom Runner we decouple the floating diagnostic from the prone
            // pawn position and anchor it over the visible rear flank. East mirrors to the
            // screen-left flank, West to screen-right. Internal Onahole spacing stays unchanged.
            float flankX = runner.Rotation == Rot4.East ? -0.72f : 0.72f;
            Vector3 crossSectionOrigin = runner.DrawPos + new Vector3(flankX, 0f, 0.04f);

            Vector3 backgroundLoc = crossSectionOrigin;
            backgroundLoc.y = HeldPawnDrawPos_Y + 0.020f;
            Vector3 anusLoc = crossSectionOrigin;
            anusLoc.y = HeldPawnDrawPos_Y + 0.060f;
            Vector3 pistonLoc = crossSectionOrigin + new Vector3(0.11f, 0f, 0f);
            pistonLoc.y = HeldPawnDrawPos_Y + 0.050f;

            if (analMachineBackgroundGraphic != null)
                analMachineBackgroundGraphic.Draw(backgroundLoc, Rot4.North, runner);
            if (analMachinePistonFrames != null && frame >= 0 && frame < analMachinePistonFrames.Length &&
                analMachinePistonFrames[frame] != null)
                analMachinePistonFrames[frame].Draw(pistonLoc, Rot4.North, runner);
            if (analMachineAnusFrames != null && frame >= 0 && frame < analMachineAnusFrames.Length &&
                analMachineAnusFrames[frame] != null)
                analMachineAnusFrames[frame].Draw(anusLoc, Rot4.North, runner);
        }

        private ThingOwner<Thing> Container
        {
            get
            {
                if (innerContainer == null)
                    innerContainer = new ThingOwner<Thing>(this, true, LookMode.Deep, false);
                return innerContainer;
            }
        }

        public CompBloomRunnerMobileCapture()
        {
            innerContainer = new ThingOwner<Thing>(this, true, LookMode.Deep, false);
            voluntaryRecreationApparel = new List<Apparel>();
            voluntaryRecreationApparelLocked = new List<bool>();
        }

        private Pawn Runner { get { return parent as Pawn; } }

        public Pawn Occupant
        {
            get
            {
                for (int i = 0; i < Container.Count; i++)
                {
                    Pawn pawn = Container[i] as Pawn;
                    if (pawn != null) return pawn;
                }
                return null;
            }
        }

        public bool HasOccupant { get { return Occupant != null; } }

        // Native RimWorld held-pawn contract. The captive remains one real pawn in
        // this ThingOwner. c7 preserves the approved c6 captive render and adds anatomy/strip separately;
        // the selected near-leg anatomy remains a dedicated foreground layer.
        public float HeldPawnDrawPos_Y
        {
            get
            {
                Pawn runner = Runner;
                if (runner == null) return AltitudeLayer.Pawn.AltitudeFor() + 0.120f;
                return runner.DrawPos.y + 0.120f;
            }
        }

        public float HeldPawnBodyAngle
        {
            get
            {
                Pawn runner = Runner;
                // Preserve the approved c3 longitudinal direction: the captive's head points
                // toward the Bloom Runner's front legs.
                return runner == null ? 180f : runner.Rotation.AsAngle;
            }
        }

        // Side-view captive is prone: the body axis stays unchanged, but the back faces
        // the Bloom Runner underside instead of the pawn being rendered face-up.
        public PawnPosture HeldPawnPosture { get { return PawnPosture.LayingOnGroundNormal; } }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Deep.Look(ref innerContainer, "rdfBloomRunnerMobileCapture", this);
            Scribe_Values.Look(ref addedOnaholeBond, "rdfBloomRunnerAddedOnaholeBond", false);
            Scribe_Values.Look(ref addedOnaholeAnalMachine, "rdfBloomRunnerAddedOnaholeAnalMachine", false);
            Scribe_Values.Look(ref mobileAnalSexTicks, "rdfBloomRunnerAnalSexTicks", 1000);
            Scribe_Values.Look(ref mobileAnalOrgasmTick, "rdfBloomRunnerAnalOrgasmTick", 180);
            Scribe_Values.Look(ref nextMobileAnalStimTick, "rdfBloomRunnerNextAnalStimTick", 0);
            Scribe_Values.Look(ref voluntaryRecreationSession, "rdfBloomRunnerVoluntaryRecreationSession", false);
            Scribe_Values.Look(ref voluntaryRecreationTicksLeft, "rdfBloomRunnerVoluntaryRecreationTicksLeft", 0);
            Scribe_Collections.Look(ref voluntaryRecreationApparel, "rdfBloomRunnerVoluntaryRecreationApparel", LookMode.Reference);
            Scribe_Collections.Look(ref voluntaryRecreationApparelLocked, "rdfBloomRunnerVoluntaryRecreationApparelLocked", LookMode.Value);
            if (innerContainer == null)
                innerContainer = new ThingOwner<Thing>(this, true, LookMode.Deep, false);
            if (voluntaryRecreationApparel == null) voluntaryRecreationApparel = new List<Apparel>();
            if (voluntaryRecreationApparelLocked == null) voluntaryRecreationApparelLocked = new List<bool>();
            if (Scribe.mode == LoadSaveMode.PostLoadInit && innerContainer.removeContentsIfDestroyed)
                innerContainer.removeContentsIfDestroyed = false;
        }

        public ThingOwner GetDirectlyHeldThings() { return Container; }

        public void GetChildHolders(List<IThingHolder> outChildren)
        {
            ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());
        }

        private static HediffDef CapturedDef
        {
            get { return DefDatabase<HediffDef>.GetNamedSilentFail("RDF_BloomRunnerCaptured"); }
        }

        private static HediffDef RecreationBoundDef
        {
            get { return DefDatabase<HediffDef>.GetNamedSilentFail("RDF_BloomRunnerRecreationBound"); }
        }

        private static void AddHediffIfMissing(Pawn pawn, HediffDef def)
        {
            if (pawn == null || pawn.health == null || def == null) return;
            if (pawn.health.hediffSet.GetFirstHediffOfDef(def) == null)
                pawn.health.AddHediff(def);
        }

        private static void RemoveHediff(Pawn pawn, HediffDef def)
        {
            if (pawn == null || pawn.health == null || def == null) return;
            Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(def);
            if (h != null && pawn.health.hediffSet.hediffs.Contains(h))
                pawn.health.RemoveHediff(h);
        }

        private void ApplyCaptureState(Pawn victim, bool voluntary, bool stopJobs)
        {
            AddHediffIfMissing(victim, voluntary ? RecreationBoundDef : CapturedDef);

            HediffDef bond = MimicDefCache.OnaholeBond;
            if (bond != null && victim.health != null && victim.health.hediffSet.GetFirstHediffOfDef(bond) == null)
            {
                victim.health.AddHediff(bond);
                addedOnaholeBond = true;
            }

            // c8 mobile Onahole anal-machine state. Use the exact native Def when the
            // Onahole extension is loaded, attached to the RJW Anus body part when present.
            HediffDef analMachine = MimicDefCache.OnaholeAnalMachine;
            if (analMachine != null && victim.health != null &&
                victim.health.hediffSet.GetFirstHediffOfDef(analMachine) == null)
            {
                try
                {
                    // Mirror Onahole's own TryAddHediffOfDef path: AddHediff(def) lets
                    // Onahole's HediffDef/defaultInstallPart semantics choose the proper target.
                    victim.health.AddHediff(analMachine);
                    addedOnaholeAnalMachine = true;
                }
                catch (Exception ex)
                {
                    Log.WarningOnce("[RDF Anomaly] Bloom Runner could not add OnaholeAnalSexMachine: " + ex.Message, 90416266);
                }
            }
            ResetMobileAnalProgress();

            if (victim.jobs != null)
            {
                if (stopJobs) victim.jobs.StopAll();
                victim.jobs.posture = PawnPosture.Standing;
            }
            victim.Rotation = Rot4.South;
        }

        private void ClearCaptureState(Pawn victim)
        {
            RemoveHediff(victim, CapturedDef);
            RemoveHediff(victim, RecreationBoundDef);
            if (addedOnaholeBond)
                RemoveHediff(victim, MimicDefCache.OnaholeBond);
            addedOnaholeBond = false;

            if (addedOnaholeAnalMachine)
                RemoveHediff(victim, MimicDefCache.OnaholeAnalMachine);
            addedOnaholeAnalMachine = false;
            ResetMobileAnalProgress();

            if (victim != null && victim.Drawer != null && victim.Drawer.renderer != null)
                victim.Drawer.renderer.SetAllGraphicsDirty();
        }

        private void ClearVoluntaryApparelTracking()
        {
            if (voluntaryRecreationApparel == null) voluntaryRecreationApparel = new List<Apparel>();
            if (voluntaryRecreationApparelLocked == null) voluntaryRecreationApparelLocked = new List<bool>();
            voluntaryRecreationApparel.Clear();
            voluntaryRecreationApparelLocked.Clear();
        }

        private bool TryUnequipVoluntaryApparel(Pawn victim)
        {
            ClearVoluntaryApparelTracking();
            if (victim == null || victim.apparel == null) return true;

            List<Apparel> worn = new List<Apparel>(victim.apparel.WornApparel);
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel apparel = worn[i];
                if (apparel == null || apparel.Destroyed) continue;
                bool wasLocked = victim.apparel.IsLocked(apparel);
                if (wasLocked) victim.apparel.Unlock(apparel);

                victim.apparel.Remove(apparel);
                if (!Container.TryAdd(apparel))
                {
                    try { victim.apparel.Wear(apparel, false, wasLocked); } catch { }
                    RestoreVoluntaryApparel(victim);
                    return false;
                }

                voluntaryRecreationApparel.Add(apparel);
                voluntaryRecreationApparelLocked.Add(wasLocked);
            }
            if (victim.Drawer != null && victim.Drawer.renderer != null)
                victim.Drawer.renderer.SetAllGraphicsDirty();
            return true;
        }

        private void RestoreVoluntaryApparel(Pawn victim)
        {
            if (victim == null || victim.apparel == null || voluntaryRecreationApparel == null)
            {
                ClearVoluntaryApparelTracking();
                return;
            }

            for (int i = 0; i < voluntaryRecreationApparel.Count; i++)
            {
                Apparel apparel = voluntaryRecreationApparel[i];
                if (apparel == null || apparel.Destroyed) continue;
                bool wasLocked = voluntaryRecreationApparelLocked != null && i < voluntaryRecreationApparelLocked.Count && voluntaryRecreationApparelLocked[i];

                if (victim.apparel.WornApparel.Contains(apparel))
                {
                    if (wasLocked) victim.apparel.Lock(apparel);
                    continue;
                }

                Thing taken = Container.Contains(apparel) ? Container.Take(apparel) : apparel;
                Apparel toWear = taken as Apparel;
                if (toWear == null) continue;
                try
                {
                    victim.apparel.Wear(toWear, false, wasLocked);
                    if (!toWear.Destroyed && !victim.apparel.WornApparel.Contains(toWear) && toWear.ParentHolder == null)
                    {
                        if (victim.inventory != null) victim.inventory.innerContainer.TryAdd(toWear);
                        else if (victim.Spawned && victim.Map != null) GenPlace.TryPlaceThing(toWear, victim.Position, victim.Map, ThingPlaceMode.Near);
                    }
                }
                catch
                {
                    if (!toWear.Destroyed && toWear.ParentHolder == null)
                    {
                        if (victim.inventory != null) victim.inventory.innerContainer.TryAdd(toWear);
                        else if (victim.Spawned && victim.Map != null) GenPlace.TryPlaceThing(toWear, victim.Position, victim.Map, ThingPlaceMode.Near);
                    }
                }
            }
            ClearVoluntaryApparelTracking();
            if (victim.Drawer != null && victim.Drawer.renderer != null)
                victim.Drawer.renderer.SetAllGraphicsDirty();
        }

        public bool CanStartVoluntaryRecreation(Pawn user)
        {
            Pawn runner = Runner;
            return runner != null && runner.Spawned && !runner.Dead && !runner.Downed && !runner.InMentalState &&
                   runner.Faction == Faction.OfPlayer && !HasOccupant &&
                   user != null && user.Spawned && !user.Dead && !user.Downed && !user.Drafted &&
                   user.Faction == Faction.OfPlayer && user.Map == runner.Map &&
                   user.RaceProps != null && user.RaceProps.Humanlike &&
                   (user.DevelopmentalStage & DevelopmentalStage.Adult) != 0 &&
                   user.needs != null && user.needs.joy != null;
        }

        public bool TryStartVoluntaryRecreation(Pawn user)
        {
            if (!CanStartVoluntaryRecreation(user)) return false;
            Pawn runner = Runner;
            Map map = user.Map;
            IntVec3 oldPos = user.Position;

            voluntaryRecreationSession = true;
            voluntaryRecreationTicksLeft = VoluntaryRecreationDurationTicks;
            ApplyCaptureState(user, true, false);

            try
            {
                user.DeSpawn(DestroyMode.Vanish);
                if (!Container.TryAdd(user))
                {
                    if (!user.Spawned && map != null) GenSpawn.Spawn(user, oldPos, map);
                    ClearCaptureState(user);
                    voluntaryRecreationSession = false;
                    voluntaryRecreationTicksLeft = 0;
                    return false;
                }
                if (!TryUnequipVoluntaryApparel(user))
                {
                    Thing dropped;
                    Container.TryDrop(user, oldPos, map, ThingPlaceMode.Near, out dropped);
                    ClearCaptureState(user);
                    voluntaryRecreationSession = false;
                    voluntaryRecreationTicksLeft = 0;
                    return false;
                }
            }
            catch (Exception ex)
            {
                try
                {
                    RestoreVoluntaryApparel(user);
                    if (Container.Contains(user) && map != null)
                    {
                        Thing dropped;
                        Container.TryDrop(user, oldPos, map, ThingPlaceMode.Near, out dropped);
                    }
                    else if (!user.Spawned && user.ParentHolder == null && map != null)
                    {
                        GenSpawn.Spawn(user, oldPos, map);
                    }
                }
                catch { }
                ClearCaptureState(user);
                voluntaryRecreationSession = false;
                voluntaryRecreationTicksLeft = 0;
                ClearVoluntaryApparelTracking();
                Log.WarningOnce("[RDF Anomaly] Bloom Runner voluntary recreation attachment failed: " + ex.Message, 90416271);
                return false;
            }

            if (user.Drawer != null && user.Drawer.renderer != null)
                user.Drawer.renderer.SetAllGraphicsDirty();
            return true;
        }

        private void TickVoluntaryRecreation(Pawn victim)
        {
            if (!voluntaryRecreationSession || victim == null || victim.Dead) return;
            voluntaryRecreationTicksLeft--;

            if (victim.IsHashIntervalTick(60))
            {
                if (victim.needs != null && victim.needs.joy != null)
                    victim.needs.joy.GainJoy(0.012f, JoyKindDefOf.Social);

                if (victim.needs != null && victim.needs.AllNeeds != null)
                {
                    for (int i = 0; i < victim.needs.AllNeeds.Count; i++)
                    {
                        Need need = victim.needs.AllNeeds[i];
                        if (need != null && need.def != null && need.def.defName == "Sex")
                        {
                            need.CurLevel += 0.008f;
                            break;
                        }
                    }
                }
            }
        }

        public bool TryCapture(Pawn victim)
        {
            Pawn runner = Runner;
            if (runner == null || runner.Dead || runner.Downed || runner.Faction == Faction.OfPlayer ||
                !runner.Spawned || victim == null || victim.Dead || victim.Downed || !victim.Spawned ||
                victim.Map != runner.Map || HasOccupant)
                return false;

            if (victim.RaceProps == null || !victim.RaceProps.Humanlike ||
                (victim.DevelopmentalStage & DevelopmentalStage.Adult) == 0 ||
                victim.Faction != Faction.OfPlayer)
                return false;

            voluntaryRecreationSession = false;
            voluntaryRecreationTicksLeft = 0;
            ClearVoluntaryApparelTracking();

            Map map = victim.Map;
            IntVec3 oldPos = victim.Position;

            // c7: fully strip the victim before attaching them to the mobile holder.
            // Use RimWorld's native trackers, but explicitly allow locked apparel to drop; Pawn.Strip()
            // leaves locked apparel on a living pawn, which is not the desired capture behavior here.
            try
            {
                if (victim.equipment != null) victim.equipment.DropAllEquipment(oldPos, false);
                if (victim.apparel != null) victim.apparel.DropAll(oldPos, false, true);
                if (victim.inventory != null) victim.inventory.DropAllNearPawn(oldPos);
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[RDF Anomaly] Bloom Runner could not fully strip captured pawn: " + ex.Message, 90416265);
            }

            ApplyCaptureState(victim, false, true);

            try
            {
                victim.DeSpawn(DestroyMode.Vanish);
                if (!Container.TryAdd(victim))
                {
                    if (!victim.Spawned && map != null)
                        GenSpawn.Spawn(victim, oldPos, map);
                    ClearCaptureState(victim);
                    return false;
                }
            }
            catch (Exception ex)
            {
                if (!victim.Spawned && victim.ParentHolder == null && map != null)
                {
                    try { GenSpawn.Spawn(victim, oldPos, map); } catch { }
                }
                ClearCaptureState(victim);
                Log.WarningOnce("[RDF Anomaly] Bloom Runner could not attach captured pawn to mobile anchor: " + ex.Message, 90416262);
                return false;
            }

            if (victim.Drawer != null && victim.Drawer.renderer != null)
                victim.Drawer.renderer.SetAllGraphicsDirty();

            return true;
        }

        public void ReleaseOccupant(Map preferredMap)
        {
            bool wasVoluntary = voluntaryRecreationSession;
            Pawn victim = Occupant;
            if (victim == null)
            {
                addedOnaholeBond = false;
                addedOnaholeAnalMachine = false;
                voluntaryRecreationSession = false;
                voluntaryRecreationTicksLeft = 0;
                ClearVoluntaryApparelTracking();
                ResetMobileAnalProgress();
                return;
            }

            Pawn runner = Runner;
            Map map = preferredMap;
            if (map == null && runner != null) map = runner.MapHeld;
            IntVec3 pos = runner != null ? runner.PositionHeld : IntVec3.Invalid;

            Thing dropped = null;
            bool droppedOk = false;
            if (map != null && pos.IsValid)
            {
                try
                {
                    droppedOk = Container.TryDrop(victim, pos, map, ThingPlaceMode.Near, out dropped);
                }
                catch { droppedOk = false; }
            }

            if (!droppedOk)
            {
                // Last-resort preservation path: remove the pawn from this holder and
                // pass it to world storage rather than deleting a colonist.
                if (Container.Contains(victim))
                    Container.Remove(victim);
                if (victim.ParentHolder == null && !victim.Spawned)
                {
                    try { Find.WorldPawns.PassToWorld(victim, RimWorld.Planet.PawnDiscardDecideMode.KeepForever); } catch { }
                }
            }

            ClearCaptureState(victim);
            if (wasVoluntary)
            {
                if (victim.jobs != null) victim.jobs.StopAll();
                RestoreVoluntaryApparel(victim);
            }
            else
            {
                ClearVoluntaryApparelTracking();
            }
            voluntaryRecreationSession = false;
            voluntaryRecreationTicksLeft = 0;
        }

        public override void Notify_Downed()
        {
            base.Notify_Downed();
            Pawn runner = Runner;
            ReleaseOccupant(runner == null ? null : runner.MapHeld);
        }

        public override void Notify_Killed(Map prevMap, DamageInfo? dinfo = null)
        {
            base.Notify_Killed(prevMap, dinfo);
            ReleaseOccupant(prevMap);
        }

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            base.PostDeSpawn(map, mode);
            if (HasOccupant) ReleaseOccupant(map);
        }

        public override void PostDestroy(DestroyMode mode, Map previousMap)
        {
            if (HasOccupant) ReleaseOccupant(previousMap);
            base.PostDestroy(mode, previousMap);
        }

        public override void CompTick()
        {
            base.CompTick();
            Pawn runner = Runner;
            if (!HasOccupant || runner == null) return;

            Pawn victim = Occupant;
            if (victim == null || victim.Dead)
            {
                ReleaseOccupant(runner.MapHeld);
                return;
            }
            TickMobileAnalMachine(victim);

            if (voluntaryRecreationSession)
            {
                TickVoluntaryRecreation(victim);
                if (runner.Dead || runner.Downed || runner.Faction != Faction.OfPlayer || voluntaryRecreationTicksLeft <= 0)
                    ReleaseOccupant(runner.MapHeld);
                return;
            }

            // Taming/faction conversion or incapacitation always ends the wild capture.
            if (runner.Dead || runner.Downed || runner.Faction == Faction.OfPlayer)
                ReleaseOccupant(runner.MapHeld);
        }

        private static Vector3 OccupantOffset(Rot4 rot)
        {
            // Keep the pawn physically centered beneath the large torso, but move the
            // visible silhouette toward the lower edge of the Bloom Runner so it is
            // readable between/under the legs instead of being completely occluded.
            // Y is supplied by IThingHolderWithDrawnPawn; the pawn stays above the native body,
            // while the foreground overlay restores only the near legs in front of it.
            if (rot == Rot4.North) return new Vector3(0f, 0f, -0.40f);
            // c8: move the approved c6/c7 side pose another 0.10 tile toward the front legs.
            if (rot == Rot4.East) return new Vector3(0.18f, 0f, -0.55f);
            if (rot == Rot4.West) return new Vector3(-0.18f, 0f, -0.55f);
            return new Vector3(0f, 0f, -0.55f);
        }

        public override void PostDraw()
        {
            base.PostDraw();
            Pawn runner = Runner;
            Pawn victim = Occupant;
            if (runner == null || victim == null || !runner.Spawned || victim.Dead ||
                victim.Drawer == null || victim.Drawer.renderer == null)
                return;

            // The side silhouette is the only angle where the captive should be visible.
            // North/South deliberately show only the normal Bloom Runner body.
            if (!runner.Rotation.IsHorizontal) return;

            try
            {
                Vector3 drawLoc = runner.DrawPos + OccupantOffset(runner.Rotation);
                drawLoc.y = HeldPawnDrawPos_Y;

                // Keep the approved longitudinal body angle and use the matching side-facing
                // pawn sprite. Once that side profile is rotated by HeldPawnBodyAngle, the
                // pawn's face/chest side points toward map-south / the ground beneath the runner,
                // matching the approved green-outline pose without rotating or moving the body.
                victim.Drawer.renderer.RenderPawnAt(drawLoc, runner.Rotation, true);

                // c8 mobile anal-machine cutaway:
                //   body -> captive -> custom floating Onahole anal overlay -> near-leg foreground.
                DrawAnalMachineFloatingOverlay(runner, victim, drawLoc);

                // Final side-view layer order:
                //   1) normal Bloom Runner body (native animal renderer)
                //   2) captured pawn
                //   3) custom AnalSexMachine floating cutaway
                //   4) foreground near-leg overlay only
                Graphic foreground = CaptiveForegroundGraphic;
                if (foreground != null)
                {
                    Vector3 foregroundLoc = runner.DrawPos;
                    foregroundLoc.y = HeldPawnDrawPos_Y + 0.080f;
                    foreground.Draw(foregroundLoc, runner.Rotation, runner);
                }
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[RDF Anomaly] Bloom Runner captive render failed: " + ex.Message, 90416263);
            }
        }

        public override string CompInspectStringExtra()
        {
            Pawn victim = Occupant;
            if (victim == null) return null;
            if (voluntaryRecreationSession)
                return "Recreation session: " + victim.LabelShortCap + " is secured beneath the Bloom Runner (" +
                       voluntaryRecreationTicksLeft.ToStringTicksToPeriod() + " remaining).";
            return "Mobile capture: " + victim.LabelShortCap + " is bound beneath the Bloom Runner" +
                   (HasAnalMachineState(victim) ? " (Onahole anal machine active)." : ".");
        }
    }


    // No Harmony child-holder bootstrap is needed here. RimWorld's Map holder
    // traversal already discovers IThingHolder comps on spawned ThingWithComps;
    // adding this comp a second time caused the captured pawn to be enumerated twice.

    public class JobDriver_BloomRunnerCaptureGrapple : JobDriver
    {
        private Pawn Victim { get { return job == null ? null : job.targetA.Pawn; } }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            Pawn victim = Victim;
            return victim != null && pawn.Reserve(victim, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOn(delegate
            {
                Pawn victim = Victim;
                CompBloomRunnerMobileCapture capture = pawn.TryGetComp<CompBloomRunnerMobileCapture>();
                return victim == null || victim.Dead || victim.Downed ||
                    victim.Faction != Faction.OfPlayer || pawn.Dead || pawn.Downed ||
                    pawn.Faction == Faction.OfPlayer || capture == null || capture.HasOccupant;
            });

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil grapple = Toils_General.Wait(120);
            grapple.defaultCompleteMode = ToilCompleteMode.Delay;
            yield return grapple;

            Toil bind = ToilMaker.MakeToil("BloomRunnerMobileCapture");
            bind.initAction = delegate
            {
                Pawn victim = Victim;
                CompBloomRunnerMobileCapture capture = pawn.TryGetComp<CompBloomRunnerMobileCapture>();
                if (victim == null || capture == null || !capture.TryCapture(victim))
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                Messages.Message(victim.LabelShortCap + " was captured beneath a Bloom Runner.", pawn, MessageTypeDefOf.NegativeEvent);
            };
            bind.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return bind;
        }
    }


    internal static class BloomRunnerTameDefCache
    {
        private static JobDef tameDownedBloomRunner;
        public static JobDef TameDownedBloomRunner
        {
            get
            {
                if (tameDownedBloomRunner == null)
                    tameDownedBloomRunner = DefDatabase<JobDef>.GetNamedSilentFail("RDF_TameDownedBloomRunner");
                return tameDownedBloomRunner;
            }
        }
    }

    public class JobDriver_TameDownedBloomRunner : JobDriver
    {
        private Pawn Runner { get { return job == null ? null : job.targetA.Pawn; } }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            Pawn runner = Runner;
            return runner != null && pawn.Reserve(runner, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            Func<bool> invalidTarget = delegate
            {
                Pawn runner = Runner;
                return runner == null || runner.Dead || !runner.Downed ||
                    runner.Faction == Faction.OfPlayer || !MetallicCreatureBehaviorUtility.IsBloomRunner(runner);
            };
            this.FailOn(invalidTarget);

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil tame = Toils_General.Wait(600);
            tame.activeSkill = delegate { return SkillDefOf.Animals; };
            yield return tame;

            Toil finish = ToilMaker.MakeToil("TameDownedBloomRunner");
            finish.initAction = delegate
            {
                Pawn runner = Runner;
                if (runner == null || runner.Dead || !runner.Downed || runner.Faction == Faction.OfPlayer) return;

                // Use RimWorld's actual recruitment/faction-conversion path. The Bloom Runner
                // deliberately remains an Anomaly Entity; only ownership changes to the player.
                RecruitUtility.Recruit(runner, Faction.OfPlayer, pawn);
                if (pawn.records != null) pawn.records.Increment(RecordDefOf.AnimalsTamed);
                MetallicCreatureBehaviorUtility.EnsureRjwAnatomy(runner);
                Messages.Message(pawn.LabelShortCap + " tamed the downed Bloom Runner.", runner, MessageTypeDefOf.PositiveEvent);
            };
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return finish;
        }
    }

    [StaticConstructorOnStartup]
    internal static class BloomRunnerDownedTameFloatMenuBootstrap
    {
        static BloomRunnerDownedTameFloatMenuBootstrap()
        {
            try
            {
                MethodInfo target = typeof(Pawn).GetMethod("GetFloatMenuOptions", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null, new Type[] { typeof(Pawn) }, null);
                MethodInfo postfix = typeof(BloomRunnerDownedTameFloatMenuBootstrap).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic);
                if (target != null && postfix != null)
                {
                    Harmony harmony = new Harmony("rdf.rubberdollfactory.anomaly.bloomrunner.tame.v04b0l2b");
                    harmony.Patch(target, null, new HarmonyMethod(postfix));
                }
                else Log.Warning("[RDF Anomaly] Could not resolve Bloom Runner downed-tame FloatMenu hook.");
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Bloom Runner downed-tame FloatMenu hook failed: " + ex.Message);
            }
        }

        private static void Postfix(Pawn __instance, object[] __args, ref IEnumerable<FloatMenuOption> __result)
        {
            if (!MetallicCreatureBehaviorUtility.IsBloomRunner(__instance) || __instance.Dead || !__instance.Downed ||
                __instance.Faction == Faction.OfPlayer) return;
            Pawn actor = __args != null && __args.Length > 0 ? __args[0] as Pawn : null;
            if (actor == null || actor.Dead || actor.Downed || actor.Faction != Faction.OfPlayer ||
                actor.RaceProps == null || !actor.RaceProps.Humanlike) return;
            __result = Append(actor, __instance, __result);
        }

        private static IEnumerable<FloatMenuOption> Append(Pawn actor, Pawn runner, IEnumerable<FloatMenuOption> original)
        {
            if (original != null)
                foreach (FloatMenuOption option in original) yield return option;

            JobDef tameJob = BloomRunnerTameDefCache.TameDownedBloomRunner;
            if (tameJob == null)
            {
                yield return new FloatMenuOption("Tame downed Bloom Runner (job unavailable)", null);
                yield break;
            }

            if (!actor.CanReserveAndReach(runner, PathEndMode.Touch, Danger.Deadly, 1, 0))
            {
                yield return new FloatMenuOption("Tame downed Bloom Runner (no path)", null);
                yield break;
            }

            FloatMenuOption tame = new FloatMenuOption("Tame downed Bloom Runner", delegate
            {
                actor.jobs.TryTakeOrderedJob(JobMaker.MakeJob(tameJob, runner), JobTag.Misc);
            });
            yield return FloatMenuUtility.DecoratePrioritizedTask(tame, actor, runner);
        }
    }

    internal static class BloomRunnerRecreationDefCache
    {
        private static JobDef recreationJob;
        public static JobDef RecreationJob
        {
            get
            {
                if (recreationJob == null)
                    recreationJob = DefDatabase<JobDef>.GetNamedSilentFail("RDF_BloomRunnerRecreation");
                return recreationJob;
            }
        }
    }

    public class JoyGiver_BloomRunnerRecreation : JoyGiver
    {
        public override Job TryGiveJob(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null || pawn.Dead || pawn.Downed || pawn.Drafted ||
                pawn.Faction != Faction.OfPlayer || pawn.RaceProps == null || !pawn.RaceProps.Humanlike ||
                (pawn.DevelopmentalStage & DevelopmentalStage.Adult) == 0)
                return null;

            Pawn best = null;
            float bestDist = float.MaxValue;
            IReadOnlyList<Pawn> pawns = pawn.Map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn runner = pawns[i];
                if (!MetallicCreatureBehaviorUtility.IsBloomRunner(runner)) continue;
                CompBloomRunnerMobileCapture capture = runner.TryGetComp<CompBloomRunnerMobileCapture>();
                if (capture == null || !capture.CanStartVoluntaryRecreation(pawn)) continue;
                if (!pawn.CanReserveAndReach(runner, PathEndMode.Touch, Danger.Some, 1, 0)) continue;

                float dist = pawn.Position.DistanceToSquared(runner.Position);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = runner;
                }
            }

            JobDef jobDef = def == null ? BloomRunnerRecreationDefCache.RecreationJob : def.jobDef;
            return best == null || jobDef == null ? null : JobMaker.MakeJob(jobDef, best);
        }
    }

    public class JobDriver_BloomRunnerRecreation : JobDriver
    {
        private Pawn Runner { get { return job == null ? null : job.targetA.Pawn; } }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            Pawn runner = Runner;
            return runner != null && pawn.Reserve(runner, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOn(delegate
            {
                Pawn runner = Runner;
                CompBloomRunnerMobileCapture capture = runner == null ? null : runner.TryGetComp<CompBloomRunnerMobileCapture>();
                return capture == null || !capture.CanStartVoluntaryRecreation(pawn);
            });

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil strap = Toils_General.Wait(120);
            strap.defaultCompleteMode = ToilCompleteMode.Delay;
            strap.FailOnCannotTouch(TargetIndex.A, PathEndMode.Touch);
            yield return strap;

            Toil enter = ToilMaker.MakeToil("BloomRunnerVoluntaryRecreation");
            enter.initAction = delegate
            {
                Pawn runner = Runner;
                CompBloomRunnerMobileCapture capture = runner == null ? null : runner.TryGetComp<CompBloomRunnerMobileCapture>();
                if (capture == null || !capture.TryStartVoluntaryRecreation(pawn))
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
            };
            enter.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return enter;
        }
    }

    [StaticConstructorOnStartup]
    internal static class BloomRunnerRecreationFloatMenuBootstrap
    {
        static BloomRunnerRecreationFloatMenuBootstrap()
        {
            try
            {
                MethodInfo target = typeof(Pawn).GetMethod("GetFloatMenuOptions", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null, new Type[] { typeof(Pawn) }, null);
                MethodInfo postfix = typeof(BloomRunnerRecreationFloatMenuBootstrap).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic);
                if (target != null && postfix != null)
                {
                    Harmony harmony = new Harmony("rdf.rubberdollfactory.anomaly.bloomrunner.recreation.v04b0l2c11");
                    harmony.Patch(target, null, new HarmonyMethod(postfix));
                }
                else Log.Warning("[RDF Anomaly] Could not resolve Bloom Runner recreation FloatMenu hook.");
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Bloom Runner recreation FloatMenu hook failed: " + ex.Message);
            }
        }

        private static void Postfix(Pawn __instance, object[] __args, ref IEnumerable<FloatMenuOption> __result)
        {
            if (!MetallicCreatureBehaviorUtility.IsBloomRunner(__instance) || __instance.Dead || __instance.Downed ||
                __instance.Faction != Faction.OfPlayer) return;
            Pawn actor = __args != null && __args.Length > 0 ? __args[0] as Pawn : null;
            if (actor == null || actor.Dead || actor.Downed || actor.Faction != Faction.OfPlayer ||
                actor.RaceProps == null || !actor.RaceProps.Humanlike ||
                (actor.DevelopmentalStage & DevelopmentalStage.Adult) == 0) return;
            __result = Append(actor, __instance, __result);
        }

        private static IEnumerable<FloatMenuOption> Append(Pawn actor, Pawn runner, IEnumerable<FloatMenuOption> original)
        {
            if (original != null)
                foreach (FloatMenuOption option in original) yield return option;

            CompBloomRunnerMobileCapture capture = runner.TryGetComp<CompBloomRunnerMobileCapture>();
            JobDef recreation = BloomRunnerRecreationDefCache.RecreationJob;
            if (capture == null || recreation == null)
            {
                yield return new FloatMenuOption("Use Bloom Runner for recreation (unavailable)", null);
                yield break;
            }
            if (capture.HasOccupant)
            {
                yield return new FloatMenuOption("Use Bloom Runner for recreation (occupied)", null);
                yield break;
            }
            if (!capture.CanStartVoluntaryRecreation(actor))
            {
                yield return new FloatMenuOption("Use Bloom Runner for recreation (cannot use now)", null);
                yield break;
            }
            if (!actor.CanReserveAndReach(runner, PathEndMode.Touch, Danger.Deadly, 1, 0))
            {
                yield return new FloatMenuOption("Use Bloom Runner for recreation (no path)", null);
                yield break;
            }

            FloatMenuOption use = new FloatMenuOption("Use Bloom Runner for recreation", delegate
            {
                actor.jobs.TryTakeOrderedJob(JobMaker.MakeJob(recreation, runner), JobTag.Misc);
            });
            yield return FloatMenuUtility.DecoratePrioritizedTask(use, actor, runner);
        }
    }

    [StaticConstructorOnStartup]
    internal static class MetallicCreatureBehaviorBootstrap
    {
        static MetallicCreatureBehaviorBootstrap()
        {
            try
            {
                Harmony harmony = new Harmony("rdf.rubberdollfactory.anomaly.creaturebehavior.v04b0i6");
                MethodInfo spawn = AccessTools.Method(typeof(Pawn), "SpawnSetup", new Type[] { typeof(Map), typeof(bool) });
                MethodInfo spawnPost = AccessTools.Method(typeof(MetallicCreatureBehaviorBootstrap), "SpawnSetupPostfix");
                if (spawn != null && spawnPost != null) harmony.Patch(spawn, null, new HarmonyMethod(spawnPost));

                PatchActiveCombatTick(harmony);
                PatchJobCleanup(harmony);
                PatchRimVoreCapacity(harmony);
                PatchRjwProcessSex(harmony);
                PatchRjwBloomRunnerAnimalClassification(harmony);
                PatchPawnRareTick(harmony);
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Optional creature behavior bridge could not initialize: " + ex.Message);
            }
        }

        private static void PatchActiveCombatTick(Harmony harmony)
        {
            MethodInfo tick = typeof(Pawn_JobTracker).GetMethod(
                "JobTrackerTick",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, Type.EmptyTypes, null);
            MethodInfo prefix = AccessTools.Method(typeof(MetallicCreatureBehaviorBootstrap), "JobTrackerTickPrefix");
            if (tick != null && prefix != null)
            {
                harmony.Patch(tick, new HarmonyMethod(prefix), null);
                Log.Message("[RDF Anomaly] Creature special actions hooked below ThinkTree at Pawn_JobTracker.JobTrackerTick (TPS pass 3 early def/hash/cooldown gate).");
            }
            else
                Log.Warning("[RDF Anomaly] Could not locate Pawn_JobTracker.JobTrackerTick; creature special actions remain unavailable.");
        }

        private static void PatchJobCleanup(Harmony harmony)
        {
            MethodInfo prefix = AccessTools.Method(typeof(MetallicCreatureBehaviorBootstrap), "CleanupCurrentJobPrefix");
            if (prefix == null) return;

            int patched = 0;
            MethodInfo[] methods = typeof(Pawn_JobTracker).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo m = methods[i];
                if (m == null || m.Name != "CleanupCurrentJob") continue;
                harmony.Patch(m, new HarmonyMethod(prefix), null);
                patched++;
            }
            if (patched == 0)
                Log.Warning("[RDF Anomaly] Could not locate Pawn_JobTracker.CleanupCurrentJob; Grapple uses only its emergency timeout cleanup.");
        }

        private static void JobTrackerTickPrefix(Pawn ___pawn)
        {
            // This Harmony prefix runs for every pawn job tracker. Reject non-RDF pawns here,
            // before the utility call/try block, and probe RDF special attacks at an 8-tick
            // cadence. Cooldown timing is unchanged except for a maximum 7-tick scheduling
            // delay after expiry.
            if (___pawn == null || ___pawn.def == null) return;
            string defName = ___pawn.def.defName;
            if (defName != "RDF_BloomRunner" && defName != "RDF_MetallicSlime" &&
                defName != "RDF_MetallicSpiderSlime" && defName != "RDF_MetallicSlimeArachne") return;
            if (!___pawn.IsHashIntervalTick(8)) return;

            try { MetallicCreatureBehaviorUtility.TryOverrideActiveCombat(___pawn); }
            catch (Exception ex)
            {
                Log.WarningOnce("[RDF Anomaly] Active combat special-action hook failed: " + ex.Message, 90416243);
            }
        }

        private static void CleanupCurrentJobPrefix(Pawn ___pawn)
        {
            try
            {
                if (___pawn == null || ___pawn.CurJob == null || ___pawn.CurJob.def == null) return;
                string n = ___pawn.CurJob.def.defName;
                if (n == "GettinRaped")
                {
                    if (MetallicCreatureBehaviorUtility.HasGrapple(___pawn))
                        MetallicCreatureBehaviorUtility.ReleaseGrapple(___pawn);
                    return;
                }
                if (n == "RapeEnemyByInsect")
                {
                    Pawn victim = ___pawn.CurJob.targetA.Pawn;
                    if (victim != null && MetallicCreatureBehaviorUtility.HasGrapple(victim))
                        MetallicCreatureBehaviorUtility.ReleaseGrapple(victim);
                }
            }
            catch { }
        }

        private static void PatchRimVoreCapacity(Harmony harmony)
        {
            try
            {
                Type validator = MimicOptionalTypeCache.Get("RimVore2.VoreValidator");
                MethodInfo postfix = AccessTools.Method(typeof(MetallicCreatureBehaviorBootstrap), "RimVoreCapacityPostfix");
                if (validator == null || postfix == null) return;
                MethodInfo[] methods = validator.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo m = methods[i];
                    if (m.Name != "HasFreeCapacityFor") continue;
                    ParameterInfo[] p = m.GetParameters();
                    if (p.Length == 2 && p[0].ParameterType == typeof(Pawn) && p[1].ParameterType == typeof(Pawn))
                    {
                        harmony.Patch(m, null, new HarmonyMethod(postfix));
                        Log.Message("[RDF Anomaly] Metallic Slime prey capacity bypass hooked into RimVore.");
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Optional RimVore capacity hook failed: " + ex.Message);
            }
        }

        private static void RimVoreCapacityPostfix(Pawn predator, Pawn prey, ref bool __result)
        {
            // RDF Metallic Slimes deliberately ignore the predator/container's normal RimVore
            // storage cap. Other RimVore prey still use the user's normal capacity settings.
            if (MetallicCreatureBehaviorUtility.IsMetallicSlime(prey))
                __result = true;
        }

        private static void PatchRjwBloomRunnerAnimalClassification(Harmony harmony)
        {
            try
            {
                Type xxxType = MimicOptionalTypeCache.Get("rjw.xxx");
                MethodInfo postfix = AccessTools.Method(typeof(MetallicCreatureBehaviorBootstrap), "RjwIsAnimalPostfix");
                if (xxxType == null || postfix == null) return;
                MethodInfo target = xxxType.GetMethod("is_animal", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                    null, new Type[] { typeof(Pawn) }, null);
                if (target == null) return;
                harmony.Patch(target, null, new HarmonyMethod(postfix));
                Log.Message("[RDF Anomaly] Bloom Runner linked to RJW creature interaction classification.");
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Optional RJW Bloom Runner creature link failed: " + ex.Message);
            }
        }

        private static void RjwIsAnimalPostfix(Pawn pawn, ref bool __result)
        {
            if (!__result && MetallicCreatureBehaviorUtility.IsBloomRunner(pawn)) __result = true;
        }

        private static void PatchPawnRareTick(Harmony harmony)
        {
            try
            {
                MethodInfo tickRare = AccessTools.Method(typeof(Pawn), "TickRare");
                MethodInfo postfix = AccessTools.Method(typeof(MetallicCreatureBehaviorBootstrap), "PawnTickRarePostfix");
                if (tickRare != null && postfix != null)
                    harmony.Patch(tickRare, null, new HarmonyMethod(postfix));
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Metallic Slime overload tracker hook failed: " + ex.Message);
            }
        }

        private static void PawnTickRarePostfix(Pawn __instance)
        {
            try
            {
                // SpawnSetup establishes anatomy immediately; rare tick provides low-cost
                // self-healing if RJW/Character Editor later rebuilds those body-part Hediffs.
                MetallicCreatureBehaviorUtility.EnsureRjwAnatomy(__instance);
                RimVoreSoftBridge.UpdateMetallicSlimeOverload(__instance);
            }
            catch { }
        }

        private static void PatchRjwProcessSex(Harmony harmony)
        {
            try
            {
                Type sexUtility = MimicOptionalTypeCache.Get("rjw.SexUtility");
                Type sexProps = MimicOptionalTypeCache.Get("rjw.SexProps");
                MethodInfo postfix = AccessTools.Method(typeof(MetallicCreatureBehaviorBootstrap), "ProcessSexPostfix");
                if (sexUtility == null || sexProps == null || postfix == null) return;

                MethodInfo[] methods = sexUtility.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo m = methods[i];
                    if (m.Name != "ProcessSex") continue;
                    ParameterInfo[] p = m.GetParameters();
                    if (p.Length >= 1 && p[0].ParameterType == sexProps)
                    {
                        harmony.Patch(m, null, new HarmonyMethod(postfix));
                        Log.Message("[RDF Anomaly] Spider/Arachne egg implantation hooked to RJW ProcessSex completion.");
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Optional RJW ProcessSex egg hook failed: " + ex.Message);
            }
        }

        private static void ProcessSexPostfix(object[] __args)
        {
            try { RjwSoftBridge.TryImplantCompletedInteractionEggs(__args != null && __args.Length > 0 ? __args[0] : null); }
            catch (Exception ex)
            {
                Log.WarningOnce("[RDF Anomaly] Spider/Arachne egg implantation failed: " + ex.Message, 90416252);
            }
        }

        private static void SpawnSetupPostfix(Pawn __instance)
        {
            MetallicCreatureBehaviorUtility.EnsureRjwAnatomy(__instance);
        }
    }

    public class JobDriver_MetallicSlimeGrapple : JobDriver
    {
        private Pawn Victim { get { return job == null ? null : job.targetA.Pawn; } }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            Pawn victim = Victim;
            return victim != null && pawn.Reserve(victim, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOn(() => Victim == null || Victim.Dead);

            // If the Grapple itself is interrupted or fails before RJW takes ownership, remove
            // the restraint immediately.  During the intentional handoff the victim is marked
            // transferred before StartJob interrupts this driver, so the Hediff survives until
            // the RJW action itself finishes or aborts.
            Pawn grappleVictim = Victim;
            this.AddFinishAction(delegate(JobCondition condition)
            {
                if (grappleVictim != null && !MetallicCreatureBehaviorUtility.IsGrappleTransferred(grappleVictim))
                    MetallicCreatureBehaviorUtility.ReleaseGrapple(grappleVictim);
            });

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil grapple = Toils_General.Wait(120);
            grapple.initAction = delegate
            {
                Pawn victim = Victim;
                if (victim != null) MetallicCreatureBehaviorUtility.ApplyGrapple(victim);
            };
            yield return grapple;

            Toil hook = new Toil();
            hook.defaultCompleteMode = ToilCompleteMode.Instant;
            hook.initAction = delegate
            {
                Pawn victim = Victim;
                if (victim == null) return;
                RjwSoftBridge.TryStartInsectRapeFromGrapple(pawn, victim);
            };
            yield return hook;
        }
    }

    internal static class RjwSoftBridge
    {
        private static JobDef OptionalJobDef(string defName, string specializedTypeName)
        {
            JobDef baseDef = DefDatabase<JobDef>.GetNamedSilentFail(defName);
            if (baseDef != null || string.IsNullOrEmpty(specializedTypeName)) return baseDef;
            try
            {
                Type specialized = MimicOptionalTypeCache.Get(specializedTypeName);
                if (specialized == null) return null;
                Type genDefDatabase = typeof(Def).Assembly.GetType("Verse.GenDefDatabase");
                if (genDefDatabase == null) return null;
                MethodInfo getDef = genDefDatabase.GetMethod(
                    "GetDef",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                    null,
                    new Type[] { typeof(Type), typeof(string), typeof(bool) },
                    null);
                return getDef == null ? null : getDef.Invoke(null, new object[] { specialized, defName, false }) as JobDef;
            }
            catch { return null; }
        }

        public static bool TryStartInsectRapeFromGrapple(Pawn creature, Pawn victim)
        {
            if (creature == null || victim == null || creature.Dead || victim.Dead) return false;
            if (creature.jobs == null || victim.jobs == null) return false;

            // Keep RJW optional: these real RJW Defs only exist when RJW is loaded.
            // RapeEnemyByInsect is declared as rjw.JobDef_RapeEnemy, so use a type-aware
            // fallback instead of assuming every custom JobDef subclass is indexed only
            // through DefDatabase<JobDef>.
            JobDef rapeEnemyByInsect = OptionalJobDef("RapeEnemyByInsect", "rjw.JobDef_RapeEnemy");
            if (rapeEnemyByInsect == null)
            {
                MetallicCreatureBehaviorUtility.ReleaseGrapple(victim);
                return false;
            }

            try
            {
                // The RDF grapple has already brought both pawns together.  Stop the victim's
                // combat/movement job before handing off, otherwise JobDriver_Rape immediately
                // fails its Partner.IsFighting guard.  Do not relocate either pawn.
                try { if (victim.pather != null && victim.pather.Moving) victim.pather.StopDead(); } catch { }
                if (victim.CurJob != null)
                    victim.jobs.EndCurrentJob(JobCondition.InterruptForced, false, false);

                // Start RJW's real insect rape job immediately from this final Instant toil.
                // This avoids RimWorld inserting a one-tick Wait_MaintainPosture between the
                // Grapple job and a queued successor.  Existing 1.6 RJW addon drivers use the
                // same self-StartJob pattern from their final toil.
                Job insectJob = JobMaker.MakeJob(rapeEnemyByInsect, victim);
                MetallicCreatureBehaviorUtility.MarkGrappleTransferred(victim);
                creature.jobs.StartJob(insectJob, JobCondition.InterruptForced);
                if (creature.CurJob == null || creature.CurJob.def != rapeEnemyByInsect)
                {
                    MetallicCreatureBehaviorUtility.ReleaseGrapple(victim);
                    return false;
                }

                // IMPORTANT: do not pre-start GettinRaped here. RJW's own JobDriver_Rape
                // creates the receiver job in its native StartPartnerJob toil. Letting RJW own
                // that timing restores its normal SexProps/animation lifecycle.
                Log.Message("[RDF Anomaly] Grapple handed off to native RJW RapeEnemyByInsect lifecycle in place: " +
                    creature.LabelShortCap + " -> " + victim.LabelShortCap);
                return true;
            }
            catch (Exception ex)
            {
                // If the handoff failed after the receiver job started, do not leave the victim
                // trapped forever in GettinRaped.  The RDF grapple Hediff still self-clears.
                try
                {
                    if (victim.CurJob != null && victim.CurJob.def != null && victim.CurJob.def.defName == "GettinRaped")
                        victim.jobs.EndCurrentJob(JobCondition.InterruptForced, false, false);
                }
                catch { }
                try
                {
                    if (creature.CurJob != null && creature.CurJob.def == rapeEnemyByInsect)
                        creature.jobs.EndCurrentJob(JobCondition.InterruptForced, false, false);
                }
                catch { }
                MetallicCreatureBehaviorUtility.ReleaseGrapple(victim);
                Log.WarningOnce("[RDF Anomaly] Optional RJW insect grapple handoff failed: " + ex.Message, 90416251);
                return false;
            }
        }

        private static object ReadMember(object obj, string name)
        {
            if (obj == null) return null;
            Type t = obj.GetType();
            PropertyInfo p = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (p != null) return p.GetValue(obj, null);
            FieldInfo f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return f == null ? null : f.GetValue(obj);
        }

        private static BodyPartRecord FindEggPart(Pawn pawn, string defName)
        {
            if (pawn == null || pawn.RaceProps == null || pawn.RaceProps.body == null) return null;
            List<BodyPartRecord> parts = pawn.RaceProps.body.AllParts;
            for (int i = 0; i < parts.Count; i++)
            {
                BodyPartRecord part = parts[i];
                if (part != null && part.def != null && part.def.defName == defName) return part;
            }
            return null;
        }

        private static void SetEggIncubation(Hediff egg)
        {
            if (egg == null) return;
            try
            {
                int start = Find.TickManager.TicksGame;
                int end = start + Rand.RangeInclusive(15 * GenDate.TicksPerDay, 25 * GenDate.TicksPerDay);
                FieldInfo startField = egg.GetType().GetField("p_start_tick", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                FieldInfo endField = egg.GetType().GetField("p_end_tick", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                FieldInfo lastField = egg.GetType().GetField("lastTick", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (startField != null) startField.SetValue(egg, (float)start);
                if (endField != null) endField.SetValue(egg, (float)end);
                if (lastField != null) lastField.SetValue(egg, (float)start);
            }
            catch { }
        }

        private static void AddEggBatch(Pawn creature, Pawn victim, string eggDefName, string partDefName, int count)
        {
            if (creature == null || victim == null || victim.health == null || count <= 0) return;
            HediffDef eggDef = DefDatabase<HediffDef>.GetNamedSilentFail(eggDefName);
            BodyPartRecord part = FindEggPart(victim, partDefName);
            if (eggDef == null || part == null) return;

            for (int i = 0; i < count; i++)
            {
                Hediff egg = victim.health.AddHediff(eggDef, part);
                if (egg == null) continue;
                try
                {
                    MethodInfo init = egg.GetType().GetMethod("InitImplanter", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (init != null) init.Invoke(egg, new object[] { creature });
                }
                catch { }
                SetEggIncubation(egg);
            }
        }

        public static void TryImplantCompletedInteractionEggs(object sexProps)
        {
            if (sexProps == null) return;
            Pawn a = ReadMember(sexProps, "pawn") as Pawn;
            Pawn b = ReadMember(sexProps, "partner") as Pawn;
            Pawn creature = MetallicCreatureBehaviorUtility.IsAnySpiderOrArachne(a) ? a :
                            (MetallicCreatureBehaviorUtility.IsAnySpiderOrArachne(b) ? b : null);
            if (creature == null) return;
            Pawn victim = creature == a ? b : a;
            if (victim == null || victim.Dead || victim.health == null) return;

            object sexTypeObj = ReadMember(sexProps, "sexType");
            string sexType = sexTypeObj == null ? "" : sexTypeObj.ToString();
            string creatureDefName = creature.def == null ? "" : creature.def.defName;
            string eggDef = (creatureDefName == "RDF_MetallicSlimeArachne" || creatureDefName == "RDF_MetallicSlimeArachne_Wild")
                ? "RDF_MetallicArachneEgg" : "RDF_MetallicSpiderEgg";

            int total = Rand.RangeInclusive(8, 14);
            if (sexType == "Vaginal")
                AddEggBatch(creature, victim, eggDef, "Genitals", total);
            else if (sexType == "Anal")
                AddEggBatch(creature, victim, eggDef, "Anus", total);
            else if (sexType == "Oral" || sexType == "Fellatio" || sexType == "Cunnilingus" || sexType == "Sixtynine")
                AddEggBatch(creature, victim, eggDef, "Stomach", total);
            else if (sexType == "DoublePenetration")
            {
                int first = total / 2;
                AddEggBatch(creature, victim, eggDef, "Genitals", first);
                AddEggBatch(creature, victim, eggDef, "Anus", total - first);
            }
            else
                return;

            Log.Message("[RDF Anomaly] Completed " + sexType + " Spider/Arachne interaction implanted " +
                total + " long-incubation eggs into " + victim.LabelShortCap + ".");
        }
    }

    internal static class RimVoreSoftBridge
    {
        private static object StaticMember(Type type, string name)
        {
            if (type == null) return null;
            FieldInfo f = type.GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (f != null) return f.GetValue(null);
            PropertyInfo p = type.GetProperty(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            return p == null ? null : p.GetValue(null, null);
        }

        private static bool SetMember(object obj, string name, object value)
        {
            if (obj == null) return false;
            Type t = obj.GetType();
            PropertyInfo p = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (p != null && p.CanWrite) { p.SetValue(obj, value, null); return true; }
            FieldInfo f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f != null) { f.SetValue(obj, value); return true; }
            return false;
        }

        private static object OptionalDef(Type defType, string defName)
        {
            if (defType == null || string.IsNullOrEmpty(defName)) return null;
            try
            {
                Type genDefDatabase = typeof(Def).Assembly.GetType("Verse.GenDefDatabase");
                if (genDefDatabase == null) return null;
                MethodInfo getDef = genDefDatabase.GetMethod(
                    "GetDef",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                    null,
                    new Type[] { typeof(Type), typeof(string), typeof(bool) },
                    null);
                return getDef == null ? null : getDef.Invoke(null, new object[] { defType, defName, false });
            }
            catch { return null; }
        }

        private static bool PathIsValidForForcedPrey(object path, Pawn predator, Pawn prey)
        {
            if (path == null || predator == null || prey == null) return false;
            try
            {
                MethodInfo[] methods = path.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo m = methods[i];
                    if (m.Name != "IsValid") continue;
                    ParameterInfo[] p = m.GetParameters();
                    if (p.Length != 6 || p[0].ParameterType != typeof(Pawn) || p[1].ParameterType != typeof(Pawn)) continue;
                    object[] args = new object[] { predator, prey, null, true, true, true };
                    object r = m.Invoke(path, args);
                    return r is bool && (bool)r;
                }
            }
            catch { }
            return false;
        }


        public static void UpdateMetallicSlimeOverload(Pawn predator)
        {
            if (predator == null || predator.Dead || predator.health == null || predator.RaceProps == null || !predator.RaceProps.Humanlike)
                return;

            int count = 0;
            try
            {
                Type utility = MimicOptionalTypeCache.Get("RimVore2.RV2ComponentUtility");
                if (utility != null)
                {
                    MethodInfo pawnData = utility.GetMethod(
                        "PawnData", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                        null, new Type[] { typeof(Pawn), typeof(bool) }, null);
                    object data = pawnData == null ? null : pawnData.Invoke(null, new object[] { predator, false });
                    object tracker = null;
                    if (data != null)
                    {
                        FieldInfo trackerField = data.GetType().GetField("VoreTracker", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (trackerField != null) tracker = trackerField.GetValue(data);
                    }
                    object recordsObj = null;
                    if (tracker != null)
                    {
                        FieldInfo recordsField = tracker.GetType().GetField("VoreTrackerRecords", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (recordsField != null) recordsObj = recordsField.GetValue(tracker);
                    }
                    IEnumerable records = recordsObj as IEnumerable;
                    if (records != null)
                    {
                        foreach (object record in records)
                        {
                            if (record == null) continue;
                            object preyObj = null;
                            PropertyInfo preyProperty = record.GetType().GetProperty("Prey", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                            if (preyProperty != null)
                            {
                                preyObj = preyProperty.GetValue(record, null);
                            }
                            if (preyObj == null)
                            {
                                FieldInfo preyField = record.GetType().GetField("Prey", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                                if (preyField != null) preyObj = preyField.GetValue(record);
                            }
                            Pawn prey = preyObj as Pawn;
                            if (MetallicCreatureBehaviorUtility.IsMetallicSlime(prey)) count++;
                        }
                    }
                }
            }
            catch { count = 0; }

            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_MetallicSlimeOverload");
            if (def == null) return;
            Hediff existing = predator.health.hediffSet.GetFirstHediffOfDef(def);
            if (count <= 0)
            {
                if (existing != null) predator.health.RemoveHediff(existing);
                return;
            }
            if (existing == null)
            {
                existing = predator.health.AddHediff(def);
                if (existing == null) return;
            }
            existing.Severity = count;
        }

        public static Job TryMakeSlimePreyJob(Pawn slime, Pawn predator)
        {
            if (slime == null || predator == null) return null;
            try
            {
                Type makerType = MimicOptionalTypeCache.Get("RimVore2.VoreJobMaker");
                Type defOfType = MimicOptionalTypeCache.Get("RimVore2.VoreJobDefOf");
                Type pathType = MimicOptionalTypeCache.Get("RimVore2.VorePathDef");
                if (makerType == null || defOfType == null || pathType == null) return null;

                // Verified against the user's current RimVore 1.6 source.  Slime is always the
                // job pawn / PREY; the attacked colonist is TargetA / PREDATOR-container.
                // Prefer a real valid Hold path while ignoring designation/personal-rule gates
                // for this forced creature attack.  If every preference validator rejects the
                // pair, OralHold remains the deterministic forced fallback; the AsPrey driver
                // itself still enforces real capacity and reservation safety.
                string[] holdPaths = new string[] { "OralHold", "AnalHold", "VaginalHold", "CockHold" };
                List<object> valid = new List<object>();
                object oralFallback = null;
                for (int i = 0; i < holdPaths.Length; i++)
                {
                    object path = OptionalDef(pathType, holdPaths[i]);
                    if (path == null) continue;
                    if (holdPaths[i] == "OralHold") oralFallback = path;
                    if (PathIsValidForForcedPrey(path, predator, slime)) valid.Add(path);
                }

                object chosen = valid.Count > 0 ? valid[Rand.Range(0, valid.Count)] : oralFallback;
                if (chosen == null) return null;

                object voreJobDefObj = StaticMember(defOfType, "RV2_VoreInitAsPrey");
                JobDef voreJobDef = voreJobDefObj as JobDef;
                if (voreJobDef == null) return null;

                MethodInfo makeJob = null;
                MethodInfo[] methods = makerType.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo m = methods[i];
                    if (m.Name != "MakeJob") continue;
                    ParameterInfo[] pars = m.GetParameters();
                    if (pars.Length == 3 &&
                        pars[0].ParameterType == typeof(JobDef) &&
                        pars[1].ParameterType == typeof(Pawn) &&
                        pars[2].ParameterType == typeof(LocalTargetInfo))
                    {
                        makeJob = m;
                        break;
                    }
                }
                if (makeJob == null) return null;

                object jobObj = makeJob.Invoke(null, new object[] { voreJobDef, slime, new LocalTargetInfo(predator) });
                Job job = jobObj as Job;
                if (job == null) return null;
                job.targetA = predator;
                if (!SetMember(jobObj, "VorePath", chosen)) return null;
                SetMember(jobObj, "IsForced", true);

                Def chosenDef = chosen as Def;
                Log.Message("[RDF Anomaly] Built RimVore PREY-only job " + voreJobDef.defName +
                    " with path " + (chosenDef == null ? chosen.ToString() : chosenDef.defName) +
                    " (slime=Prey, pawn=Predator/container).");
                return job;
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[RDF Anomaly] Optional RimVore slime-prey hook declined/failed: " + ex.Message, 90416261);
                return null;
            }
        }
    }


    // =====================================================================
    // RDF Anomaly v0.4b0j2c - exact Furniture Capture Sinkhole render/capture port
    //
    // Authoritative source: RDF Furniture v1.0 RC1 p13 CaptureSinkhole.cs.
    // Deliberate Anomaly substitutions only:
    // - Heart/Bloom owns spawning + arming instead of player construction.
    // - Existing RDF_MetallicLivingLatexCoating replaces Binding Rubber.
    // - Organic metallic shaft art replaces RDF security art.
    // - Release is a right-click job by a second player pawn.
    //
    // No custom progressive Pawn DrawPos/submerge path remains. Furniture
// surface/front/deep-Onahole positioning is used verbatim.
// No b0j1 reconstructed 5x5 trigger, five pull-depth Hediff, exhaustion
    // auto-release, CumInflation resin shell, or hidden Onahole anchor remains.
    // =====================================================================

    public static class MetallicSinkholeDefCache
    {
        private static ThingDef sinkhole;
        private static JobDef capturedJob;
        private static JobDef onaholeJob;
        private static JobDef freeJob;

        public static ThingDef Sinkhole
        {
            get { if (sinkhole == null) sinkhole = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MetallicSinkhole"); return sinkhole; }
        }
        public static JobDef CapturedJob
        {
            get { if (capturedJob == null) capturedJob = DefDatabase<JobDef>.GetNamedSilentFail("RDF_CapturedInMetallicSinkhole"); return capturedJob; }
        }
        public static JobDef OnaholeJob
        {
            get { if (onaholeJob == null) onaholeJob = DefDatabase<JobDef>.GetNamedSilentFail("RDF_BeOnaholeMetallicSinkhole"); return onaholeJob; }
        }
        public static JobDef FreeJob
        {
            get { if (freeJob == null) freeJob = DefDatabase<JobDef>.GetNamedSilentFail("RDF_FreeFromMetallicSinkhole"); return freeJob; }
        }
    }

    public static class MetallicSinkholeUtility
    {
        public static bool IsEligibleEnemy(Pawn pawn, Faction trapFaction)
        {
            if (pawn == null || pawn.Dead || pawn.Downed || !pawn.Spawned || pawn.Map == null) return false;
            if (pawn.RaceProps == null || !pawn.RaceProps.Humanlike) return false;
            if ((pawn.DevelopmentalStage & DevelopmentalStage.Adult) == 0) return false;
            if (trapFaction == null) return false;
            if (pawn.Faction != null) return pawn.Faction.HostileTo(trapFaction);
            return pawn.InAggroMentalState;
        }

        public static Building_RDFMetallicSinkhole TrapForCurrentOccupant(Pawn pawn)
        {
            if (pawn == null || !pawn.Spawned || pawn.Map == null) return null;
            if (!MetallicCoatingUtility.Has(pawn)) return null;
            List<Thing> things = pawn.Position.GetThingList(pawn.Map);
            for (int i = 0; i < things.Count; i++)
            {
                Building_RDFMetallicSinkhole trap = things[i] as Building_RDFMetallicSinkhole;
                if (trap != null && trap.IsCurrentOccupant(pawn)) return trap;
            }
            return null;
        }

        public static bool CanFree(Pawn actor, Pawn target, out Building_RDFMetallicSinkhole trap, out string reason)
        {
            trap = TrapForCurrentOccupant(target);
            reason = null;
            if (actor == null || target == null || trap == null) { reason = "not trapped"; return false; }
            if (actor == target) { reason = "another pawn must free them"; return false; }
            if (actor.Dead || actor.Downed || actor.InMentalState) { reason = "unable to work"; return false; }
            if (actor.Faction != Faction.OfPlayer) { reason = "not a player pawn"; return false; }
            if (!actor.Spawned || actor.Map != trap.Map) { reason = "not reachable"; return false; }
            if (!actor.CanReach(trap, PathEndMode.Touch, Danger.Deadly)) { reason = "no path"; return false; }
            return true;
        }

        public static bool TryStartFree(Pawn actor, Pawn target)
        {
            Building_RDFMetallicSinkhole trap;
            string reason;
            if (!CanFree(actor, target, out trap, out reason) || MetallicSinkholeDefCache.FreeJob == null) return false;
            Job job = JobMaker.MakeJob(MetallicSinkholeDefCache.FreeJob, trap, target);
            actor.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            return true;
        }
    }

    [StaticConstructorOnStartup]
    internal static class MetallicSinkholeTrapKnowledgeBootstrap
    {
        static MetallicSinkholeTrapKnowledgeBootstrap()
        {
            try
            {
                MethodInfo target = AccessTools.Method(typeof(Building_Trap), "KnowsOfTrap", new Type[] { typeof(Pawn) });
                MethodInfo postfix = typeof(MetallicSinkholeTrapKnowledgeBootstrap).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic);
                if (target != null && postfix != null)
                    new Harmony("rdf.rubberdollfactory.anomaly.metallicsinkhole.hiddenpath.v04b0j2a").Patch(target, null, new HarmonyMethod(postfix));
                else
                    Log.Warning("[RDF Anomaly] Metallic Sinkhole could not resolve Building_Trap.KnowsOfTrap; hidden pathing override is inactive.");
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Anomaly] Metallic Sinkhole hidden pathing hook failed: " + ex.Message);
            }
        }

        private static void Postfix(Building_Trap __instance, Pawn p, ref bool __result)
        {
            if (!(__instance is Building_RDFMetallicSinkhole) || p == null) return;
            // Player colonists must treat this Anomaly growth as an unknown trap so
            // normal pathing does not route around a tile they cannot perceive.
            if (p.Faction == Faction.OfPlayer) __result = false;
        }
    }

    public class Building_RDFMetallicSinkhole : Building_Trap, IThingHolder
    {
        private const int CoatingIntervalTicks = 300;
        private const float MaxCoatingSeverity = 15f;

        private static readonly Vector2 OpenDrawSize = new Vector2(1.55f, 2.35f);
        private static readonly Vector2 FrontDrawSize = new Vector2(1.55f, 2.35f);

        private Pawn occupant;
        private int nextCoatingTick;
        private ThingOwner<Thing> storedGear;
        private bool armed;
        private int armUntilTick;

        private Graphic openGraphic;
        private Material xrayOverlayMaterial;
        private Material frontLipOverlayMaterial;
        private int lastFrontOverlayFrame = -1;

        public static bool OnaholeIntegrationLoaded = false;

        public Pawn Occupant { get { return occupant; } }
        public bool HasVictim { get { return occupant != null && !occupant.Dead; } }
        public int CaptureStage { get { return MetallicCoatingUtility.CoverageStage(occupant); } }

        public bool IsArmed
        {
            get
            {
                if (!armed || HasVictim) return false;
                if (armUntilTick > 0 && Find.TickManager != null && Find.TickManager.TicksGame > armUntilTick) return false;
                return true;
            }
        }

        public override bool ShouldShowTrapDamageStat { get { return false; } }

        private ThingOwner<Thing> StoredGear
        {
            get
            {
                if (storedGear == null) storedGear = new ThingOwner<Thing>(this, LookMode.Deep, removeContentsIfDestroyed: false);
                return storedGear;
            }
        }

        private Graphic OpenGraphic
        {
            get
            {
                if (openGraphic == null)
                    openGraphic = GraphicDatabase.Get<Graphic_Single>("RDF/Anomaly/MetallicHeart/Sinkhole/MetallicSinkhole_Open", ShaderTypeDefOf.Transparent.Shader, OpenDrawSize, Color.white);
                return openGraphic;
            }
        }

        public bool UsesOnaholeOccupantFlow
        {
            get { return OnaholeIntegrationLoaded && MetallicSinkholeDefCache.OnaholeJob != null; }
        }

        public bool IsLiveOnaholeUser(Pawn pawn)
        {
            return pawn != null && pawn == occupant && Spawned && pawn.Spawned && pawn.Map == Map;
        }

        public void ArmFor(int ticks)
        {
            if (HasVictim) return;
            if (ticks < 2500) ticks = 2500;
            armed = true;
            armUntilTick = Find.TickManager == null ? ticks : Find.TickManager.TicksGame + ticks;
        }

        public void DisarmForCapturedHeartDecay()
        {
            armed = false;
            armUntilTick = 0;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref occupant, "rdfMetallicSinkholeOccupant");
            Scribe_Values.Look(ref nextCoatingTick, "rdfMetallicSinkholeNextCoatingTick", 0);
            Scribe_Deep.Look(ref storedGear, "rdfMetallicSinkholeStoredGear", this);
            Scribe_Values.Look(ref armed, "rdfMetallicSinkholeArmed", false);
            Scribe_Values.Look(ref armUntilTick, "rdfMetallicSinkholeArmUntil", 0);
            if (storedGear == null) storedGear = new ThingOwner<Thing>(this, LookMode.Deep, removeContentsIfDestroyed: false);
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            if (nextCoatingTick <= 0 && Find.TickManager != null)
                nextCoatingTick = Find.TickManager.TicksGame + CoatingIntervalTicks;
        }

        protected override float SpringChance(Pawn pawn)
        {
            if (!IsArmed || HasVictim || !MetallicSinkholeUtility.IsEligibleEnemy(pawn, Faction)) return 0f;
            return base.SpringChance(pawn);
        }

        protected override void SpringSub(Pawn pawn)
        {
            if (!IsArmed || HasVictim || !MetallicSinkholeUtility.IsEligibleEnemy(pawn, Faction)) return;

            occupant = pawn;
            armed = false;
            armUntilTick = 0;
            nextCoatingTick = Find.TickManager.TicksGame + CoatingIntervalTicks;

            StripPawnGearIntoTrap(pawn);
            EnsureMetallicCoating(pawn, 1f);
            StartCapturedJob(pawn);

            if (pawn.Faction == Faction.OfPlayer)
                Messages.Message(pawn.LabelShort + " has fallen into a hidden metallic sinkhole.", this, MessageTypeDefOf.ThreatSmall, false);
        }

        protected override void Tick()
        {
            base.Tick();
            int now = Find.TickManager.TicksGame;

            if (!HasVictim)
            {
                if (occupant != null && (occupant.Dead || !occupant.Spawned)) occupant = null;
                if (armed && armUntilTick > 0 && now > armUntilTick)
                {
                    armed = false;
                    armUntilTick = 0;
                }
                return;
            }

            if (!occupant.Spawned || occupant.Map != Map) return;
            if (occupant.Position != Position) occupant.Position = Position;
            occupant.Rotation = Rot4.South;

            // DesiredOccupantJobDef queries coating coverage. The captive job normally stays
            // stable, so validate it once per second instead of scanning Hediffs every tick.
            if (occupant.IsHashIntervalTick(60))
            {
                JobDef desired = DesiredOccupantJobDef(occupant);
                if (!occupant.Dead && desired != null && occupant.CurJobDef != desired)
                    EnsureCapturedJob(occupant);
            }

            if (now >= nextCoatingTick)
            {
                nextCoatingTick = now + CoatingIntervalTicks;
                AddMetallicCoatingStage(occupant);
            }
        }

        private JobDef DesiredOccupantJobDef(Pawn pawn)
        {
            if (pawn != null && UsesOnaholeOccupantFlow && MetallicCoatingUtility.CoverageStage(pawn) >= 15)
                return MetallicSinkholeDefCache.OnaholeJob;
            return MetallicSinkholeDefCache.CapturedJob;
        }

        private void StartCapturedJob(Pawn pawn)
        {
            JobDef def = DesiredOccupantJobDef(pawn);
            if (pawn == null || pawn.Downed || pawn.jobs == null || def == null) return;
            Job job = JobMaker.MakeJob(def, pawn, this);
            pawn.jobs.StartJob(job, JobCondition.InterruptForced, continueSleeping: true);
        }

        private void EnsureCapturedJob(Pawn pawn)
        {
            JobDef def = DesiredOccupantJobDef(pawn);
            if (pawn == null || pawn.jobs == null || def == null) return;
            if (pawn.CurJobDef != def) StartCapturedJob(pawn);
        }

        private bool StripPawnGearIntoTrap(Pawn pawn)
        {
            if (pawn == null) return true;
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
                    if (!StoredGear.TryAdd(apparel))
                    {
                        pawn.apparel.Wear(apparel, false);
                        return false;
                    }
                }
            }

            if (pawn.equipment != null && pawn.equipment.Primary != null)
            {
                ThingWithComps weapon = pawn.equipment.Primary;
                if (!pawn.equipment.TryTransferEquipmentToContainer(weapon, StoredGear)) return false;
            }
            MetallicCoatingUtility.Dirty(pawn);
            return true;
        }

        private void DropStoredGear(Pawn pawn)
        {
            Map map = Map;
            IntVec3 dropCell = pawn != null && pawn.Spawned ? pawn.Position : Position;
            if (map == null) return;
            for (int i = StoredGear.Count - 1; i >= 0; i--)
            {
                Thing thing = StoredGear[i];
                if (thing == null) continue;
                Thing taken = StoredGear.Take(thing);
                if (taken != null) GenPlace.TryPlaceThing(taken, dropCell, map, ThingPlaceMode.Near);
            }
        }

        private void EnsureMetallicCoating(Pawn pawn, float minimumSeverity)
        {
            if (pawn == null || pawn.health == null || MetallicCoatingDefCache.Coating == null) return;
            Hediff hediff = MetallicCoatingUtility.Get(pawn);
            if (hediff == null)
            {
                MetallicCoatingUtility.ApplyHit(pawn, Mathf.Clamp(minimumSeverity, 1f, MaxCoatingSeverity));
                return;
            }
            if (hediff.Severity < minimumSeverity)
            {
                hediff.Severity = minimumSeverity;
                MetallicCoatingUtility.Dirty(pawn);
            }
        }

        private void AddMetallicCoatingStage(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || MetallicCoatingDefCache.Coating == null) return;
            Hediff hediff = MetallicCoatingUtility.Get(pawn);
            if (hediff == null)
            {
                EnsureMetallicCoating(pawn, 1f);
                return;
            }
            float oldSeverity = hediff.Severity;
            hediff.Severity = Mathf.Min(MaxCoatingSeverity, hediff.Severity + 1f);
            if (Math.Abs(oldSeverity - hediff.Severity) > 0.001f)
            {
                MetallicCoatingUtility.Dirty(pawn);
                EnsureCapturedJob(pawn);
            }
        }

        public void ReleaseOccupant(bool emergency)
        {
            Pawn pawn = occupant;
            occupant = null;
            if (pawn == null) return;

            if (pawn.jobs != null)
            {
                JobDef captured = MetallicSinkholeDefCache.CapturedJob;
                JobDef onahole = MetallicSinkholeDefCache.OnaholeJob;
                if (pawn.CurJobDef == captured || pawn.CurJobDef == onahole)
                    pawn.jobs.EndCurrentJob(JobCondition.InterruptForced, true, true);
                pawn.jobs.posture = PawnPosture.Standing;
            }

            Map map = Map;
            if (map != null && pawn.Spawned && pawn.Map == map)
            {
                IntVec3 releaseCell;
                if (!RCellFinder.TryFindRandomCellNearWith(Position, delegate(IntVec3 c) { return c.InBounds(map) && c.Standable(map) && c != Position; }, map, out releaseCell, 2))
                    releaseCell = Position;
                pawn.Position = releaseCell;
                pawn.Rotation = Rot4.South;
            }

            DropStoredGear(pawn);
            MetallicCoatingUtility.Dirty(pawn);
            if (!emergency && pawn.Faction == Faction.OfPlayer)
                Messages.Message(pawn.LabelShort + " was freed from the metallic sinkhole. The metallic coating remains and must be peeled off by another pawn.", pawn, MessageTypeDefOf.PositiveEvent, false);
        }

        public bool IsCurrentOccupant(Pawn pawn)
        {
            return pawn != null && pawn == occupant && Spawned && pawn.Spawned && pawn.Map == Map;
        }

        public override string GetInspectString()
        {
            string text = base.GetInspectString();
            if (!HasVictim)
            {
                string state = IsArmed ? "Armed - enemy-only trigger" : "Dormant";
                return string.IsNullOrEmpty(text) ? state : text + "\n" + state;
            }
            string capturedState = "Captured: " + occupant.LabelShortCap + "\nMetallic coating: " + MetallicCoatingUtility.CoverageStage(occupant) + "/15";
            return string.IsNullOrEmpty(text) ? capturedState : text + "\n" + capturedState;
        }

        public ThingOwner GetDirectlyHeldThings() { return StoredGear; }
        public void GetChildHolders(List<IThingHolder> outChildren) { ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings()); }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            if (Spawned && occupant != null) ReleaseOccupant(true);
            else if (Spawned && StoredGear.Count > 0) DropStoredGear(null);
            base.DeSpawn(mode);
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            if (!HasVictim)
            {
                // Deliberate Anomaly-only visibility wrapper:
                // normal play hides dormant holes; Dev Mode shows the closed marker.
                // This does not alter the Furniture capture/render geometry once sprung.
                if (!Prefs.DevMode) return;
                Graphic baseGraphic = Graphic;
                if (baseGraphic != null) baseGraphic.Draw(drawLoc, Rot4.North, this);
                return;
            }

            // Furniture-derived capture geometry with the Anomaly-specific layered X-ray split:
            // 1) deep shaft background behind everything,
            // 2) translucent X-ray/membrane layer still behind the pawn,
            // 3) pawn drawn by RimWorld,
            // 4) minimal lower front lip drawn afterwards.
            Vector3 backLoc = drawLoc;
            backLoc.z -= 0.54f;
            backLoc.y -= 0.18f;
            OpenGraphic.Draw(backLoc, Rot4.North, this);
            DrawXRayOverlay(backLoc);
        }

        private Material XRayOverlayMaterial
        {
            get
            {
                if (xrayOverlayMaterial == null)
                {
                    xrayOverlayMaterial = MaterialPool.MatFrom(
                        "RDF/Anomaly/MetallicHeart/Sinkhole/MetallicSinkhole_XRay",
                        ShaderDatabase.TransparentPostLight);
                    xrayOverlayMaterial.renderQueue = 3010;
                }
                return xrayOverlayMaterial;
            }
        }

        private Material FrontLipOverlayMaterial
        {
            get
            {
                if (frontLipOverlayMaterial == null)
                {
                    frontLipOverlayMaterial = MaterialPool.MatFrom(
                        "RDF/Anomaly/MetallicHeart/Sinkhole/MetallicSinkhole_FrontLip",
                        ShaderDatabase.TransparentPostLight);
                    frontLipOverlayMaterial.renderQueue = 4035;
                }
                return frontLipOverlayMaterial;
            }
        }

        private void DrawXRayOverlay(Vector3 drawLoc)
        {
            Material material = XRayOverlayMaterial;
            if (material == null) return;

            Vector3 loc = drawLoc;
            loc.y += 0.006f;
            loc.z -= 0.04f;
            Vector3 scale = new Vector3(1.82f, 1f, 2.36f);
            Matrix4x4 matrix = Matrix4x4.TRS(loc, Quaternion.identity, scale);
            Graphics.DrawMesh(MeshPool.plane10, matrix, material, 0);
        }

        private void DrawFrontLipOverlay(Vector3 drawLoc)
        {
            Material material = FrontLipOverlayMaterial;
            if (material == null) return;

            Vector3 loc = drawLoc;
            loc.y += 0.010f;
            loc.z -= 0.58f;
            Vector3 scale = new Vector3(1.82f, 1f, 2.36f);
            Matrix4x4 matrix = Matrix4x4.TRS(loc, Quaternion.identity, scale);
            Graphics.DrawMesh(MeshPool.plane10, matrix, material, 0);
        }

        public Vector3 GetNativeOnaholeDrawPos(Vector3 normalPawnDrawPos)
        {
            // VERBATIM Furniture Capture Sinkhole deep held position.
            Vector3 result = normalPawnDrawPos;
            Vector3 center = DrawPos;
            result.x = center.x;
            result.z = center.z - 1.02f;
            result.y = normalPawnDrawPos.y;
            return result;
        }

        public void DrawNativeOnaholeAfterPawn(Vector3 pawnDrawLoc)
        {
            if (!HasVictim || occupant == null || occupant != Occupant) return;
            if (lastFrontOverlayFrame == Time.frameCount) return;
            lastFrontOverlayFrame = Time.frameCount;

            // Re-anchor the front cover at the surface while the pawn is visually
            // shifted deeper below, exactly as RDF Furniture does. The technological
            // Furniture machine-frame art is intentionally not imported into Anomaly.
            Vector3 overlayLoc = DrawPos;
            overlayLoc.y = pawnDrawLoc.y + 0.065f;
            DrawFrontLipOverlay(overlayLoc);
        }

        public override void DynamicDrawPhaseAt(DrawPhase drawPhase, Vector3 drawLoc, bool flip = false)
        {
            base.DynamicDrawPhaseAt(drawPhase, drawLoc, flip);
            if (!HasVictim || lastFrontOverlayFrame == Time.frameCount) return;
            if (UsesOnaholeOccupantFlow && occupant != null && occupant.CurJobDef == MetallicSinkholeDefCache.OnaholeJob) return;
            lastFrontOverlayFrame = Time.frameCount;
            DrawFrontLipOverlay(drawLoc);
        }
    }

    public class JobDriver_RDFCapturedInMetallicSinkhole : JobDriver
    {
        private Building_RDFMetallicSinkhole Trap
        {
            get
            {
                if (job == null) return null;
                Building_RDFMetallicSinkhole trap = job.GetTarget(TargetIndex.B).Thing as Building_RDFMetallicSinkhole;
                if (trap == null) trap = job.GetTarget(TargetIndex.A).Thing as Building_RDFMetallicSinkhole;
                return trap;
            }
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed) { return true; }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.AddEndCondition(delegate
            {
                Building_RDFMetallicSinkhole trap = Trap;
                if (trap == null || !trap.Spawned || !trap.IsCurrentOccupant(pawn)) return JobCondition.Succeeded;
                return JobCondition.Ongoing;
            });

            this.AddFinishAction(delegate(JobCondition condition)
            {
                if (pawn != null && pawn.jobs != null) pawn.jobs.posture = PawnPosture.Standing;
            });

            Toil held = ToilMaker.MakeToil("RDF_CapturedInMetallicSinkhole");
            held.defaultCompleteMode = ToilCompleteMode.Never;
            held.handlingFacing = true;
            held.socialMode = RandomSocialMode.Off;
            held.initAction = delegate
            {
                if (pawn.pather != null) pawn.pather.StopDead();
                pawn.Rotation = Rot4.South;
                Building_RDFMetallicSinkhole trap = Trap;
                if (trap != null && trap.Spawned) pawn.Position = trap.Position;
            };
            held.tickAction = delegate
            {
                Building_RDFMetallicSinkhole trap = Trap;
                if (trap == null || !trap.Spawned || !trap.IsCurrentOccupant(pawn)) { ReadyForNextToil(); return; }
                if (pawn.pather != null) pawn.pather.StopDead();
                if (pawn.Position != trap.Position) pawn.Position = trap.Position;
                pawn.Rotation = Rot4.South;
            };
            yield return held;
        }
    }

    public class JobDriver_FreeFromMetallicSinkhole : JobDriver
    {
        private Building_RDFMetallicSinkhole Trap { get { return job == null ? null : job.GetTarget(TargetIndex.A).Thing as Building_RDFMetallicSinkhole; } }
        private Pawn Victim { get { return job == null ? null : job.GetTarget(TargetIndex.B).Pawn; } }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            Building_RDFMetallicSinkhole trap = Trap;
            return trap != null && pawn.Reserve(trap, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(delegate
            {
                Building_RDFMetallicSinkhole trap = Trap;
                Pawn victim = Victim;
                return trap == null || victim == null || !trap.IsCurrentOccupant(victim);
            });
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            Toil work = Toils_General.Wait(300, TargetIndex.A);
            work.WithProgressBarToilDelay(TargetIndex.A);
            yield return work;
            Toil finish = ToilMaker.MakeToil("RDF_FreeFromMetallicSinkhole_Finish");
            finish.initAction = delegate
            {
                Building_RDFMetallicSinkhole trap = Trap;
                Pawn victim = Victim;
                if (trap != null && victim != null && trap.IsCurrentOccupant(victim)) trap.ReleaseOccupant(false);
            };
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return finish;
        }
    }

    [StaticConstructorOnStartup]
    internal static class MetallicSinkholeFloatMenuBootstrap
    {
        static MetallicSinkholeFloatMenuBootstrap()
        {
            try
            {
                MethodInfo target = typeof(Pawn).GetMethod("GetFloatMenuOptions", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[] { typeof(Pawn) }, null);
                if (target == null) target = typeof(Thing).GetMethod("GetFloatMenuOptions", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[] { typeof(Pawn) }, null);
                MethodInfo postfix = typeof(MetallicSinkholeFloatMenuBootstrap).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic);
                if (target != null && postfix != null) new Harmony("rdf.rubberdollfactory.anomaly.metallicsinkhole.free.v04b0j2a").Patch(target, null, new HarmonyMethod(postfix));
            }
            catch (Exception ex) { Log.Warning("[RDF Anomaly] Metallic Sinkhole release menu hook failed: " + ex.Message); }
        }

        private static void Postfix(Thing __instance, object[] __args, ref IEnumerable<FloatMenuOption> __result)
        {
            Pawn target = __instance as Pawn;
            if (target == null || MetallicSinkholeUtility.TrapForCurrentOccupant(target) == null) return;
            Pawn actor = null;
            if (__args != null)
            {
                for (int i = 0; i < __args.Length; i++)
                {
                    actor = __args[i] as Pawn;
                    if (actor != null) break;
                }
            }
            __result = Append(actor, target, __result);
        }

        private static IEnumerable<FloatMenuOption> Append(Pawn actor, Pawn target, IEnumerable<FloatMenuOption> original)
        {
            if (original != null) foreach (FloatMenuOption option in original) yield return option;
            if (actor == null || actor == target) yield break;
            Building_RDFMetallicSinkhole trap;
            string reason;
            if (!MetallicSinkholeUtility.CanFree(actor, target, out trap, out reason))
            {
                if (actor.Faction == Faction.OfPlayer) yield return new FloatMenuOption("Free from metallic sinkhole (" + reason + ")", null);
                yield break;
            }
            yield return new FloatMenuOption("Free " + target.LabelShort + " from metallic sinkhole", delegate { MetallicSinkholeUtility.TryStartFree(actor, target); });
        }
    }

}
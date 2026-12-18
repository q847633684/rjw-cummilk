
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RDF.Clothes
{
    public enum RDFBreathMode
    {
        Standard = 0,
        Automatic = 1,
        PlayerControl = 2,
        DeadlyFun = 3
    }

    public class CompProperties_RDFBreathControl : CompProperties
    {
        public CompProperties_RDFBreathControl()
        {
            compClass = typeof(CompRDFBreathControl);
        }
    }

    public class CompRDFBreathControl : ThingComp
    {
        public RDFBreathMode mode = RDFBreathMode.Standard;
        public float playerIntensity = 0.50f;
        public float deadlyProgress = 0f;

        public Apparel Apparel
        {
            get { return parent as Apparel; }
        }

        public Pawn Wearer
        {
            get
            {
                Apparel apparel = Apparel;
                return apparel == null ? null : apparel.Wearer;
            }
        }

        public void SetMode(RDFBreathMode newMode)
        {
            if (mode == newMode) return;
            mode = newMode;
            if (mode == RDFBreathMode.DeadlyFun)
                deadlyProgress = 0f;
            Pawn pawn = Wearer;
            if (pawn != null && pawn.health != null && pawn.health.capacities != null)
                pawn.health.capacities.Notify_CapacityLevelsDirty();
        }

        public void CycleMode()
        {
            int next = ((int)mode + 1) % 4;
            SetMode((RDFBreathMode)next);
        }

        public void AdjustPlayerIntensity(float delta)
        {
            playerIntensity = Mathf.Clamp01(playerIntensity + delta);
            Pawn pawn = Wearer;
            if (pawn != null && pawn.health != null && pawn.health.capacities != null)
                pawn.health.capacities.Notify_CapacityLevelsDirty();
        }

        public void ControlTick(int delta)
        {
            if (mode == RDFBreathMode.DeadlyFun)
            {
                // About eight in-game hours from fresh start to full depth.
                deadlyProgress = Mathf.Clamp01(deadlyProgress + (float)delta / 20000f);
            }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref mode, "rdfBreathMode", RDFBreathMode.Standard);
            Scribe_Values.Look(ref playerIntensity, "rdfBreathPlayerIntensity", 0.50f);
            Scribe_Values.Look(ref deadlyProgress, "rdfBreathDeadlyProgress", 0f);
        }
    }

    internal static class RDFBreathControlUtility
    {
        internal const string HoodDefName = "RDF_BreathControlHood";
        internal const string GagDefName = "RDF_DollMaskGag";
        internal const string FaceMaskDefName = "RDF_LatexFaceMask";

        private static List<MethodInfo> quirkStringMethods;

        internal static Apparel WornByDef(Pawn pawn, string defName)
        {
            if (pawn == null || pawn.apparel == null || pawn.apparel.WornApparel == null) return null;
            List<Apparel> worn = pawn.apparel.WornApparel;
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel ap = worn[i];
                if (ap != null && ap.def != null && ap.def.defName == defName) return ap;
            }
            return null;
        }

        internal static Apparel WornHood(Pawn pawn)
        {
            return WornByDef(pawn, HoodDefName);
        }

        internal static CompRDFBreathControl Comp(Pawn pawn)
        {
            Apparel hood = WornHood(pawn);
            return hood == null ? null : hood.GetComp<CompRDFBreathControl>();
        }

        internal static string ModeLabel(RDFBreathMode mode)
        {
            switch (mode)
            {
                case RDFBreathMode.Standard: return "Standard";
                case RDFBreathMode.Automatic: return "Automatic";
                case RDFBreathMode.PlayerControl: return "Player Control";
                case RDFBreathMode.DeadlyFun: return "Deadly Fun";
                default: return "Unknown";
            }
        }

        internal static Texture2D ModeIcon(RDFBreathMode mode)
        {
            string path;
            switch (mode)
            {
                case RDFBreathMode.Standard:
                    path = "UI/Commands/RDFBreathplay/ModeStandard";
                    break;
                case RDFBreathMode.Automatic:
                    path = "UI/Commands/RDFBreathplay/ModeAutomatic";
                    break;
                case RDFBreathMode.PlayerControl:
                    path = "UI/Commands/RDFBreathplay/ModePlayerControl";
                    break;
                case RDFBreathMode.DeadlyFun:
                    path = "UI/Commands/RDFBreathplay/ModeDeadlyFun";
                    break;
                default:
                    path = "UI/Commands/RDFBreathplay/ModeStandard";
                    break;
            }
            return ContentFinder<Texture2D>.Get(path, true);
        }

        internal static Texture2D CommandIcon(string name)
        {
            return ContentFinder<Texture2D>.Get("UI/Commands/RDFBreathplay/" + name, true);
        }

        private static bool ContainsAny(string text, string[] tokens)
        {
            if (string.IsNullOrEmpty(text)) return false;
            string s = text.ToLowerInvariant();
            for (int i = 0; i < tokens.Length; i++)
                if (s.Contains(tokens[i])) return true;
            return false;
        }

        private static int ScoreText(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            string s = text.ToLowerInvariant();

            if (s.Contains("masoch")) return 4;
            if (ContainsAny(s, new string[] { "breathplay", "breath play", "choking", "choke", "asphyx", "submiss", "bondage", "gag fetish", "pain lover", "painlover" })) return 2;
            if (ContainsAny(s, new string[] { "wimp", "claustroph", "breathplay hater", "choking hater", "gag hater" })) return -3;
            return 0;
        }

        private static void EnsureQuirkMethods()
        {
            if (quirkStringMethods != null) return;
            quirkStringMethods = new List<MethodInfo>();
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
                    if (type == null || type.FullName == null || type.FullName.ToLowerInvariant().IndexOf("quirk") < 0) continue;
                    MethodInfo[] methods;
                    try { methods = type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic); }
                    catch { continue; }

                    for (int m = 0; m < methods.Length; m++)
                    {
                        MethodInfo method = methods[m];
                        if (method.ReturnType != typeof(bool)) continue;
                        ParameterInfo[] ps = method.GetParameters();
                        if (ps.Length != 2) continue;
                        bool pawnString =
                            (typeof(Pawn).IsAssignableFrom(ps[0].ParameterType) && ps[1].ParameterType == typeof(string)) ||
                            (ps[0].ParameterType == typeof(string) && typeof(Pawn).IsAssignableFrom(ps[1].ParameterType));
                        if (pawnString) quirkStringMethods.Add(method);
                    }
                }
            }
        }

        private static bool HasOptionalQuirk(Pawn pawn, string token)
        {
            EnsureQuirkMethods();
            if (quirkStringMethods == null) return false;
            for (int i = 0; i < quirkStringMethods.Count; i++)
            {
                MethodInfo method = quirkStringMethods[i];
                ParameterInfo[] ps = method.GetParameters();
                object[] args = new object[2];
                if (typeof(Pawn).IsAssignableFrom(ps[0].ParameterType))
                {
                    args[0] = pawn; args[1] = token;
                }
                else
                {
                    args[0] = token; args[1] = pawn;
                }
                try
                {
                    object result = method.Invoke(null, args);
                    if (result is bool && (bool)result) return true;
                }
                catch { }
            }
            return false;
        }

        internal static int PreferenceScore(Pawn pawn)
        {
            if (pawn == null) return 0;
            int score = 0;

            if (pawn.story != null && pawn.story.traits != null && pawn.story.traits.allTraits != null)
            {
                List<Trait> traits = pawn.story.traits.allTraits;
                for (int i = 0; i < traits.Count; i++)
                {
                    Trait tr = traits[i];
                    if (tr != null && tr.def != null)
                        score += ScoreText(tr.def.defName + " " + tr.def.label);
                }
            }

            if (pawn.health != null && pawn.health.hediffSet != null && pawn.health.hediffSet.hediffs != null)
            {
                List<Hediff> hs = pawn.health.hediffSet.hediffs;
                for (int i = 0; i < hs.Count; i++)
                {
                    Hediff h = hs[i];
                    if (h != null && h.def != null)
                        score += ScoreText(h.def.defName + " " + h.def.label);
                }
            }

            if (ModsConfig.BiotechActive && pawn.genes != null)
            {
                List<Gene> genes = pawn.genes.GenesListForReading;
                if (genes != null)
                {
                    for (int i = 0; i < genes.Count; i++)
                    {
                        Gene gene = genes[i];
                        if (gene != null && gene.def != null)
                            score += ScoreText(gene.def.defName + " " + gene.def.label);
                    }
                }
            }

            // Optional RJW / quirk-addon support without a hard dependency.
            string[] positiveQuirkNames = new string[] {
                "Masochist", "Masochism", "Submissive", "Breathplay",
                "Breath Play", "Choking", "Choke", "Bondage", "Gag"
            };
            for (int i = 0; i < positiveQuirkNames.Length; i++)
                if (HasOptionalQuirk(pawn, positiveQuirkNames[i])) score += 2;

            return Mathf.Clamp(score, -4, 8);
        }

        internal static int PreferenceBand(Pawn pawn)
        {
            int score = PreferenceScore(pawn);
            if (score < 0) return 0;     // dislikes
            if (score == 0) return 1;    // no particular preference
            if (score < 4) return 2;     // likes it
            return 3;                    // strong/masochistic preference
        }

        internal static float Restriction(Pawn pawn)
        {
            CompRDFBreathControl comp = Comp(pawn);
            if (comp == null) return 0f;

            int tick = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            if (comp.mode == RDFBreathMode.Standard)
            {
                int band = PreferenceBand(pawn);
                if (band == 0) return 0.10f;
                if (band == 1) return 0.25f;
                if (band == 2) return 0.45f;
                return 0.65f;
            }
            if (comp.mode == RDFBreathMode.Automatic)
            {
                float phase = ((float)(tick % 2500) / 2500f) * Mathf.PI * 2f;
                float wave = (Mathf.Sin(phase) + 1f) * 0.5f;
                return 0.15f + 0.55f * wave; // 15% -> 70%, safe floor applied later
            }
            if (comp.mode == RDFBreathMode.PlayerControl)
            {
                return Mathf.Clamp01(comp.playerIntensity);
            }

            // Deadly Fun: still cyclical, but both the low and high restriction
            // creep downward over time. Eventually a cycle can reach 100%.
            float p = Mathf.Clamp01(comp.deadlyProgress);
            float phaseD = ((float)(tick % 2200) / 2200f) * Mathf.PI * 2f;
            float waveD = (Mathf.Sin(phaseD) + 1f) * 0.5f;
            float minRestriction = 0.10f + 0.30f * p;
            float maxRestriction = 0.65f + 0.45f * p;
            return Mathf.Clamp01(minRestriction + (maxRestriction - minRestriction) * waveD);
        }

        internal static float CurrentBreathing(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || pawn.health.capacities == null) return 0f;
            PawnCapacityDef def = DefDatabase<PawnCapacityDef>.GetNamedSilentFail("Breathing");
            if (def == null) return 0f;
            return pawn.health.capacities.GetLevel(def);
        }

        internal static bool IsLocked(Pawn pawn, Apparel hood)
        {
            return pawn != null && pawn.apparel != null && hood != null && pawn.apparel.IsLocked(hood);
        }

        internal static string OverlayPath(Apparel apparel)
        {
            if (apparel == null || apparel.def == null) return null;
            if (apparel.def.defName == GagDefName)
                return "Things/Pawn/Humanlike/Apparel/RDFDollMaskGag/RDFDollMaskGagEyes";
            if (apparel.def.defName == HoodDefName)
                return "Things/Pawn/Humanlike/Apparel/RDFBreathControlHood/RDFBreathControlHoodMembrane";
            if (apparel.def.defName == FaceMaskDefName)
                return "Things/Pawn/Humanlike/Apparel/RDFLatexFaceMask/RDFLatexFaceMaskLens";
            return null;
        }
    }

    // Worn Breath-Control Hood stores all mode state directly on the apparel item.
    // TPS pass 2: this component is also the single shared Clothes map scanner.
    // Breath-control keeps its 60-tick cadence; Pet Suit and Inflatables keep
    // their original 250-tick cadence, but all three systems now share one pawn
    // pass whenever their schedules overlap instead of maintaining three full-map scans.
    public class MapComponent_RDFBreathControl : MapComponent
    {
        private const int BreathInterval = 60;
        private const int SlowInterval = 250;

        public MapComponent_RDFBreathControl(Map map) : base(map) { }

        public override void MapComponentTick()
        {
            if (map == null || map.mapPawns == null || Find.TickManager == null) return;

            int tick = Find.TickManager.TicksGame;
            bool breathDue = tick % BreathInterval == 0;
            bool slowDue = tick % SlowInterval == 0;
            if (!breathDue && !slowDue) return;

            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (pawn == null || pawn.apparel == null) continue;

                if (breathDue)
                    ProcessBreathPawn(pawn);

                if (slowDue)
                {
                    MapComponent_RDFPetSuitAdaptation.ProcessPawn(pawn);
                    MapComponent_RDFInflatables.ProcessPawn(pawn, tick);
                }
            }
        }

        private static void ProcessBreathPawn(Pawn pawn)
        {
            Apparel hood = RDFBreathControlUtility.WornHood(pawn);
            if (hood == null) return;

            CompRDFBreathControl comp = hood.GetComp<CompRDFBreathControl>();
            if (comp == null) return;

            // Vanilla "Force wear" automatically becomes a real RimWorld apparel lock.
            if (pawn.outfits != null && pawn.outfits.forcedHandler != null &&
                pawn.outfits.forcedHandler.IsForced(hood))
            {
                // RDF semantics: a vanilla Force-Wear order is converted into a real
                // apparel lock. Clear the vanilla forced flag immediately afterwards,
                // otherwise the Styling Station treats the pawn as unwilling to recolor
                // the garment even though RDF only intends to prevent removal.
                if (!pawn.apparel.IsLocked(hood))
                    pawn.apparel.Lock(hood);
                pawn.outfits.forcedHandler.SetForced(hood, false);
            }

            comp.ControlTick(BreathInterval);
            if (pawn.health != null && pawn.health.capacities != null)
                pawn.health.capacities.Notify_CapacityLevelsDirty();
        }
    }

    // Modify RimWorld's real Breathing capacity instead of faking Moving/Consciousness.
    [HarmonyPatch(typeof(PawnCapacityWorker_Breathing), "CalculateCapacityLevel")]
    internal static class Patch_RDFBreathControl_BreathingCapacity
    {
        static void Postfix(HediffSet diffSet, ref float __result)
        {
            if (diffSet == null || diffSet.pawn == null) return;
            Pawn pawn = diffSet.pawn;
            CompRDFBreathControl comp = RDFBreathControlUtility.Comp(pawn);
            if (comp == null) return;

            float original = __result;
            float modified = original * (1f - RDFBreathControlUtility.Restriction(pawn));

            if (comp.mode == RDFBreathMode.Standard)
            {
                if (original > 0.35f && modified < 0.35f) modified = 0.35f;
            }
            else if (comp.mode == RDFBreathMode.Automatic)
            {
                if (original > 0.25f && modified < 0.25f) modified = 0.25f;
            }
            // Player Control and Deadly Fun intentionally have NO safety floor.
            __result = Mathf.Max(0f, modified);
        }
    }

    // True transparent overlays. They are appended to the exact same apparel render node,
    // so they inherit the same mesh, head anchor, facing and Sized-Apparel-independent placement.
    [HarmonyPatch(typeof(PawnRenderNode_Apparel), "GraphicsFor")]
    internal static class Patch_RDFTransparentFaceOverlay
    {
        private static readonly FieldInfo SourceApparelField = ResolveSourceApparelField();

        private static FieldInfo ResolveSourceApparelField()
        {
            Type type = typeof(PawnRenderNode_Apparel);
            while (type != null)
            {
                FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                for (int i = 0; i < fields.Length; i++)
                    if (typeof(Apparel).IsAssignableFrom(fields[i].FieldType)) return fields[i];
                type = type.BaseType;
            }
            return null;
        }

        private static Apparel SourceApparel(PawnRenderNode_Apparel node)
        {
            if (node == null || SourceApparelField == null) return null;
            try { return SourceApparelField.GetValue(node) as Apparel; }
            catch { return null; }
        }

        [HarmonyPriority(Priority.Last)]
        static void Postfix(PawnRenderNode_Apparel __instance, Pawn pawn, ref IEnumerable<Graphic> __result)
        {
            Apparel apparel = SourceApparel(__instance);
            string path = RDFBreathControlUtility.OverlayPath(apparel);
            if (string.IsNullOrEmpty(path)) return;
            __result = AppendOverlay(__result, apparel, path);
        }

        private static IEnumerable<Graphic> AppendOverlay(IEnumerable<Graphic> original, Apparel apparel, string path)
        {
            if (original != null)
            {
                foreach (Graphic graphic in original)
                    yield return graphic;
            }

            Graphic overlay = GraphicDatabase.Get<Graphic_Multi>(
                path,
                ShaderDatabase.TransparentPostLight,
                apparel.def.graphicData.drawSize,
                apparel.DrawColor);
            yield return overlay;
        }
    }

    [HarmonyPatch(typeof(Pawn), "GetGizmos")]
    internal static class Patch_RDFBreathControl_Gizmos
    {
        [HarmonyPriority(Priority.Last)]
        static void Postfix(Pawn __instance, ref IEnumerable<Gizmo> __result)
        {
            __result = Append(__result, __instance);
        }

        private static IEnumerable<Gizmo> Append(IEnumerable<Gizmo> original, Pawn pawn)
        {
            if (original != null)
            {
                foreach (Gizmo gizmo in original) yield return gizmo;
            }

            Apparel hood = RDFBreathControlUtility.WornHood(pawn);
            if (hood == null) yield break;
            CompRDFBreathControl comp = hood.GetComp<CompRDFBreathControl>();
            if (comp == null) yield break;

            float restriction = RDFBreathControlUtility.Restriction(pawn);
            float breathing = RDFBreathControlUtility.CurrentBreathing(pawn);
            bool locked = RDFBreathControlUtility.IsLocked(pawn, hood);

            Command_Action mode = new Command_Action();
            mode.defaultLabel = "RDF Breath-Control Hood mode: " + RDFBreathControlUtility.ModeLabel(comp.mode);
            mode.icon = RDFBreathControlUtility.ModeIcon(comp.mode);
            mode.defaultDesc =
                "Breath-Control Hood restriction: " + Mathf.RoundToInt(restriction * 100f) + "%\n" +
                "Wearer's Breathing capacity: " + Mathf.RoundToInt(breathing * 100f) + "%\n" +
                (locked ? "Breath-Control Hood lock: LOCKED\n" : "Breath-Control Hood lock: unlocked\n") +
                "Standard: pawn chooses a safe intensity from preferences.\n" +
                "Automatic: safe breathing/recovery cycle.\n" +
                "Player Control: direct player intensity, no safety floor.\n" +
                "Deadly Fun: cycling restriction with a progressively deeper floor and no safety limit.";
            mode.action = delegate { comp.CycleMode(); };
            yield return mode;

            if (comp.mode == RDFBreathMode.PlayerControl)
            {
                Command_Action down = new Command_Action();
                down.defaultLabel = "Breath-Control Hood restriction -10%";
                down.icon = RDFBreathControlUtility.CommandIcon("IntensityDown");
                down.defaultDesc = "Reduce the player-controlled restriction. Player Control has no automatic safety floor.";
                down.action = delegate { comp.AdjustPlayerIntensity(-0.10f); };
                yield return down;

                Command_Action up = new Command_Action();
                up.defaultLabel = "Breath-Control Hood restriction +10%";
                up.icon = RDFBreathControlUtility.CommandIcon("IntensityUp");
                up.defaultDesc = "Increase the player-controlled restriction. At 100%, the hood can reduce Breathing to zero.";
                up.action = delegate { comp.AdjustPlayerIntensity(0.10f); };
                yield return up;
            }

            Command_Action lockCommand = new Command_Action();
            if (locked)
            {
                lockCommand.defaultLabel = "Unlock RDF Breath-Control Hood";
                lockCommand.icon = RDFBreathControlUtility.CommandIcon("Unlock");
                lockCommand.defaultDesc = "Release the physical lock on the RDF Breath-Control Hood so the wearer can remove it normally.";
                lockCommand.action = delegate
                {
                    if (pawn.outfits != null && pawn.outfits.forcedHandler != null)
                        pawn.outfits.forcedHandler.SetForced(hood, false);
                    if (pawn.apparel != null && pawn.apparel.IsLocked(hood))
                        pawn.apparel.Unlock(hood);
                };
            }
            else
            {
                lockCommand.defaultLabel = "Lock RDF Breath-Control Hood";
                lockCommand.icon = RDFBreathControlUtility.CommandIcon("Lock");
                lockCommand.defaultDesc = "Lock the Breath-Control Hood onto this pawn. A vanilla Force-Wear order also locks it automatically.";
                lockCommand.action = delegate
                {
                    if (pawn.apparel != null && !pawn.apparel.IsLocked(hood))
                        pawn.apparel.Lock(hood);
                };
            }
            yield return lockCommand;
        }
    }

    public class ThoughtWorker_RDFDollMaskGag : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            if (RDFBreathControlUtility.WornByDef(p, RDFBreathControlUtility.GagDefName) == null)
                return ThoughtState.Inactive;
            return ThoughtState.ActiveAtStage(RDFBreathControlUtility.PreferenceBand(p));
        }
    }

    public class ThoughtWorker_RDFBreathControl : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            CompRDFBreathControl comp = RDFBreathControlUtility.Comp(p);
            if (comp == null) return ThoughtState.Inactive;
            int band = RDFBreathControlUtility.PreferenceBand(p);
            return ThoughtState.ActiveAtStage(((int)comp.mode * 4) + band);
        }

        public override string PostProcessDescription(Pawn p, string description)
        {
            string baseText = base.PostProcessDescription(p, description);
            CompRDFBreathControl comp = RDFBreathControlUtility.Comp(p);
            if (comp == null) return baseText;
            int restriction = Mathf.RoundToInt(RDFBreathControlUtility.Restriction(p) * 100f);
            int breathing = Mathf.RoundToInt(RDFBreathControlUtility.CurrentBreathing(p) * 100f);
            string deadly = comp.mode == RDFBreathMode.DeadlyFun
                ? "\nDeadly Fun depth: " + Mathf.RoundToInt(comp.deadlyProgress * 100f) + "%."
                : "";
            return baseText + "\nCurrent restriction: " + restriction + "%. Current Breathing: " + breathing + "%." + deadly;
        }
    }

    public class ThoughtWorker_RDFBreathControlLocked : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            Apparel hood = RDFBreathControlUtility.WornHood(p);
            if (hood == null || p.apparel == null || !p.apparel.IsLocked(hood))
                return ThoughtState.Inactive;
            return ThoughtState.ActiveAtStage(RDFBreathControlUtility.PreferenceBand(p));
        }
    }
}

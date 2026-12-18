using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RDF.Clothes
{
    public enum RDFDollMaskGagControlMode
    {
        PlayerControl = 0,
        ColonistControl = 1,
        Automatic = 2
    }

    public enum RDFDollMaskGagFunctionalMode
    {
        Deactivated = 0,
        InflatableGag = 1,
        ThrustingPenisGag = 2,
        FillingGag = 3
    }

    public class CompProperties_RDFDollMaskGagControl : CompProperties
    {
        public int automaticTicks = 2500;

        public CompProperties_RDFDollMaskGagControl()
        {
            compClass = typeof(CompRDFDollMaskGagControl);
        }
    }

    public class CompRDFDollMaskGagControl : ThingComp
    {
        public RDFDollMaskGagControlMode controlMode = RDFDollMaskGagControlMode.PlayerControl;
        public RDFDollMaskGagFunctionalMode functionalMode = RDFDollMaskGagFunctionalMode.Deactivated;
        public bool internalView = true;
        public int lastAutomaticTick = -1;

        public CompProperties_RDFDollMaskGagControl Props
        {
            get { return (CompProperties_RDFDollMaskGagControl)props; }
        }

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

        public void SetControlMode(RDFDollMaskGagControlMode newMode)
        {
            controlMode = newMode;
            Pawn pawn = Wearer;
            int tick = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            lastAutomaticTick = tick;

            if (pawn != null && !RDFDollMaskGagUtility.IsAdult(pawn))
            {
                SetFunctionalMode(RDFDollMaskGagFunctionalMode.Deactivated);
                return;
            }

            if (newMode == RDFDollMaskGagControlMode.ColonistControl && pawn != null)
                SetFunctionalMode(RDFDollMaskGagUtility.ColonistChoice(pawn));
            else if (newMode == RDFDollMaskGagControlMode.Automatic && functionalMode == RDFDollMaskGagFunctionalMode.Deactivated)
                SetFunctionalMode(RDFDollMaskGagFunctionalMode.InflatableGag);
            else if (pawn != null)
                RDFDollMaskGagUtility.SyncFunctionalHediff(pawn, this);
        }

        public void CycleControlMode()
        {
            SetControlMode((RDFDollMaskGagControlMode)(((int)controlMode + 1) % 3));
        }

        public void SetFunctionalMode(RDFDollMaskGagFunctionalMode newMode)
        {
            Pawn pawn = Wearer;
            if (pawn != null && !RDFDollMaskGagUtility.IsAdult(pawn))
                newMode = RDFDollMaskGagFunctionalMode.Deactivated;

            functionalMode = newMode;
            if (pawn != null)
            {
                RDFDollMaskGagUtility.SyncFunctionalHediff(pawn, this);
                if (pawn.health != null && pawn.health.capacities != null)
                    pawn.health.capacities.Notify_CapacityLevelsDirty();
            }
        }

        public void CycleFunctionalMode()
        {
            SetFunctionalMode((RDFDollMaskGagFunctionalMode)(((int)functionalMode + 1) % 4));
        }

        public void ToggleInternalView()
        {
            internalView = !internalView;
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref controlMode, "rdfDollMaskGagControlMode", RDFDollMaskGagControlMode.PlayerControl);
            Scribe_Values.Look(ref functionalMode, "rdfDollMaskGagFunctionalMode", RDFDollMaskGagFunctionalMode.Deactivated);
            Scribe_Values.Look(ref internalView, "rdfDollMaskGagInternalView", true);
            Scribe_Values.Look(ref lastAutomaticTick, "rdfDollMaskGagLastAutomaticTick", -1);
        }
    }

    internal static class RDFDollMaskGagUtility
    {
        internal const string ApparelDefName = "RDF_DollMaskGag";
        internal const string HediffPrefix = "RDF_DollMaskGag_Functional_";
        private const int AdultAge = 18;
        private static FieldInfo rendererPawnField;
        private static bool rendererPawnFieldResolved;
        private static readonly Dictionary<string, Graphic> InternalViewGraphics = new Dictionary<string, Graphic>();

        internal static Apparel Worn(Pawn pawn)
        {
            if (pawn == null || pawn.apparel == null || pawn.apparel.WornApparel == null) return null;
            List<Apparel> worn = pawn.apparel.WornApparel;
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel ap = worn[i];
                if (ap != null && ap.def != null && ap.def.defName == ApparelDefName) return ap;
            }
            return null;
        }

        internal static CompRDFDollMaskGagControl Comp(Pawn pawn)
        {
            Apparel ap = Worn(pawn);
            return ap == null ? null : ap.GetComp<CompRDFDollMaskGagControl>();
        }

        internal static bool IsAdult(Pawn pawn)
        {
            return pawn != null && pawn.ageTracker != null && pawn.ageTracker.AgeBiologicalYears >= AdultAge;
        }

        internal static string ControlLabel(RDFDollMaskGagControlMode mode)
        {
            switch (mode)
            {
                case RDFDollMaskGagControlMode.PlayerControl: return "Player Control";
                case RDFDollMaskGagControlMode.ColonistControl: return "Colonist Control";
                case RDFDollMaskGagControlMode.Automatic: return "Automatic";
                default: return "Unknown";
            }
        }

        internal static string FunctionalLabel(RDFDollMaskGagFunctionalMode mode)
        {
            switch (mode)
            {
                case RDFDollMaskGagFunctionalMode.Deactivated: return "Deactivated";
                case RDFDollMaskGagFunctionalMode.InflatableGag: return "Inflatable Gag";
                case RDFDollMaskGagFunctionalMode.ThrustingPenisGag: return "Thrusting Penis Gag";
                case RDFDollMaskGagFunctionalMode.FillingGag: return "Filling Gag";
                default: return "Unknown";
            }
        }

        internal static Texture2D ControlIcon(RDFDollMaskGagControlMode mode)
        {
            string path = mode == RDFDollMaskGagControlMode.PlayerControl
                ? "UI/Commands/RDFBreathplay/ModePlayerControl"
                : mode == RDFDollMaskGagControlMode.Automatic
                    ? "UI/Commands/RDFBreathplay/ModeAutomatic"
                    : "UI/Commands/RDFBreathplay/ModeStandard";
            return ContentFinder<Texture2D>.Get(path, true);
        }

        internal static RDFDollMaskGagFunctionalMode ColonistChoice(Pawn pawn)
        {
            int band = RDFBreathControlUtility.PreferenceBand(pawn);
            if (band <= 0) return RDFDollMaskGagFunctionalMode.Deactivated;
            if (band == 1) return RDFDollMaskGagFunctionalMode.InflatableGag;
            if (band == 2) return RDFDollMaskGagFunctionalMode.ThrustingPenisGag;
            return RDFDollMaskGagFunctionalMode.FillingGag;
        }

        internal static RDFDollMaskGagFunctionalMode NextAutomatic(RDFDollMaskGagFunctionalMode current)
        {
            if (current == RDFDollMaskGagFunctionalMode.InflatableGag) return RDFDollMaskGagFunctionalMode.ThrustingPenisGag;
            if (current == RDFDollMaskGagFunctionalMode.ThrustingPenisGag) return RDFDollMaskGagFunctionalMode.FillingGag;
            return RDFDollMaskGagFunctionalMode.InflatableGag;
        }

        internal static string HediffDefName(RDFDollMaskGagFunctionalMode mode)
        {
            switch (mode)
            {
                case RDFDollMaskGagFunctionalMode.InflatableGag: return HediffPrefix + "Inflatable";
                case RDFDollMaskGagFunctionalMode.ThrustingPenisGag: return HediffPrefix + "Thrusting";
                case RDFDollMaskGagFunctionalMode.FillingGag: return HediffPrefix + "Filling";
                default: return null;
            }
        }

        internal static BodyPartRecord MouthPart(Pawn pawn)
        {
            if (pawn == null || pawn.RaceProps == null || pawn.RaceProps.body == null || pawn.RaceProps.body.AllParts == null) return null;
            string[] tokens = new string[] { "jaw", "mouth", "teeth", "beak", "head", "neck" };
            List<BodyPartRecord> parts = pawn.RaceProps.body.AllParts;
            for (int t = 0; t < tokens.Length; t++)
            {
                string token = tokens[t];
                for (int i = 0; i < parts.Count; i++)
                {
                    BodyPartRecord part = parts[i];
                    if (part == null || part.def == null) continue;
                    string dn = part.def.defName == null ? "" : part.def.defName.ToLowerInvariant();
                    string lb = part.def.label == null ? "" : part.def.label.ToLowerInvariant();
                    if (dn.Contains(token) || lb.Contains(token)) return part;
                }
            }
            return null;
        }

        internal static bool HasFunctionalHediff(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null) return false;
            List<Hediff> hs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hs.Count; i++)
            {
                Hediff h = hs[i];
                if (h != null && h.def != null && h.def.defName != null && h.def.defName.StartsWith(HediffPrefix)) return true;
            }
            return false;
        }

        internal static void CleanupFunctionalHediffs(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null) return;
            List<Hediff> remove = new List<Hediff>();
            List<Hediff> hs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hs.Count; i++)
            {
                Hediff h = hs[i];
                if (h != null && h.def != null && h.def.defName != null && h.def.defName.StartsWith(HediffPrefix)) remove.Add(h);
            }
            for (int i = 0; i < remove.Count; i++)
                if (pawn.health.hediffSet.hediffs.Contains(remove[i])) pawn.health.RemoveHediff(remove[i]);
            if (remove.Count > 0 && pawn.health.capacities != null) pawn.health.capacities.Notify_CapacityLevelsDirty();
        }

        internal static void SyncFunctionalHediff(Pawn pawn, CompRDFDollMaskGagControl comp)
        {
            if (pawn == null || comp == null || pawn.health == null || pawn.health.hediffSet == null) return;
            if (!IsAdult(pawn) || comp.functionalMode == RDFDollMaskGagFunctionalMode.Deactivated)
            {
                CleanupFunctionalHediffs(pawn);
                return;
            }

            string wanted = HediffDefName(comp.functionalMode);
            Hediff existing = null;
            List<Hediff> remove = new List<Hediff>();
            List<Hediff> hs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hs.Count; i++)
            {
                Hediff h = hs[i];
                if (h == null || h.def == null || h.def.defName == null || !h.def.defName.StartsWith(HediffPrefix)) continue;
                if (h.def.defName == wanted) existing = h;
                else remove.Add(h);
            }
            for (int i = 0; i < remove.Count; i++) pawn.health.RemoveHediff(remove[i]);

            if (existing == null && !string.IsNullOrEmpty(wanted))
            {
                HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(wanted);
                if (def != null)
                {
                    BodyPartRecord part = MouthPart(pawn);
                    Hediff h = HediffMaker.MakeHediff(def, pawn, part);
                    pawn.health.AddHediff(h, part);
                }
            }
            if (pawn.health.capacities != null) pawn.health.capacities.Notify_CapacityLevelsDirty();
        }

        internal static void ApplyThrustingSexDrive(Pawn pawn, CompRDFDollMaskGagControl comp)
        {
            if (pawn == null || comp == null || pawn.needs == null || !IsAdult(pawn)) return;
            if (comp.functionalMode != RDFDollMaskGagFunctionalMode.ThrustingPenisGag) return;
            int band = RDFBreathControlUtility.PreferenceBand(pawn);
            if (band < 2) return;

            List<Need> needs = pawn.needs.AllNeeds;
            if (needs == null) return;
            float decrease = band >= 3 ? 0.00150f : 0.00090f;
            for (int i = 0; i < needs.Count; i++)
            {
                Need need = needs[i];
                if (need == null || need.def == null) continue;
                string text = ((need.def.defName ?? "") + " " + (need.def.label ?? "")).ToLowerInvariant();
                if (!text.Contains("sex")) continue;
                need.CurLevel = Mathf.Max(0f, need.CurLevel - decrease);
                break;
            }
        }

        internal static void ProcessPawn(Pawn pawn, int tick)
        {
            Apparel gag = Worn(pawn);
            if (gag == null)
            {
                if (HasFunctionalHediff(pawn)) CleanupFunctionalHediffs(pawn);
                return;
            }

            CompRDFDollMaskGagControl comp = gag.GetComp<CompRDFDollMaskGagControl>();
            if (comp == null) return;

            if (!IsAdult(pawn))
            {
                if (comp.functionalMode != RDFDollMaskGagFunctionalMode.Deactivated)
                    comp.functionalMode = RDFDollMaskGagFunctionalMode.Deactivated;
                CleanupFunctionalHediffs(pawn);
                return;
            }

            if (comp.controlMode == RDFDollMaskGagControlMode.ColonistControl)
            {
                RDFDollMaskGagFunctionalMode choice = ColonistChoice(pawn);
                if (comp.functionalMode != choice) comp.functionalMode = choice;
            }
            else if (comp.controlMode == RDFDollMaskGagControlMode.Automatic)
            {
                if (comp.functionalMode == RDFDollMaskGagFunctionalMode.Deactivated)
                    comp.functionalMode = RDFDollMaskGagFunctionalMode.InflatableGag;
                if (comp.lastAutomaticTick < 0) comp.lastAutomaticTick = tick;
                if (tick - comp.lastAutomaticTick >= Math.Max(250, comp.Props.automaticTicks))
                {
                    comp.functionalMode = NextAutomatic(comp.functionalMode);
                    comp.lastAutomaticTick = tick;
                }
            }

            SyncFunctionalHediff(pawn, comp);
            ApplyThrustingSexDrive(pawn, comp);
        }

        internal static Pawn RendererPawn(PawnRenderer renderer)
        {
            if (renderer == null) return null;
            if (!rendererPawnFieldResolved)
            {
                rendererPawnFieldResolved = true;
                Type type = typeof(PawnRenderer);
                while (type != null && rendererPawnField == null)
                {
                    FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                    for (int i = 0; i < fields.Length; i++)
                    {
                        if (typeof(Pawn).IsAssignableFrom(fields[i].FieldType))
                        {
                            rendererPawnField = fields[i];
                            break;
                        }
                    }
                    type = type.BaseType;
                }
            }
            if (rendererPawnField == null) return null;
            try { return rendererPawnField.GetValue(renderer) as Pawn; }
            catch { return null; }
        }

        internal static Graphic InternalViewGraphic(RDFDollMaskGagFunctionalMode mode, int frame)
        {
            string folder = mode == RDFDollMaskGagFunctionalMode.InflatableGag ? "Inflatable" :
                mode == RDFDollMaskGagFunctionalMode.ThrustingPenisGag ? "Thrusting" : "Filling";
            string path = "UI/RDFDollMaskGag/InternalView/" + folder + "/Frame" + frame.ToString("00");
            Graphic graphic;
            if (!InternalViewGraphics.TryGetValue(path, out graphic))
            {
                graphic = GraphicDatabase.Get<Graphic_Single>(path, ShaderDatabase.Transparent, Vector2.one, Color.white);
                InternalViewGraphics[path] = graphic;
            }
            return graphic;
        }

        internal static float AnimationFPS(RDFDollMaskGagFunctionalMode mode)
        {
            if (mode == RDFDollMaskGagFunctionalMode.ThrustingPenisGag) return 9f;
            if (mode == RDFDollMaskGagFunctionalMode.FillingGag) return 7f;
            return 7f;
        }

        internal static float OverlayWidth(RDFDollMaskGagFunctionalMode mode)
        {
            if (mode == RDFDollMaskGagFunctionalMode.ThrustingPenisGag) return 0.58f;
            if (mode == RDFDollMaskGagFunctionalMode.FillingGag) return 0.56f;
            return 0.60f;
        }

        internal static Vector3 OverlayOffset(RDFDollMaskGagFunctionalMode mode)
        {
            if (mode == RDFDollMaskGagFunctionalMode.ThrustingPenisGag) return new Vector3(0.63f, 0.14f, 0.56f);
            if (mode == RDFDollMaskGagFunctionalMode.FillingGag) return new Vector3(0.61f, 0.14f, 0.55f);
            return new Vector3(0.62f, 0.14f, 0.56f);
        }
    }

    [HarmonyPatch(typeof(Pawn), "GetGizmos")]
    internal static class Patch_RDFDollMaskGag_Gizmos
    {
        [HarmonyPriority(Priority.Last)]
        static void Postfix(Pawn __instance, ref IEnumerable<Gizmo> __result)
        {
            __result = Append(__result, __instance);
        }

        private static IEnumerable<Gizmo> Append(IEnumerable<Gizmo> original, Pawn pawn)
        {
            if (original != null)
                foreach (Gizmo g in original) yield return g;

            CompRDFDollMaskGagControl comp = RDFDollMaskGagUtility.Comp(pawn);
            if (comp == null) yield break;

            Command_Action control = new Command_Action();
            control.defaultLabel = "DollMask Gag control: " + RDFDollMaskGagUtility.ControlLabel(comp.controlMode);
            control.defaultDesc =
                "Player Control: the player directly selects the gag function.\n" +
                "Colonist Control: the wearer chooses from their existing RDF gag/bondage/breathplay preference score; strongly averse wearers deactivate it.\n" +
                "Automatic: cycles Inflatable Gag -> Thrusting Penis Gag -> Filling Gag. Deactivated is never part of the automatic cycle.\n\n" +
                "Current gag function: " + RDFDollMaskGagUtility.FunctionalLabel(comp.functionalMode) + ".";
            control.icon = RDFDollMaskGagUtility.ControlIcon(comp.controlMode);
            control.action = delegate { comp.CycleControlMode(); };
            yield return control;

            if (comp.controlMode == RDFDollMaskGagControlMode.PlayerControl)
            {
                Command_Action function = new Command_Action();
                function.defaultLabel = "Gag mode: " + RDFDollMaskGagUtility.FunctionalLabel(comp.functionalMode);
                function.defaultDesc =
                    "Cycle the functional mode of the worn RDF DollMask with Gag.\n" +
                    "Deactivated: normal mask and gag, no functional Hediff.\n" +
                    "Inflatable Gag: mouth gag inflates and strongly muffles speech.\n" +
                    "Thrusting Penis Gag: active internal movement, no intelligible speech; positively inclined adult pawns build RJW sexual drive faster by lowering their Sex Need.\n" +
                    "Filling Gag: internal filling state, no intelligible speech and reduced Breathing.";
                function.icon = ContentFinder<Texture2D>.Get("UI/Commands/RDFBreathplay/IntensityUp", true);
                function.action = delegate { comp.CycleFunctionalMode(); };
                yield return function;
            }

            Command_Action view = new Command_Action();
            view.defaultLabel = "Internal View: " + (comp.internalView ? "ON" : "OFF");
            view.defaultDesc = comp.internalView
                ? "The small floating 16-frame internal-view animation is enabled for active gag modes. Deactivated still displays no internal view."
                : "The floating internal-view animation is hidden. Functional Hediffs, Thoughts and control logic continue normally.";
            view.icon = ContentFinder<Texture2D>.Get(comp.internalView ? "UI/Commands/RDFBreathplay/ModeAutomatic" : "UI/Commands/RDFBreathplay/ModeStandard", true);
            view.action = delegate { comp.ToggleInternalView(); };
            yield return view;
        }
    }

    public abstract class ThoughtWorker_RDFDollMaskGagFunctionalBase : ThoughtWorker
    {
        protected abstract RDFDollMaskGagFunctionalMode FunctionalMode { get; }

        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            if (!RDFDollMaskGagUtility.IsAdult(p)) return ThoughtState.Inactive;
            CompRDFDollMaskGagControl comp = RDFDollMaskGagUtility.Comp(p);
            if (comp == null || comp.functionalMode != FunctionalMode) return ThoughtState.Inactive;
            return ThoughtState.ActiveAtStage(RDFBreathControlUtility.PreferenceBand(p));
        }
    }

    public class ThoughtWorker_RDFDollMaskGagInflatable : ThoughtWorker_RDFDollMaskGagFunctionalBase
    {
        protected override RDFDollMaskGagFunctionalMode FunctionalMode { get { return RDFDollMaskGagFunctionalMode.InflatableGag; } }
    }

    public class ThoughtWorker_RDFDollMaskGagThrusting : ThoughtWorker_RDFDollMaskGagFunctionalBase
    {
        protected override RDFDollMaskGagFunctionalMode FunctionalMode { get { return RDFDollMaskGagFunctionalMode.ThrustingPenisGag; } }
    }

    public class ThoughtWorker_RDFDollMaskGagFilling : ThoughtWorker_RDFDollMaskGagFunctionalBase
    {
        protected override RDFDollMaskGagFunctionalMode FunctionalMode { get { return RDFDollMaskGagFunctionalMode.FillingGag; } }
    }

    [HarmonyPatch]
    internal static class Patch_RDFDollMaskGag_InternalView
    {
        static MethodBase TargetMethod()
        {
            MethodInfo[] methods = typeof(PawnRenderer).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo method = methods[i];
                if (method.Name != "RenderPawnAt") continue;
                ParameterInfo[] ps = method.GetParameters();
                if (ps.Length > 0 && ps[0].ParameterType == typeof(Vector3)) return method;
            }
            return null;
        }

        [HarmonyPriority(Priority.Last)]
        static void Postfix(PawnRenderer __instance, object[] __args)
        {
            if (__args == null || __args.Length == 0 || !(__args[0] is Vector3)) return;
            Pawn pawn = RDFDollMaskGagUtility.RendererPawn(__instance);
            if (pawn == null || !pawn.Spawned || pawn.Map == null || pawn.Map != Find.CurrentMap) return;
            if (!RDFDollMaskGagUtility.IsAdult(pawn)) return;

            CompRDFDollMaskGagControl comp = RDFDollMaskGagUtility.Comp(pawn);
            if (comp == null || !comp.internalView || comp.functionalMode == RDFDollMaskGagFunctionalMode.Deactivated) return;

            float fps = Mathf.Max(1f, RDFDollMaskGagUtility.AnimationFPS(comp.functionalMode));
            int frame = Mathf.FloorToInt(Time.realtimeSinceStartup * fps) % 16;
            Graphic graphic = RDFDollMaskGagUtility.InternalViewGraphic(comp.functionalMode, frame);
            if (graphic == null || graphic.MatSingle == null || graphic.MatSingle.mainTexture == null) return;

            Vector3 drawLoc = (Vector3)__args[0];
            float width = RDFDollMaskGagUtility.OverlayWidth(comp.functionalMode);
            float textureWidth = Mathf.Max(1f, graphic.MatSingle.mainTexture.width);
            float textureHeight = Mathf.Max(1f, graphic.MatSingle.mainTexture.height);
            float height = width * textureHeight / textureWidth;
            Vector3 pos = drawLoc + RDFDollMaskGagUtility.OverlayOffset(comp.functionalMode);
            Matrix4x4 matrix = Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(width, 1f, height));
            Graphics.DrawMesh(MeshPool.plane10, matrix, graphic.MatSingle, 0);
        }
    }

    [HarmonyPatch(typeof(Pawn_ApparelTracker), "Remove")]
    internal static class Patch_RDFDollMaskGag_RemoveCleanup
    {
        static void Prefix(Apparel ap, ref Pawn __state)
        {
            __state = ap != null && ap.def != null && ap.def.defName == RDFDollMaskGagUtility.ApparelDefName ? ap.Wearer : null;
        }

        static void Postfix(Pawn __state)
        {
            if (__state != null) RDFDollMaskGagUtility.CleanupFunctionalHediffs(__state);
        }
    }
}

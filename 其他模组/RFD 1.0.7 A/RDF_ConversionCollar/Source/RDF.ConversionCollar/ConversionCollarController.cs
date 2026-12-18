using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
using UnityEngine;

namespace RDF.ConversionCollar
{
    [StaticConstructorOnStartup]
    public static class Bootstrap
    {
        static Bootstrap()
        {
            try
            {
                new Harmony("rdf.rubberdollfactory.conversioncollar.v01h2a").PatchAll();
                Log.Message("[RDF Conversion Collar] v0.1h2a runtime-cleanup loaded; TPS pass 4 render-severity cache active.");
            }
            catch (Exception ex)
            {
                Log.Error("[RDF Conversion Collar] Failed to initialize v0.1h2 controller: " + ex);
            }
        }
    }

    public static class RDFDefs
    {
        public static readonly HediffDef Dollification = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_Dollification");
        public static readonly HediffDef Horniness = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_Horniness");
        public static readonly HediffDef Brainwashing = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_Brainwashing");
        public static readonly HediffDef BrainwashingActive = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_BrainwashingActive");
        public static readonly HediffDef BrainwashingShift = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_BrainwashingShift");
        public static readonly HediffDef OwnerHoleState = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_OwnerHoleState");
        public static readonly HediffDef OnaholeAnalMachine = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_OnaholeAnalMachine");
        public static readonly HediffDef OnaholeVaginalMachine = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_OnaholeVaginalMachine");
        public static readonly HediffDef OwnerHoleOrgasmProgress = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_OwnerHoleOrgasmProgress");
        public static readonly HediffDef CollarController = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_DollCollarController");
        public static readonly HediffDef ConversionComplete = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_ConversionComplete");
        public static readonly ThingDef Collar = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_DollCollar");

        public static readonly float[] StageThresholds =
        {
            0.00f, 0.07f, 0.14f, 0.21f, 0.28f,
            0.35f, 0.42f, 0.49f, 0.56f, 0.63f,
            0.70f, 0.77f, 0.83f, 0.90f, 0.999f
        };
    }

    [HarmonyPatch(typeof(Hediff), "Severity", MethodType.Setter)]
    public static class Patch_Hediff_Severity_Dollification
    {
        public static void Postfix(Hediff __instance)
        {
            // Hediff.Severity is a global hot setter. Reject every unrelated Hediff
            // before touching pawn state; only RDF_Dollification needs this hook.
            if (__instance == null || RDFDefs.Dollification == null || __instance.def != RDFDefs.Dollification)
                return;

            Pawn pawn = __instance.pawn;
            if (pawn == null)
                return;

            try
            {
                // Render hooks share a one-tick Dollification severity cache. Invalidate
                // immediately so a same-tick stage change is visible without waiting.
                CoatingVisuals.InvalidateDollificationSeverity(pawn);
                CoatingVisuals.CaptureOriginIfNeeded(pawn);
                AnatomyProgression.ApplyForSeverity(pawn, __instance.Severity);
                CoatingVisuals.ApplySizedApparelTint(pawn, __instance.Severity);
                if (pawn.Drawer?.renderer != null)
                    pawn.Drawer.renderer.SetAllGraphicsDirty();
                PortraitUtilityRDF.Invalidate(pawn);
            }
            catch (Exception ex)
            {
                Log.ErrorOnce("[RDF Conversion Collar] Anatomy/coating progression failed: " + ex, 91304712);
            }
        }
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
    public static class Patch_Pawn_GetGizmos_RDFCollar
    {
        public static void Postfix(Pawn __instance, ref IEnumerable<Gizmo> __result)
        {
            if (__instance == null || !RDFPawnGizmoUtility.IsRDFCollarPawn(__instance))
                return;

            __result = (__result ?? Enumerable.Empty<Gizmo>()).Concat(RDFPawnGizmoUtility.GetGizmos(__instance));
        }
    }

    /// <summary>
    /// Intended player-facing RDF collar control only. Development/test actions
    /// are removed from the release candidate.
    /// </summary>
    public static class RDFPawnGizmoUtility
    {
        public static bool IsRDFCollarPawn(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null)
                return false;

            if (RDFDefs.CollarController != null && pawn.health.hediffSet.HasHediff(RDFDefs.CollarController))
                return true;

            if (RDFDefs.Dollification != null && pawn.health.hediffSet.HasHediff(RDFDefs.Dollification))
                return true;

            if (RDFDefs.ConversionComplete != null && pawn.health.hediffSet.HasHediff(RDFDefs.ConversionComplete))
                return true;

            if (RDFDefs.Collar != null && pawn.apparel != null)
                return pawn.apparel.WornApparel.Any(a => a.def == RDFDefs.Collar);

            return false;
        }

        public static IEnumerable<Gizmo> GetGizmos(Pawn pawn)
        {
            yield return new Command_Toggle
            {
                defaultLabel = "RDF: Maschinen-Overlay anzeigen",
                defaultDesc = "Blendet nur die sichtbaren Maschinen-Overlays dieser Doll ein oder aus. Das Ausblenden der Grafik stoppt weder die Maschinenwirkung noch Stimulation oder Orgasmusaufbau.",
                icon = ContentFinder<Texture2D>.Get("RDF/OwnerHole/Anal_08", true),
                isActive = () => OwnerHoleSystem.AreOverlaysVisible(pawn),
                toggleAction = delegate { OwnerHoleSystem.ToggleVisible(pawn); }
            };
        }
    }


    /// <summary>
    /// Independent late-stage head coating overlay.
    /// Important compatibility detail: this inherits PawnRenderNode (not
    /// PawnRenderNode_Head) so NL Facial Animation's AddChild interception does not
    /// treat it as the pawn's primary head. The vanilla Head worker still gives it
    /// the exact BaseHeadOffsetAt() transform.
    /// </summary>
    public class PawnRenderNode_RDFHeadCoating : PawnRenderNode
    {
        public PawnRenderNode_RDFHeadCoating(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree)
        {
        }

        public override GraphicMeshSet MeshSetFor(Pawn pawn)
        {
            if (Props.overrideMeshSize.HasValue)
                return MeshPool.GetMeshSetForSize(Props.overrideMeshSize.Value.x, Props.overrideMeshSize.Value.y);
            return HumanlikeMeshPoolUtility.GetHumanlikeHeadSetForPawn(pawn);
        }

        public override Graphic GraphicFor(Pawn pawn)
        {
            if (pawn == null || !pawn.health.hediffSet.HasHead)
                return null;

            float severity = CoatingVisuals.DollificationSeverity(pawn);
            float pct = CoatingVisuals.HeadCoatingPercent(severity);
            if (pct <= 0f)
                return null;

            Graphic source;
            if (pawn.Drawer.renderer.CurRotDrawMode == RotDrawMode.Dessicated)
                source = HeadTypeDefOf.Skull.GetGraphic(pawn, Color.white);
            else
                source = pawn.story?.headType?.GetGraphic(pawn, ColorFor(pawn));

            if (source == null)
                return null;

            CoatingVisuals.MarkHeadOverlayResolved(pawn);
            return CoatingVisuals.HeadOverlayGraphic(source, pct);
        }
    }




    /// <summary>
    /// Subtle procedural latex sheen. The underlying body/head graphic remains the
    /// actual pawn graphic; this duplicate is smaller, brighter and translucent so
    /// it reads as a soft glossy highlight rather than another opaque coating layer.
    /// </summary>
    public class PawnRenderNodeWorker_RDFBodyGloss : PawnRenderNodeWorker_Body
    {
        public override Vector3 ScaleFor(PawnRenderNode node, PawnDrawParms parms)
        {
            Vector3 s = base.ScaleFor(node, parms);
            s.x *= 0.88f;
            s.z *= 0.93f;
            return s;
        }

        public override Vector3 OffsetFor(PawnRenderNode node, PawnDrawParms parms, out Vector3 pivot)
        {
            Vector3 o = base.OffsetFor(node, parms, out pivot);
            o.x -= 0.035f;
            o.z += 0.018f;
            return o;
        }
    }

    public class PawnRenderNodeWorker_RDFHeadGloss : PawnRenderNodeWorker_Head
    {
        public override Vector3 ScaleFor(PawnRenderNode node, PawnDrawParms parms)
        {
            Vector3 s = base.ScaleFor(node, parms);
            s.x *= 0.86f;
            s.z *= 0.90f;
            return s;
        }

        public override Vector3 OffsetFor(PawnRenderNode node, PawnDrawParms parms, out Vector3 pivot)
        {
            Vector3 o = base.OffsetFor(node, parms, out pivot);
            o.x -= 0.030f;
            o.z += 0.022f;
            return o;
        }
    }

    public class PawnRenderNode_RDFBodyGloss : PawnRenderNode
    {
        public PawnRenderNode_RDFBodyGloss(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }

        public override GraphicMeshSet MeshSetFor(Pawn pawn)
        {
            if (Props.overrideMeshSize.HasValue)
                return MeshPool.GetMeshSetForSize(Props.overrideMeshSize.Value.x, Props.overrideMeshSize.Value.y);
            return HumanlikeMeshPoolUtility.GetHumanlikeBodySetForPawn(pawn);
        }

        public override Graphic GraphicFor(Pawn pawn)
        {
            if (pawn?.Drawer?.renderer == null) return null;
            float pct = CoatingVisuals.BodyCoatingPercent(CoatingVisuals.DollificationSeverity(pawn));
            if (pct <= 0.05f) return null;
            Graphic source = pawn.Drawer.renderer.BodyGraphic;
            return CoatingVisuals.GlossOverlayGraphic(source, pct, CompletionSystem.IsComplete(pawn) ? 0.19f : 0.14f);
        }
    }

    public class PawnRenderNode_RDFHeadGloss : PawnRenderNode
    {
        public PawnRenderNode_RDFHeadGloss(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }

        public override GraphicMeshSet MeshSetFor(Pawn pawn)
        {
            if (Props.overrideMeshSize.HasValue)
                return MeshPool.GetMeshSetForSize(Props.overrideMeshSize.Value.x, Props.overrideMeshSize.Value.y);
            return HumanlikeMeshPoolUtility.GetHumanlikeHeadSetForPawn(pawn);
        }

        public override Graphic GraphicFor(Pawn pawn)
        {
            if (pawn == null || !pawn.health.hediffSet.HasHead) return null;

            float pct = CoatingVisuals.HeadCoatingPercent(CoatingVisuals.DollificationSeverity(pawn));
            // Do not let the sheen float above a partially coated face.
            if (pct < 0.985f) return null;

            Graphic source = pawn.Drawer.renderer.CurRotDrawMode == RotDrawMode.Dessicated
                ? HeadTypeDefOf.Skull.GetGraphic(pawn, Color.white)
                : pawn.story?.headType?.GetGraphic(pawn, Color.white);
            return CoatingVisuals.GlossOverlayGraphic(source, 1f, CompletionSystem.IsComplete(pawn) ? 0.22f : 0.17f);
        }
    }

    public class PawnRenderNodeWorker_RDFFaceOverlay : PawnRenderNodeWorker_Head
    {
        public override MaterialPropertyBlock GetMaterialPropertyBlock(PawnRenderNode node, Material material, PawnDrawParms parms)
        {
            MaterialPropertyBlock block = node.MatPropBlock;
            block.SetColor(ShaderPropertyIDs.Color, Color.white);
            return block;
        }

        public override void PreDraw(PawnRenderNode node, Material mat, PawnDrawParms parms)
        {
            // RDF face sheets are already fully coloured. Do not inherit pawn skin tint,
            // red coating tint or an NL Facial Animation material colour.
            node.MatPropBlock.SetColor(ShaderPropertyIDs.Color, Color.white);
        }
    }

    public class PawnRenderNode_RDFFaceBlank : PawnRenderNode
    {
        public PawnRenderNode_RDFFaceBlank(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }

        public override GraphicMeshSet MeshSetFor(Pawn pawn)
        {
            if (Props.overrideMeshSize.HasValue)
                return MeshPool.GetMeshSetForSize(Props.overrideMeshSize.Value.x, Props.overrideMeshSize.Value.y);
            return HumanlikeMeshPoolUtility.GetHumanlikeHeadSetForPawn(pawn);
        }

        public override Graphic GraphicFor(Pawn pawn)
        {
            if (pawn == null || !pawn.health.hediffSet.HasHead)
                return null;

            float severity = CoatingVisuals.DollificationSeverity(pawn);
            if (CoatingVisuals.HeadCoatingPercent(severity) < 0.985f)
                return null;

            Graphic source = pawn.Drawer.renderer.CurRotDrawMode == RotDrawMode.Dessicated
                ? HeadTypeDefOf.Skull.GetGraphic(pawn, Color.white)
                : pawn.story?.headType?.GetGraphic(pawn, Color.white);
            if (source == null) return null;

            // Redraw the fully coated head above normal/NL face parts.
            return CoatingVisuals.HeadOverlayGraphic(source, 1f);
        }
    }

    public class PawnRenderNode_RDFFaceEyes : PawnRenderNode
    {
        public PawnRenderNode_RDFFaceEyes(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }

        public override GraphicMeshSet MeshSetFor(Pawn pawn)
        {
            if (Props.overrideMeshSize.HasValue)
                return MeshPool.GetMeshSetForSize(Props.overrideMeshSize.Value.x, Props.overrideMeshSize.Value.y);
            return HumanlikeMeshPoolUtility.GetHumanlikeHeadSetForPawn(pawn);
        }

        public override Graphic GraphicFor(Pawn pawn)
        {
            if (!FaceExpressionSystem.FaceVisible(pawn)) return null;
            string path = FaceExpressionSystem.EyeTexturePath(pawn);
            if (path.NullOrEmpty()) return null;
            return GraphicDatabase.Get<Graphic_Multi>(path, ShaderDatabase.Transparent, Vector2.one, Color.white, Color.white, null, null);
        }
    }

    public class PawnRenderNode_RDFFaceMouth : PawnRenderNode
    {
        public PawnRenderNode_RDFFaceMouth(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }

        public override GraphicMeshSet MeshSetFor(Pawn pawn)
        {
            if (Props.overrideMeshSize.HasValue)
                return MeshPool.GetMeshSetForSize(Props.overrideMeshSize.Value.x, Props.overrideMeshSize.Value.y);
            return HumanlikeMeshPoolUtility.GetHumanlikeHeadSetForPawn(pawn);
        }

        public override Graphic GraphicFor(Pawn pawn)
        {
            if (!FaceExpressionSystem.FaceVisible(pawn)) return null;
            string path = FaceExpressionSystem.MouthTexturePath(pawn);
            if (path.NullOrEmpty()) return null;
            return GraphicDatabase.Get<Graphic_Multi>(path, ShaderDatabase.Transparent, Vector2.one, Color.white, Color.white, null, null);
        }
    }


    [HarmonyPatch("FacialAnimation.NLFacialAnimationMasterNodeWorker", "GetFinalizedMaterial")]
    public static class Patch_NLFacialAnimationMasterNodeWorker_RDFDollFace
    {
        public static bool Prepare()
        {
            return ModsConfig.ActiveModsInLoadOrder.Any(
                m => string.Equals(m.PackageIdPlayerFacing, "Nals.FacialAnimation", StringComparison.OrdinalIgnoreCase));
        }

        public static bool Prefix(object node, object parms, ref Material __result)
        {
            PawnRenderNode renderNode = node as PawnRenderNode;
            Pawn pawn = renderNode?.tree?.pawn;
            if (!FaceExpressionSystem.SuppressNLFace(pawn))
                return true;

            // The RDF coated head owns the full face from Stage 14 onward.
            // Nulling the NL master material removes brows/lids/eyes/mouth cleanly.
            __result = null;
            return false;
        }
    }

    public static class NLFaceBridge
    {
        private static bool resolved;
        private static MethodInfo playTemporaryAnimation;

        private static void Resolve()
        {
            if (resolved) return;
            resolved = true;
            try
            {
                Type t = AccessTools.TypeByName("FacialAnimation.FacialAnimationControllerComp");
                if (t != null)
                    playTemporaryAnimation = AccessTools.Method(
                        t,
                        "PlayTemporaryAnimation",
                        new[] { typeof(Pawn), typeof(int), typeof(string[]) });
            }
            catch { }
        }

        public static void Play(Pawn pawn, string defName)
        {
            if (pawn == null || defName.NullOrEmpty()) return;
            Resolve();
            if (playTemporaryAnimation == null) return;
            try
            {
                playTemporaryAnimation.Invoke(
                    null,
                    new object[] { pawn, GenTicks.TicksGame, new[] { defName } });
            }
            catch { }
        }
    }

    public static class FaceExpressionSystem
    {
        private enum EyeExpression
        {
            Neutral,
            Sad,
            Happy,
            Closed
        }

        private enum MouthExpression
        {
            Closed,
            Normal,
            Open,
            Wide
        }

        private static MouthExpression PairedMouthForEyeOverride(int faceOverrideIndex)
        {
            switch (faceOverrideIndex)
            {
                case 0: return MouthExpression.Normal; // NEUTRAL
                case 1: return MouthExpression.Closed; // SAD
                case 2: return MouthExpression.Open;   // HAPPY
                case 3: return MouthExpression.Wide;   // CLOSED / orgasm-like test
                default: return MouthExpression.Normal;
            }
        }

        // -1 = auto, 0 neutral, 1 sad, 2 happy, 3 closed
        private static readonly Dictionary<int, int> testOverride = new Dictionary<int, int>();
        private static readonly Dictionary<int, int> mouthTestOverride = new Dictionary<int, int>();
        private static readonly Dictionary<int, int> orgasmUntilTick = new Dictionary<int, int>();
        private static readonly Dictionary<int, string> lastPortraitState = new Dictionary<int, string>();

        public static bool FaceVisible(Pawn pawn)
        {
            return pawn != null &&
                   CoatingVisuals.DollificationSeverity(pawn) >= 0.999f &&
                   pawn.health?.hediffSet?.HasHead == true;
        }

        public static bool SuppressNLFace(Pawn pawn)
        {
            return pawn != null &&
                   CoatingVisuals.DollificationSeverity(pawn) >= 0.90f &&
                   pawn.health?.hediffSet?.HasHead == true;
        }

        private static float Brainwashing(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null || RDFDefs.Brainwashing == null) return 0f;
            return pawn.health.hediffSet.GetFirstHediffOfDef(RDFDefs.Brainwashing)?.Severity ?? 0f;
        }

        private static bool NLAvailable()
        {
            return CoatingVisuals.NLFacialAnimationDetected();
        }

        private static bool MachineEffectActive(Pawn pawn)
        {
            return pawn?.health?.hediffSet != null &&
                   RDFDefs.OwnerHoleState != null &&
                   pawn.health.hediffSet.HasHediff(RDFDefs.OwnerHoleState);
        }

        private static bool OrgasmPulse(Pawn pawn)
        {
            if (pawn == null) return false;
            return orgasmUntilTick.TryGetValue(pawn.thingIDNumber, out int until) &&
                   GenTicks.TicksGame < until;
        }

        private static EyeExpression CurrentEyes(Pawn pawn, bool allowBlink)
        {
            if (pawn == null) return EyeExpression.Neutral;

            if (testOverride.TryGetValue(pawn.thingIDNumber, out int forced) && forced >= 0)
            {
                if (forced == 1) return EyeExpression.Sad;
                if (forced == 2) return EyeExpression.Happy;
                if (forced == 3) return EyeExpression.Closed;
                return EyeExpression.Neutral;
            }

            // No NL = deliberately simple fixed fallback.
            if (!NLAvailable())
                return EyeExpression.Neutral;

            if (OrgasmPulse(pawn))
                return EyeExpression.Closed;

            float bw = Brainwashing(pawn);
            EyeExpression result =
                bw < 0.55f ? EyeExpression.Sad :
                bw >= 0.75f ? EyeExpression.Happy :
                EyeExpression.Neutral;

            // Lightweight RDF blink when NL is present. This only changes the custom
            // face texture; no pawn job/animation state is touched.
            if (allowBlink && result != EyeExpression.Sad)
            {
                int phase = (GenTicks.TicksGame + pawn.thingIDNumber * 37) % 240;
                if (phase < 8)
                    result = EyeExpression.Closed;
            }

            return result;
        }

        private static MouthExpression CurrentMouth(Pawn pawn)
        {
            if (pawn == null) return MouthExpression.Normal;

            if (mouthTestOverride.TryGetValue(pawn.thingIDNumber, out int forced) && forced >= 0)
            {
                if (forced == 0) return MouthExpression.Closed;
                if (forced == 1) return MouthExpression.Normal;
                if (forced == 2) return MouthExpression.Open;
                return MouthExpression.Wide;
            }

            if (testOverride.TryGetValue(pawn.thingIDNumber, out int faceForced) && faceForced >= 0)
                return PairedMouthForEyeOverride(faceForced);

            // Preserve the previous no-NL fallback behavior.
            if (!NLAvailable()) return MouthExpression.Open;

            // Use the new supplied states meaningfully.
            if (OrgasmPulse(pawn)) return MouthExpression.Wide;
            if (MachineEffectActive(pawn)) return MouthExpression.Open;

            return MouthExpression.Normal;
        }

        public static string EyeTexturePath(Pawn pawn)
        {
            switch (CurrentEyes(pawn, true))
            {
                case EyeExpression.Sad: return "RDF/Face/EyesSad";
                case EyeExpression.Happy: return "RDF/Face/EyesHappy";
                case EyeExpression.Closed: return "RDF/Face/EyesClosed";
                default: return "RDF/Face/EyesNeutral";
            }
        }

        public static string MouthTexturePath(Pawn pawn)
        {
            switch (CurrentMouth(pawn))
            {
                case MouthExpression.Closed: return "RDF/Face/MouthClosed";
                case MouthExpression.Open: return "RDF/Face/MouthOpen";
                case MouthExpression.Wide: return "RDF/Face/MouthWide";
                default: return "RDF/Face/MouthNormal";
            }
        }

        public static void NotifyOrgasm(Pawn pawn)
        {
            if (pawn == null) return;
            orgasmUntilTick[pawn.thingIDNumber] = GenTicks.TicksGame + 180;
            PortraitUtilityRDF.Invalidate(pawn);

            // Genuine soft integration with NL: this optional FaceAnimationDef exists
            // only when Nals.FacialAnimation is loaded.
            if (NLAvailable())
                NLFaceBridge.Play(pawn, "RDF_Doll_Orgasm");
        }

        public static void Tick(Pawn pawn)
        {
            if (pawn == null || !FaceVisible(pawn))
                return;
            if (!pawn.IsHashIntervalTick(30))
                return;

            // Portraits are cached separately from the live render tree. Dirty the
            // portrait only when the meaningful expression/mouth state changed.
            string state = CurrentEyes(pawn, false).ToString() + "/" + CurrentMouth(pawn).ToString();
            int id = pawn.thingIDNumber;
            if (!lastPortraitState.TryGetValue(id, out string previous) || previous != state)
            {
                lastPortraitState[id] = state;
                PortraitUtilityRDF.Invalidate(pawn);
            }
        }

        public static void CycleTestOverride(Pawn pawn)
        {
            if (pawn == null) return;
            int current = testOverride.TryGetValue(pawn.thingIDNumber, out int v) ? v : -1;
            int next = current + 1;
            if (next > 3) next = -1;
            testOverride[pawn.thingIDNumber] = next;

            if (next < 0)
                mouthTestOverride[pawn.thingIDNumber] = -1;
            else
            {
                MouthExpression paired = PairedMouthForEyeOverride(next);
                mouthTestOverride[pawn.thingIDNumber] =
                    paired == MouthExpression.Closed ? 0 :
                    paired == MouthExpression.Normal ? 1 :
                    paired == MouthExpression.Open ? 2 : 3;
            }

            PortraitUtilityRDF.Invalidate(pawn);
            pawn.Drawer?.renderer?.SetAllGraphicsDirty();

            string label =
                next < 0 ? "AUTO" :
                next == 0 ? "NEUTRAL + NORMAL" :
                next == 1 ? "SAD + CLOSED" :
                next == 2 ? "HAPPY + OPEN" : "CLOSED + WIDE";
            Messages.Message("RDF face test override: " + label + " for " + pawn.LabelShortCap + ".", pawn, MessageTypeDefOf.NeutralEvent, false);
        }

        public static void CycleMouthTestOverride(Pawn pawn)
        {
            if (pawn == null) return;
            int current = mouthTestOverride.TryGetValue(pawn.thingIDNumber, out int v) ? v : -1;
            int next = current + 1;
            if (next > 3) next = -1;
            mouthTestOverride[pawn.thingIDNumber] = next;
            PortraitUtilityRDF.Invalidate(pawn);
            pawn.Drawer?.renderer?.SetAllGraphicsDirty();

            string label =
                next < 0 ? "AUTO" :
                next == 0 ? "CLOSED" :
                next == 1 ? "NORMAL" :
                next == 2 ? "OPEN" : "WIDE";
            Messages.Message("RDF mouth test override: " + label + " for " + pawn.LabelShortCap + ".", pawn, MessageTypeDefOf.NeutralEvent, false);
        }

        public static void Report(Pawn pawn)
        {
            if (pawn == null) return;
            string text =
                "RDF face for " + pawn.LabelShortCap +
                ": visible " + (FaceVisible(pawn) ? "YES" : "NO") +
                ", NL " + (NLAvailable() ? "YES" : "NO") +
                ", Dollification " + CoatingVisuals.DollificationSeverity(pawn).ToStringPercent("0") +
                ", Brainwashing " + Brainwashing(pawn).ToStringPercent("0") +
                ", eyes " + CurrentEyes(pawn, false) +
                ", mouth " + CurrentMouth(pawn) +
                ", orgasm pulse " + (OrgasmPulse(pawn) ? "YES" : "NO") +
                ", NL suppressed " + (SuppressNLFace(pawn) ? "YES" : "NO") +
                ", eye tex " + EyeTexturePath(pawn) +
                ", mouth tex " + MouthTexturePath(pawn) + ", paired cycle " + (testOverride.TryGetValue(pawn.thingIDNumber, out int tv) && tv >= 0 ? "YES" : "AUTO") + ".";
            Log.Message("[RDF Conversion Collar] " + text);
            Messages.Message(text, pawn, MessageTypeDefOf.NeutralEvent, false);
        }
    }

    [HarmonyPatch(typeof(PawnRenderNode_Body), nameof(PawnRenderNode_Body.GraphicFor))]
    public static class Patch_RDF_BodyCoatingGraphic
    {
        public static void Postfix(Pawn pawn, ref Graphic __result)
        {
            if (__result == null || pawn == null) return;
            float severity = CoatingVisuals.DollificationSeverity(pawn);
            float pct = CoatingVisuals.BodyCoatingPercent(severity);
            if (pct <= 0f) return;
            __result = CoatingVisuals.TintGraphic(__result, pct, false);
        }
    }

    [HarmonyPatch(typeof(PawnRenderNode_Head), nameof(PawnRenderNode_Head.GraphicFor))]
    public static class Patch_RDF_HeadCoatingGraphic
    {
        public static void Postfix(Pawn pawn, ref Graphic __result)
        {
            if (__result == null || pawn == null) return;
            float severity = CoatingVisuals.DollificationSeverity(pawn);
            float pct = CoatingVisuals.HeadCoatingPercent(severity);
            if (pct <= 0f) return;
            __result = CoatingVisuals.TintGraphic(__result, pct, false);
        }
    }

    [HarmonyPatch(typeof(PawnRenderNode_Hair), nameof(PawnRenderNode_Hair.GraphicFor))]
    public static class Patch_RDF_HairFadeGraphic
    {
        public static void Postfix(Pawn pawn, ref Graphic __result)
        {
            if (__result == null || pawn == null) return;
            float severity = CoatingVisuals.DollificationSeverity(pawn);
            float pct = CoatingVisuals.HeadCoatingPercent(severity);
            if (pct <= 0f) return;
            if (pct >= 0.985f)
            {
                __result = null;
                return;
            }
            __result = CoatingVisuals.FadeGraphic(__result, 1f - pct);
        }
    }


    public static class PortraitUtilityRDF
    {
        public static void Invalidate(Pawn pawn)
        {
            if (pawn == null) return;
            try { PortraitsCache.SetDirty(pawn); } catch { }
            try { Find.ColonistBar?.MarkColonistsDirty(); } catch { }
        }
    }



    /// <summary>
    /// Native replacement for the two duplicate EBSG periodic comps that were on
    /// RDF_DollCollarController. It runs only once per 6000 ticks per pawn and
    /// preserves the original gross progression rates exactly:
    /// Horniness +0.06 / 6000 ticks = +0.60/day;
    /// Dollification +0.025 / 6000 ticks = +0.25/day.
    /// </summary>
    public static class CollarProgressionSystem
    {
        public static void Tick(Pawn pawn)
        {
            if (pawn == null || pawn.Destroyed || pawn.Dead || !pawn.IsHashIntervalTick(6000))
                return;
            if (pawn.RaceProps?.Humanlike != true || pawn.health?.hediffSet == null || RDFDefs.CollarController == null)
                return;
            if (!pawn.health.hediffSet.HasHediff(RDFDefs.CollarController))
                return;

            // Extra guard: progression only occurs while the RDF collar is physically worn.
            if (RDFDefs.Collar != null)
            {
                bool wearingCollar = false;
                List<Apparel> worn = pawn.apparel?.WornApparel;
                if (worn != null)
                {
                    for (int i = 0; i < worn.Count; i++)
                    {
                        if (worn[i]?.def == RDFDefs.Collar)
                        {
                            wearingCollar = true;
                            break;
                        }
                    }
                }
                if (!wearingCollar) return;
            }

            AddSeverity(pawn, RDFDefs.Horniness, 0.06f);
            AddSeverity(pawn, RDFDefs.Dollification, 0.025f);
        }

        private static void AddSeverity(Pawn pawn, HediffDef def, float amount)
        {
            if (def == null || amount <= 0f) return;
            Hediff hediff = pawn.health.hediffSet.GetFirstHediffOfDef(def);
            if (hediff == null)
            {
                hediff = HediffMaker.MakeHediff(def, pawn);
                pawn.health.AddHediff(hediff);
            }
            hediff.Severity = Mathf.Clamp01(hediff.Severity + amount);
        }
    }

    public static class CompletionSystem
    {
        private const int CompletedIntegrityIntervalTicks = 2500;
        private static readonly Dictionary<int, int> nextCompletedIntegrityTick = new Dictionary<int, int>();

        private static Type rjwCompType;
        private static Type rjwOrientationType;
        private static FieldInfo rjwOrientationField;
        private static FieldInfo rjwNextHookupTickField;
        private static bool rjwResolved;

        public static bool IsComplete(Pawn pawn)
        {
            return pawn?.health?.hediffSet != null &&
                   RDFDefs.ConversionComplete != null &&
                   pawn.health.hediffSet.HasHediff(RDFDefs.ConversionComplete);
        }

        // Fast coarse gate for the global runtime dispatcher. Most humanlike pawns
        // have no RDF conversion state at all; one linear Hediff pass is cheaper
        // than several GetFirstHediffOfDef/HasHediff calls every 60 ticks.
        public static bool HasAnyConversionState(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null) return false;
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                HediffDef def = hediffs[i]?.def;
                if (def == null) continue;
                if (def == RDFDefs.Horniness ||
                    def == RDFDefs.Dollification ||
                    def == RDFDefs.Brainwashing ||
                    def == RDFDefs.ConversionComplete ||
                    def == RDFDefs.CollarController)
                    return true;
            }
            return false;
        }

        private static float Severity(Pawn pawn, HediffDef def)
        {
            if (pawn?.health?.hediffSet == null || def == null) return 0f;
            return pawn.health.hediffSet.GetFirstHediffOfDef(def)?.Severity ?? 0f;
        }

        private static bool AllThreeComplete(Pawn pawn)
        {
            return Severity(pawn, RDFDefs.Horniness) >= 0.999f &&
                   Severity(pawn, RDFDefs.Dollification) >= 0.999f &&
                   Severity(pawn, RDFDefs.Brainwashing) >= 0.999f;
        }

        private static bool EnsureHediff(Pawn pawn, HediffDef def, float severity = 1f)
        {
            if (pawn?.health?.hediffSet == null || def == null) return false;

            bool changed = false;
            Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(def);
            if (h == null)
            {
                h = HediffMaker.MakeHediff(def, pawn);
                pawn.health.AddHediff(h);
                changed = true;
            }

            if (severity > 0f)
            {
                float target = Mathf.Clamp01(severity);
                if (Mathf.Abs(h.Severity - target) > 0.0001f)
                {
                    h.Severity = target;
                    changed = true;
                }
            }

            return changed;
        }

        private static void ScheduleNextCompletedIntegrityCheck(Pawn pawn)
        {
            if (pawn == null) return;
            int stagger = Math.Abs(pawn.thingIDNumber % 251);
            nextCompletedIntegrityTick[pawn.thingIDNumber] = GenTicks.TicksGame + CompletedIntegrityIntervalTicks + stagger;
        }

        private static bool CompletedIntegrityCheckDue(Pawn pawn)
        {
            if (pawn == null) return false;

            int id = pawn.thingIDNumber;
            int now = GenTicks.TicksGame;
            if (nextCompletedIntegrityTick.TryGetValue(id, out int next) && now < next)
                return false;

            ScheduleNextCompletedIntegrityCheck(pawn);
            return true;
        }

        public static void TryCompleteNow(Pawn pawn)
        {
            if (pawn == null || pawn.RaceProps?.Humanlike != true || pawn.health?.hediffSet == null)
                return;

            bool complete = IsComplete(pawn);
            if (!complete)
            {
                if (!AllThreeComplete(pawn))
                    return;

                EnsureHediff(pawn, RDFDefs.ConversionComplete, 1f);
                ApplyPermanentFinalState(pawn, firstCompletion: true);
                ScheduleNextCompletedIntegrityCheck(pawn);
                return;
            }

            // Completed dolls stay permanent, but the expensive integrity work no
            // longer runs in the 60-tick progression path. A staggered check roughly
            // once per in-game hour is enough to repair external/modded interference.
            if (CompletedIntegrityCheckDue(pawn))
                ApplyPermanentFinalState(pawn, firstCompletion: false);
        }

        public static void Tick(Pawn pawn)
        {
            if (pawn == null || pawn.Destroyed || pawn.Dead || pawn.RaceProps?.Humanlike != true || pawn.health?.hediffSet == null)
            {
                if (pawn != null)
                    nextCompletedIntegrityTick.Remove(pawn.thingIDNumber);
                return;
            }

            if (!pawn.IsHashIntervalTick(60))
                return;

            TryCompleteNow(pawn);
        }

        private static void ApplyPermanentFinalState(Pawn pawn, bool firstCompletion)
        {
            // Completion is irreversible. Crucially, do not rewrite already-correct
            // severities: Dollification's Severity setter invalidates render state.
            EnsureHediff(pawn, RDFDefs.Horniness, 1f);
            bool dollificationChanged = EnsureHediff(pawn, RDFDefs.Dollification, 1f);
            EnsureHediff(pawn, RDFDefs.Brainwashing, 1f);
            bool completionChanged = EnsureHediff(pawn, RDFDefs.ConversionComplete, 1f);

            // Actual RimWorld sterilization Hediff in addition to the stat factor.
            try
            {
                if (HediffDefOf.Sterilized != null && !pawn.health.hediffSet.HasHediff(HediffDefOf.Sterilized))
                    pawn.health.AddHediff(HediffMaker.MakeHediff(HediffDefOf.Sterilized, pawn));
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[RDF Conversion Collar] Could not apply Sterilized Hediff: " + ex.Message, 91304731);
            }

            ApplyPermanentTraits(pawn);
            ApplyRJWBisexualOrientation(pawn);

            // Completion slightly changes the RDF gloss, while Dollification changes
            // the coating itself. Only dirty render/portrait caches for those cases.
            // (The Dollification Severity hook may already dirty them; one extra pass
            // only occurs during a real repair, never during a healthy integrity check.)
            if (firstCompletion || completionChanged || dollificationChanged)
            {
                pawn.Drawer?.renderer?.SetAllGraphicsDirty();
                PortraitUtilityRDF.Invalidate(pawn);
            }

            if (firstCompletion)
            {
                Messages.Message(
                    pawn.LabelShortCap + " has reached permanent RDF completion: perfect doll state locked.",
                    pawn,
                    MessageTypeDefOf.PositiveEvent,
                    false);
                Log.Message("[RDF Conversion Collar] Permanent completion reached for " + pawn.LabelShortCap + ".");
            }
        }

        private static void RemoveTraitByDef(Pawn pawn, TraitDef def)
        {
            if (pawn?.story?.traits == null || def == null) return;
            List<Trait> matches = pawn.story.traits.allTraits.Where(t => t != null && t.def == def).ToList();
            foreach (Trait t in matches)
            {
                try { pawn.story.traits.RemoveTrait(t, unsuppressConflicts: true); }
                catch { }
            }
        }

        private static void RemoveTraitByName(Pawn pawn, string defName)
        {
            TraitDef def = DefDatabase<TraitDef>.GetNamedSilentFail(defName);
            RemoveTraitByDef(pawn, def);
        }

        private static void EnsureTrait(Pawn pawn, TraitDef def)
        {
            if (pawn?.story?.traits == null || def == null) return;
            if (pawn.story.traits.HasTrait(def)) return;
            try { pawn.story.traits.GainTrait(new Trait(def, 0)); }
            catch (Exception ex)
            {
                Log.WarningOnce("[RDF Conversion Collar] Could not add trait " + def.defName + ": " + ex.Message, def.shortHash + 91304732);
            }
        }

        private static void ApplyPermanentTraits(Pawn pawn)
        {
            if (pawn?.story?.traits == null) return;

            // The final Doll is explicitly bisexual. Remove the vanilla traits that
            // would contradict that state, then add the actual Bisexual trait.
            RemoveTraitByDef(pawn, TraitDefOf.Asexual);
            RemoveTraitByDef(pawn, TraitDefOf.Gay);
            EnsureTrait(pawn, TraitDefOf.Bisexual);

            // RJW Nymphomaniac is the real "hypersexual" trait. Its own RJW
            // ThinkTree makes player nymphs actively seek sex / join available
            // adult-valid partners. Remove its explicit dislike conflicts first.
            TraitDef nymph = DefDatabase<TraitDef>.GetNamedSilentFail("Nymphomaniac");
            if (nymph != null)
            {
                RemoveTraitByName(pawn, "DislikesMen");
                RemoveTraitByName(pawn, "DislikesWomen");
                EnsureTrait(pawn, nymph);
            }
        }

        private static void ResolveRJW()
        {
            if (rjwResolved) return;
            rjwResolved = true;
            rjwCompType = AccessTools.TypeByName("rjw.CompRJW");
            rjwOrientationType = AccessTools.TypeByName("rjw.Orientation");
            if (rjwCompType != null)
            {
                rjwOrientationField = AccessTools.Field(rjwCompType, "orientation");
                rjwNextHookupTickField = AccessTools.Field(rjwCompType, "NextHookupTick");
            }
        }

        private static void ApplyRJWBisexualOrientation(Pawn pawn)
        {
            ResolveRJW();
            if (rjwCompType == null || rjwOrientationType == null || pawn?.AllComps == null || rjwOrientationField == null)
                return;

            ThingComp comp = pawn.AllComps.FirstOrDefault(c => c != null && rjwCompType.IsInstanceOfType(c));
            if (comp == null) return;

            try
            {
                object bisexual = Enum.Parse(rjwOrientationType, "Bisexual");
                object current = rjwOrientationField.GetValue(comp);
                if (Equals(current, bisexual))
                    return;

                rjwOrientationField.SetValue(comp, bisexual);

                // Only wake RJW's hookup logic when orientation was actually repaired.
                if (rjwNextHookupTickField != null)
                    rjwNextHookupTickField.SetValue(comp, GenTicks.TicksGame);
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[RDF Conversion Collar] RJW bisexual orientation bridge failed: " + ex.Message, 91304733);
            }
        }

        public static void Report(Pawn pawn)
        {
            if (pawn == null) return;
            bool nymph = false;
            TraitDef nymphDef = DefDatabase<TraitDef>.GetNamedSilentFail("Nymphomaniac");
            if (nymphDef != null && pawn.story?.traits != null)
                nymph = pawn.story.traits.HasTrait(nymphDef);

            bool bisexual = pawn.story?.traits != null && pawn.story.traits.HasTrait(TraitDefOf.Bisexual);
            string text =
                "RDF completion for " + pawn.LabelShortCap +
                ": permanent " + (IsComplete(pawn) ? "YES" : "NO") +
                ", Horniness " + Severity(pawn, RDFDefs.Horniness).ToStringPercent("0") +
                ", Dollification " + Severity(pawn, RDFDefs.Dollification).ToStringPercent("0") +
                ", Brainwashing " + Severity(pawn, RDFDefs.Brainwashing).ToStringPercent("0") +
                ", Hypersexual/Nymphomaniac " + (nymph ? "YES" : "NO") +
                ", Bisexual trait " + (bisexual ? "YES" : "NO") +
                ", Sterilized " + (HediffDefOf.Sterilized != null && pawn.health.hediffSet.HasHediff(HediffDefOf.Sterilized) ? "YES" : "NO") +
                ", SearchBoost [" + PerfectDollSearchBoost.Status(pawn) + "].";
            Log.Message("[RDF Conversion Collar] " + text);
            Messages.Message(text, pawn, MessageTypeDefOf.NeutralEvent, false);
        }
    }



    /// <summary>
    /// Extra Perfect Doll search cadence.
    ///
    /// This deliberately does NOT reimplement RJW partner selection or sex jobs.
    /// It periodically re-invokes RJW's own JobGiver_JoinInBed for permanently
    /// completed adult player Dolls. RJW therefore remains responsible for:
    /// - hookup settings
    /// - readiness / horniness checks
    /// - valid adult partner selection
    /// - reachability / bed checks
    /// - the actual casual-sex JobDef
    ///
    /// The boost only shortens the time between opportunities for the final Doll.
    /// </summary>
    public static class PerfectDollSearchBoost
    {
        private const int ScanIntervalTicks = 300; // ~5 real-time seconds at normal tick rate.

        private static readonly Dictionary<int, int> nextScanTick = new Dictionary<int, int>();

        private static bool resolved;
        private static Type joinInBedType;
        private static MethodInfo tryGiveJobMethod;
        private static object joinInBedInstance;

        private static Type rjwCompType;
        private static FieldInfo rjwNextHookupTickField;

        private static int attempts;
        private static int jobsStarted;

        private static void ResolveRJW()
        {
            if (resolved) return;
            resolved = true;

            joinInBedType = AccessTools.TypeByName("rjw.JobGiver_JoinInBed");
            if (joinInBedType != null)
            {
                tryGiveJobMethod = AccessTools.Method(joinInBedType, "TryGiveJob", new[] { typeof(Pawn) });
                try
                {
                    joinInBedInstance = Activator.CreateInstance(joinInBedType);
                }
                catch
                {
                    joinInBedInstance = null;
                }
            }

            rjwCompType = AccessTools.TypeByName("rjw.CompRJW");
            if (rjwCompType != null)
                rjwNextHookupTickField = AccessTools.Field(rjwCompType, "NextHookupTick");
        }

        private static bool Eligible(Pawn pawn)
        {
            if (pawn == null || pawn.Destroyed || pawn.Dead || pawn.Map == null)
                return false;

            if (!CompletionSystem.IsComplete(pawn))
                return false;

            // Search boost is for adult player-controlled pawns of any race.
            // RJW's own partner finder performs the partner-side validity checks.
            if (!pawn.DevelopmentalStage.Adult() ||
                pawn.Faction != Faction.OfPlayer)
                return false;

            if (pawn.Drafted || pawn.Downed || pawn.InMentalState)
                return false;

            // RJW JoinInBed itself only proceeds from idle / LayDown.
            // Respect that instead of stealing normal jobs.
            if (pawn.CurJob != null && pawn.CurJob.def != JobDefOf.LayDown)
                return false;

            return true;
        }

        private static void ResetRJWHookupCooldown(Pawn pawn)
        {
            ResolveRJW();
            if (rjwCompType == null || rjwNextHookupTickField == null || pawn?.AllComps == null)
                return;

            ThingComp comp = pawn.AllComps.FirstOrDefault(c => c != null && rjwCompType.IsInstanceOfType(c));
            if (comp == null)
                return;

            try
            {
                rjwNextHookupTickField.SetValue(comp, GenTicks.TicksGame);
            }
            catch
            {
            }
        }

        private static Job TryGetRJWHookupJob(Pawn pawn)
        {
            ResolveRJW();
            if (joinInBedType == null || tryGiveJobMethod == null || joinInBedInstance == null)
                return null;

            try
            {
                return tryGiveJobMethod.Invoke(joinInBedInstance, new object[] { pawn }) as Job;
            }
            catch (TargetInvocationException tie)
            {
                Exception inner = tie.InnerException ?? tie;
                Log.WarningOnce("[RDF Conversion Collar] RJW JoinInBed invocation failed: " + inner.Message, 91304735);
                return null;
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[RDF Conversion Collar] RJW JoinInBed bridge failed: " + ex.Message, 91304736);
                return null;
            }
        }

        private static bool TrySearch(Pawn pawn, bool forced)
        {
            if (!Eligible(pawn))
                return false;

            ResolveRJW();
            if (joinInBedType == null || tryGiveJobMethod == null)
                return false;

            attempts++;

            // Perfect Dolls are allowed to reconsider hookup availability much sooner
            // than ordinary pawns, while RJW still decides if a hookup is actually valid.
            ResetRJWHookupCooldown(pawn);

            Job job = TryGetRJWHookupJob(pawn);
            if (job == null)
                return false;

            try
            {
                // JoinInBed may already have interrupted LayDown internally. Start the
                // returned RJW job directly, without replacing unrelated active work.
                pawn.jobs.StartJob(
                    job,
                    JobCondition.InterruptOptional,
                    null,
                    resumeCurJobAfterwards: false,
                    cancelBusyStances: true);

                jobsStarted++;
                if (forced)
                {
                    Messages.Message(
                        "Perfect Doll Search Boost found an RJW-valid partner/job for " + pawn.LabelShortCap + ".",
                        pawn,
                        MessageTypeDefOf.PositiveEvent,
                        false);
                }
                return true;
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[RDF Conversion Collar] Could not start boosted RJW hookup job: " + ex.Message, 91304737);
                return false;
            }
        }

        public static void Tick(Pawn pawn)
        {
            if (pawn == null || !CompletionSystem.IsComplete(pawn))
                return;

            int id = pawn.thingIDNumber;
            int now = GenTicks.TicksGame;

            if (nextScanTick.TryGetValue(id, out int next) && now < next)
                return;

            // Stagger naturally between pawns while still checking much more often
            // than ordinary RJW hookup timing.
            nextScanTick[id] = now + ScanIntervalTicks + (Math.Abs(id) % 91);

            TrySearch(pawn, forced: false);
        }

        public static void ForceCheck(Pawn pawn)
        {
            if (pawn == null)
                return;

            nextScanTick[pawn.thingIDNumber] = GenTicks.TicksGame + ScanIntervalTicks;

            if (!CompletionSystem.IsComplete(pawn))
            {
                Messages.Message(
                    "Perfect Doll Search Boost requires RDF_ConversionComplete.",
                    pawn,
                    MessageTypeDefOf.RejectInput,
                    false);
                return;
            }

            ResolveRJW();
            if (joinInBedType == null || tryGiveJobMethod == null)
            {
                Messages.Message(
                    "Perfect Doll Search Boost: RJW JobGiver_JoinInBed not found.",
                    pawn,
                    MessageTypeDefOf.RejectInput,
                    false);
                return;
            }

            bool started = TrySearch(pawn, forced: true);
            if (!started)
            {
                Messages.Message(
                    "Perfect Doll Search Boost checked now, but RJW did not return a valid hookup job.",
                    pawn,
                    MessageTypeDefOf.NeutralEvent,
                    false);
            }
        }

        public static string Status(Pawn pawn)
        {
            ResolveRJW();

            string nextText = "n/a";
            if (pawn != null && nextScanTick.TryGetValue(pawn.thingIDNumber, out int next))
                nextText = Math.Max(0, next - GenTicks.TicksGame) + " ticks";

            return
                "RJW bridge " + (joinInBedType != null && tryGiveJobMethod != null ? "YES" : "NO") +
                ", eligible " + (Eligible(pawn) ? "YES" : "NO") +
                ", next scan " + nextText +
                ", attempts " + attempts +
                ", jobs started " + jobsStarted;
        }
    }


    public static class GearBlockSystem
    {
        public static bool IsBlocked(Pawn pawn)
        {
            if (pawn == null || pawn.RaceProps?.Humanlike != true)
                return false;

            // Active collar itself is the primary blocker.
            if (RDFDefs.Collar != null && pawn.apparel != null &&
                pawn.apparel.WornApparel.Any(a => a != null && a.def == RDFDefs.Collar))
                return true;

            // Comp/CauseHediff controller is a second reliable active-collar signal.
            if (RDFDefs.CollarController != null && pawn.health?.hediffSet != null &&
                pawn.health.hediffSet.HasHediff(RDFDefs.CollarController))
                return true;

            // Only the irreversible 100/100/100 completion state remains blocked
            // after the collar/controller itself is gone.
            if (CompletionSystem.IsComplete(pawn))
                return true;

            return false;
        }

        public static bool ApparelAllowed(Pawn pawn, Apparel apparel)
        {
            if (!IsBlocked(pawn))
                return true;
            return apparel != null && RDFDefs.Collar != null && apparel.def == RDFDefs.Collar;
        }

        public static void Enforce(Pawn pawn)
        {
            if (pawn == null || !IsBlocked(pawn))
                return;
            if (!pawn.IsHashIntervalTick(30))
                return;

            bool changed = false;

            // Remove any non-RDF apparel that another mod managed to inject.
            if (pawn.apparel != null)
            {
                List<Apparel> rogueApparel = pawn.apparel.WornApparel
                    .Where(a => a != null && (RDFDefs.Collar == null || a.def != RDFDefs.Collar))
                    .ToList();

                foreach (Apparel ap in rogueApparel)
                {
                    try
                    {
                        if (pawn.Spawned && pawn.MapHeld != null)
                        {
                            Apparel dropped;
                            if (pawn.apparel.TryDrop(ap, out dropped, pawn.PositionHeld, forbid: false))
                                changed = true;
                        }
                        else if (pawn.inventory != null)
                        {
                            if (pawn.apparel.TryMoveToInventory(ap))
                                changed = true;
                        }
                        else
                        {
                            pawn.apparel.Remove(ap);
                            changed = true;
                        }
                    }
                    catch (Exception ex)
                    {
                        Log.WarningOnce("[RDF Conversion Collar] Could not remove blocked apparel " + ap + ": " + ex.Message, 91304721);
                    }
                }
            }

            // Remove all normal equipment/weapons while blocked.
            if (pawn.equipment != null && pawn.equipment.AllEquipmentListForReading.Count > 0)
            {
                List<ThingWithComps> rogueEquipment = pawn.equipment.AllEquipmentListForReading.ToList();
                foreach (ThingWithComps eq in rogueEquipment)
                {
                    try
                    {
                        if (pawn.Spawned && pawn.MapHeld != null)
                        {
                            ThingWithComps dropped;
                            if (pawn.equipment.TryDropEquipment(eq, out dropped, pawn.PositionHeld, forbid: false))
                                changed = true;
                        }
                        else
                        {
                            pawn.equipment.Remove(eq);
                            if (pawn.inventory != null)
                                pawn.inventory.innerContainer.TryAdd(eq);
                            changed = true;
                        }
                    }
                    catch (Exception ex)
                    {
                        Log.WarningOnce("[RDF Conversion Collar] Could not remove blocked equipment " + eq + ": " + ex.Message, 91304722);
                    }
                }
            }

            if (changed)
                PortraitUtilityRDF.Invalidate(pawn);
        }
    }

    [HarmonyPatch(typeof(Apparel), nameof(Apparel.PawnCanWear))]
    public static class Patch_Apparel_PawnCanWear_RDFGearBlock
    {
        public static bool Prefix(Apparel __instance, Pawn pawn, ref bool __result)
        {
            if (GearBlockSystem.ApparelAllowed(pawn, __instance))
                return true;

            __result = false;
            return false;
        }
    }

    [HarmonyPatch(typeof(Pawn_ApparelTracker), nameof(Pawn_ApparelTracker.Wear))]
    public static class Patch_Pawn_ApparelTracker_Wear_RDFGearBlock
    {
        public static bool Prefix(Pawn_ApparelTracker __instance, Apparel newApparel)
        {
            Pawn pawn = __instance?.pawn;
            return GearBlockSystem.ApparelAllowed(pawn, newApparel);
        }
    }

    [HarmonyPatch(typeof(Pawn_EquipmentTracker), nameof(Pawn_EquipmentTracker.AddEquipment))]
    public static class Patch_Pawn_EquipmentTracker_AddEquipment_RDFGearBlock
    {
        public static bool Prefix(Pawn_EquipmentTracker __instance, ThingWithComps newEq)
        {
            Pawn pawn = __instance?.pawn;
            return !GearBlockSystem.IsBlocked(pawn);
        }
    }

    [HarmonyPatch(typeof(Pawn), "Tick")]
    public static class Patch_Pawn_Tick_RDFOnahole
    {
        public static void Postfix(Pawn __instance)
        {
            // TPS pass: keep the existing gameplay cadence, but do not dispatch six
            // conversion systems on every single Pawn tick. All current systems are
            // humanlike-only and already use these same hash intervals internally.
            if (__instance == null || __instance.Destroyed || __instance.Dead ||
                __instance.RaceProps?.Humanlike != true)
                return;

            if (__instance.IsHashIntervalTick(8))
            {
                try { OwnerHoleSystem.Tick(__instance); }
                catch (Exception ex) { Log.ErrorOnce("[RDF Conversion Collar] Onahole tick failed: " + ex, 91304715); }
            }

            if (__instance.IsHashIntervalTick(30))
            {
                try { GearBlockSystem.Enforce(__instance); }
                catch (Exception ex) { Log.ErrorOnce("[RDF Conversion Collar] Gear-block enforcement failed: " + ex, 91304723); }

                try { FaceExpressionSystem.Tick(__instance); }
                catch (Exception ex) { Log.ErrorOnce("[RDF Conversion Collar] Face-expression tick failed: " + ex, 91304724); }
            }

            if (__instance.IsHashIntervalTick(60) && CompletionSystem.HasAnyConversionState(__instance))
            {
                try { CompletionSystem.Tick(__instance); }
                catch (Exception ex) { Log.ErrorOnce("[RDF Conversion Collar] Completion-state tick failed: " + ex, 91304730); }

                // The boost has its own ~300-tick per-pawn scheduler. Calling it every
                // 60 ticks is sufficient to service that scheduler while removing a
                // per-tick completion-Hediff lookup for every pawn.
                try { PerfectDollSearchBoost.Tick(__instance); }
                catch (Exception ex) { Log.ErrorOnce("[RDF Conversion Collar] Perfect Doll Search Boost failed: " + ex, 91304734); }
            }

            if (__instance.IsHashIntervalTick(6000))
            {
                try { CollarProgressionSystem.Tick(__instance); }
                catch (Exception ex) { Log.ErrorOnce("[RDF Conversion Collar] Collar progression tick failed: " + ex, 91304735); }
            }
        }
    }

    public class ThoughtWorker_RDFOwnerHole : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            if (p?.health?.hediffSet == null || RDFDefs.OwnerHoleState == null)
                return ThoughtState.Inactive;
            Hediff state = p.health.hediffSet.GetFirstHediffOfDef(RDFDefs.OwnerHoleState);
            if (state == null) return ThoughtState.Inactive;
            float bw = 0f;
            Hediff bh = RDFDefs.Brainwashing == null ? null : p.health.hediffSet.GetFirstHediffOfDef(RDFDefs.Brainwashing);
            if (bh != null) bw = bh.Severity;
            if (bw >= 0.999f && state.Severity >= 0.90f) return ThoughtState.ActiveAtStage(2);
            if (state.Severity >= 0.90f) return ThoughtState.ActiveAtStage(1);
            return ThoughtState.ActiveAtStage(0);
        }
    }

    public static class OwnerHoleSystem
    {
        private static readonly Dictionary<int, bool> visibleByPawn = new Dictionary<int, bool>();
        private static readonly ThingDef[] analFrames = new ThingDef[16];
        private static readonly ThingDef[] vaginalFrames = new ThingDef[16];
        private static bool defsResolved;
        private static readonly string[] SexNeedCandidates = { "Sex", "SexNeed", "RJW_SexNeed", "Need_Sex" };

        public static bool AreOverlaysVisible(Pawn pawn)
        {
            if (pawn == null) return true;
            return !visibleByPawn.TryGetValue(pawn.thingIDNumber, out bool v) || v;
        }

        public static void ToggleVisible(Pawn pawn)
        {
            if (pawn == null) return;
            bool v = !AreOverlaysVisible(pawn);
            visibleByPawn[pawn.thingIDNumber] = v;
            Messages.Message("RDF Onahole overlays " + (v ? "visible" : "hidden") + " for " + pawn.LabelShortCap + ".", pawn, MessageTypeDefOf.NeutralEvent, false);
        }

        private static void ResolveDefs()
        {
            if (defsResolved) return;
            defsResolved = true;
            for (int i=0;i<16;i++)
            {
                analFrames[i] = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_OH_Anal_" + i.ToString("00") + "_Frame");
                vaginalFrames[i] = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_OH_Vaginal_" + i.ToString("00") + "_Frame");
            }
        }

        public static void Tick(Pawn pawn)
        {
            if (pawn == null || pawn.Destroyed || pawn.Dead || pawn.RaceProps?.Humanlike != true || pawn.health?.hediffSet == null)
                return;
            if (!pawn.IsHashIntervalTick(8)) return;

            float d = CoatingVisuals.DollificationSeverity(pawn);
            if (d < 0.70f)
            {
                RemoveState(pawn);
                RemoveMachineHediffs(pawn);
                RemoveOrgasmProgress(pawn);
                return;
            }

            // Keep the progress carrier through intermittent OFF pulses, but only
            // increase it while the machines are actually active.
            EnsureOrgasmProgress(pawn);

            bool permanent = d >= 0.90f;
            bool active = permanent || IntermittentActive(pawn);
            if (!active)
            {
                RemoveState(pawn);
                RemoveMachineHediffs(pawn);
                return;
            }

            EnsureState(pawn, permanent ? 1f : 0.35f);
            int activeMachines = SyncMachineHediffs(pawn);

            // Native Onahole HediffComp_SexMachines uses orgasmTick 5~10 every 60 ticks
            // for EACH active machine. Mirror that cadence here without requiring
            // JobDriver_BeOnahole, because RDF Dolls remain mobile.
            if (pawn.IsHashIntervalTick(60) && activeMachines > 0)
                AdvanceOrgasmProgress(pawn, activeMachines);

            if (AreOverlaysVisible(pawn) && pawn.Spawned && pawn.Map != null)
                DrawOriginalOnaholeFrames(pawn);
        }

        private static bool IntermittentActive(Pawn pawn)
        {
            int block = Find.TickManager.TicksGame / 180 + pawn.thingIDNumber;
            return (block % 3) != 0;
        }

        private static int Frame(Pawn pawn)
        {
            return (Find.TickManager.TicksGame / 4 + pawn.thingIDNumber) % 16;
        }

        private static void DrawOriginalOnaholeFrames(Pawn pawn)
        {
            ResolveDefs();
            int f = Frame(pawn);
            ThingDef a = analFrames[f];
            ThingDef v = vaginalFrames[f];
            bool analActive = RDFDefs.OnaholeAnalMachine != null && pawn.health.hediffSet.HasHediff(RDFDefs.OnaholeAnalMachine);
            bool vaginalActive = RDFDefs.OnaholeVaginalMachine != null && pawn.health.hediffSet.HasHediff(RDFDefs.OnaholeVaginalMachine);
            if (analActive && a != null)
                MoteMaker.MakeAttachedOverlay(pawn, a, new Vector3(-0.58f, 0f, -0.02f), 0.72f, 0.10f);
            if (vaginalActive && v != null)
                MoteMaker.MakeAttachedOverlay(pawn, v, new Vector3(0.58f, 0f, -0.02f), 0.72f, 0.10f);
        }

        private static void EnsureState(Pawn pawn, float severity)
        {
            if (RDFDefs.OwnerHoleState == null) return;
            Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(RDFDefs.OwnerHoleState);
            if (h == null)
            {
                h = HediffMaker.MakeHediff(RDFDefs.OwnerHoleState, pawn);
                pawn.health.AddHediff(h);
            }
            h.Severity = severity;
        }

        private static void RemoveState(Pawn pawn)
        {
            RemoveHediffDef(pawn, RDFDefs.OwnerHoleState);
        }

        private const float OrgasmUnitsTarget = 240f;

        private static BodyPartRecord FindBodyPart(Pawn pawn, string defName)
        {
            List<BodyPartRecord> parts = pawn?.RaceProps?.body?.AllParts;
            if (parts == null) return null;
            for (int i = 0; i < parts.Count; i++)
            {
                BodyPartRecord part = parts[i];
                if (part?.def != null && string.Equals(part.def.defName, defName, StringComparison.OrdinalIgnoreCase))
                    return part;
            }
            return null;
        }

        private static Hediff EnsurePartHediff(Pawn pawn, HediffDef def, BodyPartRecord part)
        {
            if (pawn?.health?.hediffSet == null || def == null || part == null) return null;
            Hediff existing = pawn.health.hediffSet.hediffs.FirstOrDefault(h => h.def == def && h.Part == part);
            if (existing != null) return existing;
            Hediff h = HediffMaker.MakeHediff(def, pawn, part);
            pawn.health.AddHediff(h, part);
            PortraitUtilityRDF.Invalidate(pawn);
            return h;
        }

        private static int SyncMachineHediffs(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null) return 0;
            int count = 0;

            BodyPartRecord anus = FindBodyPart(pawn, "Anus");
            if (anus != null && RDFDefs.OnaholeAnalMachine != null)
            {
                EnsurePartHediff(pawn, RDFDefs.OnaholeAnalMachine, anus);
                count++;
            }

            BodyPartRecord genitals = FindBodyPart(pawn, "Genitals");
            if (genitals != null && AnatomyProgression.HasVagina(pawn) && RDFDefs.OnaholeVaginalMachine != null)
            {
                EnsurePartHediff(pawn, RDFDefs.OnaholeVaginalMachine, genitals);
                count++;
            }
            else if (RDFDefs.OnaholeVaginalMachine != null)
            {
                RemoveHediffDef(pawn, RDFDefs.OnaholeVaginalMachine);
            }

            return count;
        }

        private static void RemoveHediffDef(Pawn pawn, HediffDef def)
        {
            if (pawn?.health?.hediffSet == null || def == null) return;
            List<Hediff> list = pawn.health.hediffSet.hediffs;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                Hediff h = list[i];
                if (h != null && h.def == def)
                    pawn.health.RemoveHediff(h);
            }
        }

        private static void RemoveMachineHediffs(Pawn pawn)
        {
            RemoveHediffDef(pawn, RDFDefs.OnaholeAnalMachine);
            RemoveHediffDef(pawn, RDFDefs.OnaholeVaginalMachine);
        }

        private static Hediff EnsureOrgasmProgress(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null || RDFDefs.OwnerHoleOrgasmProgress == null) return null;
            Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(RDFDefs.OwnerHoleOrgasmProgress);
            if (h == null)
            {
                h = HediffMaker.MakeHediff(RDFDefs.OwnerHoleOrgasmProgress, pawn);
                pawn.health.AddHediff(h);
                h.Severity = 0.001f;
            }
            return h;
        }

        private static void RemoveOrgasmProgress(Pawn pawn)
        {
            RemoveHediffDef(pawn, RDFDefs.OwnerHoleOrgasmProgress);
        }

        private static void AdvanceOrgasmProgress(Pawn pawn, int activeMachines)
        {
            Hediff progress = EnsureOrgasmProgress(pawn);
            if (progress == null || activeMachines <= 0) return;

            int addedUnits = 0;
            for (int i = 0; i < activeMachines; i++)
                addedUnits += Rand.RangeInclusive(5, 10);

            progress.Severity = Mathf.Clamp01(progress.Severity + addedUnits / OrgasmUnitsTarget);
            if (progress.Severity >= 0.999f)
                TriggerMachineOrgasm(pawn, progress);
        }

        private static void TriggerMachineOrgasm(Pawn pawn, Hediff progress)
        {
            if (pawn == null || progress == null) return;

            FaceExpressionSystem.NotifyOrgasm(pawn);

            // Onahole JobDriver_BeOnahole.MachineSatisfy uses
            // 0.4 * max(xxx.get_sex_satisfaction(pawn), 0.1).
            float satisfaction = 0.4f;
            try
            {
                Type xxxType = AccessTools.TypeByName("rjw.xxx");
                MethodInfo getSat = xxxType == null ? null : AccessTools.Method(xxxType, "get_sex_satisfaction", new[] { typeof(Pawn) });
                if (getSat != null)
                {
                    object value = getSat.Invoke(null, new object[] { pawn });
                    if (value != null) satisfaction = 0.4f * Mathf.Max(Convert.ToSingle(value), 0.1f);
                }
            }
            catch { }

            Need sexNeed = FindSexNeed(pawn);
            if (sexNeed != null)
            {
                try { sexNeed.CurLevel = Mathf.Clamp(sexNeed.CurLevel + satisfaction, 0f, sexNeed.MaxLevel); }
                catch
                {
                    try { sexNeed.CurLevelPercentage = Mathf.Clamp01(sexNeed.CurLevelPercentage + satisfaction); } catch { }
                }
            }

            // Match the non-partner machine orgasm side effect where possible.
            try
            {
                Type sexUtility = AccessTools.TypeByName("rjw.SexUtility");
                MethodInfo cum = sexUtility == null ? null : AccessTools.Method(sexUtility, "CumFilthGenerator", new[] { typeof(Pawn) });
                if (cum != null && pawn.Spawned) cum.Invoke(null, new object[] { pawn });
            }
            catch { }

            progress.Severity = 0.001f;
        }

        public static float OrgasmProgress(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null || RDFDefs.OwnerHoleOrgasmProgress == null) return 0f;
            return pawn.health.hediffSet.GetFirstHediffOfDef(RDFDefs.OwnerHoleOrgasmProgress)?.Severity ?? 0f;
        }

        private static Need FindSexNeed(Pawn pawn)
        {
            if (pawn?.needs == null) return null;
            foreach (string n in SexNeedCandidates)
            {
                NeedDef nd = DefDatabase<NeedDef>.GetNamedSilentFail(n);
                if (nd == null) continue;
                Need need = pawn.needs.TryGetNeed(nd);
                if (need != null) return need;
            }
            foreach (Need need in pawn.needs.AllNeeds)
            {
                string n = need?.def?.defName ?? string.Empty;
                if (n.IndexOf("sex", StringComparison.OrdinalIgnoreCase) >= 0) return need;
            }
            return null;
        }

        private static void FillSexNeed(Pawn pawn, float amount)
        {
            Need n = FindSexNeed(pawn);
            if (n == null) return;
            try { n.CurLevelPercentage = Mathf.Clamp01(n.CurLevelPercentage + amount); } catch { }
        }

        public static void Report(Pawn pawn)
        {
            float d = CoatingVisuals.DollificationSeverity(pawn);
            Hediff state = RDFDefs.OwnerHoleState == null ? null : pawn.health.hediffSet.GetFirstHediffOfDef(RDFDefs.OwnerHoleState);
            bool anal = RDFDefs.OnaholeAnalMachine != null && pawn.health.hediffSet.HasHediff(RDFDefs.OnaholeAnalMachine);
            bool vaginal = RDFDefs.OnaholeVaginalMachine != null && pawn.health.hediffSet.HasHediff(RDFDefs.OnaholeVaginalMachine);
            string s = "RDF Onahole for " + pawn.LabelShortCap + ": Dollification " + d.ToStringPercent("0") +
                ", active " + (state != null ? "YES" : "NO") +
                ", permanent " + (d >= 0.90f ? "YES" : "NO") +
                ", anal Hediff " + (anal ? "YES" : "NO") +
                ", vaginal Hediff " + (vaginal ? "YES" : "NO") +
                ", orgasm " + OrgasmProgress(pawn).ToStringPercent("0") +
                ", overlays visible " + (AreOverlaysVisible(pawn) ? "YES" : "NO") + ".";
            Log.Message("[RDF Conversion Collar] " + s);
            Messages.Message(s, pawn, MessageTypeDefOf.NeutralEvent, false);
        }
    }

    public static class CoatingVisuals
    {
        // Bright luminous test red. Final shader/gloss polish comes after the render path is confirmed.
        private static readonly Color RDFLatexBase = new Color(0.78f, 0.010f, 0.036f, 1f);
        private static readonly Color RDFLatexHighlight = new Color(0.96f, 0.120f, 0.170f, 1f);
        private static readonly Color RDFLatexSpecular = new Color(1f, 0.62f, 0.70f, 1f);

        private class OriginState
        {
            public bool hasPenis;
            public bool hasVagina;
        }

        private class SAOriginal
        {
            public object colorType;
            public object customOne;
            public object customTwo;
            public Color resolvedOne = Color.white;
            public Color resolvedTwo = Color.white;
        }

        private static readonly Dictionary<int, OriginState> originByPawn = new Dictionary<int, OriginState>();
        private static readonly Dictionary<object, SAOriginal> saOriginals = new Dictionary<object, SAOriginal>();
        private static readonly HashSet<int> headOverlayResolved = new HashSet<int>();

        // Body/head/hair render nodes can ask for Dollification severity several times
        // in the same game tick. Cache that one Hediff lookup per pawn/tick and invalidate
        // it synchronously from the RDF_Dollification Severity setter above.
        private static readonly Dictionary<Pawn, float> dollificationSeverityCache = new Dictionary<Pawn, float>();
        private static int dollificationSeverityCacheTick = int.MinValue;

        private static bool saResolved;
        private static Type saCompType;
        private static Type saBodyPartOfType;
        private static Type saColorType;
        private static MethodInfo saGetParts;
        private static FieldInfo saPartColorType;
        private static FieldInfo saCustomOne;
        private static FieldInfo saCustomTwo;
        private static MethodInfo saResolveColors;
        private static MethodInfo saUpdateGraphic;

        private static void PrepareDollificationSeverityCache()
        {
            int tick = Find.TickManager != null ? Find.TickManager.TicksGame : int.MinValue;
            if (tick != dollificationSeverityCacheTick)
            {
                dollificationSeverityCacheTick = tick;
                dollificationSeverityCache.Clear();
            }
        }

        public static void InvalidateDollificationSeverity(Pawn pawn)
        {
            if (pawn != null)
                dollificationSeverityCache.Remove(pawn);
        }

        public static float DollificationSeverity(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null || RDFDefs.Dollification == null) return 0f;

            PrepareDollificationSeverityCache();
            float cached;
            if (dollificationSeverityCache.TryGetValue(pawn, out cached))
                return cached;

            Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(RDFDefs.Dollification);
            float severity = h?.Severity ?? 0f;
            dollificationSeverityCache[pawn] = severity;
            return severity;
        }

        public static float AnatomyCoatingPercent(float severity)
        {
            return Mathf.InverseLerp(0.35f, 0.42f, severity);
        }

        public static float BodyCoatingPercent(float severity)
        {
            // Stage 7 begins body coating; Stage 10 is fully enclosed below the head.
            return Mathf.InverseLerp(0.42f, 0.63f, severity);
        }

        public static float HeadCoatingPercent(float severity)
        {
            // Stage 13 begins head coating; Stage 14 is fully enclosed.
            return Mathf.InverseLerp(0.83f, 0.90f, severity);
        }

        public static void MarkHeadOverlayResolved(Pawn pawn)
        {
            if (pawn != null)
            {
                bool first = headOverlayResolved.Add(pawn.thingIDNumber);
                if (first) PortraitUtilityRDF.Invalidate(pawn);
            }
        }

        public static bool HeadOverlayWasResolved(Pawn pawn)
        {
            return pawn != null && headOverlayResolved.Contains(pawn.thingIDNumber);
        }

        public static bool NLFacialAnimationDetected()
        {
            return AccessTools.TypeByName("FacialAnimation.NLFacialAnimationMasterNode") != null ||
                   AccessTools.TypeByName("FacialAnimation.NLFacialAnimationPartNode") != null ||
                   AccessTools.TypeByName("FacialAnimation.HarmonyPatches") != null;
        }

        public static Graphic HeadOverlayGraphic(Graphic source, float pct)
        {
            if (source == null || pct <= 0f)
                return null;

            pct = Mathf.Clamp01(pct);
            try
            {
                // Do not rely on translucency here. Once the head coating starts,
                // it should read as a proper shell rather than a tinted ghost of the
                // original face beneath it.
                float shell = Mathf.Lerp(0.62f, 1f, pct);
                Color c1 = Color.Lerp(source.Color, RDFLatexBase, shell);
                Color c2 = Color.Lerp(source.ColorTwo, RDFLatexHighlight, shell);
                c1.a = 1f;
                c2.a = 1f;
                Shader shader = source.Shader ?? ShaderDatabase.Cutout;
                return GraphicDatabase.Get<Graphic_Multi>(source.path, shader, source.drawSize, c1, c2, null, null);
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[RDF Conversion Collar] Head overlay graphic warning: " + ex.Message, 91304714);
                return null;
            }
        }

        public static void CaptureOriginIfNeeded(Pawn pawn)
        {
            if (pawn == null || originByPawn.ContainsKey(pawn.thingIDNumber)) return;
            originByPawn[pawn.thingIDNumber] = new OriginState
            {
                hasPenis = AnatomyProgression.HasPenis(pawn),
                hasVagina = AnatomyProgression.HasVagina(pawn)
            };
        }

        public static Graphic TintGraphic(Graphic original, float pct, bool transparent)
        {
            if (original == null || pct <= 0f) return original;
            pct = Mathf.Clamp01(pct);
            try
            {
                // Use a high shell coverage as soon as coating begins, so the pawn
                // reads as a closed latex surface instead of a semi-transparent tint.
                float shell = Mathf.Lerp(0.58f, 1f, pct);
                Color c1 = Color.Lerp(original.Color, RDFLatexBase, shell);
                Color c2 = Color.Lerp(original.ColorTwo, RDFLatexHighlight, shell);
                c1.a = 1f;
                c2.a = 1f;
                Shader shader = original.Shader ?? ShaderDatabase.Cutout;
                return GraphicDatabase.Get<Graphic_Multi>(original.path, shader, original.drawSize, c1, c2, null, null);
            }
            catch
            {
                return original;
            }
        }

        public static Graphic GlossOverlayGraphic(Graphic source, float pct, float maxAlpha)
        {
            if (source == null || pct <= 0f) return null;
            pct = Mathf.Clamp01(pct);
            try
            {
                Color c1 = RDFLatexSpecular;
                Color c2 = RDFLatexSpecular;
                c1.a = Mathf.Clamp01(maxAlpha * pct);
                c2.a = c1.a;
                return GraphicDatabase.Get<Graphic_Multi>(source.path, ShaderDatabase.Transparent, source.drawSize, c1, c2, null, null);
            }
            catch
            {
                return null;
            }
        }

        public static Graphic FadeGraphic(Graphic original, float alpha)
        {
            if (original == null) return null;
            alpha = Mathf.Clamp01(alpha);
            try
            {
                Color c1 = original.Color; c1.a *= alpha;
                Color c2 = original.ColorTwo; c2.a *= alpha;
                return GraphicDatabase.Get<Graphic_Multi>(original.path, ShaderDatabase.Transparent, original.drawSize, c1, c2, null, null);
            }
            catch
            {
                return original;
            }
        }

        private static void ResolveSizedApparel()
        {
            if (saResolved) return;
            saResolved = true;
            saCompType = AccessTools.TypeByName("SizedApparel.ApparelRecorderComp");
            saBodyPartOfType = AccessTools.TypeByName("SizedApparel.SizedApparelBodyPartOf");
            saColorType = AccessTools.TypeByName("SizedApparel.ColorType");
            Type partType = AccessTools.TypeByName("SizedApparel.SizedApparelBodyPart");
            if (saCompType == null || saBodyPartOfType == null || saColorType == null || partType == null) return;
            saGetParts = AccessTools.Method(saCompType, "GetSizedApparelBodyParts", new[] { saBodyPartOfType });
            saPartColorType = AccessTools.Field(partType, "colorType");
            saCustomOne = AccessTools.Field(partType, "customColorOne");
            saCustomTwo = AccessTools.Field(partType, "customColorTwo");
            saResolveColors = AccessTools.Method(partType, "ResolveDrawColors");
            saUpdateGraphic = AccessTools.Method(partType, "UpdateGraphic", Type.EmptyTypes);
        }

        private static ThingComp SizedApparelComp(Pawn pawn)
        {
            ResolveSizedApparel();
            if (saCompType == null || pawn?.AllComps == null) return null;
            foreach (ThingComp comp in pawn.AllComps)
                if (comp != null && saCompType.IsInstanceOfType(comp)) return comp;
            return null;
        }

        private static IEnumerable<object> SizedParts(Pawn pawn, string category)
        {
            ThingComp comp = SizedApparelComp(pawn);
            if (comp == null || saGetParts == null) yield break;
            object enumValue;
            try { enumValue = Enum.Parse(saBodyPartOfType, category); }
            catch { yield break; }
            IEnumerable values = null;
            try { values = saGetParts.Invoke(comp, new[] { enumValue }) as IEnumerable; }
            catch { }
            if (values == null) yield break;
            foreach (object value in values)
                if (value != null) yield return value;
        }

        private static SAOriginal OriginalFor(object part)
        {
            if (part == null) return null;
            if (saOriginals.TryGetValue(part, out SAOriginal existing)) return existing;
            SAOriginal state = new SAOriginal();
            try
            {
                state.colorType = saPartColorType?.GetValue(part);
                state.customOne = saCustomOne?.GetValue(part);
                state.customTwo = saCustomTwo?.GetValue(part);
                object tuple = saResolveColors?.Invoke(part, null);
                if (tuple != null)
                {
                    PropertyInfo p1 = tuple.GetType().GetProperty("Item1");
                    PropertyInfo p2 = tuple.GetType().GetProperty("Item2");
                    if (p1 != null) state.resolvedOne = (Color)p1.GetValue(tuple, null);
                    if (p2 != null) state.resolvedTwo = (Color)p2.GetValue(tuple, null);
                }
            }
            catch { }
            saOriginals[part] = state;
            return state;
        }

        private static object NullableColor(FieldInfo field, Color color)
        {
            if (field == null) return null;
            try { return Activator.CreateInstance(field.FieldType, new object[] { color }); }
            catch { return color; }
        }

        private static void SetPartTint(object part, float pct)
        {
            if (part == null) return;
            SAOriginal original = OriginalFor(part);
            if (original == null) return;
            try
            {
                if (pct <= 0f)
                {
                    if (saPartColorType != null) saPartColorType.SetValue(part, original.colorType);
                    if (saCustomOne != null) saCustomOne.SetValue(part, original.customOne);
                    if (saCustomTwo != null) saCustomTwo.SetValue(part, original.customTwo);
                }
                else
                {
                    object customEnum = Enum.Parse(saColorType, "Custom");
                    if (saPartColorType != null) saPartColorType.SetValue(part, customEnum);
                    float shell = Mathf.Lerp(0.58f, 1f, Mathf.Clamp01(pct));
                    Color c1 = Color.Lerp(original.resolvedOne, RDFLatexBase, shell);
                    Color c2 = Color.Lerp(original.resolvedTwo, RDFLatexHighlight, shell);
                    if (saCustomOne != null) saCustomOne.SetValue(part, NullableColor(saCustomOne, c1));
                    if (saCustomTwo != null) saCustomTwo.SetValue(part, NullableColor(saCustomTwo, c2));
                }
                saUpdateGraphic?.Invoke(part, null);
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[RDF Conversion Collar] Sized Apparel coating tint warning: " + ex.Message, 91304713);
            }
        }

        private static void TintCategory(Pawn pawn, string category, float pct)
        {
            foreach (object part in SizedParts(pawn, category))
                SetPartTint(part, pct);
        }

        public static void ApplySizedApparelTint(Pawn pawn, float severity)
        {
            if (pawn == null) return;
            CaptureOriginIfNeeded(pawn);
            ResolveSizedApparel();
            if (saCompType == null) return; // SA0 not installed/loaded: body/head coating still works.

            float basePct = AnatomyCoatingPercent(severity);
            TintCategory(pawn, "Breasts", basePct);
            TintCategory(pawn, "Anus", basePct);

            OriginState origin = originByPawn.TryGetValue(pawn.thingIDNumber, out OriginState o) ? o : null;
            float penisPct = basePct;
            float vaginaPct = basePct;

            // New female-origin penis is still growing at stages 12-13: coat only once it reaches final size at stage 14.
            if (pawn.gender == Gender.Female && origin != null && !origin.hasPenis)
                penisPct = severity >= 0.90f ? 1f : 0f;

            // New male-origin vagina is created directly at its final Micro target in stage 12, so it may be coated immediately then.
            if (pawn.gender == Gender.Male && origin != null && !origin.hasVagina)
                vaginaPct = severity >= 0.77f ? 1f : 0f;

            TintCategory(pawn, "Penis", penisPct);
            TintCategory(pawn, "Vagina", vaginaPct);
        }

        public static void Report(Pawn pawn)
        {
            float s = DollificationSeverity(pawn);
            string text = "RDF coating for " + pawn.LabelShortCap +
                ": anatomy " + AnatomyCoatingPercent(s).ToStringPercent("0") +
                ", body " + BodyCoatingPercent(s).ToStringPercent("0") +
                ", head " + HeadCoatingPercent(s).ToStringPercent("0") +
                ", hair visible " + (1f - HeadCoatingPercent(s)).ToStringPercent("0") +
                ", dedicated head overlay resolved " + (HeadOverlayWasResolved(pawn) ? "YES" : "NO") +
                ", NL Facial Animation detected " + (NLFacialAnimationDetected() ? "YES" : "NO") + ".";
            Log.Message("[RDF Conversion Collar] " + text);
            Messages.Message(text, pawn, MessageTypeDefOf.NeutralEvent, false);
        }
    }

    public static class AnatomyProgression
    {
        public static bool HasPenis(Pawn pawn)
        {
            BodyPartRecord genitals = FindPart(pawn, "Genitals");
            return HediffsOn(pawn, genitals).Any(IsPenis);
        }

        public static bool HasVagina(Pawn pawn)
        {
            BodyPartRecord genitals = FindPart(pawn, "Genitals");
            return HediffsOn(pawn, genitals).Any(IsVagina);
        }

        private const float BreastStage2 = 0.40f; // Average
        private const float BreastStage3 = 0.80f; // Huge
        private const float BreastStage4 = 1.40f; // Gargantuan
        private const float BreastMaximum = 1.80f; // Titanic

        private const float PenisStage3 = 0.60f; // Large
        private const float PenisStage4 = 0.80f; // Huge
        private const float PenisMaximum = 1.01f; // Towering

        private const float OrificeStage3 = 0.60f;
        private const float OrificeStage4 = 0.20f;
        private const float OrificeMicro = 0.01f;

        private static Type genitalHelperType;
        private static MethodInfo isPenisMethod;
        private static MethodInfo isVaginaMethod;
        private static bool reflectionResolved;

        public static void ApplyForSeverity(Pawn pawn, float severity)
        {
            if (pawn?.health?.hediffSet == null || pawn.RaceProps?.Humanlike != true)
                return;

            int stage = StageFor(severity);
            if (stage < 2)
                return;

            // Breasts grow for every wearer, including nipple-only / previously flat pawns.
            if (stage >= 2) GrowBreasts(pawn, BreastStage2);
            if (stage >= 3) GrowBreasts(pawn, BreastStage3);
            if (stage >= 4) GrowBreasts(pawn, BreastStage4);
            if (stage >= 5) GrowBreasts(pawn, BreastMaximum);

            // Existing anatomy reaches its target before coating starts at stage 6.
            if (stage >= 3)
            {
                GrowExistingPenises(pawn, PenisStage3);
                ShrinkExistingVaginas(pawn, OrificeStage3);
                ShrinkAnuses(pawn, OrificeStage3);
            }
            if (stage >= 4)
            {
                GrowExistingPenises(pawn, PenisStage4);
                ShrinkExistingVaginas(pawn, OrificeStage4);
                ShrinkAnuses(pawn, OrificeStage4);
            }
            if (stage >= 5)
            {
                GrowExistingPenises(pawn, PenisMaximum);
                ShrinkExistingVaginas(pawn, OrificeMicro);
                ShrinkAnuses(pawn, OrificeMicro);
            }

            // After the body is fully enclosed, develop the additional cross-sex anatomy.
            if (stage >= 12)
            {
                if (pawn.gender == Gender.Male)
                    EnsureVagina(pawn, OrificeMicro);
                else if (pawn.gender == Gender.Female)
                    EnsurePenis(pawn, stage >= 14 ? PenisMaximum : stage >= 13 ? PenisStage4 : PenisStage3);
            }

            if (pawn.Drawer?.renderer != null)
                pawn.Drawer.renderer.SetAllGraphicsDirty();
        }

        public static int StageFor(float severity)
        {
            int result = 1;
            for (int i = 0; i < RDFDefs.StageThresholds.Length; i++)
            {
                if (severity + 0.0001f >= RDFDefs.StageThresholds[i])
                    result = i + 1;
            }
            return result;
        }

        private static BodyPartRecord FindPart(Pawn pawn, string defName)
        {
            return pawn.RaceProps.body.AllParts.FirstOrDefault(p => string.Equals(p.def.defName, defName, StringComparison.OrdinalIgnoreCase));
        }

        private static List<Hediff> HediffsOn(Pawn pawn, BodyPartRecord part)
        {
            if (part == null)
                return new List<Hediff>();
            return pawn.health.hediffSet.hediffs.Where(h => h.Part == part).ToList();
        }

        private static string SexPartFamily(Hediff h)
        {
            if (h?.def == null) return null;
            try
            {
                FieldInfo modExtensionsField = AccessTools.Field(typeof(Def), "modExtensions");
                IEnumerable extensions = modExtensionsField?.GetValue(h.def) as IEnumerable;
                if (extensions == null) return null;
                foreach (object ext in extensions)
                {
                    if (ext == null) continue;
                    Type t = ext.GetType();
                    if (t.FullName != "rjw.Modules.Interactions.DefModExtensions.GenitalPartExtension") continue;
                    object value = AccessTools.Field(t, "family")?.GetValue(ext) ??
                                   AccessTools.Property(t, "family")?.GetValue(ext, null);
                    return value?.ToString();
                }
            }
            catch { }
            return null;
        }

        private static bool LooksLikeBreast(Hediff h)
        {
            if (h?.def == null) return false;
            string family = SexPartFamily(h);
            if (string.Equals(family, "Breasts", StringComparison.OrdinalIgnoreCase)) return true;
            string n = h.def.defName ?? string.Empty;
            if (n.Equals("FeaturelessChest", StringComparison.OrdinalIgnoreCase)) return false;
            return n.IndexOf("breast", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("udder", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool LooksLikeAnus(Hediff h)
        {
            string family = SexPartFamily(h);
            if (string.Equals(family, "Anus", StringComparison.OrdinalIgnoreCase)) return true;
            return h?.def?.defName?.IndexOf("anus", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void ResolveRJWReflection()
        {
            if (reflectionResolved) return;
            reflectionResolved = true;

            genitalHelperType = AccessTools.TypeByName("rjw.Genital_Helper");
            if (genitalHelperType == null) return;

            isPenisMethod = AccessTools.Method(genitalHelperType, "is_penis", new[] { typeof(Hediff) });
            isVaginaMethod = AccessTools.Method(genitalHelperType, "is_vagina", new[] { typeof(Hediff) });
        }

        private static bool IsPenis(Hediff h)
        {
            string family = SexPartFamily(h);
            if (string.Equals(family, "Penis", StringComparison.OrdinalIgnoreCase)) return true;
            ResolveRJWReflection();
            if (isPenisMethod != null)
            {
                try { return (bool)isPenisMethod.Invoke(null, new object[] { h }); }
                catch { }
            }
            string n = h?.def?.defName ?? string.Empty;
            return n.IndexOf("penis", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("dick", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("cock", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("ovipositorM", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsVagina(Hediff h)
        {
            string family = SexPartFamily(h);
            if (string.Equals(family, "Vagina", StringComparison.OrdinalIgnoreCase)) return true;
            ResolveRJWReflection();
            if (isVaginaMethod != null)
            {
                try { return (bool)isVaginaMethod.Invoke(null, new object[] { h }); }
                catch { }
            }
            string n = h?.def?.defName ?? string.Empty;
            return n.IndexOf("vagina", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("ovipositorF", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void GrowBreasts(Pawn pawn, float target)
        {
            BodyPartRecord chest = FindPart(pawn, "Chest");
            if (chest == null) return;

            List<Hediff> breastParts = HediffsOn(pawn, chest).Where(LooksLikeBreast).ToList();
            if (breastParts.Count == 0)
            {
                // A featureless chest cannot coexist with the new breast anatomy.
                foreach (Hediff flat in HediffsOn(pawn, chest).Where(h => h.def.defName == "FeaturelessChest").ToList())
                    pawn.health.RemoveHediff(flat);

                Hediff created = AddSexPart(pawn, chest, "Breasts", target);
                if (created != null) breastParts.Add(created);
            }

            foreach (Hediff breast in breastParts)
                GrowTo(breast, target);
        }

        private static void GrowExistingPenises(Pawn pawn, float target)
        {
            BodyPartRecord genitals = FindPart(pawn, "Genitals");
            foreach (Hediff h in HediffsOn(pawn, genitals).Where(IsPenis))
                GrowTo(h, target);
        }

        private static void ShrinkExistingVaginas(Pawn pawn, float target)
        {
            BodyPartRecord genitals = FindPart(pawn, "Genitals");
            foreach (Hediff h in HediffsOn(pawn, genitals).Where(IsVagina))
                ShrinkTo(h, target);
        }

        private static void ShrinkAnuses(Pawn pawn, float target)
        {
            BodyPartRecord anus = FindPart(pawn, "Anus");
            foreach (Hediff h in HediffsOn(pawn, anus).Where(LooksLikeAnus))
                ShrinkTo(h, target);
        }

        private static void EnsurePenis(Pawn pawn, float target)
        {
            BodyPartRecord genitals = FindPart(pawn, "Genitals");
            if (genitals == null) return;
            List<Hediff> penises = HediffsOn(pawn, genitals).Where(IsPenis).ToList();
            if (penises.Count == 0)
            {
                Hediff created = AddSexPart(pawn, genitals, "Penis", target);
                if (created != null) penises.Add(created);
            }
            foreach (Hediff h in penises) GrowTo(h, target);
        }

        private static void EnsureVagina(Pawn pawn, float target)
        {
            BodyPartRecord genitals = FindPart(pawn, "Genitals");
            if (genitals == null) return;
            List<Hediff> vaginas = HediffsOn(pawn, genitals).Where(IsVagina).ToList();
            if (vaginas.Count == 0)
            {
                Hediff created = AddSexPart(pawn, genitals, "Vagina", target);
                if (created != null) vaginas.Add(created);
            }
            foreach (Hediff h in vaginas) ShrinkTo(h, target);
        }

        private static Hediff AddSexPart(Pawn pawn, BodyPartRecord part, string defName, float target)
        {
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(defName);
            if (def == null)
            {
                Log.Warning("[RDF Conversion Collar] Could not find RJW HediffDef " + defName + ".");
                return null;
            }

            Hediff h = HediffMaker.MakeHediff(def, pawn, part);
            TryInitializeSexPartComp(h, pawn);
            pawn.health.AddHediff(h, part);
            SetSexPartSeverity(h, target);
            return h;
        }

        private static void GrowTo(Hediff h, float target)
        {
            if (h != null && h.Severity < target)
                SetSexPartSeverity(h, target);
        }

        private static void ShrinkTo(Hediff h, float target)
        {
            if (h != null && h.Severity > target)
                SetSexPartSeverity(h, target);
        }

        private static IEnumerable<object> GetComps(Hediff h)
        {
            if (h == null) yield break;
            FieldInfo field = AccessTools.Field(h.GetType(), "comps") ?? AccessTools.Field(typeof(HediffWithComps), "comps");
            IEnumerable comps = field?.GetValue(h) as IEnumerable;
            if (comps == null) yield break;
            foreach (object comp in comps)
                yield return comp;
        }

        private static void TryInitializeSexPartComp(Hediff h, Pawn pawn)
        {
            foreach (object comp in GetComps(h))
            {
                Type type = comp.GetType();
                if (type.FullName != "rjw.HediffComp_SexPart") continue;
                try
                {
                    AccessTools.Method(type, "Init", new[] { typeof(Pawn) })?.Invoke(comp, new object[] { pawn });
                    AccessTools.Method(type, "UpdateSeverity")?.Invoke(comp, null);
                }
                catch (Exception ex)
                {
                    Log.Warning("[RDF Conversion Collar] RJW sex-part initialization warning: " + ex.Message);
                }
            }
        }

        private static void SetSexPartSeverity(Hediff h, float target)
        {
            if (h == null) return;
            h.Severity = Math.Max(0.01f, target);

            foreach (object comp in GetComps(h))
            {
                Type type = comp.GetType();
                if (type.FullName != "rjw.HediffComp_SexPart") continue;
                try { AccessTools.Method(type, "UpdateSeverity")?.Invoke(comp, null); }
                catch { }
            }
        }

        public static void LogAnatomy(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null) return;
            List<string> rows = new List<string>();
            foreach (Hediff h in pawn.health.hediffSet.hediffs)
            {
                if (h.Part == null) continue;
                string p = h.Part.def.defName;
                if (p == "Chest" || p == "Genitals" || p == "Anus")
                    rows.Add(p + ": " + h.def.defName + " = " + h.Severity.ToString("0.###") + " [" + h.CurStage?.label + "]");
            }
            Log.Message("[RDF Conversion Collar] Anatomy report for " + pawn.LabelShortCap + "\n" + string.Join("\n", rows));
            Messages.Message("RDF anatomy report written to log for " + pawn.LabelShortCap + ".", pawn, MessageTypeDefOf.NeutralEvent, false);
        }
    }
}

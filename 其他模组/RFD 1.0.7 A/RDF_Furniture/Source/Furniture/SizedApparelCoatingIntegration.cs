using HarmonyLib;
using SizedApparel;
using System;
using System.Reflection;
using Verse;

namespace RDF.Furniture.SizedApparelIntegration
{
    // v0.17g1 corrective bridge.
    //
    // Never replaces RJW/Sized Apparel anatomy Hediff/type/size/texture.
    // It dynamically recolors the exact Graphic that SAZ was already going to render.
    // This preserves horse/dragon/human/etc. variants, current size, horny pose, body type,
    // bone placement, rotations, apparel coverage and all other SAZ decisions.
    [StaticConstructorOnStartup]
    public static class RDFSizedApparelCoatingInit
    {
        static RDFSizedApparelCoatingInit()
        {
            try
            {
                Harmony harmony = new Harmony("RDF.Furniture.LatexCoating.SizedApparel");

                MethodInfo workerTarget = AccessTools.Method(
                    typeof(SizedApparelRenderNodeWorker),
                    "GetGraphic",
                    new Type[] { typeof(PawnRenderNode), typeof(PawnDrawParms) }
                );
                MethodInfo workerPostfix = AccessTools.Method(
                    typeof(RDFSizedApparelCoatingInit),
                    "GetGraphicPostfix"
                );

                MethodInfo nodeTarget = AccessTools.Method(
                    typeof(SizedApparelRenderNode),
                    "GraphicFor",
                    new Type[] { typeof(Pawn) }
                );
                MethodInfo nodePostfix = AccessTools.Method(
                    typeof(RDFSizedApparelCoatingInit),
                    "GraphicForPostfix"
                );

                if (workerTarget != null && workerPostfix != null)
                {
                    harmony.Patch(workerTarget, postfix: new HarmonyMethod(workerPostfix) { priority = Priority.Last });
                }
                if (nodeTarget != null && nodePostfix != null)
                {
                    harmony.Patch(nodeTarget, postfix: new HarmonyMethod(nodePostfix) { priority = Priority.Last });
                }

                Log.Message("[RDF Furniture] Sized Apparel coating anatomy bridge v0.17g2 active (exact-current-graphic tinting, including belly/inflation overlays).");
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Furniture] Sized Apparel coating anatomy bridge could not initialize: " + ex.Message);
            }
        }

        public static void GetGraphicPostfix(PawnRenderNode node, PawnDrawParms parms, ref Graphic __result)
        {
            SizedApparelRenderNode saNode = node as SizedApparelRenderNode;
            if (saNode == null || saNode.part == null)
            {
                return;
            }

            Apply(saNode.part, parms.pawn, ref __result);
        }

        public static void GraphicForPostfix(SizedApparelRenderNode __instance, Pawn pawn, ref Graphic __result)
        {
            if (__instance == null || __instance.part == null)
            {
                return;
            }

            Apply(__instance.part, pawn, ref __result);
        }

        private static void Apply(SizedApparelBodyPart part, Pawn pawn, ref Graphic graphic)
        {
            if (part == null || pawn == null || graphic == null)
            {
                return;
            }

            if (!IsRelevantAnatomyPart(part.bodyPartName, part.bodyPartOf))
            {
                return;
            }

            int bindingStage = RDFBindingRubberRenderUtility.Stage(pawn);
            if (bindingStage > 0)
            {
                float bindingOpacity = RDFBindingRubberRenderUtility.BodyOpacity(bindingStage);
                Graphic bindingGraphic = RDFBindingRubberRenderUtility.Recolored(graphic, bindingOpacity);
                if (bindingGraphic != null)
                {
                    graphic = bindingGraphic;
                }
                return;
            }

            int dollShellStage = RDFDollSealShellUtility.Stage(pawn);
            if (dollShellStage > 0)
            {
                float dollShellBlend = RDFDollSealShellUtility.BodyOpacity(dollShellStage);
                graphic = RDFDollSealShellUtility.RecoloredOpaqueBlend(graphic, dollShellBlend);
                return;
            }

            int constrainingStage = RDFConstrainingDollCoatingUtility.Stage(pawn);
            if (constrainingStage > 0)
            {
                float constrainingBlend = RDFConstrainingDollCoatingUtility.BodyOpacity(constrainingStage);
                graphic = RDFConstrainingDollCoatingUtility.RecoloredOpaqueBlend(graphic, constrainingBlend);
                return;
            }

            int stage = RDFLatexCoatingRenderUtility.Stage(pawn);
            if (stage <= 0)
            {
                return;
            }

            float blend = RDFLatexCoatingRenderUtility.BodyOpacityForStage(stage);
            graphic = RDFLatexCoatingRenderUtility.RecoloredOpaqueBlend(graphic, pawn, blend);
        }

        private static bool IsRelevantAnatomyPart(string name, SizedApparelBodyPartOf partOf)
        {
            switch (partOf)
            {
                case SizedApparelBodyPartOf.Breasts:
                case SizedApparelBodyPartOf.Nipples:
                case SizedApparelBodyPartOf.Penis:
                case SizedApparelBodyPartOf.Balls:
                case SizedApparelBodyPartOf.Vagina:
                case SizedApparelBodyPartOf.Anus:
                case SizedApparelBodyPartOf.Crotch:
                case SizedApparelBodyPartOf.PubicHair:
                    return true;
            }

            if (string.IsNullOrEmpty(name)) return false;
            return Contains(name, "Breast")
                || Contains(name, "Nipple")
                || Contains(name, "Penis")
                || Contains(name, "Balls")
                || Contains(name, "Vagina")
                || Contains(name, "Anus")
                || Contains(name, "Crotch")
                || Contains(name, "PubicHair")
                || Contains(name, "Pubic Hair")
                // inflation / belly overlays: keep the exact current overlay graphic,
                // but tint it into the active coating instead of letting normal skin show through.
                || Contains(name, "Belly")
                || Contains(name, "Abdomen")
                || Contains(name, "Stomach")
                || Contains(name, "Tummy")
                || Contains(name, "Pregnant")
                || Contains(name, "Womb")
                || Contains(name, "Inflat")
                || Contains(name, "Swell");
        }

        private static bool Contains(string source, string value)
        {
            return source != null && source.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}

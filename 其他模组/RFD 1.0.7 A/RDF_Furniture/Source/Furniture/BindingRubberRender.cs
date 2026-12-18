using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RDF.Furniture
{
    public static class RDFBindingRubberRenderUtility
    {
        public static readonly Color BindingPink = new Color(1.00f, 0.08f, 0.55f, 1f);
        private static HediffDef cachedDef;
        private static readonly Dictionary<Pawn, int> stageCache = new Dictionary<Pawn, int>();
        private static int stageCacheTick = int.MinValue;

        public static HediffDef Def
        {
            get
            {
                if (cachedDef == null) cachedDef = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_BindingRubber");
                return cachedDef;
            }
        }

        private static void PrepareStageCache()
        {
            int tick = Find.TickManager != null ? Find.TickManager.TicksGame : int.MinValue;
            if (tick != stageCacheTick)
            {
                stageCacheTick = tick;
                stageCache.Clear();
            }
        }

        public static void InvalidateStageCache(Pawn pawn)
        {
            if (pawn != null) stageCache.Remove(pawn);
        }

        public static int Stage(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || Def == null) return 0;
            PrepareStageCache();
            int cached;
            if (stageCache.TryGetValue(pawn, out cached)) return cached;
            Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(Def);
            int stage = h == null ? 0 : Mathf.Clamp(Mathf.FloorToInt(h.Severity), 0, 15);
            stageCache[pawn] = stage;
            return stage;
        }

        public static float BodyOpacity(int stage)
        {
            if (stage <= 0) return 0f;
            if (stage <= 3) return 0.24f;
            if (stage <= 6) return 0.42f;
            if (stage <= 9) return 0.60f;
            if (stage <= 12) return 0.78f;
            if (stage <= 14) return 0.90f;
            return 0.98f;
        }

        public static float HeadOpacity(int stage)
        {
            if (stage < 13) return 0f;
            if (stage == 13) return 0.35f;
            if (stage == 14) return 0.72f;
            return 1f;
        }

        public static float SheenOpacity(int stage)
        {
            if (stage <= 0) return 0f;
            return Mathf.Clamp01(0.28f + (stage / 15f) * 0.72f);
        }

        public static Graphic Recolored(Graphic source, float opacity)
        {
            if (source == null || opacity <= 0f) return null;
            Color c = BindingPink;
            c.a = Mathf.Clamp01(opacity);
            try
            {
                return source.GetColoredVersion(ShaderTypeDefOf.Transparent.Shader, c, c);
            }
            catch
            {
                return null;
            }
        }
    }

    public abstract class PawnRenderNode_BindingRubberBase : PawnRenderNode
    {
        protected PawnRenderNode_BindingRubberBase(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }

        protected abstract Graphic SourceGraphic(Pawn pawn);
        protected abstract float Opacity(Pawn pawn);

        public override Graphic GraphicFor(Pawn pawn)
        {
            return RDFBindingRubberRenderUtility.Recolored(SourceGraphic(pawn), Opacity(pawn));
        }
    }

    public class PawnRenderNode_BindingRubberBody : PawnRenderNode_BindingRubberBase
    {
        public PawnRenderNode_BindingRubberBody(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }

        protected override Graphic SourceGraphic(Pawn pawn)
        {
            return RDFLatexCoatingRenderUtility.BodyGraphic(pawn, tree);
        }

        protected override float Opacity(Pawn pawn)
        {
            return RDFBindingRubberRenderUtility.BodyOpacity(RDFBindingRubberRenderUtility.Stage(pawn));
        }
    }

    public class PawnRenderNode_BindingRubberBodySheen : PawnRenderNode
    {
        public PawnRenderNode_BindingRubberBodySheen(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }

        public override Graphic GraphicFor(Pawn pawn)
        {
            int stage = RDFBindingRubberRenderUtility.Stage(pawn);
            return RDFLatexCoatingRenderUtility.BodyTypeGlossGraphic(
                pawn, tree, RDFBindingRubberRenderUtility.SheenOpacity(stage));
        }
    }

    public class PawnRenderNode_BindingRubberHead : PawnRenderNode_BindingRubberBase
    {
        public PawnRenderNode_BindingRubberHead(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }

        protected override Graphic SourceGraphic(Pawn pawn)
        {
            return RDFLatexCoatingRenderUtility.HeadGraphic(pawn, tree);
        }

        protected override float Opacity(Pawn pawn)
        {
            return RDFBindingRubberRenderUtility.HeadOpacity(RDFBindingRubberRenderUtility.Stage(pawn));
        }
    }

    public class PawnRenderNode_BindingRubberHair : PawnRenderNode_BindingRubberBase
    {
        public PawnRenderNode_BindingRubberHair(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }

        protected override Graphic SourceGraphic(Pawn pawn)
        {
            return RDFLatexCoatingRenderUtility.HairGraphic(pawn, tree);
        }

        protected override float Opacity(Pawn pawn)
        {
            return RDFBindingRubberRenderUtility.HeadOpacity(RDFBindingRubberRenderUtility.Stage(pawn));
        }
    }

    public class PawnRenderNodeWorker_BindingRubberBody : PawnRenderNodeWorker
    {
        public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
        {
            return base.CanDrawNow(node, parms)
                && parms.pawn != null
                && RDFBindingRubberRenderUtility.Stage(parms.pawn) > 0;
        }
    }

    public class PawnRenderNodeWorker_BindingRubberHead : PawnRenderNodeWorker
    {
        public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
        {
            return base.CanDrawNow(node, parms)
                && parms.pawn != null
                && RDFBindingRubberRenderUtility.Stage(parms.pawn) >= 13;
        }
    }
}

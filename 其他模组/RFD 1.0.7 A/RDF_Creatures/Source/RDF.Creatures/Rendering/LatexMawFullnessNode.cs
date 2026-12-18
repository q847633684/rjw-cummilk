using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace RDF.Creatures
{
    /// <summary>
    /// Fullness visual for the Latex Maw.
    /// Reuses the approved Maw directional sprites without editing them and only
    /// changes the rendered mesh size in five uniform stages.
    /// </summary>
    public class PawnRenderNode_RDFLatexMawFullness : PawnRenderNode_AnimalPart
    {
        private static readonly Dictionary<int, Graphic> Cache =
            new Dictionary<int, Graphic>();

        public PawnRenderNode_RDFLatexMawFullness(
            Pawn pawn,
            PawnRenderNodeProperties props,
            PawnRenderTree tree)
            : base(pawn, props, tree)
        {
        }

        private static Vector2 DrawSizeForStage(int stage)
        {
            float size;
            switch (stage)
            {
                case 0: size = 1.55f; break;
                case 1: size = 1.66f; break;
                case 2: size = 1.78f; break;
                case 3: size = 1.91f; break;
                default: size = 2.05f; break;
            }

            // Uniform scale deliberately preserves the approved sprite proportions.
            return new Vector2(size, size);
        }

        public override GraphicMeshSet MeshSetFor(Pawn pawn)
        {
            Graphic graphic = GraphicFor(pawn);
            return graphic != null
                ? MeshPool.GetMeshSetForSize(graphic.drawSize.x, graphic.drawSize.y)
                : null;
        }

        public override Graphic GraphicFor(Pawn pawn)
        {
            if (pawn?.def?.defName != "RDF_LatexMaw")
                return null;

            CompRDFLatexMaw comp = pawn.TryGetComp<CompRDFLatexMaw>();
            if (comp == null)
                return null;

            int stage = comp.FullnessStage;
            Graphic graphic;
            if (!Cache.TryGetValue(stage, out graphic) || graphic == null)
            {
                Vector2 size = DrawSizeForStage(stage);
                graphic = GraphicDatabase.Get<Graphic_Multi>(
                    "Things/Pawn/Animal/RDF/LatexMaw/LatexMaw",
                    ShaderDatabase.Cutout,
                    size,
                    Color.white);

                if (graphic != null)
                    Cache[stage] = graphic;
            }

            return graphic;
        }
    }

    public class PawnRenderNodeWorker_RDFLatexMawFullness : PawnRenderNodeWorker
    {
        public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
        {
            if (!base.CanDrawNow(node, parms))
                return false;

            Pawn pawn = node?.tree?.pawn;
            return pawn?.def?.defName == "RDF_LatexMaw" &&
                   pawn.TryGetComp<CompRDFLatexMaw>() != null;
        }
    }
}

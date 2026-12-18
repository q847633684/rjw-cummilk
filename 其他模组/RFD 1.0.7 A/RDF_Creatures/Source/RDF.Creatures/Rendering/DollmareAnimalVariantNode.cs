
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace RDF.Creatures
{
    /// <summary>
    /// Wild Dollmare phenotype layer.
    ///
    /// This follows the working RimWorld 1.6 animal-render-tree pattern found in
    /// the user's installed RJW Animal Graphics Addon:
    /// - subclass PawnRenderNode_AnimalPart
    /// - add it as a child of PawnRenderTreeDef "Animal"
    /// - resolve the graphic from the individual pawn
    /// - use the resolved graphic's draw size for the mesh
    ///
    /// The vanilla animal body remains underneath; this node uses the exact same
    /// opaque Dollmare silhouette and therefore visually replaces it.
    /// </summary>
    public class PawnRenderNode_RDFDollmareVariant : PawnRenderNode_AnimalPart
    {
        private static readonly Dictionary<string, Graphic> Cache =
            new Dictionary<string, Graphic>();

        public PawnRenderNode_RDFDollmareVariant(
            Pawn pawn,
            PawnRenderNodeProperties props,
            PawnRenderTree tree)
            : base(pawn, props, tree)
        {
        }

        public override GraphicMeshSet MeshSetFor(Pawn pawn)
        {
            Graphic graphic = GraphicFor(pawn);
            if (graphic != null)
                return MeshPool.GetMeshSetForSize(graphic.drawSize.x, graphic.drawSize.y);

            return null;
        }

        public override Graphic GraphicFor(Pawn pawn)
        {
            if (pawn == null || pawn.def == null ||
                pawn.def.defName != "RDF_Dollmare_NonSentient")
                return null;

            CompRDFDollmare comp = pawn.TryGetComp<CompRDFDollmare>();
            if (comp == null)
                return null;

            string key = comp.TextureVariantKey;
            if (string.IsNullOrEmpty(key))
                return null;

            Graphic graphic;
            if (!Cache.TryGetValue(key, out graphic) || graphic == null)
            {
                string path =
                    "Things/Pawn/Animal/RDF/Dollmare/Variants/Dollmare_" + key;

                graphic = GraphicDatabase.Get<Graphic_Multi>(
                    path,
                    ShaderDatabase.Cutout,
                    new Vector2(1.65f, 1.65f),
                    Color.white);

                if (graphic != null)
                    Cache[key] = graphic;
            }

            return graphic;
        }
    }

    public class PawnRenderNodeWorker_RDFDollmareVariant : PawnRenderNodeWorker
    {
        public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
        {
            if (!base.CanDrawNow(node, parms))
                return false;

            Pawn pawn = node != null && node.tree != null ? node.tree.pawn : null;
            if (pawn == null || pawn.def == null ||
                pawn.def.defName != "RDF_Dollmare_NonSentient")
                return false;

            CompRDFDollmare comp = pawn.TryGetComp<CompRDFDollmare>();
            return comp != null && !string.IsNullOrEmpty(comp.TextureVariantKey);
        }
    }
}

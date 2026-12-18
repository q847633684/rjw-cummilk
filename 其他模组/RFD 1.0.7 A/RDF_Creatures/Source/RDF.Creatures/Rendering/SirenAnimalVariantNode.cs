using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace RDF.Creatures
{
    /// <summary>
    /// RimWorld 1.6 Animal render-tree overlay for the persistent Siren variant.
    /// This intentionally mirrors the already-working RDF Dollmare animal-node pattern.
    /// </summary>
    public class PawnRenderNode_RDFSirenVariant : PawnRenderNode_AnimalPart
    {
        private static readonly Dictionary<string, Graphic> Cache =
            new Dictionary<string, Graphic>();

        public PawnRenderNode_RDFSirenVariant(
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
            if (pawn == null || pawn.def == null || pawn.def.defName != "RDF_Siren")
                return null;

            CompRDFSiren comp = pawn.TryGetComp<CompRDFSiren>();
            if (comp == null)
                return null;

            string key = comp.TextureVariantKey;
            if (string.IsNullOrEmpty(key))
                return null;

            Graphic graphic;
            if (!Cache.TryGetValue(key, out graphic) || graphic == null)
            {
                string path = "Things/Pawn/Animal/RDF/Siren/Variants/Siren_" + key;
                graphic = GraphicDatabase.Get<Graphic_Multi>(
                    path,
                    ShaderDatabase.Cutout,
                    new Vector2(1.85f, 1.85f),
                    Color.white);

                if (graphic != null)
                    Cache[key] = graphic;
            }

            return graphic;
        }
    }

    public class PawnRenderNodeWorker_RDFSirenVariant : PawnRenderNodeWorker
    {
        public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
        {
            if (!base.CanDrawNow(node, parms))
                return false;

            Pawn pawn = node != null && node.tree != null ? node.tree.pawn : null;
            if (pawn == null || pawn.def == null || pawn.def.defName != "RDF_Siren")
                return false;

            CompRDFSiren comp = pawn.TryGetComp<CompRDFSiren>();
            return comp != null && !string.IsNullOrEmpty(comp.TextureVariantKey);
        }
    }
}

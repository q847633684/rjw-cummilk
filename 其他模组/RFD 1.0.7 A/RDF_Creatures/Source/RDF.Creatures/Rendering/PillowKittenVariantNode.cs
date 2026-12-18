
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace RDF.Creatures
{
    public class PawnRenderNode_RDFPillowKittenVariant : PawnRenderNode_AnimalPart
    {
        private static readonly Dictionary<string, Graphic> Cache =
            new Dictionary<string, Graphic>();

        public PawnRenderNode_RDFPillowKittenVariant(
            Pawn pawn,
            PawnRenderNodeProperties props,
            PawnRenderTree tree)
            : base(pawn, props, tree)
        {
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
            if (pawn?.def?.defName != "RDF_PillowKitten")
                return null;

            CompRDFPillowKitten comp = pawn.TryGetComp<CompRDFPillowKitten>();
            if (comp == null || string.IsNullOrEmpty(comp.CoatPattern))
                return null;

            string key = comp.CoatPattern;
            Graphic graphic;
            if (!Cache.TryGetValue(key, out graphic) || graphic == null)
            {
                string path =
                    "Things/Pawn/Animal/RDF/PillowKitten/Variants/PillowKitten_" + key;

                graphic = GraphicDatabase.Get<Graphic_Multi>(
                    path,
                    ShaderDatabase.Cutout,
                    new Vector2(0.62f, 0.62f),
                    Color.white);

                if (graphic != null)
                    Cache[key] = graphic;
            }

            return graphic;
        }
    }

    public class PawnRenderNodeWorker_RDFPillowKittenVariant : PawnRenderNodeWorker
    {
        public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
        {
            if (!base.CanDrawNow(node, parms))
                return false;

            Pawn pawn = node?.tree?.pawn;
            return pawn?.def?.defName == "RDF_PillowKitten" &&
                   pawn.TryGetComp<CompRDFPillowKitten>() != null;
        }
    }
}


using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace RDF.Creatures
{
    public class PawnRenderNode_RDFPlugtailVariant : PawnRenderNode_AnimalPart
    {
        private static readonly Dictionary<string, Graphic> Cache =
            new Dictionary<string, Graphic>();

        public PawnRenderNode_RDFPlugtailVariant(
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
            if (pawn?.def?.defName != "RDF_Plugtail")
                return null;

            CompRDFPlugtail comp = pawn.TryGetComp<CompRDFPlugtail>();
            if (comp == null || string.IsNullOrEmpty(comp.TailPattern))
                return null;

            string key = comp.TailPattern;
            Graphic graphic;
            if (!Cache.TryGetValue(key, out graphic) || graphic == null)
            {
                string path =
                    "Things/Pawn/Animal/RDF/Plugtail/Variants/Plugtail_" + key;

                graphic = GraphicDatabase.Get<Graphic_Multi>(
                    path,
                    ShaderDatabase.Cutout,
                    new Vector2(1.05f, 1.05f),
                    Color.white);

                if (graphic != null)
                    Cache[key] = graphic;
            }

            return graphic;
        }
    }

    public class PawnRenderNodeWorker_RDFPlugtailVariant : PawnRenderNodeWorker
    {
        public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
        {
            if (!base.CanDrawNow(node, parms))
                return false;

            Pawn pawn = node?.tree?.pawn;
            return pawn?.def?.defName == "RDF_Plugtail" &&
                   pawn.TryGetComp<CompRDFPlugtail>() != null;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace RDF.Creatures
{
    public class PawnRenderNode_RDFLivingDisplayDollVariant : PawnRenderNode_AnimalPart
    {
        private static readonly Dictionary<string, Graphic> Cache = new Dictionary<string, Graphic>();

        public PawnRenderNode_RDFLivingDisplayDollVariant(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }

        public override GraphicMeshSet MeshSetFor(Pawn pawn)
        {
            Graphic graphic = GraphicFor(pawn);
            return graphic != null ? MeshPool.GetMeshSetForSize(graphic.drawSize.x, graphic.drawSize.y) : null;
        }

        public override Graphic GraphicFor(Pawn pawn)
        {
            if (pawn?.def?.defName != "RDF_LivingDisplayDoll")
                return null;

            CompRDFLivingDisplayDoll comp = pawn.TryGetComp<CompRDFLivingDisplayDoll>();
            if (comp == null || string.IsNullOrEmpty(comp.ColorVariant))
                return null;

            string key = comp.ColorVariant;
            Graphic graphic;
            if (!Cache.TryGetValue(key, out graphic) || graphic == null)
            {
                string path = "Things/Pawn/Animal/RDF/LivingDisplayDoll/Variants/LivingDisplayDoll_" + key;
                graphic = GraphicDatabase.Get<Graphic_Multi>(path, ShaderDatabase.Cutout,
                    new Vector2(1.30f, 1.30f), Color.white);
                if (graphic != null)
                    Cache[key] = graphic;
            }
            return graphic;
        }
    }

    public class PawnRenderNodeWorker_RDFLivingDisplayDollVariant : PawnRenderNodeWorker
    {
        public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
        {
            if (!base.CanDrawNow(node, parms))
                return false;
            Pawn pawn = node?.tree?.pawn;
            return pawn?.def?.defName == "RDF_LivingDisplayDoll" &&
                   pawn.TryGetComp<CompRDFLivingDisplayDoll>() != null;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace RDF.Creatures
{
    /// <summary>
    /// Per-pawn wild Dollmare graphic selector. RimWorld still mirrors east for west;
    /// the selected texture set is persistent because the phenotype lives on CompRDFDollmare.
    /// </summary>
    public class Graphic_RDFDollmareVariant : Graphic_Multi
    {
        private static readonly Dictionary<string, Graphic_Multi> cache = new Dictionary<string, Graphic_Multi>();

        public override Material MatAt(Rot4 rot, Thing thing = null)
        {
            Pawn pawn = thing as Pawn;
            CompRDFDollmare comp = pawn != null ? pawn.TryGetComp<CompRDFDollmare>() : null;
            if (comp == null) return base.MatAt(rot, thing);

            string key = comp.TextureVariantKey;
            if (string.IsNullOrEmpty(key)) return base.MatAt(rot, thing);

            Graphic_Multi graphic;
            if (!cache.TryGetValue(key, out graphic) || graphic == null)
            {
                string path = "Things/Pawn/Animal/RDF/Dollmare/Variants/Dollmare_" + key;
                graphic = GraphicDatabase.Get<Graphic_Multi>(path, ShaderDatabase.Cutout, Vector2.one, Color.white) as Graphic_Multi;
                cache[key] = graphic;
            }
            return graphic != null ? graphic.MatAt(rot, thing) : base.MatAt(rot, thing);
        }
    }
}

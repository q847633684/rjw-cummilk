using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace RDF.Creatures
{
    public class Graphic_RDFSirenVariant : Graphic_Multi
    {
        private static readonly Dictionary<string, Graphic_Multi> Cache =
            new Dictionary<string, Graphic_Multi>();

        public override Material MatAt(Rot4 rot, Thing thing = null)
        {
            Pawn pawn = thing as Pawn;
            CompRDFSiren comp = pawn != null ? pawn.TryGetComp<CompRDFSiren>() : null;
            if (comp == null)
                return base.MatAt(rot, thing);

            string key = comp.TextureVariantKey;
            if (string.IsNullOrEmpty(key))
                return base.MatAt(rot, thing);

            Graphic_Multi graphic;
            if (!Cache.TryGetValue(key, out graphic) || graphic == null)
            {
                string path = "Things/Pawn/Animal/RDF/Siren/Variants/Siren_" + key;
                graphic = GraphicDatabase.Get<Graphic_Multi>(
                    path,
                    ShaderDatabase.Cutout,
                    Vector2.one,
                    Color.white) as Graphic_Multi;
                Cache[key] = graphic;
            }

            return graphic != null ? graphic.MatAt(rot, thing) : base.MatAt(rot, thing);
        }
    }
}

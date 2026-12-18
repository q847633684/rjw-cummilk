using Verse;

namespace RDF.Biomes.Wildlife
{
    /// <summary>
    /// Persistent marker. It deliberately has no gameplay severity/stages and is hidden from
    /// the normal health card; downstream RDF systems can query it for rendering/resources.
    /// </summary>
    public class Hediff_RubberizedWildlife : Hediff
    {
        public override bool Visible => false;
    }
}

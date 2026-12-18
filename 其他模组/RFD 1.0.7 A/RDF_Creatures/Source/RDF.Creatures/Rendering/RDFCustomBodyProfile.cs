using Verse;

namespace RDF.Creatures
{
    /// <summary>
    /// Data-only extension for humanlike pawns that use a nonstandard RDF body renderer.
    /// Examples: Sapient Rubber Bitch, Sentient Centauress, Sentient Display Doll.
    /// </summary>
    public class RDFCustomBodyProfile : DefModExtension
    {
        public string southBodyPath;
        public string eastBodyPath;
        public string northBodyPath;
        public bool useNormalPawnHead;
        public bool useNormalHair;
        public float bodyScale = 1f;
        public float headScale = 1f;
    }
}

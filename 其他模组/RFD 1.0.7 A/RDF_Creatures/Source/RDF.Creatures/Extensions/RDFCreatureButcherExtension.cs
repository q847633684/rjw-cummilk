using Verse;

namespace RDF.Creatures
{
    /// <summary>
    /// Global RDF butcher-resource metadata. The actual Latex Skin/Latex Flesh defs are intentionally
    /// deferred to the final materials pass so creature work can be debugged independently.
    /// </summary>
    public class RDFCreatureButcherExtension : DefModExtension
    {
        public float latexSkinAmountFactor = 1f;
        public float latexFleshAmountFactor = 1f;
        public bool temporaryCreatureDropsResources = true;
    }
}

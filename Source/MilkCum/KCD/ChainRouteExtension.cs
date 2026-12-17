using Verse;

namespace KCDsPiercings
{
    public enum ChainRouteKind
    {
        SinglePiercing,
        NipplesBoth,
        NippleLeft,
        NippleRight,
        NipplesAndVch,
    }

    public class ChainRouteExtension : DefModExtension
    {
        public ChainRouteKind route = ChainRouteKind.SinglePiercing;
    }
}
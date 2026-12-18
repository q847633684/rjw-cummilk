using HarmonyLib;
using Verse;

namespace RDF.Biomes
{
    [StaticConstructorOnStartup]
    public static class RDFBiomesBootstrap
    {
        static RDFBiomesBootstrap()
        {
            new Harmony("rdf.biomes").PatchAll();
            Log.Message("[RDF Biomes] v1.2c latex-polluted ocean propagation + fishing + random latex rivers + full floor material pass loaded.");
        }
    }
}

using System.Reflection;
using HarmonyLib;
using Verse;

namespace RDF.Creatures
{
    public sealed class RDFCreaturesMod : Mod
    {
        public const string ModName = "RDF Creatures";
        public const string Version = "1.0-rc1";

        public RDFCreaturesMod(ModContentPack content) : base(content)
        {
            new Harmony("rdf.creatures").PatchAll(Assembly.GetExecutingAssembly());
            Log.Message($"[{ModName}] Loaded {Version}.");
        }
    }
}

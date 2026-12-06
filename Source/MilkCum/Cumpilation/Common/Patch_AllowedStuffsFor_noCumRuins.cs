using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Cumpilation
{
    // Blacklist Cumpilation_Samenstein from ruins construction materials.
    [HarmonyPatch(typeof(GenStuff))]
    [HarmonyPatch(nameof(GenStuff.AllowedStuffsFor))]
    internal class Patch_AllowedStuffsFor_noCumRuins
    {
        private static ThingDef _samensteinCached;
        private static bool _samensteinResolved;

        private static ThingDef Samenstein
        {
            get
            {
                if (!_samensteinResolved)
                {
                    _samensteinResolved = true;
                    _samensteinCached = DefDatabase<ThingDef>.GetNamedSilentFail("Cumpilation_Samenstein");
                }
                return _samensteinCached;
            }
        }

        static IEnumerable<ThingDef> Postfix(IEnumerable<ThingDef> values)
        {
            ThingDef ban = Samenstein;
            if (ban == null)
            {
                foreach (var value in values)
                    yield return value;
                yield break;
            }
            foreach (var value in values)
            {
                if (value != ban)
                    yield return value;
            }
        }
    }
}

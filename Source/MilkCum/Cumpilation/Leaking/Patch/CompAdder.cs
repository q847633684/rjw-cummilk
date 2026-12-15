using System.Collections.Generic;
using MilkCum.Core;
using Verse;

namespace Cumpilation.Leaking;

[StaticConstructorOnStartup]
public static class AddComp
{
    static AddComp()
    {
        StartupThingDefScan.EnsureScanned();
    }

    public static void AddLeakCumComp()
    {
        foreach (ThingDef thingDef in DefDatabase<ThingDef>.AllDefs)
        {
            if (thingDef?.race != null && thingDef.race.Humanlike && thingDef.thingClass != typeof(Corpse))
                ApplyToDef(thingDef);
        }
    }

    internal static void ApplyToDef(ThingDef thingDef)
    {
        thingDef.comps ??= new List<CompProperties>();
        for (int i = 0; i < thingDef.comps.Count; i++)
        {
            if (thingDef.comps[i] is CompProperties_SealCum)
                return;
        }
        thingDef.comps.Add(new CompProperties_SealCum());
    }
}

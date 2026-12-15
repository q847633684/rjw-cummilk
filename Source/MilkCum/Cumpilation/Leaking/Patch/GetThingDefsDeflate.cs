using System.Collections.Generic;
using MilkCum.Core;
using Verse;

namespace Cumpilation.Leaking;

[StaticConstructorOnStartup]
public static class ThingDefsDeflate
{
    public static List<ThingDef> bucketDefs = new List<ThingDef>();
    public static List<ThingDef> cleanDefs = new List<ThingDef>();

    static ThingDefsDeflate()
    {
        StartupThingDefScan.EnsureScanned();
    }

    internal static void CollectDef(ThingDef thingDef)
    {
        if (thingDef.HasComp<Comp_DeflateBucket>())
            bucketDefs.Add(thingDef);
        if (thingDef.HasComp<Comp_DeflateClean>())
            cleanDefs.Add(thingDef);
    }

    public static void GetThingDefsBucket()
    {
        foreach (ThingDef thingDef in DefDatabase<ThingDef>.AllDefs)
        {
            if (thingDef != null && thingDef.HasComp<Comp_DeflateBucket>() && !bucketDefs.Contains(thingDef))
                bucketDefs.Add(thingDef);
        }
    }

    public static void GetThingDefsClean()
    {
        foreach (ThingDef thingDef in DefDatabase<ThingDef>.AllDefs)
        {
            if (thingDef != null && thingDef.HasComp<Comp_DeflateClean>() && !cleanDefs.Contains(thingDef))
                cleanDefs.Add(thingDef);
        }
    }
}

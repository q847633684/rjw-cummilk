using System.Collections.Generic;
using MilkCum.Core;
using Verse;

namespace Cumpilation.Reactions;

/// <summary>
/// 挂在 ThingDef 上：泄精隐私视线检测时视为挡视线（上游 Cumpilation 1.2.7）。
/// XML：&lt;li Class="Cumpilation.Reactions.DefModExtension_BlocksLineOfSight" /&gt;
/// </summary>
public class DefModExtension_BlocksLineOfSight : DefModExtension
{
}

/// <summary>启动时缓存带 <see cref="DefModExtension_BlocksLineOfSight"/> 的 ThingDef。</summary>
[StaticConstructorOnStartup]
public static class SightBlockerCache
{
    public static readonly HashSet<ThingDef> LOSBlockingDefs = new();

    static SightBlockerCache()
    {
        StartupThingDefScan.EnsureScanned();
    }

    internal static void CollectDef(ThingDef def)
    {
        if (def.HasModExtension<DefModExtension_BlocksLineOfSight>())
            LOSBlockingDefs.Add(def);
    }
}

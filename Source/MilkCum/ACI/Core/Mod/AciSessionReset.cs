using MilkCum.ACI.Systems.Reproduction;
using MilkCum.Milk.Helpers;
using Verse;

namespace MilkCum.ACI.Core.Mod;

/// <summary>挂 EventHelper：切档 / 开新档时清空 ACI 进程级静态缓存。</summary>
[StaticConstructorOnStartup]
public static class AciSessionReset
{
    static AciSessionReset()
    {
        EventHelper.OnPostNewGame += Reset;
        EventHelper.OnPostLoadGame += Reset;
    }

    static void Reset()
    {
        if (!ModsConfig.BiotechActive) return;
        // 只清进程级静态缓存。BirthProcessorComponent 是 GameComponent，读档已由 ExposeData 恢复；
        // 若在 OnPostLoadGame 再 Reset，会丢掉存档里的待处理新生儿队列。
        BirthEventService.ResetSessionState();
        ACIMod.RelationshipService?.ClearCache();
        ACIMod.PreceptHandler?.ClearCache();
        ACIMod.RelationshipValidator?.ClearRelationshipCache();
    }
}

using ACI.Systems.Reproduction;
using MilkCum.Milk.Helpers;
using Verse;

namespace ACI.Core.Mod;

/// <summary>挂 EventHelper：切档 / 开新档时清空 ACI 进程级缓存。</summary>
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
		BirthEventService.ResetSessionState();
		ACIMod.RelationshipService?.ClearCache();
		ACIMod.PreceptHandler?.ClearCache();
		ACIMod.RelationshipValidator?.ClearRelationshipCache();
		Current.Game?.GetComponent<BirthProcessorComponent>()?.Reset();
	}
}

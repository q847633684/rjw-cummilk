using System.Collections.Generic;
using MilkCum.Milk.Givers;
using MilkCum.RJW;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>批量修剪会话级静态字典，避免长局 thingID 键堆积。见审查 Batch 2–4。</summary>
public static class EmTransientCache
{
	const int PruneIntervalTicks = 2500;
	static int _lastPruneTick = -99999;

	public static void PruneIfDue()
	{
		int now = Find.TickManager?.TicksGame ?? 0;
		// 读档/新开局 TicksGame 回退时强制再剪，避免 now - last 为负长期不修剪。
		if (now >= _lastPruneTick && now - _lastPruneTick < PruneIntervalTicks) return;
		_lastPruneTick = now;
		LactationSocialHelper.PruneTransientCaches(now);
		JobGiver_StealMilk.PruneTransientCaches(now);
		RjwBondageHelper.PruneTransientCaches(now);
		ExtensionHelper.PruneLactatingStateCache(now);
	}

	/// <summary>按「记录 tick」清理：now - value &gt;= maxAge 则删；now &lt; value 视为回退亦删。</summary>
	public static void PruneByLastTick(Dictionary<int, int> dict, int now, int maxAge)
	{
		if (dict == null || dict.Count == 0) return;
		List<int> stale = null;
		foreach (var kv in dict)
		{
			if (now < kv.Value || now - kv.Value >= maxAge)
			{
				stale ??= new List<int>();
				stale.Add(kv.Key);
			}
		}
		if (stale == null) return;
		for (int i = 0; i < stale.Count; i++)
			dict.Remove(stale[i]);
	}
}

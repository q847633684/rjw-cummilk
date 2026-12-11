using System.Collections.Generic;
using System.Linq;
using ACI.Core.Constants;
using ACI.Core.Utilities;
using RimWorld;
using Verse;

namespace ACI.Systems.Ideology;

public sealed class PreceptHandler
{
	private readonly ACI.Core.Utilities.LRUCache<string, bool> _cache;

	public PreceptHandler()
	{
		GameConstants.Cache.Initialize();
		_cache = new ACI.Core.Utilities.LRUCache<string, bool>(GameConstants.Cache.MaxPreceptCacheSize);
	}

	public bool PawnHasPrecept(Pawn pawn, string preceptDefName)
	{
		if (pawn?.Ideo == null || string.IsNullOrEmpty(preceptDefName) || !ModsConfig.IdeologyActive)
		{
			return false;
		}
		string key = $"{pawn.thingIDNumber}:{preceptDefName}";
		if (_cache.TryGetValue(key, out var value))
		{
			return value;
		}
		bool flag = CheckPreceptInternal(pawn, preceptDefName);
		_cache.Set(key, flag);
		return flag;
	}

	public void ClearCacheForPawn(Pawn pawn)
	{
		if (pawn == null)
		{
			return;
		}
		string value = $"{pawn.thingIDNumber}:";
		List<string> list = new List<string>();
		foreach (string key in _cache.Keys)
		{
			if (key.StartsWith(value))
			{
				list.Add(key);
			}
		}
		foreach (string item in list)
		{
			_cache.Remove(item);
		}
	}

	public void CleanupStaleEntries()
	{
		HashSet<string> hashSet = PawnsFinder.AllMapsWorldAndTemporary_Alive.Select((Pawn p) => p.thingIDNumber.ToString()).ToHashSet();
		List<string> list = new List<string>();
		foreach (string key in _cache.Keys)
		{
			int num = key.IndexOf(':');
			if (num > 0)
			{
				string item = key.Substring(0, num);
				if (!hashSet.Contains(item))
				{
					list.Add(key);
				}
			}
		}
		foreach (string item2 in list)
		{
			_cache.Remove(item2);
		}
	}

	public void ClearCache()
	{
		_cache.Clear();
	}

	private static bool CheckPreceptInternal(Pawn pawn, string preceptDefName)
	{
		return (pawn.Ideo?.PreceptsListForReading)?.Any((Precept precept) => precept?.def?.defName == preceptDefName) ?? false;
	}
}

using System.Collections.Generic;
using Verse;

namespace MilkCum.Milk.World;

/// <summary>认奶：按消费者 thingID 记录主产主与连续天数。见 记忆库/逻辑.md §12.15。</summary>
public class GameComponent_MilkFlavorMemory : GameComponent
{
	public class Entry : IExposable
	{
		public int producerId = -1;
		public int streakDays;
		public int lastAbsDay = -1;

		public void ExposeData()
		{
			Scribe_Values.Look(ref producerId, "producerId", -1);
			Scribe_Values.Look(ref streakDays, "streakDays", 0);
			Scribe_Values.Look(ref lastAbsDay, "lastAbsDay", -1);
		}
	}

	Dictionary<int, Entry> byConsumer = new();

	public GameComponent_MilkFlavorMemory(Game game) { }

	public static GameComponent_MilkFlavorMemory Get()
		=> Current.Game?.GetComponent<GameComponent_MilkFlavorMemory>();

	public Entry GetOrCreate(int consumerId)
	{
		if (!byConsumer.TryGetValue(consumerId, out var e))
		{
			e = new Entry();
			byConsumer[consumerId] = e;
		}
		return e;
	}

	public bool TryGet(int consumerId, out Entry e) => byConsumer.TryGetValue(consumerId, out e);

	public override void ExposeData()
	{
		base.ExposeData();
		Scribe_Collections.Look(ref byConsumer, "EM.MilkFlavorByConsumer", LookMode.Value, LookMode.Deep);
		byConsumer ??= new Dictionary<int, Entry>();
	}
}

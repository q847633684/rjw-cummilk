using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

/// <summary>读取 <see cref="Thought_Memory"/> 的生成时刻；兼容不同 Rim 版本字段名/可见性。</summary>
internal static class ThoughtMemorySpawnTick
{
	private static readonly FieldInfo SpawnTickOnMemory = AccessTools.Field(typeof(Thought_Memory), "spawnTick");

	internal static bool TryGet(Thought_Memory m, out int spawnTick)
	{
		if (m == null)
		{
			spawnTick = 0;
			return false;
		}

		if (SpawnTickOnMemory != null)
		{
			spawnTick = (int)SpawnTickOnMemory.GetValue(m);
			return true;
		}

		FieldInfo f = AccessTools.Field(m.GetType(), "spawnTick");
		if (f != null)
		{
			spawnTick = (int)f.GetValue(m);
			return true;
		}

		Traverse tr = Traverse.Create(m);
		if (tr.Field("spawnTick").FieldExists())
		{
			spawnTick = tr.Field("spawnTick").GetValue<int>();
			return true;
		}

		spawnTick = 0;
		return false;
	}
}

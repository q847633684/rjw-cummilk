using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Core.Settings;
using RimWorld;
using Verse;

namespace MilkCum.Fluids.Lactation.Helpers;

/// <summary>
/// 挤奶事件心情：被挤者 / 挤奶者 / 旁观；穿戴与性交吸奶走节流入口。
/// 见 记忆库/design/挤奶吸奶心情矩阵.md。
/// </summary>
public static class MilkingMoodHelper
{
	private const float ObserveRadius = 8f;

	/// <summary>穿戴挤奶：每游戏日最多写一次（防间隔脉冲刷）。</summary>
	public const int ApparelMilkingMoodCooldownTicks = GenDate.TicksPerDay;

	/// <summary>性交吸奶：约 0.25 日冷却（对齐短记忆时长，防 SexTick 刷）。</summary>
	public const int SexSucklingMoodCooldownTicks = GenDate.TicksPerDay / 4;

	private static readonly Dictionary<long, int> LastSexSucklingMoodTickByPair = new();

	/// <summary>EM 轨：被挤者 Allowed/Forced（及药物 Joy）。doer 为 null 时视为非自愿机挤。</summary>
	public static void ApplyEmMilkedPawnMoods(Pawn milked, Pawn doer)
	{
		if (milked?.needs?.mood?.thoughts?.memories == null || !milked.RaceProps.Humanlike)
			return;
		bool allowed = doer != null && MilkPermissionExtensions.IsAllowedMilking(milked, doer);
		if (allowed)
		{
			if (MilkCumDefOf.EM_AllowedMilking != null)
				milked.needs.mood.thoughts.memories.TryGainMemory(MilkCumDefOf.EM_AllowedMilking);
			if (milked.HasDrugInducedLactation() && MilkCumDefOf.EM_Prolactin_Joy != null)
				milked.needs.mood.thoughts.memories.TryGainMemory(MilkCumDefOf.EM_Prolactin_Joy);
		}
		else if (MilkCumDefOf.EM_ForcedMilking != null)
		{
			milked.needs.mood.thoughts.memories.TryGainMemory(MilkCumDefOf.EM_ForcedMilking);
		}
	}

	/// <summary>挤奶者专属记忆（doer≠产主）。</summary>
	public static void ApplyEmMilkerMoods(Pawn milked, Pawn doer)
	{
		if (milked == null || doer == null || doer == milked)
			return;
		if (doer.needs?.mood?.thoughts?.memories == null || !doer.RaceProps.Humanlike)
			return;
		bool allowed = MilkPermissionExtensions.IsAllowedMilking(milked, doer);
		ThoughtDef def = allowed ? MilkCumDefOf.EM_DidAllowedMilking : MilkCumDefOf.EM_DidForcedMilking;
		if (def != null)
			doer.needs.mood.thoughts.memories.TryGainMemory(def, milked);
	}

	/// <summary>挤奶旁观：附近成人注视产主 → 产主短记忆（对齐 NursingPrivacyHelper；排除挤奶者）。</summary>
	public static void TryApplyMilkingObserved(Pawn milked, Pawn excludeDoer = null)
	{
		if (!MilkCumSettings.enableMilkingPrivacyMood)
			return;
		if (milked?.needs?.mood?.thoughts?.memories == null || milked.MapHeld == null)
			return;
		if (!milked.RaceProps.Humanlike)
			return;
		bool anyAdultWatcher = false;
		foreach (Pawn p in milked.MapHeld.mapPawns.AllPawnsSpawned)
		{
			if (p == null || p == milked || p == excludeDoer || p.Destroyed)
				continue;
			if (!p.RaceProps.Humanlike || !p.IsAdult())
				continue;
			if (p.PositionHeld.DistanceTo(milked.PositionHeld) > ObserveRadius)
				continue;
			if (!GenSight.LineOfSight(milked.PositionHeld, p.PositionHeld, milked.MapHeld))
				continue;
			anyAdultWatcher = true;
			break;
		}
		if (!anyAdultWatcher)
			return;
		bool shameless = IsShamelessTrait(milked);
		ThoughtDef def = shameless ? MilkCumDefOf.EM_MilkingObserved_Shameless : MilkCumDefOf.EM_MilkingObserved;
		if (def != null)
			milked.needs.mood.thoughts.memories.TryGainMemory(def);
	}

	/// <summary>EM 全套：被挤者 + 挤奶者 + 旁观（机挤/Onahole 畜化关时用）。</summary>
	public static void ApplyEmMilkingEventMoods(Pawn milked, Pawn doer)
	{
		ApplyEmMilkedPawnMoods(milked, doer);
		ApplyEmMilkerMoods(milked, doer);
		TryApplyMilkingObserved(milked, doer);
	}

	/// <summary>
	/// 穿戴挤奶节流心情：自穿戴视为自挤/允许，写 <see cref="MilkCumDefOf.EM_AllowedMilking"/>（及药物 Joy）+ 旁观；
	/// 冷却由调用方持有 <paramref name="lastMoodTick"/>（建议存 Hediff）。
	/// </summary>
	public static bool TryApplyApparelMilkingMood(Pawn milked, ref int lastMoodTick)
	{
		if (milked?.needs?.mood?.thoughts?.memories == null || !milked.RaceProps.Humanlike)
			return false;
		int now = Find.TickManager.TicksGame;
		if (lastMoodTick >= 0 && now - lastMoodTick < ApparelMilkingMoodCooldownTicks)
			return false;
		lastMoodTick = now;

		// 自穿戴视为允许（不读 allowMilkingSelf，避免「未开自挤却 Forced」）
		if (MilkCumDefOf.EM_AllowedMilking != null)
			milked.needs.mood.thoughts.memories.TryGainMemory(MilkCumDefOf.EM_AllowedMilking);
		if (milked.HasDrugInducedLactation() && MilkCumDefOf.EM_Prolactin_Joy != null)
			milked.needs.mood.thoughts.memories.TryGainMemory(MilkCumDefOf.EM_Prolactin_Joy);
		TryApplyMilkingObserved(milked);
		return true;
	}

	/// <summary>
	/// 性交吸奶节流心情：首次成功吸/冷却过后写专用短记忆；勿每 SexTick 调用无节流路径。
	/// </summary>
	public static bool TryApplySexSucklingMood(Pawn suckler, Pawn feeder)
	{
		if (suckler == null || feeder == null || suckler == feeder)
			return false;
		int now = Find.TickManager.TicksGame;
		long key = PairKey(suckler.thingIDNumber, feeder.thingIDNumber);
		if (LastSexSucklingMoodTickByPair.TryGetValue(key, out int last) && now - last < SexSucklingMoodCooldownTicks)
			return false;
		LastSexSucklingMoodTickByPair[key] = now;
		PruneSexSucklingMoodCache(now);

		if (suckler.needs?.mood?.thoughts?.memories != null && suckler.RaceProps.Humanlike
		    && MilkCumDefOf.EM_SexSuckledBy != null)
			suckler.needs.mood.thoughts.memories.TryGainMemory(MilkCumDefOf.EM_SexSuckledBy, feeder);

		if (feeder.needs?.mood?.thoughts?.memories != null && feeder.RaceProps.Humanlike
		    && MilkCumDefOf.EM_SexNursedSomeone != null)
			feeder.needs.mood.thoughts.memories.TryGainMemory(MilkCumDefOf.EM_SexNursedSomeone, suckler);

		return true;
	}

	private static long PairKey(int a, int b) => ((long)a << 32) | (uint)b;

	private static void PruneSexSucklingMoodCache(int now)
	{
		if (LastSexSucklingMoodTickByPair.Count < 256)
			return;
		List<long> stale = null;
		foreach (var kv in LastSexSucklingMoodTickByPair)
		{
			if (now - kv.Value > SexSucklingMoodCooldownTicks * 4)
			{
				stale ??= new List<long>();
				stale.Add(kv.Key);
			}
		}
		if (stale == null) return;
		foreach (long k in stale)
			LastSexSucklingMoodTickByPair.Remove(k);
	}

	private static bool IsShamelessTrait(Pawn pawn)
	{
		if (pawn.story?.traits?.allTraits == null)
			return false;
		foreach (Trait t in pawn.story.traits.allTraits)
		{
			string n = t?.def?.defName;
			if (n is "Nudist" or "Masochist" or "Bloodlust" or "Psychopath")
				return true;
		}
		return false;
	}
}

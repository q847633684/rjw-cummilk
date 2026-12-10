using System.Collections.Generic;
using Cumpilation.Cumflation;
using Cumpilation.Leaking;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;

namespace MilkCum.RJW;

/// <summary>
/// RJW 拘束/Hololock 联动（核验自 rjw 1.6 Source：CompHoloCryptoStamped.key / matches；
/// Genital_Helper.hands_blocked / genitals_blocked；bondage_gear_extensions.has_lock）。
/// 见 记忆库/逻辑.md §12.17。
/// </summary>
public static class RjwBondageHelper
{
	public const int TempUnlockTicks = 100;
	const int LeakCooldownTicks = 2500;

	/// <summary>临时开锁：起始 tick + 开锁发起者；仅同 actor 在窗内可经 CanAccess 放行。</summary>
	static readonly Dictionary<int, (int start, int actorId)> TempUnlockStart = new();
	static readonly Dictionary<int, int> LeakLastTick = new();
	const int TempUnlockWindowTicks = 60000;

	internal static void PruneTransientCaches(int now)
	{
		if (TempUnlockStart.Count > 0)
		{
			List<int> stale = null;
			foreach (var kv in TempUnlockStart)
			{
				int start = kv.Value.start;
				if (now < start || now - start >= TempUnlockWindowTicks)
				{
					stale ??= new List<int>();
					stale.Add(kv.Key);
				}
			}
			if (stale != null)
				for (int i = 0; i < stale.Count; i++)
					TempUnlockStart.Remove(stale[i]);
		}
		EmTransientCache.PruneByLastTick(LeakLastTick, now, LeakCooldownTicks * 4);
	}

	public static bool Active => ModsConfig.IsActive("rim.job.world");

	public static bool HasMatchingHolokey(Pawn actor, Apparel lockedGear)
	{
		if (!Active || actor == null || lockedGear == null) return false;
		var gearStamp = lockedGear.TryGetComp<CompHoloCryptoStamped>();
		if (gearStamp == null) return !lockedGear.has_lock();

		// RJW 1.6：钥匙 defName 确为 Holokey；排除装备自身 / bondage_gear
		bool Match(Thing t)
		{
			if (t == null || t == lockedGear) return false;
			if (t.def?.defName != "Holokey") return false;
			if (t is Apparel || t.def is bondage_gear_def) return false;
			var ks = t.TryGetComp<CompHoloCryptoStamped>();
			return ks != null && gearStamp.matches(ks);
		}

		if (actor.inventory?.innerContainer != null)
		{
			foreach (Thing t in actor.inventory.innerContainer)
				if (Match(t)) return true;
		}
		if (actor.carryTracker?.CarriedThing != null && Match(actor.carryTracker.CarriedThing))
			return true;
		return false;
	}

	public static bool WearingArmbinder(Pawn p)
	{
		if (!Active || p == null) return false;
		try { return Genital_Helper.hands_blocked(p); }
		catch { return false; }
	}

	public static bool WearingGenitalChastity(Pawn p)
	{
		if (!Active || p == null) return false;
		try { return Genital_Helper.genitals_blocked(p); }
		catch { return false; }
	}

	public static Apparel GetWornBreastChastityBra(Pawn p)
	{
		if (!Active || p?.apparel?.WornApparel == null || EMDefOf.EM_BreastChastityBra == null)
			return null;
		for (int i = 0; i < p.apparel.WornApparel.Count; i++)
		{
			Apparel a = p.apparel.WornApparel[i];
			if (a?.def == EMDefOf.EM_BreastChastityBra)
				return a;
		}
		return null;
	}

	public static Apparel GetWornLockedPortablePump(Pawn p)
	{
		if (!Active || p?.apparel?.WornApparel == null || EMDefOf.EM_LockedPortableBreastPump == null)
			return null;
		for (int i = 0; i < p.apparel.WornApparel.Count; i++)
		{
			Apparel a = p.apparel.WornApparel[i];
			if (a?.def == EMDefOf.EM_LockedPortableBreastPump)
				return a;
		}
		return null;
	}

	/// <summary>物理仍锁着（无任何临时开锁）。扣池 / 自手挤 / 渗漏风险用。</summary>
	public static bool IsBreastChastityLocked(Pawn wearer)
	{
		Apparel bra = GetWornBreastChastityBra(wearer);
		if (bra == null) return false;
		if (IsTemporarilyUnlockedAny(bra)) return false;
		return !Active || bra.has_lock() || bra.TryGetComp<CompHoloCryptoStamped>() != null;
	}

	/// <summary>是否存在仍有效的临时开锁（物理开锁窗，不看 actor）。</summary>
	public static bool IsTemporarilyUnlockedAny(Apparel gear)
	{
		if (gear == null) return false;
		int id = gear.thingIDNumber;
		int now = Find.TickManager.TicksGame;
		if (!TempUnlockStart.TryGetValue(id, out var entry)) return false;
		if (now >= entry.start && now - entry.start < TempUnlockWindowTicks)
			return true;
		TempUnlockStart.Remove(id);
		return false;
	}

	/// <summary>仅开锁发起者在时间窗内视为可经权限放行。</summary>
	public static bool IsTemporarilyUnlocked(Apparel gear, Pawn actor)
	{
		if (gear == null || actor == null) return false;
		int id = gear.thingIDNumber;
		int now = Find.TickManager.TicksGame;
		if (!TempUnlockStart.TryGetValue(id, out var entry)) return false;
		if (now < entry.start || now - entry.start >= TempUnlockWindowTicks)
		{
			TempUnlockStart.Remove(id);
			return false;
		}
		return entry.actorId == actor.thingIDNumber;
	}

	public static void BeginTemporaryUnlock(Apparel gear, Pawn actor)
	{
		if (gear == null || actor == null) return;
		TempUnlockStart[gear.thingIDNumber] = (Find.TickManager.TicksGame, actor.thingIDNumber);
	}

	public static void EndTemporaryUnlock(Apparel gear)
	{
		if (gear == null) return;
		TempUnlockStart.Remove(gear.thingIDNumber);
	}

	/// <summary>actor 能否接触 wearer 的胸部（挤奶/吸奶）。自手挤另见 AllowSelfHand。</summary>
	public static bool CanAccessBreasts(Pawn actor, Pawn wearer, out string failKey)
	{
		failKey = null;
		Apparel bra = GetWornBreastChastityBra(wearer);
		if (bra == null) return true;
		if (IsTemporarilyUnlocked(bra, actor)) return true;
		if (actor != null && HasMatchingHolokey(actor, bra)) return true;
		failKey = "EM.FailBreastChastityLocked";
		return false;
	}

	public static bool NeedsKeyUnlockToil(Pawn actor, Pawn wearer)
	{
		Apparel bra = GetWornBreastChastityBra(wearer);
		if (bra == null || IsTemporarilyUnlocked(bra, actor)) return false;
		return actor != null && HasMatchingHolokey(actor, bra);
	}

	public static Apparel BraNeedingUnlock(Pawn wearer) => GetWornBreastChastityBra(wearer);

	public static void TryGiveKeyholderRelief(Pawn keyholder, Pawn locked)
	{
		if (keyholder == null || locked == null || EMDefOf.EM_KeyholderExclusiveRelief == null) return;
		if (keyholder.needs?.mood?.thoughts?.memories == null) return;
		bool bond = keyholder.IsLovePartnerOf(locked);
		if (!bond && EMDefOf.EM_ExclusiveNursingBond != null)
		{
			var mems = locked.needs?.mood?.thoughts?.memories?.Memories;
			if (mems != null)
			{
				for (int i = 0; i < mems.Count; i++)
				{
					Thought_Memory m = mems[i];
					if (m?.def == EMDefOf.EM_ExclusiveNursingBond && m.otherPawn == keyholder)
					{
						bond = true;
						break;
					}
				}
			}
		}
		if (!bond) return;
		keyholder.needs.mood.thoughts.memories.TryGainMemory(EMDefOf.EM_KeyholderExclusiveRelief, locked);
		locked.needs?.mood?.thoughts?.memories?.TryGainMemory(EMDefOf.EM_KeyholderExclusiveRelief, keyholder);
	}

	/// <summary>贞操带脱下后集中排出部分 Cumflation。</summary>
	public static void OnApparelRemoved(Pawn pawn, Apparel apparel)
	{
		if (!Active || pawn == null || apparel == null) return;
		EndTemporaryUnlock(apparel);
		if (apparel.def is not bondage_gear_def bg) return;
		if (!bg.blocks_penis && !bg.blocks_vagina) return;

		Hediff cumflation = null;
		try { cumflation = CumflationUtility.TryGetCumflationHediff(pawn); }
		catch { /* RJW/Cumpilation 未就绪 */ }
		if (cumflation == null || cumflation.Severity < 0.05f) return;

		float drop = Mathf.Min(cumflation.Severity, 0.2f + cumflation.Severity * 0.25f);
		cumflation.Severity = Mathf.Max(0f, cumflation.Severity - drop);
		if (pawn.MapHeld == null) return;
		ThingDef filth = DefDatabase<ThingDef>.GetNamedSilentFail("FilthCum")
			?? DefDatabase<ThingDef>.GetNamedSilentFail("Filth_Cum")
			?? ThingDefOf.Filth_Vomit;
		if (filth != null)
			FilthMaker.TryMakeFilth(pawn.PositionHeld, pawn.MapHeld, filth, Mathf.Clamp(Mathf.CeilToInt(drop * 4f), 1, 3));
	}

	/// <summary>高压渗漏：贞操带胀腹或胸部罩满池。</summary>
	public static void TickLockedLeak(Pawn pawn)
	{
		if (!Active || pawn?.Map == null || !pawn.Spawned) return;
		int now = Find.TickManager.TicksGame;
		int id = pawn.thingIDNumber;
		if (LeakLastTick.TryGetValue(id, out int last)
			&& now >= last && now - last < LeakCooldownTicks)
			return;

		bool chastityHigh = false;
		if (WearingGenitalChastity(pawn))
		{
			Hediff cf = null;
			try { cf = CumflationUtility.TryGetCumflationHediff(pawn); } catch { /* ignore */ }
			chastityHigh = cf != null && cf.Severity >= 0.95f;
		}

		bool braHigh = false;
		Apparel bra = GetWornBreastChastityBra(pawn);
		if (bra != null && !IsTemporarilyUnlockedAny(bra))
		{
			var milk = pawn.CompEquallyMilkable();
			braHigh = milk != null && milk.Fullness >= milk.maxFullness * 0.95f;
		}

		if (!chastityHigh && !braHigh) return;
		if (!Rand.Chance(0.15f)) return;

		LeakLastTick[id] = now;
		ThingDef filthDef = braHigh
			? (EMDefOf.EM_HumanMilkFilth ?? DefDatabase<ThingDef>.GetNamedSilentFail("EM_HumanMilkFilth"))
			: (DefDatabase<ThingDef>.GetNamedSilentFail("FilthCum")
				?? DefDatabase<ThingDef>.GetNamedSilentFail("Filth_Cum")
				?? ThingDefOf.Filth_Vomit);
		if (filthDef != null)
			FilthMaker.TryMakeFilth(pawn.Position, pawn.Map, filthDef, 1);

		var excludes = new List<Pawn> { pawn };
		if (LeakCum_PrivacyUtil.CanSeeDeflateSpot(excludes, pawn.Position, pawn.Map, out _)
			&& !LactationSocialHelper.ExemptsLivestockShame(pawn)
			&& EMDefOf.EM_LockedLeakPublicShame != null)
		{
			pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(EMDefOf.EM_LockedLeakPublicShame);
		}
	}

	/// <summary>胸部罩锁定时轻度抬炎症/乳腺炎风险倍率。</summary>
	public static float LockedBraRiskMult(Pawn p)
		=> IsBreastChastityLocked(p) ? 1.25f : 1f;

	public static bool ForcesLivestockThought(Pawn p)
		=> GetWornLockedPortablePump(p) != null;
}

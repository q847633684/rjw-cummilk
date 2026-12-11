using System.Collections.Generic;
using MilkCum.Milk.Comps;
using MilkCum.RJW;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Helpers;

/// <summary>生殖器接触动作。见 记忆库/逻辑.md §12.17。</summary>
public enum GenitalAccessKind
{
	Contact,
	Deflate,
	ExtractCum,
	TogglePump,
}

/// <summary>
/// 精/阴侧权限门面：密封/钥 → 关吸精/吸阴泵；Prepare=关泵+临时开锁。
/// TogglePump → <see cref="BondagePumpToggleAuth"/>。对称 <see cref="BreastAccess"/>。
/// </summary>
public static class GenitalAccess
{
	public static bool WearerHasAccessGate(Pawn wearer)
	{
		if (wearer == null) return false;
		if (RjwBondageHelper.GetWornLockedCumPump(wearer) != null) return true;
		if (RjwBondageHelper.GetWornLockedVaginaPump(wearer) != null) return true;
		if (wearer.apparel?.WornApparel == null) return false;
		for (int i = 0; i < wearer.apparel.WornApparel.Count; i++)
		{
			Apparel a = wearer.apparel.WornApparel[i];
			if (a?.def is not rjw.bondage_gear_def bg) continue;
			if (bg.blocks_penis || bg.blocks_vagina) return true;
		}
		return false;
	}

	/// <summary>封精钥门 + 开着的吸精/吸阴泵能否被关掉。</summary>
	public static bool CanReachGenitals(Pawn actor, Pawn wearer, out string failKey)
	{
		failKey = null;
		if (actor == null || wearer == null)
		{
			failKey = "EM.FailGenitalChastityLocked";
			return false;
		}
		if (RjwBondageHelper.WearingGenitalChastity(wearer)
			&& !RjwBondageHelper.CanUnlockAllGenitalSeals(actor, wearer))
		{
			failKey = "EM.FailGenitalChastityLocked";
			return false;
		}
		if (!Comp_PortableCumPump.CanActorStopCumPumpForAccess(wearer, actor))
		{
			failKey = "EM.FailGenitalChastityLocked";
			return false;
		}
		if (!Comp_PortableVaginaPump.CanActorStopVaginaPumpForAccess(wearer, actor))
		{
			failKey = "EM.FailGenitalChastityLocked";
			return false;
		}
		return true;
	}

	public static bool Can(GenitalAccessKind kind, Pawn actor, Pawn wearer, out string failKey)
	{
		failKey = null;
		if (actor == null || wearer == null)
		{
			failKey = "EM.FailGenitalChastityLocked";
			return false;
		}

		if (kind == GenitalAccessKind.TogglePump)
		{
			Apparel cum = Comp_PortableCumPump.GetWornCumPump(wearer);
			Apparel vag = Comp_PortableVaginaPump.GetWornVaginaPump(wearer);
			Apparel pump = cum ?? vag;
			bool lockedCum = cum?.TryGetComp<Comp_PortableCumPump>() is { IsLockedPump: true };
			bool lockedVag = vag?.TryGetComp<Comp_PortableVaginaPump>() is { IsLockedPump: true };
			if (pump == null || (!lockedCum && !lockedVag))
			{
				failKey = "EM.PortableCumPumpToggleDenied";
				return false;
			}
			if (!BondagePumpToggleAuth.CanOperate(actor, wearer, pump))
			{
				failKey = lockedVag && !lockedCum
					? "EM.PortableVaginaPumpNeedKeyOperator"
					: "EM.PortableCumPumpNeedKeyOperator";
				return false;
			}
			return true;
		}

		return CanReachGenitals(actor, wearer, out failKey);
	}

	public static bool ShouldFail(Pawn actor, Pawn wearer)
		=> !CanReachGenitals(actor, wearer, out _);

	public static IEnumerable<Toil> Prepare(Pawn actor, Pawn wearer, JobDriver driver)
	{
		bool resumeCum = false;
		bool resumeVag = false;
		yield return Toils_General.Do(delegate
		{
			if (!Comp_PortableCumPump.TryStopCumPumpForAccess(wearer, actor, out bool wasCum)
				|| !Comp_PortableVaginaPump.TryStopVaginaPumpForAccess(wearer, actor, out bool wasVag))
			{
				driver.EndJobWith(JobCondition.Incompletable);
				return;
			}
			resumeCum = wasCum;
			resumeVag = wasVag;
		});
		foreach (Toil t in BondageMilkingToils.MaybeTempUnlockGenital(actor, wearer, driver))
			yield return t;
		driver.AddFinishAction(delegate
		{
			Comp_PortableCumPump.TryResumeCumPumpAfterAccess(wearer, resumeCum);
			Comp_PortableVaginaPump.TryResumeVaginaPumpAfterAccess(wearer, resumeVag);
		});
	}

	/// <summary>手术等非 Toil：关泵 + 立即临时开锁；finally 调 EndImmediateSession。</summary>
	public static bool TryBeginImmediateSession(Pawn actor, Pawn wearer, List<Apparel> unlockedOut, out bool resumePump)
	{
		resumePump = false;
		unlockedOut?.Clear();
		if (!CanReachGenitals(actor, wearer, out _)) return false;
		if (!Comp_PortableCumPump.TryStopCumPumpForAccess(wearer, actor, out bool resumeCum)) return false;
		if (!Comp_PortableVaginaPump.TryStopVaginaPumpForAccess(wearer, actor, out bool resumeVag)) return false;
		// 两泵贴肤互斥；OR 给旧调用方，End 时两边 TryResume 对未穿侧 no-op。
		resumePump = resumeCum || resumeVag;
		if (unlockedOut == null) return true;
		RjwBondageHelper.CollectGenitalSealsNeedingUnlock(actor, wearer, unlockedOut);
		for (int i = 0; i < unlockedOut.Count; i++)
		{
			Apparel gear = unlockedOut[i];
			if (gear == null || gear.Destroyed) continue;
			RjwBondageHelper.BeginTemporaryUnlock(gear, actor);
		}
		if (unlockedOut.Count > 0)
			RjwBondageHelper.TryGiveKeyholderRelief(actor, wearer);
		return true;
	}

	public static void EndImmediateSession(List<Apparel> unlocked, Pawn wearer, bool resumePump)
	{
		if (unlocked != null)
		{
			for (int i = 0; i < unlocked.Count; i++)
				RjwBondageHelper.EndTemporaryUnlock(unlocked[i]);
			unlocked.Clear();
		}
		Comp_PortableCumPump.TryResumeCumPumpAfterAccess(wearer, resumePump);
		Comp_PortableVaginaPump.TryResumeVaginaPumpAfterAccess(wearer, resumePump);
	}
}

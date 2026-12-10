using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.RJW;

/// <summary>钥匙临时开锁：Wait 读条后 Do 开锁；重锁挂 JobDriver.AddFinishAction（中断也扣锁）。</summary>
public static class BondageMilkingToils
{
	static readonly List<Apparel> SealsBuf = new(2);

	public static IEnumerable<Toil> MaybeTempUnlock(Pawn actor, Pawn wearer, JobDriver driver)
	{
		SealsBuf.Clear();
		RjwBondageHelper.CollectSealsNeedingUnlock(actor, wearer, SealsBuf);
		if (SealsBuf.Count == 0)
			yield break;

		// 拷一份：Toil 闭包跨 tick，不能抓静态缓冲
		List<Apparel> seals = new(SealsBuf);

		Toil wait = Toils_General.Wait(RjwBondageHelper.TempUnlockTicks);
		wait.WithProgressBarToilDelay(TargetIndex.A);
		yield return wait;
		yield return Toils_General.Do(delegate
		{
			for (int i = 0; i < seals.Count; i++)
			{
				Apparel gear = seals[i];
				if (gear == null || gear.Destroyed) continue;
				RjwBondageHelper.BeginTemporaryUnlock(gear, actor);
			}
			RjwBondageHelper.TryGiveKeyholderRelief(actor, wearer);
		});
		driver.AddFinishAction(delegate
		{
			for (int i = 0; i < seals.Count; i++)
				RjwBondageHelper.EndTemporaryUnlock(seals[i]);
		});
	}

	public static bool ShouldFailBreastLocked(Pawn actor, Pawn wearer)
		=> !RjwBondageHelper.CanAccessBreasts(actor, wearer, out _);

	public static void ReportBreastLockedFail()
		=> JobFailReason.Is("EM.FailBreastChastityLocked".Translate());

	/// <summary>精侧临时开锁：关着的吸精泵 + 其它挡精 Hololock 件。</summary>
	public static IEnumerable<Toil> MaybeTempUnlockGenital(Pawn actor, Pawn wearer, JobDriver driver)
	{
		SealsBuf.Clear();
		RjwBondageHelper.CollectGenitalSealsNeedingUnlock(actor, wearer, SealsBuf);
		if (SealsBuf.Count == 0)
			yield break;

		List<Apparel> seals = new(SealsBuf);
		Toil wait = Toils_General.Wait(RjwBondageHelper.TempUnlockTicks);
		wait.WithProgressBarToilDelay(TargetIndex.A);
		yield return wait;
		yield return Toils_General.Do(delegate
		{
			for (int i = 0; i < seals.Count; i++)
			{
				Apparel gear = seals[i];
				if (gear == null || gear.Destroyed) continue;
				RjwBondageHelper.BeginTemporaryUnlock(gear, actor);
			}
			RjwBondageHelper.TryGiveKeyholderRelief(actor, wearer);
		});
		driver.AddFinishAction(delegate
		{
			for (int i = 0; i < seals.Count; i++)
				RjwBondageHelper.EndTemporaryUnlock(seals[i]);
		});
	}
}

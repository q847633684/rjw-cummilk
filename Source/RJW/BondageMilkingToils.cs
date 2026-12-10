using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.RJW;

/// <summary>钥匙临时开锁：Wait 读条后 Do 开锁；重锁挂 JobDriver.AddFinishAction（中断也扣锁）。</summary>
public static class BondageMilkingToils
{
	public static IEnumerable<Toil> MaybeTempUnlock(Pawn actor, Pawn wearer, JobDriver driver)
	{
		if (!RjwBondageHelper.NeedsKeyUnlockToil(actor, wearer))
			yield break;

		Apparel bra = RjwBondageHelper.BraNeedingUnlock(wearer);
		Toil wait = Toils_General.Wait(RjwBondageHelper.TempUnlockTicks);
		wait.WithProgressBarToilDelay(TargetIndex.A);
		yield return wait;
		yield return Toils_General.Do(delegate
		{
			RjwBondageHelper.BeginTemporaryUnlock(bra, actor);
			RjwBondageHelper.TryGiveKeyholderRelief(actor, wearer);
		});
		driver.AddFinishAction(delegate { RjwBondageHelper.EndTemporaryUnlock(bra); });
	}

	public static bool ShouldFailBreastLocked(Pawn actor, Pawn wearer)
		=> !RjwBondageHelper.CanAccessBreasts(actor, wearer, out _);

	public static void ReportBreastLockedFail()
		=> JobFailReason.Is("EM.FailBreastChastityLocked".Translate());
}

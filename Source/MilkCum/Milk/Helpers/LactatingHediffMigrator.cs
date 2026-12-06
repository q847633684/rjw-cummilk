using System.Collections.Generic;
using MilkCum.Milk.Comps;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>
/// 中途安装 / 旧存档：Lactating 仍以 HediffWithComps 实例化时，换成 HediffWithComps_EqualMilkingLactating（审查 2.3 / 复审 N1）。
/// </summary>
public static class LactatingHediffMigrator
{
	/// <summary>迁移期间 RemoveHediff 时跳过 ClearPools，避免奶池被清空后无法用 SetFullness 恢复。</summary>
	public static bool SuppressPoolClearOnLactatingRemove;

	public static void MigrateAll()
	{
		if (HediffDefOf.Lactating == null) return;
		HediffDefOf.Lactating.hediffClass = typeof(HediffWithComps_EqualMilkingLactating);

		List<Pawn> pawns = PawnsFinder.AllMapsAndWorld_Alive;
		if (pawns == null) return;

		int migrated = 0;
		SuppressPoolClearOnLactatingRemove = true;
		try
		{
			foreach (Pawn pawn in pawns)
			{
				if (pawn?.health?.hediffSet == null) continue;
				Hediff old = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Lactating);
				if (old == null) continue;
				if (old is HediffWithComps_EqualMilkingLactating) continue;

				float severity = old.Severity;
				BodyPartRecord part = old.Part;
				float charge = 0f;
				float lactationL = 0f;
				if (old is HediffWithComps withComps)
				{
					foreach (HediffComp c in withComps.comps)
					{
						if (c is HediffComp_Chargeable chargeable)
							charge = chargeable.Charge;
						if (c is HediffComp_EqualMilkingLactating em)
							lactationL = em.CurrentLactationAmount;
					}
				}

				var milk = pawn.CompEquallyMilkable();
				CompEquallyMilkable.PoolSnapshot? snap = milk != null
					? milk.CapturePoolSnapshot()
					: (CompEquallyMilkable.PoolSnapshot?)null;

				pawn.health.RemoveHediff(old);
				Hediff neu = HediffMaker.MakeHediff(HediffDefOf.Lactating, pawn, part);
				neu.Severity = severity;
				if (neu is HediffWithComps neuComps)
				{
					foreach (HediffComp c in neuComps.comps)
					{
						if (c is HediffComp_EqualMilkingLactating em)
						{
							float L = lactationL > 0f ? lactationL : severity;
							em.RestoreLactationAmount(L);
							break;
						}
					}
				}
				pawn.health.AddHediff(neu, part);

				if (milk != null)
				{
					if (snap.HasValue)
						milk.RestorePoolSnapshot(snap.Value);
					else if (charge > 0f)
						milk.ReplaceFullnessFromZero(charge);
				}
				migrated++;
			}
		}
		finally
		{
			SuppressPoolClearOnLactatingRemove = false;
		}

		if (migrated > 0)
			Log.Message($"[MilkCum] Migrated {migrated} Lactating hediff(s) to EqualMilking class.");
	}
}

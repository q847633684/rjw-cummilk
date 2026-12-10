using System.Collections.Generic;
using System.Linq;
using Cumpilation.Cumflation;
using Cumpilation.Gathering;
using MilkCum.RJW;
using RimWorld;
using rjw;
using Verse;

namespace Cumpilation.Leaking
{
	public class Recipe_ExtractCum : Recipe_Surgery
	{
		public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
		{
			if (thing is Pawn pawn)
			{
				Hediff cf = CumflationUtility.TryGetCumflationHediff(pawn);
				if (cf == null || cf.Severity <= 0f)
					return false;
				// 封精：仅当全部锁具可由 Holokey 管理时仍显示账单（术者须持钥）
				if (RjwBondageHelper.WearingGenitalChastity(pawn)
					&& !RjwBondageHelper.AllGenitalSealsHolokeyManaged(pawn))
					return false;
			}
			return base.AvailableOnNow(thing, part);
		}

		public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
		{
			if (pawn == null || billDoer == null) return;

			List<Apparel> unlocked = null;
			if (RjwBondageHelper.WearingGenitalChastity(pawn))
			{
				if (!RjwBondageHelper.CanUnlockAllGenitalSeals(billDoer, pawn))
				{
					Messages.Message("EM.FailGenitalChastityLocked".Translate(), pawn, MessageTypeDefOf.RejectInput, false);
					return;
				}
				unlocked = new List<Apparel>(2);
				RjwBondageHelper.CollectGenitalSealsNeedingUnlock(billDoer, pawn, unlocked);
				for (int i = 0; i < unlocked.Count; i++)
				{
					Apparel gear = unlocked[i];
					if (gear == null || gear.Destroyed) continue;
					RjwBondageHelper.BeginTemporaryUnlock(gear, billDoer);
				}
				if (unlocked.Count > 0)
					RjwBondageHelper.TryGiveKeyholderRelief(billDoer, pawn);
			}

			try
			{
				if (RjwBondageHelper.WearingGenitalChastity(pawn))
					return;

				Hediff cumflationHediff = CumflationUtility.TryGetCumflationHediff(pawn);
				if (cumflationHediff == null || cumflationHediff.Severity <= 0f)
					return;

				List<FluidSource> sources = cumflationHediff.TryGetComp<HediffComp_SourceStorage>()?.sources;
				if (!sources.NullOrEmpty())
				{
					float amountTotal = 0f;
					foreach (FluidSource source in sources)
						amountTotal += source.amount;
					foreach (FluidSource source in sources)
						SpawnCum(pawn, billDoer, source.fluid, cumflationHediff.Severity * (source.amount / amountTotal));
				}
				else
				{
					SpawnCum(pawn, billDoer, DefOfs.Cum, cumflationHediff.Severity);
				}
				pawn.health.RemoveHediff(cumflationHediff);
			}
			finally
			{
				if (unlocked != null)
				{
					for (int i = 0; i < unlocked.Count; i++)
						RjwBondageHelper.EndTemporaryUnlock(unlocked[i]);
				}
			}
		}

		private void SpawnCum(Pawn pawn, Pawn billDoer, SexFluidDef fluid, float severity)
		{
			float fluidAmount = CumflationUtility.FluidAmountRequiredToCumflatePawn(pawn, fluid) * severity * Settings.DeflateMult;
			if (!GatheringUtility.TryGetItemStep(fluid, out float fluidPerItem, out ThingDef itemDef)) return;
			int count = (int)(fluidAmount / fluidPerItem);
			if (count <= 0) return;
			Thing thing = ThingMaker.MakeThing(itemDef);
			thing.stackCount = count;
			GenPlace.TryPlaceThing(thing, billDoer.PositionHeld, billDoer.MapHeld, ThingPlaceMode.Near);
		}
	}
}

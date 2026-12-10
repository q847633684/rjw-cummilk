using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>配方完成时继承产主/质量/风味；冻存劣质在选料阶段拦截，Postfix 仅销毁无盖章新件。</summary>
[HarmonyPatch(typeof(Bill_Production), nameof(Bill_Production.Notify_IterationCompleted))]
public static class Bill_Production_Notify_IterationCompleted_Patch
{
	[HarmonyPostfix]
	public static void Postfix(Bill_Production __instance, Pawn billDoer, List<Thing> ingredients)
	{
		if (billDoer?.Map == null || ingredients == null || __instance?.recipe?.products == null) return;

		CompShowProducer source = null;
		MilkFlavorOrigin ingredientFlavor = MilkFlavorOrigin.None;
		foreach (Thing t in ingredients)
		{
			if (t?.def == null) continue;
			if (ingredientFlavor == MilkFlavorOrigin.None)
			{
				var fo = CompShowProducer.FlavorFromDef(t.def);
				if (fo != MilkFlavorOrigin.None)
					ingredientFlavor = fo;
			}
			var comp = t.TryGetComp<CompShowProducer>();
			if (comp == null) continue;
			if (comp.producer != null) { source = comp; break; }
			if (comp.producerKind != null && source == null) source = comp;
			if (ingredientFlavor == MilkFlavorOrigin.None && comp.flavorOrigin != MilkFlavorOrigin.None)
				ingredientFlavor = comp.flavorOrigin;
		}
		float ingredientQuality = MilkQualityHelper.MinIngredientQuality(ingredients);
		bool pasteurize = EMDefOf.EM_PasteurizeHumanMilk != null
			&& __instance.recipe == EMDefOf.EM_PasteurizeHumanMilk;
		bool packFrozen = EMDefOf.EM_PackFrozenBreastMilk != null
			&& __instance.recipe == EMDefOf.EM_PackFrozenBreastMilk;
		// 选料阶段应已拦住；此处仅销毁刚产出的无盖章新袋，不误删旁侧已盖章冻奶
		if (packFrozen && EqualMilkingSettings.enableMilkQuality
			&& (ingredientQuality < 0f || !MilkQualityHelper.IsGood(ingredientQuality)))
		{
			Messages.Message("EM.FrozenMilkRequiresGood".Translate(), MessageTypeDefOf.RejectInput, false);
			int want = ProductCount(__instance.recipe, EMDefOf.EM_FrozenBreastMilk);
			DestroyUnstampedNewProducts(__instance, billDoer, EMDefOf.EM_FrozenBreastMilk, want);
			return;
		}
		if (source == null && ingredientQuality < 0f && !pasteurize
			&& ingredientFlavor == MilkFlavorOrigin.None)
			return;

		var productDefs = __instance.recipe.products;
		if (productDefs == null) return;

		var cells = new List<IntVec3> { billDoer.Position };
		if (__instance.billStack?.billGiver is Building b)
		{
			IntVec3 ic = b.InteractionCell;
			if (!cells.Contains(ic)) cells.Add(ic);
		}

		foreach (IntVec3 cell in cells)
		foreach (Thing thing in billDoer.Map.thingGrid.ThingsAt(cell))
		{
			if (thing?.def == null) continue;
			bool isProduct = false;
			for (int i = 0; i < productDefs.Count; i++)
			{
				if (productDefs[i].thingDef == thing.def) { isProduct = true; break; }
			}
			if (!isProduct) continue;
			var comp = thing.TryGetComp<CompShowProducer>();
			if (comp == null) continue;
			if (source != null)
			{
				comp.producer = source.producer;
				comp.producerKind = source.producerKind;
				comp.isColostrum = source.isColostrum;
				if (source.flavorOrigin != MilkFlavorOrigin.None)
					comp.ApplyFlavorStamp(source.flavorOrigin);
			}
			if (comp.flavorOrigin == MilkFlavorOrigin.None && ingredientFlavor != MilkFlavorOrigin.None)
				comp.ApplyFlavorStamp(ingredientFlavor);
			if (comp.flavorOrigin == MilkFlavorOrigin.None)
			{
				for (int i = 0; i < ingredients.Count; i++)
				{
					var fo = CompShowProducer.FlavorFromDef(ingredients[i]?.def);
					if (fo != MilkFlavorOrigin.None)
					{
						comp.ApplyFlavorStamp(fo);
						break;
					}
				}
			}
			if (EqualMilkingSettings.enableMilkQuality && (ingredientQuality >= 0f || pasteurize))
			{
				float q = ingredientQuality >= 0f ? ingredientQuality : 0.55f;
				if (pasteurize)
					q = System.Math.Max(q, 0.55f);
				comp.milkQuality = q;
			}
		}
	}

	static int ProductCount(RecipeDef recipe, ThingDef productDef)
	{
		if (recipe?.products == null || productDef == null) return 1;
		for (int i = 0; i < recipe.products.Count; i++)
		{
			if (recipe.products[i].thingDef == productDef)
				return System.Math.Max(1, recipe.products[i].count);
		}
		return 1;
	}

	/// <summary>只销毁无产主且未盖质量的新件，且不超过 count。</summary>
	static void DestroyUnstampedNewProducts(Bill_Production bill, Pawn billDoer, ThingDef productDef, int maxCount)
	{
		if (billDoer?.Map == null || productDef == null || maxCount <= 0) return;
		var cells = new List<IntVec3> { billDoer.Position };
		if (bill.billStack?.billGiver is Building b && !cells.Contains(b.InteractionCell))
			cells.Add(b.InteractionCell);
		int left = maxCount;
		foreach (IntVec3 cell in cells)
		{
			foreach (Thing thing in billDoer.Map.thingGrid.ThingsAt(cell).ToList())
			{
				if (left <= 0) return;
				if (thing?.def != productDef) continue;
				var c = thing.TryGetComp<CompShowProducer>();
				if (c != null && (c.producer != null || c.milkQuality >= 0f))
					continue;
				int take = System.Math.Min(left, thing.stackCount);
				if (take >= thing.stackCount)
					thing.Destroy();
				else
					thing.SplitOff(take).Destroy();
				left -= take;
			}
		}
	}
}

/// <summary>冻存封装：选料阶段拒绝非优质盖章人奶，避免白扣原料。</summary>
[HarmonyPatch(typeof(Bill), nameof(Bill.IsFixedOrAllowedIngredient), typeof(Thing))]
public static class Bill_IsFixedOrAllowedIngredient_FrozenMilk_Patch
{
	[HarmonyPostfix]
	public static void Postfix(Bill __instance, Thing t, ref bool __result)
	{
		if (!__result || t == null || __instance?.recipe == null) return;
		if (EMDefOf.EM_PackFrozenBreastMilk == null || __instance.recipe != EMDefOf.EM_PackFrozenBreastMilk)
			return;
		if (!EqualMilkingSettings.enableMilkQuality) return;
		float q = MilkQualityHelper.GetStampedQuality(t);
		if (q < 0f || !MilkQualityHelper.IsGood(q))
			__result = false;
	}
}

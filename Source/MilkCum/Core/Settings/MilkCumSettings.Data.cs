using System.Collections.Generic;
using System.Linq;
using MilkCum.Fluids.Shared.Comps;
using RimWorld;
using Verse;

namespace MilkCum.Core.Settings;

/// <summary>`MilkCumSettings` 的数据映射、默认产物与相关序列化分块。</summary>
internal partial class MilkCumSettings
{
	private static Dictionary<string, RaceMilkType> namesToProducts = new();
	private static Dictionary<string, MilkTag> productsToTags = new();
	public static List<Gene_MilkTypeData> genes = new();

	private static void ExposeDataMappings()
	{
		Scribe_Collections.Look(ref genes, "MC2.EM.Genes", LookMode.Deep);
		Scribe_Collections.Look(ref namesToProducts, "MC2.EM.NamesToProducts", LookMode.Value, LookMode.Deep);
		Scribe_Collections.Look(ref productsToTags, "MC2.EM.ProductsToTags", LookMode.Value, LookMode.Deep);
		genes ??= new List<Gene_MilkTypeData>();
		namesToProducts ??= new Dictionary<string, RaceMilkType>();
		productsToTags ??= new Dictionary<string, MilkTag>();
		// 清除损坏存档留下的 null 值，避免 UI / UpdateEqualMilkableComp NRE
		foreach (string key in namesToProducts.Keys.Where(k => namesToProducts[k] == null).ToList())
			namesToProducts.Remove(key);
		foreach (string key in productsToTags.Keys.Where(k => productsToTags[k] == null).ToList())
			productsToTags.Remove(key);
	}

	private static IEnumerable<ThingDef> GetMilkablePawns()
	{
		return DefDatabase<ThingDef>.AllDefs.Where(x => x.race != null && !x.IsCorpse)
			.OrderByDescending(def => def.race.Humanlike)
			.ThenByDescending(def => def.race.Animal)
			.ThenByDescending(def => def.race.IsMechanoid)
			.ThenBy(def => def.race.Insect)
			.ThenByDescending(def => def.modContentPack?.IsOfficialMod == true)
			.ThenBy(def => def.modContentPack?.Name ?? "")
			.ThenBy(def => def.defName);
	}

	private static IEnumerable<ThingDef> GetProductDefs()
	{
		return namesToProducts.Values
			.Where(product => product?.milkTypeDefName != null && DefDatabase<ThingDef>.GetNamedSilentFail(product.milkTypeDefName) != null)
			.Select(product => DefDatabase<ThingDef>.GetNamedSilentFail(product.milkTypeDefName))
			.Distinct();
	}

	private Dictionary<ThingDef, RaceMilkType> GetDefaultMilkProducts()
	{
		Dictionary<ThingDef, RaceMilkType> milkProducts = new();
		foreach (ThingDef def in pawnDefs)
		{
			RaceMilkType milkProduct = new();
			CompProperties_Milkable compMilkable = def.GetCompProperties<CompProperties_Milkable>();
			if (compMilkable?.milkDef != null)
			{
				milkProduct.milkTypeDefName = compMilkable.milkDef.defName;
				milkProduct.isMilkable = true;
				milkProducts.Add(def, milkProduct);
			}
		}
		return milkProducts;
	}

	private void UpdateEqualMilkableComp(ThingDef pawnDef)
	{
		if (pawnDef?.race == null) return;
		pawnDef.comps ??= new List<CompProperties>();
		CompProperties_Milkable compProperties = pawnDef.GetCompProperties<CompProperties_Milkable>();
		if (compProperties == null)
		{
			compProperties = new CompProperties_Milkable();
			pawnDef.comps.Add(compProperties);
		}
		if (!namesToProducts.TryGetValue(pawnDef.defName, out RaceMilkType product) || product == null)
		{
			product = GetDefaultMilkProduct(pawnDef);
			namesToProducts[pawnDef.defName] = product;
		}
		compProperties.Set(product);
	}

	internal static RaceMilkType GetDefaultMilkProduct(ThingDef def)
	{
		RaceMilkType milkProduct = new();
		if (defaultMilkProducts == null)
			defaultMilkProducts = new Dictionary<ThingDef, RaceMilkType>();
		if (def != null && defaultMilkProducts.TryGetValue(def, out RaceMilkType existing) && existing != null)
		{
			// 克隆，避免改 UI 时污染默认表
			milkProduct.isMilkable = existing.isMilkable;
			milkProduct.milkTypeDefName = existing.milkTypeDefName;
		}
		else if (def == ThingDefOf.Human && MilkCumDefOf.EM_HumanMilk != null)
		{
			milkProduct.isMilkable = true;
			milkProduct.milkTypeDefName = MilkCumDefOf.EM_HumanMilk.defName;
		}
		else
		{
			milkProduct.isMilkable = false;
		}
		return milkProduct;
	}

	private void AddOrSetShowProducerComp(ThingDef milkDef)
	{
		if (milkDef == null) return;
		milkDef.comps ??= new List<CompProperties>();
		CompProperties_ShowProducer compProperties = milkDef.GetCompProperties<CompProperties_ShowProducer>();
		if (compProperties == null)
		{
			compProperties = new CompProperties_ShowProducer();
			milkDef.comps.Add(compProperties);
		}
	}
}

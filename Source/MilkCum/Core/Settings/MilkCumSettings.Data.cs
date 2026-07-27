using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using MilkCum.Fluids.Lactation.Helpers;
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

	/// <summary>
	/// 设置页可配置种族列表（排序仅服务 UI）。
	/// 含 Humanlike/Animal/Mechanoid、已有 Milkable、设置/覆盖表已有条目；不含无关 race Def。
	/// 见 记忆库/design/启动期Milkable扫描收窄.md。
	/// </summary>
	private static IEnumerable<ThingDef> GetMilkablePawns()
	{
		return DefDatabase<ThingDef>.AllDefs
			.Where(IsMilkSettingsListCandidate)
			.OrderByDescending(def => def.race.Humanlike)
			.ThenByDescending(def => def.race.Animal)
			.ThenByDescending(def => def.race.IsMechanoid)
			.ThenBy(def => def.race.Insect)
			.ThenByDescending(def => def.modContentPack?.IsOfficialMod == true)
			.ThenBy(def => def.modContentPack?.Name ?? "")
			.ThenBy(def => def.defName);
	}

	/// <summary>启动/写设置时需保证/同步 <see cref="CompProperties_Milkable"/> 的种族（比 UI 列表更窄）。</summary>
	private static IEnumerable<ThingDef> GetPawnDefsNeedingMilkableCompEnsure()
	{
		return DefDatabase<ThingDef>.AllDefs.Where(NeedsEqualMilkableCompEnsure);
	}

	private static bool IsBaseRacePawnDef(ThingDef def)
		=> def?.race != null && !def.IsCorpse;

	/// <summary>UI 列表候选：常见 pawn 类别 + 已配置/已有 Milkable。</summary>
	private static bool IsMilkSettingsListCandidate(ThingDef def)
	{
		if (!IsBaseRacePawnDef(def)) return false;
		if (def.GetCompProperties<CompProperties_Milkable>() != null) return true;
		if (namesToProducts != null && namesToProducts.ContainsKey(def.defName)) return true;
		if (raceCanAlwaysLactate != null && raceCanAlwaysLactate.Contains(def.defName)) return true;
		if (raceCannotLactate != null && raceCannotLactate.Contains(def.defName)) return true;
		RaceProperties race = def.race;
		return race.Humanlike || race.Animal || race.IsMechanoid;
	}

	/// <summary>
	/// 启动期 Comp 物化：已有 Milkable、设置映射/覆盖、AlwaysLactate，或 **全部 Humanlike**（奶表格/权限 UI 需要；
	/// 仅 Human 会导致异种族殖民者列表为空）。动物/机械体仍仅在已有 Milkable 或设置键时物化。
	/// </summary>
	private static bool NeedsEqualMilkableCompEnsure(ThingDef def)
	{
		if (!IsBaseRacePawnDef(def)) return false;
		if (def.GetCompProperties<CompProperties_Milkable>() != null) return true;
		if (namesToProducts != null && namesToProducts.ContainsKey(def.defName)) return true;
		if (raceCanAlwaysLactate != null && raceCanAlwaysLactate.Contains(def.defName)) return true;
		if (def.race.Humanlike) return true;
		return false;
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
		// XML 既有 props 不会走 Constructor 补丁；每次同步都钉死 Equally 类，避免原版 CompMilkable 与 Equally 双挂。
		compProperties.compClass = typeof(MilkCum.Fluids.Lactation.Comps.CompEquallyMilkable);
		if (!namesToProducts.TryGetValue(pawnDef.defName, out RaceMilkType product) || product == null)
		{
			product = GetDefaultMilkProduct(pawnDef);
			namesToProducts[pawnDef.defName] = product;
		}
		compProperties.Set(product);
	}

	/// <summary>奶表格等 UI 惰性物化种族 Milkable props（幂等）。</summary>
	internal static void EnsureEqualMilkableCompOnDef(ThingDef def)
	{
		if (def == null || MilkCumMod.Settings == null) return;
		MilkCumMod.Settings.UpdateEqualMilkableComp(def);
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
		else if (def?.race?.Humanlike == true && MilkCumDefOf.EM_HumanMilk != null)
		{
			// 原版 Human 与异种族 Humanlike：默认可挤人奶（表格/权限需要 Comp；是否真正产奶仍受 IsMilkable/设置约束）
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

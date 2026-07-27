using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using static MilkCum.Core.Constants.Constants;

namespace MilkCum.UI;

public class Widget_MilkTagsTable
{
	/// <summary>奶标签里固定保留的人奶/动物奶/精液条目，不随 namesToProducts 删除；并与“谁可食用”联动。</summary>
	private static readonly HashSet<string> FixedProductTagKeys = new() { "EM_HumanMilk", "Milk", "Cumpilation_Cum" };

	private readonly Dictionary<string, RaceMilkType> namesToProducts;
	private readonly Dictionary<string, MilkTag> productsToTags;
	private Vector2 scrollPosition = Vector2.zero;
	private string _filter = "";

	// 列布局与行勾选框对齐，避免 WidgetRow 换行导致表头/内容错位溢出
	private const float ColItemW = UNIT_SIZE * 10f;
	private const float ColRaceX = UNIT_SIZE * 10f;
	private const float ColPawnX = UNIT_SIZE * 14f;

	public Widget_MilkTagsTable(Dictionary<string, RaceMilkType> namesToProducts, Dictionary<string, MilkTag> productsToTags)
	{
		this.namesToProducts = namesToProducts;
		this.productsToTags = productsToTags;
	}

	public void Draw(Rect inRect)
	{
		List<MilkTag> tags = namesToProducts.Values.Where(product => product != null && product.milkTypeDefName != null)
												.Select(product => new MilkTag(product.milkTypeDefName)).Distinct().ToList();
		foreach (MilkTag tag in tags)
		{
			if (!productsToTags.ContainsKey(tag.defName))
			{
				bool defaultTagPawn = tag.defName == "EM_HumanMilk" || tag.defName == "Cumpilation_Cum";
				productsToTags.Add(tag.defName, defaultTagPawn ? new MilkTag(tag.defName, true, false) : tag);
			}
		}
		HashSet<string> removedTags = new(productsToTags.Keys);
		removedTags.ExceptWith(tags.Select(tag => tag.defName));
		removedTags.ExceptWith(FixedProductTagKeys);
		foreach (string key in removedTags)
			productsToTags.Remove(key);

		float y = inRect.y;
		Rect searchRow = new(inRect.x, y, inRect.width, UNIT_SIZE);
		_filter = SettingsWidgets.SearchField(searchRow, "EM.SearchFilter".Translate(), _filter);
		y += UNIT_SIZE + 2f;

		Rect headerRect = new(inRect.x, y, inRect.width, UNIT_SIZE);
		Text.Font = GameFont.Tiny;
		Widgets.Label(new Rect(headerRect.x, headerRect.y, ColItemW, UNIT_SIZE), Lang.Item);
		Widgets.Label(new Rect(headerRect.x + ColRaceX, headerRect.y, UNIT_SIZE * 3.5f, UNIT_SIZE), Lang.Race);
		Widgets.Label(new Rect(headerRect.x + ColPawnX, headerRect.y, UNIT_SIZE * 3.5f, UNIT_SIZE), Lang.ShowAnimalNames);
		Text.Font = GameFont.Small;
		TooltipHandler.TipRegion(headerRect, "EM.MilkTagsTableHeaderDesc".Translate());
		y += UNIT_SIZE + 2f;

		string filterLower = string.IsNullOrWhiteSpace(_filter) ? null : _filter.Trim().ToLowerInvariant();
		List<string> keys = productsToTags.Keys.ToList();
		if (filterLower != null)
		{
			keys = keys.Where(k =>
			{
				ThingDef d = DefDatabase<ThingDef>.GetNamedSilentFail(k);
				string label = d != null ? d.LabelCap.ToString() : k;
				return label.ToLowerInvariant().Contains(filterLower) || k.ToLowerInvariant().Contains(filterLower);
			}).ToList();
		}

		List<string> removedDefs = new();
		List<string> drawKeys = new();
		foreach (string key in keys)
		{
			if (DefDatabase<ThingDef>.GetNamedSilentFail(key) == null)
				removedDefs.Add(key);
			else
				drawKeys.Add(key);
		}
		foreach (string key in removedDefs)
			productsToTags.Remove(key);

		float contentHeight = Mathf.Max(UNIT_SIZE, drawKeys.Count * UNIT_SIZE);
		Rect outRect = new(inRect.x, y, inRect.width, Mathf.Max(UNIT_SIZE, inRect.yMax - y));
		float innerW = outRect.width - 16f;
		Widgets.BeginScrollView(outRect, ref scrollPosition, new Rect(0f, 0f, innerW, contentHeight));
		try
		{
			float yOffset = 0f;
			foreach (string key in drawKeys)
			{
				MilkTag value = productsToTags[key];
				ThingDef thingDef = DefDatabase<ThingDef>.GetNamedSilentFail(value.defName);
				if (thingDef == null) continue;
				Widgets.ThingIcon(new Rect(0f, yOffset, UNIT_SIZE, UNIT_SIZE), thingDef, null, null, 1f, null, null);
				Widgets.Label(new Rect(UNIT_SIZE, yOffset, ColItemW - UNIT_SIZE, UNIT_SIZE), thingDef.DisplayText());
				Widgets.Checkbox(new Vector2(ColRaceX, yOffset), ref value.TagRace, UNIT_SIZE);
				Widgets.Checkbox(new Vector2(ColPawnX, yOffset), ref value.TagPawn, UNIT_SIZE);
				yOffset += UNIT_SIZE;
			}
		}
		finally
		{
			Widgets.EndScrollView();
		}
	}
}

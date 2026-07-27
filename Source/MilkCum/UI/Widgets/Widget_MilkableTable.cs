using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using RimWorld;
using UnityEngine;
using Verse;
using static MilkCum.Core.Constants.Constants;

namespace MilkCum.UI;

public class Widget_MilkableTable
{
	private const string ProductButtonPadding = "        ";
	private readonly Dictionary<string, RaceMilkType> namesToProducts;
	private Vector2 scrollPosition = Vector2.zero;
	private string _filter = "";
	private bool _onlyOverrides;

	public Widget_MilkableTable(Dictionary<string, RaceMilkType> namesToProducts)
	{
		this.namesToProducts = namesToProducts;
	}

	public void Draw(Rect inRect)
	{
		List<ThingDef> visible = BuildVisibleList();
		int visibleCount = visible.Count;

		float y = inRect.y;
		Rect searchRow = new(inRect.x, y, inRect.width - 160f, UNIT_SIZE);
		_filter = SettingsWidgets.SearchField(searchRow, "EM.SearchFilter".Translate(), _filter);
		Rect onlyRect = new(inRect.xMax - 156f, y, 156f, UNIT_SIZE);
		Widgets.CheckboxLabeled(onlyRect, "EM.FilterOnlyOverrides".Translate(), ref _onlyOverrides);
		y += UNIT_SIZE + 2f;

		// 批量只作用于当前可见行，避免与筛选/单行勾选冲突
		WidgetRow widgetRow = new(inRect.x, y, UIDirection.RightThenDown, inRect.width);
		Rect tipProbe = new(inRect.x, y, inRect.width, UNIT_SIZE);
		TooltipHandler.TipRegion(tipProbe, "EM.MilkableBulkTip".Translate());
		if (widgetRow.ButtonText("EM.MilkableBulkAllowVisible".Translate(visibleCount)))
			ApplyBulk(visible, BulkMode.Allow);
		if (widgetRow.ButtonText("EM.MilkableBulkResetVisible".Translate(visibleCount)))
			ApplyBulk(visible, BulkMode.Reset);
		if (widgetRow.ButtonText("EM.MilkableBulkForbidVisible".Translate(visibleCount)))
			ApplyBulk(visible, BulkMode.Forbid);
		y += UNIT_SIZE + 4f;

		Rect tableRect = new(inRect.x, y, inRect.width, inRect.yMax - y);
		SetupTable(tableRect, visible, ref scrollPosition);
	}

	private enum BulkMode { Allow, Forbid, Reset }

	private void ApplyBulk(List<ThingDef> visible, BulkMode mode)
	{
		if (visible == null || visible.Count == 0)
		{
			Messages.Message("EM.MilkableBulkNoneVisible".Translate(), MessageTypeDefOf.RejectInput, false);
			return;
		}
		foreach (ThingDef pawnDef in visible)
		{
			if (pawnDef == null || string.IsNullOrEmpty(pawnDef.defName)) continue;
			EnsureProduct(pawnDef);
			switch (mode)
			{
				case BulkMode.Allow:
					namesToProducts[pawnDef.defName].isMilkable = true;
					break;
				case BulkMode.Forbid:
					namesToProducts[pawnDef.defName].isMilkable = false;
					break;
				case BulkMode.Reset:
					namesToProducts[pawnDef.defName] = MilkCumSettings.GetDefaultMilkProduct(pawnDef);
					break;
			}
		}
	}

	private void EnsureProduct(ThingDef pawnDef)
	{
		if (!namesToProducts.TryGetValue(pawnDef.defName, out RaceMilkType product) || product == null)
			namesToProducts[pawnDef.defName] = MilkCumSettings.GetDefaultMilkProduct(pawnDef);
	}

	private List<ThingDef> BuildVisibleList()
	{
		List<ThingDef> visible = new();
		IEnumerable<ThingDef> pawnDefs = MilkCumSettings.pawnDefs;
		if (pawnDefs == null)
			return visible;

		List<ThingDef> pawnDefList = pawnDefs as List<ThingDef> ?? pawnDefs.ToList();
		string filterLower = string.IsNullOrWhiteSpace(_filter) ? null : _filter.Trim().ToLowerInvariant();
		foreach (ThingDef pawnDef in pawnDefList)
		{
			if (pawnDef == null) continue;
			if (filterLower != null)
			{
				string label = (pawnDef.label ?? pawnDef.defName ?? "").ToLowerInvariant();
				if (!label.Contains(filterLower) && !(pawnDef.defName ?? "").ToLowerInvariant().Contains(filterLower))
					continue;
			}
			if (_onlyOverrides)
			{
				RaceMilkType defProd = MilkCumSettings.GetDefaultMilkProduct(pawnDef);
				if (!namesToProducts.TryGetValue(pawnDef.defName, out RaceMilkType cur) || cur == null)
					continue;
				if (cur.isMilkable == defProd.isMilkable && (cur.milkTypeDefName ?? "") == (defProd.milkTypeDefName ?? ""))
					continue;
			}
			visible.Add(pawnDef);
		}
		return visible;
	}

	private void SetupTable(Rect rect, List<ThingDef> visible, ref Vector2 scrollPosition)
	{
		const float colPawnW = UNIT_SIZE * 9f;
		const float colCheckX = UNIT_SIZE * 10f;
		const float colProductX = UNIT_SIZE * 11f;
		const float colProductW = UNIT_SIZE * 7f;

		Text.Font = GameFont.Tiny;
		string lactatingLabel = HediffDefOf.Lactating?.label ?? "EM.Lactating".Translate();
		Widgets.Label(new Rect(rect.x, rect.y, colPawnW + UNIT_SIZE, UNIT_SIZE), Lang.Pawn);
		Widgets.Label(new Rect(rect.x + colCheckX, rect.y, UNIT_SIZE * 3f, UNIT_SIZE), lactatingLabel);
		Rect milkTypeHeader = new(rect.x + colProductX, rect.y, colProductW, UNIT_SIZE);
		Widgets.Label(milkTypeHeader, Lang.MilkType);
		TooltipHandler.TipRegion(milkTypeHeader, Lang.MilkTypeDesc);
		Text.Font = GameFont.Small;

		Rect tableRect = new(rect.x, rect.y + UNIT_SIZE + 2f, rect.width, Mathf.Max(UNIT_SIZE, rect.height - UNIT_SIZE - 2f));
		float contentHeight = Mathf.Max(UNIT_SIZE, visible.Count * UNIT_SIZE);
		Rect outRect = new(tableRect.x, tableRect.y, tableRect.width, tableRect.height);
		float innerW = outRect.width - 16f;
		Rect scrollInner = new(0f, 0f, innerW, contentHeight);
		Widgets.BeginScrollView(outRect, ref scrollPosition, scrollInner);
		try
		{
			float yRow = 0f;
			for (int i = 0; i < visible.Count; i++)
			{
				ThingDef pawnDef = visible[i];
				if (pawnDef == null) continue;
				EnsureProduct(pawnDef);
				RaceMilkType product = namesToProducts[pawnDef.defName];
				try
				{
					if (pawnDef.uiIconPath != null || pawnDef.graphicData != null)
						Widgets.ThingIcon(new Rect(0f, yRow, UNIT_SIZE, UNIT_SIZE), pawnDef, null, null, 1f, null, null);
				}
				catch
				{
					/* 部分自定义种族缺图标，跳过即可 */
				}
				Widgets.Label(new Rect(UNIT_SIZE, yRow, colPawnW, UNIT_SIZE), pawnDef.DisplayText());
				Widgets.Checkbox(new Vector2(colCheckX, yRow), ref product.isMilkable, UNIT_SIZE);
				Rect btnLocal = new(colProductX, yRow, colProductW, UNIT_SIZE);
				SetupSelectProductButton(btnLocal, pawnDef, outRect, scrollPosition);
				yRow += UNIT_SIZE;
			}
		}
		finally
		{
			Widgets.EndScrollView();
		}
	}

	private void SetupSelectProductButton(Rect buttonRectLocal, ThingDef currentOptionDef, Rect scrollViewport, Vector2 scrollPosition)
	{
		ThingDef milkProductDef;
		if (namesToProducts.TryGetValue(currentOptionDef.defName, out RaceMilkType product))
		{
			milkProductDef = string.IsNullOrEmpty(product.milkTypeDefName) ? null : DefDatabase<ThingDef>.GetNamedSilentFail(product.milkTypeDefName);
		}
		else
		{
			RaceMilkType newProduct = MilkCumSettings.GetDefaultMilkProduct(currentOptionDef);
			namesToProducts.Add(currentOptionDef.defName, newProduct);
			milkProductDef = string.IsNullOrEmpty(newProduct.milkTypeDefName) ? null : DefDatabase<ThingDef>.GetNamedSilentFail(newProduct.milkTypeDefName);
		}
		if (milkProductDef == null)
			milkProductDef = DefDatabase<ThingDef>.GetNamedSilentFail("Milk") ?? MilkCumDefOf.EM_HumanMilk;
		string btnLabel = milkProductDef != null
			? ProductButtonPadding + milkProductDef.DisplayText()
			: ProductButtonPadding + "—";
		if (Widgets.ButtonText(buttonRectLocal, btnLabel, true, true, true, TextAnchor.MiddleLeft))
		{
			if (!namesToProducts.ContainsKey(currentOptionDef.defName))
				namesToProducts[currentOptionDef.defName] = MilkCumSettings.GetDefaultMilkProduct(currentOptionDef);
			float anchorX = scrollViewport.x + buttonRectLocal.x;
			float anchorY = scrollViewport.y + buttonRectLocal.y - scrollPosition.y;
			Window_Search searchWindow = new(namesToProducts[currentOptionDef.defName].SetMilkType) { windowRect = new Rect(anchorX, anchorY, buttonRectLocal.width, 500f) };
			Find.WindowStack.Add(searchWindow);
		}
		if (milkProductDef != null)
			Widgets.DefIcon(new Rect(buttonRectLocal.x, buttonRectLocal.y, buttonRectLocal.height, buttonRectLocal.height), milkProductDef);
	}
}

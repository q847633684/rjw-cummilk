using System;
using System.Collections.Generic;
using System.Linq;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;
using static BodyFluid.Lactation.Constants;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.UI;

/// <summary>
/// 产奶表：固定列宽 + 斑马纹；顶栏批量操作 + 类型芯片 + 名字搜索。
/// 保持「配置表」形态，不改成 Listing，也不套用游戏内 PawnTable。
/// </summary>
public class Widget_MilkableTable
{
    const float WIcon = 1f;
    const float WName = 6.5f;
    const float WCheck = 2.5f;
    const float WProduct = 7f;
    const float WAmount = 3.5f;

    enum RaceFilter { All, Humanlike, Animal, Mechanoid, MilkableOnly }

    readonly Dictionary<string, RaceMilkType> namesToProducts;
    Vector2 scrollPosition = Vector2.zero;
    string nameFilter = "";
    RaceFilter raceFilter = RaceFilter.Humanlike;
    List<ThingDef> cachedFilteredRows;
    string cachedFilterKey;
    readonly Dictionary<string, string> milkAmountBuffers = new();

    static LoadedLanguage cachedLabelLang;
    static string[] cachedFilterLabels;
    static string cachedNameHint;
    static string cachedFilterEmpty;
    static string cachedColCreature;
    static string cachedColCanMilk;
    static string cachedColProduct;
    static string cachedColYield;

    static void EnsureLabelCache()
    {
        LoadedLanguage lang = LanguageDatabase.activeLanguage;
        if (cachedLabelLang == lang && cachedFilterLabels != null) return;
        cachedLabelLang = lang;
        cachedFilterLabels = new[]
        {
            "BodyFluid.FilterAll".Translate().ToString(),
            "BodyFluid.FilterHumanlike".Translate().ToString(),
            "BodyFluid.FilterAnimal".Translate().ToString(),
            "BodyFluid.FilterMechanoid".Translate().ToString(),
            "BodyFluid.FilterMilkableOnly".Translate().ToString()
        };
        cachedNameHint = "BodyFluid.FilterNameHint".Translate();
        cachedFilterEmpty = "BodyFluid.FilterEmpty".Translate();
        cachedColCreature = "BodyFluid.ColCreature".Translate();
        cachedColCanMilk = "BodyFluid.ColCanMilk".Translate();
        cachedColProduct = "BodyFluid.ColProduct".Translate();
        cachedColYield = "BodyFluid.ColYield".Translate();
    }

    public Widget_MilkableTable(Dictionary<string, RaceMilkType> namesToProducts)
    {
        this.namesToProducts = namesToProducts;
    }

    void InvalidateFilterCache()
    {
        cachedFilteredRows = null;
        cachedFilterKey = null;
        milkAmountBuffers.Clear();
    }

    static float TotalRowWidth => (WIcon + WName + WCheck + WProduct + WAmount) * UNIT_SIZE;

    public void Draw(Rect inRect)
    {
        EnsureLabelCache();
        float y = inRect.y;
        // 批量操作（仅作用于当前筛选结果 + 二次确认）
        WidgetRow widgetRow = new(inRect.x, y, UIDirection.RightThenDown, inRect.width);
        if (widgetRow.ButtonText(Lang.Join(Lang.Allow, Lang.All), "BodyFluid.MilkTableBatchScopeTip".Translate(), true, true, true, null))
            ConfirmBatchAction("BodyFluid.MilkTableConfirmAllowFiltered", AllowMilkFiltered);
        if (widgetRow.ButtonText(Lang.ResetAll, "BodyFluid.MilkTableBatchScopeTip".Translate(), true, true, true, null))
            ConfirmBatchAction("BodyFluid.MilkTableConfirmResetFiltered", RestoreVanillaFiltered);
        if (widgetRow.ButtonText(Lang.Join(Lang.Forbid, Lang.All), "BodyFluid.MilkTableBatchScopeTip".Translate(), true, true, true, null))
            ConfirmBatchAction("BodyFluid.MilkTableConfirmForbidFiltered", ForbidMilkFiltered);
        y += UNIT_SIZE + 2f;

        // 类型芯片 + 名字搜索
        float filterH = DrawFilterBar(new Rect(inRect.x, y, inRect.width, UNIT_SIZE + 4f));
        y += filterH + 2f;

        Rect tableRect = new(inRect.x, y, inRect.width, inRect.yMax - y);
        DrawTable(tableRect);
    }

    float DrawFilterBar(Rect rect)
    {
        string[] labels = cachedFilterLabels;
        float chipH = SettingsUi.ChipsHeight(labels, rect.width * 0.62f);
        Rect chipRect = new(rect.x, rect.y, rect.width * 0.62f, Mathf.Max(chipH, UNIT_SIZE));
        int sel = (int)raceFilter;
        SettingsUi.DrawChips(chipRect, labels, ref sel);
        raceFilter = (RaceFilter)Mathf.Clamp(sel, 0, labels.Length - 1);

        float searchW = Mathf.Min(220f, rect.width * 0.35f);
        Rect searchRect = new(rect.xMax - searchW, rect.y, searchW, UNIT_SIZE);
        nameFilter = Widgets.TextField(searchRect, nameFilter ?? "");
        if (string.IsNullOrEmpty(nameFilter))
        {
            GUI.color = Color.gray;
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(searchRect.ContractedBy(4f, 0f), cachedNameHint);
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
        }
        return Mathf.Max(chipRect.height, UNIT_SIZE);
    }

    void DrawTable(Rect rect)
    {
        IEnumerable<ThingDef> pawnDefs = BodyFluidSettings.pawnDefs;
        if (pawnDefs == null) return;
        string key = raceFilter + "|" + (nameFilter ?? "");
        if (cachedFilteredRows == null || cachedFilterKey != key)
        {
            cachedFilterKey = key;
            cachedFilteredRows = FilterDefs(pawnDefs).ToList();
        }
        List<ThingDef> list = cachedFilteredRows;

        DrawHeaderRow(new Rect(rect.x, rect.y, Mathf.Max(0f, rect.width - 116f), UNIT_SIZE));
        // 命中数提示（与表头右侧留开间距，避免窄窗遮挡“产量”列头）
        Rect countR = new(rect.xMax - 112f, rect.y, 108f, UNIT_SIZE);
        Text.Font = GameFont.Tiny;
        GUI.color = Color.gray;
        Text.Anchor = TextAnchor.MiddleRight;
        Widgets.Label(countR, "BodyFluid.FilterCount".Translate(list.Count));
        Text.Anchor = TextAnchor.UpperLeft;
        Text.Font = GameFont.Small;
        GUI.color = Color.white;

        float viewW = Mathf.Max(rect.width - 16f, TotalRowWidth);
        Rect viewRect = new(0f, 0f, viewW, Mathf.Max(list.Count, 1) * UNIT_SIZE);
        Rect scrollOut = new(rect.x, rect.y + UNIT_SIZE, rect.width, rect.height - UNIT_SIZE);
        Widgets.BeginScrollView(scrollOut, ref scrollPosition, viewRect, true);
        try
        {
            if (list.Count == 0)
            {
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = Color.gray;
                Widgets.Label(new Rect(0f, 0f, viewW, UNIT_SIZE * 2f), cachedFilterEmpty);
                GUI.color = Color.white;
                Text.Anchor = TextAnchor.UpperLeft;
            }
            else
            {
                // OPT-01：视口裁剪，只绘制可见行。
                float cullTop = scrollPosition.y - UNIT_SIZE;
                float cullBottom = scrollPosition.y + scrollOut.height + UNIT_SIZE;
                float y = 0f;
                int i = 0;
                foreach (ThingDef pawnDef in list)
                {
                    if (y + UNIT_SIZE < cullTop || y > cullBottom)
                    {
                        y += UNIT_SIZE;
                        i++;
                        continue;
                    }
                    if (!namesToProducts.TryGetValue(pawnDef.defName, out RaceMilkType product))
                    {
                        product = BodyFluidSettings.GetDefaultMilkProduct(pawnDef);
                        namesToProducts[pawnDef.defName] = product;
                    }
                    Rect row = new(0f, y, viewW, UNIT_SIZE);
                    if (i % 2 == 1)
                        Widgets.DrawHighlight(row);
                    bool wasMilkable = product.isMilkable;
                    DrawDataRow(row, pawnDef, product);
                    if (wasMilkable != product.isMilkable && raceFilter == RaceFilter.MilkableOnly)
                    {
                        cachedFilteredRows = null;
                        cachedFilterKey = null;
                    }
                    y += UNIT_SIZE;
                    i++;
                }
            }
        }
        finally
        {
            Widgets.EndScrollView();
        }
    }

    IEnumerable<ThingDef> FilterDefs(IEnumerable<ThingDef> all)
    {
        string q = (nameFilter ?? "").Trim();
        bool hasQ = q.Length > 0;
        foreach (ThingDef def in all)
        {
            if (def?.race == null) continue;
            switch (raceFilter)
            {
                case RaceFilter.Humanlike:
                    if (!def.race.Humanlike) continue;
                    break;
                case RaceFilter.Animal:
                    if (!def.race.Animal) continue;
                    break;
                case RaceFilter.Mechanoid:
                    if (!def.race.IsMechanoid) continue;
                    break;
                case RaceFilter.MilkableOnly:
                    if (!namesToProducts.TryGetValue(def.defName, out RaceMilkType enabled) || !enabled.isMilkable)
                        continue;
                    break;
            }
            if (hasQ)
            {
                string label = def.label ?? def.LabelCap.Resolve() ?? "";
                string name = def.defName ?? "";
                if (label.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0
                    && name.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
            }
            yield return def;
        }
    }

    void DrawHeaderRow(Rect row)
    {
        Text.Font = GameFont.Tiny;
        GUI.color = Color.gray;
        Widgets.Label(Cell(row, 0f, WIcon + WName), cachedColCreature);
        Text.Anchor = TextAnchor.MiddleCenter;
        Widgets.Label(Cell(row, WIcon + WName, WCheck), cachedColCanMilk);
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(Cell(row, WIcon + WName + WCheck, WProduct), cachedColProduct);
        Widgets.Label(Cell(row, WIcon + WName + WCheck + WProduct, WAmount), cachedColYield);
        Text.Font = GameFont.Small;
        GUI.color = Color.white;
        Text.Anchor = TextAnchor.UpperLeft;
    }

    void DrawDataRow(Rect row, ThingDef pawnDef, RaceMilkType product)
    {
        Rect iconR = Cell(row, 0f, WIcon);
        Rect nameR = Cell(row, WIcon, WName);
        Rect checkR = Cell(row, WIcon + WName, WCheck);
        Rect productR = Cell(row, WIcon + WName + WCheck, WProduct);
        Rect amountR = Cell(row, WIcon + WName + WCheck + WProduct, WAmount);

        Widgets.ThingIcon(iconR.ContractedBy(2f), pawnDef);
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(nameR, pawnDef.DisplayText());
        Text.Anchor = TextAnchor.UpperLeft;

        bool milkable = product.isMilkable;
        float checkSize = UNIT_SIZE - 4f;
        float checkX = checkR.x + (checkR.width - checkSize) * 0.5f;
        float checkY = checkR.y + (checkR.height - checkSize) * 0.5f;
        Widgets.Checkbox(new Vector2(checkX, checkY), ref milkable, checkSize);
        product.isMilkable = milkable;

        if (!milkable) return;

        SetupSelectProductButton(productR.ContractedBy(1f), pawnDef);
        if (!milkAmountBuffers.TryGetValue(pawnDef.defName, out string text) || text == null)
            text = product.milkAmount.ToString();
        Widgets.TextFieldNumeric(amountR.ContractedBy(1f), ref product.milkAmount, ref text, 1, 99999);
        milkAmountBuffers[pawnDef.defName] = text;
    }

    static Rect Cell(Rect row, float widthsBefore, float widthUnits)
    {
        return new Rect(row.x + widthsBefore * UNIT_SIZE, row.y, widthUnits * UNIT_SIZE, row.height);
    }

    void SetupSelectProductButton(Rect buttonRect, ThingDef currentOptionDef)
    {
        ThingDef milkProductDef;
        if (namesToProducts.TryGetValue(currentOptionDef.defName, out RaceMilkType product))
        {
            milkProductDef = string.IsNullOrEmpty(product.milkTypeDefName)
                ? null
                : DefDatabase<ThingDef>.GetNamedSilentFail(product.milkTypeDefName);
        }
        else
        {
            RaceMilkType newProduct = BodyFluidSettings.GetDefaultMilkProduct(currentOptionDef);
            namesToProducts.Add(currentOptionDef.defName, newProduct);
            milkProductDef = string.IsNullOrEmpty(newProduct.milkTypeDefName)
                ? null
                : DefDatabase<ThingDef>.GetNamedSilentFail(newProduct.milkTypeDefName);
        }
        if (milkProductDef == null)
            milkProductDef = DefDatabase<ThingDef>.GetNamedSilentFail("Milk") ?? BodyFluidDefOf.BodyFluid_HumanMilk;

        if (Widgets.ButtonText(buttonRect, "        " + milkProductDef.DisplayText(), true, true, true, TextAnchor.MiddleLeft))
            Find.WindowStack.Add(new Window_Search(namesToProducts[currentOptionDef.defName].SetMilkType));
        Widgets.DefIcon(new Rect(buttonRect.x + 2f, buttonRect.y + 2f, buttonRect.height - 4f, buttonRect.height - 4f), milkProductDef);
    }

    List<ThingDef> GetCurrentFilteredTargets()
    {
        IEnumerable<ThingDef> pawnDefs = BodyFluidSettings.pawnDefs;
        if (pawnDefs == null) return new List<ThingDef>();
        string key = raceFilter + "|" + (nameFilter ?? "");
        if (cachedFilteredRows != null && cachedFilterKey == key)
            return new List<ThingDef>(cachedFilteredRows);
        return FilterDefs(pawnDefs).ToList();
    }

    void ConfirmBatchAction(string confirmKey, Action<List<ThingDef>> action)
    {
        List<ThingDef> targets = GetCurrentFilteredTargets();
        if (targets.Count == 0) return;
        string filterLabel = cachedFilterLabels != null && (int)raceFilter < cachedFilterLabels.Length
            ? cachedFilterLabels[(int)raceFilter]
            : raceFilter.ToString();
        Find.WindowStack?.Add(Dialog_MessageBox.CreateConfirmation(
            confirmKey.Translate(filterLabel, targets.Count),
            () =>
            {
                action(targets);
                InvalidateFilterCache();
            },
            destructive: false));
    }

    void RestoreVanillaFiltered(List<ThingDef> targets)
    {
        for (int i = 0; i < targets.Count; i++)
        {
            ThingDef def = targets[i];
            if (def?.defName == null) continue;
            namesToProducts[def.defName] = BodyFluidSettings.GetDefaultMilkProduct(def);
        }
    }

    void AllowMilkFiltered(List<ThingDef> targets)
    {
        for (int i = 0; i < targets.Count; i++)
        {
            ThingDef def = targets[i];
            if (def?.defName == null) continue;
            if (!namesToProducts.TryGetValue(def.defName, out RaceMilkType cur) || !cur.isMilkable)
            {
                RaceMilkType updated = BodyFluidSettings.GetDefaultMilkProduct(def);
                updated.isMilkable = true;
                namesToProducts[def.defName] = updated;
            }
        }
    }

    void ForbidMilkFiltered(List<ThingDef> targets)
    {
        for (int i = 0; i < targets.Count; i++)
        {
            ThingDef def = targets[i];
            if (def?.defName == null) continue;
            if (!namesToProducts.TryGetValue(def.defName, out RaceMilkType cur))
            {
                cur = BodyFluidSettings.GetDefaultMilkProduct(def);
                namesToProducts[def.defName] = cur;
            }
            cur.isMilkable = false;
        }
    }
}

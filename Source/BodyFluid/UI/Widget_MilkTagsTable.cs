using System.Collections.Generic;
using System.Linq;
using Verse;
using UnityEngine;
using BodyFluid.Core;
using static BodyFluid.Lactation.Constants;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.UI;

/// <summary>奶标签表：与产奶表相同的固定列对齐。</summary>
public class Widget_MilkTagsTable
{
    const float ColIcon = 1f;
    const float ColName = 9f;
    const float ColRace = 3f;
    const float ColPawn = 3f;

    readonly Dictionary<string, RaceMilkType> namesToProducts;
    readonly Dictionary<string, MilkTag> productsToTags;
    Vector2 scrollPosition = Vector2.zero;
    // OPT-01：标签列表与 Def 查找缓存，仅在源字典数量变化时重建，避免每帧 LINQ + DefDatabase 查找。
    List<MilkTag> _tagsCache;
    int _tagsCacheKey = -1;
    int _tagsProductsHash = -1;
    readonly Dictionary<string, ThingDef> _defCache = new();

    public Widget_MilkTagsTable(Dictionary<string, RaceMilkType> namesToProducts, Dictionary<string, MilkTag> productsToTags)
    {
        this.namesToProducts = namesToProducts;
        this.productsToTags = productsToTags;
    }

    static float ColX(float start, params float[] widthsBefore)
    {
        float x = start;
        foreach (float w in widthsBefore)
            x += w * UNIT_SIZE;
        return x;
    }

    public void Draw(Rect inRect)
    {
        int productsHash = namesToProducts.Count;
        foreach (RaceMilkType rmt in namesToProducts.Values)
            if (rmt?.milkTypeDefName != null)
                productsHash = unchecked(productsHash * 31 + rmt.milkTypeDefName.GetHashCode());
        if (_tagsCache == null || _tagsCacheKey != namesToProducts.Count || _tagsProductsHash != productsHash)
        {
            _tagsCacheKey = namesToProducts.Count;
            _tagsProductsHash = productsHash;
            _tagsCache = namesToProducts.Values
                .Where(product => product != null && product.milkTypeDefName != null)
                .Select(product => new MilkTag(product.milkTypeDefName))
                .Distinct()
                .ToList();
        }
        foreach (MilkTag tag in _tagsCache)
        {
            if (productsToTags.ContainsKey(tag.defName)) continue;
            if (BodyFluidSettings.DefaultTagPawn(tag.defName))
                tag.TagPawn = true;
            productsToTags.Add(tag.defName, tag);
        }

        Text.Font = GameFont.Tiny;
        Widgets.Label(new Rect(inRect.x, inRect.y, (ColIcon + ColName) * UNIT_SIZE, UNIT_SIZE), Lang.Item);
        Widgets.Label(new Rect(ColX(inRect.x, ColIcon, ColName), inRect.y, ColRace * UNIT_SIZE, UNIT_SIZE), Lang.Race);
        Widgets.Label(new Rect(ColX(inRect.x, ColIcon, ColName, ColRace), inRect.y, ColPawn * UNIT_SIZE, UNIT_SIZE), Lang.ShowAnimalNames);
        Text.Font = GameFont.Small;

        Rect scrollOut = new(inRect.x, inRect.y + UNIT_SIZE, inRect.width, inRect.height - UNIT_SIZE);
        Rect viewRect = new(0f, 0f, inRect.width - UNIT_SIZE, productsToTags.Count * UNIT_SIZE);
        Widgets.BeginScrollView(scrollOut, ref scrollPosition, viewRect);
        float y = 0f;
        List<string> removedDefs = new();
        foreach (string key in productsToTags.Keys)
        {
            MilkTag value = productsToTags[key];
            if (!_defCache.TryGetValue(value.defName, out ThingDef thingDef))
            {
                thingDef = DefDatabase<ThingDef>.GetNamedSilentFail(value.defName);
                _defCache[value.defName] = thingDef;
            }
            if (thingDef == null) { removedDefs.Add(key); continue; }
            Widgets.ThingIcon(new Rect(0, y, UNIT_SIZE, UNIT_SIZE), thingDef, null, null, 1f, null, null);
            Widgets.Label(new Rect(ColIcon * UNIT_SIZE, y, ColName * UNIT_SIZE, UNIT_SIZE), thingDef.DisplayText());
            Widgets.Checkbox(new Vector2(ColX(0, ColIcon, ColName), y), ref value.TagRace, UNIT_SIZE);
            Widgets.Checkbox(new Vector2(ColX(0, ColIcon, ColName, ColRace), y), ref value.TagPawn, UNIT_SIZE);
            y += UNIT_SIZE;
        }
        foreach (string key in removedDefs)
            productsToTags.Remove(key);
        Widgets.EndScrollView();
    }
}

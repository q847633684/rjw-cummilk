using System.Collections.Generic;
using System.Linq;
using MilkCum.Milk.Data;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

public class Widget_GeneSetting
{
    private readonly List<Gene_MilkTypeData> gene_MilkTypes;
    private const float LINE_HEIGHT = 45f;
    private const float ELEMENT_HEIGHT = 30f;
    private Vector2 scrollPosition = Vector2.zero;

    public Widget_GeneSetting(List<Gene_MilkTypeData> gene_MilkTypes)
    {
        this.gene_MilkTypes = gene_MilkTypes ?? new List<Gene_MilkTypeData>();
    }

    /// <summary>嵌在双栏 Listing：无内层 ScrollView，随外层滚动。</summary>
    public void DrawInListing(Listing_Standard list, QuickSearchFilter filter)
    {
        if (!SettingsUi.MatchesKeys(filter, "EM.SubTab.GenesAndAdvanced"))
            return;
        SettingsUi.SectionHeader(list, "EM.SubTab.GenesAndAdvanced");
        for (int i = 0; i < gene_MilkTypes.Count; i++)
        {
            Rect row = list.GetRect(LINE_HEIGHT);
            if (!DrawGeneRow(row, i))
                i--;
            list.Gap(2f);
        }
        if (Widgets.ButtonText(list.GetRect(ELEMENT_HEIGHT), "+"))
            Find.WindowStack.Add(new Dialog_GeneConfig(AddGene));
    }

    public void Draw(Rect inRect)
    {
        Rect scrollViewRect = new(inRect.x, inRect.y, inRect.width, inRect.height - ELEMENT_HEIGHT);
        Rect viewRect = new(0f, 0f, inRect.width - 16f, Mathf.Max(LINE_HEIGHT, gene_MilkTypes.Count * LINE_HEIGHT));

        Widgets.BeginScrollView(scrollViewRect, ref scrollPosition, viewRect);

        for (int i = 0; i < gene_MilkTypes.Count; i++)
        {
            Rect rowRect = new(0f, i * LINE_HEIGHT, viewRect.width, LINE_HEIGHT);
            if (!DrawGeneRow(rowRect, i))
                i--;
        }
        Widgets.EndScrollView();

        Rect addButtonRect = new(inRect.x, inRect.yMax - ELEMENT_HEIGHT, inRect.width, ELEMENT_HEIGHT);
        if (Widgets.ButtonText(addButtonRect, "+"))
            Find.WindowStack.Add(new Dialog_GeneConfig(AddGene));
    }

    /// <returns>false 表示本行被删除，调用方应 i--。</returns>
    bool DrawGeneRow(Rect rowRect, int i)
    {
        if (i < 0 || i >= gene_MilkTypes.Count)
            return true;
        Gene_MilkTypeData geneData = gene_MilkTypes[i];
        float viewWidth = rowRect.width;
        float iconBox = Mathf.Min(LINE_HEIGHT, rowRect.height);

        Rect defNameRect = new(rowRect.x, rowRect.y, Mathf.Min(200f, viewWidth * 0.42f), rowRect.height);
        Widgets.DrawTextureFitted(defNameRect.LeftPartPixels(iconBox), TextureHelper.XenoBG, 1f);
        Widgets.DrawTextureFitted(defNameRect.LeftPartPixels(iconBox), TextureHelper.milkBG, 1f);
        if (geneData.ThingDef != null)
            Widgets.ThingIcon(defNameRect.LeftPartPixels(iconBox).ContractedBy(iconBox / 4f), geneData.ThingDef);
        string name = geneData.ThingDef != null
            ? geneData.ThingDef.LabelCap
            : ("???" + "(" + geneData.thingDefName + ")");
        Widgets.Label(defNameRect.RightPartPixels(defNameRect.width - iconBox), name);

        float x = defNameRect.xMax + 4f;
        float y = rowRect.y + (rowRect.height - ELEMENT_HEIGHT) * 0.5f;
        DrawStatIcon(ref x, y, TextureHelper.complexity, geneData.biostatCpx.ToString());
        DrawStatIcon(ref x, y, TextureHelper.metabolism, geneData.biostatMet.ToString());
        DrawStatIcon(ref x, y, TextureHelper.archite, geneData.biostatArc.ToString());
        x += 4f;
        float statsW = Mathf.Max(20f, rowRect.xMax - 2f * ELEMENT_HEIGHT - 8f - x);
        Widgets.Label(new Rect(x, rowRect.y, statsW, rowRect.height), geneData.StatSummary());

        Rect editButtonRect = new(rowRect.xMax - 2f * ELEMENT_HEIGHT, y, ELEMENT_HEIGHT, ELEMENT_HEIGHT);
        if (Widgets.ButtonImage(editButtonRect, TexButton.Info))
            Find.WindowStack.Add(new Dialog_GeneConfig(geneData.CopyFrom, geneData));
        Rect deleteButtonRect = new(rowRect.xMax - ELEMENT_HEIGHT, y, ELEMENT_HEIGHT, ELEMENT_HEIGHT);
        if (Widgets.ButtonImage(deleteButtonRect, TexButton.Delete))
        {
            gene_MilkTypes.RemoveAt(i);
            return false;
        }
        return true;
    }

    static void DrawStatIcon(ref float x, float y, Texture2D tex, string value)
    {
        Widgets.DrawTextureFitted(new Rect(x, y, ELEMENT_HEIGHT, ELEMENT_HEIGHT), tex, 1f);
        x += ELEMENT_HEIGHT;
        Widgets.Label(new Rect(x, y, ELEMENT_HEIGHT, ELEMENT_HEIGHT), value);
        x += ELEMENT_HEIGHT;
    }

    private void AddGene(Gene_MilkTypeData geneData)
    {
        if (geneData.ThingDef == null) return;
        if (gene_MilkTypes.FirstOrDefault(x => x.ThingDef == geneData.ThingDef) is Gene_MilkTypeData existingData)
        {
            existingData.CopyFrom(geneData);
            return;
        }
        gene_MilkTypes.Add(geneData);
    }
}

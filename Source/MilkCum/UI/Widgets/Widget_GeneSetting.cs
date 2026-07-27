using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace MilkCum.UI;
[StaticConstructorOnStartup]
public class Widget_GeneSetting
{
    private readonly List<Gene_MilkTypeData> gene_MilkTypes;
    private const float LINE_HEIGHT = 45f;
    private const float ELEMENT_HEIGHT = 30f;
    private Vector2 scrollPosition = Vector2.zero;
    public Widget_GeneSetting(List<Gene_MilkTypeData> gene_MilkTypes)
    {
        this.gene_MilkTypes = gene_MilkTypes;
    }
    public void Draw(Rect inRect)
    {
        Rect scrollViewRect = new(inRect.x, inRect.y, inRect.width, inRect.height - ELEMENT_HEIGHT);
        float contentH = gene_MilkTypes.Count * LINE_HEIGHT;
        float rowWidth = scrollViewRect.width - 16f;
        Rect viewRect = new(0f, 0f, rowWidth, Mathf.Max(contentH, 1f));
        Widgets.BeginScrollView(scrollViewRect, ref scrollPosition, viewRect);
        try
        {
            DrawGeneRows(rowWidth);
        }
        finally
        {
            Widgets.EndScrollView();
        }

        // Add new entry button
        Rect addButtonRect = new(inRect.x, inRect.yMax - ELEMENT_HEIGHT, inRect.width, ELEMENT_HEIGHT);
        if (Widgets.ButtonText(addButtonRect, "+"))
        {
            Find.WindowStack.Add(new Dialog_GeneConfig(AddGene));
        }
    }

    private void DrawGeneRows(float rowWidth)
    {
        for (int i = 0; i < gene_MilkTypes.Count; i++)
        {
            Rect rowRect = new(0f, i * LINE_HEIGHT, rowWidth, ELEMENT_HEIGHT);

            Gene_MilkTypeData geneData = gene_MilkTypes[i];

            // Display deName
            Rect defNameRect = new(rowRect.x, rowRect.y, 200f, LINE_HEIGHT);
            Widgets.DrawTextureFitted(defNameRect.LeftPartPixels(LINE_HEIGHT), TextureHelper.XenoBG, 1f);
            Widgets.DrawTextureFitted(defNameRect.LeftPartPixels(LINE_HEIGHT), TextureHelper.milkBG, 1f);
            Rect iconRect = defNameRect.LeftPartPixels(LINE_HEIGHT).ContractedBy(LINE_HEIGHT / 4f);
            if (geneData.ThingDef != null)
                Widgets.ThingIcon(iconRect, geneData.ThingDef);
            string label = geneData.ThingDef != null
                ? geneData.ThingDef.LabelCap
                : "EM.GeneMissingDef".Translate(geneData.thingDefName);
            Widgets.Label(defNameRect.RightPartPixels(defNameRect.width - LINE_HEIGHT), label);

            //Complexity
            rowRect.x += 200f;
            rowRect.width = ELEMENT_HEIGHT;
            Widgets.DrawTextureFitted(rowRect, TextureHelper.complexity, 1f);
            rowRect.x += ELEMENT_HEIGHT;
            Widgets.Label(rowRect, geneData.biostatCpx.ToString());
            rowRect.x += ELEMENT_HEIGHT;

            //Metabolism
            Widgets.DrawTextureFitted(rowRect, TextureHelper.metabolism, 1f);
            rowRect.x += ELEMENT_HEIGHT;
            Widgets.Label(rowRect, geneData.biostatMet.ToString());
            rowRect.x += ELEMENT_HEIGHT;

            //Archite
            Widgets.DrawTextureFitted(rowRect, TextureHelper.archite, 1f);
            rowRect.x += ELEMENT_HEIGHT;
            Widgets.Label(rowRect, geneData.biostatArc.ToString());
            rowRect.x += ELEMENT_HEIGHT;
            //Stats
            rowRect.width = 300f;
            rowRect.height = LINE_HEIGHT;
            Widgets.Label(rowRect, geneData.StatSummary());
            rowRect.height = ELEMENT_HEIGHT;
            // Edit button
            Rect editButtonRect = new(rowWidth - (2f * ELEMENT_HEIGHT), rowRect.y, rowRect.height, rowRect.height);
            if (Widgets.ButtonImage(editButtonRect, TexButton.Info))
            {
                Find.WindowStack.Add(new Dialog_GeneConfig(geneData.CopyFrom, geneData));
            }
            // Display delete button
            Rect deleteButtonRect = new(rowWidth - ELEMENT_HEIGHT, rowRect.y, rowRect.height, rowRect.height);
            if (Widgets.ButtonImage(deleteButtonRect, TexButton.Delete))
            {
                gene_MilkTypes.RemoveAt(i);
                i--;
            }
        }
    }
    private void AddGene(Gene_MilkTypeData geneData)
    {
        if (geneData.ThingDef == null) { return; }
        if (this.gene_MilkTypes.Where(x => x.ThingDef == geneData.ThingDef).FirstOrDefault() is Gene_MilkTypeData existingData)
        {
            existingData.CopyFrom(geneData);
            return;
        }
        this.gene_MilkTypes.Add(geneData);
    }
}

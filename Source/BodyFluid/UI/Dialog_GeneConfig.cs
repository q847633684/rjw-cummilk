using System;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.UI;
public class Dialog_GeneConfig : Window
{
    private readonly Gene_MilkTypeData gene_MilkType;
    private readonly Action<Gene_MilkTypeData> onConfirm;
    private static readonly Vector2 ButtonSize = new(120f, 32f);
    const float RowH = 28f;
    const float IconSize = 112f;
    string cpxBuffer;
    string metBuffer;
    string arcBuffer;

    public override Vector2 InitialSize => new(400f, 520f);
    public Dialog_GeneConfig(Action<Gene_MilkTypeData> onConfirm, Gene_MilkTypeData gene_MilkType = null)
    {
        this.onConfirm = onConfirm;
        this.draggable = true;
        this.closeOnAccept = false;
        this.closeOnClickedOutside = true;
        this.absorbInputAroundWindow = true;
        this.gene_MilkType = new Gene_MilkTypeData();
        if (gene_MilkType != null)
            this.gene_MilkType.CopyFrom(gene_MilkType);
        cpxBuffer = this.gene_MilkType.biostatCpx.ToString();
        metBuffer = this.gene_MilkType.biostatMet.ToString();
        arcBuffer = this.gene_MilkType.biostatArc.ToString();
    }

    public override void DoWindowContents(Rect inRect)
    {
        Text.Font = GameFont.Small;
        bool isEnterPressed = false;
        if (Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter))
        {
            isEnterPressed = true;
            Event.current.Use();
        }

        float y = inRect.y + 8f;
        float x = inRect.x;
        float w = inRect.width;

        Rect iconRect = new(x, y, IconSize, IconSize);
        Widgets.DrawTextureFitted(iconRect, TextureHelper.XenoBG, 1f);
        Widgets.DrawTextureFitted(iconRect, TextureHelper.milkBG, 1f);
        if (gene_MilkType.ThingDef != null)
            Widgets.ThingIcon(iconRect.ContractedBy(iconRect.width / 4f), gene_MilkType.ThingDef);

        Rect pickRect = new(x + IconSize + 6f, y, w - IconSize - 6f, ButtonSize.y);
        string thingButtonText = gene_MilkType.ThingDef?.LabelCap ?? Lang.ClickToSelect;
        if (Widgets.ButtonText(pickRect, thingButtonText))
            Find.WindowStack.Add(new Window_Search(gene_MilkType.SetMilkType));

        y += IconSize + 6f;
        y = DrawBiostatRow(inRect, y, "Complexity", "ComplexityDesc", -50, 50,
            TextureHelper.complexity, ref gene_MilkType.biostatCpx, ref cpxBuffer);
        y = DrawBiostatRow(inRect, y, "Metabolism", "MetabolismDesc", -50, 50,
            TextureHelper.metabolism, ref gene_MilkType.biostatMet, ref metBuffer);
        y = DrawBiostatRow(inRect, y, "ArchitesRequired", "ArchitesRequiredDesc", 0, 100,
            TextureHelper.archite, ref gene_MilkType.biostatArc, ref arcBuffer);

        y += 4f;
        y = DrawSectionHeader(inRect, y, Lang.MilkAmount);
        y = DrawGeneSliderRow(inRect, y, "BodyFluid.GeneConfigOffset".Translate(),
            ref gene_MilkType.milkAmountOffset, new FloatRange(-5f, 5f), -1f, OffsetLabel);
        y = DrawGeneSliderRow(inRect, y, "BodyFluid.GeneConfigFactor".Translate(),
            ref gene_MilkType.milkAmountFactor, new FloatRange(0f, 5f), 0.01f, FactorLabel);

        y += 2f;
        y = DrawSectionHeader(inRect, y, Lang.Join(Lang.Lactating, Lang.Efficiency));
        y = DrawGeneSliderRow(inRect, y, "BodyFluid.GeneConfigOffset".Translate(),
            ref gene_MilkType.milkEfficiencyOffset, new FloatRange(-5f, 5f), -1f, OffsetLabel);
        y = DrawGeneSliderRow(inRect, y, "BodyFluid.GeneConfigFactor".Translate(),
            ref gene_MilkType.milkEfficiencyFactor, new FloatRange(0f, 5f), 0.01f, FactorLabel);

        float footerTop = inRect.yMax - ButtonSize.y - 10f;
        Rect previewRect = new(x, footerTop - RowH - 4f, w, RowH);
        string amountEq = gene_MilkType.EquivalentMilkAmountMultiplier().ToStringByStyle(ToStringStyle.PercentZero);
        string effEq = gene_MilkType.EquivalentMilkEfficiencyMultiplier().ToStringByStyle(ToStringStyle.PercentZero);
        Widgets.Label(previewRect, "BodyFluid.GeneConfigEquivPreview".Translate(amountEq, effEq));

        Rect cancelRect = new(x, footerTop, w / 2f - 5f, ButtonSize.y);
        if (Widgets.ButtonText(cancelRect, Lang.Cancel))
            Find.WindowStack.TryRemove(this);

        Rect confirmRect = new(cancelRect.xMax + 10f, footerTop, w / 2f - 5f, ButtonSize.y);
        if (Widgets.ButtonText(confirmRect, Lang.Confirm) || isEnterPressed)
        {
            onConfirm?.Invoke(gene_MilkType);
            Find.WindowStack.TryRemove(this);
        }
    }

    static float DrawSectionHeader(Rect inRect, float y, string title)
    {
        Rect r = new(inRect.x, y, inRect.width, RowH);
        Text.Font = GameFont.Tiny;
        GUI.color = Color.gray;
        Widgets.Label(r, title);
        GUI.color = Color.white;
        Text.Font = GameFont.Small;
        return y + RowH;
    }

    static string OffsetLabel(float v) =>
        (v >= 0f ? "+" : "") + v.ToStringByStyle(ToStringStyle.PercentOne);

    static string FactorLabel(float v) => "×" + v.ToStringByStyle(ToStringStyle.PercentZero);

    float DrawBiostatRow(Rect inRect, float y, string labelKey, string tipKey, int min, int max,
        Texture2D icon, ref int value, ref string buffer)
    {
        Rect row = new(inRect.x, y, inRect.width, RowH);
        Rect labelRect = row.LeftPartPixels(200f);
        string label = labelKey.Translate() + " " + "BodyFluid.GeneConfigBiostatRange".Translate(min, max);
        Widgets.Label(labelRect, label);
        TooltipHandler.TipRegion(labelRect, tipKey.Translate());

        Rect iconRect = new(row.x + 202f, row.y, RowH, RowH);
        Widgets.DrawTextureFitted(iconRect, icon, 1f);
        Rect fieldRect = new(iconRect.xMax + 4f, row.y, row.xMax - iconRect.xMax - 4f, RowH);
        Widgets.TextFieldNumeric(fieldRect, ref value, ref buffer, min, max);
        return y + RowH + 2f;
    }

    float DrawGeneSliderRow(Rect inRect, float y, string rowLabel, ref float value, FloatRange range, float roundTo,
        Func<float, string> valueLabel)
    {
        Rect row = new(inRect.x, y, inRect.width, RowH);
        Rect lab = row.LeftPartPixels(72f);
        Widgets.Label(lab, rowLabel);
        Rect val = new(row.xMax - 64f, row.y, 64f, RowH);
        Widgets.Label(val, valueLabel(value));
        Rect slider = new(lab.xMax + 4f, row.y + 4f, val.xMin - lab.xMax - 8f, RowH - 4f);
        SettingsUi.Slider(slider, ref value, range, roundTo);
        return y + RowH + 2f;
    }
}
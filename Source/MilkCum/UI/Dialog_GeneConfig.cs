using System;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Data;
using UnityEngine;
using Verse;

namespace MilkCum.UI;
public class Dialog_GeneConfig : Window
{
    private readonly Gene_MilkTypeData gene_MilkType;
    private readonly Action<Gene_MilkTypeData> onConfirm;
    private static readonly Vector2 ButtonSize = new(120f, 32f);
    string cpxBuffer;
    string metBuffer;
    string arcBuffer;

    public override Vector2 InitialSize => new(280f, 450f);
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
        Rect iconRect = new(inRect.x, inRect.y + 10f, 128f, 128f);
        Widgets.DrawTextureFitted(iconRect, TextureHelper.XenoBG, 1f);
        Widgets.DrawTextureFitted(iconRect, TextureHelper.milkBG, 1f);
        if (this.gene_MilkType.ThingDef != null)
            Widgets.ThingIcon(iconRect.ContractedBy(iconRect.width / 4f), this.gene_MilkType.ThingDef);

        Rect iconSideRect = new(inRect.x + iconRect.width, inRect.y + 10f, inRect.width - iconRect.width, ButtonSize.y);
        string thingButtonText = this.gene_MilkType.ThingDef?.LabelCap ?? Lang.ClickToSelect;
        if (Widgets.ButtonText(iconSideRect, thingButtonText))
            Find.WindowStack.Add(new Window_Search(gene_MilkType.SetMilkType));

        iconSideRect.y += ButtonSize.y;
        Widgets.DrawTextureFitted(iconSideRect.LeftPartPixels(ButtonSize.y), TextureHelper.complexity, 1f);
        Widgets.TextFieldNumeric<int>(iconSideRect.RightPartPixels(iconSideRect.width - ButtonSize.y), ref this.gene_MilkType.biostatCpx, ref cpxBuffer, -50, 50);

        iconSideRect.y += ButtonSize.y;
        Widgets.DrawTextureFitted(iconSideRect.LeftPartPixels(ButtonSize.y), TextureHelper.metabolism, 1f);
        Widgets.TextFieldNumeric<int>(iconSideRect.RightPartPixels(iconSideRect.width - ButtonSize.y), ref this.gene_MilkType.biostatMet, ref metBuffer, -50, 50);

        iconSideRect.y += ButtonSize.y;
        Widgets.DrawTextureFitted(iconSideRect.LeftPartPixels(ButtonSize.y), TextureHelper.archite, 1f);
        Widgets.TextFieldNumeric<int>(iconSideRect.RightPartPixels(iconSideRect.width - ButtonSize.y), ref this.gene_MilkType.biostatArc, ref arcBuffer, 0, 100);

        Rect lineRect = new(inRect.x, iconSideRect.yMax, inRect.width, ButtonSize.y);
        Widgets.Label(lineRect, Lang.MilkAmount);
        lineRect.y += ButtonSize.y;
        float previousAmountOffset = this.gene_MilkType.milkAmountOffset;
        Widgets.HorizontalSlider(lineRect, ref this.gene_MilkType.milkAmountOffset, new FloatRange(-5f, 5f), (this.gene_MilkType.milkAmountOffset >= 0f ? "+" : "") + this.gene_MilkType.milkAmountOffset.ToStringByStyle(ToStringStyle.PercentOne));
        this.gene_MilkType.milkAmountOffset = SettingsUi.KeepRounded(previousAmountOffset, this.gene_MilkType.milkAmountOffset, 0f);
        lineRect.y += ButtonSize.y;
        float previousAmountFactor = this.gene_MilkType.milkAmountFactor;
        Widgets.HorizontalSlider(lineRect, ref this.gene_MilkType.milkAmountFactor, new FloatRange(0f, 5f), "x" + this.gene_MilkType.milkAmountFactor.ToStringByStyle(ToStringStyle.PercentZero), 0.01f);
        this.gene_MilkType.milkAmountFactor = SettingsUi.KeepRounded(previousAmountFactor, this.gene_MilkType.milkAmountFactor, 0.01f);
        lineRect.y += ButtonSize.y;
        Widgets.Label(lineRect, Lang.Join(Lang.Lactating, Lang.Efficiency));
        lineRect.y += ButtonSize.y;
        float previousEfficiencyOffset = this.gene_MilkType.milkEfficiencyOffset;
        Widgets.HorizontalSlider(lineRect, ref this.gene_MilkType.milkEfficiencyOffset, new FloatRange(-5f, 5f), (this.gene_MilkType.milkEfficiencyOffset >= 0f ? "+" : "") + this.gene_MilkType.milkEfficiencyOffset.ToStringByStyle(ToStringStyle.PercentOne));
        this.gene_MilkType.milkEfficiencyOffset = SettingsUi.KeepRounded(previousEfficiencyOffset, this.gene_MilkType.milkEfficiencyOffset, 0f);
        lineRect.y += ButtonSize.y;
        float previousEfficiencyFactor = this.gene_MilkType.milkEfficiencyFactor;
        Widgets.HorizontalSlider(lineRect, ref this.gene_MilkType.milkEfficiencyFactor, new FloatRange(0f, 5f), "x" + this.gene_MilkType.milkEfficiencyFactor.ToStringByStyle(ToStringStyle.PercentZero), 0.01f);
        this.gene_MilkType.milkEfficiencyFactor = SettingsUi.KeepRounded(previousEfficiencyFactor, this.gene_MilkType.milkEfficiencyFactor, 0.01f);

        Rect cancelRect = inRect;
        cancelRect.width = inRect.width / 2f - 5f;
        cancelRect.yMin = inRect.yMax - ButtonSize.y - 10f;
        if (Widgets.ButtonText(cancelRect, Lang.Cancel))
            Find.WindowStack.TryRemove(this);

        Rect confirmRect = inRect;
        confirmRect.xMin = cancelRect.xMax + 10f;
        confirmRect.yMin = inRect.yMax - ButtonSize.y - 10f;
        if (Widgets.ButtonText(confirmRect, Lang.Confirm) || isEnterPressed)
        {
            onConfirm?.Invoke(gene_MilkType);
            Find.WindowStack.TryRemove(this);
        }
    }
}

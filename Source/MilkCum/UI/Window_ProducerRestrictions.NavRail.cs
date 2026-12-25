using System.Collections.Generic;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Fluids;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace MilkCum.UI;

/// <summary>左侧竖向部位导航栏（异常优先、迷你液位条、可扩展支持 7+ 端口）。</summary>
public partial class Window_ProducerRestrictions
{
    void DrawNavRail(Rect r, FluidAccessSnapshot s)
    {
        UiFlowLayout.DrawBox(r, UiFlowLayout.ColRailBg, UiFlowLayout.ColCardBorder);

        var items = new List<(FluidAccessPartFocus focus, string title, string sub, Color accent, float bar01, Color barCol, PartAlertLevel alert, string alertTag)>(8);

        Comp_NanoBodysuit suit = WearFocusNano(s) ?? s.Nano;
        string wearSub = suit != null
            ? (suit.IsHololocked ? "🔒 " : "") + Comp_NanoBodysuit.BodyLabel(suit.BodyForm)
            : (s.FullyAssimilated ? "MilkCum.FluidAccessFullyLatexBadge".Translate() : s.AssimProgress.ToStringPercent());
        items.Add((FluidAccessPartFocus.Wear, "MilkCum.FluidAccessWearPanelTitle".Translate(), wearSub,
            UiFlowLayout.ColWearTitle, s.AssimProgress, UiFlowLayout.DetailPurple, s.WearAlertLevel, s.WearAlertTag));

        if (s.ShowBreasts)
        {
            float bf01 = comp != null && comp.maxFullness > 0.01f ? comp.Fullness / comp.maxFullness : 0f;
            string bSub = comp != null && producer.IsLactating()
                ? $"{comp.Fullness:0.##}/{comp.maxFullness:0.##}"
                : (s.BreastBody ?? "-");
            items.Add((FluidAccessPartFocus.Breasts, s.BreastTitle ?? "MilkCum.FluidAccessPartBreasts".Translate(), bSub,
                UiFlowLayout.ColBreastTitle, bf01, UiFlowLayout.FluidMilkColor, s.BreastAlertLevel, s.BreastAlertTag));
        }

        if (s.ShowGenitalsSemen)
        {
            string sSub = (s.GenitalSemenPill ?? "").Split('·')[0].Trim();
            if (s.TestisVitalityScale < 0.99f) sSub += $" · {s.TestisVitalityScale.ToStringPercent()}";
            items.Add((FluidAccessPartFocus.GenitalsSemen, s.GenitalSemenTitle ?? "MilkCum.FluidAccessPartGenitalsSemen".Translate(), sSub,
                UiFlowLayout.ColGenitalTitle, s.TestisVitalityScale, UiFlowLayout.FluidCumColor, s.GenitalSemenAlertLevel, s.GenitalSemenAlertTag));
        }

        if (s.ShowGenitalsVagina)
        {
            float wf01 = s.WombChamber.CapacityMl > 0.01f ? s.WombChamber.OccupiedMl / s.WombChamber.CapacityMl : 0f;
            string vSub = $"{s.WombChamber.OccupiedMl:0}/{s.WombChamber.CapacityMl:0} mL";
            items.Add((FluidAccessPartFocus.GenitalsVagina, s.GenitalVaginaTitle ?? "MilkCum.FluidAccessPartGenitalsVagina".Translate(), vSub,
                UiFlowLayout.ColGenitalTitle, wf01, UiFlowLayout.FluidGirlCumColor, s.GenitalVaginaAlertLevel, s.GenitalVaginaAlertTag));
        }

        if (s.ShowBladder)
        {
            float bl01 = s.BladderChamber.CapacityMl > 0.01f ? s.BladderChamber.OccupiedMl / s.BladderChamber.CapacityMl : 0f;
            string blSub = $"{s.BladderChamber.OccupiedMl:0}/{s.BladderChamber.CapacityMl:0} mL";
            items.Add((FluidAccessPartFocus.Bladder, s.BladderTitle ?? "MilkCum.FluidAccessPartBladder".Translate(), blSub,
                UiFlowLayout.ColUrinaryTitle, bl01, UiFlowLayout.FluidUrineColor, s.BladderAlertLevel, s.BladderAlertTag));
        }

        if (s.ShowAnus)
        {
            float an01 = s.RectumChamber.CapacityMl > 0.01f ? s.RectumChamber.OccupiedMl / s.RectumChamber.CapacityMl : 0f;
            string anSub = $"{s.RectumChamber.OccupiedMl:0}/{s.RectumChamber.CapacityMl:0} mL";
            items.Add((FluidAccessPartFocus.Anus, s.AnusTitle ?? "MilkCum.FluidAccessPartAnus".Translate(), anSub,
                UiFlowLayout.ColAnusTitle, an01, UiFlowLayout.DetailPurple, s.AnusAlertLevel, s.AnusAlertTag));
        }

        if (s.ShowHead)
        {
            items.Add((FluidAccessPartFocus.Head, s.HeadTitle ?? "MilkCum.UiPartHead".Translate(), s.HeadBody ?? "-",
                UiFlowLayout.ColHeadTitle, s.HeadMouthBlocked ? 1f : 0f,
                s.HeadLocked ? UiFlowLayout.DetailRed : UiFlowLayout.DetailGreen, s.HeadAlertLevel, s.HeadAlertTag));
        }

        const float itemH = 52f;
        const float gap = 5f;
        Rect inner = r.ContractedBy(6f);
        Rect viewRect = new(0f, 0f, inner.width - (items.Count * (itemH + gap) > inner.height ? 14f : 0f), items.Count * (itemH + gap));
        Widgets.BeginScrollView(inner, ref navScroll, viewRect);
        float y = 0f;
        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            Rect card = new(0f, y, viewRect.width, itemH);
            bool active = focus == it.focus;
            Color bg = active ? new Color(0.18f, 0.21f, 0.27f, 0.98f)
                : (Mouse.IsOver(card) ? new Color(0.14f, 0.165f, 0.205f, 0.95f) : UiFlowLayout.ColCardBg);
            Color border = active ? UiFlowLayout.ColActiveBorder
                : (it.alert == PartAlertLevel.Critical ? UiFlowLayout.DetailRed
                    : (it.alert == PartAlertLevel.Warn ? UiFlowLayout.DetailOrange : UiFlowLayout.ColCardBorder));
            UiFlowLayout.DrawBox(card, bg, border);

            // 左侧强调色竖条
            Widgets.DrawBoxSolid(new Rect(card.x + 1f, card.y + 4f, 3f, card.height - 8f), it.accent);

            GameFont oldF = Text.Font;
            TextAnchor oldA = Text.Anchor;
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = it.accent;
            float titleW = card.width - 14f;
            if (!it.alertTag.NullOrEmpty())
            {
                float aw = Mathf.Min(68f, Text.CalcSize(it.alertTag).x + 10f);
                titleW -= aw + 2f;
                UiFlowLayout.DrawPill(new Rect(card.xMax - aw - 5f, card.y + 4f, aw, 15f),
                    it.alertTag,
                    it.alert == PartAlertLevel.Critical ? UiFlowLayout.DetailRed : UiFlowLayout.DetailOrange);
            }
            Widgets.Label(new Rect(card.x + 8f, card.y + 3f, titleW, 17f), it.title);

            GUI.color = UiFlowLayout.DetailKey;
            Widgets.Label(new Rect(card.x + 8f, card.y + 21f, card.width - 14f, 15f), it.sub ?? "");
            GUI.color = Color.white;
            Text.Anchor = oldA;
            Text.Font = oldF;

            // 底部细进度条
            Rect bar = new(card.x + 8f, card.yMax - 9f, card.width - 14f, 5f);
            Widgets.DrawBoxSolid(bar, UiFlowLayout.BarTrackBg);
            float f01 = Mathf.Clamp01(it.bar01);
            if (f01 > 0.001f)
                Widgets.DrawBoxSolid(new Rect(bar.x, bar.y, Mathf.Max(2f, bar.width * f01), bar.height), it.barCol);

            if (Widgets.ButtonInvisible(card))
            {
                focus = it.focus;
                if (it.focus == FluidAccessPartFocus.Wear || it.focus == FluidAccessPartFocus.Head)
                    activeTab = WindowMainTab.Control;
                InvalidateRows();
                SoundDefOf.Click.PlayOneShotOnCamera();
            }
            y += itemH + gap;
        }
        Widgets.EndScrollView();
    }
}

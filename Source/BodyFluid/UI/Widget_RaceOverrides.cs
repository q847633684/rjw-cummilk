using System.Collections.Generic;
using BodyFluid.Core;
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

/// <summary>种族覆盖子 Tab：白名单、黑名单。跨帧保留输入 buffer，失焦后再写回列表。</summary>
public class Widget_RaceOverrides
{
    string raceAlwaysBuffer;
    string raceNeverBuffer;
    bool alwaysFocused;
    bool neverFocused;

    private static List<string> ParseCommaSeparatedDefNames(string text)
    {
        var list = new List<string>();
        if (string.IsNullOrWhiteSpace(text)) return list;
        foreach (string s in text.Split(','))
        {
            string t = s.Trim();
            if (!string.IsNullOrEmpty(t)) list.Add(t);
        }
        return list;
    }

    static string JoinList(List<string> src) => string.Join(", ", src ?? new List<string>());

    public void Draw(Rect inRect)
    {
        var list = new Listing_Standard { maxOneColumn = true, ColumnWidth = inRect.width - 20f };
        list.Begin(inRect);
        list.Label("BodyFluid.RaceOverridesSection".Translate());
        list.Gap(4f);

        Rect rAlways = list.GetRect(UNIT_SIZE);
        Widgets.Label(rAlways.LeftHalf(), "BodyFluid.RaceCanAlwaysLactate".Translate());
        Rect fieldAlways = rAlways.RightHalf();
        // BUG-13：只用焦点控件名判焦点，去掉 Mouse.IsOver 抖动。
        bool focusAlways = GUI.GetNameOfFocusedControl() == "BodyFluid_RaceAlways";
        if (!alwaysFocused)
            raceAlwaysBuffer = JoinList(BodyFluidSettings.raceCanAlwaysLactate);
        GUI.SetNextControlName("BodyFluid_RaceAlways");
        raceAlwaysBuffer = Widgets.TextField(fieldAlways, raceAlwaysBuffer ?? "", 256);
        if (alwaysFocused && !focusAlways)
            BodyFluidSettings.raceCanAlwaysLactate = ParseCommaSeparatedDefNames(raceAlwaysBuffer);
        alwaysFocused = focusAlways;
        list.Gap(6f);

        Rect rNever = list.GetRect(UNIT_SIZE);
        Widgets.Label(rNever.LeftHalf(), "BodyFluid.RaceCannotLactate".Translate());
        Rect fieldNever = rNever.RightHalf();
        // BUG-13：只用焦点控件名判焦点，去掉 Mouse.IsOver 抖动。
        bool focusNever = GUI.GetNameOfFocusedControl() == "BodyFluid_RaceNever";
        if (!neverFocused)
            raceNeverBuffer = JoinList(BodyFluidSettings.raceCannotLactate);
        GUI.SetNextControlName("BodyFluid_RaceNever");
        raceNeverBuffer = Widgets.TextField(fieldNever, raceNeverBuffer ?? "", 256);
        if (neverFocused && !focusNever)
            BodyFluidSettings.raceCannotLactate = ParseCommaSeparatedDefNames(raceNeverBuffer);
        neverFocused = focusNever;

        list.End();
    }

    /// <summary>设置窗关闭或主 Tab 切换时把 buffer 落盘到列表。</summary>
    public void CommitBuffers()
    {
        if (raceAlwaysBuffer != null)
            BodyFluidSettings.raceCanAlwaysLactate = ParseCommaSeparatedDefNames(raceAlwaysBuffer);
        if (raceNeverBuffer != null)
            BodyFluidSettings.raceCannotLactate = ParseCommaSeparatedDefNames(raceNeverBuffer);
        alwaysFocused = neverFocused = false;
    }
}

using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using UnityEngine;
using Verse;

using static MilkCum.Milk.Helpers.Constants;

namespace MilkCum.UI;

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
        list.Label("EM.RaceOverridesSection".Translate());
        list.Gap(4f);

        Rect rAlways = list.GetRect(UNIT_SIZE);
        Widgets.Label(rAlways.LeftHalf(), "EM.RaceCanAlwaysLactate".Translate());
        Rect fieldAlways = rAlways.RightHalf();
        bool focusAlways = Mouse.IsOver(fieldAlways) || GUI.GetNameOfFocusedControl() == "EM_RaceAlways";
        if (!alwaysFocused)
            raceAlwaysBuffer = JoinList(EqualMilkingSettings.raceCanAlwaysLactate);
        GUI.SetNextControlName("EM_RaceAlways");
        raceAlwaysBuffer = Widgets.TextField(fieldAlways, raceAlwaysBuffer ?? "", 256);
        if (alwaysFocused && !focusAlways)
            EqualMilkingSettings.raceCanAlwaysLactate = ParseCommaSeparatedDefNames(raceAlwaysBuffer);
        alwaysFocused = focusAlways;
        list.Gap(6f);

        Rect rNever = list.GetRect(UNIT_SIZE);
        Widgets.Label(rNever.LeftHalf(), "EM.RaceCannotLactate".Translate());
        Rect fieldNever = rNever.RightHalf();
        bool focusNever = Mouse.IsOver(fieldNever) || GUI.GetNameOfFocusedControl() == "EM_RaceNever";
        if (!neverFocused)
            raceNeverBuffer = JoinList(EqualMilkingSettings.raceCannotLactate);
        GUI.SetNextControlName("EM_RaceNever");
        raceNeverBuffer = Widgets.TextField(fieldNever, raceNeverBuffer ?? "", 256);
        if (neverFocused && !focusNever)
            EqualMilkingSettings.raceCannotLactate = ParseCommaSeparatedDefNames(raceNeverBuffer);
        neverFocused = focusNever;

        list.End();
    }

    /// <summary>设置窗关闭或主 Tab 切换时把 buffer 落盘到列表。</summary>
    public void CommitBuffers()
    {
        if (raceAlwaysBuffer != null)
            EqualMilkingSettings.raceCanAlwaysLactate = ParseCommaSeparatedDefNames(raceAlwaysBuffer);
        if (raceNeverBuffer != null)
            EqualMilkingSettings.raceCannotLactate = ParseCommaSeparatedDefNames(raceNeverBuffer);
        alwaysFocused = neverFocused = false;
    }
}

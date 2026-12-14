using System.Collections.Generic;
using System.Text;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>
/// 指定列：左自挤手/机亮灭，右他人名单非零摘要（全零显示「空」）。点开 Window_ProducerRestrictions。
/// </summary>
public class PawnColumnWorker_ProducerRestrictions : PawnColumnWorker
{
    const float BadgeGap = 2f;
    const float BadgePad = 3f;
    static readonly Color BadgeOnBg = new(0.42f, 0.62f, 0.32f, 0.55f);
    static readonly Color BadgeOffBg = new(0.28f, 0.28f, 0.28f, 0.55f);
    static readonly Color ButtonBg = new(0.32f, 0.26f, 0.18f, 0.92f);
    static readonly Color ButtonBorder = new(0.48f, 0.38f, 0.26f, 1f);

    struct CellCache
    {
        public int tick;
        public bool show;
        public bool showMilk;
        public bool hasCum;
        public string summary;
        public bool selfHand;
        public bool selfMach;
        public int suck, hand, mach, eat;
    }

    struct FlagsCache
    {
        public int tick;
        public bool show;
        public bool showMilk;
        public bool hasCum;
    }

    static readonly Dictionary<int, CellCache> CellCaches = new();
    static readonly Dictionary<int, FlagsCache> FlagsCaches = new();

    // OPT-01：徽章文案与宽度只译/量一次（Tiny 字号恒定）。
    static string _selfHandShort;
    static string SelfHandShort => _selfHandShort ??= "MilkCum.RestrictColSelfHandShort".Translate();
    static string _selfMachineShort;
    static string SelfMachineShort => _selfMachineShort ??= "MilkCum.RestrictColSelfMachineShort".Translate();
    static float? _selfHandShortW;
    static float SelfHandShortW => _selfHandShortW ??= Text.CalcSize(SelfHandShort).x + 6f;
    static float? _selfMachineShortW;
    static float SelfMachineShortW => _selfMachineShortW ??= Text.CalcSize(SelfMachineShort).x + 6f;

    public override void DoCell(Rect rect, Pawn pawn, PawnTable table)
    {
        if (!TryGetCellCache(pawn, out CellCache c)) return;

        Rect inner = rect.ContractedBy(1f);
        Widgets.DrawBoxSolid(inner, ButtonBg);
        GUI.color = ButtonBorder;
        Widgets.DrawBox(inner, 1);
        GUI.color = Color.white;
        if (Mouse.IsOver(rect))
            Widgets.DrawHighlight(rect);

        GameFont oldFont = Text.Font;
        TextAnchor oldAnchor = Text.Anchor;
        Color oldColor = GUI.color;

        Text.Font = GameFont.Tiny;
        float x = inner.x + BadgePad;
        if (c.showMilk)
        {
            float badgeH = Mathf.Min(16f, inner.height - 4f);
            float badgeW = Mathf.Max(16f, SelfHandShortW);
            float badgeW2 = Mathf.Max(16f, SelfMachineShortW);
            float by = inner.y + (inner.height - badgeH) * 0.5f;
            DrawSelfBadge(new Rect(x, by, badgeW, badgeH), SelfHandShort, c.selfHand);
            x += badgeW + BadgeGap;
            DrawSelfBadge(new Rect(x, by, badgeW2, badgeH), SelfMachineShort, c.selfMach);
            x += badgeW2 + BadgePad + 2f;
        }

        Text.Font = GameFont.Tiny;
        Text.Anchor = TextAnchor.MiddleLeft;
        GUI.color = Color.white;
        Widgets.Label(new Rect(x, inner.y, inner.xMax - x - BadgePad, inner.height), c.summary);

        Text.Font = oldFont;
        Text.Anchor = oldAnchor;
        GUI.color = oldColor;

        if (Widgets.ButtonInvisible(rect))
        {
            var comp = pawn.CompMilkCumMilkable();
            comp?.EnsureAllowedLists();
            comp?.EnsureMilkSettings();
            InvalidateCellCache(pawn);
            Find.WindowStack.Add(new Window_ProducerRestrictions(pawn));
        }

        if (Mouse.IsOver(rect))
        {
            string listTip;
            if (c.showMilk)
                listTip = string.Format("MilkCum.RestrictColSummaryTip".Translate(), c.suck, c.hand, c.mach, c.eat);
            else if (c.hasCum)
                listTip = string.Format("MilkCum.RestrictColSummaryEatOnlyCumTip".Translate(), c.eat);
            else
                listTip = string.Format("MilkCum.RestrictColSummaryEatOnlyTip".Translate(), c.eat);
            string tip = "MilkCum.ProducerRestrictionsColumnTip".Translate();
            if (c.showMilk)
            {
                string selfTip = string.Format(
                    "MilkCum.RestrictColSelfTip".Translate(),
                    c.selfHand ? "MilkCum.RestrictColOn".Translate() : "MilkCum.RestrictColOff".Translate(),
                    c.selfMach ? "MilkCum.RestrictColOn".Translate() : "MilkCum.RestrictColOff".Translate());
                tip += "\n" + selfTip;
            }
            if (c.hasCum && c.showMilk)
                tip += "\n" + "MilkCum.RestrictColBothPartsTip".Translate();
            TooltipHandler.TipRegion(rect, tip + "\n\n" + listTip);
        }
    }

    static bool TryGetCellCache(Pawn pawn, out CellCache c)
    {
        c = default;
        if (pawn == null) return false;
        int id = pawn.thingIDNumber;
        int tick = Find.TickManager.TicksGame;
        if (CellCaches.TryGetValue(id, out c) && c.tick == tick)
            return c.show;

        if (!TryGetProducerFlags(pawn, out bool showMilk, out bool hasCum))
        {
            c = new CellCache { tick = tick, show = false };
            CellCaches[id] = c;
            return false;
        }

        CompMilkCumMilkable comp = pawn.CompMilkCumMilkable();
        int suck = CountAlive(comp?.allowedSucklers);
        int hand = CountAlive(comp?.allowedHandMilkers);
        int mach = CountAlive(comp?.allowedMachineMilkers);
        int eat = CountAlive(comp?.allowedConsumers);
        c = new CellCache
        {
            tick = tick,
            show = true,
            showMilk = showMilk,
            hasCum = hasCum,
            summary = BuildListSummary(showMilk, suck, hand, mach, eat),
            selfHand = comp?.MilkSettings?.allowSelfHand ?? true,
            selfMach = comp?.MilkSettings?.allowSelfMachine ?? true,
            suck = suck,
            hand = hand,
            mach = mach,
            eat = eat
        };
        CellCaches[id] = c;
        return true;
    }

    /// <summary>窗口关闭或名单改动后清掉该产主缓存，下帧重算摘要。</summary>
    internal static void ClearTransientCaches()
    {
        CellCaches.Clear();
        FlagsCaches.Clear();
    }

    internal static void InvalidateCellCache(Pawn pawn)
    {
        if (pawn == null) return;
        int id = pawn.thingIDNumber;
        CellCaches.Remove(id);
        FlagsCaches.Remove(id);
    }

    static int CountAlive(IEnumerable<Pawn> list)
    {
        if (list == null) return 0;
        int n = 0;
        foreach (Pawn p in list)
        {
            if (p != null && !p.Destroyed) n++;
        }
        return n;
    }

    static void DrawSelfBadge(Rect r, string text, bool on)
    {
        Widgets.DrawBoxSolid(r, on ? BadgeOnBg : BadgeOffBg);
        Color old = GUI.color;
        GUI.color = on ? Color.white : new Color(0.65f, 0.65f, 0.65f);
        Text.Anchor = TextAnchor.MiddleCenter;
        Text.Font = GameFont.Tiny;
        Widgets.Label(r, text);
        GUI.color = old;
        Text.Anchor = TextAnchor.UpperLeft;
    }

    /// <summary>只显示非零段；全零为「空」。数字占位用 string.Format，避免 Translate(int×N) 吃掉 {2}。</summary>
    internal static string BuildListSummary(bool showMilk, int suck, int hand, int mach, int eat)
    {
        if (!showMilk)
        {
            if (eat <= 0) return "MilkCum.RestrictColEmpty".Translate();
            return string.Format("MilkCum.RestrictColPartEat".Translate(), eat);
        }
        var parts = new List<string>(4);
        if (suck > 0) parts.Add(string.Format("MilkCum.RestrictColPartSuckle".Translate(), suck));
        if (hand > 0) parts.Add(string.Format("MilkCum.RestrictColPartHand".Translate(), hand));
        if (mach > 0) parts.Add(string.Format("MilkCum.RestrictColPartMachine".Translate(), mach));
        if (eat > 0) parts.Add(string.Format("MilkCum.RestrictColPartEat".Translate(), eat));
        if (parts.Count == 0) return "MilkCum.RestrictColEmpty".Translate();
        string sep = "MilkCum.RestrictColSep".Translate();
        var sb = new StringBuilder();
        for (int i = 0; i < parts.Count; i++)
        {
            if (i > 0) sb.Append(sep);
            sb.Append(parts[i]);
        }
        return sb.ToString();
    }

    /// <summary>人形，或有产奶部位/动物预配置，或有射液生殖器 → 可开指定。</summary>
    internal static bool ShouldShowFor(Pawn pawn)
        => TryGetProducerFlags(pawn, out _, out _);

    /// <summary>产奶列 / 射精列显隐；同 tick 缓存，表格与指定窗共用。</summary>
    internal static bool TryGetProducerFlags(Pawn pawn, out bool showMilk, out bool hasCum)
    {
        showMilk = false;
        hasCum = false;
        if (pawn?.CompMilkCumMilkable() == null) return false;

        int id = pawn.thingIDNumber;
        int tick = Find.TickManager.TicksGame;
        if (FlagsCaches.TryGetValue(id, out FlagsCache cached) && cached.tick == tick)
        {
            showMilk = cached.showMilk;
            hasCum = cached.hasCum;
            return cached.show;
        }

        showMilk = pawn.ShowsMilkRestrictionColumns();
        hasCum = pawn.HasOrgasmFluidGenitals();
        bool show = pawn.RaceProps?.Humanlike == true || showMilk || hasCum;
        FlagsCaches[id] = new FlagsCache { tick = tick, show = show, showMilk = showMilk, hasCum = hasCum };
        return show;
    }

    protected override string GetHeaderTip(PawnTable table)
        => "MilkCum.ProducerRestrictionsColumnTip".Translate();

    public override int GetMinWidth(PawnTable table) => 108;
    public override int GetOptimalWidth(PawnTable table) => 140;
}

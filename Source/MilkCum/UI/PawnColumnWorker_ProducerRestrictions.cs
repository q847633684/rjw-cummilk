using System.Collections.Generic;
using System.Text;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>
/// 体液权限列：可选锁标 + 自挤手/机亮灭 + 他人名单摘要。点开 Window_ProducerRestrictions。
/// </summary>
public class PawnColumnWorker_ProducerRestrictions : PawnColumnWorker
{
    const float BadgePad = 3f;
    static readonly Color ButtonBg = new(0.32f, 0.26f, 0.18f, 0.92f);
    static readonly Color ButtonBorder = new(0.48f, 0.38f, 0.26f, 1f);

    struct CellCache
    {
        public int tick;
        public bool show;
        public bool showMilk;
        public bool hasCum;
        public bool locked;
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

    static string _consentBtnLabel;
    static string ConsentBtnLabel => _consentBtnLabel ??= "MilkCum.RestrictColButtonLabel".Translate();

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

        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.MiddleCenter;
        GUI.color = c.locked ? new Color(1f, 0.88f, 0.45f) : Color.white;
        string label = c.locked ? ("🔒 " + ConsentBtnLabel) : ConsentBtnLabel;
        Widgets.Label(inner.ContractedBy(BadgePad, 0f), label);

        Text.Font = oldFont;
        Text.Anchor = oldAnchor;
        GUI.color = oldColor;

        if (Widgets.ButtonInvisible(rect))
        {
            var comp = pawn.CompMilkCumMilkable();
            comp?.EnsureAllowedLists();
            comp?.EnsureMilkSettings();
            InvalidateCellCache(pawn);
            Find.WindowStack.Add(new Window_ProducerRestrictions(pawn, (Find.Selector?.SingleSelectedThing as Pawn)));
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
            if (c.locked)
                tip = "MilkCum.FluidAccessLockedTip.WithBody".Translate("MilkCum.FluidAccessLockedTip".Translate(), tip);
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
        int eat = CountAliveUnion(comp?.allowedConsumers, comp?.allowedCumConsumers);
        c = new CellCache
        {
            tick = tick,
            show = true,
            showMilk = showMilk,
            hasCum = hasCum,
            locked = FluidAccessUiHelper.HasAnyAccessLockOrSeal(pawn),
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

    static int CountAliveUnion(IEnumerable<Pawn> a, IEnumerable<Pawn> b)
    {
        if (a == null && b == null) return 0;
        var seen = new HashSet<Pawn>();
        if (a != null)
            foreach (Pawn p in a)
                if (p != null && !p.Destroyed) seen.Add(p);
        if (b != null)
            foreach (Pawn p in b)
                if (p != null && !p.Destroyed) seen.Add(p);
        return seen.Count;
    }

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

    internal static bool ShouldShowFor(Pawn pawn)
        => TryGetProducerFlags(pawn, out _, out _);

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

    public override int GetMinWidth(PawnTable table) => 64;
    public override int GetOptimalWidth(PawnTable table) => 76;
}

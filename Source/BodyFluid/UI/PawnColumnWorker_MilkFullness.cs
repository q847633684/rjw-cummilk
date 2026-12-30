using System.Collections.Generic;
using System.Text;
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

public class PawnColumnWorker_MilkFullness : PawnColumnWorker_Text
{
    static readonly List<BreastPoolEntry> ColumnPoolScratch = new(8);

    const float ImbalanceEps = 0.05f;
    static readonly Color StretchTint = new(1f, 0.72f, 0.25f, 0.28f);
    static readonly Color InflamedTint = new(1f, 0.35f, 0.35f, 0.32f);

    /// <summary>OPT-01：同帧 DoCell/GetTextFor 只算一次 SortValue（键为 Pawn+tick）。</summary>
    static Pawn _cachePawn;
    static int _cacheTick = -1;
    static float _cacheValue;

    static float SortValueCached(Pawn pawn)
    {
        int tick = Find.TickManager != null ? Find.TickManager.TicksGame : -1;
        if (pawn == _cachePawn && tick == _cacheTick)
            return _cacheValue;
        _cachePawn = pawn;
        _cacheTick = tick;
        _cacheValue = SortValue(pawn);
        return _cacheValue;
    }

    /// <summary>P3：新开局/读档时清空缓存引用，避免跨存档滞留上一个存档的 Pawn 强引用。</summary>
    internal static void ClearTransientCaches()
    {
        _cachePawn = null;
        _cacheTick = -1;
    }

    public override void DoCell(Rect rect, Pawn pawn, PawnTable table)
    {
        Rect cell = new(rect.x, rect.y, rect.width, Mathf.Min(rect.height, 30f));
        var comp = pawn?.Comp_BodyFluidMilkable();
        if (comp != null && pawn.IsLactating())
        {
            bool inflamed = comp.MastitisInflamedSides != null && comp.MastitisInflamedSides.Count > 0;
            float ratio = SortValueCached(pawn);
            if (inflamed)
                Widgets.DrawBoxSolid(cell, InflamedTint);
            else if (ratio > 1.001f)
                Widgets.DrawBoxSolid(cell, StretchTint);
        }

        string text = GetTextFor(pawn);
        if (text == null) return;
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.MiddleCenter;
        Text.WordWrap = false;
        Widgets.Label(cell, text);
        Text.WordWrap = true;
        Text.Anchor = TextAnchor.UpperLeft;
        if (Mouse.IsOver(cell))
        {
            string tip = GetTip(pawn);
            if (!tip.NullOrEmpty())
                TooltipHandler.TipRegion(cell, tip);
        }
    }

    public override int GetMinWidth(PawnTable table)
        => Mathf.Max(base.GetMinWidth(table), def != null && def.width > 0 ? def.width : 56);

    protected override string GetTextFor(Pawn pawn)
    {
        float v = SortValueCached(pawn);
        if (v < 0f) return "-";
        return v.ToStringPercent();
    }

    public override int Compare(Pawn a, Pawn b) => SortValue(a).CompareTo(SortValue(b));

    /// <summary>相对 maxFullness（含适应）；撑大期可 &gt;100%，与健康页悬停同口径。</summary>
    static float SortValue(Pawn pawn)
    {
        if (pawn == null || !pawn.IsLactating()) return -1f;
        var comp = pawn.Comp_BodyFluidMilkable();
        if (comp == null) return -1f;
        float maxF = Mathf.Max(0.01f, comp.maxFullness);
        return comp.Fullness / maxF;
    }

    protected override string GetTip(Pawn pawn)
    {
        if (pawn == null || !pawn.IsLactating()) return null;
        var comp = pawn.Comp_BodyFluidMilkable();
        if (comp == null) return null;
        pawn.GetBreastPoolEntries(ColumnPoolScratch);
        var entries = ColumnPoolScratch;
        if (entries == null || entries.Count == 0) return null;

        float leftFull = 0f, leftCap = 0f, rightFull = 0f, rightCap = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            float f = comp.GetFullnessForKey(e.Key);
            float c = Mathf.Max(0.001f, e.Capacity);
            if (e.IsLeft) { leftFull += f; leftCap += c; }
            else { rightFull += f; rightCap += c; }
        }
        float leftPct = leftFull / Mathf.Max(0.001f, leftCap);
        float rightPct = rightFull / Mathf.Max(0.001f, rightCap);
        float totalPct = SortValue(pawn);

        var sb = new StringBuilder();
        sb.AppendLine("BodyFluid.MilkFullnessColumnTipProduct".Translate(ProductLabel(pawn)));
        sb.AppendLine("BodyFluid.MilkFullnessColumnTipBody".Translate(totalPct.ToStringPercent()));
        sb.AppendLine("BodyFluid.MilkFullnessColumnTipDays".Translate(RemainingDaysText(pawn)));
        sb.AppendLine("BodyFluid.MilkFullnessColumnTipDose".Translate(EquivalentDoseText(pawn)));
        if (Mathf.Abs(leftPct - rightPct) >= ImbalanceEps)
            sb.AppendLine("BodyFluid.MilkFullnessColumnTipSides".Translate(
                leftPct.ToStringPercent(), rightPct.ToStringPercent()));
        string inflamed = MilkRiskTipHelper.FormatInflamedSides(comp);
        if (!string.IsNullOrEmpty(inflamed))
            sb.AppendLine("BodyFluid.MilkFullnessColumnTipMastitis".Translate(inflamed));
        return sb.ToString().TrimEnd();
    }

    static string ProductLabel(Pawn pawn)
    {
        ThingDef milk = pawn?.MilkDef();
        return milk != null ? milk.LabelCap : "-";
    }

    static string RemainingDaysText(Pawn pawn)
    {
        var lact = pawn?.LactatingHediffComp();
        if (lact == null) return "-";
        if (lact.IsPermanentLactation) return Lang.Permanent;
        lact.EnsureReserveInitialized();
        if (lact.RemainingDays <= 0f) return "-";
        return lact.RemainingDays.ToString("F1") + "d";
    }

    static string EquivalentDoseText(Pawn pawn)
    {
        if (pawn == null || !pawn.IsLactating()) return "-";
        var lact = pawn.LactatingHediffComp();
        if (lact == null) return "-";
        float doses = lact.EquivalentDrugDoses;
        return doses > 0f ? doses.ToString("F1") : "-";
    }

    protected override string GetHeaderTip(PawnTable table)
        => "BodyFluid.MilkFullnessColumnTip".Translate();
}

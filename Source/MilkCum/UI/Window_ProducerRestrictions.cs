using System;
using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using Cumpilation.Cumflation;
using Cumpilation.Leaking;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace MilkCum.UI;

/// <summary>
/// 指定窗：只读奶情 → 自己操作 → 他人白名单（吸/手/机/吃）。见 记忆库/要点.md。
/// </summary>
public class Window_ProducerRestrictions : Window
{
    const float RowH = 30f;
    const float IconH = 28f;
    const float CheckColW = 52f;
    const float RelColW = 80f;
    const float HeaderH = 22f;
    const float HintH = 36f;
    const float SelfBarH = 28f;
    const float InfoRowH = 42f;
    const float InfoLabelH = 16f;
    const float ScrollGutter = 16f;
    /// <summary>filterChipKinds: 0全部 1人形 2动物 3机械 4仅已勾选</summary>
    const int KindCheckedOnly = 4;

    readonly Pawn producer;
    readonly CompMilkCumMilkable comp;
    readonly QuickSearchWidget searchWidget = new();
    readonly List<string> filterChipLabels = new();
    readonly List<int> filterChipKinds = new();

    Vector2 scrollPos;
    int filterChipIndex;
    List<Pawn> cachedRows;
    string cachedRowsKey;
    HashSet<Pawn> cachedCandidateSet;

    public Window_ProducerRestrictions(Pawn pawn)
    {
        producer = pawn;
        comp = pawn?.CompMilkCumMilkable();
        closeOnClickedOutside = true;
        draggable = true;
        doCloseX = true;
        comp?.EnsureAllowedLists();
        RebuildFilterChips();
    }

    bool chipLabelsDirty = true;

    void InvalidateRows()
    {
        cachedRows = null;
        cachedRowsKey = null;
        cachedCandidateSet = null;
        chipLabelsDirty = true;
    }

    string RowsCacheKey()
    {
        int kind = filterChipKinds.Count > 0
            ? filterChipKinds[Mathf.Clamp(filterChipIndex, 0, filterChipKinds.Count - 1)]
            : 0;
        string q = searchWidget.filter is { Active: true } ? (searchWidget.filter.Text ?? "") : "";
        return kind.ToString() + "|" + q;
    }

    List<Pawn> GetRowsCached()
    {
        string key = RowsCacheKey();
        if (cachedRows == null || cachedRowsKey != key)
        {
            cachedRows = BuildRows();
            cachedRowsKey = key;
        }
        return cachedRows;
    }

    public override Vector2 InitialSize => new(720f, 640f);

    public override void PreClose()
    {
        PawnColumnWorker_ProducerRestrictions.InvalidateCellCache(producer);
        base.PreClose();
    }

    bool ShowMilkColumns =>
        PawnColumnWorker_ProducerRestrictions.TryGetProducerFlags(producer, out bool showMilk, out _) && showMilk;

    /// <summary>仅精液部位、无产奶列 → 吃精液；奶+精并存 → 吃奶/精；仅奶 → 吃制品。</summary>
    enum ConsumeLabelMode { Milk, Cum, Both }

    static Breastfeed PolicyFor(Pawn producer, out bool overseerBreastfeed)
    {
        overseerBreastfeed = false;
        if (producer?.RaceProps == null) return null;
        if (producer.RaceProps.Humanlike)
        {
            overseerBreastfeed = MilkCumSettings.humanlikeBreastfeed?.OverseerBreastfeed == true;
            return MilkCumSettings.humanlikeBreastfeed;
        }
        if (producer.RaceProps.Animal)
            return MilkCumSettings.animalBreastfeed;
        if (producer.RaceProps.IsMechanoid)
            return MilkCumSettings.mechanoidBreastfeed;
        return null;
    }

    static IEnumerable<Pawn> EnumerateColonyPawns()
    {
        if (Find.Maps == null) yield break;
        foreach (Map map in Find.Maps)
        {
            if (map?.mapPawns == null) continue;
            foreach (Pawn p in map.mapPawns.PawnsInFaction(Faction.OfPlayer))
            {
                if (p != null && !p.Destroyed)
                    yield return p;
            }
            foreach (Pawn p in map.mapPawns.PrisonersOfColony)
            {
                if (p != null && !p.Destroyed)
                    yield return p;
            }
        }
    }

    void RebuildFilterChips()
    {
        filterChipLabels.Clear();
        filterChipKinds.Clear();
        filterChipKinds.Add(0);
        filterChipKinds.Add(1);
        if (ShowMilkColumns)
        {
            Breastfeed bf = PolicyFor(producer, out bool overseerBf);
            if (bf is { AllowBreastfeeding: true, BreastfeedAnimal: true })
                filterChipKinds.Add(2);
            if (bf is { AllowBreastfeeding: true, BreastfeedMechanoid: true } || overseerBf)
                filterChipKinds.Add(3);
        }
        filterChipKinds.Add(KindCheckedOnly);
        for (int i = 0; i < filterChipKinds.Count; i++)
            filterChipLabels.Add(BaseFilterLabel(filterChipKinds[i]));
        if (filterChipIndex >= filterChipLabels.Count)
            filterChipIndex = 0;
    }

    static string BaseFilterLabel(int kind) => kind switch
    {
        1 => "MilkCum.RestrictFilterHumanlike".Translate(),
        2 => "MilkCum.RestrictFilterAnimal".Translate(),
        3 => "MilkCum.RestrictFilterMechanoid".Translate(),
        KindCheckedOnly => "MilkCum.RestrictFilterChecked".Translate(),
        _ => "MilkCum.RestrictFilterAll".Translate(),
    };

    void SyncFilterChipLabels(bool showMilk)
    {
        if (!chipLabelsDirty) return;
        chipLabelsDirty = false;
        HashSet<Pawn> set = GetCandidateSet();
        int all = set.Count;
        int humanlike = 0, animal = 0, mechanoid = 0, checkedOnly = 0;
        foreach (Pawn p in set)
        {
            switch (KindOf(p))
            {
                case 1: humanlike++; break;
                case 2: animal++; break;
                case 3: mechanoid++; break;
            }
            if (IsCheckedAny(p, showMilk)) checkedOnly++;
        }
        for (int i = 0; i < filterChipKinds.Count; i++)
        {
            int kind = filterChipKinds[i];
            int count = kind switch
            {
                1 => humanlike,
                2 => animal,
                3 => mechanoid,
                KindCheckedOnly => checkedOnly,
                _ => all,
            };
            filterChipLabels[i] = BaseFilterLabel(kind) + "(" + count + ")";
        }
    }

    bool IsSucklerCandidate(Pawn p, Breastfeed bf, bool overseerBf)
    {
        if (p == null || bf == null || !bf.AllowBreastfeeding) return false;
        if (p.RaceProps.Humanlike) return bf.BreastfeedHumanlike;
        if (p.RaceProps.Animal) return bf.BreastfeedAnimal;
        if (p.RaceProps.IsMechanoid)
        {
            if (bf.BreastfeedMechanoid) return true;
            return overseerBf && MechanitorUtility.IsMechanitor(producer)
                && MechanitorUtility.GetOverseer(p) == producer;
        }
        return false;
    }

    static bool IsConsumerCandidate(Pawn p) => p?.RaceProps?.Humanlike == true;

    static bool IsMilkerCandidate(Pawn p) => p?.RaceProps?.Humanlike == true;

    static int KindOf(Pawn p)
    {
        if (p.RaceProps.Humanlike) return 1;
        if (p.RaceProps.Animal) return 2;
        if (p.RaceProps.IsMechanoid) return 3;
        return 0;
    }

    bool IsCheckedAny(Pawn p, bool? showMilkOverride = null)
    {
        bool showMilk = showMilkOverride ?? ShowMilkColumns;
        bool suck = showMilk && (comp.allowedSucklers?.Contains(p) ?? false);
        bool hand = showMilk && (comp.allowedHandMilkers?.Contains(p) ?? false);
        bool machine = showMilk && (comp.allowedMachineMilkers?.Contains(p) ?? false);
        bool eat = comp.allowedConsumers != null && comp.allowedConsumers.Contains(p);
        return suck || hand || machine || eat;
    }

    void AddListMembers(HashSet<Pawn> set, List<Pawn> list)
    {
        if (list == null) return;
        foreach (Pawn p in list)
            if (p != null && !p.Destroyed && p != producer)
                set.Add(p);
    }

    HashSet<Pawn> GetCandidateSet()
    {
        if (cachedCandidateSet != null) return cachedCandidateSet;
        Breastfeed bf = PolicyFor(producer, out bool overseerBf);
        var set = new HashSet<Pawn>();
        foreach (Pawn p in EnumerateColonyPawns())
        {
            if (p == producer) continue;
            bool suckle = ShowMilkColumns && IsSucklerCandidate(p, bf, overseerBf);
            bool milker = ShowMilkColumns && IsMilkerCandidate(p);
            bool consume = IsConsumerCandidate(p);
            if (suckle || milker || consume)
                set.Add(p);
        }
        AddListMembers(set, comp.allowedSucklers);
        AddListMembers(set, comp.allowedHandMilkers);
        AddListMembers(set, comp.allowedMachineMilkers);
        AddListMembers(set, comp.allowedConsumers);
        cachedCandidateSet = set;
        return set;
    }

    List<Pawn> BuildRows()
    {
        HashSet<Pawn> set = GetCandidateSet();
        int kindFilter = filterChipKinds.Count > 0
            ? filterChipKinds[Mathf.Clamp(filterChipIndex, 0, filterChipKinds.Count - 1)]
            : 0;
        QuickSearchFilter filter = searchWidget.filter;

        return set
            .Where(p =>
            {
                if (kindFilter == KindCheckedOnly)
                {
                    if (!IsCheckedAny(p)) return false;
                }
                else if (kindFilter != 0 && KindOf(p) != kindFilter)
                    return false;
                if (filter is { Active: true })
                {
                    string rel = RelationLabel(producer, p);
                    string role = RoleTag(p);
                    if (!filter.Matches(p.LabelCap) && !filter.Matches(p.LabelShort) && !filter.Matches(rel)
                        && (role.NullOrEmpty() || !filter.Matches(role)))
                        return false;
                }
                return true;
            })
            .OrderBy(p => RelationLabel(producer, p))
            .ThenBy(p => p.LabelShort ?? "")
            .ToList();
    }

    void SetInList(List<Pawn> list, Pawn p, bool on, bool playSound = true)
    {
        if (list == null || p == null) return;
        if (on)
        {
            if (!list.Contains(p))
            {
                list.Add(p);
                if (playSound) SoundDefOf.Click.PlayOneShotOnCamera();
                InvalidateRows();
            }
        }
        else if (list.Remove(p))
        {
            if (playSound) SoundDefOf.Click.PlayOneShotOnCamera();
            InvalidateRows();
        }
    }

    void BulkSetColumn(List<Pawn> list, bool on, Func<Pawn, bool> canToggle)
    {
        comp?.EnsureAllowedLists();
        if (list == null || canToggle == null) return;
        bool any = false;
        foreach (Pawn p in GetRowsCached())
        {
            if (!canToggle(p)) continue;
            if (on)
            {
                if (!list.Contains(p))
                {
                    list.Add(p);
                    any = true;
                }
            }
            else if (list.Remove(p))
                any = true;
        }
        if (any)
        {
            SoundDefOf.Click.PlayOneShotOnCamera();
            InvalidateRows();
        }
    }

    static string RelationLabel(Pawn producer, Pawn other)
    {
        if (producer?.relations == null || other == null)
            return "MilkCum.RestrictRelNone".Translate();
        PawnRelationDef def = producer.GetMostImportantRelation(other);
        if (def == null)
            return "MilkCum.RestrictRelNone".Translate();
        if (ChineseKinshipHelper.ShouldApply
            && ChineseKinshipHelper.TryGetChineseRelationLabel(producer, other, def, out string zh)
            && !string.IsNullOrEmpty(zh))
            return zh;
        return def.GetGenderSpecificLabelCap(other);
    }

    static string RoleTag(Pawn p)
    {
        if (p == null) return null;
        if (p.IsPrisonerOfColony) return "MilkCum.RestrictRolePrisoner".Translate();
        if (p.IsSlaveOfColony) return "MilkCum.RestrictRoleSlave".Translate();
        if (p.IsColonist) return "MilkCum.RestrictRoleColonist".Translate();
        return null;
    }

    static PawnColumnDef MilkColumn(string defName)
        => DefDatabase<PawnColumnDef>.GetNamedSilentFail(defName);

    static string ColumnLabel(PawnColumnDef col)
        => col != null ? col.LabelCap : "";

    float DrawInfoRow(Rect inRect, float y)
    {
        Rect row = new(inRect.x, y, inRect.width, InfoRowH);
        int n = 5;
        float gap = 4f;
        float cellW = (row.width - gap * (n - 1)) / n;
        float x = row.x;
        DrawInfoCell(new Rect(x, row.y, cellW, row.height), ColumnLabel(MilkCumDefOf.Milk_MilkType),
            MilkTableCellFormat.ProductLabel(producer));
        x += cellW + gap;
        DrawInfoCell(new Rect(x, row.y, cellW, row.height), ColumnLabel(MilkCumDefOf.Milk_Lactating),
            MilkTableCellFormat.LactatingShort(producer));
        x += cellW + gap;
        DrawInfoCell(new Rect(x, row.y, cellW, row.height), ColumnLabel(MilkCumDefOf.Milk_Fullness),
            MilkTableCellFormat.FullnessText(producer));
        x += cellW + gap;
        DrawInfoCell(new Rect(x, row.y, cellW, row.height), ColumnLabel(MilkCumDefOf.Milk_RemainingDays),
            MilkTableCellFormat.RemainingDaysText(producer));
        x += cellW + gap;
        DrawInfoCell(new Rect(x, row.y, cellW, row.height), ColumnLabel(MilkColumn("Milk_EquivalentDose")),
            MilkTableCellFormat.EquivalentDoseText(producer));
        return y + InfoRowH + 6f;
    }

    static void DrawInfoCell(Rect r, string label, string value)
    {
        GameFont old = Text.Font;
        TextAnchor oldA = Text.Anchor;
        Text.Font = GameFont.Tiny;
        GUI.color = Color.gray;
        Widgets.Label(new Rect(r.x, r.y, r.width, InfoLabelH), label);
        GUI.color = Color.white;
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.UpperLeft;
        Widgets.Label(new Rect(r.x, r.y + InfoLabelH, r.width, r.height - InfoLabelH), value ?? "-");
        Text.Font = old;
        Text.Anchor = oldA;
    }

    float DrawSelfOpsRow(Rect inRect, float y, bool showMilk)
    {
        comp.EnsureMilkSettings();
        MilkSettings ms = comp.MilkSettings;
        var slots = new List<(string label, bool show, Action<Rect> draw)>();
        if (showMilk)
        {
            slots.Add(("MilkCum.RestrictSelfHand".Translate(), true, r => DrawSelfHandCheck(r, ms)));
            slots.Add(("MilkCum.RestrictSelfMachine".Translate(), true, r => DrawSelfMachineCheck(r, ms)));
        }
        slots.Add((ColumnLabel(MilkColumn("Milk_CanBeFed")), CanShowCanBeFedCheckbox(),
            r => DrawSelfCanBeFedCheck(r)));
        slots.Add((ColumnLabel(MilkColumn("Milk_SealCum")), CanShowSealCheckbox(),
            r => DrawSelfSealCheck(r)));
        slots.Add((ColumnLabel(MilkColumn("Milk_AllowDeflate")), CanShowDeflateCheckbox(),
            r => DrawSelfDeflateCheck(r)));

        int visible = 0;
        for (int i = 0; i < slots.Count; i++)
            if (slots[i].show) visible++;
        if (visible == 0) return y;

        float gap = 4f;
        float cellW = (inRect.width - gap * (visible - 1)) / visible;
        float x = inRect.x;
        Rect row = new(inRect.x, y, inRect.width, SelfBarH);
        for (int i = 0; i < slots.Count; i++)
        {
            if (!slots[i].show) continue;
            Rect cell = new(x, row.y, cellW, row.height);
            slots[i].draw(cell);
            x += cellW + gap;
        }
        return y + SelfBarH + 6f;
    }

    void DrawSelfHandCheck(Rect r, MilkSettings ms)
    {
        bool armBound = RjwBondageHelper.WearingArmbinder(producer);
        bool selfCanAccess = BreastAccess.CanReachBreasts(producer, producer, out _);
        bool locked = armBound || !selfCanAccess;
        bool hand = locked ? false : ms.allowSelfHand;
        Widgets.CheckboxLabeled(r, "MilkCum.RestrictSelfHand".Translate(), ref hand, disabled: locked);
        if (!locked && hand != ms.allowSelfHand) ms.allowSelfHand = hand;
        string tip = "MilkCum.RestrictSelfHandTip".Translate();
        if (armBound) tip += "\n" + "MilkCum.RestrictSelfHandArmbinderTip".Translate();
        else if (!selfCanAccess) tip += "\n" + "MilkCum.RestrictSelfHandLockedTip".Translate();
        TooltipHandler.TipRegion(r, tip);
    }

    void DrawSelfMachineCheck(Rect r, MilkSettings ms)
    {
        bool selfCanAccess = BreastAccess.CanReachBreasts(producer, producer, out _);
        bool locked = !selfCanAccess;
        bool mach = locked ? false : ms.allowSelfMachine;
        Widgets.CheckboxLabeled(r, "MilkCum.RestrictSelfMachine".Translate(), ref mach, disabled: locked);
        if (!locked && mach != ms.allowSelfMachine) ms.allowSelfMachine = mach;
        string tip = "MilkCum.RestrictSelfMachineTip".Translate();
        if (locked) tip += "\n" + "MilkCum.RestrictSelfMachineLockedTip".Translate();
        else if (BreastAccess.WearerHasAccessGate(producer))
            tip += "\n" + "MilkCum.RestrictSelfMachineKeyTip".Translate();
        TooltipHandler.TipRegion(r, tip);
    }

    bool CanShowCanBeFedCheckbox()
    {
        if (producer?.CompMilkCumMilkable()?.MilkSettings == null) return false;
        DevelopmentalStage stage = producer.ageTracker?.CurLifeStage?.developmentalStage
            ?? DevelopmentalStage.Adult;
        if (stage != DevelopmentalStage.Adult) return true;
        if (producer.RaceProps.Humanlike)
            return MilkCumSettings.humanlikeBreastfeed?.AllowBreastfeeding == true;
        if (producer.RaceProps.Animal)
            return MilkCumSettings.animalBreastfeed?.AllowBreastfeeding == true;
        if (producer.RaceProps.IsMechanoid)
            return MilkCumSettings.mechanoidBreastfeed?.AllowBreastfeeding == true;
        return false;
    }

    void DrawSelfCanBeFedCheck(Rect r)
    {
        if (!CanShowCanBeFedCheckbox()) return;
        bool val = producer.AllowToBeFed();
        Widgets.CheckboxLabeled(r, ColumnLabel(MilkColumn("Milk_CanBeFed")), ref val);
        if (val != producer.AllowToBeFed()) producer.SetAllowToBeFed(val);
        TooltipHandler.TipRegion(r, "MilkCum.Milk_CanBeFedTip".Translate());
    }

    bool CanShowSealCheckbox()
    {
        if (producer?.DevelopmentalStage != DevelopmentalStage.Adult) return false;
        var c = producer.TryGetComp<Comp_SealCum>();
        return c != null && c.canSeal();
    }

    void DrawSelfSealCheck(Rect r)
    {
        var seal = producer.TryGetComp<Comp_SealCum>();
        if (seal == null || !seal.canSeal()) return;
        if (RjwBondageHelper.WearingVaginaChastity(producer))
        {
            bool on = true;
            Widgets.CheckboxLabeled(r, ColumnLabel(MilkColumn("Milk_SealCum")), ref on, disabled: true);
            TooltipHandler.TipRegion(r, "MilkCum.Milk_SealCumChastityTip".Translate());
            return;
        }
        bool isSealed = seal.IsSealed();
        Widgets.CheckboxLabeled(r, ColumnLabel(MilkColumn("Milk_SealCum")), ref isSealed);
        if (isSealed != seal.IsSealed()) seal.SetSealed(isSealed);
        TooltipHandler.TipRegion(r, "MilkCum.Milk_SealCumTip".Translate());
    }

    bool CanShowDeflateCheckbox()
    {
        if (producer?.DevelopmentalStage != DevelopmentalStage.Adult) return false;
        var c = producer.TryGetComp<Comp_SealCum>();
        return c != null && c.PlayerControlled && CumflationUtility.CanBeCumflated(producer);
    }

    void DrawSelfDeflateCheck(Rect r)
    {
        var seal = producer.TryGetComp<Comp_SealCum>();
        if (seal == null || !seal.PlayerControlled || !CumflationUtility.CanBeCumflated(producer)) return;
        if (RjwBondageHelper.WearingVaginaChastity(producer))
        {
            bool off = false;
            Widgets.CheckboxLabeled(r, ColumnLabel(MilkColumn("Milk_AllowDeflate")), ref off, disabled: true);
            TooltipHandler.TipRegion(r, "MilkCum.Milk_AllowDeflateChastityTip".Translate());
            return;
        }
        bool val = seal.CanDeflate();
        Widgets.CheckboxLabeled(r, ColumnLabel(MilkColumn("Milk_AllowDeflate")), ref val);
        if (val != seal.CanDeflate()) seal.SetCanDeflate(val);
        TooltipHandler.TipRegion(r, "MilkCum.Milk_AllowDeflateTip".Translate());
    }

    void DrawCheckColumn(Rect box, List<Pawn> list, Pawn p, bool enabled, string tip = null, bool lockOverride = false)
    {
        if (lockOverride)
        {
            // 灰勾仍显示底层白名单状态；悬停拼「无钥匙」+「白名单保留」
            bool on = list != null && list.Contains(p);
            bool display = on;
            Widgets.Checkbox(box.position, ref display, 24f, disabled: true);
            string tipText = tip;
            if (on)
            {
                string keep = "MilkCum.RestrictLockedKeepWhitelistTip".Translate();
                tipText = tipText.NullOrEmpty() ? keep : tipText + "\n" + keep;
            }
            if (!tipText.NullOrEmpty())
                TooltipHandler.TipRegion(box, tipText);
            return;
        }
        if (enabled)
        {
            bool on = list != null && list.Contains(p);
            bool prev = on;
            Widgets.Checkbox(box.position, ref on, 24f, paintable: true);
            if (on != prev)
                SetInList(list, p, on);
            if (!tip.NullOrEmpty())
                TooltipHandler.TipRegion(box, tip);
        }
        else
        {
            bool off = false;
            Widgets.Checkbox(box.position, ref off, 24f, disabled: true);
            if (!tip.NullOrEmpty())
                TooltipHandler.TipRegion(box, tip);
        }
    }

    public override void DoWindowContents(Rect inRect)
    {
        // P3：产主被销毁/消失时关窗，避免后续 LabelShort 等访问崩溃。
        if (comp == null || producer == null || producer.Destroyed)
        {
            Close();
            return;
        }

        // 每帧各算一次部位口径，避免反复 GetBreastPoolEntries / GetGenitalsWithFluids
        if (!PawnColumnWorker_ProducerRestrictions.TryGetProducerFlags(producer, out bool showMilk, out bool hasCum))
            showMilk = hasCum = false;
        ConsumeLabelMode mode = showMilk && hasCum
            ? ConsumeLabelMode.Both
            : hasCum ? ConsumeLabelMode.Cum : ConsumeLabelMode.Milk;

        float y = inRect.y;
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(inRect.x, y, inRect.width, 32f), "MilkCum.ProducerRestrictionsTitle".Translate(producer.LabelShort));
        Text.Font = GameFont.Small;
        y += 34f;

        y = DrawInfoRow(inRect, y);
        Widgets.DrawLineHorizontal(inRect.x, y - 3f, inRect.width);
        y = DrawSelfOpsRow(inRect, y, showMilk);
        Widgets.DrawLineHorizontal(inRect.x, y - 3f, inRect.width);

        GUI.color = Color.gray;
        Rect hintRect = new(inRect.x, y, inRect.width, HintH);
        string hintShort = mode switch
        {
            ConsumeLabelMode.Cum => "MilkCum.RestrictUnifiedHintCumShort".Translate(),
            ConsumeLabelMode.Both => "MilkCum.RestrictUnifiedHintBothShort".Translate(),
            _ => "MilkCum.RestrictUnifiedHintShort".Translate(),
        };
        string hintFull = mode switch
        {
            ConsumeLabelMode.Cum => "MilkCum.RestrictUnifiedHintCum".Translate(),
            ConsumeLabelMode.Both => "MilkCum.RestrictUnifiedHintBoth".Translate(),
            _ => "MilkCum.RestrictUnifiedHint".Translate(),
        };
        if (showMilk)
            hintFull += "\n\n" + "MilkCum.WhoCanSuckleFromMeDefault".Translate();
        hintFull += "\n\n" + mode switch
        {
            ConsumeLabelMode.Cum => "MilkCum.WhoCanUseMyCumProductsDefault".Translate(),
            ConsumeLabelMode.Both => "MilkCum.WhoCanUseMyBothProductsDefault".Translate(),
            _ => "MilkCum.WhoCanUseMyMilkProductsDefault".Translate(),
        };
        Widgets.Label(hintRect, hintShort);
        TooltipHandler.TipRegion(hintRect, hintFull);
        GUI.color = Color.white;
        y += HintH + 4f;

        SyncFilterChipLabels(showMilk);
        float searchW = Mathf.Min(200f, inRect.width * 0.42f);
        Rect searchRect = new(inRect.xMax - searchW, y, searchW, QuickSearchWidget.WidgetHeight);
        float chipW = inRect.width - searchW - 8f;
        float chipH = SettingsUi.ChipsHeight(filterChipLabels, chipW);
        Rect chipRect = new(inRect.x, y, chipW, chipH);
        int prevChip = filterChipIndex;
        SettingsUi.DrawChips(chipRect, filterChipLabels, ref filterChipIndex);
        searchWidget.OnGUI(searchRect);
        if (filterChipIndex != prevChip)
            InvalidateRows();
        y += Mathf.Max(chipH, QuickSearchWidget.WidgetHeight) + 6f;

        int checkCols = showMilk ? 4 : 1;
        float checksW = checkCols * CheckColW;
        float rightFixed = RelColW + checksW;
        // 表头与行统一按扣滚动条槽宽布局，避免标题相对红叉右偏
        float contentW = inRect.width - ScrollGutter;
        Rect head = new(inRect.x, y, contentW, HeaderH);
        float nameW = head.width - rightFixed - IconH - 8f;
        Widgets.Label(new Rect(head.x + IconH + 4f, head.y, nameW, HeaderH), "Name".Translate());
        Rect relHead = new(head.xMax - rightFixed, head.y, RelColW, HeaderH);
        Widgets.Label(relHead, "MilkCum.RestrictColRelation".Translate());
        TooltipHandler.TipRegion(relHead, "MilkCum.RestrictColRelationTip".Translate());
        float cx = head.xMax - checksW;
        Text.Anchor = TextAnchor.MiddleCenter;
        Breastfeed bfHead = PolicyFor(producer, out bool overseerBfHead);
        if (showMilk)
        {
            bool ReachAllows(Pawn p) => BreastAccess.CanReachBreasts(p, producer, out _);
            DrawHeaderCheck(ref cx, head.y,
                "MilkCum.RestrictColSuckle".Translate(), "MilkCum.WhoCanSuckleFromMe".Translate(),
                comp.allowedSucklers,
                p => ReachAllows(p) && (IsSucklerCandidate(p, bfHead, overseerBfHead) || (comp.allowedSucklers?.Contains(p) ?? false)));
            DrawHeaderCheck(ref cx, head.y,
                "MilkCum.RestrictColHand".Translate(), "MilkCum.RestrictColHandTip".Translate(),
                comp.allowedHandMilkers,
                p => ReachAllows(p) && (IsMilkerCandidate(p)
                    || (comp.allowedHandMilkers?.Contains(p) ?? false)
                    || (comp.allowedMachineMilkers?.Contains(p) ?? false)));
            DrawHeaderCheck(ref cx, head.y,
                "MilkCum.RestrictColMachine".Translate(), "MilkCum.RestrictColMachineTip".Translate(),
                comp.allowedMachineMilkers,
                p => ReachAllows(p) && (IsMilkerCandidate(p)
                    || (comp.allowedHandMilkers?.Contains(p) ?? false)
                    || (comp.allowedMachineMilkers?.Contains(p) ?? false)));
        }
        string consumeLabel = mode switch
        {
            ConsumeLabelMode.Cum => "MilkCum.RestrictColConsumeCum".Translate(),
            ConsumeLabelMode.Both => "MilkCum.RestrictColConsumeBoth".Translate(),
            _ => "MilkCum.RestrictColConsume".Translate(),
        };
        string consumeTip = mode switch
        {
            ConsumeLabelMode.Cum => "MilkCum.WhoCanUseMyCumProducts".Translate(),
            ConsumeLabelMode.Both => "MilkCum.WhoCanUseMyBothProducts".Translate(),
            _ => "MilkCum.WhoCanUseMyMilkProducts".Translate(),
        };
        DrawHeaderCheck(ref cx, head.y, consumeLabel, consumeTip,
            comp.allowedConsumers,
            p => IsConsumerCandidate(p) || (comp.allowedConsumers?.Contains(p) ?? false));
        Text.Anchor = TextAnchor.UpperLeft;
        y += HeaderH + 2f;
        Widgets.DrawLineHorizontal(inRect.x, y, contentW);
        y += 4f;

        List<Pawn> rows = GetRowsCached();
        Breastfeed bf = PolicyFor(producer, out bool overseerBf);
        Rect viewOuter = new(inRect.x, y, inRect.width, inRect.yMax - y);
        float viewH = rows.Count * RowH + 8f;
        Rect viewInner = new(0f, 0f, contentW, Mathf.Max(viewH, 1f));
        Widgets.BeginScrollView(viewOuter, ref scrollPos, viewInner);

        float rowY = 0f;
        // OPT-01：视口裁剪——只绘制可见行；跳过已销毁 Pawn（BUG-10/§六 判空）。
        float cullTop = scrollPos.y - RowH;
        float cullBottom = scrollPos.y + viewOuter.height + RowH;
        for (int i = 0; i < rows.Count; i++)
        {
            Pawn p = rows[i];
            if (p == null || p.Destroyed) continue;
            rowY = i * RowH;
            if (rowY + RowH < cullTop || rowY > cullBottom) continue;
            Rect row = new(0f, rowY, viewInner.width, RowH);
            if (rowY % (RowH * 2f) < RowH)
                Widgets.DrawHighlight(row);

            float rowNameW = row.width - rightFixed - IconH - 8f;
            Widgets.ThingIcon(new Rect(row.x, row.y + 1f, IconH, IconH), p);
            Rect nameRect = new(row.x + IconH + 4f, row.y, rowNameW, RowH);
            DrawNameWithRole(nameRect, p);
            string rel = RelationLabel(producer, p);
            Rect relRect = new(row.xMax - rightFixed, row.y, RelColW, RowH);
            bool noRel = producer.GetMostImportantRelation(p) == null;
            GUI.color = noRel ? Color.gray : Color.white;
            Widgets.Label(relRect, rel);
            GUI.color = Color.white;

            float checkX = row.xMax - checksW;
            if (showMilk)
            {
                bool sealPresent = BreastAccess.WearerHasAccessGate(producer);
                bool braLockedRow = BreastAccess.UiLocksOther(producer, p);
                bool hasKey = sealPresent && !braLockedRow;
                string braTip = !sealPresent
                    ? null
                    : braLockedRow
                        ? "MilkCum.RestrictOtherNoKeyTip".Translate()
                        : hasKey
                            ? "MilkCum.RestrictOtherHasKeyTip".Translate()
                            : null;

                bool canSuckle = IsSucklerCandidate(p, bf, overseerBf)
                    || (comp.allowedSucklers?.Contains(p) ?? false);
                DrawCheckColumn(new Rect(checkX + (CheckColW - 24f) / 2f, row.y + 3f, 24f, 24f),
                    comp.allowedSucklers, p, canSuckle, braTip, braLockedRow);
                checkX += CheckColW;

                bool canMilk = IsMilkerCandidate(p)
                    || (comp.allowedHandMilkers?.Contains(p) ?? false)
                    || (comp.allowedMachineMilkers?.Contains(p) ?? false);
                DrawCheckColumn(new Rect(checkX + (CheckColW - 24f) / 2f, row.y + 3f, 24f, 24f),
                    comp.allowedHandMilkers, p, canMilk, braTip, braLockedRow);
                checkX += CheckColW;
                DrawCheckColumn(new Rect(checkX + (CheckColW - 24f) / 2f, row.y + 3f, 24f, 24f),
                    comp.allowedMachineMilkers, p, canMilk, braTip, braLockedRow);
                checkX += CheckColW;
            }

            bool canConsume = IsConsumerCandidate(p)
                || (comp.allowedConsumers?.Contains(p) ?? false);
            DrawCheckColumn(new Rect(checkX + (CheckColW - 24f) / 2f, row.y + 3f, 24f, 24f),
                comp.allowedConsumers, p, canConsume);
        }

        if (rows.Count == 0)
        {
            GUI.color = Color.gray;
            Widgets.Label(new Rect(0f, 4f, viewInner.width, RowH), "MilkCum.RestrictEmpty".Translate());
            GUI.color = Color.white;
        }

        Widgets.EndScrollView();
    }

    static void DrawNameWithRole(Rect nameRect, Pawn p)
    {
        string name = p.LabelCap;
        string role = RoleTag(p);
        Text.Anchor = TextAnchor.MiddleLeft;
        if (role.NullOrEmpty())
        {
            Widgets.Label(nameRect, name);
            Text.Anchor = TextAnchor.UpperLeft;
            return;
        }
        float nameW = Mathf.Min(Text.CalcSize(name).x + 2f, nameRect.width * 0.72f);
        Widgets.Label(new Rect(nameRect.x, nameRect.y, nameW, nameRect.height), name);
        GameFont old = Text.Font;
        Text.Font = GameFont.Tiny;
        GUI.color = new Color(0.62f, 0.62f, 0.62f);
        Widgets.Label(new Rect(nameRect.x + nameW + 4f, nameRect.y, nameRect.width - nameW - 4f, nameRect.height), role);
        GUI.color = Color.white;
        Text.Font = old;
        Text.Anchor = TextAnchor.UpperLeft;
    }

    void DrawHeaderCheck(ref float cx, float y, string label, string tip, List<Pawn> list, Func<Pawn, bool> canToggle)
    {
        Rect c = new(cx, y, CheckColW, HeaderH);
        Widgets.Label(c, label);
        TooltipHandler.TipRegion(c, tip + "\n\n" + "MilkCum.RestrictColBulkTip".Translate());
        if (Widgets.ButtonInvisible(c))
        {
            var opts = new List<FloatMenuOption>
            {
                new("MilkCum.RestrictColSelectAll".Translate(), () => BulkSetColumn(list, true, canToggle)),
                new("MilkCum.RestrictColClearAll".Translate(), () => BulkSetColumn(list, false, canToggle)),
            };
            Find.WindowStack.Add(new FloatMenu(opts));
        }
        cx += CheckColW;
    }
}

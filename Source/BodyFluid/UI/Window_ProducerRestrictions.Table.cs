using System;
using System.Collections.Generic;
using System.Linq;
using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;


namespace BodyFluid.UI;

/// <summary>体液权限窗：他人白名单权限表（不含本人行）与上方自控行。</summary>
public partial class Window_ProducerRestrictions
{
    bool ShowMilkColumns =>
        PawnColumnWorker_ProducerRestrictions.TryGetProducerFlags(producer, out bool showMilk, out _) && showMilk;

    enum ConsumeLabelMode { Milk, Cum, Both }

    static Breastfeed PolicyFor(Pawn producer, out bool overseerBreastfeed)
    {
        overseerBreastfeed = false;
        if (producer?.RaceProps == null) return null;
        if (producer.RaceProps.Humanlike)
        {
            overseerBreastfeed = BodyFluidSettings.humanlikeBreastfeed?.OverseerBreastfeed == true;
            return BodyFluidSettings.humanlikeBreastfeed;
        }
        if (producer.RaceProps.Animal)
            return BodyFluidSettings.animalBreastfeed;
        if (producer.RaceProps.IsMechanoid)
            return BodyFluidSettings.mechanoidBreastfeed;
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
        1 => "BodyFluid.RestrictFilterHumanlike".Translate(),
        2 => "BodyFluid.RestrictFilterAnimal".Translate(),
        3 => "BodyFluid.RestrictFilterMechanoid".Translate(),
        KindCheckedOnly => "BodyFluid.RestrictFilterChecked".Translate(),
        _ => "BodyFluid.RestrictFilterAll".Translate(),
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
        bool eat = (comp.allowedConsumers?.Contains(p) ?? false) || (comp.allowedCumConsumers?.Contains(p) ?? false);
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
        // 本人（产主）走上方自控行，他人白名单表里不重复显示本人
        AddListMembers(set, comp.allowedSucklers);
        AddListMembers(set, comp.allowedHandMilkers);
        AddListMembers(set, comp.allowedMachineMilkers);
        AddListMembers(set, comp.allowedConsumers);
        AddListMembers(set, comp.allowedCumConsumers);
        cachedCandidateSet = set;
        return set;
    }

    List<RowEntry> BuildRows()
    {
        HashSet<Pawn> set = GetCandidateSet();
        int kindFilter = filterChipKinds.Count > 0
            ? filterChipKinds[Mathf.Clamp(filterChipIndex, 0, filterChipKinds.Count - 1)]
            : 0;
        QuickSearchFilter filter = searchWidget.filter;

        var filtered = new List<RowEntry>(set.Count);
        foreach (Pawn p in set)
        {
            if (kindFilter == KindCheckedOnly)
            {
                if (!IsCheckedAny(p)) continue;
            }
            else if (kindFilter != 0 && KindOf(p) != kindFilter)
                continue;

            string rel = RelationLabel(producer, p);
            string role = RoleTag(p, producer);
            if (filter is { Active: true })
            {
                if (!filter.Matches(p.LabelCap) && !filter.Matches(p.LabelShort) && !filter.Matches(rel)
                    && (role.NullOrEmpty() || !filter.Matches(role)))
                    continue;
            }
            string displayName = role.NullOrEmpty() ? p.LabelCap.ToString() : (p.LabelCap + " (" + role + ")");
            filtered.Add(new RowEntry(p, displayName, rel));
        }

        filtered.Sort((a, b) =>
        {
            int c = string.Compare(a.Relation, b.Relation, StringComparison.Ordinal);
            if (c != 0) return c;
            return string.Compare(a.Pawn.LabelShort ?? "", b.Pawn.LabelShort ?? "", StringComparison.Ordinal);
        });
        return filtered;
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

    static string RelationLabel(Pawn producer, Pawn other)
    {
        if (producer?.relations == null || other == null)
            return "BodyFluid.RestrictRelNone".Translate();
        PawnRelationDef def = producer.GetMostImportantRelation(other);
        if (def == null)
            return "BodyFluid.RestrictRelNone".Translate();
        if (ChineseKinshipHelper.ShouldApply
            && ChineseKinshipHelper.TryGetChineseRelationLabel(producer, other, def, out string zh)
            && !string.IsNullOrEmpty(zh))
            return zh;
        return def.GetGenderSpecificLabelCap(other);
    }

    static string RoleTag(Pawn p) => RoleTag(p, null);

    static string RoleTag(Pawn p, Pawn producer)
    {
        if (p == null) return null;
        if (producer != null && p == producer) return "BodyFluid.RestrictRoleProducer".Translate();
        if (producer != null && AccessGate.HasRelevantLock(producer) && AccessGate.IsKeyholderFor(p, producer))
            return "BodyFluid.FluidAccessTagKey".Translate();
        if (p.IsPrisonerOfColony) return "BodyFluid.RestrictRolePrisoner".Translate();
        if (p.IsSlaveOfColony) return "BodyFluid.RestrictRoleSlave".Translate();
        if (p.IsColonist) return "BodyFluid.RestrictRoleColonist".Translate();
        return null;
    }

    static Apparel StandaloneGenitalPump(Pawn producer)
    {
        Apparel pump = Comp_PortableGenitalPumpBase.GetWornGenitalPump(producer);
        if (pump == null || NanoBodysuitUtility.IsNanoSuit(pump)) return null;
        return pump;
    }

    static Apparel StandaloneBreastPump(Pawn producer)
    {
        Apparel pump = Comp_PortableBreastPump.GetWornBreastPump(producer);
        if (pump == null || NanoBodysuitUtility.IsNanoSuit(pump)) return null;
        return pump;
    }

    void DrawCheckColumn(Rect box, List<Pawn> list, Pawn p, bool enabled, string tip = null, bool lockOverride = false, bool forceOn = false, bool forceClosed = false)
    {
        if (lockOverride)
        {
            // 绘制阶段只读显示：绝不在 OnGUI 中静默篡改持久化白名单。
            bool on;
            if (forceClosed)
                on = false;
            else
                on = forceOn || (list != null && list.Contains(p));
            bool display = on;
            Widgets.Checkbox(box.position, ref display, 24f, disabled: true);
            string tipText = tip;
            if (forceClosed)
            {
                string closed = "BodyFluid.RestrictKeyholderClosesOthersTip".Translate();
                tipText = tipText.NullOrEmpty() ? closed : tipText + "\n" + closed;
            }
            else if (on)
            {
                string keep = "BodyFluid.RestrictLockedKeepWhitelistTip".Translate();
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
            TooltipHandler.TipRegion(box, tip.NullOrEmpty() ? "BodyFluid.RestrictDisabledNoAuthTip".Translate() : tip);
        }
    }

    void DrawHeaderCheck(
        ref float cx,
        float y,
        string label,
        string tip,
        List<RowEntry> rows,
        List<Pawn> list,
        bool colLocked,
        Func<Pawn, bool> canToggle)
    {
        Rect colRect = new(cx, y, CheckColW, ColHeadH);
        Text.Font = GameFont.Tiny;
        Text.Anchor = TextAnchor.UpperCenter;
        Widgets.Label(new Rect(cx, y, CheckColW, 16f), label);
        Text.Anchor = TextAnchor.UpperLeft;
        Text.Font = GameFont.Small;

        int eligible = 0;
        int checkedCount = 0;
        if (list != null && rows != null)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                Pawn p = rows[i].Pawn;
                if (p == null || !canToggle(p)) continue;
                eligible++;
                if (list.Contains(p)) checkedCount++;
            }
        }

        bool disabled = colLocked || list == null || eligible == 0;
        bool allOn = !disabled && checkedCount == eligible;
        bool next = allOn;
        const float boxSize = 18f;
        float bx = cx + (CheckColW - boxSize) * 0.5f;
        float by = y + 17f;
        Widgets.Checkbox(new Vector2(bx, by), ref next, boxSize, disabled: disabled);
        if (!disabled && next != allOn)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                Pawn p = rows[i].Pawn;
                if (p == null || !canToggle(p)) continue;
                if (next)
                {
                    if (!list.Contains(p)) list.Add(p);
                }
                else
                {
                    list.Remove(p);
                }
            }
            SoundDefOf.Click.PlayOneShotOnCamera();
            InvalidateRows();
        }

        string fullTip = tip.NullOrEmpty()
            ? "BodyFluid.RestrictHeaderToggleAllTip".Translate().ToString()
            : tip + "\n" + "BodyFluid.RestrictHeaderToggleAllTip".Translate();
        TooltipHandler.TipRegion(colRect, fullTip);
        cx += CheckColW;
    }

    float DrawQuickActionsRow(
        Rect inRect,
        float y,
        FluidAccessSnapshot s,
        bool showMilk,
        bool hasCum,
        bool milkCols,
        bool bothOverview,
        bool milkConsume,
        bool cumConsume,
        ConsumeLabelMode mode,
        Breastfeed bfHead,
        bool overseerBfHead,
        bool breastLock,
        bool genitalLock)
    {
        float gap = 5f;
        float btnW = (inRect.width - gap * 2f) / 3f;
        Rect r1 = new(inRect.x, y, btnW, QuickBarH);
        Rect r2 = new(r1.xMax + gap, y, btnW, QuickBarH);
        Rect r3 = new(r2.xMax + gap, y, btnW, QuickBarH);

        if (UiFlowLayout.DrawButton(r1, "BodyFluid.RestrictQuickFamilyPartners".Translate(), UiBtnTone.Base,
                tooltip: "BodyFluid.RestrictQuickFamilyPartnersTip".Translate()))
        {
            ApplyWhitelistPreset(p => IsFamilyOrPartner(producer, p),
                s, showMilk, hasCum, milkCols, bothOverview, milkConsume, cumConsume, mode, bfHead, overseerBfHead, breastLock, genitalLock);
        }

        if (UiFlowLayout.DrawButton(r2, "BodyFluid.RestrictQuickAllColonists".Translate(), UiBtnTone.Base,
                tooltip: "BodyFluid.RestrictQuickAllColonistsTip".Translate()))
        {
            ApplyWhitelistPreset(p => p.IsColonist && !p.IsSlaveOfColony && !p.IsPrisonerOfColony,
                s, showMilk, hasCum, milkCols, bothOverview, milkConsume, cumConsume, mode, bfHead, overseerBfHead, breastLock, genitalLock);
        }

        if (UiFlowLayout.DrawButton(r3, "BodyFluid.RestrictQuickCopyFrom".Translate(), UiBtnTone.Base,
                tooltip: "BodyFluid.RestrictQuickCopyFromTip".Translate()))
        {
            OpenCopyWhitelistMenu(breastLock, genitalLock);
        }

        return y + QuickBarH + 5f;
    }

    static bool IsFamilyOrPartner(Pawn producer, Pawn other)
    {
        if (producer == null || other == null || producer == other) return false;
        if (LovePartnerRelationUtility.LovePartnerRelationExists(producer, other)) return true;
        if (producer.relations != null)
        {
            foreach (PawnRelationDef rel in producer.GetRelations(other))
            {
                if (rel.familyByBloodRelation
                    || rel == PawnRelationDefOf.Spouse
                    || rel == PawnRelationDefOf.Fiance
                    || rel == PawnRelationDefOf.Lover)
                    return true;
            }
        }
        return false;
    }

    void ApplyWhitelistPreset(
        Func<Pawn, bool> predicate,
        FluidAccessSnapshot s,
        bool showMilk,
        bool hasCum,
        bool milkCols,
        bool bothOverview,
        bool milkConsume,
        bool cumConsume,
        ConsumeLabelMode mode,
        Breastfeed bfHead,
        bool overseerBfHead,
        bool breastLock,
        bool genitalLock)
    {
        if (comp == null) return;
        comp.EnsureAllowedLists();
        HashSet<Pawn> candidates = GetCandidateSet();

        void Fill(List<Pawn> list, Func<Pawn, bool> eligible)
        {
            if (list == null) return;
            list.Clear();
            foreach (Pawn p in candidates)
            {
                if (p == null || p == producer || p.Destroyed) continue;
                if (predicate(p) && eligible(p))
                    list.Add(p);
            }
        }

        if ((milkCols || bothOverview) && !breastLock)
        {
            Fill(comp.allowedSucklers, p => AccessGate.CanReachBreasts(p, producer, out _) && IsSucklerCandidate(p, bfHead, overseerBfHead));
            Fill(comp.allowedHandMilkers, p => AccessGate.CanReachBreasts(p, producer, out _) && IsMilkerCandidate(p));
            Fill(comp.allowedMachineMilkers, p => AccessGate.CanReachBreasts(p, producer, out _) && IsMilkerCandidate(p));
        }
        if ((focus == FluidAccessPartFocus.GenitalsSemen || focus == FluidAccessPartFocus.Genitals) && s.HasCumProducer)
        {
            if (!genitalLock)
                Fill(comp.allowedCumConsumers, IsConsumerCandidate);
        }
        else if (milkConsume || bothOverview || (focus == FluidAccessPartFocus.All && !showMilk && hasCum))
        {
            if (mode == ConsumeLabelMode.Cum)
            {
                if (!genitalLock) Fill(comp.allowedCumConsumers, IsConsumerCandidate);
            }
            else if (mode == ConsumeLabelMode.Both)
            {
                if (!breastLock) Fill(comp.allowedConsumers, IsConsumerCandidate);
                if (!genitalLock) Fill(comp.allowedCumConsumers, IsConsumerCandidate);
            }
            else
            {
                if (!breastLock) Fill(comp.allowedConsumers, IsConsumerCandidate);
            }
        }

        SoundDefOf.Click.PlayOneShotOnCamera();
        InvalidateRows();
        PawnColumnWorker_ProducerRestrictions.InvalidateCellCache(producer);
    }

    void OpenCopyWhitelistMenu(bool breastLock, bool genitalLock)
    {
        var opts = new List<FloatMenuOption>();
        var others = new List<Pawn>();
        foreach (Pawn p in EnumerateColonyPawns())
        {
            if (p == null || p == producer || p.Dead || p.Destroyed) continue;
            if (p.Comp_BodyFluidMilkable() == null) continue;
            if (!PawnColumnWorker_ProducerRestrictions.ShouldShowFor(p)) continue;
            if (!others.Contains(p)) others.Add(p);
        }
        others.Sort((a, b) => string.Compare(a.LabelShort ?? "", b.LabelShort ?? "", StringComparison.Ordinal));
        for (int i = 0; i < others.Count; i++)
        {
            Pawn src = others[i];
            opts.Add(new FloatMenuOption(src.LabelCap, () => CopyWhitelistFrom(src, breastLock, genitalLock)));
        }
        if (opts.Count == 0)
            opts.Add(new FloatMenuOption("BodyFluid.RestrictQuickCopyEmpty".Translate(), null));
        Find.WindowStack?.Add(new FloatMenu(opts));
    }

    void CopyWhitelistFrom(Pawn src, bool breastLock, bool genitalLock)
    {
        Comp_BodyFluidMilkable srcComp = src?.Comp_BodyFluidMilkable();
        if (srcComp == null || comp == null) return;
        comp.EnsureAllowedLists();
        srcComp.EnsureAllowedLists();

        void CopyList(List<Pawn> dst, List<Pawn> from)
        {
            if (dst == null) return;
            dst.Clear();
            if (from == null) return;
            for (int i = 0; i < from.Count; i++)
            {
                Pawn p = from[i];
                if (p != null && !p.Destroyed && p != producer && !dst.Contains(p))
                    dst.Add(p);
            }
        }

        if (!breastLock)
        {
            CopyList(comp.allowedSucklers, srcComp.allowedSucklers);
            CopyList(comp.allowedHandMilkers, srcComp.allowedHandMilkers);
            CopyList(comp.allowedMachineMilkers, srcComp.allowedMachineMilkers);
            CopyList(comp.allowedConsumers, srcComp.allowedConsumers);
        }
        if (!genitalLock)
        {
            CopyList(comp.allowedCumConsumers, srcComp.allowedCumConsumers);
        }

        SoundDefOf.Click.PlayOneShotOnCamera();
        InvalidateRows();
        PawnColumnWorker_ProducerRestrictions.InvalidateCellCache(producer);
        Messages.Message("BodyFluid.RestrictQuickCopiedMsg".Translate(src.LabelShort, producer.LabelShort),
            producer, MessageTypeDefOf.TaskCompletion, false);
    }


    float DrawSelfOpsRow(Rect inRect, float y, bool showMilk)
    {
        // 穿戴焦点不显示乳房自控
        if (focus == FluidAccessPartFocus.Wear)
            return y;
        // 膀胱 / 后庭无自控行
        if (focus is FluidAccessPartFocus.Bladder or FluidAccessPartFocus.Anus)
            return y;
        // 私处焦点：无奶自控（吃精在表里）
        bool milkSelf = showMilk && (focus == FluidAccessPartFocus.All || focus == FluidAccessPartFocus.Breasts);
        if (!milkSelf && IsGenitalsFocus(focus))
            return y;

        if (comp == null) return y;
        comp.EnsureMilkSettings();
        MilkSettings ms = comp.MilkSettings;
        bool showFed = milkSelf && CanShowCanBeFedCheckbox();
        int visible = (milkSelf ? 2 : 0) + (showFed ? 1 : 0);
        if (visible == 0) return y;

        float gap = 4f;
        float cellW = (inRect.width - gap * (visible - 1)) / visible;
        float x = inRect.x;
        Rect row = new(inRect.x, y, inRect.width, SelfBarH);
        if (milkSelf)
        {
            DrawSelfHandCheck(new Rect(x, row.y, cellW, row.height), ms);
            x += cellW + gap;
            DrawSelfMachineCheck(new Rect(x, row.y, cellW, row.height), ms);
            x += cellW + gap;
        }
        if (showFed)
            DrawSelfCanBeFedCheck(new Rect(x, row.y, cellW, row.height));
        return y + SelfBarH + 6f;
    }

    void DrawSelfHandCheck(Rect r, MilkSettings ms)
    {
        bool armBound = RjwBondageHelper.WearingArmbinder(producer);
        bool partLocked = BodyFluid.Lactation.BodyPortResolver.IsPortLocked(producer, BodyFluid.Data.UnifiedBodyPort.Breasts);
        bool selfHasPhysKey = BodyFluid.Lactation.BodyPortResolver.HoldsAllRequiredKeys(producer, producer, BodyFluid.Data.UnifiedBodyPort.Breasts, physicalOnly: true);
        // 可选性跟胸部位锁或独立上锁乳泵（+缚手）；本人持实体钥可自挤。写入仍是 allowSelfHand。
        bool locked = armBound || (partLocked && !selfHasPhysKey);
        bool hand = locked ? false : ms.allowSelfHand;
        string handLab = "BodyFluid.RestrictSelfHand".Translate();
        if (locked && partLocked)
            handLab = "🔒 " + handLab + "BodyFluid.RestrictSelfNoKeySuffix".Translate();
        else if (locked)
            handLab = "🔒 " + handLab;
        Widgets.CheckboxLabeled(r, handLab, ref hand, disabled: locked);
        if (!locked && hand != ms.allowSelfHand) ms.allowSelfHand = hand;
        string tip = "BodyFluid.RestrictSelfHandTip".Translate();
        if (armBound) tip += "\n" + "BodyFluid.RestrictSelfHandArmbinderTip".Translate();
        else if (partLocked) tip += "\n" + "BodyFluid.RestrictSelfHandLockedTip".Translate();
        TooltipHandler.TipRegion(r, tip);
    }

    void DrawSelfMachineCheck(Rect r, MilkSettings ms)
    {
        bool armBound = RjwBondageHelper.WearingArmbinder(producer);
        bool partLocked = BodyFluid.Lactation.BodyPortResolver.IsPortLocked(producer, BodyFluid.Data.UnifiedBodyPort.Breasts);
        bool selfHasPhysKey = BodyFluid.Lactation.BodyPortResolver.HoldsAllRequiredKeys(producer, producer, BodyFluid.Data.UnifiedBodyPort.Breasts, physicalOnly: true);
        bool locked = armBound || (partLocked && !selfHasPhysKey);
        bool mach = locked ? false : ms.allowSelfMachine;
        string machLab = "BodyFluid.RestrictSelfMachine".Translate();
        if (locked)
            machLab = "🔒 " + machLab + "BodyFluid.RestrictSelfNoKeySuffix".Translate();
        Widgets.CheckboxLabeled(r, machLab, ref mach, disabled: locked);
        if (!locked && mach != ms.allowSelfMachine) ms.allowSelfMachine = mach;
        string tip = "BodyFluid.RestrictSelfMachineTip".Translate();
        if (locked) tip += "\n" + "BodyFluid.RestrictSelfMachineLockedTip".Translate();
        else if (BodyFluid.Lactation.BodyPortResolver.HasBreastAccessGate(producer))
            tip += "\n" + "BodyFluid.RestrictSelfMachineKeyTip".Translate();
        TooltipHandler.TipRegion(r, tip);
    }


    bool CanShowCanBeFedCheckbox()
    {
        if (producer?.Comp_BodyFluidMilkable()?.MilkSettings == null) return false;
        if (producer.IsBabyForNursing()) return true;
        if (producer.RaceProps.Humanlike)
            return producer.IsAdult() && BodyFluidSettings.humanlikeBreastfeed?.AllowBreastfeeding == true;
        if (producer.RaceProps.Animal)
            return BodyFluidSettings.animalBreastfeed?.AllowBreastfeeding == true;
        if (producer.RaceProps.IsMechanoid)
            return BodyFluidSettings.mechanoidBreastfeed?.AllowBreastfeeding == true;
        return false;
    }

    void DrawSelfCanBeFedCheck(Rect r)
    {
        if (!CanShowCanBeFedCheckbox()) return;
        bool val = producer.AllowToBeFed();
        bool mouthSealed = BodyFluid.Fluids.Building_FluidFeedMachine.IsMouthBlockedByApparel(producer);
        Widgets.CheckboxLabeled(r, "BodyFluid.FluidAccessSelfCanBeFed".Translate(), ref val, disabled: mouthSealed);
        if (!mouthSealed && val != producer.AllowToBeFed()) producer.SetAllowToBeFed(val);
        // 嘴封轻灰小注
        TooltipHandler.TipRegion(r, "BodyFluid.Milk_CanBeFedTip".Translate());
    }
}

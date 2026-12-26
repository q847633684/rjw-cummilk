using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Fluids;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Permissions;
using MilkCum.RJW;
using RimWorld;
using rjwex;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>「总览与穿戴」工作区：多件活性衣焦点、形态与外观、总锁与同化进度、无菌袋唯一高低挂管理。</summary>
public partial class Window_ProducerRestrictions
{
    void DrawWearWorkspace(Rect r, FluidAccessSnapshot s)
    {
        UiFlowLayout.DrawBox(r, UiFlowLayout.ColPanelBg, UiFlowLayout.ColCardBorder);
        Rect inner = r.ContractedBy(10f);
        Rect viewRect = new(0f, 0f, inner.width - 16f, Mathf.Max(inner.height, wearContentHeight));
        Widgets.BeginScrollView(inner, ref wearScroll, viewRect);
        float w = viewRect.width;
        float y = 0f;

        // 1. 穿戴衣物焦点胶囊条（多件活性衣可点选 + 只读外设徽章，自动换行永不截断）
        wearNanoScratch.Clear();
        NanoBodysuitUtility.CollectWornNanoApparels(producer, wearNanoScratch);
        var pFlow = UiFlowLayout.FlowCursor.Init(new Rect(0f, y, w, 60f), itemH: 22f, gapX: 6f, gapY: 4f);
        Comp_NanoBodysuit focusNano = WearFocusNano(s) ?? s.Nano;
        for (int i = 0; i < wearNanoScratch.Count; i++)
        {
            Apparel a = wearNanoScratch[i];
            bool selected = focusNano?.Suit == a;
            if (pFlow.Pill((selected ? "▸ " : "") + a.LabelCap,
                    selected ? UiFlowLayout.ColActiveBorder : UiFlowLayout.DetailPurple,
                    clickable: true))
            {
                wearFocusThingId = a.thingIDNumber;
            }
        }
        if (Comp_PortableBreastPump.GetWornBreastPump(producer) != null)
            pFlow.Pill("MilkCum.FluidAccessWearBadgeBreastPump".Translate(), UiFlowLayout.DetailKey);
        if (Comp_PortableGenitalPumpBase.GetWornGenitalPump(producer, lockedOnly: false) != null)
            pFlow.Pill("MilkCum.FluidAccessWearBadgeGenitalPump".Translate(), UiFlowLayout.DetailKey);
        if (CatheterUtility.GetWornCatheterComp(producer) != null)
            pFlow.Pill("MilkCum.FluidAccessWearBadgeCatheter".Translate(), UiFlowLayout.DetailKey);
        Apparel belt = FindWornChastityBelt();
        if (belt != null)
            pFlow.Pill((Comp_LockableApparel.IsLockedApparel(belt) ? "🔒 " : "") + "MilkCum.FluidAccessWearBadgeChastity".Translate(), UiFlowLayout.DetailKey);
        Apparel cage = FindWornCage();
        if (cage != null && belt == null)
            pFlow.Pill((Comp_LockableApparel.IsLockedApparel(cage) ? "🔒 " : "") + "MilkCum.FluidAccessWearBadgeCage".Translate(), UiFlowLayout.DetailKey);
        if (FindWornExternalAnalPlug() != null)
            pFlow.Pill("MilkCum.FluidAccessWearBadgeAnalPlug".Translate(), UiFlowLayout.DetailKey);
        y = pFlow.FinalY + 8f;

        // 2. 身体/头套形态与外观控制卡
        if (focusNano != null)
        {
            float formCardH = 172f;
            Rect fc = new(0f, y, w, formCardH);
            UiFlowLayout.DrawBox(fc, UiFlowLayout.ColCardBg, UiFlowLayout.ColCardBorder);
            float fy = fc.y + 8f;
            float fw = fc.width - 16f;
            float fx = fc.x + 8f;
            bool bodyLocked = focusNano.IsHololocked;
            bool hoodLocked = focusNano.HoodLocked;

            var bf = UiFlowLayout.FlowCursor.Init(new Rect(fx, fy, fw, 24f), itemH: 22f, gapX: 5f, gapY: 4f);
            bf.Label("MilkCum.FluidAccessBodyForm".Translate() + ":", UiFlowLayout.DetailBlue);
            foreach (var form in new[] { NanoBodyForm.Suit, NanoBodyForm.Robe, NanoBodyForm.Harness, NanoBodyForm.None })
            {
                if (bf.Button(Comp_NanoBodysuit.BodyLabel(form), focusNano.BodyForm == form ? UiBtnTone.Active : UiBtnTone.Base))
                    ApplyWearAction(bodyLocked, () => focusNano.SetBodyForm(form, false, true), UnifiedBodyPort.All);
            }
            fy = bf.FinalY + 5f;

            if (focusNano.BodyForm != NanoBodyForm.None)
            {
                var bs = UiFlowLayout.FlowCursor.Init(new Rect(fx, fy, fw, 24f), itemH: 22f, gapX: 5f, gapY: 4f);
                bs.Label("MilkCum.FluidAccessBodyStyle".Translate() + ":", UiFlowLayout.DetailBlue);
                foreach (var st in new[] { NanoVisualStyle.Obsidian, NanoVisualStyle.Transparent, NanoVisualStyle.Invisible, NanoVisualStyle.Base })
                {
                    if (bs.Button(Comp_NanoBodysuit.StyleLabel(st), focusNano.BodyStyle == st ? UiBtnTone.Active : UiBtnTone.Base))
                        ApplyWearAction(bodyLocked, () => focusNano.SetBodyStyle(st, true), UnifiedBodyPort.All);
                }
                fy = bs.FinalY + 5f;
            }

            var hf = UiFlowLayout.FlowCursor.Init(new Rect(fx, fy, fw, 24f), itemH: 22f, gapX: 5f, gapY: 4f);
            hf.Label("MilkCum.FluidAccessHoodForm".Translate() + ":", UiFlowLayout.DetailBlue);
            foreach (var hform in new[] { NanoHoodForm.Hood, NanoHoodForm.Cat, NanoHoodForm.Glory, NanoHoodForm.None })
            {
                if (hf.Button(Comp_NanoBodysuit.HoodLabel(hform), focusNano.HoodForm == hform ? UiBtnTone.Purple : UiBtnTone.Base))
                    ApplyWearAction(hoodLocked, () => focusNano.SetHoodForm(hform, false, true), UnifiedBodyPort.Head);
            }
            fy = hf.FinalY + 5f;

            if (focusNano.HoodForm != NanoHoodForm.None)
            {
                var hs = UiFlowLayout.FlowCursor.Init(new Rect(fx, fy, fw, 24f), itemH: 22f, gapX: 5f, gapY: 4f);
                hs.Label("MilkCum.FluidAccessHoodStyle".Translate() + ":", UiFlowLayout.DetailBlue);
                foreach (var st in new[] { NanoVisualStyle.Obsidian, NanoVisualStyle.Transparent, NanoVisualStyle.Invisible, NanoVisualStyle.Base })
                {
                    if (hs.Button(Comp_NanoBodysuit.StyleLabel(st), focusNano.HoodStyle == st ? UiBtnTone.Purple : UiBtnTone.Base))
                        ApplyWearAction(hoodLocked, () => focusNano.SetHoodStyle(st, true), UnifiedBodyPort.Head);
                }
                fy = hs.FinalY + 5f;
            }

            // 总锁按钮
            if (bodyLocked && focusNano.Suit != null)
            {
                bool hasPhysKey = actor != null && RjwBondageHelper.HasMatchingPhysicalHolokey(actor, focusNano.Suit);
                bool hasNeural = actor != null && AccessGate.HoldsLockedGearKey(actor, focusNano.Suit) && !hasPhysKey;
                string mLab = hasPhysKey ? "MilkCum.FluidAccessMasterUnlock".Translate()
                    : (hasNeural ? "MilkCum.FluidAccessMasterNeural".Translate() : "MilkCum.FluidAccessMasterLocked".Translate());
                if (UiFlowLayout.DrawButton(new Rect(fx, fy, 180f, 22f), mLab, hasPhysKey ? UiBtnTone.LockOn : UiBtnTone.Base, hasPhysKey))
                {
                    if (focusNano.Suit.TryGetComp<Comp_LockableApparel>()?.UnlockAndReturnLock(actor, usedPhysicalKey: null, dropApparel: false, allowNeuralKey: false) == true)
                    {
                        InvalidateSnapshot();
                        NotifyStateChanged(producer);
                    }
                }
            }
            y = fc.yMax + 8f;
        }

        // 3. 同化进度总卡（含两档互绑状态与升级提示）
        bool hasTierBadge = s.MutualTier != LatexMutualTier.None;
        bool hasNextHint = !s.MutualNextStepHint.NullOrEmpty();
        float acH = 68f + (hasTierBadge ? 22f : 0f) + (hasNextHint ? 18f : 0f);
        Rect ac = new(0f, y, w, acH);
        UiFlowLayout.DrawBox(ac, UiFlowLayout.ColCardBg, UiFlowLayout.ColCardBorder);
        UiFlowLayout.DrawMiniBar(new Rect(ac.x + 8f, ac.y + 8f, ac.width - 16f, 20f),
            s.AssimProgress, UiFlowLayout.DetailPurple,
            "MilkCum.FluidAccessWearColAssim".Translate(),
            s.FullyAssimilated ? "MilkCum.FluidAccessFullyLatexBadge".Translate() : s.AssimProgress.ToStringPercent());
        Text.Font = GameFont.Tiny;
        GUI.color = UiFlowLayout.DetailKey;
        string assimNote = s.WearAssimDetail.NullOrEmpty() ? (s.WearLeft ?? "-") : s.WearAssimDetail.Split('\n')[0];
        Widgets.Label(new Rect(ac.x + 8f, ac.y + 34f, ac.width - 16f, 28f), assimNote);
        GUI.color = Color.white;
        float ay = ac.y + 64f;
        if (hasTierBadge)
        {
            string tierLab = s.MutualTier == LatexMutualTier.NeuralResonance
                ? "MilkCum.MutualTierNeural".Translate()
                : "MilkCum.MutualTierPhysical".Translate();
            Color tierCol = s.MutualTier == LatexMutualTier.NeuralResonance ? UiFlowLayout.DetailPurple : UiFlowLayout.DetailGold;
            string pillText = tierLab + (s.MutualPartnerLabel.NullOrEmpty() ? "" : " · " + s.MutualPartnerLabel);
            float pw = Mathf.Max(110f, Text.CalcSize(pillText).x + 16f);
            UiFlowLayout.DrawPill(new Rect(ac.x + 8f, ay, pw, 18f), pillText, tierCol);
            ay += 22f;
        }
        if (hasNextHint)
        {
            GUI.color = UiFlowLayout.DetailKey;
            Widgets.Label(new Rect(ac.x + 8f, ay, ac.width - 16f, 18f), s.MutualNextStepHint);
            GUI.color = Color.white;
        }
        y = ac.yMax + 8f;

        // 4. 无菌袋管理卡（全弹窗唯一高低挂切换，流式布局防重叠）
        Rect bc = new(0f, y, w, 92f);
        UiFlowLayout.DrawBox(bc, UiFlowLayout.ColCardBg, UiFlowLayout.ColCardBorder);
        DrawSterileBagCard(bc, s);
        y = bc.yMax + 8f;

        // 5. 生物太极 · 活体谐振卡（路线 A）
        if (MilkCum.Milk.Cultivation.BioTaijiResonanceSystem.IsEnabled && s.BioContract != DualContractKind.None)
            y = DrawBioTaijiCard(w, y, s) + 8f;

        // 6. 兄妹合流 #2：同源双生羁绊与档案馆卡片
        if (s.SiblingPartner != null)
            y = DrawSiblingBondCard(w, y, s) + 8f;

        wearContentHeight = Mathf.Max(inner.height, y + 6f);
        Widgets.EndScrollView();
        Text.Font = GameFont.Small;
    }

    float DrawBioTaijiCard(float w, float y, FluidAccessSnapshot s)
    {
        float h = 118f;
        Rect card = new(0f, y, w, h);
        UiFlowLayout.DrawBox(card, UiFlowLayout.ColCardBg, UiFlowLayout.ColCardBorder);
        float x = card.x + 8f;
        float iw = card.width - 16f;
        float cy = card.y + 6f;

        bool isTwin = s.BioContract == DualContractKind.TwinOrigin;
        var hdrFlow = UiFlowLayout.FlowCursor.Init(new Rect(x, cy, iw, 20f), itemH: 18f, gapX: 6f, gapY: 2f);
        hdrFlow.Label("MilkCum.BioTaiji.CardTitle".Translate(), UiFlowLayout.DetailPurple);
        hdrFlow.Pill(MilkCum.Milk.Cultivation.BioTaijiResonanceSystem.ContractLabel(s.BioContract),
            isTwin ? UiFlowLayout.DetailGold : UiFlowLayout.DetailPurple);
        hdrFlow.Pill(MilkCum.Milk.Cultivation.BioTaijiResonanceSystem.TierLabel(s.BioTier, isTwin), UiFlowLayout.DetailBlue);
        if (s.BioTransitionReady)
            hdrFlow.Pill("MilkCum.BioTaiji.TransitionReady".Translate(), UiFlowLayout.DetailGold);
        cy += 24f;

        // 左侧程序化旋转阴阳太极徽章
        Color markerCol = s.BioZone switch
        {
            YinYangZone.Equilibrium => UiFlowLayout.DetailGold,
            YinYangZone.YangOverload => UiFlowLayout.DetailOrange,
            YinYangZone.YinStasis => UiFlowLayout.DetailBlue,
            _ => UiFlowLayout.DetailPurple,
        };
        Rect medRect = new(x + 2f, cy + 8f, 54f, 54f);
        AnatomyXRayTextures.EnsureInitialized();
        var prevColor = GUI.color;
        var prevMatrix = GUI.matrix;
        try
        {
            if (AnatomyXRayTextures.SoftGlow != null)
            {
                float glowA = s.BioZone == YinYangZone.Equilibrium ? 0.42f : 0.24f;
                GUI.color = new Color(markerCol.r, markerCol.g, markerCol.b, glowA);
                GUI.DrawTexture(medRect.ExpandedBy(8f), AnatomyXRayTextures.SoftGlow);
            }
            if (AnatomyXRayTextures.TaijiMedallion != null)
            {
                float speedDeg = s.BioZone == YinYangZone.Equilibrium ? 28f : 12f;
                float angle = Mathf.Repeat(Time.realtimeSinceStartup * speedDeg, 360f);
                GUIUtility.RotateAroundPivot(angle, medRect.center);
                GUI.color = Color.white;
                GUI.DrawTexture(medRect, AnatomyXRayTextures.TaijiMedallion);
            }
        }
        finally
        {
            GUI.matrix = prevMatrix;
            GUI.color = prevColor;
        }
        int masteredCount = 0;
        if ((s.BioOrifices & OrificeMasteryFlags.Breasts) != 0) masteredCount++;
        if ((s.BioOrifices & OrificeMasteryFlags.Genitals) != 0) masteredCount++;
        if ((s.BioOrifices & OrificeMasteryFlags.Urethra) != 0) masteredCount++;
        if ((s.BioOrifices & OrificeMasteryFlags.Mouth) != 0) masteredCount++;
        if ((s.BioOrifices & OrificeMasteryFlags.Anus) != 0) masteredCount++;
        TooltipHandler.TipRegion(medRect, "MilkCum.BioTaiji.MedallionTip".Translate(
            MilkCum.Milk.Cultivation.BioTaijiResonanceSystem.ZoneLabel(s.BioZone),
            (s.BioYinYang >= 0f ? "+" : "") + Mathf.RoundToInt(s.BioYinYang),
            masteredCount));

        // 右侧数据区
        float rx = x + 64f;
        float rw = Mathf.Max(120f, iw - 64f);

        // 阶位经验条
        UiFlowLayout.DrawMiniBar(new Rect(rx, cy, rw, 18f), s.BioTierXp01, UiFlowLayout.DetailPurple,
            "MilkCum.BioTaiji.XpLabel".Translate(), s.BioTier >= ResonanceTier.FullUnion ? "MAX" : s.BioTierXp01.ToStringPercent());
        cy += 22f;

        // 阴阳平衡条（-100 .. 0 .. +100）
        Rect bar = new(rx, cy, rw, 18f);
        UiFlowLayout.DrawBox(bar, new Color(0.11f, 0.12f, 0.15f), UiFlowLayout.ColCardBorder);
        // 黄金谐振区 [-25, +25]
        Rect eqZone = new(bar.x + bar.width * 0.375f, bar.y + 1f, bar.width * 0.25f, bar.height - 2f);
        Widgets.DrawBoxSolid(eqZone, new Color(0.96f, 0.86f, 0.45f, 0.22f));
        float norm01 = Mathf.Clamp01((s.BioYinYang + 100f) / 200f);
        float mx = bar.x + bar.width * norm01;
        Widgets.DrawBoxSolid(new Rect(mx - 2f, bar.y, 4f, bar.height), markerCol);
        Text.Font = GameFont.Tiny;
        Text.Anchor = TextAnchor.MiddleCenter;
        string yySign = s.BioYinYang >= 0f ? "+" : "";
        Widgets.Label(bar, "MilkCum.BioTaiji.BalanceLabel".Translate(
            MilkCum.Milk.Cultivation.BioTaijiResonanceSystem.ZoneLabel(s.BioZone),
            yySign + Mathf.RoundToInt(s.BioYinYang)));
        Text.Anchor = TextAnchor.UpperLeft;
        cy += 22f;

        // 五区完全同化 & 环境/穿孔徽章
        var f = UiFlowLayout.FlowCursor.Init(new Rect(rx, cy, rw, 22f), itemH: 18f, gapX: 5f, gapY: 2f);
        DrawOrificePill(ref f, "MilkCum.BioTaiji.OrificeBreasts".Translate(), (s.BioOrifices & OrificeMasteryFlags.Breasts) != 0);
        DrawOrificePill(ref f, "MilkCum.BioTaiji.OrificeGenitals".Translate(), (s.BioOrifices & OrificeMasteryFlags.Genitals) != 0);
        DrawOrificePill(ref f, "MilkCum.BioTaiji.OrificeUrethra".Translate(), (s.BioOrifices & OrificeMasteryFlags.Urethra) != 0);
        DrawOrificePill(ref f, "MilkCum.BioTaiji.OrificeMouth".Translate(), (s.BioOrifices & OrificeMasteryFlags.Mouth) != 0);
        DrawOrificePill(ref f, "MilkCum.BioTaiji.OrificeAnus".Translate(), (s.BioOrifices & OrificeMasteryFlags.Anus) != 0);
        if (s.BioInSuite)
            f.Pill("MilkCum.BioTaiji.SuiteBonus".Translate(), UiFlowLayout.DetailGold);
        if (s.BioHealedPiercings > 0)
            f.Pill("MilkCum.BioTaiji.PiercingBonus".Translate(s.BioHealedPiercings), UiFlowLayout.DetailGreen);
        return card.yMax;
    }

    static void DrawOrificePill(ref UiFlowLayout.FlowCursor flow, string label, bool mastered)
    {
        flow.Pill((mastered ? "✓ " : "") + label, mastered ? UiFlowLayout.DetailGreen : UiFlowLayout.DetailKey);
    }

    float DrawSiblingBondCard(float w, float y, FluidAccessSnapshot s)
    {
        int archLines = s.SiblingArchiveLines.Count;
        float h = 58f + (archLines * 17f);
        Rect card = new(0f, y, w, h);
        UiFlowLayout.DrawBox(card, UiFlowLayout.ColCardBg, UiFlowLayout.ColCardBorder);
        float x = card.x + 8f;
        float iw = card.width - 16f;
        float cy = card.y + 6f;

        var flow = UiFlowLayout.FlowCursor.Init(new Rect(x, cy, iw, 22f), itemH: 20f, gapX: 6f, gapY: 2f);
        flow.Label("MilkCum.SiblingBond.CardTitle".Translate(s.SiblingPartner.LabelShort), UiFlowLayout.DetailGold);
        flow.Pill(s.SiblingStage.ToString(), UiFlowLayout.DetailPurple);
        if (!s.SiblingTwinContract && MilkCum.Milk.SiblingBond.SiblingBondRitualUtility.CanPerformTwinContract(producer, out string failKey))
        {
            if (flow.Button("MilkCum.SiblingBond.FormContractBtn".Translate(), UiBtnTone.Active))
            {
                MilkCum.Milk.SiblingBond.SiblingBondRitualUtility.TryPerformTwinContract(producer);
                InvalidateSnapshot();
                NotifyStateChanged(producer);
            }
        }
        else if (s.SiblingTwinContract)
        {
            flow.Pill("MilkCum.SiblingBond.ContractSigned".Translate(), UiFlowLayout.DetailGreen);
        }
        string empLab = (s.SiblingDeepEmpathy ? "MilkCum.SiblingBond.EmpathyOn" : "MilkCum.SiblingBond.EmpathyOff").Translate();
        if (flow.Button(empLab, s.SiblingDeepEmpathy ? UiBtnTone.Purple : UiBtnTone.Base))
        {
            MilkCum.Milk.SiblingBond.SiblingBondRitualUtility.TrySetDeepEmpathy(producer, !s.SiblingDeepEmpathy);
            InvalidateSnapshot();
            NotifyStateChanged(producer);
        }
        cy += 28f;

        Text.Font = GameFont.Tiny;
        GUI.color = UiFlowLayout.DetailKey;
        if (archLines == 0)
        {
            Widgets.Label(new Rect(x, cy, iw, 18f), "MilkCum.SiblingBond.ArchiveEmpty".Translate());
        }
        else
        {
            for (int i = 0; i < archLines; i++)
            {
                Widgets.Label(new Rect(x, cy, iw, 17f), s.SiblingArchiveLines[i]);
                cy += 17f;
            }
        }
        GUI.color = Color.white;
        return card.yMax;
    }

    void DrawSterileBagCard(Rect card, FluidAccessSnapshot s)
    {
        bool hung = HasSterileBagHung(out Thing bag);
        float x = card.x + 8f;
        float w = card.width - 16f;
        Text.Font = GameFont.Tiny;

        if (!hung)
        {
            GUI.color = UiFlowLayout.DetailKey;
            Widgets.Label(new Rect(x, card.y + 10f, w, 20f), "MilkCum.FluidAccessBagNoneShort".Translate());
            GUI.color = Color.white;
            var flow = UiFlowLayout.FlowCursor.Init(new Rect(x, card.y + 36f, w, 26f), itemH: 24f, gapX: 6f, gapY: 4f);
            bool allowAttach = GameComponent_AnalSterileBag.HasInterface(producer)
                || CatheterUtility.TryGetActiveCatheter(producer, out _, out _, out _, out _)
                || Comp_PortableBreastPump.GetWornBreastPump(producer) != null
                || Comp_PortableGenitalPumpBase.GetWornGenitalPump(producer, lockedOnly: false) != null
                || (s.Nano != null && s.Nano.BodyForm != NanoBodyForm.None);
            if (allowAttach && flow.Button("MilkCum.FluidAccessBagHangShort".Translate(), UiBtnTone.Active))
            {
                AccessExecutor.TryDispatchPartControl(actor, producer, false, () =>
                {
                    if (!TryHangSterileBagFromUi(out string fail))
                        Messages.Message(fail ?? "MilkCum.SterileBagNeedCatheter".Translate(), producer, MessageTypeDefOf.RejectInput, false);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, UnifiedBodyPort.Urethra);
            }
            return;
        }

        Comp_SterileBag bagComp = bag?.TryGetComp<Comp_SterileBag>();
        string capText = bagComp == null ? "-" : "MilkCum.FluidAccessBagCapacity".Translate(bagComp.Amount.ToString("0.##"), bagComp.Capacity.ToString("0.##"));
        string prodText = bagComp?.SourceProducer != null
            ? "MilkCum.SterileBagProducer".Translate(bagComp.SourceProducer.LabelShort)
            : "MilkCum.FluidAccessBagNoProducer".Translate();
        UiFlowLayout.DrawMiniBar(new Rect(x, card.y + 8f, w, 18f), bagComp?.Fill01 ?? 0f, UiFlowLayout.DetailBlue, capText, prodText);

        var bf = UiFlowLayout.FlowCursor.Init(new Rect(x, card.y + 34f, w, 50f), itemH: 24f, gapX: 6f, gapY: 4f);
        bool canHang = CatheterUtility.TryGetActiveCatheter(producer, out _, out _, out _, out var curHang)
            && !CatheterUtility.IsBuiltInHiddenByOpenUrethra(producer);
        if (canHang)
        {
            string hangLab = curHang == BagHangPosition.None ? "MilkCum.FluidAccessHangUnset".Translate() : Comp_Catheter.HangLabel(curHang);
            if (bf.Button(hangLab, curHang != BagHangPosition.None ? UiBtnTone.Active : UiBtnTone.Base))
            {
                BagHangPosition next = curHang switch
                {
                    BagHangPosition.None => BagHangPosition.LowDrain,
                    BagHangPosition.LowDrain => BagHangPosition.HighInfuse,
                    _ => BagHangPosition.LowDrain
                };
                AccessExecutor.TryDispatchPartControl(actor, producer, false, () =>
                {
                    if (!CatheterUtility.TrySetHang(producer, next, byKeyholder: true))
                        Messages.Message("MilkCum.SterileBagNeedCatheter".Translate(), producer, MessageTypeDefOf.RejectInput, false);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, UnifiedBodyPort.Urethra);
            }
        }
        if (bagComp != null && bagComp.Fill01 >= 0.80f && FindEmptySterileBag(producer, actor) != null)
        {
            if (bf.Button("MilkCum.FluidAccessBagSwapEmpty".Translate(), UiBtnTone.Active))
                TrySwapEmptySterileBag(s);
        }
        if (bf.Button("MilkCum.FluidAccessBagDetachShort".Translate(), UiBtnTone.Purple))
        {
            Thing detached = CatheterUtility.TryDetachBag(producer, byKeyholder: true);
            if (detached == null && s.Nano?.AttachedSterileBag != null)
                detached = s.Nano.DetachSterileBag();
            if (detached != null)
                CatheterUtility.MoveBagToWearerInventory(producer, detached, dropNearIfFull: true);
            InvalidateSnapshot();
            NotifyStateChanged(producer);
        }
        if (!HasSterileBagInputSource())
            bf.Label("MilkCum.FluidAccessBagNoInput".Translate(), UiFlowLayout.DetailGold);
    }

    void ApplyWearAction(bool locked, System.Action apply, UnifiedBodyPort port)
    {
        AccessExecutor.TryDispatchPartControl(actor, producer, locked, () =>
        {
            apply();
            InvalidateSnapshot();
            NotifyStateChanged(producer);
        }, port);
    }

    bool HasSterileBagHung(out Thing bag)
    {
        bag = null;
        if (CatheterUtility.TryGetActiveCatheter(producer, out _, out _, out Thing cathBag, out _) && cathBag != null)
        {
            bag = cathBag;
            return true;
        }
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(producer);
        if (nano?.AttachedSterileBag != null)
        {
            bag = nano.AttachedSterileBag;
            return true;
        }
        return false;
    }

    bool HasSterileBagInputSource()
    {
        if (CatheterUtility.TryGetActiveCatheter(producer, out _, out _, out _, out _)
            && !CatheterUtility.IsBuiltInHiddenByOpenUrethra(producer))
            return true;
        if (Comp_PortableBreastPump.GetWornBreastPump(producer) != null) return true;
        if (Comp_PortableGenitalPumpBase.GetWornGenitalPump(producer) != null) return true;
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(producer);
        return nano != null && nano.BodyForm != NanoBodyForm.None;
    }

    bool TryHangSterileBagFromUi(out string fail)
    {
        fail = null;
        if (HasSterileBagHung(out _))
        {
            fail = "MilkCum.SterileBagAlreadyAttached".Translate();
            return false;
        }
        Thing bag = FindEmptySterileBag(producer, actor);
        if (bag == null)
        {
            fail = "MilkCum.SterileBagNoneAvailable".Translate();
            return false;
        }
        return CatheterUtility.TryAttachBag(producer, bag, byKeyholder: true, out fail);
    }

    void TrySwapEmptySterileBag(FluidAccessSnapshot s)
    {
        Thing empty = FindEmptySterileBag(producer, actor);
        if (empty == null)
        {
            Messages.Message("MilkCum.SterileBagNoneAvailable".Translate(), producer, MessageTypeDefOf.RejectInput, false);
            return;
        }
        Thing detached = CatheterUtility.TryDetachBag(producer, byKeyholder: true);
        if (detached == null && s.Nano?.AttachedSterileBag != null)
            detached = s.Nano.DetachSterileBag();
        if (detached != null)
            CatheterUtility.MoveBagToWearerInventory(producer, detached, dropNearIfFull: true);
        if (!CatheterUtility.TryAttachBag(producer, empty, byKeyholder: true, out string fail))
            Messages.Message(fail ?? "MilkCum.SterileBagNeedCatheter".Translate(), producer, MessageTypeDefOf.RejectInput, false);
        InvalidateSnapshot();
        NotifyStateChanged(producer);
    }

    static Thing FindEmptySterileBag(Pawn pawn, Pawn actor)
    {
        ThingDef bagDef = MilkCumDefOf.MilkCum_SterileBag;
        if (bagDef == null) return null;
        if (pawn?.inventory?.innerContainer != null)
        {
            for (int i = 0; i < pawn.inventory.innerContainer.Count; i++)
            {
                Thing t = pawn.inventory.innerContainer[i];
                if (t?.def == bagDef && t.TryGetComp<Comp_SterileBag>() is { IsEmpty: true }) return t;
            }
        }
        if (actor != null && actor != pawn && actor.inventory?.innerContainer != null)
        {
            for (int i = 0; i < actor.inventory.innerContainer.Count; i++)
            {
                Thing t = actor.inventory.innerContainer[i];
                if (t?.def == bagDef && t.TryGetComp<Comp_SterileBag>() is { IsEmpty: true }) return t;
            }
        }
        return null;
    }

    Apparel FindAbsorbApparel(bool genital)
    {
        var worn = producer?.apparel?.WornApparel;
        if (worn == null) return null;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            Comp_ApparelFluidAbsorb absorb = ap?.TryGetComp<Comp_ApparelFluidAbsorb>();
            if (absorb == null) continue;
            if (genital ? absorb.AbsorbsGenital : absorb.AbsorbsMilk) return ap;
        }
        return null;
    }

    Apparel FindWornCage()
    {
        var worn = producer?.apparel?.WornApparel;
        if (worn == null) return null;
        for (int i = 0; i < worn.Count; i++)
            if (worn[i]?.TryGetComp<Comp_ChastityCageSize>() != null) return worn[i];
        return null;
    }

    Apparel FindWornChastityBelt()
    {
        var worn = producer?.apparel?.WornApparel;
        if (worn == null) return null;
        for (int i = 0; i < worn.Count; i++)
        {
            string n = worn[i]?.def?.defName;
            if (n == "ChastityBelt" || n == "ChastityBeltO") return worn[i];
        }
        return null;
    }

    Apparel FindWornExternalAnalPlug()
    {
        var worn = producer?.apparel?.WornApparel;
        if (worn == null) return null;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap?.def is rjwex.anal_plug_def) return ap;
            if (ap?.TryGetComp<Cumpilation.Leaking.Comp_SealCum>() != null) return ap;
        }
        return null;
    }

    Apparel FindStandaloneGenitalPumpForPort(UnifiedBodyPort port)
    {
        var worn = producer?.apparel?.WornApparel;
        if (worn == null) return null;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap == null || NanoBodysuitUtility.IsNanoSuit(ap)) continue;
            if (Comp_PortableGenitalPumpBase.GetCompOnForPort(ap, producer, port) != null) return ap;
        }
        return null;
    }
}

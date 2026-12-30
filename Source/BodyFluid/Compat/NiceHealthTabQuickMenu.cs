using System;
using System.Collections.Generic;
using BodyFluid.Core;
using BodyFluid.RJW;
using BodyFluid.UI;
using RimWorld;
using rjw;
using BodyFluid.Gear;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;

namespace BodyFluid.Compat;

/// <summary>
/// X-Ray 2.0 与 Nice Health Tab 部位右键快捷操控菜单：
/// - 无操作者切换器、无锁具/解锁按钮、无白名单入口（白名单保留在 RJW 菜单 / 表格列 / Gizmo）。
/// - 部位已锁时仅显示禁用提示「已锁定 — 需要 &lt;持钥人&gt; 解锁」。
/// - 部位未锁时按功能折叠为子菜单，点击直接生效。
/// </summary>
internal static class NiceHealthTabQuickMenu
{
    internal static void ClearTransientCaches() { }

    static void AddFolder(List<FloatMenuOption> opts, string folderLabel, List<FloatMenuOption> children)
    {
        if (children == null || children.Count == 0) return;
        if (children.Count == 1)
        {
            opts.Add(children[0]);
            return;
        }
        opts.Add(new FloatMenuOption("▸ " + folderLabel, () => Find.WindowStack?.Add(new FloatMenu(children))));
    }

    static FloatMenuOption MakeLockedOption(Pawn target, UnifiedBodyPort port)
    {
        string holders = BodyPortResolver.ResolveLockKeyholderDisplay(target, port);
        return new FloatMenuOption("BodyFluid.XRayMenuLockedNeedUnlock".Translate(holders), null);
    }

    static NanoBodysuitQueryPart ToQueryPart(UnifiedBodyPort port)
    {
        if ((port & UnifiedBodyPort.Breasts) != 0) return NanoBodysuitQueryPart.Breasts;
        if (port == UnifiedBodyPort.Urethra) return NanoBodysuitQueryPart.Bladder;
        if ((port & UnifiedBodyPort.Genitals) != 0) return NanoBodysuitQueryPart.Genitals;
        if (port == UnifiedBodyPort.Anus) return NanoBodysuitQueryPart.Anus;
        return NanoBodysuitQueryPart.Default;
    }

    public static void OpenForPort(Pawn target, UnifiedBodyPort port, Pawn explicitActor = null, bool fromXRay = false)
    {
        _ = explicitActor;
        if (target == null || target.Destroyed || !target.RaceProps.Humanlike) return;
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornCompForPart(target, ToQueryPart(port));
        var opts = new List<FloatMenuOption>(10);

        if (BodyPortResolver.IsPortLocked(target, port))
        {
            opts.Add(MakeLockedOption(target, port));
            if (!fromXRay && AnatomyXRayCompat.IsActive)
            {
                opts.Add(new FloatMenuOption(
                    "BodyFluid.NhtMenuOpenXRay".Translate(),
                    () => AnatomyXRayCompat.TryOpenWindow(
                        target,
                        (port & UnifiedBodyPort.Breasts) != 0 ? "Mammary" : "Pelvic")));
            }
            Find.WindowStack?.Add(new FloatMenu(opts));
            return;
        }

        if ((port & UnifiedBodyPort.Breasts) != 0)
            AddBreastOptions(opts, target, nano);
        else if (port == UnifiedBodyPort.Urethra)
            AddUrethraOptions(opts, target, nano);
        else if ((port & UnifiedBodyPort.Genitals) != 0)
            AddGenitalOptions(opts, target, nano);
        else if (port == UnifiedBodyPort.Anus)
            AddAnusOptions(opts, target, nano);
        else if (port == UnifiedBodyPort.Head)
            AddHeadOptions(opts, target, nano);

            if (!fromXRay && AnatomyXRayCompat.IsActive)
            {
                opts.Add(new FloatMenuOption(
                    "BodyFluid.NhtMenuOpenXRay".Translate(),
                    () => AnatomyXRayCompat.TryOpenWindow(
                        target,
                        (port & UnifiedBodyPort.Breasts) != 0 ? "Mammary" : "Pelvic")));
            }

        if (opts.Count == 0)
            opts.Add(new FloatMenuOption("BodyFluid.XRayMenuNoControls".Translate(), null));

        Find.WindowStack?.Add(new FloatMenu(opts));
    }

    public static void OpenOverview(Pawn target, Pawn explicitActor = null, bool fromXRay = false)
    {
        _ = explicitActor;
        if (target == null || target.Destroyed || !target.RaceProps.Humanlike) return;
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(target);
        var wornNanos = new List<Comp_NanoBodysuit>(2);
        var wornApparel = target.apparel?.WornApparel;
        if (wornApparel != null)
        {
            for (int i = 0; i < wornApparel.Count; i++)
            {
                Comp_NanoBodysuit c = wornApparel[i]?.TryGetComp<Comp_NanoBodysuit>();
                if (c != null) wornNanos.Add(c);
            }
        }
        bool hasActiveNano = false;
        bool anyNanoLocked = false;
        for (int i = 0; i < wornNanos.Count; i++)
        {
            Comp_NanoBodysuit c = wornNanos[i];
            if (!c.IsBodyLayerActive) continue;
            hasActiveNano = true;
            if (c.IsHololocked || c.BreastsLocked || c.GenitalsLocked || c.AnusLocked || c.UrethraLocked || c.HoodLocked)
                anyNanoLocked = true;
        }
        bool showFullMorphControls = nano != null && nano.IsFullBodyMorph && nano.BodyForm != NanoBodyForm.None;
        var opts = new List<FloatMenuOption>(14);

        float overallAssim = FluidInfusionUtility.GetOverallAssimilation(target);
        if (overallAssim > 0.01f)
        {
            opts.Add(new FloatMenuOption(
                "BodyFluid.FluidAccessWearColAssim".Translate() + ": " + overallAssim.ToStringPercent(),
                null));
        }

        // 仅展示当前角色存在可操控项或已锁定态的部位子菜单，隐藏空部位
        TryAddPortOverviewEntry(opts, target, UnifiedBodyPort.Breasts, "BodyFluid.FluidAccessFuncBreasts", fromXRay);
        TryAddPortOverviewEntry(opts, target, UnifiedBodyPort.Urethra, "BodyFluid.FluidAccessFuncBladder", fromXRay);
        TryAddPortOverviewEntry(opts, target, UnifiedBodyPort.Genitals, "BodyFluid.FluidAccessFuncGenitals", fromXRay);
        TryAddPortOverviewEntry(opts, target, UnifiedBodyPort.Anus, "BodyFluid.FluidAccessFuncAnus", fromXRay);
        TryAddPortOverviewEntry(opts, target, UnifiedBodyPort.Head, "BodyFluid.NhtTipMouth", fromXRay);

        if (showFullMorphControls || hasActiveNano)
        {
            if (anyNanoLocked)
            {
                opts.Add(MakeLockedOption(target, UnifiedBodyPort.All));
            }
            else
            {
                var suitOpts = new List<FloatMenuOption>(4);
                suitOpts.Add(new FloatMenuOption("BodyFluid.NhtMenuQuickOpenAll".Translate(), () =>
                {
                    for (int i = 0; i < wornNanos.Count; i++)
                    {
                        Comp_NanoBodysuit c = wornNanos[i];
                        if (!c.IsBodyLayerActive) continue;
                        c.SetOpening(
                            breasts: c.HasOpeningCapability(NanoOpeningFlags.Breasts) ? true : null,
                            genitals: c.HasOpeningCapability(NanoOpeningFlags.Genitals) ? true : null,
                            anus: c.HasOpeningCapability(NanoOpeningFlags.Anus) ? true : null,
                            urethra: c.HasOpeningCapability(NanoOpeningFlags.Urethra) ? true : null,
                            byKeyholder: true);
                        if (c.HasOpeningCapability(NanoOpeningFlags.Head))
                            c.SetOpenMouth(true, byKeyholder: true);
                    }
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }));
                suitOpts.Add(new FloatMenuOption("BodyFluid.NhtMenuQuickCloseAll".Translate(), () =>
                {
                    for (int i = 0; i < wornNanos.Count; i++)
                    {
                        Comp_NanoBodysuit c = wornNanos[i];
                        if (!c.IsBodyLayerActive) continue;
                        c.SetOpening(
                            breasts: c.HasOpeningCapability(NanoOpeningFlags.Breasts) ? false : null,
                            genitals: c.HasOpeningCapability(NanoOpeningFlags.Genitals) ? false : null,
                            anus: c.HasOpeningCapability(NanoOpeningFlags.Anus) ? false : null,
                            urethra: c.HasOpeningCapability(NanoOpeningFlags.Urethra) ? false : null,
                            byKeyholder: true);
                        if (c.HasOpeningCapability(NanoOpeningFlags.Head))
                            c.SetOpenMouth(false, byKeyholder: true);
                    }
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }));

                if (showFullMorphControls)
                {
                    NanoBodyForm nextForm = NextBodyForm(nano.BodyForm);
                    suitOpts.Add(new FloatMenuOption("BodyFluid.NhtMenuCycleBodyForm".Translate(Comp_NanoBodysuit.BodyLabel(nextForm)), () =>
                    {
                        nano.SetBodyForm(nextForm, false, true);
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                    }));

                    if (LatexApparelVisualCache.UsesRuntimeNanoStyle(nano.Suit?.def))
                    {
                        NanoVisualStyle nextStyle = NextStyle(nano.BodyStyle);
                        suitOpts.Add(new FloatMenuOption("BodyFluid.NhtMenuCycleBodyStyle".Translate(Comp_NanoBodysuit.StyleLabel(nextStyle)), () =>
                        {
                            nano.SetBodyStyle(nextStyle, true);
                            Window_ProducerRestrictions.NotifyStateChanged(target);
                        }));
                    }
                }
                AddFolder(opts, "BodyFluid.XRayFolderSuitMaster".Translate(), suitOpts);
            }
        }

        if (!BodyPortResolver.IsPortLocked(target, UnifiedBodyPort.Urethra))
        {
            var bagOpts = new List<FloatMenuOption>(3);
            AddSterileBagOptions(bagOpts, target, NanoBodysuitUtility.GetWornCompForPart(target, NanoBodysuitQueryPart.Bladder));
            AddFolder(opts, "BodyFluid.XRayFolderSterileBag".Translate(), bagOpts);
        }

        var contractOpts = new List<FloatMenuOption>(2);
        AddContractOptions(contractOpts, target);
        AddFolder(opts, "BodyFluid.XRayFolderContract".Translate(), contractOpts);

        if (!fromXRay && AnatomyXRayCompat.IsActive)
        {
            opts.Add(new FloatMenuOption("BodyFluid.NhtMenuOpenXRay".Translate(), () =>
                AnatomyXRayCompat.TryOpenWindow(target, target.IsLactating() ? "Mammary" : "Pelvic")));
        }

        if (opts.Count == 0)
            opts.Add(new FloatMenuOption("BodyFluid.XRayMenuNoControls".Translate(), null));

        Find.WindowStack?.Add(new FloatMenu(opts));
    }

    static void TryAddPortOverviewEntry(List<FloatMenuOption> opts, Pawn target, UnifiedBodyPort port, string labelKey, bool fromXRay)
    {
        if (!HasAnyControlsForPort(target, port)) return;
        opts.Add(new FloatMenuOption("▸ " + labelKey.Translate(), () => OpenForPort(target, port, fromXRay: fromXRay)));
    }

    static bool HasAnyControlsForPort(Pawn target, UnifiedBodyPort port)
    {
        if (target == null || target.Destroyed) return false;
        if (BodyPortResolver.IsPortLocked(target, port)) return true;
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornCompForPart(target, ToQueryPart(port));
        var probe = new List<FloatMenuOption>(4);
        if ((port & UnifiedBodyPort.Breasts) != 0)
            AddBreastOptions(probe, target, nano);
        else if (port == UnifiedBodyPort.Urethra)
            AddUrethraOptions(probe, target, nano);
        else if ((port & UnifiedBodyPort.Genitals) != 0)
            AddGenitalOptions(probe, target, nano);
        else if (port == UnifiedBodyPort.Anus)
            AddAnusOptions(probe, target, nano);
        else if (port == UnifiedBodyPort.Head)
            AddHeadOptions(probe, target, nano);
        return probe.Count > 0;
    }

    static void AddContractOptions(List<FloatMenuOption> opts, Pawn target)
    {
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(target, out Pawn sib) || sib == null) return;
        var sgc = GameComponent_SiblingBond.Instance;
        bool twinContract = false;
        bool deepEmpathy = false;
        if (sgc != null && sgc.TryGet(target, sib, out var rec) && rec != null)
        {
            twinContract = rec.twinContract;
            deepEmpathy = rec.deepEmpathy;
        }
        if (!twinContract && SiblingBondRitualUtility.CanPerformTwinContract(target, out _))
        {
            opts.Add(new FloatMenuOption("BodyFluid.SiblingBond.FormContractBtn".Translate(), () =>
            {
                SiblingBondRitualUtility.TryPerformTwinContract(target);
                Window_ProducerRestrictions.NotifyStateChanged(target);
            }));
        }
        string empLab = (deepEmpathy ? "BodyFluid.SiblingBond.EmpathyOn" : "BodyFluid.SiblingBond.EmpathyOff").Translate();
        opts.Add(new FloatMenuOption(empLab, () =>
        {
            SiblingBondRitualUtility.TrySetDeepEmpathy(target, !deepEmpathy);
            Window_ProducerRestrictions.NotifyStateChanged(target);
        }));
    }

    static void AddBreastOptions(List<FloatMenuOption> opts, Pawn target, Comp_NanoBodysuit nano)
    {
        var pumpOpts = new List<FloatMenuOption>(3);
        if (nano != null && nano.IsBodyLayerActive)
        {
            if (nano.HasOpeningCapability(NanoOpeningFlags.Breasts))
            {
                bool nextOpen = !nano.OpenBreasts;
                string openLabel = (nextOpen ? "BodyFluid.NhtMenuOpenBreasts" : "BodyFluid.NhtMenuCloseBreasts").Translate();
                opts.Add(new FloatMenuOption(openLabel, () =>
                {
                    nano.SetOpening(breasts: nextOpen, byKeyholder: true);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }));
            }
            if (nano.HasPumpCapability(NanoPumpFlags.Breast))
            {
                AddNanoPumpModeOptions(pumpOpts, nano.BreastPumpMode, mode =>
                {
                    nano.SetBreastPumpMode(mode, byKeyholder: true);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                });
            }
        }
        else
        {
            var pc = Comp_PortableBreastPump.GetWornBreastPump(target)?.TryGetComp<Comp_PortableBreastPump>();
            if (pc != null)
            {
                bool nextOn = !pc.AutoPump;
                pumpOpts.Add(new FloatMenuOption((nextOn ? "BodyFluid.FluidAccessBreastPumpToOn" : "BodyFluid.FluidAccessBreastPumpOff").Translate(), () =>
                {
                    pc.SetAutoPump(nextOn, byKeyholder: true);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }));
                if (pc.IsLockedPump && pc.AutoPump)
                {
                    bool nextForced = !pc.ForcedMode;
                    pumpOpts.Add(new FloatMenuOption((nextForced ? "BodyFluid.FluidAccessPumpForced" : "BodyFluid.FluidAccessPumpBasic").Translate(), () =>
                    {
                        pc.SetForcedMode(nextForced, byKeyholder: true);
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                    }));
                }
            }
        }
        AddFolder(opts, "BodyFluid.XRayFolderPump".Translate(), pumpOpts);

        var careOpts = new List<FloatMenuOption>(2);
        var milk = target.Comp_BodyFluidMilkable();
        if (milk?.MilkSettings != null && target.IsLactating())
        {
            MilkShiftMode nextShift = milk.MilkSettings.milkShiftMode switch
            {
                MilkShiftMode.Any => MilkShiftMode.ForemilkHigh,
                MilkShiftMode.ForemilkHigh => MilkShiftMode.HindmilkLow,
                _ => MilkShiftMode.Any,
            };
            string sLab = nextShift switch
            {
                MilkShiftMode.ForemilkHigh => "BodyFluid.MilkShift.Foremilk".Translate(),
                MilkShiftMode.HindmilkLow => "BodyFluid.MilkShift.Hindmilk".Translate(),
                _ => "BodyFluid.MilkShift.Any".Translate(),
            };
            careOpts.Add(new FloatMenuOption(sLab, () =>
            {
                milk.MilkSettings.milkShiftMode = nextShift;
                Window_ProducerRestrictions.NotifyStateChanged(target);
            }));
        }

        Apparel pad = FindAbsorbApparel(target, genital: false);
        var absorb = pad?.TryGetComp<Comp_ApparelFluidAbsorb>();
        if (absorb != null && absorb.FillRatio >= 0.75f)
        {
            careOpts.Add(new FloatMenuOption("BodyFluid.AbsorbSwapPad".Translate(), () =>
            {
                absorb.ClearStored();
                RealisticOverflowWetHelper.OnPadSwap(target);
                Window_ProducerRestrictions.NotifyStateChanged(target);
            }));
        }
        AddFolder(opts, "BodyFluid.XRayFolderLactationCare".Translate(), careOpts);
    }

    static void AddUrethraOptions(List<FloatMenuOption> opts, Pawn target, Comp_NanoBodysuit nano)
    {
        if (nano != null && nano.IsBodyLayerActive && nano.HasOpeningCapability(NanoOpeningFlags.Urethra))
        {
            bool nextOpen = !nano.OpenUrethra;
            opts.Add(new FloatMenuOption((nextOpen ? "BodyFluid.NhtMenuOpenUrethra" : "BodyFluid.NhtMenuCloseUrethra").Translate(), () =>
            {
                nano.SetOpening(urethra: nextOpen, byKeyholder: true);
                Window_ProducerRestrictions.NotifyStateChanged(target);
            }));
        }

        var cathOpts = new List<FloatMenuOption>(4);
        if (CatheterUtility.TryGetActiveCatheter(target, out bool vOpen, out _, out Thing bag, out BagHangPosition hang))
        {
            bool nextValve = !vOpen;
            cathOpts.Add(new FloatMenuOption((nextValve ? "BodyFluid.NhtMenuCatheterOpen" : "BodyFluid.NhtMenuCatheterClose").Translate(), () =>
            {
                CatheterUtility.TrySetValve(target, nextValve, byKeyholder: true);
                Window_ProducerRestrictions.NotifyStateChanged(target);
            }));

            if (bag != null)
            {
                BagHangPosition nextHang = hang == BagHangPosition.HighInfuse ? BagHangPosition.LowDrain : BagHangPosition.HighInfuse;
                cathOpts.Add(new FloatMenuOption("BodyFluid.NhtMenuCatheterHang".Translate(Comp_Catheter.HangLabel(nextHang)), () =>
                {
                    CatheterUtility.TrySetHang(target, nextHang, byKeyholder: true);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }));
            }
        }

        if (CatheterLinkUtility.TryGetActiveLink(target, out Pawn linkPartner) && linkPartner != null)
        {
            string fLab = CatheterLinkUtility.FlowModeLabel(target, linkPartner);
            cathOpts.Add(new FloatMenuOption(fLab, () =>
            {
                CatheterLinkUtility.CycleFlowMode(target, linkPartner);
                Window_ProducerRestrictions.NotifyStateChanged(target);
            }));
            bool paused = CatheterLinkUtility.IsAutoLinkPaused(target);
            string lLab = (paused ? "BodyFluid.CatheterLinkPaused" : "BodyFluid.CatheterLinkToggle").Translate();
            cathOpts.Add(new FloatMenuOption(lLab, () =>
            {
                CatheterLinkUtility.SetAutoLinkPaused(target, !paused);
                Window_ProducerRestrictions.NotifyStateChanged(target);
            }));
        }
        AddFolder(opts, "BodyFluid.XRayFolderCatheter".Translate(), cathOpts);

        var bagOpts = new List<FloatMenuOption>(3);
        AddSterileBagOptions(bagOpts, target, nano);
        AddFolder(opts, "BodyFluid.XRayFolderSterileBag".Translate(), bagOpts);
    }

    static void AddGenitalOptions(List<FloatMenuOption> opts, Pawn target, Comp_NanoBodysuit nano)
    {
        var gearOpts = new List<FloatMenuOption>(6);
        if (nano != null && nano.IsBodyLayerActive)
        {
            if (nano.HasOpeningCapability(NanoOpeningFlags.Genitals))
            {
                bool nextOpen = !nano.OpenGenitals;
                opts.Add(new FloatMenuOption((nextOpen ? "BodyFluid.NhtMenuOpenGenitals" : "BodyFluid.NhtMenuCloseGenitals").Translate(), () =>
                {
                    nano.SetOpening(genitals: nextOpen, byKeyholder: true);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }));
            }
            if (nano.HasPumpCapability(NanoPumpFlags.Cum) || nano.HasPumpCapability(NanoPumpFlags.Vagina))
            {
                AddNanoPumpModeOptions(gearOpts, nano.GenitalPumpMode, mode =>
                {
                    nano.SetGenitalPumpMode(mode, byKeyholder: true);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                });
            }
            if (!nano.OpenGenitals && nano.HasPlugCapability(NanoPlugFlags.Vagina))
            {
                bool nextPlug = !nano.VaginalPlugWorn;
                gearOpts.Add(new FloatMenuOption((nextPlug ? "BodyFluid.UiVaginalPlugWear" : "BodyFluid.UiVaginalPlugRemove").Translate(), () =>
                {
                    nano.SetVaginalPlugWorn(nextPlug, byKeyholder: true);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }));
            }
        }
        else
        {
            var worn = target.apparel?.WornApparel;
            if (worn != null)
            {
                for (int i = 0; i < worn.Count; i++)
                {
                    Apparel ap = worn[i];
                    if (ap == null || NanoBodysuitUtility.IsNanoSuit(ap)) continue;
                    var pc = ap.TryGetComp<Comp_PortableGenitalPumpBase>();
                    if (pc == null) continue;
                    bool nextOn = !pc.AutoPump;
                    string stateLab = (nextOn ? "BodyFluid.FluidAccessGenitalPumpOnShort" : "BodyFluid.FluidAccessGenitalPumpOffShort").Translate();
                    gearOpts.Add(new FloatMenuOption($"{ap.LabelCap}: {stateLab}", () =>
                    {
                        pc.SetAutoPump(nextOn, byKeyholder: true);
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                    }));
                    if (pc.IsLockedPump && pc.AutoPump)
                    {
                        bool nextForced = !pc.ForcedMode;
                        string modeLab = (nextForced ? "BodyFluid.FluidAccessPumpForced" : "BodyFluid.FluidAccessPumpBasic").Translate();
                        gearOpts.Add(new FloatMenuOption($"{ap.LabelCap}: {modeLab}", () =>
                        {
                            pc.SetForcedMode(nextForced, byKeyholder: true);
                            Window_ProducerRestrictions.NotifyStateChanged(target);
                        }));
                    }
                }
            }
        }

        if (RJWSexPartExtensions.HasAnyFertilityTogglePart(target))
        {
            gearOpts.Add(new FloatMenuOption("BodyFluid.UiFertilityToggleTip".Translate(), () =>
            {
                RJWSexPartExtensions.CycleFertilityToggle(target);
                Window_ProducerRestrictions.NotifyStateChanged(target);
            }));
        }

        Apparel cage = FindWornCage(target);
        Comp_ChastityCageSize sizeComp = cage?.TryGetComp<Comp_ChastityCageSize>();
        if (sizeComp != null && !Comp_LockableApparel.IsLockedApparel(cage))
        {
            gearOpts.Add(new FloatMenuOption("BodyFluid.ChastityCage.SizeGizmo".Translate(Comp_ChastityCageSize.SizeLabel(sizeComp.Size)), () =>
            {
                ChastityCageSize next = sizeComp.Size switch
                {
                    ChastityCageSize.Standard => ChastityCageSize.Small,
                    ChastityCageSize.Small => ChastityCageSize.Micro,
                    _ => ChastityCageSize.Standard
                };
                sizeComp.SetSize(next);
                Window_ProducerRestrictions.NotifyStateChanged(target);
            }));
        }
        AddFolder(opts, "BodyFluid.XRayFolderGenitalGear".Translate(), gearOpts);

        var careOpts = new List<FloatMenuOption>(3);
        if (MenstruationCompat.MenstruationLoaded && target.gender != Gender.Male)
        {
            var mSnap = MenstruationCompat.ReadVisualSnapshot(target);
            if (mSnap.Available)
            {
                careOpts.Add(new FloatMenuOption(
                    (mSnap.DoCleanWomb ? "BodyFluid.XRayMenuCleanWombOff" : "BodyFluid.XRayMenuCleanWombOn").Translate(), () =>
                    {
                        MenstruationCompat.TryToggleCleanWomb(target);
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                    }));
                careOpts.Add(new FloatMenuOption(
                    "BodyFluid.XRayMenuOpenWombWindow".Translate(),
                    () => MenstruationCompat.TryToggleWombWindow(target)));
            }
        }

        Apparel underwear = FindAbsorbApparel(target, genital: true);
        var uAbsorb = underwear?.TryGetComp<Comp_ApparelFluidAbsorb>();
        if (uAbsorb != null && uAbsorb.FillRatio >= 0.75f)
        {
            careOpts.Add(new FloatMenuOption("BodyFluid.AbsorbSwapUnderwear".Translate(), () =>
            {
                uAbsorb.ClearStored();
                RealisticOverflowWetHelper.OnPadSwap(target);
                Window_ProducerRestrictions.NotifyStateChanged(target);
            }));
        }
        AddFolder(opts, "BodyFluid.XRayFolderMenstruationCare".Translate(), careOpts);
    }

    static void AddAnusOptions(List<FloatMenuOption> opts, Pawn target, Comp_NanoBodysuit nano)
    {
        if (nano == null || !nano.IsBodyLayerActive) return;
        if (nano.HasOpeningCapability(NanoOpeningFlags.Anus))
        {
            bool nextOpen = !nano.OpenAnus;
            opts.Add(new FloatMenuOption((nextOpen ? "BodyFluid.NhtMenuOpenAnus" : "BodyFluid.NhtMenuCloseAnus").Translate(), () =>
            {
                nano.SetOpening(anus: nextOpen, byKeyholder: true);
                Window_ProducerRestrictions.NotifyStateChanged(target);
            }));
        }
        if (!nano.OpenAnus && nano.HasPlugCapability(NanoPlugFlags.Anus) && NanoBodysuitUtility.PluggedDef != null)
        {
            bool nextPlug = !nano.PlugWorn;
            string plugLab = (nano.PlugWorn ? "BodyFluid.NanoPlugRemoveBtn" : "BodyFluid.NanoPlugWearBtn").Translate();
            opts.Add(new FloatMenuOption(plugLab, () =>
            {
                nano.SetPlugWorn(nextPlug, byKeyholder: true);
                Window_ProducerRestrictions.NotifyStateChanged(target);
            }));
        }
    }

    static void AddHeadOptions(List<FloatMenuOption> opts, Pawn target, Comp_NanoBodysuit nano)
    {
        if (nano == null) return;
        if (nano.HasOpeningCapability(NanoOpeningFlags.Head))
        {
            bool nextOpen = !nano.OpenMouth;
            opts.Add(new FloatMenuOption((nextOpen ? "BodyFluid.NhtMenuOpenMouth" : "BodyFluid.NhtMenuCloseMouth").Translate(), () =>
            {
                nano.SetOpenMouth(nextOpen, byKeyholder: true);
                Window_ProducerRestrictions.NotifyStateChanged(target);
            }));
        }
        var hoodOpts = new List<FloatMenuOption>(2);
        NanoHoodForm nextH = NextHoodForm(nano.HoodForm);
        hoodOpts.Add(new FloatMenuOption("BodyFluid.NhtMenuCycleHoodForm".Translate(Comp_NanoBodysuit.HoodLabel(nextH)), () =>
        {
            nano.SetHoodForm(nextH, false, true);
            Window_ProducerRestrictions.NotifyStateChanged(target);
        }));
        if (nano.HoodForm != NanoHoodForm.None
            && LatexApparelVisualCache.UsesRuntimeNanoStyle(nano.Suit?.def))
        {
            NanoVisualStyle nextS = NextStyle(nano.HoodStyle);
            hoodOpts.Add(new FloatMenuOption("BodyFluid.NhtMenuCycleHoodStyle".Translate(Comp_NanoBodysuit.StyleLabel(nextS)), () =>
            {
                nano.SetHoodStyle(nextS, true);
                Window_ProducerRestrictions.NotifyStateChanged(target);
            }));
        }
        AddFolder(opts, "BodyFluid.XRayFolderHood".Translate(), hoodOpts);
    }

    static void AddSterileBagOptions(List<FloatMenuOption> opts, Pawn target, Comp_NanoBodysuit nano)
    {
        bool hung = HasSterileBagHung(target, nano, out Thing bag);
        if (!hung)
        {
            bool allowAttach = GameComponent_AnalSterileBag.HasInterface(target)
                || CatheterUtility.TryGetActiveCatheter(target, out _, out _, out _, out _)
                || Comp_PortableBreastPump.GetWornBreastPump(target) != null
                || Comp_PortableGenitalPumpBase.GetWornGenitalPump(target, lockedOnly: false) != null
                || (nano != null && nano.HasBuiltInCatheter && nano.IsBodyLayerActive);
            if (!allowAttach) return;
            opts.Add(new FloatMenuOption(
                "BodyFluid.PumpExtSterileBag".Translate() + ": " + "BodyFluid.FluidAccessBagHangShort".Translate(),
                () => TryAttachOrQueueEmptySterileBag(target, nano, detachFirst: false)));
            return;
        }

        Comp_SterileBag bagComp = bag?.TryGetComp<Comp_SterileBag>();
        string capText = bagComp == null ? "-" : "BodyFluid.FluidAccessBagCapacity".Translate(bagComp.Amount.ToString("0.##"), bagComp.Capacity.ToString("0.##")).ToString();
        Thing emptySwap = FindEmptySterileBag(target, out _);
        if (emptySwap != null)
        {
            opts.Add(new FloatMenuOption(
                "BodyFluid.PumpExtSterileBag".Translate() + ": " + "BodyFluid.FluidAccessBagSwapEmpty".Translate() + $" ({capText})",
                () => TryAttachOrQueueEmptySterileBag(target, nano, detachFirst: true)));
        }
        opts.Add(new FloatMenuOption(
            "BodyFluid.PumpExtSterileBag".Translate() + ": " + "BodyFluid.FluidAccessBagDetachShort".Translate() + $" ({capText})",
            () =>
            {
                Thing detached = CatheterUtility.TryDetachBag(target, byKeyholder: true);
                if (detached == null && nano?.AttachedSterileBag != null)
                    detached = nano.DetachSterileBag();
                if (detached != null)
                    CatheterUtility.MoveBagToWearerInventory(target, detached, dropNearIfFull: true);
                Window_ProducerRestrictions.NotifyStateChanged(target);
            }));
    }

    static void TryAttachOrQueueEmptySterileBag(Pawn target, Comp_NanoBodysuit nano, bool detachFirst)
    {
        Thing empty = FindEmptySterileBag(target, out bool fromMapStorage);
        if (empty == null)
        {
            Messages.Message("BodyFluid.SterileBagNoneAvailable".Translate(), target, MessageTypeDefOf.RejectInput, false);
            return;
        }

        void ApplyAttach(Thing bagThing)
        {
            if (bagThing == null || bagThing.Destroyed) return;
            if (detachFirst)
            {
                Thing detached = CatheterUtility.TryDetachBag(target, byKeyholder: true);
                if (detached == null && nano?.AttachedSterileBag != null)
                    detached = nano.DetachSterileBag();
                if (detached != null)
                    CatheterUtility.MoveBagToWearerInventory(target, detached, dropNearIfFull: true);
            }
            bool wasSpawned = bagThing.Spawned;
            if (wasSpawned) bagThing.DeSpawn();
            if (!CatheterUtility.TryAttachBag(target, bagThing, byKeyholder: true, out string fail))
            {
                if (wasSpawned && target.Map != null)
                    GenPlace.TryPlaceThing(bagThing, target.Position, target.Map, ThingPlaceMode.Near);
                Messages.Message(fail ?? "BodyFluid.SterileBagNeedCatheter".Translate(), target, MessageTypeDefOf.RejectInput, false);
            }
            else
            {
                CatheterLinkUtility.NotifyManualBagAttach(target);
            }
            Window_ProducerRestrictions.NotifyStateChanged(target);
        }

        if (!fromMapStorage)
        {
            ApplyAttach(empty);
            return;
        }

        // 随身无袋时从地图储藏区排队前往拾取并挂接
        if (target.Downed || !target.Spawned || target.jobs == null || !target.CanReach(empty, PathEndMode.ClosestTouch, Danger.Some))
        {
            Messages.Message("BodyFluid.SterileBagNoneAvailable".Translate(), target, MessageTypeDefOf.RejectInput, false);
            return;
        }
        if (!JobDriver_KeyholderAdjustGear.QueueThingAction(target, empty, () => ApplyAttach(empty)))
            Messages.Message("BodyFluid.SterileBagNoneAvailable".Translate(), target, MessageTypeDefOf.RejectInput, false);
    }

    static void AddNanoPumpModeOptions(List<FloatMenuOption> list, NanoPumpMode current, Action<NanoPumpMode> setter)
    {
        NanoPumpMode[] modes = { NanoPumpMode.Off, NanoPumpMode.Basic, NanoPumpMode.Forced };
        for (int i = 0; i < modes.Length; i++)
        {
            NanoPumpMode m = modes[i];
            string prefix = current == m ? "● " : "○ ";
            list.Add(new FloatMenuOption(prefix + PumpModeLabel(m), () => setter(m)));
        }
    }

    static bool HasSterileBagHung(Pawn pawn, Comp_NanoBodysuit nano, out Thing bag)
    {
        bag = null;
        if (CatheterUtility.TryGetActiveCatheter(pawn, out _, out _, out Thing cathBag, out _) && cathBag != null)
        {
            bag = cathBag;
            return true;
        }
        if (nano?.AttachedSterileBag != null)
        {
            bag = nano.AttachedSterileBag;
            return true;
        }
        return false;
    }

    static Thing FindEmptySterileBag(Pawn pawn, out bool fromMapStorage)
    {
        fromMapStorage = false;
        ThingDef bagDef = BodyFluidDefOf.BodyFluid_SterileBag;
        if (bagDef == null) return null;
        if (pawn?.inventory?.innerContainer != null)
        {
            for (int i = 0; i < pawn.inventory.innerContainer.Count; i++)
            {
                Thing t = pawn.inventory.innerContainer[i];
                if (t?.def == bagDef && t.TryGetComp<Comp_SterileBag>() is { IsEmpty: true }) return t;
            }
        }
        if (pawn == null || !pawn.Spawned || pawn.Downed || pawn.Map == null) return null;
        Map map = pawn.Map;
        List<Thing> bagsOnMap = map.listerThings?.ThingsOfDef(bagDef);
        if (bagsOnMap == null || bagsOnMap.Count == 0) return null;
        Thing best = null;
        float bestDistSq = float.MaxValue;
        for (int i = 0; i < bagsOnMap.Count; i++)
        {
            Thing t = bagsOnMap[i];
            if (t == null || !t.Spawned || t.Destroyed || t.IsForbidden(pawn)) continue;
            if (!t.IsInAnyStorage()) continue;
            if (t.TryGetComp<Comp_SterileBag>() is not { IsEmpty: true }) continue;
            if (!pawn.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.Some)) continue;
            float dSq = (t.Position - pawn.Position).LengthHorizontalSquared;
            if (dSq < bestDistSq)
            {
                bestDistSq = dSq;
                best = t;
            }
        }
        if (best != null) fromMapStorage = true;
        return best;
    }

    static Apparel FindAbsorbApparel(Pawn pawn, bool genital)
    {
        var worn = pawn?.apparel?.WornApparel;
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

    static Apparel FindWornCage(Pawn pawn)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return null;
        for (int i = 0; i < worn.Count; i++)
        {
            if (worn[i]?.TryGetComp<Comp_ChastityCageSize>() != null)
                return worn[i];
        }
        return null;
    }

    static string PumpModeLabel(NanoPumpMode mode) => mode switch
    {
        NanoPumpMode.Off => "BodyFluid.NhtPumpModeOff".Translate(),
        NanoPumpMode.Basic => "BodyFluid.NhtPumpModeGentle".Translate(),
        _ => "BodyFluid.NhtPumpModeForce".Translate()
    };

    static NanoBodyForm NextBodyForm(NanoBodyForm f) => f switch
    {
        NanoBodyForm.Suit => NanoBodyForm.Robe,
        NanoBodyForm.Robe => NanoBodyForm.Harness,
        NanoBodyForm.Harness => NanoBodyForm.None,
        _ => NanoBodyForm.Suit
    };

    static NanoHoodForm NextHoodForm(NanoHoodForm f) => f switch
    {
        NanoHoodForm.Hood => NanoHoodForm.Cat,
        NanoHoodForm.Cat => NanoHoodForm.Glory,
        NanoHoodForm.Glory => NanoHoodForm.None,
        _ => NanoHoodForm.Hood
    };

    static NanoVisualStyle NextStyle(NanoVisualStyle s) => s switch
    {
        NanoVisualStyle.Obsidian => NanoVisualStyle.Transparent,
        NanoVisualStyle.Transparent => NanoVisualStyle.Invisible,
        NanoVisualStyle.Invisible => NanoVisualStyle.Base,
        _ => NanoVisualStyle.Obsidian
    };
}

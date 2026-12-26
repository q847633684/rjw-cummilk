using System.Collections.Generic;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Fluids;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Permissions;
using MilkCum.Milk.SiblingBond;
using MilkCum.RJW;
using MilkCum.UI;
using RimWorld;
using rjw;
using rjwex;
using Verse;

namespace MilkCum.Compat;

/// <summary>
/// Nice Health Tab 纸娃娃右键全功能快捷操控菜单（吸收原 ControlTab / WearTab 全部独有操作，
/// 统一经由 AccessExecutor.TryDispatchPartControl，不干预左键原生手术）。
/// </summary>
internal static class NiceHealthTabQuickMenu
{
    public static void OpenForPort(Pawn target, UnifiedBodyPort port)
    {
        if (target == null || target.Destroyed || !target.RaceProps.Humanlike) return;
        Pawn actor = (Find.Selector?.SingleSelectedThing as Pawn) ?? target;
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(target);
        var opts = new List<FloatMenuOption>(12);

        if ((port & UnifiedBodyPort.Breasts) != 0)
            AddBreastOptions(opts, actor, target, nano);
        else if (port == UnifiedBodyPort.Urethra)
            AddUrethraOptions(opts, actor, target, nano);
        else if ((port & UnifiedBodyPort.Genitals) != 0)
            AddGenitalOptions(opts, actor, target, nano);
        else if (port == UnifiedBodyPort.Anus)
            AddAnusOptions(opts, actor, target, nano);
        else if (port == UnifiedBodyPort.Head)
            AddHeadOptions(opts, actor, target, nano);

        opts.Add(new FloatMenuOption(
            "MilkCum.NhtMenuOpenXRay".Translate(),
            () => Window_AnatomyXRay.Open(
                target,
                (port & UnifiedBodyPort.Breasts) != 0 ? AnatomyXRayTab.Mammary : AnatomyXRayTab.Pelvic,
                actor)));

        opts.Add(new FloatMenuOption(
            "MilkCum.NhtOpenWhitelistBtn".Translate(),
            () => Window_ProducerRestrictions.OpenFocused(target, FluidAccessPartFocus.All, actor)));

        Find.WindowStack?.Add(new FloatMenu(opts));
    }

    public static void OpenOverview(Pawn target)
    {
        if (target == null || target.Destroyed || !target.RaceProps.Humanlike) return;
        Pawn actor = (Find.Selector?.SingleSelectedThing as Pawn) ?? target;
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(target);
        var opts = new List<FloatMenuOption>(14);

        if (nano != null && nano.BodyForm != NanoBodyForm.None)
        {
            bool anyLocked = nano.BreastsLocked || nano.GenitalsLocked || nano.AnusLocked || nano.UrethraLocked;
            opts.Add(new FloatMenuOption("MilkCum.NhtMenuQuickOpenAll".Translate(), () =>
            {
                AccessExecutor.TryDispatchPartControl(actor, target, anyLocked, () =>
                {
                    nano.SetOpening(
                        breasts: nano.HasOpeningCapability(NanoOpeningFlags.Breasts) ? true : null,
                        genitals: nano.HasOpeningCapability(NanoOpeningFlags.Genitals) ? true : null,
                        anus: nano.HasOpeningCapability(NanoOpeningFlags.Anus) ? true : null,
                        urethra: nano.HasOpeningCapability(NanoOpeningFlags.Urethra) ? true : null,
                        byKeyholder: true, actor: actor);
                    if (nano.HasOpeningCapability(NanoOpeningFlags.Head))
                        nano.SetOpenMouth(true, byKeyholder: true);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }, UnifiedBodyPort.All);
            }));
            opts.Add(new FloatMenuOption("MilkCum.NhtMenuQuickCloseAll".Translate(), () =>
            {
                AccessExecutor.TryDispatchPartControl(actor, target, anyLocked, () =>
                {
                    nano.SetOpening(
                        breasts: nano.HasOpeningCapability(NanoOpeningFlags.Breasts) ? false : null,
                        genitals: nano.HasOpeningCapability(NanoOpeningFlags.Genitals) ? false : null,
                        anus: nano.HasOpeningCapability(NanoOpeningFlags.Anus) ? false : null,
                        urethra: nano.HasOpeningCapability(NanoOpeningFlags.Urethra) ? false : null,
                        byKeyholder: true, actor: actor);
                    if (nano.HasOpeningCapability(NanoOpeningFlags.Head))
                        nano.SetOpenMouth(false, byKeyholder: true);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }, UnifiedBodyPort.All);
            }));

            NanoBodyForm nextForm = NextBodyForm(nano.BodyForm);
            opts.Add(new FloatMenuOption("MilkCum.NhtMenuCycleBodyForm".Translate(Comp_NanoBodysuit.BodyLabel(nextForm)), () =>
            {
                AccessExecutor.TryDispatchPartControl(actor, target, nano.IsHololocked, () =>
                {
                    nano.SetBodyForm(nextForm, false, true);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }, UnifiedBodyPort.All);
            }));

            NanoVisualStyle nextStyle = NextStyle(nano.BodyStyle);
            opts.Add(new FloatMenuOption("MilkCum.NhtMenuCycleBodyStyle".Translate(Comp_NanoBodysuit.StyleLabel(nextStyle)), () =>
            {
                AccessExecutor.TryDispatchPartControl(actor, target, nano.IsHololocked, () =>
                {
                    nano.SetBodyStyle(nextStyle, true);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }, UnifiedBodyPort.All);
            }));

            if (nano.IsHololocked && nano.Suit != null && RjwBondageHelper.HasMatchingPhysicalHolokey(actor, nano.Suit))
            {
                opts.Add(new FloatMenuOption("MilkCum.FluidAccessMasterUnlock".Translate(), () =>
                {
                    if (nano.Suit.TryGetComp<Comp_LockableApparel>()?.UnlockAndReturnLock(actor, usedPhysicalKey: null, dropApparel: false, allowNeuralKey: false) == true)
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                }));
            }
        }

        AddContractOptions(opts, target);
        opts.Add(new FloatMenuOption("MilkCum.NhtMenuOpenXRay".Translate(), () =>
            Window_AnatomyXRay.Open(target, target.IsLactating() ? AnatomyXRayTab.Mammary : AnatomyXRayTab.Pelvic, actor)));
        opts.Add(new FloatMenuOption("MilkCum.NhtOpenWhitelistBtn".Translate(), () =>
            Window_ProducerRestrictions.OpenFocused(target, FluidAccessPartFocus.All, actor)));

        Find.WindowStack?.Add(new FloatMenu(opts));
    }

    public static void OpenContractMenu(Pawn target)
    {
        if (target == null || target.Destroyed || !target.RaceProps.Humanlike) return;
        Pawn actor = (Find.Selector?.SingleSelectedThing as Pawn) ?? target;
        var opts = new List<FloatMenuOption>(8);
        AddContractOptions(opts, target);

        if (LatexDualResonanceHelper.TryGetMutualPartner(target, out Pawn mp, out _, out _) && mp != null && !mp.Dead)
        {
            opts.Add(new FloatMenuOption("⇄ " + mp.LabelShort + " (" + "MilkCum.NhtOpenWhitelistBtn".Translate() + ")", () =>
                Window_ProducerRestrictions.OpenFocused(mp, FluidAccessPartFocus.All, actor)));
        }

        opts.Add(new FloatMenuOption("MilkCum.NhtMenuOpenXRay".Translate(), () =>
            Window_AnatomyXRay.Open(target, target.IsLactating() ? AnatomyXRayTab.Mammary : AnatomyXRayTab.Pelvic, actor)));
        opts.Add(new FloatMenuOption("MilkCum.NhtOpenWhitelistBtn".Translate(), () =>
            Window_ProducerRestrictions.OpenFocused(target, FluidAccessPartFocus.All, actor)));

        Find.WindowStack?.Add(new FloatMenu(opts));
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
            opts.Add(new FloatMenuOption("MilkCum.SiblingBond.FormContractBtn".Translate(), () =>
            {
                SiblingBondRitualUtility.TryPerformTwinContract(target);
                Window_ProducerRestrictions.NotifyStateChanged(target);
            }));
        }
        string empLab = (deepEmpathy ? "MilkCum.SiblingBond.EmpathyOn" : "MilkCum.SiblingBond.EmpathyOff").Translate();
        opts.Add(new FloatMenuOption(empLab, () =>
        {
            SiblingBondRitualUtility.TrySetDeepEmpathy(target, !deepEmpathy);
            Window_ProducerRestrictions.NotifyStateChanged(target);
        }));
    }

    static void AddBreastOptions(List<FloatMenuOption> opts, Pawn actor, Pawn target, Comp_NanoBodysuit nano)
    {
        if (nano != null && nano.BodyForm != NanoBodyForm.None)
        {
            if (nano.IsHololocked)
            {
                string lockLab = (nano.BreastsLocked ? "MilkCum.NhtMenuUnlockPart" : "MilkCum.NhtMenuLockPart").Translate("MilkCum.FluidAccessFuncBreasts".Translate());
                opts.Add(new FloatMenuOption(lockLab, () =>
                {
                    AccessExecutor.TryDispatchPartControl(actor, target, nano.BreastsLocked, () =>
                    {
                        nano.SetBreastsLocked(!nano.BreastsLocked);
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                    }, UnifiedBodyPort.Breasts);
                }));
            }
            if (nano.HasOpeningCapability(NanoOpeningFlags.Breasts))
            {
                bool nextOpen = !nano.OpenBreasts;
                string openLabel = (nextOpen ? "MilkCum.NhtMenuOpenBreasts" : "MilkCum.NhtMenuCloseBreasts").Translate();
                opts.Add(new FloatMenuOption(openLabel, () =>
                {
                    AccessExecutor.TryDispatchPartControl(actor, target, nano.BreastsLocked, () =>
                    {
                        nano.SetOpening(breasts: nextOpen, byKeyholder: true, actor: actor);
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                    }, UnifiedBodyPort.Breasts);
                }));
            }
            NanoPumpMode nextMode = NextPumpMode(nano.BreastPumpMode);
            opts.Add(new FloatMenuOption("MilkCum.NhtMenuCycleBreastPump".Translate(PumpModeLabel(nextMode)), () =>
            {
                AccessExecutor.TryDispatchPartControl(actor, target, nano.BreastsLocked, () =>
                {
                    nano.SetBreastPumpMode(nextMode, byKeyholder: true);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }, UnifiedBodyPort.Breasts);
            }));
        }
        else
        {
            var pc = Comp_PortableBreastPump.GetWornBreastPump(target)?.TryGetComp<Comp_PortableBreastPump>();
            if (pc != null)
            {
                bool nextOn = !pc.AutoPump;
                opts.Add(new FloatMenuOption((nextOn ? "MilkCum.FluidAccessBreastPumpToOn" : "MilkCum.FluidAccessBreastPumpOff").Translate(), () =>
                {
                    AccessExecutor.TryDispatchPartControl(actor, target, pc.IsLockedPump, () =>
                    {
                        pc.SetAutoPump(nextOn, byKeyholder: true);
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                    }, UnifiedBodyPort.Breasts);
                }));
            }
        }

        // 前后奶挤奶班次切换
        var milk = target.CompMilkCumMilkable();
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
                MilkShiftMode.ForemilkHigh => "MilkCum.MilkShift.Foremilk".Translate(),
                MilkShiftMode.HindmilkLow => "MilkCum.MilkShift.Hindmilk".Translate(),
                _ => "MilkCum.MilkShift.Any".Translate(),
            };
            opts.Add(new FloatMenuOption(sLab, () =>
            {
                milk.MilkSettings.milkShiftMode = nextShift;
                Window_ProducerRestrictions.NotifyStateChanged(target);
            }));
        }

        // 更换溢乳垫
        Apparel pad = NiceHealthTabDollOverlay.GetWornNursingPad(target);
        var absorb = pad?.TryGetComp<Comp_ApparelFluidAbsorb>();
        if (absorb != null && absorb.FillRatio >= 0.75f)
        {
            opts.Add(new FloatMenuOption("MilkCum.AbsorbSwapPad".Translate(), () =>
            {
                absorb.ClearStored();
                RealisticOverflowWetHelper.OnPadSwap(target);
                Window_ProducerRestrictions.NotifyStateChanged(target);
            }));
        }
    }

    static void AddUrethraOptions(List<FloatMenuOption> opts, Pawn actor, Pawn target, Comp_NanoBodysuit nano)
    {
        if (nano != null && nano.BodyForm != NanoBodyForm.None)
        {
            if (nano.IsHololocked)
            {
                string lockLab = (nano.UrethraLocked ? "MilkCum.NhtMenuUnlockPart" : "MilkCum.NhtMenuLockPart").Translate("MilkCum.FluidAccessFuncBladder".Translate());
                opts.Add(new FloatMenuOption(lockLab, () =>
                {
                    AccessExecutor.TryDispatchPartControl(actor, target, nano.UrethraLocked, () =>
                    {
                        nano.SetUrethraLocked(!nano.UrethraLocked);
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                    }, UnifiedBodyPort.Urethra);
                }));
            }
            if (nano.HasOpeningCapability(NanoOpeningFlags.Urethra))
            {
                bool nextOpen = !nano.OpenUrethra;
                opts.Add(new FloatMenuOption((nextOpen ? "MilkCum.NhtMenuOpenUrethra" : "MilkCum.NhtMenuCloseUrethra").Translate(), () =>
                {
                    AccessExecutor.TryDispatchPartControl(actor, target, nano.UrethraLocked, () =>
                    {
                        nano.SetOpening(urethra: nextOpen, byKeyholder: true, actor: actor);
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                    }, UnifiedBodyPort.Urethra);
                }));
            }
        }

        if (CatheterUtility.TryGetActiveCatheter(target, out bool vOpen, out bool cLocked, out Thing bag, out BagHangPosition hang))
        {
            bool nextValve = !vOpen;
            opts.Add(new FloatMenuOption((nextValve ? "MilkCum.NhtMenuCatheterOpen" : "MilkCum.NhtMenuCatheterClose").Translate(), () =>
            {
                AccessExecutor.TryDispatchPartControl(actor, target, cLocked, () =>
                {
                    CatheterUtility.TrySetValve(target, nextValve, byKeyholder: true);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }, UnifiedBodyPort.Urethra);
            }));

            if (bag != null)
            {
                BagHangPosition nextHang = hang == BagHangPosition.HighInfuse ? BagHangPosition.LowDrain : BagHangPosition.HighInfuse;
                opts.Add(new FloatMenuOption("MilkCum.NhtMenuCatheterHang".Translate(Comp_Catheter.HangLabel(nextHang)), () =>
                {
                    AccessExecutor.TryDispatchPartControl(actor, target, cLocked, () =>
                    {
                        CatheterUtility.TrySetHang(target, nextHang, byKeyholder: true);
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                    }, UnifiedBodyPort.Urethra);
                }));
            }
        }
    }

    static void AddGenitalOptions(List<FloatMenuOption> opts, Pawn actor, Pawn target, Comp_NanoBodysuit nano)
    {
        if (nano != null && nano.BodyForm != NanoBodyForm.None)
        {
            if (nano.IsHololocked)
            {
                string lockLab = (nano.GenitalsLocked ? "MilkCum.NhtMenuUnlockPart" : "MilkCum.NhtMenuLockPart").Translate("MilkCum.FluidAccessFuncGenitals".Translate());
                opts.Add(new FloatMenuOption(lockLab, () =>
                {
                    AccessExecutor.TryDispatchPartControl(actor, target, nano.GenitalsLocked, () =>
                    {
                        nano.SetGenitalsLocked(!nano.GenitalsLocked);
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                    }, UnifiedBodyPort.Genitals);
                }));
            }
            if (nano.HasOpeningCapability(NanoOpeningFlags.Genitals))
            {
                bool nextOpen = !nano.OpenGenitals;
                opts.Add(new FloatMenuOption((nextOpen ? "MilkCum.NhtMenuOpenGenitals" : "MilkCum.NhtMenuCloseGenitals").Translate(), () =>
                {
                    AccessExecutor.TryDispatchPartControl(actor, target, nano.GenitalsLocked, () =>
                    {
                        nano.SetOpening(genitals: nextOpen, byKeyholder: true, actor: actor);
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                    }, UnifiedBodyPort.Genitals);
                }));
            }
            NanoPumpMode nextMode = NextPumpMode(nano.GenitalPumpMode);
            opts.Add(new FloatMenuOption("MilkCum.NhtMenuCycleGenitalPump".Translate(PumpModeLabel(nextMode)), () =>
            {
                AccessExecutor.TryDispatchPartControl(actor, target, nano.GenitalsLocked, () =>
                {
                    nano.SetGenitalPumpMode(nextMode, byKeyholder: true);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }, UnifiedBodyPort.Genitals);
            }));
            if (!nano.OpenGenitals && nano.HasPlugCapability(NanoPlugFlags.Vagina))
            {
                bool nextPlug = !nano.VaginalPlugWorn;
                opts.Add(new FloatMenuOption((nextPlug ? "MilkCum.UiVaginalPlugWear" : "MilkCum.UiVaginalPlugRemove").Translate(), () =>
                {
                    AccessExecutor.TryDispatchPartControl(actor, target, nano.GenitalsLocked, () =>
                    {
                        nano.SetVaginalPlugWorn(nextPlug, byKeyholder: true);
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                    }, UnifiedBodyPort.Vagina);
                }));
            }
        }

        if (RJWSexPartExtensions.HasAnyFertilityTogglePart(target))
        {
            opts.Add(new FloatMenuOption("MilkCum.UiFertilityToggleTip".Translate(), () =>
            {
                RJWSexPartExtensions.CycleFertilityToggle(target);
                Window_ProducerRestrictions.NotifyStateChanged(target);
            }));
        }

        Apparel cage = FindWornCage(target);
        Comp_ChastityCageSize sizeComp = cage?.TryGetComp<Comp_ChastityCageSize>();
        if (sizeComp != null && (!Comp_LockableApparel.IsLockedApparel(cage) || Comp_ChastityCageSize.AnyAccessibleKey(cage, actor)))
        {
            opts.Add(new FloatMenuOption("MilkCum.ChastityCage.SizeGizmo".Translate(Comp_ChastityCageSize.SizeLabel(sizeComp.Size)), () =>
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
    }

    static void AddAnusOptions(List<FloatMenuOption> opts, Pawn actor, Pawn target, Comp_NanoBodysuit nano)
    {
        if (nano != null && nano.BodyForm != NanoBodyForm.None)
        {
            if (nano.IsHololocked)
            {
                string lockLab = (nano.AnusLocked ? "MilkCum.NhtMenuUnlockPart" : "MilkCum.NhtMenuLockPart").Translate("MilkCum.FluidAccessFuncAnus".Translate());
                opts.Add(new FloatMenuOption(lockLab, () =>
                {
                    AccessExecutor.TryDispatchPartControl(actor, target, nano.AnusLocked, () =>
                    {
                        nano.SetAnusLocked(!nano.AnusLocked);
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                    }, UnifiedBodyPort.Anus);
                }));
            }
            if (nano.HasOpeningCapability(NanoOpeningFlags.Anus))
            {
                bool nextOpen = !nano.OpenAnus;
                opts.Add(new FloatMenuOption((nextOpen ? "MilkCum.NhtMenuOpenAnus" : "MilkCum.NhtMenuCloseAnus").Translate(), () =>
                {
                    AccessExecutor.TryDispatchPartControl(actor, target, nano.AnusLocked, () =>
                    {
                        nano.SetOpening(anus: nextOpen, byKeyholder: true, actor: actor);
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                    }, UnifiedBodyPort.Anus);
                }));
            }
        }
    }

    static void AddHeadOptions(List<FloatMenuOption> opts, Pawn actor, Pawn target, Comp_NanoBodysuit nano)
    {
        if (nano == null) return;
        if (nano.HasOpeningCapability(NanoOpeningFlags.Head))
        {
            bool nextOpen = !nano.OpenMouth;
            opts.Add(new FloatMenuOption((nextOpen ? "MilkCum.NhtMenuOpenMouth" : "MilkCum.NhtMenuCloseMouth").Translate(), () =>
            {
                AccessExecutor.TryDispatchPartControl(actor, target, nano.HoodLocked, () =>
                {
                    nano.SetOpenMouth(nextOpen, byKeyholder: true);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }, UnifiedBodyPort.Head);
            }));
        }
        NanoHoodForm nextH = NextHoodForm(nano.HoodForm);
        opts.Add(new FloatMenuOption("MilkCum.NhtMenuCycleHoodForm".Translate(Comp_NanoBodysuit.HoodLabel(nextH)), () =>
        {
            AccessExecutor.TryDispatchPartControl(actor, target, nano.HoodLocked, () =>
            {
                nano.SetHoodForm(nextH, false, true);
                Window_ProducerRestrictions.NotifyStateChanged(target);
            }, UnifiedBodyPort.Head);
        }));
        if (nano.HoodForm != NanoHoodForm.None)
        {
            NanoVisualStyle nextS = NextStyle(nano.HoodStyle);
            opts.Add(new FloatMenuOption("MilkCum.NhtMenuCycleHoodStyle".Translate(Comp_NanoBodysuit.StyleLabel(nextS)), () =>
            {
                AccessExecutor.TryDispatchPartControl(actor, target, nano.HoodLocked, () =>
                {
                    nano.SetHoodStyle(nextS, true);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }, UnifiedBodyPort.Head);
            }));
        }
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

    static NanoPumpMode NextPumpMode(NanoPumpMode current) => current switch
    {
        NanoPumpMode.Off => NanoPumpMode.Basic,
        NanoPumpMode.Basic => NanoPumpMode.Forced,
        _ => NanoPumpMode.Off
    };

    static string PumpModeLabel(NanoPumpMode mode) => mode switch
    {
        NanoPumpMode.Off => "MilkCum.NhtPumpModeOff".Translate(),
        NanoPumpMode.Basic => "MilkCum.NhtPumpModeGentle".Translate(),
        _ => "MilkCum.NhtPumpModeForce".Translate()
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

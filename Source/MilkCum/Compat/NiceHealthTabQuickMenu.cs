using System.Collections.Generic;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Fluids;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Permissions;
using MilkCum.UI;
using rjw;
using Verse;

namespace MilkCum.Compat;

/// <summary>Nice Health Tab 纸娃娃右键轻量快捷控制菜单（全部经由 AccessExecutor.TryDispatchPartControl，不干预左键原生手术）。</summary>
internal static class NiceHealthTabQuickMenu
{
    public static void OpenForPort(Pawn target, UnifiedBodyPort port)
    {
        if (target == null || target.Destroyed || !target.RaceProps.Humanlike) return;
        Pawn actor = (Find.Selector?.SingleSelectedThing as Pawn) ?? target;
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(target);
        var opts = new List<FloatMenuOption>(8);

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
            "MilkCum.NhtMenuOpenOverview".Translate(),
            () => Window_ProducerRestrictions.OpenFocused(target, FluidAccessPartFocus.Wear, actor)));

        Find.WindowStack?.Add(new FloatMenu(opts));
    }

    static void AddBreastOptions(List<FloatMenuOption> opts, Pawn actor, Pawn target, Comp_NanoBodysuit nano)
    {
        if (nano != null && nano.BodyForm != NanoBodyForm.None && nano.HasOpeningCapability(NanoOpeningFlags.Breasts))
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

            NanoPumpMode nextMode = NextPumpMode(nano.BreastPumpMode);
            string pumpLabel = "MilkCum.NhtMenuCycleBreastPump".Translate(PumpModeLabel(nextMode));
            opts.Add(new FloatMenuOption(pumpLabel, () =>
            {
                AccessExecutor.TryDispatchPartControl(actor, target, nano.BreastsLocked, () =>
                {
                    nano.SetBreastPumpMode(nextMode, byKeyholder: true);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }, UnifiedBodyPort.Breasts);
            }));
        }

        opts.Add(new FloatMenuOption(
            "MilkCum.NhtMenuOpenPanelBreasts".Translate(),
            () => Window_ProducerRestrictions.OpenFocused(target, FluidAccessPartFocus.Breasts, actor)));
    }

    static void AddUrethraOptions(List<FloatMenuOption> opts, Pawn actor, Pawn target, Comp_NanoBodysuit nano)
    {
        if (nano != null && nano.BodyForm != NanoBodyForm.None && nano.HasOpeningCapability(NanoOpeningFlags.Urethra))
        {
            bool nextOpen = !nano.OpenUrethra;
            string openLabel = (nextOpen ? "MilkCum.NhtMenuOpenUrethra" : "MilkCum.NhtMenuCloseUrethra").Translate();
            opts.Add(new FloatMenuOption(openLabel, () =>
            {
                AccessExecutor.TryDispatchPartControl(actor, target, nano.UrethraLocked, () =>
                {
                    nano.SetOpening(urethra: nextOpen, byKeyholder: true, actor: actor);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }, UnifiedBodyPort.Urethra);
            }));
        }

        if (CatheterUtility.TryGetActiveCatheter(target, out bool vOpen, out bool cLocked, out Thing bag, out BagHangPosition hang))
        {
            bool nextValve = !vOpen;
            string vLabel = (nextValve ? "MilkCum.NhtMenuCatheterOpen" : "MilkCum.NhtMenuCatheterClose").Translate();
            opts.Add(new FloatMenuOption(vLabel, () =>
            {
                AccessExecutor.TryDispatchPartControl(actor, target, cLocked, () =>
                {
                    CatheterUtility.TrySetValve(target, nextValve, byKeyholder: true);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }, UnifiedBodyPort.Urethra);
            }));

            if (bag != null)
            {
                BagHangPosition nextHang = hang == BagHangPosition.HighInfuse
                    ? BagHangPosition.LowDrain
                    : BagHangPosition.HighInfuse;
                string hLabel = "MilkCum.NhtMenuCatheterHang".Translate(Comp_Catheter.HangLabel(nextHang));
                opts.Add(new FloatMenuOption(hLabel, () =>
                {
                    AccessExecutor.TryDispatchPartControl(actor, target, cLocked, () =>
                    {
                        CatheterUtility.TrySetHang(target, nextHang, byKeyholder: true);
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                    }, UnifiedBodyPort.Urethra);
                }));
            }
        }

        opts.Add(new FloatMenuOption(
            "MilkCum.NhtMenuOpenPanelBladder".Translate(),
            () => Window_ProducerRestrictions.OpenFocused(target, FluidAccessPartFocus.Bladder, actor)));
    }

    static void AddGenitalOptions(List<FloatMenuOption> opts, Pawn actor, Pawn target, Comp_NanoBodysuit nano)
    {
        if (nano != null && nano.BodyForm != NanoBodyForm.None && nano.HasOpeningCapability(NanoOpeningFlags.Genitals))
        {
            bool nextOpen = !nano.OpenGenitals;
            string openLabel = (nextOpen ? "MilkCum.NhtMenuOpenGenitals" : "MilkCum.NhtMenuCloseGenitals").Translate();
            opts.Add(new FloatMenuOption(openLabel, () =>
            {
                AccessExecutor.TryDispatchPartControl(actor, target, nano.GenitalsLocked, () =>
                {
                    nano.SetOpening(genitals: nextOpen, byKeyholder: true, actor: actor);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }, UnifiedBodyPort.Genitals);
            }));

            NanoPumpMode nextMode = NextPumpMode(nano.GenitalPumpMode);
            string pumpLabel = "MilkCum.NhtMenuCycleGenitalPump".Translate(PumpModeLabel(nextMode));
            opts.Add(new FloatMenuOption(pumpLabel, () =>
            {
                AccessExecutor.TryDispatchPartControl(actor, target, nano.GenitalsLocked, () =>
                {
                    nano.SetGenitalPumpMode(nextMode, byKeyholder: true);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }, UnifiedBodyPort.Genitals);
            }));
        }

        bool hasPenis = false;
        try { hasPenis = Genital_Helper.has_penis_fertile(target) || Genital_Helper.has_penis_infertile(target); }
        catch { /* ignore */ }
        FluidAccessPartFocus focus = hasPenis ? FluidAccessPartFocus.GenitalsSemen : FluidAccessPartFocus.GenitalsVagina;
        opts.Add(new FloatMenuOption(
            "MilkCum.NhtMenuOpenPanelGenitals".Translate(),
            () => Window_ProducerRestrictions.OpenFocused(target, focus, actor)));
    }

    static void AddAnusOptions(List<FloatMenuOption> opts, Pawn actor, Pawn target, Comp_NanoBodysuit nano)
    {
        if (nano != null && nano.BodyForm != NanoBodyForm.None && nano.HasOpeningCapability(NanoOpeningFlags.Anus))
        {
            bool nextOpen = !nano.OpenAnus;
            string openLabel = (nextOpen ? "MilkCum.NhtMenuOpenAnus" : "MilkCum.NhtMenuCloseAnus").Translate();
            opts.Add(new FloatMenuOption(openLabel, () =>
            {
                AccessExecutor.TryDispatchPartControl(actor, target, nano.AnusLocked, () =>
                {
                    nano.SetOpening(anus: nextOpen, byKeyholder: true, actor: actor);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }, UnifiedBodyPort.Anus);
            }));
        }

        opts.Add(new FloatMenuOption(
            "MilkCum.NhtMenuOpenPanelAnus".Translate(),
            () => Window_ProducerRestrictions.OpenFocused(target, FluidAccessPartFocus.Anus, actor)));
    }

    static void AddHeadOptions(List<FloatMenuOption> opts, Pawn actor, Pawn target, Comp_NanoBodysuit nano)
    {
        if (nano != null && nano.HasOpeningCapability(NanoOpeningFlags.Head))
        {
            bool nextOpen = !nano.OpenMouth;
            string openLabel = (nextOpen ? "MilkCum.NhtMenuOpenMouth" : "MilkCum.NhtMenuCloseMouth").Translate();
            opts.Add(new FloatMenuOption(openLabel, () =>
            {
                AccessExecutor.TryDispatchPartControl(actor, target, nano.HoodLocked, () =>
                {
                    nano.SetOpenMouth(nextOpen, byKeyholder: true);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }, UnifiedBodyPort.Head);
            }));
        }

        opts.Add(new FloatMenuOption(
            "MilkCum.NhtMenuOpenPanelHead".Translate(),
            () => Window_ProducerRestrictions.OpenFocused(target, FluidAccessPartFocus.Head, actor)));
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
}

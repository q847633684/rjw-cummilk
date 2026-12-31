using System.Collections.Generic;
using BodyFluid.Bond;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Gear;
using BodyFluid.Lactation;
using BodyFluid.RJW;
using BodyFluid.UI;
using RimWorld;
using Verse;

namespace BodyFluid.Compat;

/// <summary>
/// X-Ray 2.0 与 Nice Health Tab 部位右键快捷菜单：
/// - 纳米衣开口/形态/外观、内置与外置泵开关与挡位、塞具、导尿管阀与无菌袋挂卸已全部收口至地图右键 FloatMenuOptionProvider_NanoControl；
/// - 此处仅保留生理护理、导尿管互连流向、经期子宫护理、同胞契约与 X-Ray 快捷入口。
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

    public static void OpenForPort(Pawn target, UnifiedBodyPort port, Pawn explicitActor = null, bool fromXRay = false)
    {
        Pawn actor = explicitActor ?? Find.Selector?.SingleSelectedThing as Pawn;
        if (target == null || target.Destroyed || !target.RaceProps.Humanlike) return;
        var opts = new List<FloatMenuOption>(8);

        if (BodyPortResolver.IsPortLockedForActor(target, port, actor))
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
            AddBreastOptions(opts, target);
        else if (port == UnifiedBodyPort.Urethra)
            AddUrethraOptions(opts, target);
        else if ((port & UnifiedBodyPort.Genitals) != 0)
            AddGenitalOptions(opts, target);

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
        Pawn actor = explicitActor ?? Find.Selector?.SingleSelectedThing as Pawn;
        if (target == null || target.Destroyed || !target.RaceProps.Humanlike) return;
        var opts = new List<FloatMenuOption>(10);

        float overallAssim = FluidInfusionUtility.GetOverallAssimilation(target);
        if (overallAssim > 0.01f)
        {
            opts.Add(new FloatMenuOption(
                "BodyFluid.FluidAccessWearColAssim".Translate() + ": " + overallAssim.ToStringPercent(),
                null));
        }

        TryAddPortOverviewEntry(opts, target, actor, UnifiedBodyPort.Breasts, "BodyFluid.FluidAccessFuncBreasts", fromXRay);
        TryAddPortOverviewEntry(opts, target, actor, UnifiedBodyPort.Urethra, "BodyFluid.FluidAccessFuncBladder", fromXRay);
        TryAddPortOverviewEntry(opts, target, actor, UnifiedBodyPort.Genitals, "BodyFluid.FluidAccessFuncGenitals", fromXRay);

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

    static void TryAddPortOverviewEntry(List<FloatMenuOption> opts, Pawn target, Pawn actor, UnifiedBodyPort port, string labelKey, bool fromXRay)
    {
        if (!HasAnyControlsForPort(target, actor, port)) return;
        opts.Add(new FloatMenuOption("▸ " + labelKey.Translate(), () => OpenForPort(target, port, actor, fromXRay: fromXRay)));
    }

    static bool HasAnyControlsForPort(Pawn target, Pawn actor, UnifiedBodyPort port)
    {
        if (target == null || target.Destroyed) return false;
        if (BodyPortResolver.IsPortLockedForActor(target, port, actor)) return true;
        var probe = new List<FloatMenuOption>(4);
        if ((port & UnifiedBodyPort.Breasts) != 0)
            AddBreastOptions(probe, target);
        else if (port == UnifiedBodyPort.Urethra)
            AddUrethraOptions(probe, target);
        else if ((port & UnifiedBodyPort.Genitals) != 0)
            AddGenitalOptions(probe, target);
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

    static void AddBreastOptions(List<FloatMenuOption> opts, Pawn target)
    {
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

    static void AddUrethraOptions(List<FloatMenuOption> opts, Pawn target)
    {
        if (!CatheterLinkUtility.TryGetActiveLink(target, out Pawn linkPartner) || linkPartner == null) return;
        var cathOpts = new List<FloatMenuOption>(2);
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
        AddFolder(opts, "BodyFluid.XRayFolderCatheter".Translate(), cathOpts);
    }

    static void AddGenitalOptions(List<FloatMenuOption> opts, Pawn target)
    {
        var gearOpts = new List<FloatMenuOption>(2);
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
}

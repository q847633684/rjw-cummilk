using System;
using System.Collections.Generic;
using MilkCum.Core;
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
    static readonly Dictionary<int, int> _actorOverrideByTargetId = new(16);

    internal static void ClearTransientCaches() => _actorOverrideByTargetId.Clear();

    static Pawn ResolveActor(Pawn target, Pawn explicitActor = null)
    {
        if (target == null) return null;
        if (explicitActor != null && !explicitActor.Dead && !explicitActor.Destroyed)
        {
            _actorOverrideByTargetId[target.thingIDNumber] = explicitActor.thingIDNumber;
            return explicitActor;
        }
        if (_actorOverrideByTargetId.TryGetValue(target.thingIDNumber, out int savedId))
        {
            if (target.thingIDNumber == savedId) return target;
            Map map = target.MapHeld ?? Find.CurrentMap;
            var colonists = map?.mapPawns?.FreeColonists;
            if (colonists != null)
            {
                for (int i = 0; i < colonists.Count; i++)
                {
                    Pawn c = colonists[i];
                    if (c != null && !c.Dead && !c.Destroyed && c.thingIDNumber == savedId)
                        return c;
                }
            }
            _actorOverrideByTargetId.Remove(target.thingIDNumber);
        }
        return (Find.Selector?.SingleSelectedThing as Pawn) ?? target;
    }

    static void AddActorSwitcherOption(List<FloatMenuOption> opts, Pawn target, Pawn currentActor, Action<Pawn> reopen)
    {
        if (target == null || currentActor == null) return;
        bool hasKey = BodyPortResolver.IsAuthorizedKeyholder(currentActor, target, UnifiedBodyPort.All);
        string actorTag = (hasKey ? "🔑 " : "") + currentActor.LabelShort + (currentActor == target ? " (" + "MilkCum.UiSelfTag".Translate() + ")" : "");
        string label = "MilkCum.UiSwitchOperator".Translate() + " " + actorTag;
        opts.Add(new FloatMenuOption(label, () =>
        {
            var candidates = new List<Pawn> { target };
            Map map = target.MapHeld ?? Find.CurrentMap;
            var colonists = map?.mapPawns?.FreeColonists;
            if (colonists != null)
            {
                for (int i = 0; i < colonists.Count; i++)
                {
                    Pawn p = colonists[i];
                    if (p != null && !p.Dead && !p.Destroyed && p != target && !candidates.Contains(p))
                        candidates.Add(p);
                }
            }
            candidates.Sort((a, b) =>
            {
                bool ka = BodyPortResolver.IsAuthorizedKeyholder(a, target, UnifiedBodyPort.All);
                bool kb = BodyPortResolver.IsAuthorizedKeyholder(b, target, UnifiedBodyPort.All);
                if (ka != kb) return ka ? -1 : 1;
                return string.Compare(a.LabelShort, b.LabelShort, StringComparison.Ordinal);
            });
            var sub = new List<FloatMenuOption>(candidates.Count);
            for (int i = 0; i < candidates.Count; i++)
            {
                Pawn cand = candidates[i];
                bool ck = BodyPortResolver.IsAuthorizedKeyholder(cand, target, UnifiedBodyPort.All);
                string cl = (ck ? "🔑 " : "") + cand.LabelShort + (cand == target ? " (" + "MilkCum.UiSelfTag".Translate() + ")" : "");
                sub.Add(new FloatMenuOption(cl, () =>
                {
                    _actorOverrideByTargetId[target.thingIDNumber] = cand.thingIDNumber;
                    reopen(cand);
                }));
            }
            Find.WindowStack?.Add(new FloatMenu(sub));
        }));
    }

    static void DispatchConfigure(Pawn actor, Pawn target, UnifiedBodyPort port, bool requireMasterLockKey, Action applyAction)
    {
        AccessExecutor.TryExecuteConfigure(new AccessRequest
        {
            Actor = actor,
            Target = target,
            TargetPorts = port,
            Intent = AccessIntent.Configure,
            NeedsHands = actor != target,
            RequireMasterLockKey = requireMasterLockKey
        }, applyAction, out _);
    }

    public static void OpenForPort(Pawn target, UnifiedBodyPort port, Pawn explicitActor = null)
    {
        if (target == null || target.Destroyed || !target.RaceProps.Humanlike) return;
        Pawn actor = ResolveActor(target, explicitActor);
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(target);
        var opts = new List<FloatMenuOption>(14);

        AddActorSwitcherOption(opts, target, actor, nextActor => OpenForPort(target, port, nextActor));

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

    public static void OpenOverview(Pawn target, Pawn explicitActor = null)
    {
        if (target == null || target.Destroyed || !target.RaceProps.Humanlike) return;
        Pawn actor = ResolveActor(target, explicitActor);
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(target);
        var opts = new List<FloatMenuOption>(24);

        AddActorSwitcherOption(opts, target, actor, nextActor => OpenOverview(target, nextActor));

        float overallAssim = FluidInfusionUtility.GetOverallAssimilation(target);
        if (overallAssim > 0.01f)
        {
            opts.Add(new FloatMenuOption(
                "MilkCum.FluidAccessWearColAssim".Translate() + ": " + overallAssim.ToStringPercent(),
                null));
        }

        // 5 大部位快捷子菜单入口（装/未装 NHT 均可直达全部部位操作）
        opts.Add(new FloatMenuOption("▸ " + "MilkCum.FluidAccessFuncBreasts".Translate(), () => OpenForPort(target, UnifiedBodyPort.Breasts, actor)));
        opts.Add(new FloatMenuOption("▸ " + "MilkCum.FluidAccessFuncBladder".Translate(), () => OpenForPort(target, UnifiedBodyPort.Urethra, actor)));
        opts.Add(new FloatMenuOption("▸ " + "MilkCum.FluidAccessFuncGenitals".Translate(), () => OpenForPort(target, UnifiedBodyPort.Genitals, actor)));
        opts.Add(new FloatMenuOption("▸ " + "MilkCum.FluidAccessFuncAnus".Translate(), () => OpenForPort(target, UnifiedBodyPort.Anus, actor)));
        opts.Add(new FloatMenuOption("▸ " + "MilkCum.NhtTipMouth".Translate(), () => OpenForPort(target, UnifiedBodyPort.Head, actor)));

        if (nano != null && nano.BodyForm != NanoBodyForm.None)
        {
            bool anyLocked = nano.BreastsLocked || nano.GenitalsLocked || nano.AnusLocked || nano.UrethraLocked || nano.HoodLocked;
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
                DispatchConfigure(actor, target, UnifiedBodyPort.All, nano.IsHololocked, () =>
                {
                    nano.SetBodyForm(nextForm, false, true);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                });
            }));

            NanoVisualStyle nextStyle = NextStyle(nano.BodyStyle);
            opts.Add(new FloatMenuOption("MilkCum.NhtMenuCycleBodyStyle".Translate(Comp_NanoBodysuit.StyleLabel(nextStyle)), () =>
            {
                DispatchConfigure(actor, target, UnifiedBodyPort.All, nano.IsHololocked, () =>
                {
                    nano.SetBodyStyle(nextStyle, true);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                });
            }));

            if (nano.IsHololocked && nano.Suit != null && RjwBondageHelper.HasMatchingPhysicalHolokey(actor, nano.Suit))
            {
                if (BodyPortResolver.IsWearingArmbinder(actor))
                {
                    opts.Add(new FloatMenuOption(
                        "MilkCum.FluidAccessMasterUnlock".Translate() + " (" + "MilkCum.FailArmbinderHolokey".Translate() + ")",
                        null));
                }
                else
                {
                    opts.Add(new FloatMenuOption("MilkCum.FluidAccessMasterUnlock".Translate(), () =>
                    {
                        Action doUnlock = () =>
                        {
                            if (nano.Suit.TryGetComp<Comp_LockableApparel>()?.UnlockAndReturnLock(actor, usedPhysicalKey: null, dropApparel: false, allowNeuralKey: false) == true)
                                Window_ProducerRestrictions.NotifyStateChanged(target);
                        };
                        if (actor == target)
                        {
                            doUnlock();
                        }
                        else if (MilkCum.Milk.Jobs.JobDriver_KeyholderAdjustGear.QueueAction(actor, target, doUnlock))
                        {
                            Messages.Message("MilkCum.FluidAccessQueuedKeyholder".Translate(actor.LabelShort), target, MessageTypeDefOf.NeutralEvent, false);
                        }
                        else
                        {
                            Messages.Message("MilkCum.NanoUnreachable".Translate(), target, MessageTypeDefOf.RejectInput, false);
                        }
                    }));
                }
            }
        }

        AddSterileBagOptions(opts, actor, target, nano);
        AddContractOptions(opts, target);
        opts.Add(new FloatMenuOption("MilkCum.NhtMenuOpenXRay".Translate(), () =>
            Window_AnatomyXRay.Open(target, target.IsLactating() ? AnatomyXRayTab.Mammary : AnatomyXRayTab.Pelvic, actor)));
        opts.Add(new FloatMenuOption("MilkCum.NhtOpenWhitelistBtn".Translate(), () =>
            Window_ProducerRestrictions.OpenFocused(target, FluidAccessPartFocus.All, actor)));

        Find.WindowStack?.Add(new FloatMenu(opts));
    }

    public static void OpenContractMenu(Pawn target, Pawn explicitActor = null)
    {
        if (target == null || target.Destroyed || !target.RaceProps.Humanlike) return;
        Pawn actor = ResolveActor(target, explicitActor);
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
                    DispatchConfigure(actor, target, UnifiedBodyPort.Breasts, requireMasterLockKey: true, () =>
                    {
                        nano.SetBreastsLocked(!nano.BreastsLocked);
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                    });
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
                if (pc.IsLockedPump && pc.AutoPump)
                {
                    bool nextForced = !pc.ForcedMode;
                    opts.Add(new FloatMenuOption((nextForced ? "MilkCum.FluidAccessPumpForced" : "MilkCum.FluidAccessPumpBasic").Translate(), () =>
                    {
                        AccessExecutor.TryDispatchPartControl(actor, target, pc.IsLockedPump, () =>
                        {
                            pc.SetForcedMode(nextForced, byKeyholder: true);
                            Window_ProducerRestrictions.NotifyStateChanged(target);
                        }, UnifiedBodyPort.Breasts);
                    }));
                }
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
        Apparel pad = FindAbsorbApparel(target, genital: false);
        var absorb = pad?.TryGetComp<Comp_ApparelFluidAbsorb>();
        if (absorb != null && absorb.FillRatio >= 0.75f)
        {
            opts.Add(new FloatMenuOption("MilkCum.AbsorbSwapPad".Translate(), () =>
            {
                AccessExecutor.TryDispatchPartControl(actor, target, BodyPortResolver.IsPortLocked(target, UnifiedBodyPort.Breasts), () =>
                {
                    absorb.ClearStored();
                    RealisticOverflowWetHelper.OnPadSwap(target);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }, UnifiedBodyPort.Breasts);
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
                    DispatchConfigure(actor, target, UnifiedBodyPort.Urethra, requireMasterLockKey: true, () =>
                    {
                        nano.SetUrethraLocked(!nano.UrethraLocked);
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                    });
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

        if (CatheterLinkUtility.TryGetActiveLink(target, out Pawn linkPartner) && linkPartner != null)
        {
            bool cathLocked = BodyPortResolver.IsCatheterLocked(target);
            string fLab = CatheterLinkUtility.FlowModeLabel(target, linkPartner);
            opts.Add(new FloatMenuOption(fLab, () =>
            {
                AccessExecutor.TryDispatchPartControl(actor, target, cathLocked, () =>
                {
                    CatheterLinkUtility.CycleFlowMode(target, linkPartner);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }, UnifiedBodyPort.Urethra);
            }));
            bool paused = CatheterLinkUtility.IsAutoLinkPaused(target);
            string lLab = (paused ? "MilkCum.CatheterLinkPaused" : "MilkCum.CatheterLinkToggle").Translate();
            opts.Add(new FloatMenuOption(lLab, () =>
            {
                AccessExecutor.TryDispatchPartControl(actor, target, cathLocked, () =>
                {
                    CatheterLinkUtility.SetAutoLinkPaused(target, !paused);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }, UnifiedBodyPort.Urethra);
            }));
        }

        AddSterileBagOptions(opts, actor, target, nano);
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
                    DispatchConfigure(actor, target, UnifiedBodyPort.Genitals, requireMasterLockKey: true, () =>
                    {
                        nano.SetGenitalsLocked(!nano.GenitalsLocked);
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                    });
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
                    UnifiedBodyPort pumpPort = pc is Comp_PortableVaginaPump ? UnifiedBodyPort.Vagina : UnifiedBodyPort.Penis;
                    string stateLab = (nextOn ? "MilkCum.FluidAccessGenitalPumpOnShort" : "MilkCum.FluidAccessGenitalPumpOffShort").Translate();
                    opts.Add(new FloatMenuOption($"{ap.LabelCap}: {stateLab}", () =>
                    {
                        AccessExecutor.TryDispatchPartControl(actor, target, pc.IsLockedPump, () =>
                        {
                            pc.SetAutoPump(nextOn, byKeyholder: true);
                            Window_ProducerRestrictions.NotifyStateChanged(target);
                        }, pumpPort);
                    }));
                    if (pc.IsLockedPump && pc.AutoPump)
                    {
                        bool nextForced = !pc.ForcedMode;
                        string modeLab = (nextForced ? "MilkCum.FluidAccessPumpForced" : "MilkCum.FluidAccessPumpBasic").Translate();
                        opts.Add(new FloatMenuOption($"{ap.LabelCap}: {modeLab}", () =>
                        {
                            AccessExecutor.TryDispatchPartControl(actor, target, pc.IsLockedPump, () =>
                            {
                                pc.SetForcedMode(nextForced, byKeyholder: true);
                                Window_ProducerRestrictions.NotifyStateChanged(target);
                            }, pumpPort);
                        }));
                    }
                }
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

        Apparel underwear = FindAbsorbApparel(target, genital: true);
        var uAbsorb = underwear?.TryGetComp<Comp_ApparelFluidAbsorb>();
        if (uAbsorb != null && uAbsorb.FillRatio >= 0.75f)
        {
            opts.Add(new FloatMenuOption("MilkCum.AbsorbSwapUnderwear".Translate(), () =>
            {
                AccessExecutor.TryDispatchPartControl(actor, target, BodyPortResolver.IsPortLocked(target, UnifiedBodyPort.Genitals), () =>
                {
                    uAbsorb.ClearStored();
                    RealisticOverflowWetHelper.OnPadSwap(target);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }, UnifiedBodyPort.Genitals);
            }));
        }

        Apparel cage = FindWornCage(target);
        Comp_ChastityCageSize sizeComp = cage?.TryGetComp<Comp_ChastityCageSize>();
        if (sizeComp != null && (!Comp_LockableApparel.IsLockedApparel(cage) || Comp_ChastityCageSize.AnyAccessibleKey(cage, actor)))
        {
            opts.Add(new FloatMenuOption("MilkCum.ChastityCage.SizeGizmo".Translate(Comp_ChastityCageSize.SizeLabel(sizeComp.Size)), () =>
            {
                AccessExecutor.TryDispatchPartControl(actor, target, Comp_LockableApparel.IsLockedApparel(cage), () =>
                {
                    ChastityCageSize next = sizeComp.Size switch
                    {
                        ChastityCageSize.Standard => ChastityCageSize.Small,
                        ChastityCageSize.Small => ChastityCageSize.Micro,
                        _ => ChastityCageSize.Standard
                    };
                    sizeComp.SetSize(next);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }, UnifiedBodyPort.Genitals);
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
                    DispatchConfigure(actor, target, UnifiedBodyPort.Anus, requireMasterLockKey: true, () =>
                    {
                        nano.SetAnusLocked(!nano.AnusLocked);
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                    });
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
            if (!nano.OpenAnus && nano.HasPlugCapability(NanoPlugFlags.Anus) && NanoBodysuitUtility.PluggedDef != null)
            {
                bool nextPlug = !nano.PlugWorn;
                string plugLab = (nano.PlugWorn ? "MilkCum.NanoPlugRemoveBtn" : "MilkCum.NanoPlugWearBtn").Translate();
                opts.Add(new FloatMenuOption(plugLab, () =>
                {
                    AccessExecutor.TryDispatchPartControl(actor, target, nano.AnusLocked, () =>
                    {
                        nano.SetPlugWorn(nextPlug, byKeyholder: true);
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                    }, UnifiedBodyPort.Anus);
                }));
            }
        }
    }

    static void AddSterileBagOptions(List<FloatMenuOption> opts, Pawn actor, Pawn target, Comp_NanoBodysuit nano)
    {
        bool hung = HasSterileBagHung(target, nano, out Thing bag);
        if (!hung)
        {
            bool allowAttach = GameComponent_AnalSterileBag.HasInterface(target)
                || CatheterUtility.TryGetActiveCatheter(target, out _, out _, out _, out _)
                || Comp_PortableBreastPump.GetWornBreastPump(target) != null
                || Comp_PortableGenitalPumpBase.GetWornGenitalPump(target, lockedOnly: false) != null
                || (nano != null && nano.BodyForm != NanoBodyForm.None);
            if (!allowAttach) return;
            opts.Add(new FloatMenuOption(
                "MilkCum.PumpExtSterileBag".Translate() + ": " + "MilkCum.FluidAccessBagHangShort".Translate(),
                () =>
                {
                    AccessExecutor.TryDispatchPartControl(actor, target, false, () =>
                    {
                        Thing empty = FindEmptySterileBag(target, actor);
                        if (empty == null)
                        {
                            Messages.Message("MilkCum.SterileBagNoneAvailable".Translate(), target, MessageTypeDefOf.RejectInput, false);
                            return;
                        }
                        if (!CatheterUtility.TryAttachBag(target, empty, byKeyholder: true, out string fail))
                            Messages.Message(fail ?? "MilkCum.SterileBagNeedCatheter".Translate(), target, MessageTypeDefOf.RejectInput, false);
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                    }, UnifiedBodyPort.Urethra);
                }));
            return;
        }

        Comp_SterileBag bagComp = bag?.TryGetComp<Comp_SterileBag>();
        string capText = bagComp == null ? "-" : "MilkCum.FluidAccessBagCapacity".Translate(bagComp.Amount.ToString("0.##"), bagComp.Capacity.ToString("0.##")).ToString();
        Thing emptySwap = FindEmptySterileBag(target, actor);
        if (emptySwap != null)
        {
            opts.Add(new FloatMenuOption(
                "MilkCum.PumpExtSterileBag".Translate() + ": " + "MilkCum.FluidAccessBagSwapEmpty".Translate() + $" ({capText})",
                () =>
                {
                    AccessExecutor.TryDispatchPartControl(actor, target, false, () =>
                    {
                        Thing fresh = FindEmptySterileBag(target, actor);
                        if (fresh == null)
                        {
                            Messages.Message("MilkCum.SterileBagNoneAvailable".Translate(), target, MessageTypeDefOf.RejectInput, false);
                            return;
                        }
                        Thing detached = CatheterUtility.TryDetachBag(target, byKeyholder: true);
                        if (detached == null && nano?.AttachedSterileBag != null)
                            detached = nano.DetachSterileBag();
                        if (detached != null)
                            CatheterUtility.MoveBagToWearerInventory(target, detached, dropNearIfFull: true);
                        if (!CatheterUtility.TryAttachBag(target, fresh, byKeyholder: true, out string fail))
                            Messages.Message(fail ?? "MilkCum.SterileBagNeedCatheter".Translate(), target, MessageTypeDefOf.RejectInput, false);
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                    }, UnifiedBodyPort.Urethra);
                }));
        }
        opts.Add(new FloatMenuOption(
            "MilkCum.PumpExtSterileBag".Translate() + ": " + "MilkCum.FluidAccessBagDetachShort".Translate() + $" ({capText})",
            () =>
            {
                AccessExecutor.TryDispatchPartControl(actor, target, false, () =>
                {
                    Thing detached = CatheterUtility.TryDetachBag(target, byKeyholder: true);
                    if (detached == null && nano?.AttachedSterileBag != null)
                        detached = nano.DetachSterileBag();
                    if (detached != null)
                        CatheterUtility.MoveBagToWearerInventory(target, detached, dropNearIfFull: true);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                }, UnifiedBodyPort.Urethra);
            }));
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

    static void AddHeadOptions(List<FloatMenuOption> opts, Pawn actor, Pawn target, Comp_NanoBodysuit nano)
    {
        if (nano == null) return;
        if (nano.IsHololocked)
        {
            string lockLab = (nano.HoodLocked ? "MilkCum.NhtMenuUnlockPart" : "MilkCum.NhtMenuLockPart").Translate("MilkCum.FluidAccessLockNameHood".Translate());
            opts.Add(new FloatMenuOption(lockLab, () =>
            {
                DispatchConfigure(actor, target, UnifiedBodyPort.Head, requireMasterLockKey: true, () =>
                {
                    nano.SetHoodLocked(!nano.HoodLocked);
                    Window_ProducerRestrictions.NotifyStateChanged(target);
                });
            }));
        }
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

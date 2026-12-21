using System;
using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Jobs;
using MilkCum.RJW;
using RimWorld;
using rjw;
using Verse;
using Verse.AI;

namespace MilkCum.UI;

/// <summary>
/// 原版 FloatMenu 纳米衣与上锁便携泵统一控制菜单。
/// 唯一权限源：RjwBondageHelper.HasMatchingHolokey；
/// 未 100% 同化走近 1.5 秒读条，100% 同化 + 产主脑内密钥即时远程。
/// </summary>
public static class NanoWardrobeMenu
{
    public static void OpenRootMenu(Pawn actor, Pawn target, Comp_NanoBodysuit comp, bool isRemote)
    {
        if (target == null || comp?.Suit == null || target.Dead) return;

        string curBody = $"{Comp_NanoBodysuit.BodyLabel(comp.BodyForm)} · {Comp_NanoBodysuit.StyleLabel(comp.BodyStyle)}";
        string curHood = $"{Comp_NanoBodysuit.HoodLabel(comp.HoodForm)} · {Comp_NanoBodysuit.StyleLabel(comp.HoodStyle)}";

        var opts = new List<FloatMenuOption>
        {
            new FloatMenuOption("MilkCum.NanoMenuBody".Translate(curBody), () => OpenBodyMenu(actor, target, comp, isRemote)),
            new FloatMenuOption("MilkCum.NanoMenuHood".Translate(curHood), () => OpenHoodMenu(actor, target, comp, isRemote)),
        };

        if (comp.BodyForm != NanoBodyForm.None)
        {
            if (HasBreasts(target))
                opts.Add(new FloatMenuOption("MilkCum.NanoMenuBreasts".Translate(), () => OpenBreastsMenu(actor, target, comp, isRemote)));

            bool hasPenis = HasPenis(target);
            bool hasVagina = HasVagina(target);
            if (hasPenis || hasVagina)
                opts.Add(new FloatMenuOption("MilkCum.NanoMenuGenitals".Translate(), () => OpenGenitalsMenu(actor, target, comp, isRemote, hasPenis, hasVagina)));

            if (NanoBodysuitUtility.PluggedDef != null)
            {
                string plugLabel = comp.PlugWorn
                    ? "MilkCum.NanoPlugRemoveBtn".Translate()
                    : "MilkCum.NanoPlugWearBtn".Translate();
                opts.Add(new FloatMenuOption(plugLabel, () => Dispatch(actor, target, isRemote,
                    () => comp.SetPlugWorn(!comp.PlugWorn, byKeyholder: true))));
            }

            if (comp.HasBuiltInCatheter)
                opts.Add(new FloatMenuOption("MilkCum.NanoMenuUrethra".Translate(), () => OpenUrethraMenu(actor, target, comp, isRemote)));
        }

        if (isRemote && actor != target && MilkCumDefOf.MilkCum_RemoteLatexStandby != null)
        {
            bool standbyNow = target.health?.hediffSet?.HasHediff(MilkCumDefOf.MilkCum_RemoteLatexStandby) == true;
            string standbyState = standbyNow ? "MilkCum.NanoStateOn".Translate() : "MilkCum.NanoStateOff".Translate();
            opts.Add(new FloatMenuOption("MilkCum.NanoRemoteStandbyToggle".Translate(standbyState), () =>
            {
                LatexCommonUtil.SetHediff(target, MilkCumDefOf.MilkCum_RemoteLatexStandby, !standbyNow);
                target.Drawer?.renderer?.SetAllGraphicsDirty();
            }));
        }

        Find.WindowStack?.Add(new FloatMenu(opts));
    }

    static void OpenBodyMenu(Pawn actor, Pawn target, Comp_NanoBodysuit comp, bool isRemote)
    {
        var opts = new List<FloatMenuOption>();

        void AddStyle(NanoVisualStyle style)
        {
            string mark = comp.BodyStyle == style ? "✓ " : "";
            opts.Add(new FloatMenuOption(mark + Comp_NanoBodysuit.StyleLabel(style),
                () => Dispatch(actor, target, isRemote, () => comp.SetBodyStyle(style, byKeyholder: true))));
        }

        void AddForm(NanoBodyForm form)
        {
            string mark = comp.BodyForm == form ? "✓ " : "";
            opts.Add(new FloatMenuOption(mark + Comp_NanoBodysuit.BodyLabel(form),
                () => Dispatch(actor, target, isRemote, () => comp.SetBodyForm(form, ai: false, byKeyholder: true))));
        }

        AddStyle(NanoVisualStyle.Invisible);
        AddStyle(NanoVisualStyle.Transparent);
        AddStyle(NanoVisualStyle.Obsidian);
        AddStyle(NanoVisualStyle.Base);

        AddForm(NanoBodyForm.Suit);
        AddForm(NanoBodyForm.Robe);
        AddForm(NanoBodyForm.Harness);
        AddForm(NanoBodyForm.None);

        Find.WindowStack?.Add(new FloatMenu(opts));
    }

    static void OpenHoodMenu(Pawn actor, Pawn target, Comp_NanoBodysuit comp, bool isRemote)
    {
        var opts = new List<FloatMenuOption>();

        void AddStyle(NanoVisualStyle style)
        {
            string mark = comp.HoodStyle == style ? "✓ " : "";
            opts.Add(new FloatMenuOption(mark + Comp_NanoBodysuit.StyleLabel(style),
                () => Dispatch(actor, target, isRemote, () => comp.SetHoodStyle(style, byKeyholder: true))));
        }

        void AddForm(NanoHoodForm form)
        {
            string mark = comp.HoodForm == form ? "✓ " : "";
            opts.Add(new FloatMenuOption(mark + Comp_NanoBodysuit.HoodLabel(form),
                () => Dispatch(actor, target, isRemote, () => comp.SetHoodForm(form, ai: false, byKeyholder: true))));
        }

        AddStyle(NanoVisualStyle.Invisible);
        AddStyle(NanoVisualStyle.Transparent);
        AddStyle(NanoVisualStyle.Obsidian);
        AddStyle(NanoVisualStyle.Base);

        AddForm(NanoHoodForm.Hood);
        AddForm(NanoHoodForm.Cat);
        AddForm(NanoHoodForm.Glory);
        AddForm(NanoHoodForm.None);

        if (!comp.IsHololocked)
        {
            AddDisabledPartLockOption(opts, FormatLockToggle("MilkCum.NanoHoodLock".Translate(), comp.HoodLocked));
        }
        else
        {
            string lockLabel = FormatLockToggle("MilkCum.NanoHoodLock".Translate(), comp.HoodLocked);
            opts.Add(new FloatMenuOption(lockLabel,
                () => Dispatch(actor, target, isRemote, () => comp.SetHoodLocked(!comp.HoodLocked))));
        }

        Find.WindowStack?.Add(new FloatMenu(opts));
    }

    static void OpenUrethraMenu(Pawn actor, Pawn target, Comp_NanoBodysuit comp, bool isRemote)
    {
        var opts = new List<FloatMenuOption>();
        if (!comp.IsHololocked)
        {
            AddDisabledPartLockOption(opts, FormatLockToggle("MilkCum.NanoUrethraLock".Translate(), comp.UrethraLocked));
        }
        else
        {
            string lockLabel = FormatLockToggle("MilkCum.NanoUrethraLock".Translate(), comp.UrethraLocked);
            opts.Add(new FloatMenuOption(lockLabel,
                () => Dispatch(actor, target, isRemote, () => comp.SetUrethraLocked(!comp.UrethraLocked))));
        }
        if (comp.HasBuiltInCatheter)
        {
            string valve = comp.CatheterValveOpen
                ? "MilkCum.CatheterValveOpenLabel".Translate()
                : "MilkCum.CatheterValveClosedLabel".Translate();
            opts.Add(new FloatMenuOption(valve,
                () => Dispatch(actor, target, isRemote,
                    () => comp.SetCatheterValveOpen(!comp.CatheterValveOpen, byKeyholder: true))));

            string hang = MilkCum.Milk.Fluids.Comp_Catheter.HangLabel(comp.CatheterHangPos);
            opts.Add(new FloatMenuOption(hang, () => Dispatch(actor, target, isRemote, () =>
            {
                var next = comp.CatheterHangPos switch
                {
                    MilkCum.Milk.Fluids.BagHangPosition.None => MilkCum.Milk.Fluids.BagHangPosition.LowDrain,
                    MilkCum.Milk.Fluids.BagHangPosition.LowDrain => MilkCum.Milk.Fluids.BagHangPosition.HighInfuse,
                    _ => MilkCum.Milk.Fluids.BagHangPosition.None,
                };
                comp.SetCatheterHangPos(next, byKeyholder: true);
            })));
        }
        Find.WindowStack?.Add(new FloatMenu(opts));
    }

    static void OpenBreastsMenu(Pawn actor, Pawn target, Comp_NanoBodysuit comp, bool isRemote)
    {
        var opts = new List<FloatMenuOption>();

        if (!comp.IsHololocked)
        {
            AddDisabledPartLockOption(opts, FormatLockToggle("MilkCum.NanoBreastsLock".Translate(), comp.BreastsLocked));
        }
        else
        {
            string lockLabel = FormatLockToggle("MilkCum.NanoBreastsLock".Translate(), comp.BreastsLocked);
            opts.Add(new FloatMenuOption(lockLabel,
                () => Dispatch(actor, target, isRemote, () => comp.SetBreastsLocked(!comp.BreastsLocked))));
        }

        string openLabel = comp.OpenBreasts
            ? "MilkCum.NanoOpeningToClose".Translate()
            : "MilkCum.NanoOpeningToOpen".Translate();
        opts.Add(new FloatMenuOption(openLabel,
            () => Dispatch(actor, target, isRemote, () => comp.SetOpening(breasts: !comp.OpenBreasts, byKeyholder: true))));

        if (!comp.OpenBreasts)
        {
            string modeStr = Comp_NanoBodysuit.PumpModeLabel(comp.BreastPumpMode);
            opts.Add(new FloatMenuOption("MilkCum.NanoMenuBreastPump".Translate(modeStr),
                () => OpenPumpModeMenu(actor, target, isRemote, comp.BreastPumpMode, comp.IsHololocked,
                    mode => comp.SetBreastPumpMode(mode, byKeyholder: true))));
        }

        Find.WindowStack?.Add(new FloatMenu(opts));
    }

    static void OpenGenitalsMenu(Pawn actor, Pawn target, Comp_NanoBodysuit comp, bool isRemote, bool hasPenis, bool hasVagina)
    {
        var opts = new List<FloatMenuOption>();

        if (!comp.IsHololocked)
        {
            AddDisabledPartLockOption(opts, FormatLockToggle("MilkCum.NanoGenitalsLock".Translate(), comp.GenitalsLocked));
        }
        else
        {
            string lockLabel = FormatLockToggle("MilkCum.NanoGenitalsLock".Translate(), comp.GenitalsLocked);
            opts.Add(new FloatMenuOption(lockLabel,
                () => Dispatch(actor, target, isRemote, () => comp.SetGenitalsLocked(!comp.GenitalsLocked))));
        }

        string openLabel = comp.OpenGenitals
            ? "MilkCum.NanoOpeningToClose".Translate()
            : "MilkCum.NanoOpeningToOpen".Translate();
        opts.Add(new FloatMenuOption(openLabel,
            () => Dispatch(actor, target, isRemote, () => comp.SetOpening(genitals: !comp.OpenGenitals, byKeyholder: true))));

        if (!comp.OpenGenitals)
        {
            string modeStr = Comp_NanoBodysuit.PumpModeLabel(comp.GenitalPumpMode);
            string key = (hasPenis && hasVagina)
                ? "MilkCum.NanoMenuGenitalPump"
                : (hasPenis ? "MilkCum.NanoMenuCumPump" : "MilkCum.NanoMenuVaginaPump");
            opts.Add(new FloatMenuOption(key.Translate(modeStr),
                () => OpenPumpModeMenu(actor, target, isRemote, comp.GenitalPumpMode, comp.IsHololocked,
                    mode => comp.SetGenitalPumpMode(mode, byKeyholder: true))));
        }

        Find.WindowStack?.Add(new FloatMenu(opts));
    }

    public static void OpenStandalonePumpMenu(Pawn actor, Pawn target, Apparel pumpApparel, bool isRemote)
    {
        if (target == null || pumpApparel == null || target.Dead) return;
        Comp_PortableBreastPump breast = pumpApparel.TryGetComp<Comp_PortableBreastPump>();
        Comp_PortableCumPump cum = pumpApparel.TryGetComp<Comp_PortableCumPump>();
        Comp_PortableVaginaPump vag = pumpApparel.TryGetComp<Comp_PortableVaginaPump>();

        NanoPumpMode curMode = NanoPumpMode.Off;
        if (breast != null)
            curMode = !breast.AutoPump ? NanoPumpMode.Off : (breast.ForcedMode ? NanoPumpMode.Forced : NanoPumpMode.Basic);
        else if (cum != null)
            curMode = !cum.AutoPump ? NanoPumpMode.Off : (cum.ForcedMode ? NanoPumpMode.Forced : NanoPumpMode.Basic);
        else if (vag != null)
            curMode = !vag.AutoPump ? NanoPumpMode.Off : (vag.ForcedMode ? NanoPumpMode.Forced : NanoPumpMode.Basic);

        OpenPumpModeMenu(actor, target, isRemote, curMode, allowForced: true, mode =>
        {
            bool on = mode != NanoPumpMode.Off;
            bool forced = mode == NanoPumpMode.Forced;
            if (breast != null)
            {
                breast.SetAutoPump(on);
                breast.SetForcedMode(on && forced);
            }
            if (cum != null)
            {
                cum.SetAutoPump(on);
                cum.SetForcedMode(on && forced);
            }
            if (vag != null)
            {
                vag.SetAutoPump(on);
                vag.SetForcedMode(on && forced);
            }
        });
    }

    static void OpenPumpModeMenu(Pawn actor, Pawn target, bool isRemote, NanoPumpMode current, bool allowForced, Action<NanoPumpMode> apply)
    {
        var opts = new List<FloatMenuOption>();

        void AddMode(NanoPumpMode mode)
        {
            string mark = current == mode ? "✓ " : "";
            opts.Add(new FloatMenuOption(mark + Comp_NanoBodysuit.PumpModeLabel(mode),
                () => Dispatch(actor, target, isRemote, () => apply(mode))));
        }

        AddMode(NanoPumpMode.Off);
        AddMode(NanoPumpMode.Basic);
        if (allowForced)
            AddMode(NanoPumpMode.Forced);

        Find.WindowStack?.Add(new FloatMenu(opts));
    }

    static void Dispatch(Pawn actor, Pawn target, bool isRemote, Action action)
    {
        if (action == null) return;
        if (isRemote || actor == target)
        {
            action();
            return;
        }
        if (!JobDriver_KeyholderAdjustGear.QueueAction(actor, target, action))
            Messages.Message("MilkCum.NanoUnreachable".Translate(), target, MessageTypeDefOf.RejectInput, false);
    }

    /// <summary>总锁未开时部位锁选项仍显示，但置灰禁用并提示需先开启活体衣总锁。</summary>
    static void AddDisabledPartLockOption(List<FloatMenuOption> opts, string label)
    {
        var opt = new FloatMenuOption(label, null)
        {
            Disabled = true,
            tooltip = "MilkCum.PartLockNeedsMasterLock".Translate(),
        };
        opts.Add(opt);
    }

    static string FormatLockToggle(string lockName, bool lockedNow)
        => lockedNow
            ? "MilkCum.NanoLockToggleToUnlock".Translate(lockName)
            : "MilkCum.NanoLockToggleToLock".Translate(lockName);

    static bool HasBreasts(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return false;
        try { return pawn.GetBreastList()?.Count > 0; }
        catch { return false; }
    }

    static bool HasPenis(Pawn pawn)
    {
        if (pawn == null) return false;
        try { return Genital_Helper.has_penis_fertile(pawn) || Genital_Helper.has_penis_infertile(pawn); }
        catch { return false; }
    }

    static bool HasVagina(Pawn pawn)
    {
        if (pawn == null) return false;
        try { return Genital_Helper.has_vagina(pawn); }
        catch { return false; }
    }
}

/// <summary>
/// 选中持钥人 A 右键穿着对应已上锁纳米衣或便携泵的小人 B 时弹出原版控制菜单。
/// </summary>
public class FloatMenuOptionProvider_NanoControl : FloatMenuOptionProvider
{
    protected override bool Drafted => false;
    protected override bool Undrafted => true;
    protected override bool Multiselect => false;
    protected override bool RequiresManipulation => false;
    protected override bool CanSelfTarget => true;
    protected override bool MechanoidCanDo => false;
    public override bool CanTargetDespawned => false;

    public override bool TargetThingValid(Thing thing, FloatMenuContext context)
    {
        // 持钥人右键控制菜单已移除：全部控制都在体液权限弹窗里完成。
        return false;
    }


    public override IEnumerable<FloatMenuOption> GetOptionsFor(Thing clickedThing, FloatMenuContext context)
    {
        Pawn actor = context.FirstSelectedPawn;
        if (actor == null || !actor.IsColonistPlayerControlled) yield break;
        if (clickedThing is not Pawn target || target.Dead || target.apparel?.WornApparel == null) yield break;

        bool isRemote = actor == target || LatexAssimilationSystem.CanProducerRemoteControl(actor, target);
        bool canReach = isRemote || actor.CanReach(target, PathEndMode.Touch, Danger.Some);
        bool remotePrefix = isRemote && actor != target;

        var worn = target.apparel.WornApparel;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (!Comp_LockableApparel.IsLockedApparel(ap)) continue;
            if (!RjwBondageHelper.HasMatchingHolokey(actor, ap)) continue;

            if (NanoBodysuitUtility.IsNanoSuit(ap))
            {
                Comp_NanoBodysuit comp = ap.TryGetComp<Comp_NanoBodysuit>();
                if (comp == null) continue;
                string label = remotePrefix
                    ? "MilkCum.NanoRightClickRemote".Translate(target.LabelShort)
                    : "MilkCum.NanoRightClickControl".Translate(target.LabelShort);
                if (!canReach)
                    yield return new FloatMenuOption(label + " (" + "MilkCum.NanoUnreachable".Translate() + ")", null);
                else
                    yield return new FloatMenuOption(label, () => NanoWardrobeMenu.OpenRootMenu(actor, target, comp, isRemote));
            }
            else if (IsStandalonePortablePump(ap))
            {
                Apparel capPump = ap;
                string label = remotePrefix
                    ? "MilkCum.NanoRightClickRemotePump".Translate(target.LabelShort, capPump.LabelShortCap)
                    : "MilkCum.NanoRightClickPump".Translate(target.LabelShort, capPump.LabelShortCap);
                if (!canReach)
                    yield return new FloatMenuOption(label + " (" + "MilkCum.NanoUnreachable".Translate() + ")", null);
                else
                    yield return new FloatMenuOption(label, () => NanoWardrobeMenu.OpenStandalonePumpMenu(actor, target, capPump, isRemote));
            }
        }
    }

    static bool IsStandalonePortablePump(Apparel ap)
        => ap != null
           && !NanoBodysuitUtility.IsNanoSuit(ap)
           && (ap.TryGetComp<Comp_PortableBreastPump>() != null
               || ap.TryGetComp<Comp_PortableCumPump>() != null
               || ap.TryGetComp<Comp_PortableVaginaPump>() != null);
}

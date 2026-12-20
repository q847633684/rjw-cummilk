using Verse;
using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using MilkCum.UI;
using RimWorld;
using UnityEngine;

namespace MilkCum.Milk.Comps;

public class CompProperties_NanoBodysuit : CompProperties
{
    public CompProperties_NanoBodysuit()
    {
        compClass = typeof(Comp_NanoBodysuit);
    }
}

public class Comp_NanoBodysuit : ThingComp
{
    NanoBodyForm bodyForm = NanoBodyForm.Suit;
    NanoHoodForm hoodForm = NanoHoodForm.None;
    NanoVisualStyle bodyStyle = NanoVisualStyle.Obsidian;
    NanoVisualStyle hoodStyle = NanoVisualStyle.Obsidian;
    bool hoodLocked;
    bool breastsLocked;
    bool genitalsLocked;
    bool openBreasts;
    bool openGenitals;
    bool openAnus;
    NanoPumpMode breastPumpMode = NanoPumpMode.Basic;
    NanoPumpMode genitalPumpMode = NanoPumpMode.Basic;
    NanoHoodForm hoodBeforeNeed = NanoHoodForm.None;
    int lastSwitchTick = -99999;
    int lastBodyNeedTick = -99999;
    int lastMouthNeedTick = -99999;
    bool addedPlug;
    bool bodyOpenedByAi;
    bool hoodOpenedByAi;
    bool aiOpenedBreasts;
    bool aiOpenedGenitals;
    bool aiOpenedAnus;

    CompProperties_NanoBodysuit Props => (CompProperties_NanoBodysuit)props;

    public Apparel Suit => parent as Apparel;
    public bool IsHololocked => Comp_LockableApparel.IsLockedApparel(Suit);

    public NanoBodyForm BodyForm => bodyForm;
    public NanoHoodForm HoodForm => hoodForm;
    public NanoVisualStyle BodyStyle => bodyStyle;
    public NanoVisualStyle HoodStyle => hoodStyle;
    public bool HoodLocked => IsHololocked && hoodLocked;
    public bool BreastsLocked => IsHololocked && breastsLocked;
    public bool GenitalsLocked => IsHololocked && genitalsLocked;
    public bool OpenBreasts => openBreasts;
    public bool OpenGenitals => openGenitals;
    public bool OpenAnus => openAnus;
    public NanoPumpMode BreastPumpMode => breastPumpMode;
    public NanoPumpMode GenitalPumpMode => genitalPumpMode;
    public bool MouthCovered => hoodForm == NanoHoodForm.Hood || hoodForm == NanoHoodForm.Cat;
    public bool EarsCovered => hoodForm != NanoHoodForm.None;
    public bool AddedPlug => addedPlug;
    public bool TransparentMode => bodyStyle == NanoVisualStyle.Transparent;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref bodyForm, "MilkCum.NanoBodyForm", NanoBodyForm.Suit);
        Scribe_Values.Look(ref hoodForm, "MilkCum.NanoHoodForm", NanoHoodForm.None);
        Scribe_Values.Look(ref bodyStyle, "MilkCum.NanoBodyStyle", NanoVisualStyle.Obsidian);
        Scribe_Values.Look(ref hoodStyle, "MilkCum.NanoHoodStyle", NanoVisualStyle.Obsidian);
        Scribe_Values.Look(ref hoodLocked, "MilkCum.NanoHoodLocked", false);
        Scribe_Values.Look(ref breastsLocked, "MilkCum.NanoBreastsLocked", false);
        Scribe_Values.Look(ref genitalsLocked, "MilkCum.NanoGenitalsLocked", false);
        Scribe_Values.Look(ref openBreasts, "MilkCum.NanoOpenBreasts", false);
        Scribe_Values.Look(ref openGenitals, "MilkCum.NanoOpenGenitals", false);
        Scribe_Values.Look(ref openAnus, "MilkCum.NanoOpenAnus", false);
        Scribe_Values.Look(ref breastPumpMode, "MilkCum.NanoBreastPumpMode", NanoPumpMode.Basic);
        Scribe_Values.Look(ref genitalPumpMode, "MilkCum.NanoGenitalPumpMode", NanoPumpMode.Basic);
        Scribe_Values.Look(ref hoodBeforeNeed, "MilkCum.NanoHoodBeforeNeed", NanoHoodForm.None);
        Scribe_Values.Look(ref lastSwitchTick, "MilkCum.NanoLastSwitch", -99999);
        Scribe_Values.Look(ref lastBodyNeedTick, "MilkCum.NanoLastBodyNeed", -99999);
        Scribe_Values.Look(ref lastMouthNeedTick, "MilkCum.NanoLastMouthNeed", -99999);
        Scribe_Values.Look(ref addedPlug, "MilkCum.NanoAddedPlug", false);
        Scribe_Values.Look(ref bodyOpenedByAi, "MilkCum.NanoBodyAi", false);
        Scribe_Values.Look(ref hoodOpenedByAi, "MilkCum.NanoHoodAi", false);
        Scribe_Values.Look(ref aiOpenedBreasts, "MilkCum.NanoAiOpenBreasts", false);
        Scribe_Values.Look(ref aiOpenedGenitals, "MilkCum.NanoAiOpenGenitals", false);
        Scribe_Values.Look(ref aiOpenedAnus, "MilkCum.NanoAiOpenAnus", false);
    }

    public void NotifyEquipped(Pawn pawn)
    {
        SyncEffects(pawn);
        Dirty(pawn);
    }

    public void NotifyUnequipped(Pawn pawn)
    {
        ClearEffects(pawn);
        Dirty(pawn);
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        Pawn pawn = Suit?.Wearer;
        if (pawn == null || pawn.Dead) return;
        TickAi(pawn);
        SyncEffects(pawn);
    }

    public override string CompInspectStringExtra()
    {
        string bodyStr = $"{BodyLabel(bodyForm)} · {StyleLabel(bodyStyle)}";
        string hoodStr = $"{HoodLabel(hoodForm)} · {StyleLabel(hoodStyle)}";
        string s = "MilkCum.NanoSuitInspect".Translate(
            bodyStr,
            hoodStr,
            IsHololocked ? "MilkCum.NanoLocked".Translate() : "MilkCum.NanoUnlocked".Translate(),
            HoodLocked ? "MilkCum.NanoLocked".Translate() : "MilkCum.NanoUnlocked".Translate());

        if (IsHololocked && (breastsLocked || genitalsLocked))
        {
            var lockList = new List<string>(2);
            if (breastsLocked) lockList.Add("MilkCum.NanoBreastsLock".Translate());
            if (genitalsLocked) lockList.Add("MilkCum.NanoGenitalsLock".Translate());
            s += "\n" + string.Join(" · ", lockList);
        }

        if (openBreasts || openGenitals || openAnus)
        {
            var openList = new List<string>(3);
            if (openBreasts) openList.Add("MilkCum.NanoSlitBreasts".Translate());
            if (openGenitals) openList.Add("MilkCum.NanoSlitGenitals".Translate());
            if (openAnus) openList.Add("MilkCum.NanoSlitAnus".Translate());
            s += "\n" + "MilkCum.NanoOpeningsInspect".Translate(string.Join(", ", openList));
        }
        return s;
    }

    /// <summary>未上锁时底栏保留 1 个自控按钮；已上锁一律走持钥人右键菜单。</summary>
    public override IEnumerable<Gizmo> CompGetWornGizmosExtra()
    {
        foreach (Gizmo g in base.CompGetWornGizmosExtra())
            yield return g;

        Pawn wearer = Suit?.Wearer;
        if (wearer == null || !wearer.IsColonistPlayerControlled || IsHololocked) yield break;

        yield return new Command_Action
        {
            defaultLabel = "MilkCum.NanoWardrobeGizmo".Translate(),
            defaultDesc = "MilkCum.NanoWardrobeGizmoDesc".Translate(),
            icon = ContentFinder<Texture2D>.Get("Things/Item/Apparel/MilkCum_NanoBodysuit", reportFailure: false) ?? BaseContent.BadTex,
            action = () => NanoWardrobeMenu.OpenRootMenu(wearer, wearer, this, isRemote: true)
        };
    }

    public bool SetBodyForm(NanoBodyForm form, bool ai, bool byKeyholder = false)
    {
        if (!byKeyholder && IsHololocked) return false;
        if (form == bodyForm)
        {
            if (ai && bodyOpenedByAi)
                lastBodyNeedTick = Find.TickManager?.TicksGame ?? 0;
            if (!ai) Dirty(Suit?.Wearer);
            return true;
        }
        bodyForm = form;
        bodyOpenedByAi = ai && form != NanoBodyForm.Suit;
        if (bodyOpenedByAi)
            lastBodyNeedTick = Find.TickManager?.TicksGame ?? 0;
        MarkSwitched();
        Pawn pawn = Suit?.Wearer;
        SyncEffects(pawn);
        Dirty(pawn);
        return true;
    }

    public bool SetHoodForm(NanoHoodForm form, bool ai, bool byKeyholder = false)
    {
        if (!byKeyholder && HoodLocked) return false;
        bool wasCovered = MouthCovered;
        bool willCover = form == NanoHoodForm.Hood || form == NanoHoodForm.Cat;
        if (!ai)
        {
            hoodBeforeNeed = form;
            hoodOpenedByAi = false;
        }
        else if (wasCovered && !willCover)
        {
            hoodBeforeNeed = hoodForm;
            hoodOpenedByAi = true;
        }
        else if (willCover)
        {
            hoodOpenedByAi = false;
        }
        hoodForm = form;
        if (ai && hoodOpenedByAi)
            lastMouthNeedTick = Find.TickManager?.TicksGame ?? 0;
        MarkSwitched();
        Pawn pawn = Suit?.Wearer;
        SyncEffects(pawn);
        Dirty(pawn);
        return true;
    }

    public bool SetBodyStyle(NanoVisualStyle style, bool byKeyholder = false)
    {
        if (style == bodyStyle) return true;
        if (!byKeyholder && IsHololocked) return false;
        bodyStyle = style;
        Dirty(Suit?.Wearer);
        return true;
    }

    public bool SetHoodStyle(NanoVisualStyle style, bool byKeyholder = false)
    {
        if (style == hoodStyle) return true;
        if (!byKeyholder && HoodLocked) return false;
        hoodStyle = style;
        Dirty(Suit?.Wearer);
        return true;
    }

    public bool SetTransparentMode(bool transparent, bool byKeyholder = false)
    {
        NanoVisualStyle target = transparent ? NanoVisualStyle.Transparent : NanoVisualStyle.Obsidian;
        bool okBody = SetBodyStyle(target, byKeyholder);
        bool okHood = SetHoodStyle(target, byKeyholder);
        return okBody || okHood;
    }

    public bool SetOpening(bool? breasts = null, bool? genitals = null, bool? anus = null, bool ai = false, bool byKeyholder = false)
    {
        bool changed = false;

        if (breasts.HasValue && openBreasts != breasts.Value)
        {
            if (!byKeyholder && BreastsLocked)
            {
                if (ai) breasts = null;
                else return false;
            }
        }
        if (genitals.HasValue && openGenitals != genitals.Value)
        {
            if (!byKeyholder && GenitalsLocked)
            {
                if (ai) genitals = null;
                else return false;
            }
        }
        if (anus.HasValue && openAnus != anus.Value)
        {
            if (!byKeyholder && IsHololocked)
            {
                if (ai) anus = null;
                else return false;
            }
        }

        if (breasts.HasValue && openBreasts != breasts.Value)
        {
            openBreasts = breasts.Value;
            aiOpenedBreasts = ai && breasts.Value;
            if (openBreasts)
                breastPumpMode = NanoPumpMode.Off;
            changed = true;
        }
        if (genitals.HasValue && openGenitals != genitals.Value)
        {
            openGenitals = genitals.Value;
            aiOpenedGenitals = ai && genitals.Value;
            if (openGenitals)
                genitalPumpMode = NanoPumpMode.Off;
            changed = true;
        }
        if (anus.HasValue && openAnus != anus.Value)
        {
            openAnus = anus.Value;
            aiOpenedAnus = ai && anus.Value;
            changed = true;
        }
        if (ai && (aiOpenedBreasts || aiOpenedGenitals || aiOpenedAnus))
            lastBodyNeedTick = Find.TickManager?.TicksGame ?? 0;

        if (changed)
        {
            Pawn pawn = Suit?.Wearer;
            SyncEffects(pawn);
            Dirty(pawn);
        }
        return true;
    }

    public bool SetBreastPumpMode(NanoPumpMode mode, bool byKeyholder = false)
    {
        if (!byKeyholder && BreastsLocked) return false;
        if (mode != NanoPumpMode.Off && openBreasts) return false;
        if (mode == NanoPumpMode.Forced && !IsHololocked)
            mode = NanoPumpMode.Basic;
        if (breastPumpMode == mode) return true;
        breastPumpMode = mode;
        SyncEffects(Suit?.Wearer);
        return true;
    }

    public bool SetGenitalPumpMode(NanoPumpMode mode, bool byKeyholder = false)
    {
        if (!byKeyholder && GenitalsLocked) return false;
        if (mode != NanoPumpMode.Off && openGenitals) return false;
        if (mode == NanoPumpMode.Forced && !IsHololocked)
            mode = NanoPumpMode.Basic;
        if (genitalPumpMode == mode) return true;
        genitalPumpMode = mode;
        SyncEffects(Suit?.Wearer);
        return true;
    }

    public void SetHoodLocked(bool locked) => hoodLocked = locked;
    public void SetBreastsLocked(bool locked) => breastsLocked = locked;
    public void SetGenitalsLocked(bool locked) => genitalsLocked = locked;

    void MarkSwitched()
    {
        lastSwitchTick = Find.TickManager?.TicksGame ?? 0;
    }

    void TickAi(Pawn pawn)
    {
        bool mouthNeed = NanoBodysuitUtility.IsMouthNeedActive(pawn);
        bool bodyNeed = NanoBodysuitUtility.IsBodyNeedActive(pawn);
        int now = Find.TickManager.TicksGame;

        if (mouthNeed)
            lastMouthNeedTick = now;
        else if (hoodOpenedByAi && !HoodLocked
            && now - lastMouthNeedTick >= NanoBodysuitUtility.SwitchCooldownTicks)
        {
            SetHoodForm(hoodBeforeNeed, ai: true);
            hoodOpenedByAi = false;
        }

        if (bodyNeed)
            lastBodyNeedTick = now;
        else if (now - lastBodyNeedTick >= NanoBodysuitUtility.SwitchCooldownTicks)
        {
            if (bodyOpenedByAi && !IsHololocked)
            {
                SetBodyForm(NanoBodyForm.Suit, ai: true);
                bodyOpenedByAi = false;
            }
            if (aiOpenedBreasts || aiOpenedGenitals || aiOpenedAnus)
            {
                SetOpening(
                    breasts: aiOpenedBreasts && !BreastsLocked ? false : (bool?)null,
                    genitals: aiOpenedGenitals && !GenitalsLocked ? false : (bool?)null,
                    anus: aiOpenedAnus && !IsHololocked ? false : (bool?)null,
                    ai: true);
                if (!BreastsLocked) aiOpenedBreasts = false;
                if (!GenitalsLocked) aiOpenedGenitals = false;
                if (!IsHololocked) aiOpenedAnus = false;
            }
        }
    }

    void SyncEffects(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return;
        bool bodyActive = bodyForm != NanoBodyForm.None && Suit?.Wearer == pawn;
        bool wrapped = bodyForm == NanoBodyForm.Suit && Suit?.Wearer == pawn;
        SetHediff(pawn, MilkCumDefOf.MilkCum_NanoSuitWrapped, wrapped);
        SetHediff(pawn, MilkCumDefOf.MilkCum_NanoHoodMouth, Suit?.Wearer == pawn && MouthCovered);
        SetHediff(pawn, MilkCumDefOf.MilkCum_NanoHoodEars, Suit?.Wearer == pawn && EarsCovered);
        SyncPlug(pawn, bodyActive && !openAnus);
        SyncPumps(bodyActive);
    }

    void ClearEffects(Pawn pawn)
    {
        SyncPumps(false);
        if (pawn?.health?.hediffSet == null) return;
        SetHediff(pawn, MilkCumDefOf.MilkCum_NanoSuitWrapped, false);
        SetHediff(pawn, MilkCumDefOf.MilkCum_NanoHoodMouth, false);
        SetHediff(pawn, MilkCumDefOf.MilkCum_NanoHoodEars, false);
        SyncPlug(pawn, false);
    }

    void SyncPumps(bool bodyActive)
    {
        bool runBreast = bodyActive && NanoBodysuitUtility.NanoPumpShouldRun(Suit, breast: true);
        Comp_PortableBreastPump breast = parent.TryGetComp<Comp_PortableBreastPump>();
        if (breast != null)
        {
            breast.SetAutoPump(runBreast);
            breast.SetForcedMode(runBreast && breastPumpMode == NanoPumpMode.Forced);
        }

        bool runGenital = bodyActive && NanoBodysuitUtility.NanoPumpShouldRun(Suit, breast: false);
        Comp_PortableCumPump cum = parent.TryGetComp<Comp_PortableCumPump>();
        if (cum != null)
        {
            cum.SetAutoPump(runGenital);
            cum.SetForcedMode(runGenital && genitalPumpMode == NanoPumpMode.Forced);
        }

        Comp_PortableVaginaPump vag = parent.TryGetComp<Comp_PortableVaginaPump>();
        if (vag != null)
        {
            vag.SetAutoPump(runGenital);
            vag.SetForcedMode(runGenital && genitalPumpMode == NanoPumpMode.Forced);
        }
    }

    void SyncPlug(Pawn pawn, bool shouldPlug)
    {
        HediffDef plugged = NanoBodysuitUtility.PluggedDef;
        if (plugged == null || pawn?.health?.hediffSet == null) return;
        Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(plugged);
        if (shouldPlug)
        {
            if (existing == null)
            {
                pawn.health.AddHediff(plugged);
                addedPlug = true;
            }
        }
        else if (addedPlug && existing != null)
        {
            pawn.health.RemoveHediff(existing);
            addedPlug = false;
        }
    }

    static void SetHediff(Pawn pawn, HediffDef def, bool on)
        => LatexCommonUtil.SetHediff(pawn, def, on);

    static void Dirty(Pawn pawn)
    {
        pawn?.Drawer?.renderer?.SetAllGraphicsDirty();
    }

    public static string BodyLabel(NanoBodyForm form) => form switch
    {
        NanoBodyForm.None => "MilkCum.NanoBodyNone".Translate(),
        NanoBodyForm.Robe => "MilkCum.NanoBodyRobe".Translate(),
        NanoBodyForm.Harness => "MilkCum.NanoBodyHarness".Translate(),
        _ => "MilkCum.NanoBodySuit".Translate()
    };

    public static string HoodLabel(NanoHoodForm form) => form switch
    {
        NanoHoodForm.Hood => "MilkCum.NanoHoodPlain".Translate(),
        NanoHoodForm.Cat => "MilkCum.NanoHoodCat".Translate(),
        NanoHoodForm.Glory => "MilkCum.NanoHoodGlory".Translate(),
        _ => "MilkCum.NanoHoodNone".Translate()
    };

    public static string StyleLabel(NanoVisualStyle style) => style switch
    {
        NanoVisualStyle.Base => "MilkCum.NanoStyleBase".Translate(),
        NanoVisualStyle.Transparent => "MilkCum.NanoStyleTransparent".Translate(),
        NanoVisualStyle.Invisible => "MilkCum.NanoStyleInvisible".Translate(),
        _ => "MilkCum.NanoStyleObsidian".Translate()
    };

    public static string PumpModeLabel(NanoPumpMode mode) => mode switch
    {
        NanoPumpMode.Off => "MilkCum.NanoStateOff".Translate(),
        NanoPumpMode.Forced => "MilkCum.NanoPumpForced".Translate(),
        _ => "MilkCum.NanoPumpBasic".Translate()
    };
}

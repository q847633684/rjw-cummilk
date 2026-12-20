using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;

public class Comp_NanoBodysuit : ThingComp
{
    NanoBodyForm bodyForm = NanoBodyForm.Suit;
    NanoHoodForm hoodForm = NanoHoodForm.None;
    bool bodyLocked;
    bool hoodLocked;
    bool openBreasts;
    bool openGenitals;
    bool openAnus;
    NanoHoodForm hoodBeforeNeed = NanoHoodForm.None;
    int lastSwitchTick = -99999;
    int lastBodyNeedTick = -99999;
    int lastMouthNeedTick = -99999;
    bool addedPlug;
    bool bodyOpenedByAi;
    bool hoodOpenedByAi;
    bool transparentMode;

    CompProperties_NanoBodysuit Props => (CompProperties_NanoBodysuit)props;

    public NanoBodyForm BodyForm => bodyForm;
    public NanoHoodForm HoodForm => hoodForm;
    public bool BodyLocked => bodyLocked;
    public bool HoodLocked => hoodLocked;
    public bool OpenBreasts => openBreasts;
    public bool OpenGenitals => openGenitals;
    public bool OpenAnus => openAnus;
    public bool MouthCovered => hoodForm == NanoHoodForm.Hood || hoodForm == NanoHoodForm.Cat;
    public bool EarsCovered => hoodForm != NanoHoodForm.None;
    public bool AnyLocked => bodyLocked || hoodLocked;
    public bool AddedPlug => addedPlug;
    public bool TransparentMode => transparentMode;

    Apparel Suit => parent as Apparel;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref bodyForm, "MilkCum.NanoBodyForm", NanoBodyForm.Suit);
        Scribe_Values.Look(ref hoodForm, "MilkCum.NanoHoodForm", NanoHoodForm.None);
        Scribe_Values.Look(ref bodyLocked, "MilkCum.NanoBodyLocked", false);
        Scribe_Values.Look(ref hoodLocked, "MilkCum.NanoHoodLocked", false);
        Scribe_Values.Look(ref openBreasts, "MilkCum.NanoOpenBreasts", false);
        Scribe_Values.Look(ref openGenitals, "MilkCum.NanoOpenGenitals", false);
        Scribe_Values.Look(ref openAnus, "MilkCum.NanoOpenAnus", false);
        Scribe_Values.Look(ref hoodBeforeNeed, "MilkCum.NanoHoodBeforeNeed", NanoHoodForm.None);
        Scribe_Values.Look(ref lastSwitchTick, "MilkCum.NanoLastSwitch", -99999);
        Scribe_Values.Look(ref lastBodyNeedTick, "MilkCum.NanoLastBodyNeed", -99999);
        Scribe_Values.Look(ref lastMouthNeedTick, "MilkCum.NanoLastMouthNeed", -99999);
        Scribe_Values.Look(ref addedPlug, "MilkCum.NanoAddedPlug", false);
        Scribe_Values.Look(ref bodyOpenedByAi, "MilkCum.NanoBodyAi", false);
        Scribe_Values.Look(ref hoodOpenedByAi, "MilkCum.NanoHoodAi", false);
        Scribe_Values.Look(ref transparentMode, "MilkCum.NanoTransparentMode", false);
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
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
        return "MilkCum.NanoSuitInspect".Translate(
            BodyLabel(bodyForm),
            HoodLabel(hoodForm),
            bodyLocked ? "MilkCum.NanoLocked".Translate() : "MilkCum.NanoUnlocked".Translate(),
            hoodLocked ? "MilkCum.NanoLocked".Translate() : "MilkCum.NanoUnlocked".Translate())
            + "\n"
            + "MilkCum.NanoAppearanceInspect".Translate(
                transparentMode ? "MilkCum.NanoAppearanceTransparent".Translate() : "MilkCum.NanoAppearanceOpaque".Translate());
    }

    public override IEnumerable<Gizmo> CompGetWornGizmosExtra()
    {
        foreach (Gizmo g in base.CompGetWornGizmosExtra())
            yield return g;

        Pawn wearer = Suit?.Wearer;
        if (wearer == null || !wearer.IsColonistPlayerControlled) yield break;

        yield return CycleBodyGizmo(wearer);
        yield return CycleHoodGizmo(wearer);
        yield return TransparentGizmo(wearer);
        if (Comp_LockableApparel.IsLockedApparel(Suit))
        {
            yield return LockGizmo(wearer, body: true);
            yield return LockGizmo(wearer, body: false);
        }
    }

    public bool SetBodyForm(NanoBodyForm form, bool ai)
    {
        if (form == bodyForm)
        {
            if (ai && bodyOpenedByAi)
                lastBodyNeedTick = Find.TickManager?.TicksGame ?? 0;
            return true;
        }
        if (!ai && bodyLocked) return false;
        if (ai && !CanAiSwitch(bodyLocked)) return false;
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

    public bool SetHoodForm(NanoHoodForm form, bool ai)
    {
        if (form == hoodForm)
        {
            if (ai && hoodOpenedByAi)
                lastMouthNeedTick = Find.TickManager?.TicksGame ?? 0;
            return true;
        }
        if (!ai && hoodLocked) return false;
        if (ai && !CanAiSwitch(hoodLocked)) return false;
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

    public void SetSideLocked(bool body, bool locked)
    {
        if (body) bodyLocked = locked;
        else hoodLocked = locked;
    }

    public bool SetTransparentMode(bool transparent, bool byKeyholder = false)
    {
        if (transparent == transparentMode) return true;
        if (!byKeyholder && bodyLocked) return false;
        transparentMode = transparent;
        Dirty(Suit?.Wearer);
        return true;
    }

    internal void SetBodyFormByKeyholder(NanoBodyForm form)
    {
        bool wasLocked = bodyLocked;
        bodyLocked = false;
        try
        {
            SetBodyForm(form, ai: false);
        }
        finally
        {
            bodyLocked = wasLocked;
        }
    }

    internal void SetHoodFormByKeyholder(NanoHoodForm form)
    {
        bool wasLocked = hoodLocked;
        hoodLocked = false;
        try
        {
            hoodBeforeNeed = form;
            SetHoodForm(form, ai: false);
        }
        finally
        {
            hoodLocked = wasLocked;
        }
    }

    bool CanAiSwitch(bool locked) => !locked;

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
        else if (hoodOpenedByAi && !hoodLocked
            && now - lastMouthNeedTick >= NanoBodysuitUtility.SwitchCooldownTicks)
        {
            SetHoodForm(hoodBeforeNeed, ai: true);
            hoodOpenedByAi = false;
        }

        if (bodyNeed)
            lastBodyNeedTick = now;
        else if (bodyOpenedByAi && !bodyLocked
            && now - lastBodyNeedTick >= NanoBodysuitUtility.SwitchCooldownTicks)
        {
            SetBodyForm(NanoBodyForm.Suit, ai: true);
            bodyOpenedByAi = false;
        }
    }

    void SyncEffects(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return;
        bool wrapped = bodyForm == NanoBodyForm.Suit && Suit?.Wearer == pawn;
        SetHediff(pawn, MilkCumDefOf.MilkCum_NanoSuitWrapped, wrapped);
        SetHediff(pawn, MilkCumDefOf.MilkCum_NanoHoodMouth, Suit?.Wearer == pawn && MouthCovered);
        SetHediff(pawn, MilkCumDefOf.MilkCum_NanoHoodEars, Suit?.Wearer == pawn && EarsCovered);
        SyncPlug(pawn, wrapped);
        SyncPumps(wrapped);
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

    void SyncPumps(bool wrapped)
    {
        Comp_PortableBreastPump breast = parent.TryGetComp<Comp_PortableBreastPump>();
        if (breast != null)
            breast.SetAutoPump(wrapped && NanoBodysuitUtility.NanoPumpShouldRun(Suit, breast: true));
        Comp_PortableCumPump cum = parent.TryGetComp<Comp_PortableCumPump>();
        if (cum != null)
            cum.SetAutoPump(wrapped && NanoBodysuitUtility.NanoPumpShouldRun(Suit, breast: false));
        Comp_PortableVaginaPump vag = parent.TryGetComp<Comp_PortableVaginaPump>();
        if (vag != null)
            vag.SetAutoPump(wrapped && NanoBodysuitUtility.NanoPumpShouldRun(Suit, breast: false));
    }

    void SyncPlug(Pawn pawn, bool wrapped)
    {
        HediffDef plugged = NanoBodysuitUtility.PluggedDef;
        if (plugged == null || pawn?.health?.hediffSet == null) return;
        Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(plugged);
        if (wrapped)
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

    Gizmo CycleBodyGizmo(Pawn wearer)
    {
        return new Command_Action
        {
            defaultLabel = "MilkCum.NanoBodyForm".Translate(BodyLabel(bodyForm)),
            defaultDesc = "MilkCum.NanoBodyFormDesc".Translate(),
            icon = ContentFinder<Texture2D>.Get("Things/Item/Apparel/MilkCum_NanoBodysuit", reportFailure: false) ?? BaseContent.BadTex,
            action = () =>
            {
                if (bodyLocked)
                {
                    Messages.Message("MilkCum.NanoSuitUnlockFirst".Translate(), wearer, MessageTypeDefOf.RejectInput, false);
                    return;
                }
                NanoBodyForm next = bodyForm switch
                {
                    NanoBodyForm.None => NanoBodyForm.Suit,
                    NanoBodyForm.Suit => NanoBodyForm.Robe,
                    NanoBodyForm.Robe => NanoBodyForm.Harness,
                    _ => NanoBodyForm.None
                };
                SetBodyForm(next, ai: false);
            }
        };
    }

    Gizmo CycleHoodGizmo(Pawn wearer)
    {
        return new Command_Action
        {
            defaultLabel = "MilkCum.NanoHoodForm".Translate(HoodLabel(hoodForm)),
            defaultDesc = "MilkCum.NanoHoodFormDesc".Translate(),
            icon = ContentFinder<Texture2D>.Get("Things/Item/Apparel/MilkCum_NanoBodysuit", reportFailure: false) ?? BaseContent.BadTex,
            action = () =>
            {
                if (hoodLocked)
                {
                    Messages.Message("MilkCum.NanoSuitUnlockFirst".Translate(), wearer, MessageTypeDefOf.RejectInput, false);
                    return;
                }
                NanoHoodForm next = hoodForm switch
                {
                    NanoHoodForm.None => NanoHoodForm.Hood,
                    NanoHoodForm.Hood => NanoHoodForm.Cat,
                    NanoHoodForm.Cat => NanoHoodForm.Glory,
                    _ => NanoHoodForm.None
                };
                hoodBeforeNeed = next;
                SetHoodForm(next, ai: false);
            }
        };
    }

    Gizmo TransparentGizmo(Pawn wearer)
    {
        return new Command_Toggle
        {
            defaultLabel = "MilkCum.NanoTransparentMode".Translate(),
            defaultDesc = "MilkCum.NanoTransparentModeDesc".Translate(),
            icon = ContentFinder<Texture2D>.Get("Things/Item/Apparel/MilkCum_NanoBodysuit", reportFailure: false) ?? BaseContent.BadTex,
            isActive = () => transparentMode,
            toggleAction = () =>
            {
                if (bodyLocked)
                {
                    Messages.Message("MilkCum.NanoSuitUnlockFirst".Translate(), wearer, MessageTypeDefOf.RejectInput, false);
                    return;
                }
                SetTransparentMode(!transparentMode);
            }
        };
    }

    Gizmo LockGizmo(Pawn wearer, bool body)
    {
        bool locked = body ? bodyLocked : hoodLocked;
        return new Command_Toggle
        {
            defaultLabel = body ? "MilkCum.NanoBodyLock".Translate() : "MilkCum.NanoHoodLock".Translate(),
            defaultDesc = "MilkCum.NanoLockDesc".Translate(),
            icon = ContentFinder<Texture2D>.Get("Things/Item/Apparel/MilkCum_NanoBodysuit", reportFailure: false) ?? BaseContent.BadTex,
            isActive = () => body ? bodyLocked : hoodLocked,
            toggleAction = () =>
            {
                if (!NanoBodysuitUtility.CanOperateLock(wearer, Suit)
                    && !SelectedHasKey(Suit))
                {
                    Messages.Message("MilkCum.NanoSuitNeedKey".Translate(), wearer, MessageTypeDefOf.RejectInput, false);
                    return;
                }
                SetSideLocked(body, !locked);
            }
        };
    }

    static bool SelectedHasKey(Apparel suit)
    {
        if (Find.Selector?.SelectedPawns == null) return false;
        for (int i = 0; i < Find.Selector.SelectedPawns.Count; i++)
        {
            if (NanoBodysuitUtility.CanOperateLock(Find.Selector.SelectedPawns[i], suit))
                return true;
        }
        return false;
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
}

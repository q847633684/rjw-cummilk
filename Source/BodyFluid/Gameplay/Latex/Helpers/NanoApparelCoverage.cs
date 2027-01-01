using BodyFluid.Gear;
using RimWorld;
using Verse;

namespace BodyFluid.Latex;

/// <summary>按形态和开口把活体紧身衣切到对应 XML，穿戴互斥交给原版。</summary>
public static class NanoApparelCoverage
{
    [System.ThreadStatic]
    public static bool InCoverageSwap;

    public static string FamilyBase(ThingDef def)
    {
        string n = def?.defName;
        if (n.NullOrEmpty()) return null;
        if (n == "BodyFluid_NanoBodysuit" || n.StartsWith("BodyFluid_NanoBodysuit_"))
            return "BodyFluid_NanoBodysuit";
        if (n == "LL_LivingLatexCatsuit" || n.StartsWith("LL_LivingLatexCatsuit_"))
            return "LL_LivingLatexCatsuit";
        return null;
    }

    public static bool IsFamilyDef(ThingDef def) => FamilyBase(def) != null;

    public static ThingDef ResolveDef(Comp_NanoBodysuit nano)
    {
        string family = FamilyBase(nano?.Suit?.def);
        if (family == null) return nano?.Suit?.def;

        string suffix;
        if (nano.BodyForm == NanoBodyForm.None && !nano.RobeWorn)
            suffix = "_Retracted";
        else if (nano.BodyForm == NanoBodyForm.None)
            suffix = "_RobeOnly";
        else if (nano.BodyForm == NanoBodyForm.Harness)
            suffix = nano.RobeWorn ? "_HarnessRobe" : "_Harness";
        else
        {
            string open = "";
            if (nano.OpenBreasts) open += "B";
            if (nano.OpenGenitals) open += "G";
            if (nano.OpenAnus) open += "A";
            if (nano.OpenUrethra) open += "U";
            if (nano.RobeWorn)
                suffix = open.Length == 0 ? "_Robe" : "_Robe_" + open;
            else
                suffix = open.Length == 0 ? "" : "_" + open;
        }

        if (suffix.Length == 0) return DefDatabase<ThingDef>.GetNamedSilentFail(family);
        return DefDatabase<ThingDef>.GetNamedSilentFail(family + suffix) ?? nano.Suit.def;
    }

    public static bool Sync(Comp_NanoBodysuit nano)
    {
        if (InCoverageSwap) return true;
        Apparel old = nano?.Suit;
        if (old?.def == null) return true;
        ThingDef target = ResolveDef(nano);
        if (target == null || target == old.def) return true;

        Pawn wearer = old.Wearer;
        if (wearer?.apparel == null)
            return true;

        Apparel neu = (Apparel)ThingMaker.MakeThing(target, old.Stuff);
        CopyApparelState(old, neu);
        nano.CopyStateTo(neu.TryGetComp<Comp_NanoBodysuit>());

        bool prev = InCoverageSwap;
        InCoverageSwap = true;
        Recipe_UpgradeWornLockedLatex.InInternalUpgradeWear = true;
        try
        {
            wearer.apparel.Remove(old);
            wearer.apparel.Wear(neu, dropReplacedApparel: false, locked: false);
            if (neu.Wearer != wearer)
            {
                if (neu.Wearer != null) neu.Wearer.apparel.Remove(neu);
                wearer.apparel.Wear(old, dropReplacedApparel: false, locked: false);
                if (!neu.Destroyed) neu.Destroy(DestroyMode.Vanish);
                return false;
            }
            if (!old.Destroyed) old.Destroy(DestroyMode.Vanish);
            wearer.Drawer?.renderer?.SetAllGraphicsDirty();
            return true;
        }
        finally
        {
            Recipe_UpgradeWornLockedLatex.InInternalUpgradeWear = false;
            InCoverageSwap = prev;
        }
    }

    static void CopyApparelState(Apparel from, Apparel to)
    {
        if (from == null || to == null) return;
        if (to.def.useHitPoints)
            to.HitPoints = from.HitPoints;
        if (from.TryGetComp<CompQuality>() != null && to.TryGetComp<CompQuality>() != null)
            to.TryGetComp<CompQuality>().SetQuality(from.TryGetComp<CompQuality>().Quality, ArtGenerationContext.Colony);
        if (from.TryGetComp<CompColorable>() != null && to.TryGetComp<CompColorable>() != null)
            to.SetColor(from.DrawColor, false);

        Comp_ShowProducer fromShow = from.TryGetComp<Comp_ShowProducer>();
        Comp_ShowProducer toShow = to.TryGetComp<Comp_ShowProducer>();
        if (fromShow != null && toShow != null)
        {
            toShow.producer = fromShow.producer;
            toShow.producerKind = fromShow.producerKind;
            toShow.milkQuality = fromShow.milkQuality;
            toShow.hindmilkRatio = fromShow.hindmilkRatio;
            toShow.isColostrum = fromShow.isColostrum;
            toShow.flavorOrigin = fromShow.flavorOrigin;
            toShow.mixedProducer = fromShow.mixedProducer;
        }

        Comp_LivingLatexSuit fromSuit = from.TryGetComp<Comp_LivingLatexSuit>();
        Comp_LivingLatexSuit toSuit = to.TryGetComp<Comp_LivingLatexSuit>();
        if (fromSuit != null && toSuit != null)
        {
            toSuit.lineage = fromSuit.lineage;
            toSuit.decayRemainder = fromSuit.decayRemainder;
            toSuit.lastHemostasisTick = fromSuit.lastHemostasisTick;
        }

        to.TryGetComp<Comp_LockableApparel>()?.CopyLockFrom(from.TryGetComp<Comp_LockableApparel>());
    }
}

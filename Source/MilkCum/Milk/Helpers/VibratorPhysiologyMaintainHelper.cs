using MilkCum.Core;
using MilkCum.Milk.Comps;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>S16 / 乳头震动器开启时：保守维持增产 hediff 或轻量喷乳刺激（不含纯肛震动）。</summary>
public static class VibratorPhysiologyMaintainHelper
{
    const float MammariesFloor = 0.35f;
    const float CowpersFloor = 0.38f;
    const float NippleSuckPerRare = 0.0035f;
    const float NippleLetdownMult = 0.08f;

    public static void TickFromHediffApparel(Pawn pawn, HediffDef linkedHediff)
    {
        if (pawn == null || linkedHediff == null) return;
        switch (linkedHediff.defName)
        {
            case "S16VibratorIIIIHed":
                TickNippleMaintain(pawn);
                break;
            case "S16VibratorHed":
            case "S16VibratorIHed":
            case "S16VibratorDoubleHed":
            case "S16VibratorIIHed":
                TickGenitalMaintain(pawn);
                break;
        }
    }

    public static void TickNippleMaintain(Pawn pawn)
    {
        if (pawn == null || !pawn.IsAdult()) return;

        var lact = pawn.LactatingHediffComp();
        if (lact != null)
        {
            lact.NotifySuckStimulus(NippleSuckPerRare);
            if (MilkCumSettings.enableLetdownReflex)
            {
                var entries = pawn.GetBreastPoolEntries();
                if (entries != null)
                {
                    for (int i = 0; i < entries.Count; i++)
                    {
                        string key = entries[i].Key;
                        if (!string.IsNullOrEmpty(key))
                            lact.AddLetdownReflexStimulus(key, NippleLetdownMult);
                    }
                }
            }
        }

        if (pawn.IsLactating() && HasHediff(pawn, "Cumpilation_ActiveMammaries"))
            SyncSeverityFloor(pawn, "Cumpilation_ActiveMammaries", MammariesFloor, pawn.GetBreastOrChestPart());
    }

    public static void TickGenitalMaintain(Pawn pawn)
    {
        if (pawn == null || !pawn.IsAdult()) return;
        BodyPartRecord part = pawn.GetGenitalsPart() ?? pawn.GetBreastOrChestPart();
        SyncSeverityFloor(pawn, "Cumpilation_ActiveCowpersGland", CowpersFloor, part);
    }

    static void SyncSeverityFloor(Pawn pawn, string defName, float floor, BodyPartRecord part)
    {
        HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(defName);
        if (def == null || pawn?.health?.hediffSet == null) return;
        Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(def);
        if (existing != null)
        {
            if (existing.Severity < floor)
                existing.Severity = floor;
            return;
        }
        Hediff h = HediffMaker.MakeHediff(def, pawn, part);
        h.Severity = floor;
        pawn.health.AddHediff(h);
    }

    static bool HasHediff(Pawn pawn, string defName)
    {
        HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(defName);
        return def != null && pawn.health.hediffSet.HasHediff(def);
    }
}
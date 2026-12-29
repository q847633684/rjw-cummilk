using System.Collections.Generic;
using BodyFluid.RJW;
using RimWorld;
using Verse;
using BodyFluid.Compat;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>胸部锁具高压或贞操带高胀腹时轻度焦躁。</summary>
public class ThoughtWorker_LockedEngorgedRestless : ThoughtWorker
{
    static readonly List<BreastPoolEntry> RestlessPoolScratch = new(8);

    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        if (p?.RaceProps?.Humanlike != true) return false;
        if (DubsBadHygieneCompat.IsPawnInHotSpring(p)) return false;
        if (RjwBondageHelper.IsBreastChastityLocked(p))
        {
            var milk = p.Comp_BodyFluidMilkable();
            p.GetBreastPoolEntries(RestlessPoolScratch);
            var entries = RestlessPoolScratch;
            if (milk != null && milk.Fullness >= milk.maxFullness * 0.85f
                && entries.Count > 0 && RJWBreastTypeProfile.AggregateAllowEngorgedHediff(entries))
                return ThoughtState.ActiveAtStage(0);
        }
        if (RjwBondageHelper.WearingGenitalChastity(p))
        {
            try
            {
                var cf = Cumpilation.Cumflation.CumflationUtility.TryGetCumflationHediff(p);
                if (cf != null && cf.Severity >= 0.85f)
                    return ThoughtState.ActiveAtStage(0);
            }
            catch { /* ignore */ }
        }
        return false;
    }
}

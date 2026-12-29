using rjw;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse;

namespace Cumpilation.Common;

public class HediffCompProperties_ChangeFluidfactorBasedOnSeverity : HediffCompProperties_PartTargetting
{
    public float max;
    public float min;

    public HediffCompProperties_ChangeFluidfactorBasedOnSeverity() => this.compClass = typeof(HediffComp_ChangeFluidfactorBasedOnSeverity);
}

/// <summary>
/// Adjusts the targetted SexParts fluid-amount based on a linear factor between a configured Max and Min value. 
/// 
/// Example: Max 5, Min 2
/// Severity 100% -> 5.0
/// Severity 50%  -> 3.5
/// Severity 0%   -> 2.0
/// Severity 33%  -> 3.0
/// Severity 66%  -> 4.0
/// Severity 250% -> 5.0
/// </summary>
public class HediffComp_ChangeFluidfactorBasedOnSeverity : HediffComp
{

    protected float lastMultiplier = 1.0f;

    public HediffCompProperties_ChangeFluidfactorBasedOnSeverity Props => (HediffCompProperties_ChangeFluidfactorBasedOnSeverity)this.props;

    // 1.7 原生变步长节拍。
    public override void CompPostTickInterval(ref float severityAdjustment, int delta)
    {
        base.CompPostTickInterval(ref severityAdjustment, delta);

        if (parent.pawn.IsHashIntervalTick(2000, delta)) {
            float nextMultiplier = CalculateOutput();
            foreach (ISexPartHediff sexPart in Props.GetSexPartHediffs(parent.pawn)) {
                var partComp = sexPart?.GetPartComp();
                if (partComp == null) continue;
                // Adjust back to before this Comp
                if ( (lastMultiplier != float.MinValue) && lastMultiplier > 0) 
                {
                    partComp.partFluidMultiplier /= lastMultiplier;
                }
                // Re-Adjust based on the new change by this Hediff
                partComp.partFluidMultiplier *= nextMultiplier;
            }
            lastMultiplier = nextMultiplier;
        }
    }

    public override void CompPostPostRemoved()
    {
        base.CompPostPostRemoved();

        // DevNote: As the Orgasm removes (or is planned to remove) this Hediff, it's important to also reset the value back to what it was before. 
        if (Pawn != null && !Pawn.Dead && lastMultiplier != float.MinValue && lastMultiplier > 0.0) { 
            foreach(ISexPartHediff sexPart in Props.GetSexPartHediffs(Pawn))
            {
                var partComp = sexPart?.GetPartComp();
                if (partComp == null) continue;
                partComp.partFluidMultiplier /= lastMultiplier;
            }
        }
    }

    protected float CalculateOutput()
    {
        float sev = parent.Severity;

        // Calculate the value at the given percentage between min and max
        float result = Props.min + (sev) * (Props.max - Props.min);
        return result;
    }

    public override void CompExposeData()
    {
        base.CompExposeData();

        Scribe_Values.Look(ref lastMultiplier, "lastMultiplier", 1.0f);
    }

}

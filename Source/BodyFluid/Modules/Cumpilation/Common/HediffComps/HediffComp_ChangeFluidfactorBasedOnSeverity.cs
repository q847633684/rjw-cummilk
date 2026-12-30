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
    private Dictionary<int, float> appliedMultipliersByPartId = new();

    public HediffCompProperties_ChangeFluidfactorBasedOnSeverity Props => (HediffCompProperties_ChangeFluidfactorBasedOnSeverity)this.props;

    // 1.7 原生变步长节拍。
    public override void CompPostTickInterval(ref float severityAdjustment, int delta)
    {
        base.CompPostTickInterval(ref severityAdjustment, delta);

        if (parent.pawn.IsHashIntervalTick(2000, delta))
        {
            appliedMultipliersByPartId ??= new Dictionary<int, float>();
            float nextMultiplier = Math.Max(0.01f, CalculateOutput());
            foreach (ISexPartHediff sexPart in Props.GetSexPartHediffs(parent.pawn))
            {
                var partComp = sexPart?.GetPartComp();
                if (partComp == null || sexPart is not Hediff partHediff) continue;
                int partId = partHediff.loadID;
                if (appliedMultipliersByPartId.TryGetValue(partId, out float prevMult) && prevMult > 0f)
                {
                    partComp.partFluidMultiplier /= prevMult;
                }
                partComp.partFluidMultiplier *= nextMultiplier;
                appliedMultipliersByPartId[partId] = nextMultiplier;
            }
        }
    }

    public override void CompPostPostRemoved()
    {
        base.CompPostPostRemoved();

        // DevNote: As the Orgasm removes (or is planned to remove) this Hediff, it's important to also reset the value back to what it was before. 
        if (Pawn != null && !Pawn.Dead && appliedMultipliersByPartId != null && appliedMultipliersByPartId.Count > 0)
        {
            foreach (ISexPartHediff sexPart in Props.GetSexPartHediffs(Pawn))
            {
                var partComp = sexPart?.GetPartComp();
                if (partComp == null || sexPart is not Hediff partHediff) continue;
                if (appliedMultipliersByPartId.TryGetValue(partHediff.loadID, out float prevMult) && prevMult > 0f)
                {
                    partComp.partFluidMultiplier /= prevMult;
                }
            }
            appliedMultipliersByPartId.Clear();
        }
    }

    protected float CalculateOutput()
    {
        float sev = parent.Severity;

        // Calculate the value at the given percentage between min and max
        float result = Props.min + (sev) * (Props.max - Props.min);
        return float.IsFinite(result) ? result : 1f;
    }

    public override void CompExposeData()
    {
        base.CompExposeData();

        Scribe_Collections.Look(ref appliedMultipliersByPartId, "BodyFluid.AppliedMultipliersByPartId", LookMode.Value, LookMode.Value);
        appliedMultipliersByPartId ??= new Dictionary<int, float>();
    }

}

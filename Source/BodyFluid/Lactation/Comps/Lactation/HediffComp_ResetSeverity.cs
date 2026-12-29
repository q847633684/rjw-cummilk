using Verse;

namespace BodyFluid.Lactation;

public class HediffCompProperties_ResetSeverity : HediffCompProperties
{
    public float resetsUponReaching;
    public float resetsTo;
    public bool resetIfBelow;

    public HediffCompProperties_ResetSeverity() => compClass = typeof(HediffComp_ResetSeverity);
}

/// <summary>振动器等严重度循环：达阈值后重置（自 S16 Extensions 收编）。</summary>
public class HediffComp_ResetSeverity : HediffComp
{
    HediffCompProperties_ResetSeverity Props => (HediffCompProperties_ResetSeverity)props;

    public override void CompPostTickInterval(ref float severityAdjustment, int delta)
    {
        base.CompPostTickInterval(ref severityAdjustment, delta);
        if (Props.resetIfBelow)
        {
            if (parent.Severity > Props.resetsUponReaching)
                return;
            parent.Severity = Props.resetsTo;
        }
        else
        {
            if (parent.Severity < Props.resetsUponReaching)
                return;
            parent.Severity = Props.resetsTo;
        }
    }
}
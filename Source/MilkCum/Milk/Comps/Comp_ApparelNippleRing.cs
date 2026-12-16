using Verse;

namespace MilkCum.Milk.Comps;

public class CompProperties_ApparelNippleRing : CompProperties
{
    public bool coversLeft = true;
    public bool coversRight = true;
    /// <summary>该侧「很满」时沿环多漏的比例加成（不改容量/产量）。</summary>
    public float fullSideLeakBonus = 0.12f;

    public CompProperties_ApparelNippleRing() => compClass = typeof(Comp_ApparelNippleRing);
}

/// <summary>成人乳头穿孔环：地图可见，满侧略增溢漏污物。</summary>
public class Comp_ApparelNippleRing : ThingComp
{
    CompProperties_ApparelNippleRing Props => (CompProperties_ApparelNippleRing)props;
    public bool CoversLeft => Props.coversLeft;
    public bool CoversRight => Props.coversRight;
    public float FullSideLeakBonus => Props.fullSideLeakBonus;
}
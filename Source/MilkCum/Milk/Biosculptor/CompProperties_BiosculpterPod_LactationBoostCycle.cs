using RimWorld;

namespace MilkCum.Milk.Biosculptor;

public class CompProperties_BiosculpterPod_LactationBoostCycle : CompProperties_BiosculpterPod_BaseCycle
{
    /// <summary>完成后加到 L 的量。</summary>
    public float lactationBias = 0.35f;
    /// <summary>完成后加到容量适应的量（绝对池单位）。</summary>
    public float capacityAdaptation = 0.15f;

    public CompProperties_BiosculpterPod_LactationBoostCycle() =>
        compClass = typeof(Comp_BiosculpterPod_LactationBoostCycle);
}

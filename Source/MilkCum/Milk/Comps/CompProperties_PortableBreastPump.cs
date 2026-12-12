using Verse;

namespace MilkCum.Milk.Comps;

/// <summary>便携吸奶器属性。见 记忆库/逻辑.md §12.10。</summary>
public class CompProperties_PortableBreastPump : CompProperties
{
    /// <summary>每游戏时抽取的池单位（默认 0.4 ≈ 2.5 时出 1 件）。</summary>
    public float unitsPerHour = 0.4f;

    /// <summary>池满度低于此值不抽。</summary>
    public float minFullness = 0.05f;

    /// <summary>喷乳反射刺激倍率。</summary>
    public float letdownMult = 1.15f;

    /// <summary>炎症 I 脉冲（负值疏通）；仅 enableInflammationModel 时生效。</summary>
    public float inflammationPulse = -0.005f;

    public CompProperties_PortableBreastPump()
    {
        compClass = typeof(Comp_PortableBreastPump);
    }
}

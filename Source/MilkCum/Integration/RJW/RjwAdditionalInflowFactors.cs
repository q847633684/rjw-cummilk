namespace MilkCum.RJW;

/// <summary>RJW 扩展耦合进水各子乘数与合成值（供调试分解日志使用）。</summary>
public readonly struct RjwAdditionalInflowFactors
{
    public float Pregnancy { get; }
    public float Menstruation { get; }
    public float Gene { get; }
    public float BreastDamage { get; }
    public float HediffBoost { get; }

    public float Product => Pregnancy * Menstruation * Gene * BreastDamage * HediffBoost;

    public RjwAdditionalInflowFactors(float pregnancy, float menstruation, float gene, float breastDamage, float hediffBoost)
    {
        Pregnancy = pregnancy;
        Menstruation = menstruation;
        Gene = gene;
        BreastDamage = breastDamage;
        HediffBoost = hediffBoost;
    }
}

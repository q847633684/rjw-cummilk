using MilkCum.Core;
using MilkCum.Milk.Helpers;
using Verse;

namespace MilkCum.RJW;

/// <summary>
/// 泌乳期容量虚拟 +0.15（读 baseSize，不写回 Severity）。视觉涨乳见 <see cref="RJWBreastVisualSync"/>。
/// 实际乘数见 <see cref="BreastPoolExtensions.GetLactatingBreastSeverityVirtual"/>。
/// </summary>
public class RJWLactatingBreastSizeGameComponent : GameComponent
{
    /// <summary>泌乳期读容量用的虚拟 Severity 抬升（加在静息 baseSize/BodySize 上，不钳到 1）。</summary>
    public const float LactatingSeverityBonus = 0.15f;

    public RJWLactatingBreastSizeGameComponent(Game game) : base() { }

    /// <summary>是否应对该小人应用泌乳虚拟涨乳（不写 Hediff）。</summary>
    public static bool ShouldApplyVirtualBonus(Pawn pawn)
    {
        if (!MilkCumSettings.rjwBreastSizeEnabled || pawn == null) return false;
        return pawn.IsInLactatingState();
    }
}

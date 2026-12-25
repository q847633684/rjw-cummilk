using MilkCum.Core;
using MilkCum.Milk.Helpers;
using Verse;

namespace MilkCum.RJW;

/// <summary>
/// 旧版泌乳期虚拟 +0.15 Severity 增益已停用（改为纯 RJW 原生单侧体积 × 储奶率）。
/// 保留 GameComponent 类声明以确保旧存档无红字加载。
/// </summary>
public class RJWLactatingBreastSizeGameComponent : GameComponent
{
    public const float LactatingSeverityBonus = 0f;

    public RJWLactatingBreastSizeGameComponent(Game game) : base() { }

    public static bool ShouldApplyVirtualBonus(Pawn pawn) => false;
}

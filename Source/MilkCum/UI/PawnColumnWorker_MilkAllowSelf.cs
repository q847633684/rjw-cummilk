using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.UI;

/// <summary>已从产奶表移除；保留类以免旧引用崩溃。自挤改在指定窗顶栏。</summary>
public class PawnColumnWorker_MilkAllowSelf : PawnColumnWorker_MilkProducer
{
    protected override bool HasCheckbox(Pawn pawn) => pawn.CompEquallyMilkable() != null;

    protected override bool GetValue(Pawn pawn) => pawn.AllowMilkingSelf();

    protected override void SetValue(Pawn pawn, bool value, PawnTable table)
    {
        pawn.SetAllowSelfHand(value);
        pawn.SetAllowSelfMachine(value);
    }
}

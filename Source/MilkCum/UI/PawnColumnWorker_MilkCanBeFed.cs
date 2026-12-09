using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.UI;

/// <summary>产奶表列：允许被自动喂食。仅婴儿/幼体显示。见 记忆库/要点.md。</summary>
public class PawnColumnWorker_MilkCanBeFed : PawnColumnWorker_Checkbox
{
	protected override bool HasCheckbox(Pawn pawn)
	{
		if (pawn?.CompEquallyMilkable()?.MilkSettings == null) return false;
		// 成人不需要「被自动喂食」列，避免表上全绿误解
		return pawn.DevelopmentalStage < DevelopmentalStage.Adult;
	}

	protected override bool GetValue(Pawn pawn) => pawn.AllowToBeFed();

	protected override void SetValue(Pawn pawn, bool value, PawnTable table)
		=> pawn.SetAllowToBeFed(value);

	protected override string GetHeaderTip(PawnTable table)
		=> "EM.Milk_CanBeFedTip".Translate();
}

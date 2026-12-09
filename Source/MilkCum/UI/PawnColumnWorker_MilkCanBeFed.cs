using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.UI;

/// <summary>产奶表列：允许被自动喂食（含成人哺乳 Job）。见 记忆库/要点.md。</summary>
public class PawnColumnWorker_MilkCanBeFed : PawnColumnWorker_Checkbox
{
	protected override bool HasCheckbox(Pawn pawn)
	{
		return pawn?.CompEquallyMilkable()?.MilkSettings != null;
	}

	protected override bool GetValue(Pawn pawn) => pawn.AllowToBeFed();

	protected override void SetValue(Pawn pawn, bool value, PawnTable table)
		=> pawn.SetAllowToBeFed(value);

	protected override string GetHeaderTip(PawnTable table)
		=> "EM.Milk_CanBeFedTip".Translate();
}

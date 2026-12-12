using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>产奶表列：允许被自动喂食（含成人哺乳 Job）。见 记忆库/要点.md。</summary>
public class PawnColumnWorker_MilkCanBeFed : PawnColumnWorker_Checkbox
{
    protected override bool HasCheckbox(Pawn pawn)
    {
        if (pawn?.CompEquallyMilkable()?.MilkSettings == null) return false;
        // 婴/幼始终可配（勿用 IsAdult：人形 Child 也被算作成人）。
        // 生理成人也可被 JobGiver_BreastFeedAdult 喂，但无独立「成人哺乳」开关；
        // 仅在对应种族哺乳总开时显示，避免关哺乳后仍满屏绿勾。
        DevelopmentalStage stage = pawn.ageTracker?.CurLifeStage?.developmentalStage
            ?? DevelopmentalStage.Adult;
        if (stage != DevelopmentalStage.Adult) return true;
        if (pawn.RaceProps.Humanlike)
            return EqualMilkingSettings.humanlikeBreastfeed?.AllowBreastfeeding == true;
        if (pawn.RaceProps.Animal)
            return EqualMilkingSettings.animalBreastfeed?.AllowBreastfeeding == true;
        if (pawn.RaceProps.IsMechanoid)
            return EqualMilkingSettings.mechanoidBreastfeed?.AllowBreastfeeding == true;
        return false;
    }

    protected override bool GetValue(Pawn pawn) => pawn.AllowToBeFed();

    protected override void SetValue(Pawn pawn, bool value, PawnTable table)
        => pawn.SetAllowToBeFed(value);

    protected override string GetHeaderTip(PawnTable table)
        => "EM.Milk_CanBeFedTip".Translate();

    public override int GetMinWidth(PawnTable table)
        => Mathf.Max(base.GetMinWidth(table), def.width > 0 ? def.width : 72);
}

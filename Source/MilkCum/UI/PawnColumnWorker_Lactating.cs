using RimWorld;
using UnityEngine;
using Verse;
using MilkCum.Milk.Helpers;

namespace MilkCum.UI;
[StaticConstructorOnStartup]
public class PawnColumnWorker_Lactating : PawnColumnWorker_Icon
{
    private static readonly Texture2D icon = ContentFinder<Texture2D>.Get("UI/Icons/LifeStage/Young", false);
    protected override Texture2D GetIconFor(Pawn pawn)
    {
        if (!pawn.IsLactating()) { return null; }
        return icon;
    }
    protected override Color GetIconColor(Pawn pawn)
    {
        Hediff lactating = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Lactating);
        if (lactating == null) { return Color.white; }
        if (lactating.Severity < 1) { return Color.blue; }
        return Color.red;
    }
    protected override string GetIconTip(Pawn pawn)
    {
        Hediff lactating = pawn.health?.hediffSet?.GetFirstHediffOfDef(HediffDefOf.Lactating);
        if (lactating == null) return null;
        var comp = lactating.TryGetComp<HediffComp_EqualMilkingLactating>();
        if (comp?.IsPermanentLactation == true)
            return Lang.Lactating + "(" + Lang.Permanent + ")" + " x" + lactating.Severity.ToString("F0");
        if (lactating.Severity < 1)
            return Lang.Lactating + "\n" + "ConfigurableSeverity".Translate().Replace("{0}", lactating.Severity.ToString("F2"));
        string days = comp != null && comp.RemainingDays > 0f ? comp.RemainingDays.ToString("F1") + "d" : lactating.Severity.ToString("F2");
        return Lang.Lactating + " x" + days;
    }

    public override int GetMinWidth(PawnTable table)
        => Mathf.Max(base.GetMinWidth(table), def.width > 0 ? def.width : 64);
}

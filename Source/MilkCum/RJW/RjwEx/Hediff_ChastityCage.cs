using System;
using System.Collections.Generic;
using System.Linq;
using MilkCum.Milk.Comps;
using MilkCum.RJW;
using RimWorld;
using rjw;
using Verse;

namespace rjwex;

public enum ChastityCageSize
{
    Standard = 0,
    Small = 1,
    Micro = 2
}

public class CompProperties_ChastityCageSize : CompProperties
{
    public CompProperties_ChastityCageSize()
    {
        compClass = typeof(Comp_ChastityCageSize);
    }
}

/// <summary>单 Def 贞操笼尺寸组件：在标准、小号、微号之间原地切换，替代三份重复 ThingDef。</summary>
public class Comp_ChastityCageSize : ThingComp
{
    ChastityCageSize size = ChastityCageSize.Standard;

    public ChastityCageSize Size => size;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref size, "MilkCum.CageSize", ChastityCageSize.Standard);
    }

    public override bool AllowStackWith(Thing t)
    {
        if (t?.TryGetComp<Comp_ChastityCageSize>() is { } other && other.size != size)
            return false;
        return base.AllowStackWith(t);
    }

    public override string TransformLabel(string label)
    {
        return size switch
        {
            ChastityCageSize.Small => "MilkCum.ChastityCage.LabelSmall".Translate(label),
            ChastityCageSize.Micro => "MilkCum.ChastityCage.LabelMicro".Translate(label),
            _ => label
        };
    }

    public override string CompInspectStringExtra()
    {
        return size switch
        {
            ChastityCageSize.Small => "MilkCum.ChastityCage.InspectSmall".Translate(),
            ChastityCageSize.Micro => "MilkCum.ChastityCage.InspectMicro".Translate(),
            _ => "MilkCum.ChastityCage.InspectStandard".Translate()
        };
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo g in base.CompGetGizmosExtra())
            yield return g;

        if (parent.Spawned && (parent as Apparel)?.Wearer == null)
            yield return BuildSizeGizmo(null);
    }

    public override IEnumerable<Gizmo> CompGetWornGizmosExtra()
    {
        foreach (Gizmo g in base.CompGetWornGizmosExtra())
            yield return g;

        if (parent is not Apparel ap) yield break;
        Pawn wearer = ap.Wearer;
        if (wearer == null || !wearer.IsColonistPlayerControlled) yield break;

        yield return BuildSizeGizmo(ap);
    }

    Command_Action BuildSizeGizmo(Apparel wornApparel)
    {
        var cmd = new Command_Action
        {
            defaultLabel = "MilkCum.ChastityCage.SizeGizmo".Translate(SizeLabel(size)),
            defaultDesc = "MilkCum.ChastityCage.SizeGizmoDesc".Translate(),
            icon = parent.def.uiIcon,
            action = () =>
            {
                var options = new List<FloatMenuOption>
                {
                    new(SizeLabel(ChastityCageSize.Standard), () => size = ChastityCageSize.Standard),
                    new(SizeLabel(ChastityCageSize.Small), () => size = ChastityCageSize.Small),
                    new(SizeLabel(ChastityCageSize.Micro), () => size = ChastityCageSize.Micro)
                };
                Find.WindowStack.Add(new FloatMenu(options));
            }
        };

        if (wornApparel != null && Comp_LockableApparel.IsLockedApparel(wornApparel) && !AnyAccessibleKey(wornApparel))
            cmd.Disable("MilkCum.ChastityCage.NeedKey".Translate());

        return cmd;
    }

    static bool AnyAccessibleKey(Apparel ap)
    {
        Pawn wearer = ap.Wearer;
        if (wearer != null && RjwBondageHelper.HasMatchingHolokey(wearer, ap))
            return true;
        var selected = Find.Selector?.SelectedPawns;
        if (selected != null)
        {
            for (int i = 0; i < selected.Count; i++)
            {
                Pawn sel = selected[i];
                if (sel != null && RjwBondageHelper.HasMatchingHolokey(sel, ap))
                    return true;
            }
        }
        return false;
    }

    static string SizeLabel(ChastityCageSize s) => s switch
    {
        ChastityCageSize.Small => "MilkCum.ChastityCage.SizeSmall".Translate(),
        ChastityCageSize.Micro => "MilkCum.ChastityCage.SizeMicro".Translate(),
        _ => "MilkCum.ChastityCage.SizeStandard".Translate()
    };
}

/// <summary>Small/micro cage slowly shrinks natural penis severity. Ported from rjw-ex.</summary>
public class ChastityCage : HediffWithComps
{
    public override void TickInterval(int delta)
    {
        base.TickInterval(delta);
        if (!pawn.IsHashIntervalTick(60000, delta)) return;

        var apparel = pawn.apparel?.WornApparel;
        if (apparel == null) return;

        ChastityCageSize? cageSize = null;
        for (int i = 0; i < apparel.Count; i++)
        {
            Comp_ChastityCageSize comp = apparel[i]?.TryGetComp<Comp_ChastityCageSize>();
            if (comp != null)
            {
                cageSize = comp.Size;
                break;
            }
        }
        if (cageSize is null or ChastityCageSize.Standard) return;

        Hediff penisHd = GetPenis();
        if (penisHd == null) return;

        if (cageSize == ChastityCageSize.Micro && penisHd.Severity > 0.05f)
            penisHd.Severity -= 0.01f;
        else if (cageSize == ChastityCageSize.Small && penisHd.Severity > 0.25f)
            penisHd.Severity -= 0.01f;
    }

    Hediff GetPenis()
    {
        var list = pawn.GetGenitalsList();
        if (list.NullOrEmpty()) return null;
        return list.FirstOrDefault(hed =>
            hed is Hediff_NaturalSexPart && hed.def.defName.IndexOf("penis", StringComparison.OrdinalIgnoreCase) >= 0);
    }
}

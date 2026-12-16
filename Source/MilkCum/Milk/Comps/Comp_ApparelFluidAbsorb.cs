using System.Collections.Generic;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;

public class CompProperties_ApparelFluidAbsorb : CompProperties
{
    public float capacity = 0.45f;
    public bool milkOnly = true;
    /// <summary>吸收内裤：下身精液/妹汁等（非奶）。</summary>
    public bool genitalFluids;

    public CompProperties_ApparelFluidAbsorb() => compClass = typeof(Comp_ApparelFluidAbsorb);
}

public class Comp_ApparelFluidAbsorb : ThingComp
{
    float stored;

    CompProperties_ApparelFluidAbsorb Props => (CompProperties_ApparelFluidAbsorb)props;
    public bool AbsorbsMilk => Props.milkOnly && !Props.genitalFluids;
    public bool AbsorbsGenital => Props.genitalFluids;
    public float FillRatio => Props.capacity > 0f ? stored / Props.capacity : 0f;
    public float Stored => stored;

    public float TryAbsorb(float amount)
    {
        if (amount <= 0f || Props.capacity <= 0f) return amount;
        float room = Props.capacity - stored;
        if (room <= 0f) return amount;
        float take = Mathf.Min(room, amount);
        stored += take;
        return amount - take;
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref stored, "MilkCum.AbsorbStored", 0f);
    }

    public override IEnumerable<Gizmo> CompGetWornGizmosExtra()
    {
        if (parent is not Apparel apparel || FillRatio < 0.75f) yield break;
        bool genital = Props.genitalFluids;
        yield return new Command_Action
        {
            defaultLabel = genital ? "MilkCum.AbsorbSwapUnderwear".Translate() : "MilkCum.AbsorbSwapPad".Translate(),
            defaultDesc = genital
                ? "MilkCum.AbsorbSwapUnderwearDesc".Translate(FillRatio.ToStringPercent())
                : "MilkCum.AbsorbSwapPadDesc".Translate(FillRatio.ToStringPercent()),
            icon = TexButton.Copy,
            action = () =>
            {
                stored = 0f;
                RealisticOverflowWetHelper.OnPadSwap(apparel.Wearer);
            }
        };
    }

    public override string CompInspectStringExtra()
    {
        if (stored <= 0f) return null;
        if (Props.genitalFluids)
            return "MilkCum.AbsorbUnderwearFill".Translate(FillRatio.ToStringPercent());
        return "MilkCum.AbsorbFill".Translate(stored.ToString("F2"), Props.capacity.ToString("F2"));
    }

    public float TryAbsorbGenitalLeak(float amount)
    {
        if (!Props.genitalFluids || amount <= 0f) return amount;
        return TryAbsorb(amount);
    }
}
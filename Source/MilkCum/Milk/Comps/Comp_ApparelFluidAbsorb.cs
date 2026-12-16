using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;

public class CompProperties_ApparelFluidAbsorb : CompProperties
{
    public float capacity = 0.45f;
    public bool milkOnly = true;

    public CompProperties_ApparelFluidAbsorb() => compClass = typeof(Comp_ApparelFluidAbsorb);
}

public class Comp_ApparelFluidAbsorb : ThingComp
{
    float stored;

    CompProperties_ApparelFluidAbsorb Props => (CompProperties_ApparelFluidAbsorb)props;
    public bool AbsorbsMilk => Props.milkOnly;
    public float FillRatio => Props.capacity > 0f ? stored / Props.capacity : 0f;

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
        if (parent is not Apparel || FillRatio < 0.75f) yield break;
        yield return new Command_Action
        {
            defaultLabel = "MilkCum.AbsorbSwapPad".Translate(),
            defaultDesc = "MilkCum.AbsorbSwapPadDesc".Translate(FillRatio.ToStringPercent()),
            icon = TexButton.Copy,
            action = () => stored = 0f
        };
    }

    public override string CompInspectStringExtra()
    {
        if (stored <= 0f) return null;
        return "MilkCum.AbsorbFill".Translate(stored.ToString("F2"), Props.capacity.ToString("F2"));
    }
}
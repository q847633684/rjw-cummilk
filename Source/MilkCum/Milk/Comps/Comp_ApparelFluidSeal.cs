using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;

public class CompProperties_ApparelFluidSeal : CompProperties
{
    public float divertFrac = 0.85f;

    public CompProperties_ApparelFluidSeal() => compClass = typeof(Comp_ApparelFluidSeal);
}

/// <summary>封闭导流：大部分溢奶不落地，导入泵/集液缓冲。</summary>
public class Comp_ApparelFluidSeal : ThingComp
{
    CompProperties_ApparelFluidSeal Props => (CompProperties_ApparelFluidSeal)props;

    public float InterceptMilk(Pawn wearer, float amount)
    {
        if (amount <= 0f) return amount;
        float frac = Mathf.Clamp01(Props.divertFrac);
        float diverted = amount * frac;
        float pass = amount - diverted;
        if (diverted > 0f && wearer != null)
            wearer.CompMilkCumMilkable()?.CaptureDivertedOverflow(diverted);
        return pass;
    }
}
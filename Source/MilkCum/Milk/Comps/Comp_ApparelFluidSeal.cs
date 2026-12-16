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

/// <summary>封闭导流：大部分溢奶不落地，穿着泵时路由床边站。</summary>
public class Comp_ApparelFluidSeal : ThingComp
{
    CompProperties_ApparelFluidSeal Props => (CompProperties_ApparelFluidSeal)props;

    public float InterceptMilk(float amount)
    {
        if (amount <= 0f) return amount;
        float pass = amount * (1f - Mathf.Clamp01(Props.divertFrac));
        return pass;
    }
}
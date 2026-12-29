using MilkCum.Milk.Helpers;
using Verse;

namespace MilkCum.Milk.Comps;

public class HediffCompProperties_MilkCumBodyFluid : HediffCompProperties
{
    public HediffCompProperties_MilkCumBodyFluid() => compClass = typeof(HediffComp_MilkCumBodyFluid);
}

/// <summary>体表三液读数的存档与悬停；不叠移速/心情惩罚。</summary>
public class HediffComp_MilkCumBodyFluid : HediffComp
{
    float milk01;
    float cum01;
    float girl01;

    public BodyFluidVisualHelper.Levels Levels =>
        new() { Milk01 = milk01, Cum01 = cum01, GirlCum01 = girl01 };

    public void SetLevels(BodyFluidVisualHelper.Levels l)
    {
        milk01 = l.Milk01;
        cum01 = l.Cum01;
        girl01 = l.GirlCum01;
    }

    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_Values.Look(ref milk01, "MilkCum.BodyFluid.Milk", 0f);
        Scribe_Values.Look(ref cum01, "MilkCum.BodyFluid.Cum", 0f);
        Scribe_Values.Look(ref girl01, "MilkCum.BodyFluid.Girl", 0f);
    }

    public override string CompTipStringExtra =>
        "MilkCum.BodyFluidTip".Translate(
            milk01.ToStringPercent("F0"),
            cum01.ToStringPercent("F0"),
            girl01.ToStringPercent("F0"));
}
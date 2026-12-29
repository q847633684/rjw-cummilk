using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;

namespace BodyFluid.Gear;

public class CompProperties_ApparelFluidAbsorb : CompProperties
{
    public float capacity = 0.45f;
    public bool milkOnly = true;
    /// <summary>吸收内裤：下身精液/潮吹液等（非奶）。</summary>
    public bool genitalFluids;

    public CompProperties_ApparelFluidAbsorb() => compClass = typeof(Comp_ApparelFluidAbsorb);
}

public class Comp_ApparelFluidAbsorb : ThingComp
{
    float storedLeft;
    float storedRight;

    CompProperties_ApparelFluidAbsorb Props => (CompProperties_ApparelFluidAbsorb)props;
    public bool AbsorbsMilk => Props.milkOnly && !Props.genitalFluids;
    public bool AbsorbsGenital => Props.genitalFluids;
    float SideCapacity => Props.capacity > 0f ? Props.capacity * 0.5f : 0f;
    public float Stored => storedLeft + storedRight;
    public float FillRatio => Props.capacity > 0f ? Stored / Props.capacity : 0f;
    public float FillRatioLeft => SideCapacity > 0f ? storedLeft / SideCapacity : 0f;
    public float FillRatioRight => SideCapacity > 0f ? storedRight / SideCapacity : 0f;

    public void ClearStored()
    {
        storedLeft = 0f;
        storedRight = 0f;
    }

    public float TryAbsorb(float amount)
    {
        if (amount <= 0f || Props.capacity <= 0f) return amount;
        float room = Props.capacity - Stored;
        if (room <= 0f) return amount;
        float take = Mathf.Min(room, amount);
        float half = take * 0.5f;
        float takeL = Mathf.Min(half, SideCapacity - storedLeft);
        float takeR = Mathf.Min(take - takeL, SideCapacity - storedRight);
        if (takeL + takeR < take)
            takeL = Mathf.Min(take - takeR, SideCapacity - storedLeft);
        storedLeft += takeL;
        storedRight += takeR;
        return amount - (takeL + takeR);
    }

    /// <summary>溢奶按侧漏量灌垫；返回未吸收量。</summary>
    public float TryAbsorbMilkByLeak(float amount, float leakLeft, float leakRight)
    {
        if (!AbsorbsMilk || amount <= 0f || Props.capacity <= 0f) return amount;
        float leakSum = leakLeft + leakRight;
        if (leakSum > 1e-6f)
        {
            float wantL = amount * (leakLeft / leakSum);
            float wantR = amount - wantL;
            float takeL = Mathf.Min(wantL, Mathf.Max(0f, SideCapacity - storedLeft));
            float takeR = Mathf.Min(wantR, Mathf.Max(0f, SideCapacity - storedRight));
            float used = takeL + takeR;
            storedLeft += takeL;
            storedRight += takeR;
            return amount - used;
        }
        return TryAbsorb(amount);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref storedLeft, "BodyFluid.AbsorbStoredLeft", 0f);
        Scribe_Values.Look(ref storedRight, "BodyFluid.AbsorbStoredRight", 0f);
    }

    public override string CompInspectStringExtra()
    {
        if (Stored <= 0f) return null;
        if (Props.genitalFluids)
            return "BodyFluid.AbsorbUnderwearFill".Translate(FillRatio.ToStringPercent());
        return "BodyFluid.AbsorbFill".Translate(Stored.ToString("F2"), Props.capacity.ToString("F2"));
    }

    public float TryAbsorbGenitalLeak(float amount)
    {
        if (!Props.genitalFluids || amount <= 0f) return amount;
        return TryAbsorb(amount);
    }
}
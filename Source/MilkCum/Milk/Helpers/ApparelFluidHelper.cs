using MilkCum.Milk.Comps;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>防溢吸收、封闭导流、刺激喷乳服饰；接溢出与泵，不按计时抽池。</summary>
public static class ApparelFluidHelper
{
    public static float GetLactationStimFlowMult(Pawn pawn)
    {
        float m = 1f;
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return m;
        for (int i = 0; i < worn.Count; i++)
        {
            var stim = worn[i]?.TryGetComp<Comp_ApparelLactationStim>();
            if (stim != null) m *= stim.FlowMult;
        }
        return Mathf.Clamp(m, 1f, 1.12f);
    }

    public static float GetLactationStimLetdownMult(Pawn pawn)
    {
        float m = 1f;
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return m;
        for (int i = 0; i < worn.Count; i++)
        {
            var stim = worn[i]?.TryGetComp<Comp_ApparelLactationStim>();
            if (stim != null) m *= stim.LetdownMult;
        }
        return Mathf.Clamp(m, 1f, 1.15f);
    }

    /// <summary>穿着未满的乳垫时，溢奶应先被垫吸收而非表现成外漏。</summary>
    public static bool HasMilkAbsorbWithRoom(Pawn pawn)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return false;
        for (int i = 0; i < worn.Count; i++)
        {
            var pad = worn[i]?.TryGetComp<Comp_ApparelFluidAbsorb>();
            if (pad == null || !pad.AbsorbsMilk) continue;
            if (pad.FillRatio < 0.999f) return true;
        }
        return false;
    }

    /// <summary>溢奶落地前扣减；返回仍应落地的量。</summary>
    public static float AbsorbMilkOverflow(Pawn pawn, float amount)
    {
        if (pawn == null || amount <= 0f) return amount;
        var worn = pawn.apparel?.WornApparel;
        if (worn == null) return amount;
        float remaining = amount;
        for (int i = 0; i < worn.Count && remaining > 0f; i++)
        {
            var pad = worn[i]?.TryGetComp<Comp_ApparelFluidAbsorb>();
            if (pad == null || !pad.AbsorbsMilk) continue;
            remaining = pad.TryAbsorb(remaining);
        }
        return remaining;
    }

    /// <summary>下身泄漏污物当量吸收；返回仍应生成污物的量。</summary>
    public static float AbsorbGenitalLeakAmount(Pawn pawn, float filthAmount)
    {
        if (pawn == null || filthAmount <= 0f) return filthAmount;
        var worn = pawn.apparel?.WornApparel;
        if (worn == null) return filthAmount;
        float remaining = filthAmount;
        for (int i = 0; i < worn.Count && remaining > 0f; i++)
        {
            var pad = worn[i]?.TryGetComp<Comp_ApparelFluidAbsorb>();
            if (pad == null || !pad.AbsorbsGenital) continue;
            remaining = pad.TryAbsorbGenitalLeak(remaining);
        }
        return remaining;
    }

    /// <summary>封闭：压溢奶污物，并尝试导流到床边站/泵管网。</summary>
    public static float SealMilkOverflow(Pawn pawn, float amount)
    {
        if (pawn == null || amount <= 0f) return amount;
        var worn = pawn.apparel?.WornApparel;
        if (worn == null) return amount;
        float remaining = amount;
        for (int i = 0; i < worn.Count && remaining > 0f; i++)
        {
            var seal = worn[i]?.TryGetComp<Comp_ApparelFluidSeal>();
            if (seal == null) continue;
            remaining = seal.InterceptMilk(pawn, remaining);
        }
        return remaining;
    }
}
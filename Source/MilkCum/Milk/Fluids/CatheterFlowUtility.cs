using System.Collections.Generic;
using MilkCum.Compat;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Fluids;

/// <summary>导尿管开阀后的高低挂流动（重力引流 / 重力灌入）。</summary>
public static class CatheterFlowUtility
{
    // Rare tick = 250；约每小时游戏内推一次可见量
    const float DrainPerRare = 0.04f;
    const float InfusePerRare = 0.035f;

    public static void TickCatheter(Pawn pawn, int rareTicks)
    {
        if (pawn == null) return;
        if (!CatheterUtility.TryGetActiveCatheter(pawn, out bool valveOpen, out _, out Thing bagThing, out var hang))
            return;
        if (!valveOpen || hang == BagHangPosition.None) return;

        float scale = Mathf.Max(1f, rareTicks / 250f);
        if (hang == BagHangPosition.LowDrain)
            TickDrain(pawn, bagThing, DrainPerRare * scale);
        else if (hang == BagHangPosition.HighInfuse)
            TickInfuse(pawn, bagThing, InfusePerRare * scale);
    }

    static void TickDrain(Pawn pawn, Thing bagThing, float amount)
    {
        if (amount <= 0f) return;
        Comp_SterileBag bag = bagThing?.TryGetComp<Comp_SterileBag>();
        if (bag != null && bag.IsFull) return; // 满袋停排

        // 先排腔室灌注液，再排「原生尿」记为 Urine
        var bladder = FluidInfusionUtility.TryGet(pawn, FluidInfusionChamber.Bladder);
        float left = amount;
        if (bladder != null && bladder.TotalAmount > 0f)
        {
            while (left > 0.0001f && bladder.TotalAmount > 0f)
            {
                float took = bladder.TakeFluid(InfusedFluidKind.None, left, out var kind, out var src);
                if (took <= 0f) break;
                left -= took;
                if (bag != null)
                {
                    float stored = bag.Add(kind, took, src); // 保留液体原本的产主
                    if (stored < took - 0.0001f)
                    {
                        // 装不下：退回并停
                        bladder.AddFluid(kind, took - stored, src);
                        return;
                    }
                }
                else
                {
                    // 无袋：轻微污染
                    try
                    {
                        if (pawn.Map != null)
                            FilthMaker.TryMakeFilth(pawn.Position, pawn.Map, ThingDefOf.Filth_Dirt, 1);
                    }
                    catch { }
                }
            }
        }

        if (left <= 0.0001f) return;

        // 原生尿：尝试压低 DBH 膀胱需求，并记 Urine 入袋
        float urine = left;
        if (bag != null)
        {
            float stored = bag.Add(InfusedFluidKind.Urine, urine, pawn);
            if (stored > 0f)
                DubsBadHygieneCompat.TryRelieveBladder(pawn, stored);
        }
        else
        {
            DubsBadHygieneCompat.TryRelieveBladder(pawn, urine * 0.5f);
            try
            {
                if (pawn.Map != null)
                    FilthMaker.TryMakeFilth(pawn.Position, pawn.Map, ThingDefOf.Filth_Dirt, 1);
            }
            catch { }
        }
    }

    static void TickInfuse(Pawn pawn, Thing bagThing, float amount)
    {
        Comp_SterileBag bag = bagThing?.TryGetComp<Comp_SterileBag>();
        if (bag == null || bag.IsEmpty || amount <= 0f) return;

        var nano = NanoBodysuitUtility.GetWornComp(pawn);
        bool nanoBuiltInPlug = nano != null && nano.AddedPlug;

        var targets = new List<HediffComp_FluidInfusion>(3);
        var targetChambers = new List<FluidInfusionChamber>(3);

        var bladder = FluidInfusionUtility.Ensure(pawn, FluidInfusionChamber.Bladder);
        if (bladder != null && bladder.TotalAmount < 0.999f)
        {
            targets.Add(bladder);
            targetChambers.Add(FluidInfusionChamber.Bladder);
        }

        // 内置管路不受下体锁阻挡，仅避开外部阴道塞
        if (!FluidInfusionUtility.HasVaginalPlug(pawn))
        {
            var womb = FluidInfusionUtility.Ensure(pawn, FluidInfusionChamber.Womb);
            if (womb != null && womb.TotalAmount < 0.999f)
            {
                targets.Add(womb);
                targetChambers.Add(FluidInfusionChamber.Womb);
            }
        }

        // 活体衣本体内置肛塞允许内部管路灌入；外部封堵仍跳过
        if (nanoBuiltInPlug || !FluidInfusionUtility.IsChamberSealed(pawn, FluidInfusionChamber.Anus))
        {
            var anus = FluidInfusionUtility.Ensure(pawn, FluidInfusionChamber.Anus);
            if (anus != null && anus.TotalAmount < 0.999f)
            {
                targets.Add(anus);
                targetChambers.Add(FluidInfusionChamber.Anus);
            }
        }

        if (targets.Count == 0) return;

        float perChamber = amount / targets.Count;
        for (int t = 0; t < targets.Count; t++)
        {
            if (bag.IsEmpty) break;
            var chamber = targets[t];
            var kindChamber = targetChambers[t];
            float room = 1f - chamber.TotalAmount;
            float want = Mathf.Min(perChamber, room);
            if (want <= 0.0001f) continue;

            var batch = bag.TakeProportional(want);
            for (int i = 0; i < batch.Count; i++)
            {
                var (kind, took, src) = batch[i];
                if (took <= 0f) continue;
                float added = chamber.AddFluid(kind, took, src); // 保留液体原本的产主
                if (added < took)
                    bag.Add(kind, took - added, src); // 退回
                if (kindChamber == FluidInfusionChamber.Bladder && kind == InfusedFluidKind.Urine)
                    DubsBadHygieneCompat.TryAddBladderPressure(pawn, added);
                if (kind == InfusedFluidKind.LivingLatex && src != null)
                    FluidInfusionUtility.RefreshLatexInfusionBuffs(pawn, src);
            }
        }
    }
}

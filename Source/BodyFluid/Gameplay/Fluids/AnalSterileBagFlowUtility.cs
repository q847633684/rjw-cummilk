using BodyFluid.RJW;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Fluids;

/// <summary>仅肛塞外接袋时：高低挂只作用于后庭腔室。</summary>
public static class AnalSterileBagFlowUtility
{
    const float DrainPerRare = 0.04f;
    const float InfusePerRare = 0.035f;

    public static void Tick(Pawn pawn, int rareTicks)
    {
        if (pawn == null) return;
        GameComponent_AnalSterileBag.ClearIfInvalid(pawn);
        if (!GameComponent_AnalSterileBag.IsFlowActive(pawn, out var hang)) return;
        if (!GameComponent_AnalSterileBag.TryGetPort(pawn, out Thing bagThing, out _)) return;

        float scale = Mathf.Max(1f, rareTicks / 250f);
        if (hang == BagHangPosition.LowDrain)
            TickDrainAnus(pawn, bagThing, DrainPerRare * scale);
        else if (hang == BagHangPosition.HighInfuse)
            TickInfuseAnus(pawn, bagThing, InfusePerRare * scale);
    }

    static void TickDrainAnus(Pawn pawn, Thing bagThing, float amount)
    {
        if (amount <= 0f) return;
        Comp_SterileBag bag = bagThing?.TryGetComp<Comp_SterileBag>();
        if (bag != null && bag.IsFull) return;

        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornCompForPart(pawn, NanoBodysuitQueryPart.Anus);
        bool nanoPlug = nano != null && nano.AddedPlug;
        if (!nanoPlug && FluidInfusionUtility.IsChamberSealed(pawn, FluidInfusionChamber.Anus)) return;

        var anus = FluidInfusionUtility.TryGet(pawn, FluidInfusionChamber.Anus);
        if (anus == null || anus.TotalAmount <= 0f) return;

        float left = amount;
        while (left > 0.0001f && anus.TotalAmount > 0f)
        {
            float took = anus.TakeFluid(InfusedFluidKind.None, left, out var kind, out var src);
            if (took <= 0f) break;
            left -= took;
            if (bag != null)
            {
                float stored = bag.Add(kind, took, src);
                if (stored < took - 0.0001f)
                {
                    anus.AddFluid(kind, took - stored, src);
                    return;
                }
            }
            else if (pawn.Map != null)
                FilthMaker.TryMakeFilth(pawn.Position, pawn.Map, RJWSexPartExtensions.ResolveLeakFilthDef(pawn, kind, src), 1);
        }
    }

    static void TickInfuseAnus(Pawn pawn, Thing bagThing, float amount)
    {
        Comp_SterileBag bag = bagThing?.TryGetComp<Comp_SterileBag>();
        if (bag == null || bag.IsEmpty || amount <= 0f) return;

        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornCompForPart(pawn, NanoBodysuitQueryPart.Anus);
        bool nanoPlug = nano != null && nano.AddedPlug;
        if (!nanoPlug && FluidInfusionUtility.IsChamberSealed(pawn, FluidInfusionChamber.Anus)) return;

        float room = 0f;
        var entries = bag.EntriesForProducerPurge;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (e == null || e.amount <= 0.0001f) continue;
            float r = FluidInfusionUtility.GetChamberRoom(pawn, FluidInfusionChamber.Anus, e.kind);
            if (r > room) room = r;
        }
        if (room <= 0.0001f) return;

        float want = Mathf.Min(amount, room);
        var batch = bag.TakeProportional(want);
        for (int i = 0; i < batch.Count; i++)
        {
            var (kind, took, src) = batch[i];
            if (took <= 0f) continue;
            float added = FluidInfusionUtility.AddFluid(pawn, FluidInfusionChamber.Anus, kind, took, src);
            if (added < took - 0.0001f)
                bag.Add(kind, took - added, src);
        }
    }
}
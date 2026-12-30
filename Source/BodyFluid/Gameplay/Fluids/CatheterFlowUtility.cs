using System.Collections.Generic;
using BodyFluid.Compat;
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

/// <summary>导尿管开阀后的高低挂流动（重力引流 / 重力灌入）。</summary>
public static class CatheterFlowUtility
{
    // Rare tick = 250；按 1000 mL 膀胱对齐 DefaultTransferMlPerHour = 100 mL/h（每小时 10 个 Rare tick）
    const float DrainPerRare = 0.04f;
    const float InfusePerRare = 0.01f;
    static readonly Dictionary<int, int> LastFlowTick = new();

    internal static void ClearTransientCaches()
    {
        LastFlowTick.Clear();
    }

    public static void TickCatheter(Pawn pawn, int rareTicks)
    {
        if (pawn == null) return;
        int now = Find.TickManager?.TicksGame ?? 0;
        if (LastFlowTick.TryGetValue(pawn.thingIDNumber, out int last) && last == now) return;
        LastFlowTick[pawn.thingIDNumber] = now;
        GameComponent_AnalSterileBag.ClearIfInvalid(pawn);
        if (GameComponent_AnalSterileBag.IsFlowActive(pawn, out _)
            && CatheterUtility.GetWornCatheterComp(pawn) == null
            && !(NanoBodysuitUtility.GetWornCompForPart(pawn, NanoBodysuitQueryPart.Bladder)?.HasBuiltInCatheter == true))
        {
            AnalSterileBagFlowUtility.Tick(pawn, rareTicks);
            return;
        }

        if (!CatheterUtility.IsFlowPathActive(pawn, out var hang)) return;
        if (!CatheterUtility.TryGetActiveCatheter(pawn, out _, out _, out Thing bagThing, out _)) return;

        float scale = Mathf.Max(1f, rareTicks / 250f);
        if (hang == BagHangPosition.LowDrain)
            TickDrain(pawn, bagThing, DrainPerRare * scale);
        else if (hang == BagHangPosition.HighInfuse)
            TickInfuse(pawn, bagThing, InfusePerRare * scale);
    }

    static float ResolveUrethraFlowCoeff(Pawn pawn)
    {
        Comp_PawnAnatomy anat = pawn?.GetAnatomyComp();
        if (anat == null) return 1f;
        if (!anat.HasActiveNodes && pawn.RaceProps?.Humanlike == true && !pawn.Dead)
            anat.SyncFromRjwParts();
        if (!anat.HasActiveNodes) return 1f;
        float coeff = anat.GetActiveUrethraFlowCoeff();
        return coeff > 0.01f ? coeff : 1f;
    }

    static void TickDrain(Pawn pawn, Thing bagThing, float amount)
    {
        if (amount <= 0f) return;
        Comp_SterileBag bag = bagThing?.TryGetComp<Comp_SterileBag>();
        if (bag != null && bag.IsFull) return; // 满袋停排

        var nano = NanoBodysuitUtility.GetWornComp(pawn);
        bool nanoBuiltInPlug = nano != null && nano.AddedPlug;

        // 低挂引流同步开放膀胱/子宫/后庭（避开外部塞子，活体衣内置肛塞放行）
        var drainChambers = new List<(FluidInfusionChamber ch, HediffComp_FluidInfusion comp)>(3);
        var bladder = FluidInfusionUtility.TryGet(pawn, FluidInfusionChamber.Bladder);
        if (bladder != null && bladder.TotalAmount > 0f)
            drainChambers.Add((FluidInfusionChamber.Bladder, bladder));
        if (!FluidInfusionUtility.HasVaginalPlug(pawn))
        {
            var womb = FluidInfusionUtility.TryGet(pawn, FluidInfusionChamber.Womb);
            if (womb != null && womb.TotalAmount > 0f)
                drainChambers.Add((FluidInfusionChamber.Womb, womb));
        }
        if (nanoBuiltInPlug || !FluidInfusionUtility.IsChamberSealed(pawn, FluidInfusionChamber.Anus))
        {
            var anus = FluidInfusionUtility.TryGet(pawn, FluidInfusionChamber.Anus);
            if (anus != null && anus.TotalAmount > 0f)
                drainChambers.Add((FluidInfusionChamber.Anus, anus));
        }

        float leftMl = amount * Comp_SterileBag.CapacityMl;
        float bagCapMl = bag != null ? bag.TotalCapacityMl : Comp_SterileBag.CapacityMl;
        float urethraFlowCoeff = ResolveUrethraFlowCoeff(pawn);
        for (int c = 0; c < drainChambers.Count && leftMl > 0.01f; c++)
        {
            var (ch, chComp) = drainChambers[c];
            float chCapMl = Mathf.Max(1f, FluidInfusionUtility.GetChamberCapacityMl(pawn, ch));
            while (leftMl > 0.01f && chComp.TotalAmount > 0f)
            {
                float chSpeed = RJWSexPartExtensions.GetChamberFlowSpeedMult(pawn, ch);
                if (ch == FluidInfusionChamber.Bladder)
                    chSpeed *= urethraFlowCoeff;
                float wantChamber = (leftMl * chSpeed) / chCapMl;
                float tookChamber = chComp.TakeFluid(InfusedFluidKind.None, wantChamber, out var kind, out var src);
                if (tookChamber <= 0f) break;
                float tookMl = tookChamber * chCapMl;
                leftMl -= tookMl / Mathf.Max(0.01f, chSpeed);
                if (bag != null)
                {
                    float bagWant = tookMl / bagCapMl;
                    float storedBag = bag.Add(kind, bagWant, src); // 保留液体原本的产主，按 mL 守恒换算
                    if (storedBag < bagWant - 0.0001f)
                    {
                        float unstoredMl = (bagWant - storedBag) * bagCapMl;
                        chComp.AddFluid(kind, unstoredMl / chCapMl, src); // 失败回滚原腔室，避免旧档残留 Cum 被重路由
                        return;
                    }
                }
                else
                {
                    try
                    {
                        if (pawn.Map != null)
                            FilthMaker.TryMakeFilth(pawn.Position, pawn.Map, RJWSexPartExtensions.ResolveLeakFilthDef(pawn, kind, src), 1);
                    }
                    catch { }
                }
            }
        }

        float left = leftMl / Comp_SterileBag.CapacityMl;
        if (left <= 0.0001f) return;

        // 原生尿：仅 DBH 且膀胱未空时才产尿；速度随原版肾脏过滤（BloodFiltration）缩放。
        if (!DubsBadHygieneCompat.HasDrainableUrine(pawn)) return;
        float filtScale = RjwOrificeMath.ComputeBloodFiltrationScale(
            pawn.health?.capacities?.GetLevel(PawnCapacityDefOf.BloodFiltration) ?? 1f);
        float urineMl = leftMl * filtScale * urethraFlowCoeff;
        float urineBag = urineMl / bagCapMl;
        if (bag != null)
        {
            float stored = bag.Add(InfusedFluidKind.Urine, urineBag, pawn);
            if (stored > 0f)
                DubsBadHygieneCompat.TryRelieveBladder(pawn, (stored * bagCapMl) / Comp_SterileBag.CapacityMl);
        }
        else
        {
            DubsBadHygieneCompat.TryRelieveBladder(pawn, (urineMl / Comp_SterileBag.CapacityMl) * 0.5f);
            try
            {
                if (pawn.Map != null)
                    FilthMaker.TryMakeFilth(pawn.Position, pawn.Map, RJWSexPartExtensions.ResolveLeakFilthDef(pawn, InfusedFluidKind.Urine, pawn), 1);
            }
            catch (System.Exception ex)
            {
                Log.WarningOnce($"[BodyFluid] Catheter urine filth failed: {ex.Message}", 0x43415455);
            }
        }
    }

    static void TickInfuse(Pawn pawn, Thing bagThing, float amount)
    {
        Comp_SterileBag bag = bagThing?.TryGetComp<Comp_SterileBag>();
        if (bag == null || bag.IsEmpty || amount <= 0f) return;

        var nano = NanoBodysuitUtility.GetWornComp(pawn);
        bool nanoBuiltInPlug = nano != null && nano.AddedPlug;

        var targetChambers = new List<FluidInfusionChamber>(3);
        var targetRooms = new List<float>(3);

        float MaxRoomForBag(FluidInfusionChamber ch)
        {
            float max = 0f;
            var entries = bag.EntriesForProducerPurge;
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e == null || e.amount <= 0.0001f) continue;
                float r = FluidInfusionUtility.GetChamberRoom(pawn, ch, e.kind);
                if (r > max) max = r;
            }
            return max;
        }

        float bladderRoom = MaxRoomForBag(FluidInfusionChamber.Bladder);
        if (bladderRoom > 0.0001f)
        {
            targetChambers.Add(FluidInfusionChamber.Bladder);
            targetRooms.Add(bladderRoom);
        }

        // 内置管路不受下体锁阻挡，仅避开外部阴道塞；且须有阴道（防止男性往不存在子宫灌注）
        if (!FluidInfusionUtility.HasVaginalPlug(pawn) && FluidInfusionUtility.FindPart(pawn, FluidInfusionChamber.Womb) != null)
        {
            float wombRoom = MaxRoomForBag(FluidInfusionChamber.Womb);
            if (wombRoom > 0.0001f)
            {
                targetChambers.Add(FluidInfusionChamber.Womb);
                targetRooms.Add(wombRoom);
            }
        }

        // 活体衣本体内置肛塞允许内部管路灌入；外部封堵仍跳过
        if (nanoBuiltInPlug || !FluidInfusionUtility.IsChamberSealed(pawn, FluidInfusionChamber.Anus))
        {
            float anusRoom = MaxRoomForBag(FluidInfusionChamber.Anus);
            if (anusRoom > 0.0001f)
            {
                targetChambers.Add(FluidInfusionChamber.Anus);
                targetRooms.Add(anusRoom);
            }
        }

        if (targetChambers.Count == 0) return;

        float perChamberMl = (amount * Comp_SterileBag.CapacityMl) / targetChambers.Count;
        float bagCapMl = bag.TotalCapacityMl;
        float urethraFlowCoeff = ResolveUrethraFlowCoeff(pawn);
        for (int t = 0; t < targetChambers.Count; t++)
        {
            if (bag.IsEmpty) break;
            var kindChamber = targetChambers[t];
            float chCapMl = Mathf.Max(1f, FluidInfusionUtility.GetChamberCapacityMl(pawn, kindChamber));
            float roomMl = targetRooms[t] * chCapMl;
            float chSpeed = RJWSexPartExtensions.GetChamberFlowSpeedMult(pawn, kindChamber);
            if (kindChamber == FluidInfusionChamber.Bladder)
                chSpeed *= urethraFlowCoeff;
            float wantMl = Mathf.Min(perChamberMl * chSpeed, roomMl);
            float wantBag = wantMl / bagCapMl;
            if (wantBag <= 0.0001f) continue;

            var batch = bag.TakeProportional(wantBag);
            for (int i = 0; i < batch.Count; i++)
            {
                var (kind, tookBag, src) = batch[i];
                if (tookBag <= 0f) continue;
                float tookMl = tookBag * bagCapMl;
                float chamberWant = tookMl / chCapMl;
                // 统一经 FluidInfusionUtility.AddFluid 分流（精液→Cumflation/Stuffing，其他→对应腔室），按绝对 mL 守恒
                float addedChamber = FluidInfusionUtility.AddFluid(pawn, kindChamber, kind, chamberWant, src);
                if (addedChamber < chamberWant - 0.0001f)
                {
                    float unaddedMl = (chamberWant - addedChamber) * chCapMl;
                    bag.Add(kind, unaddedMl / bagCapMl, src); // 精确退回未存入部分
                }
                if (kindChamber == FluidInfusionChamber.Bladder && kind == InfusedFluidKind.Urine && addedChamber > 0f)
                {
                    float addedMl = addedChamber * chCapMl;
                    DubsBadHygieneCompat.TryAddBladderPressure(pawn, addedMl / Comp_SterileBag.CapacityMl);
                }
            }
        }
    }
}

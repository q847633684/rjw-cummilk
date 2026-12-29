using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>手挤/吸奶进行中：成人胸口短促溅出奶滴；池与 Charge 皆空则不再生成。</summary>
public static class MilkingChestDropVisualHelper
{
    const int IntervalTicks = 12;
    const int ThrustCooldownTicks = 24;
    const float MinNutrition = 0.02f;

    internal static readonly Dictionary<int, int> LastThrustDropTick = new();

    internal static void ClearTransientCaches() => LastThrustDropTick.Clear();

    public static bool ShouldShow(Pawn producer)
    {
        if (producer?.Map == null || !producer.Spawned || producer.Dead) return false;
        if (!producer.RaceProps.Humanlike || !producer.IsLactating()) return false;
        Comp_BodyFluidMilkable comp = producer.Comp_BodyFluidMilkable();
        return comp != null && comp.TotalNutrition() > MinNutrition;
    }

    /// <param name="sessionTick">会话内累计 tick，用于节流。</param>
    public static void TryTickSession(Pawn producer, int sessionTick)
    {
        if (!ShouldShow(producer)) return;
        if (sessionTick % IntervalTicks != 0) return;
        if (!Rand.Chance(0.7f)) return;
        SpawnDrop(producer, Rand.Bool);
    }

    /// <summary>Rimworld Animations 抽插节拍微粒：充盈度 ≥ 45% 且至少一侧乳头完好时偶发轻溅奶滴。</summary>
    public static void TrySpawnThrustDrop(Pawn producer)
    {
        if (!ShouldShow(producer)) return;
        if (!producer.HasAnyIntactNipple()) return;
        Comp_BodyFluidMilkable comp = producer.Comp_BodyFluidMilkable();
        if (comp == null || comp.GetCombinedFill01() < 0.45f) return;

        int id = producer.thingIDNumber;
        int now = Find.TickManager?.TicksGame ?? 0;
        if (id != 0 && LastThrustDropTick.TryGetValue(id, out int last) && now >= last && now - last < ThrustCooldownTicks)
            return;
        if (!Rand.Chance(0.65f)) return;

        bool side = Rand.Bool;
        if (producer.HasRealBreastLeafParts() && producer.IsNippleSideMissing(side))
            side = !side;
        if (producer.HasRealBreastLeafParts() && producer.IsNippleSideMissing(side))
            return;

        if (id != 0) LastThrustDropTick[id] = now;
        SpawnDrop(producer, side);
    }

    static void SpawnDrop(Pawn producer, bool leftSide)
    {
        FleckDef fleck = BodyFluidDefOf.BodyFluid_MilkChestDrop;
        if (fleck == null) return;

        Vector3 chest = ChestWorldPos(producer, leftSide);
        FleckCreationData data = FleckMaker.GetDataStatic(chest, producer.Map, fleck, Rand.Range(0.4f, 0.82f));
        float facing = producer.Rotation.AsAngle;
        data.velocityAngle = facing + Rand.Range(-38f, 38f) + (leftSide ? -14f : 14f);
        data.velocitySpeed = Rand.Range(0.28f, 0.58f);
        data.rotation = Rand.Range(0f, 360f);
        producer.Map.flecks.CreateFleck(data);
    }

    static Vector3 ChestWorldPos(Pawn pawn, bool leftSide)
    {
        Vector3 basePos = pawn.DrawPos;
        Vector3 facing = pawn.Rotation.FacingCell.ToVector3();
        Vector3 right = new Vector3(facing.z, 0f, -facing.x);
        if (right.sqrMagnitude > 1e-6f) right.Normalize();
        float side = leftSide ? -0.075f : 0.075f;
        float y = AltitudeLayer.MoteOverhead.AltitudeFor();
        return new Vector3(
            basePos.x + facing.x * 0.2f + right.x * side + Rand.Range(-0.028f, 0.028f),
            y,
            basePos.z + facing.z * 0.2f + right.z * side + Rand.Range(-0.028f, 0.028f));
    }
}
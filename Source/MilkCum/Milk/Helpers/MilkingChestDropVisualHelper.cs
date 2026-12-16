using MilkCum.Core;
using MilkCum.Milk.Comps;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>手挤/吸奶进行中：成人胸口短促溅出奶滴；池与 Charge 皆空则不再生成。</summary>
public static class MilkingChestDropVisualHelper
{
    const int IntervalTicks = 12;
    const float MinNutrition = 0.02f;

    public static bool ShouldShow(Pawn producer)
    {
        if (producer?.Map == null || !producer.Spawned || producer.Dead || !producer.IsAdult()) return false;
        if (!producer.RaceProps.Humanlike || !producer.IsLactating()) return false;
        CompMilkCumMilkable comp = producer.CompMilkCumMilkable();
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

    static void SpawnDrop(Pawn producer, bool leftSide)
    {
        FleckDef fleck = MilkCumDefOf.MilkCum_MilkChestDrop;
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
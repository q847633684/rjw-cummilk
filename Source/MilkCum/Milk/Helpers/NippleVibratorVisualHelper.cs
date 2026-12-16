using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

public static class NippleVibratorVisualHelper
{
    public static void MaybeSpawnReactionFleck(Pawn pawn)
    {
        if (pawn?.Map == null || !pawn.Spawned || !Rand.Chance(0.22f)) return;
        Vector3 pos = pawn.DrawPos + new Vector3(Rand.Range(-0.12f, 0.12f), 0f, Rand.Range(-0.06f, 0.14f));
        FleckMaker.ThrowAirPuffUp(pos, pawn.Map);
        if (Rand.Chance(0.15f))
            FleckMaker.ThrowAirPuffUp(pos + new Vector3(0.05f, 0f, 0.04f), pawn.Map);
    }
}
using MilkCum.Milk.Helpers;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Fluids;

/// <summary>对连双方之间画细半透明贴地弧线软管。</summary>
public class MapComponent_CatheterHose : MapComponent
{
    static readonly Color HoseTint = new(0.72f, 0.86f, 0.92f, 0.38f);

    public MapComponent_CatheterHose(Map map) : base(map) { }

    public override void MapComponentUpdate()
    {
        var pawns = map?.mapPawns?.AllPawnsSpawned;
        if (pawns == null) return;
        for (int i = 0; i < pawns.Count; i++)
            DrawIfLinked(pawns[i]);
    }

    void DrawIfLinked(Pawn pawn)
    {
        if (pawn == null || !CatheterLinkUtility.TryGetActiveLink(pawn, out Pawn partner) || partner == null)
            return;
        if (pawn.thingIDNumber > partner.thingIDNumber) return;
        if (partner.Map != map) return;
        float alt = AltitudeLayer.FloorEmplacement.AltitudeFor();
        MilkCumMapVisualHelper.DrawHose(pawn.DrawPos, partner.DrawPos, alt, pawn.thingIDNumber * 0.01f, 0.06f, HoseTint);
    }
}

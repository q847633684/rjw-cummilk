using MilkCum.Milk.Comps;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>乳胶胸/裆开口坐标（与乳胶穿戴贴图 grommet 对齐）；接泵时软管从开口出，不穿过密封衣外表面。</summary>
public static class LatexPortVisualHelper
{
    public enum PortKind
    {
        Chest,
        Crotch,
    }

    public static bool WearingPort(Pawn pawn, PortKind kind)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return false;
        for (int i = 0; i < worn.Count; i++)
        {
            if (worn[i].TryGetComp<Comp_ApparelLatexPort>() is not { } port) continue;
            if (kind == PortKind.Chest && port.ChestPort) return true;
            if (kind == PortKind.Crotch && port.CrotchPort) return true;
        }
        return false;
    }

    public static Vector3 ResolveHoseStart(Pawn pawn, PortKind kind, Vector3 defaultAnchor, float altitude)
    {
        if (TryGetPortWorldPos(pawn, kind, altitude, out Vector3 port))
            return port;
        return defaultAnchor;
    }

    public static bool TryGetPortWorldPos(Pawn pawn, PortKind kind, float altitude, out Vector3 pos)
    {
        pos = default;
        if (pawn == null || !pawn.Spawned || !pawn.IsAdult() || !WearingPort(pawn, kind)) return false;
        Vector3 basePos = pawn.DrawPos;
        basePos.y = altitude;
        pos = basePos + OffsetFor(pawn.Rotation, kind);
        return true;
    }

    /// <summary>与 Scripts/generate_latex_worn_textures.py 南视胸环 0.39/0.61、裆 0.5/0.56 换算到地图格偏移。</summary>
    static Vector3 OffsetFor(Rot4 rot, PortKind kind)
    {
        if (kind == PortKind.Chest)
        {
            if (rot == Rot4.South) return new Vector3(0f, 0f, 0.11f);
            if (rot == Rot4.North) return new Vector3(0f, 0f, -0.1f);
            if (rot == Rot4.East) return new Vector3(0.1f, 0f, 0.07f);
            if (rot == Rot4.West) return new Vector3(-0.1f, 0f, 0.07f);
        }
        else
        {
            if (rot == Rot4.South) return new Vector3(0f, 0f, -0.03f);
            if (rot == Rot4.North) return new Vector3(0f, 0f, -0.13f);
            if (rot == Rot4.East) return new Vector3(0.09f, 0f, -0.05f);
            if (rot == Rot4.West) return new Vector3(-0.09f, 0f, -0.05f);
        }
        return Vector3.zero;
    }
}
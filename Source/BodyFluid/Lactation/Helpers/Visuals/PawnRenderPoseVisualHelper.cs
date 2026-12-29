using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using BodyFluid.Compat;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>做爱姿势 / Onahole 上机时：胸前地图叠层与便携泵节点跟躯干关键帧对齐，躯干隐藏则不画。</summary>
public static class PawnRenderPoseVisualHelper
{
    internal const float ChestSpread = 0.07f;
    internal const float ChestZ = 0.12f;
    const float MaxHorizontalDeltaSq = 4f;

    static readonly FieldInfo OldParmsField = AccessTools.Field(typeof(PawnRenderTree), "oldParms");

    static readonly object ParmsLock = new();
    static int _parmsFrame = -1;
    static readonly Dictionary<int, PawnDrawParms> ParmsByPawnId = new();

    public static void CacheDrawParms(Pawn pawn, PawnDrawParms parms)
    {
        if (pawn == null) return;
        int frame = Time.frameCount;
        lock (ParmsLock)
        {
            if (_parmsFrame != frame)
            {
                ParmsByPawnId.Clear();
                _parmsFrame = frame;
            }

            ParmsByPawnId[pawn.thingIDNumber] = parms;
        }
    }

    /// <summary>地图挂液 / 湿渍是否应跟姿势对齐（仅 Rimworld Animations 开且处于动画或 Onahole 上机）。</summary>
    public static bool ShouldAlign(Pawn pawn)
    {
        if (pawn == null || !RimworldAnimationsCompat.Installed) return false;
        if (OnaholeCompat.Installed && OnaholeCompat.IsPawnBound(pawn)) return true;
        var tree = pawn.Drawer?.renderer?.renderTree;
        if (tree?.currentAnimation != null) return true;
        return RimworldAnimationsCompat.IsPawnAnimating(pawn);
    }

    public static bool ShouldDrawChestOverlay(Pawn pawn)
    {
        if (pawn == null) return true;
        if (!ShouldAlign(pawn)) return true;
        if (!TryGetDrawParms(pawn, out PawnDrawParms parms, out PawnRenderTree tree)) return true;
        if (!tree.TryGetNodeByTag(PawnRenderNodeTagDefOf.Body, out PawnRenderNode body) || body == null) return true;
        if (RimworldAnimationsCompat.IsBodyHidden(tree, body)) return false;
        return body.Worker.CanDrawNow(body, parms);
    }

    public static Rot4 OverlayFacing(Pawn pawn)
    {
        if (TryGetDrawParms(pawn, out PawnDrawParms parms, out _) && parms.facing.IsValid)
            return parms.facing;
        return pawn.Rotation;
    }

    /// <summary>同一渲染 pass 内同步便携泵 SAR 节点与躯干矩阵（站着时为 zero）。</summary>
    public static void SyncApparelForRenderPass(Pawn pawn)
    {
        if (pawn == null || !ShouldAlign(pawn)) return;
        if (!TryGetBodyMatrixDelta(pawn, out Vector3 delta)) delta = Vector3.zero;
        PortablePumpDrawSync.ApplyPoseAlignDelta(pawn, delta);
    }

    /// <summary>胸前/股间局部坐标转世界 XZ（相对 DrawPos，不含 y）。</summary>
    public static Vector3 ChestLocalToWorldDelta(Pawn pawn, Vector3 local)
    {
        if (!ShouldAlign(pawn) || !TryGetDrawParms(pawn, out PawnDrawParms parms, out PawnRenderTree tree))
            return local;
        return BodyLocalToWorldDelta(pawn, parms, tree, local);
    }

    public static Vector3 PelvisLocalToWorldDelta(Pawn pawn, Vector3 local)
        => ChestLocalToWorldDelta(pawn, local);

    static Vector3 BodyLocalToWorldDelta(Pawn pawn, PawnDrawParms parms, PawnRenderTree tree, Vector3 local)
    {
        if (!tree.Resolved || !tree.TryGetNodeByTag(PawnRenderNodeTagDefOf.Body, out PawnRenderNode body)
            || !tree.TryGetMatrix(body, parms, out Matrix4x4 bodyM))
            return local;

        Vector3 root = parms.matrix.MultiplyPoint3x4(Vector3.zero);
        Vector3 animated = bodyM.MultiplyPoint3x4(local) - root;
        if (animated.MagnitudeHorizontalSquared() > MaxHorizontalDeltaSq)
            return local;
        return new Vector3(animated.x, 0f, animated.z);
    }

    static bool TryGetBodyMatrixDelta(Pawn pawn, out Vector3 delta)
    {
        delta = Vector3.zero;
        if (!TryGetDrawParms(pawn, out PawnDrawParms parms, out PawnRenderTree tree)) return false;
        Vector3 center = BodyLocalToWorldDelta(pawn, parms, tree, new Vector3(0f, 0f, ChestZ));
        delta = center - new Vector3(0f, 0f, ChestZ);
        return true;
    }

    public static bool TryGetDrawParms(Pawn pawn, out PawnDrawParms parms, out PawnRenderTree tree)
    {
        parms = default;
        tree = pawn?.Drawer?.renderer?.renderTree;
        if (tree == null) return false;

        int frame = Time.frameCount;
        lock (ParmsLock)
        {
            if (_parmsFrame == frame && ParmsByPawnId.TryGetValue(pawn.thingIDNumber, out parms) && parms.pawn == pawn)
                return true;
        }

        if (tree.Resolved && OldParmsField?.GetValue(tree) is PawnDrawParms old && old.pawn == pawn)
        {
            parms = old;
            return true;
        }

        return false;
    }
}
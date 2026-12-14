using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MilkCum.Core;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>
/// 便携吸奶/吸精/吸阴泵（含带锁）穿戴贴图强制使用 Transparent 着色器，
/// 避免原版与 SAR 默认 Cutout 着色器将半透明罩子裁成 100% 不透明实心块遮挡原器官。
/// </summary>
public static class PortablePumpTransparentShaderPatch
{
    internal static bool HasSizedApparel;

    public static bool IsPortablePump(ThingDef def)
    {
        if (def == null) return false;
        return def == MilkCumDefOf.MilkCum_PortableBreastPump
            || def == MilkCumDefOf.MilkCum_LockedPortableBreastPump
            || def == MilkCumDefOf.MilkCum_PortableCumPump
            || def == MilkCumDefOf.MilkCum_LockedPortableCumPump
            || def == MilkCumDefOf.MilkCum_PortableVaginaPump
            || def == MilkCumDefOf.MilkCum_LockedPortableVaginaPump;
    }

    internal static Graphic ToTransparent(Graphic g)
    {
        if (g == null || string.IsNullOrEmpty(g.path)) return g;
        if (g.Shader == ShaderDatabase.Transparent) return g;
        if (g is Graphic_Multi)
        {
            return GraphicDatabase.Get<Graphic_Multi>(
                g.path,
                ShaderDatabase.Transparent,
                g.drawSize,
                g.color,
                g.colorTwo);
        }
        return g;
    }
}

[HarmonyPatch(typeof(ApparelGraphicRecordGetter), nameof(ApparelGraphicRecordGetter.TryGetGraphicApparel))]
public static class Patch_ApparelGraphicRecordGetter_PortablePumpTransparent
{
    public static void Postfix(Apparel apparel, ref ApparelGraphicRecord rec, ref bool __result)
    {
        if (!__result || apparel == null || !PortablePumpTransparentShaderPatch.IsPortablePump(apparel.def))
            return;
        // 不能在此返回 false 跳过原版节点，否则 PawnRenderTree 不会生成 sourceApparelNode，
        // SAR 也无法接管替换为 ApparelBodyParts 节点。SAR 目录含 Base 贴图时会自动移除原版节点。
        if (rec.graphic != null)
        {
            rec = new ApparelGraphicRecord(
                PortablePumpTransparentShaderPatch.ToTransparent(rec.graphic),
                rec.sourceApparel);
        }
    }
}

/// <summary>
/// 软桥：若加载了 Sized Apparel for RJW，同步将其 ApparelBodyParts 渲染节点的着色器改为 Transparent。
/// </summary>
[HarmonyPatch]
public static class Patch_SizedApparel_PortablePumpTransparent
{
    private static MethodBase _target;

    public static bool Prepare()
    {
        Type t = AccessTools.TypeByName("SizedApparel.SizedApparelApparelRenderNode");
        _target = t != null ? AccessTools.Method(t, "TryGetGraphicApparel") : null;
        PortablePumpTransparentShaderPatch.HasSizedApparel = _target != null;
        return _target != null;
    }

    public static MethodBase TargetMethod() => _target;

    public static void Postfix(ref ApparelGraphicRecord __result)
    {
        if (__result.sourceApparel == null || !PortablePumpTransparentShaderPatch.IsPortablePump(__result.sourceApparel.def))
            return;
        if (__result.graphic != null)
        {
            __result = new ApparelGraphicRecord(
                PortablePumpTransparentShaderPatch.ToTransparent(__result.graphic),
                __result.sourceApparel);
        }
    }
}

/// <summary>
/// 软桥：便携泵贴在身体正面且使用 Transparent 着色器（渲染队列晚于 Cutout 身体），
/// 朝北（背面）时跳过下体泵（吸精/吸阴）SAR 节点绘制，避免正面罩子浮在背部与臀部上方。
/// </summary>
[HarmonyPatch]
public static class Patch_SizedApparel_PortablePumpHideNorth
{
    private static MethodBase _target;

    public static bool Prepare()
    {
        Type t = AccessTools.TypeByName("SizedApparel.SizedApparelApparelRenderNodeWorker");
        _target = t != null ? AccessTools.Method(t, "CanDrawNow") : null;
        return _target != null;
    }

    public static MethodBase TargetMethod() => _target;

    public static void Postfix(PawnRenderNode node, PawnDrawParms parms, ref bool __result)
    {
        if (!__result || parms.facing != Rot4.North)
            return;
        if (node?.apparel == null || !PortablePumpTransparentShaderPatch.IsPortablePump(node.apparel.def))
            return;
        // 朝北（背面）时：下体泵（吸精/吸阴）完全被臀部遮挡，跳过绘制；
        // 吸奶器（Breasts）保留绘制，以显示身体两侧露出的轮廓（*_north.png 已裁去背部遮挡区）。
        ThingDef def = node.apparel.def;
        if (def == MilkCumDefOf.MilkCum_PortableCumPump
            || def == MilkCumDefOf.MilkCum_LockedPortableCumPump
            || def == MilkCumDefOf.MilkCum_PortableVaginaPump
            || def == MilkCumDefOf.MilkCum_LockedPortableVaginaPump)
        {
            __result = false;
        }
    }
}

/// <summary>
/// 便携泵部位节点与对应肉体部位（SizedApparelBodyPart）的同步。
/// SAR 的 MakeApparelPartRenderNode 创建节点时同步一次，并将节点按弱引用登记到对应 part；
/// 之后每当 SAR 的 SizedApparelBodyPart.UpdateOffsetsAndLayers 更新骨骼偏移或层级时，
/// 立即同步所有关联的便携泵节点，既无每帧反射开销，也不存在首帧层级滞后。
/// 阴茎/阴囊罩子额外把层级设为对应肉体部位层级 + CupLift：阴囊罩子叠在阴囊本体之上、阴茎本体之下，
/// 阴茎罩子叠在阴茎本体之上。
/// </summary>
public static class PortablePumpDrawSync
{
    internal const float CupLift = 0.05f;

    private static bool _ready;
    private static FieldInfo _nodePart;
    private static FieldInfo _nodeRenderPartName;
    private static FieldInfo _partDrawData;
    private static FieldInfo _fNorth, _fSouth, _fEast, _fWest, _fDefaultData, _fBodyTypeScales;
    private static readonly ConditionalWeakTable<object, List<System.WeakReference<PawnRenderNode>>> PartNodes = new();

    internal static bool Init()
    {
        if (_ready) return true;
        Type nodeType = AccessTools.TypeByName("SizedApparel.SizedApparelApparelRenderNode");
        Type partType = AccessTools.TypeByName("SizedApparel.SizedApparelBodyPart");
        if (nodeType == null || partType == null) return false;
        _nodePart = AccessTools.Field(nodeType, "part");
        _nodeRenderPartName = AccessTools.Field(nodeType, "renderPartName");
        _partDrawData = AccessTools.Field(partType, "drawData");
        _fNorth = AccessTools.Field(typeof(DrawData), "dataNorth");
        _fSouth = AccessTools.Field(typeof(DrawData), "dataSouth");
        _fEast = AccessTools.Field(typeof(DrawData), "dataEast");
        _fWest = AccessTools.Field(typeof(DrawData), "dataWest");
        _fDefaultData = AccessTools.Field(typeof(DrawData), "defaultData");
        _fBodyTypeScales = AccessTools.Field(typeof(DrawData), "bodyTypeScales");
        _ready = _nodePart != null && _nodeRenderPartName != null && _partDrawData != null;
        return _ready;
    }

    private static void CopyRot(FieldInfo field, DrawData dst, DrawData src, float? srcDefaultLayer, bool lift)
    {
        if (field == null) return;
        var srcVal = (DrawData.RotationalData?)field.GetValue(src);
        if (!srcVal.HasValue) return;
        var dstVal = (DrawData.RotationalData?)field.GetValue(dst) ?? new DrawData.RotationalData();
        dstVal.offset = srcVal.Value.offset;
        dstVal.pivot = srcVal.Value.pivot;
        if (lift)
        {
            float baseLayer = srcVal.Value.layer ?? srcDefaultLayer ?? dstVal.layer ?? 0f;
            dstVal.layer = baseLayer + CupLift;
        }
        field.SetValue(dst, dstVal);
    }

    public static void RegisterAndSync(PawnRenderNode node)
    {
        if (node?.apparel == null || !PortablePumpTransparentShaderPatch.IsPortablePump(node.apparel.def))
            return;
        if (!Init())
            return;
        object part = _nodePart.GetValue(node);
        if (part == null)
            return; // Base 占位节点没有对应肉体部位

        List<System.WeakReference<PawnRenderNode>> list = PartNodes.GetOrCreateValue(part);
        bool exists = false;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            if (!list[i].TryGetTarget(out PawnRenderNode existing))
            {
                list.RemoveAt(i);
            }
            else if (ReferenceEquals(existing, node))
            {
                exists = true;
            }
        }
        if (!exists)
            list.Add(new System.WeakReference<PawnRenderNode>(node));

        SyncNode(node, part);
    }

    public static void SyncPart(object part)
    {
        if (part == null || !Init())
            return;
        if (!PartNodes.TryGetValue(part, out List<System.WeakReference<PawnRenderNode>> list) || list.Count == 0)
            return;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            if (!list[i].TryGetTarget(out PawnRenderNode node))
            {
                list.RemoveAt(i);
                continue;
            }
            SyncNode(node, part);
        }
    }

    private static void SyncNode(PawnRenderNode node, object part)
    {
        DrawData dst = node.Props?.drawData;
        if (dst == null)
            return;
        if (_partDrawData.GetValue(part) is not DrawData src || ReferenceEquals(dst, src))
            return;

        string partName = _nodeRenderPartName.GetValue(node) as string;
        bool lift = partName == "Penis" || partName == "Balls";
        // defaultData 可能为 null（骨骼数据未就绪），对 null 拆箱为值类型会抛 NRE
        float? srcDefaultLayer = _fDefaultData?.GetValue(src) is DrawData.RotationalData defaultData
            ? defaultData.layer
            : null;

        CopyRot(_fNorth, dst, src, srcDefaultLayer, lift);
        CopyRot(_fSouth, dst, src, srcDefaultLayer, lift);
        CopyRot(_fEast, dst, src, srcDefaultLayer, lift);
        CopyRot(_fWest, dst, src, srcDefaultLayer, lift);
        dst.scale = src.scale;
        _fBodyTypeScales?.SetValue(dst, null);
    }
}

/// <summary>
/// 节点创建时登记并同步一次。
/// </summary>
[HarmonyPatch]
public static class Patch_SizedApparel_PortablePumpSyncBoneOffset
{
    private static MethodBase _target;

    public static bool Prepare()
    {
        Type compType = AccessTools.TypeByName("SizedApparel.SizedApparelComp");
        _target = compType != null ? AccessTools.Method(compType, "MakeApparelPartRenderNode") : null;
        return _target != null && PortablePumpDrawSync.Init();
    }

    public static MethodBase TargetMethod() => _target;

    public static void Postfix(PawnRenderNode __result)
    {
        PortablePumpDrawSync.RegisterAndSync(__result);
    }
}

/// <summary>
/// 当 SAR 更新肉体部位骨骼偏移或层级时，立即同步其关联的便携泵节点（零每帧反射、无首帧滞后）。
/// </summary>
[HarmonyPatch]
public static class Patch_SizedApparel_PortablePumpSyncOnBodyPartUpdate
{
    private static MethodBase _target;

    public static bool Prepare()
    {
        Type partType = AccessTools.TypeByName("SizedApparel.SizedApparelBodyPart");
        _target = partType != null ? AccessTools.Method(partType, "UpdateOffsetsAndLayers") : null;
        return _target != null && PortablePumpDrawSync.Init();
    }

    public static MethodBase TargetMethod() => _target;

    public static void Postfix(object __instance)
    {
        PortablePumpDrawSync.SyncPart(__instance);
    }
}

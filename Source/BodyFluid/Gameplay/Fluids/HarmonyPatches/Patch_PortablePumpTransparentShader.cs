using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using HarmonyLib;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Fluids;

/// <summary>
/// 便携吸奶/吸精/吸阴泵（含带锁）穿戴贴图强制使用 Transparent 着色器，
/// 避免原版与 SAR 默认 Cutout 着色器将半透明罩子裁成 100% 不透明实心块遮挡原器官。
/// </summary>
public static class Patch_PortablePumpTransparentShader
{
    internal static bool HasSizedApparel;

    public static bool IsPortablePump(ThingDef def)
    {
        if (def == null) return false;
        return def == BodyFluidDefOf.BodyFluid_PortableBreastPump
            || def == BodyFluidDefOf.BodyFluid_PortableCumPump
            || def == BodyFluidDefOf.BodyFluid_PortableVaginaPump;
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

public static class Patch_ApparelGraphicRecordGetter_PortablePumpTransparent
{
    internal static void ApplyPostfix(Apparel apparel, ref ApparelGraphicRecord rec, ref bool __result)
    {
        if (!__result || apparel == null || rec.graphic == null)
            return;
        // 不能在此返回 false 跳过原版节点，否则 PawnRenderTree 不会生成 sourceApparelNode，
        // SAR 也无法接管替换为 ApparelBodyParts 节点。SAR 目录含 Base 贴图时会自动移除原版节点。
        if (Patch_PortablePumpTransparentShader.IsPortablePump(apparel.def))
        {
            rec = new ApparelGraphicRecord(
                Patch_PortablePumpTransparentShader.ToTransparent(rec.graphic),
                rec.sourceApparel);
            return;
        }
        Graphic stylized = LatexApparelVisualCache.StylizeWornGraphic(rec.graphic, apparel);
        if (!ReferenceEquals(stylized, rec.graphic))
            rec = new ApparelGraphicRecord(stylized, rec.sourceApparel);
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
        Patch_PortablePumpTransparentShader.HasSizedApparel = _target != null;
        return _target != null;
    }

    public static MethodBase TargetMethod() => _target;

    [HarmonyPriority(Priority.Last)]
    public static void Postfix(ref ApparelGraphicRecord __result)
    {
        if (__result.sourceApparel == null || __result.graphic == null)
            return;
        if (Patch_PortablePumpTransparentShader.IsPortablePump(__result.sourceApparel.def))
        {
            __result = new ApparelGraphicRecord(
                Patch_PortablePumpTransparentShader.ToTransparent(__result.graphic),
                __result.sourceApparel);
            return;
        }
        Graphic stylized = LatexApparelVisualCache.StylizeWornGraphic(__result.graphic, __result.sourceApparel);
        if (!ReferenceEquals(stylized, __result.graphic))
            __result = new ApparelGraphicRecord(stylized, __result.sourceApparel);
    }
}

/// <summary>
/// 软桥：活体乳胶内衣/内裤（含透明版）共用 RDF_LatexBra / RDF_Underwear 的新版 SAR 分部位贴图，
/// 避免额外保留 792 张旧版整件罩杯图副本。若 SAR PreCache 抢先写入负缓存，等待其结束后清理对应键。
/// </summary>
[HarmonyPatch]
public static class Patch_SizedApparel_ApparelBodyPartAlias
{
    private static MethodBase _target;

    public static bool Prepare()
    {
        Type utilType = AccessTools.TypeByName("SizedApparel.SizedApparelUtility");
        _target = utilType != null ? AccessTools.Method(utilType, "CheckApparelPartGraphicExists") : null;
        if (_target != null)
            ScheduleStaleCacheCleanup();
        return _target != null;
    }

    public static MethodBase TargetMethod() => _target;

    public static void Prefix(ref string defName)
    {
        if (ApparelVisualStyleRegistry.TryGetSarAlias(defName, out string alias))
            defName = alias;
    }

    private static void ScheduleStaleCacheCleanup()
    {
        try
        {
            Type preCacheType = AccessTools.TypeByName("SizedApparel.PreCache");
            FieldInfo tasksField = preCacheType != null ? AccessTools.Field(preCacheType, "tasks") : null;
            if (tasksField?.GetValue(null) is List<Task> taskList && taskList.Count > 0)
            {
                Task[] running = taskList.ToArray();
                Task.WhenAll(running).ContinueWith(_ => LongEventHandler.ExecuteWhenFinished(ClearAliasedApparelPartCache));
                return;
            }
        }
        catch (Exception ex)
        {
            Log.Warning($"[BodyFluid] SAR PreCache wait skipped: {ex.Message}");
        }
        LongEventHandler.ExecuteWhenFinished(ClearAliasedApparelPartCache);
    }

    private static void ClearAliasedApparelPartCache()
    {
        try
        {
            Type dbType = AccessTools.TypeByName("SizedApparel.SizedApparelsDatabase");
            FieldInfo cacheField = dbType != null ? AccessTools.Field(dbType, "SupportedApparelPartResultPath") : null;
            if (cacheField?.GetValue(null) is not IDictionary dict || dict.Count == 0)
                return;

            List<object> toRemove = null;
            PropertyInfo defProp = null;
            foreach (object key in dict.Keys)
            {
                if (key == null) continue;
                defProp ??= AccessTools.Property(key.GetType(), "def");
                if (defProp?.GetValue(key) is ThingDef td && ApparelVisualStyleRegistry.TryGetSarAlias(td.defName, out _))
                {
                    toRemove ??= new List<object>();
                    toRemove.Add(key);
                }
            }
            if (toRemove != null)
            {
                for (int i = 0; i < toRemove.Count; i++)
                    dict.Remove(toRemove[i]);
            }
        }
        catch (Exception ex)
        {
            Log.Warning($"[BodyFluid] SAR ApparelPart cache cleanup skipped: {ex.Message}");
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

    [HarmonyPriority(Priority.First)]
    public static void Postfix(PawnRenderNode node, PawnDrawParms parms, ref bool __result)
    {
        // SAR 原逻辑：drawNude 时非 bondage_gear_def 的 ApparelBodyParts 节点一律不画。
        // 便携泵不是 bondage_gear_def，但 Base 空图会让 SAR 拆掉原版 worn 节点，结果身上什么都不画。
        if (!__result
            && node?.apparel != null
            && Patch_PortablePumpTransparentShader.IsPortablePump(node.apparel.def)
            && parms.flags.FlagSet(PawnRenderFlags.Clothes))
        {
            __result = true;
        }
        if (!__result || parms.facing != Rot4.North)
            return;
        if (node?.apparel == null || !Patch_PortablePumpTransparentShader.IsPortablePump(node.apparel.def))
            return;
        // 朝北（背面）时：下体泵（吸精/吸阴）完全被臀部遮挡，跳过绘制；
        // 吸奶器（Breasts）保留绘制，以显示身体两侧露出的轮廓（*_north.png 已裁去背部遮挡区）。
        ThingDef def = node.apparel.def;
        if (def == BodyFluidDefOf.BodyFluid_PortableCumPump
            || def == BodyFluidDefOf.BodyFluid_PortableVaginaPump)
        {
            __result = false;
        }

        if (__result && parms.pawn != null && !PawnRenderPoseVisualHelper.ShouldDrawChestOverlay(parms.pawn))
            __result = false;
    }
}

/// <summary>
/// 便携泵部位节点与对应肉体部位（SizedApparelBodyPart）的同步。
/// SAR 的 MakeApparelPartRenderNode 创建节点时同步一次，并将节点按弱引用登记到对应 part；
/// 之后每当 SAR 的 SizedApparelBodyPart.UpdateOffsetsAndLayers 更新骨骼偏移或层级时，
/// 立即同步所有关联的便携泵节点，既无每帧反射开销，也不存在首帧层级滞后。
/// 阴茎/阴囊/阴道罩子额外把层级设为对应肉体部位层级 + CupLift：阴囊罩子叠在阴囊本体之上、阴茎本体之下，
/// 阴茎罩子叠在阴茎本体之上，阴道罩子叠在阴道本体之上。
/// </summary>
public static class PortablePumpDrawSync
{
    internal const float CupLift = 0.05f;

    private static bool _ready;
    private static FieldInfo _nodePart;
    private static FieldInfo _nodeRenderPartName;
    private static FieldInfo _partDrawData;
    private static FieldInfo _fNorth, _fSouth, _fEast, _fWest, _fDefaultData, _fBodyTypeScales;
    private static readonly object SyncLock = new();
    private static readonly ConditionalWeakTable<object, List<System.WeakReference<PawnRenderNode>>> PartNodes = new();
    private static readonly Dictionary<int, List<System.WeakReference<PawnRenderNode>>> PumpNodesByPawnId = new();
    private static readonly ConditionalWeakTable<PawnRenderNode, RotOffsets> PoseBaselines = new();

    sealed class RotOffsets
    {
        public Vector3 North, South, East, West;
    }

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
        if (node?.apparel == null || !Patch_PortablePumpTransparentShader.IsPortablePump(node.apparel.def))
            return;
        if (!Init())
            return;
        object part = _nodePart.GetValue(node);
        if (part == null)
            return; // Base 占位节点没有对应肉体部位

        Pawn wearer = node.apparel.Wearer;
        lock (SyncLock)
        {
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

            if (wearer != null)
            {
                if (!PumpNodesByPawnId.TryGetValue(wearer.thingIDNumber, out List<System.WeakReference<PawnRenderNode>> byPawn))
                {
                    byPawn = new List<System.WeakReference<PawnRenderNode>>();
                    PumpNodesByPawnId[wearer.thingIDNumber] = byPawn;
                }

                bool pawnHasNode = false;
                for (int i = byPawn.Count - 1; i >= 0; i--)
                {
                    if (!byPawn[i].TryGetTarget(out PawnRenderNode existing))
                    {
                        byPawn.RemoveAt(i);
                    }
                    else if (ReferenceEquals(existing, node))
                    {
                        pawnHasNode = true;
                    }
                }

                if (!pawnHasNode)
                    byPawn.Add(new System.WeakReference<PawnRenderNode>(node));
            }
        }

        SyncNode(node, part);
    }

    internal static void ClearTransientCaches()
    {
        lock (SyncLock)
        {
            PumpNodesByPawnId.Clear();
            PoseBaselines.Clear();
        }
    }

    public static void ApplyPoseAlignDelta(Pawn pawn, Vector3 worldDelta)
    {
        if (pawn == null || !Init()) return;
        List<PawnRenderNode> nodes = null;
        lock (SyncLock)
        {
            if (!PumpNodesByPawnId.TryGetValue(pawn.thingIDNumber, out List<System.WeakReference<PawnRenderNode>> list)
                || list.Count == 0)
                return;

            nodes = new List<PawnRenderNode>(list.Count);
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (!list[i].TryGetTarget(out PawnRenderNode node))
                {
                    list.RemoveAt(i);
                    continue;
                }
                nodes.Add(node);
            }
        }

        Vector3 add = new Vector3(worldDelta.x, 0f, worldDelta.z);
        for (int i = 0; i < nodes.Count; i++)
        {
            PawnRenderNode node = nodes[i];
            DrawData dst = node.Props?.drawData;
            if (dst == null) continue;
            RotOffsets baseline;
            lock (SyncLock)
            {
                if (!PoseBaselines.TryGetValue(node, out baseline))
                {
                    baseline = CaptureBaseline(dst);
                    PoseBaselines.Add(node, baseline);
                }
            }

            ApplyBaselineWithDelta(dst, baseline, add);
        }
    }

    static RotOffsets CaptureBaseline(DrawData dst) => new()
    {
        North = ReadOffset(_fNorth, dst),
        South = ReadOffset(_fSouth, dst),
        East = ReadOffset(_fEast, dst),
        West = ReadOffset(_fWest, dst),
    };

    static Vector3 ReadOffset(FieldInfo field, DrawData data)
    {
        if (field?.GetValue(data) is DrawData.RotationalData rot && rot.offset.HasValue) return rot.offset.Value;
        return Vector3.zero;
    }

    static void ApplyBaselineWithDelta(DrawData dst, RotOffsets baseline, Vector3 delta)
    {
        WriteOffset(_fNorth, dst, baseline.North + delta);
        WriteOffset(_fSouth, dst, baseline.South + delta);
        WriteOffset(_fEast, dst, baseline.East + delta);
        WriteOffset(_fWest, dst, baseline.West + delta);
    }

    static void WriteOffset(FieldInfo field, DrawData data, Vector3 offset)
    {
        if (field == null) return;
        var rot = (DrawData.RotationalData?)field.GetValue(data) ?? new DrawData.RotationalData();
        rot.offset = offset;
        field.SetValue(data, rot);
    }

    public static void SyncPart(object part)
    {
        if (part == null || !Init())
            return;
        List<PawnRenderNode> nodes;
        lock (SyncLock)
        {
            if (!PartNodes.TryGetValue(part, out List<System.WeakReference<PawnRenderNode>> list) || list.Count == 0)
                return;
            nodes = new List<PawnRenderNode>(list.Count);
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (!list[i].TryGetTarget(out PawnRenderNode node))
                {
                    list.RemoveAt(i);
                    continue;
                }
                nodes.Add(node);
            }
        }

        for (int i = 0; i < nodes.Count; i++)
            SyncNode(nodes[i], part);
    }

    private static void SyncNode(PawnRenderNode node, object part)
    {
        DrawData dst = node.Props?.drawData;
        if (dst == null)
            return;
        if (_partDrawData.GetValue(part) is not DrawData src || ReferenceEquals(dst, src))
            return;

        string partName = _nodeRenderPartName.GetValue(node) as string;
        bool lift = partName == "Penis" || partName == "Balls" || partName == "Vagina";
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
        RotOffsets baseline = CaptureBaseline(dst);
        lock (SyncLock)
        {
            PoseBaselines.Remove(node);
            PoseBaselines.Add(node, baseline);
        }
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

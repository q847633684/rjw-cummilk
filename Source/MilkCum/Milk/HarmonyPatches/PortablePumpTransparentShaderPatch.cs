using System;
using System.Reflection;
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
		return def == EMDefOf.EM_PortableBreastPump
			|| def == EMDefOf.EM_LockedPortableBreastPump
			|| def == EMDefOf.EM_PortableCumPump
			|| def == EMDefOf.EM_LockedPortableCumPump
			|| def == EMDefOf.EM_PortableVaginaPump
			|| def == EMDefOf.EM_LockedPortableVaginaPump;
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
/// 朝北（背面）时跳过 SAR 节点绘制，避免正面罩子浮在背部与臀部上方。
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
		if (def == EMDefOf.EM_PortableCumPump
			|| def == EMDefOf.EM_LockedPortableCumPump
			|| def == EMDefOf.EM_PortableVaginaPump
			|| def == EMDefOf.EM_LockedPortableVaginaPump)
		{
			__result = false;
		}
	}
}

/// <summary>
/// 便携泵部位节点与对应肉体部位（SizedApparelBodyPart）的同步。
/// SAR 的 MakeApparelPartRenderNode 只在节点创建时复制一次 part.drawData 的偏移；而部位骨骼可能在之后才赋值，
/// UpdateOffsetsAndLayers 也会整体替换 drawData，导致吸阴/吸精泵停留在胸口原点。
/// 因此每次绘制前都把节点的偏移/枢轴/缩放同步为对应肉体部位的当前值。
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
	private static FieldInfo _fNorth, _fSouth, _fEast, _fWest, _fBodyTypeScales;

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
		_fBodyTypeScales = AccessTools.Field(typeof(DrawData), "bodyTypeScales");
		_ready = _nodePart != null && _nodeRenderPartName != null && _partDrawData != null;
		return _ready;
	}

	private static void CopyRot(FieldInfo field, DrawData dst, DrawData src, bool lift)
	{
		if (field == null) return;
		var srcVal = (DrawData.RotationalData?)field.GetValue(src);
		if (!srcVal.HasValue) return;
		var dstVal = (DrawData.RotationalData?)field.GetValue(dst) ?? new DrawData.RotationalData();
		dstVal.offset = srcVal.Value.offset;
		dstVal.pivot = srcVal.Value.pivot;
		if (lift) dstVal.layer = srcVal.Value.layer + CupLift;
		field.SetValue(dst, dstVal);
	}

	public static void SyncNode(PawnRenderNode node)
	{
		if (node?.apparel == null || !PortablePumpTransparentShaderPatch.IsPortablePump(node.apparel.def))
			return;
		DrawData dst = node.Props?.drawData;
		if (dst == null || !Init())
			return;
		object part = _nodePart.GetValue(node);
		if (part == null)
			return; // Base 占位节点没有对应肉体部位
		if (_partDrawData.GetValue(part) is not DrawData src)
			return;

		string partName = _nodeRenderPartName.GetValue(node) as string;
		bool lift = partName == "Penis" || partName == "Balls";

		CopyRot(_fNorth, dst, src, lift);
		CopyRot(_fSouth, dst, src, lift);
		CopyRot(_fEast, dst, src, lift);
		CopyRot(_fWest, dst, src, lift);
		dst.scale = src.scale;
		_fBodyTypeScales?.SetValue(dst, null);
	}
}

/// <summary>
/// 节点创建时同步一次（之后每次绘制还会同步，见 Patch_SizedApparel_PortablePumpSyncEveryDraw）。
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
		PortablePumpDrawSync.SyncNode(__result);
	}
}

/// <summary>
/// 每次绘制前同步便携泵部位节点的偏移与层级，确保骨骼晚赋值或重建时罩子仍对准对应器官。
/// </summary>
[HarmonyPatch]
public static class Patch_SizedApparel_PortablePumpSyncEveryDraw
{
	private static MethodBase _target;

	public static bool Prepare()
	{
		Type t = AccessTools.TypeByName("SizedApparel.SizedApparelApparelRenderNodeWorker");
		_target = t != null ? AccessTools.Method(t, "CanDrawNow") : null;
		return _target != null && PortablePumpDrawSync.Init();
	}

	public static MethodBase TargetMethod() => _target;

	public static void Postfix(PawnRenderNode node)
	{
		PortablePumpDrawSync.SyncNode(node);
	}
}

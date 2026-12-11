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
/// 软桥：SAR 的 MakeApparelPartRenderNode 创建的服装部位节点默认不带骨骼偏移（offset=(0,0,0)），
/// 且 Generic 乳房会按体型放大 1.5~2.2 倍。
/// 便携泵贴图按肉体器官画布绘制，需同步对应肉体部位 part.drawData 的四向 offset/pivot/scale，
/// 并清除 Generic bodyTypeScales，避免吸精/吸阴泵画在胸口、男性吸奶泵错位放大。
/// </summary>
[HarmonyPatch]
public static class Patch_SizedApparel_PortablePumpSyncBoneOffset
{
	private static MethodBase _target;
	private static FieldInfo _partDrawDataField;
	private static FieldInfo _fNorth, _fSouth, _fEast, _fWest, _fBodyTypeScales;

	public static bool Prepare()
	{
		Type compType = AccessTools.TypeByName("SizedApparel.SizedApparelComp");
		Type partType = AccessTools.TypeByName("SizedApparel.SizedApparelBodyPart");
		_target = compType != null ? AccessTools.Method(compType, "MakeApparelPartRenderNode") : null;
		_partDrawDataField = partType != null ? AccessTools.Field(partType, "drawData") : null;
		_fNorth = AccessTools.Field(typeof(DrawData), "dataNorth");
		_fSouth = AccessTools.Field(typeof(DrawData), "dataSouth");
		_fEast = AccessTools.Field(typeof(DrawData), "dataEast");
		_fWest = AccessTools.Field(typeof(DrawData), "dataWest");
		_fBodyTypeScales = AccessTools.Field(typeof(DrawData), "bodyTypeScales");
		return _target != null && _partDrawDataField != null;
	}

	public static MethodBase TargetMethod() => _target;

	private static void CopyOffsetPivot(FieldInfo field, DrawData dst, DrawData src)
	{
		if (field == null) return;
		var srcVal = (DrawData.RotationalData?)field.GetValue(src);
		if (!srcVal.HasValue) return;
		var dstVal = (DrawData.RotationalData?)field.GetValue(dst) ?? new DrawData.RotationalData();
		dstVal.offset = srcVal.Value.offset;
		dstVal.pivot = srcVal.Value.pivot;
		field.SetValue(dst, dstVal);
	}

	public static void Postfix(object part, PawnRenderNode __result)
	{
		if (part == null || __result?.apparel == null || __result.Props?.drawData == null)
			return;
		if (!PortablePumpTransparentShaderPatch.IsPortablePump(__result.apparel.def))
			return;
		if (_partDrawDataField.GetValue(part) is not DrawData src)
			return;

		DrawData dst = __result.Props.drawData;
		CopyOffsetPivot(_fNorth, dst, src);
		CopyOffsetPivot(_fSouth, dst, src);
		CopyOffsetPivot(_fEast, dst, src);
		CopyOffsetPivot(_fWest, dst, src);
		dst.scale = src.scale;
		_fBodyTypeScales?.SetValue(dst, null);
	}
}

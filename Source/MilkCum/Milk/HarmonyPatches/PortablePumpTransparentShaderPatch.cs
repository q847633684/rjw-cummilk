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
		// 若已加载 SAR，吸奶/吸精/吸阴泵已由 SAR ApparelBodyParts 按器官骨骼精准绘制；
		// 跳过原版身体网格 wornGraphicPath，避免出现一大一小两层重影与错位大罩子。
		if (PortablePumpTransparentShaderPatch.HasSizedApparel)
		{
			rec = new ApparelGraphicRecord(null, null);
			__result = false;
			return;
		}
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

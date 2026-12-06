using System;
using System.Reflection;
using HarmonyLib;
using MilkCum.Core;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>
/// RJW Menstruation 软桥：① 周期微调流速；② 挤奶后推进对方乳头进度（替代旧 MilkModule）。
/// 不写对方存档字段以外的状态；未装模组 no-op。
/// </summary>
public static class MenstruationIntegration
{
	static bool _resolved;
	static MethodInfo _getFirstComp;
	static FieldInfo _curStageField;
	static MethodInfo _getBreastComp;
	static MethodInfo _adjustNippleProgress;
	static FieldInfo _maxNippleIncrementFactor;

	static void Ensure()
	{
		if (_resolved) return;
		_resolved = true;
		if (ModLister.GetModWithIdentifier("rjw.menstruation") == null) return;

		var util = AccessTools.TypeByName("RJW_Menstruation.MenstruationUtility");
		_getFirstComp = AccessTools.Method(util, "GetFirstMenstruationComp", new[] { typeof(Pawn) });
		var compType = AccessTools.TypeByName("RJW_Menstruation.HediffComp_Menstruation");
		_curStageField = AccessTools.Field(compType, "curStage");

		_getBreastComp = AccessTools.Method(util, "GetBreastComp", new[] { typeof(Pawn) });
		var breastCompType = AccessTools.TypeByName("RJW_Menstruation.HediffComp_Breast");
		_adjustNippleProgress = AccessTools.Method(breastCompType, "AdjustNippleProgress", new[] { typeof(float) });
		var configs = AccessTools.TypeByName("RJW_Menstruation.Configurations");
		_maxNippleIncrementFactor = AccessTools.Field(configs, "MaxNippleIncrementFactor");
	}

	public static bool MenstruationLoaded
	{
		get
		{
			Ensure();
			return _getFirstComp != null || _getBreastComp != null;
		}
	}

	/// <summary>流速倍率：卵泡/排卵略升，出血略降，孕期升。无模组或关闭时 1。</summary>
	public static float GetFlowMultiplier(Pawn pawn)
	{
		if (!EqualMilkingSettings.enableMenstruationFlowBridge || pawn == null) return 1f;
		Ensure();
		if (_getFirstComp == null || _curStageField == null) return 1f;
		try
		{
			object comp = _getFirstComp.Invoke(null, new object[] { pawn });
			if (comp == null) return 1f;
			object stage = _curStageField.GetValue(comp);
			if (stage == null) return 1f;
			float m = stage.ToString() switch
			{
				"Follicular" => 1.05f,
				"Ovulatory" => 1.08f,
				"Luteal" => 1.0f,
				"Bleeding" => 0.92f,
				"Pregnant" => 1.12f,
				"Recover" => 0.95f,
				_ => 1f
			};
			return Mathf.Clamp(m, 0.85f, 1.2f);
		}
		catch (Exception ex)
		{
			Log.WarningOnce($"[MilkCum] Menstruation flow bridge failed: {ex.Message}", 0x4D454E53);
			return 1f;
		}
	}

	/// <summary>
	/// 挤奶完成：推进月经模组乳头进度（对齐旧 MilkModule 对 Gathered 的 Postfix）。
	/// amountScale：自行挤奶可用 1；工单挤奶略小。
	/// </summary>
	public static void NotifyGathered(Pawn milked, float amountScale = 1f)
	{
		if (!EqualMilkingSettings.enableMenstruationMilkBridge || milked == null) return;
		Ensure();
		if (_getBreastComp == null || _adjustNippleProgress == null) return;
		try
		{
			object breast = _getBreastComp.Invoke(null, new object[] { milked });
			if (breast == null) return;
			float factor = 1f;
			if (_maxNippleIncrementFactor != null)
				factor = Convert.ToSingle(_maxNippleIncrementFactor.GetValue(null));
			float delta = Rand.Range(0f, 0.005f) * Mathf.Max(0.1f, factor) * Mathf.Clamp(amountScale, 0.1f, 2f);
			_adjustNippleProgress.Invoke(breast, new object[] { delta });
		}
		catch (Exception ex)
		{
			Log.WarningOnce($"[MilkCum] Menstruation nipple bridge failed: {ex.Message}", 0x4D454E54);
		}
	}
}

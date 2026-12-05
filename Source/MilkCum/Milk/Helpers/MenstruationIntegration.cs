using System;
using System.Reflection;
using HarmonyLib;
using MilkCum.Core;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>RJW Menstruation 软读 curStage，微调流速（不改双池结构）。</summary>
public static class MenstruationIntegration
{
	static bool _resolved;
	static MethodInfo _getFirstComp;
	static FieldInfo _curStageField;

	static void Ensure()
	{
		if (_resolved) return;
		_resolved = true;
		if (ModLister.GetModWithIdentifier("rjw.menstruation") == null) return;
		var util = AccessTools.TypeByName("RJW_Menstruation.MenstruationUtility");
		_getFirstComp = AccessTools.Method(util, "GetFirstMenstruationComp", new[] { typeof(Pawn) });
		var compType = AccessTools.TypeByName("RJW_Menstruation.HediffComp_Menstruation");
		_curStageField = AccessTools.Field(compType, "curStage");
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
			Log.WarningOnce($"[MilkCum] Menstruation bridge failed: {ex.Message}", 0x4D454E53);
			return 1f;
		}
	}
}

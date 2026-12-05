using System;
using System.Reflection;
using HarmonyLib;
using MilkCum.Core;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>Sexperience：挤奶/允许吸奶完成时给 Sex 技能少量 XP。</summary>
public static class SexperienceIntegration
{
	static bool _resolved;
	static SkillDef _sexSkill;

	static void Ensure()
	{
		if (_resolved) return;
		_resolved = true;
		if (ModLister.GetModWithIdentifier("rjw.sexperience") == null) return;
		_sexSkill = DefDatabase<SkillDef>.GetNamedSilentFail("Sex");
	}

	public static void LearnFromMilking(Pawn doer, float xp = 40f)
	{
		if (!EqualMilkingSettings.enableSexperienceMilkingXp || doer?.skills == null) return;
		Ensure();
		if (_sexSkill == null) return;
		try
		{
			doer.skills.Learn(_sexSkill, xp);
		}
		catch (Exception ex)
		{
			Log.WarningOnce($"[MilkCum] Sexperience XP failed: {ex.Message}", 0x53455850);
		}
	}
}

using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Lactation.Comps;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MilkCum.Fluids.Lactation.Helpers;

/// <summary>ADR-009 他婴紧急直接吸；ADR-010 湿妈档。不改制品名单。</summary>
public static class EmergencyNursingHelper
{
	private static readonly Dictionary<int, int> LastEmergencyTickByBabyId = new();

	public static bool IsColonyRelatedBaby(Pawn baby)
	{
		if (baby == null || baby.IsAdult()) return false;
		return baby.IsColonist || baby.IsSlaveOfColony;
	}

	public static bool IsCriticallyHungry(Pawn baby)
	{
		Need_Food food = baby?.needs?.food;
		if (food == null) return false;
		return food.CurCategory >= HungerCategory.UrgentlyHungry;
	}

	public static bool IsOnCooldown(Pawn baby)
	{
		if (baby == null) return true;
		if (!LastEmergencyTickByBabyId.TryGetValue(baby.thingIDNumber, out int last)) return false;
		int cd = Mathf.Max(1, MilkCumSettings.emergencyNursingCooldownHours) * GenDate.TicksPerHour;
		return Find.TickManager.TicksGame - last < cd;
	}

	public static void NotifyEmergencyNursingSucceeded(Pawn baby)
	{
		if (baby == null) return;
		LastEmergencyTickByBabyId[baby.thingIDNumber] = Find.TickManager.TicksGame;
	}

	/// <summary>湿妈：自由产主 + 自由/奴隶殖民婴 + 产主允许哺乳婴儿 + Baby。</summary>
	public static bool AllowsWetNurse(Pawn feeder, Pawn baby)
	{
		if (!MilkCumSettings.enableWetNurseSurrogacy) return false;
		if (feeder == null || baby == null || feeder == baby) return false;
		if (baby.IsAdult() || !feeder.AllowBreastFeeding()) return false;
		if (!feeder.IsFreeColonistHuman()) return false;
		if (!IsColonyRelatedBaby(baby)) return false;
		if (feeder.IsColonyResourceMilkProducer()) return false;
		return true;
	}

	/// <summary>紧急例外：绕过名单，不绕过 canBeFed / 年龄 / 产主 allowBreastFeeding。</summary>
	public static bool AllowsEmergency(Pawn feeder, Pawn baby)
	{
		if (!MilkCumSettings.enableEmergencyOtherInfantNursing) return false;
		if (feeder == null || baby == null || feeder == baby) return false;
		if (!IsColonyRelatedBaby(baby) || !IsCriticallyHungry(baby)) return false;
		if (IsOnCooldown(baby)) return false;
		if (feeder.MapHeld == null || baby.MapHeld == null || feeder.MapHeld != baby.MapHeld) return false;
		if (!feeder.AllowBreastFeeding()) return false;
		if (feeder.IsColonyResourceMilkProducer()) return false; // 初版：囚犯产主不作紧急乳源
		if (feeder.LactatingHediffComp()?.CanActivate != true) return false;
		var comp = feeder.CompEquallyMilkable();
		if (comp == null || comp.Fullness < 0.05f) return false;
		if (HasLegalDirectSourceOnMap(baby, excludeFeeder: feeder)) return false;
		if (HasUsableBabyFoodOnMap(baby)) return false;
		return true;
	}

	public static bool HasLegalDirectSourceOnMap(Pawn baby, Pawn excludeFeeder = null)
	{
		Map map = baby?.MapHeld;
		if (map == null) return false;
		foreach (Pawn p in map.mapPawns.AllPawnsSpawned)
		{
			if (p == null || p == baby || p == excludeFeeder || p.Destroyed) continue;
			if (!p.IsColonyPawn()) continue;
			// 用「名单路径」探测：临时判断是否日常允许（不含紧急，避免递归）
			if (!WouldNormallyBreastFeed(p, baby)) continue;
			if (p.LactatingHediffComp()?.CanActivate != true) continue;
			if ((p.CompEquallyMilkable()?.Fullness ?? 0f) < 0.05f) continue;
			if (!p.CanReach(baby, PathEndMode.Touch, Danger.Deadly)) continue;
			return true;
		}
		return false;
	}

	/// <summary>日常权限（不含湿妈/紧急），用于「是否已有合法乳源」探测。</summary>
	public static bool WouldNormallyBreastFeed(Pawn feeder, Pawn baby)
	{
		if (feeder?.MapHeld == null || baby?.MapHeld == null || feeder.MapHeld != baby.MapHeld) return false;
		if (feeder == baby) return false;
		if (!feeder.AllowBreastFeedByAge(baby)) return false;
		if (!feeder.CanBreastfeedEver(baby)) return false;
		if (!MilkPermissionExtensions.IsAllowedBreastfeed(feeder, baby)) return false;
		var babyComp = baby.CompEquallyMilkable();
		if (babyComp != null && !babyComp.AllowedToBeAutoFedBy(feeder)) return false;
		return true;
	}

	public static bool HasUsableBabyFoodOnMap(Pawn baby)
	{
		Map map = baby?.MapHeld;
		if (map == null) return false;
		// 原版婴儿粮营养合计
		if (map.resourceCounter != null && map.resourceCounter.TotalHumanBabyEdibleNutrition > 0.5f)
			return true;
		if (MilkCumDefOf.EM_HumanMilk != null)
		{
			foreach (Thing t in map.listerThings.ThingsOfDef(MilkCumDefOf.EM_HumanMilk))
			{
				if (t == null || t.Destroyed || t.stackCount <= 0) continue;
				if (baby.CanConsumeMilkProduct(t)) return true;
			}
		}
		return false;
	}
}

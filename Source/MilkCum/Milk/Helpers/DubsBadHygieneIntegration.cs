using MilkCum.Core;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>
/// 可选联动：Dubs Bad Hygiene。乳腺炎/炎症的「卫生」可读 DBH Hygiene Need，否则用房间清洁度。
/// 见 记忆库/兼容.md。
/// </summary>
public static class DubsBadHygieneIntegration
{
	public enum HygieneDataSource
	{
		/// <summary>未装 DBH，或玩家关掉联动。</summary>
		RoomCleanliness,
		/// <summary>使用 DBH Hygiene 条。</summary>
		DbhNeed,
		/// <summary>勾选了 DBH 联动，但 NeedDef/小人 Need 不可用，已回退房间。</summary>
		RoomFallbackFromDbh
	}

	private static NeedDef _cachedHygieneNeedDef;
	private static bool _cachedResolved;
	private static bool _warnedMissingNeed;
	private static bool _warnedMissingPawnNeed;
	private static bool? _cachedModPresent;

	/// <summary>是否检测到已启用的 DBH（全版或 Lite）。须用 IsActive，勿用 GetModWithIdentifier（已安装未启用也会非 null）。结果缓存（运行期 Mod 列表不变）。</summary>
	public static bool IsDubsBadHygieneModPresent()
	{
		if (_cachedModPresent.HasValue)
			return _cachedModPresent.Value;
		bool present =
			ModsConfig.IsActive("Dubwise.DubsBadHygiene")
			|| ModsConfig.IsActive("Dubwise.DubsBadHygiene.Lite")
			|| ModsConfig.IsActive("dubwise.dubsbadhygiene")
			|| ModLister.AllInstalledMods.Any(m =>
				m.Active && m.PackageIdPlayerFacing != null
				&& m.PackageIdPlayerFacing.IndexOf("dubs", System.StringComparison.OrdinalIgnoreCase) >= 0
				&& m.PackageIdPlayerFacing.IndexOf("hygiene", System.StringComparison.OrdinalIgnoreCase) >= 0);
		_cachedModPresent = present;
		return present;
	}

	/// <summary>DBH 是否已加载（模组在列表或已解析到 Hygiene NeedDef）。用于是否显示设置项。</summary>
	public static bool IsDubsBadHygieneActive()
	{
		EnsureResolved();
		return _cachedHygieneNeedDef != null || IsDubsBadHygieneModPresent();
	}

	/// <summary>是否真正能用 Hygiene Need（设置可诚实标「DBH 条」）。</summary>
	public static bool HasHygieneNeedDef
	{
		get
		{
			EnsureResolved();
			return _cachedHygieneNeedDef != null;
		}
	}

	/// <summary>当前设置下实际采用的卫生数据源（不依赖具体 pawn）。</summary>
	public static HygieneDataSource GetConfiguredDataSource()
	{
		EnsureResolved();
		if (!IsDubsBadHygieneModPresent() || !EqualMilkingSettings.useDubsBadHygieneForMastitis)
			return HygieneDataSource.RoomCleanliness;
		if (_cachedHygieneNeedDef == null)
			return HygieneDataSource.RoomFallbackFromDbh;
		return HygieneDataSource.DbhNeed;
	}

	/// <summary>设置页短文案：当前生效数据源。</summary>
	public static string GetDataSourceStatusLabel()
	{
		return GetConfiguredDataSource() switch
		{
			HygieneDataSource.DbhNeed => "EM.DbhSource_Need".Translate(),
			HygieneDataSource.RoomFallbackFromDbh => "EM.DbhSource_FallbackRoom".Translate(),
			_ => "EM.DbhSource_Room".Translate()
		};
	}

	/// <summary>
	/// 卫生风险 0~1（1=最易诱发乳腺炎）。
	/// DBH 路径：1 − Hygiene%；Need 取不到则回退房间清洁度（不再填 0.5）。
	/// 房间路径：仅清洁度 &lt; 0 时取 −Cleanliness。
	/// </summary>
	public static float GetHygieneRiskFactorForMastitis(Pawn pawn)
	{
		if (pawn?.needs == null) return 0f;
		EnsureResolved();

		if (EqualMilkingSettings.useDubsBadHygieneForMastitis
		    && IsDubsBadHygieneModPresent()
		    && _cachedHygieneNeedDef != null)
		{
			Need need = pawn.needs.TryGetNeed(_cachedHygieneNeedDef);
			if (need != null)
			{
				float risk = 1f - need.CurLevelPercentage;
				if (EqualMilkingSettings.enableHotSpringHygieneBonus && risk > 0f)
				{
					Room room = pawn.GetRoom();
					if (room != null && RoomHasHotSpring(room))
						risk *= 0.5f;
				}
				return risk;
			}
			if (!_warnedMissingPawnNeed)
			{
				_warnedMissingPawnNeed = true;
				Log.Warning("[MilkCum] DBH Hygiene NeedDef 存在，但该 pawn 无此 Need，乳腺炎卫生已回退房间清洁度。");
			}
		}
		else if (EqualMilkingSettings.useDubsBadHygieneForMastitis
		         && IsDubsBadHygieneModPresent()
		         && _cachedHygieneNeedDef == null
		         && !_warnedMissingNeed)
		{
			_warnedMissingNeed = true;
			Log.Warning("[MilkCum] 已装 Dubs Bad Hygiene，但未找到 Hygiene NeedDef；乳腺炎卫生使用房间清洁度。");
		}

		return GetRoomCleanlinessRisk(pawn);
	}

	static float GetRoomCleanlinessRisk(Pawn pawn)
	{
		Room room = pawn.GetRoom();
		if (room == null) return 0f;
		RoomStatDef cleanlinessDef = DefDatabase<RoomStatDef>.GetNamedSilentFail("Cleanliness");
		if (cleanlinessDef == null) return 0f;
		float cleanliness = room.GetStat(cleanlinessDef);
		float risk = cleanliness >= 0f ? 0f : Mathf.Clamp01(-cleanliness);
		// DBH 温泉兼容：房间内有温泉建筑时降低卫生风险
		if (EqualMilkingSettings.enableHotSpringHygieneBonus && risk > 0f && RoomHasHotSpring(room))
			risk *= 0.5f;
		return risk;
	}

	static bool RoomHasHotSpring(Room room)
	{
		if (room?.ContainedAndAdjacentThings == null) return false;
		foreach (Thing t in room.ContainedAndAdjacentThings)
		{
			string n = t?.def?.defName;
			if (n == null) continue;
			if (n.IndexOf("HotSpring", System.StringComparison.OrdinalIgnoreCase) >= 0
			    || n.IndexOf("Hotspring", System.StringComparison.OrdinalIgnoreCase) >= 0)
				return true;
		}
		return false;
	}

	static void EnsureResolved()
	{
		if (_cachedResolved) return;
		_cachedResolved = true;
		_cachedHygieneNeedDef = DefDatabase<NeedDef>.GetNamedSilentFail("Hygiene")
			?? DefDatabase<NeedDef>.GetNamedSilentFail("DBH_Hygiene");
		if (_cachedHygieneNeedDef == null && IsDubsBadHygieneModPresent())
		{
			_cachedHygieneNeedDef = DefDatabase<NeedDef>.AllDefs.FirstOrDefault(d =>
				d.defName != null && d.defName.IndexOf("Hygiene", System.StringComparison.OrdinalIgnoreCase) >= 0);
		}
	}
}

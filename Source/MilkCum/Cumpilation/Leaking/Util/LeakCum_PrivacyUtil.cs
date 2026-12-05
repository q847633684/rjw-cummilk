using System.Collections.Generic;
using Cumpilation.Reactions;
using Verse;

namespace Cumpilation.Leaking;

/// <summary>
/// 泄精/放气隐私：半径内是否有人能看见。1.2.7 起尊重 <see cref="DefModExtension_BlocksLineOfSight"/>（如 DBH 隔间门）。
/// </summary>
public static class LeakCum_PrivacyUtil
{
	public static bool CanSeeDeflateSpot(List<Pawn> exclude, IntVec3 pos, Map map, out Pawn pawn)
	{
		foreach (Thing item in GenRadial.RadialDistinctThingsAround(pos, map, 7f, useCenter: true))
		{
			if (item is not Pawn p || p.RaceProps.Animal || p.RaceProps.IsMechanoid || exclude.Contains(p))
				continue;
			if (CumpilationLineOfSight(pos, p.Position, map))
			{
				pawn = p;
				return true;
			}
		}
		pawn = null;
		return false;
	}

	/// <summary>原版视线通畅，且路径上无带 BlocksLineOfSight 扩展的物体。</summary>
	public static bool CumpilationLineOfSight(IntVec3 start, IntVec3 end, Map map)
	{
		if (!GenSight.LineOfSight(start, end, map))
			return false;

		foreach (IntVec3 c in GenSight.PointsOnLineOfSight(start, end))
		{
			List<Thing> thingList = map.thingGrid.ThingsListAtFast(c);
			for (int i = 0; i < thingList.Count; i++)
			{
				if (SightBlockerCache.LOSBlockingDefs.Contains(thingList[i].def))
					return false;
			}
		}
		return true;
	}
}

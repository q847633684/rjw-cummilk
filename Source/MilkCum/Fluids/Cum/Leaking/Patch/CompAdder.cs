using System.Collections.Generic;
using System.Linq;
using Verse;
using RimWorld;

namespace MilkCum.Fluids.Cum.Leaking;

/// <summary>
/// 为人形种族注入密封精液 Comp。扫描挪到 <see cref="Core.ModInit"/> PostLoadLong，减轻 CallAll。
/// </summary>
public static class AddComp
{
	public static void AddLeakCumComp()
	{
		foreach (ThingDef thingDef in DefDatabase<ThingDef>.AllDefs.Where(x => x.race != null && x.race.Humanlike && x.thingClass != typeof(Corpse)))
		{
			thingDef.comps ??= new List<CompProperties>();
			if (thingDef.comps.Any(c => c is CompProperties_SealCum))
				continue;
			thingDef.comps.Add(new CompProperties_SealCum());
		}
	}
}

using System.Collections.Generic;
using System.Linq;
using Verse;

namespace MilkCum.Fluids.Cum.Leaking;

/// <summary>
/// Deflate 桶/清洁物 Def 缓存。扫描挪到 <see cref="Core.ModInit"/> PostLoadLong；JobGiver 仅在进图后使用。
/// </summary>
public static class ThingDefsDeflate
{
	public static List<ThingDef> bucketDefs = new List<ThingDef>();
	public static List<ThingDef> cleanDefs = new List<ThingDef>();

	/// <summary>幂等：清空后按当前 AllDefs 重建。</summary>
	public static void Refresh()
	{
		bucketDefs.Clear();
		cleanDefs.Clear();
		GetThingDefsBucket();
		GetThingDefsClean();
	}

	public static void GetThingDefsBucket()
	{
		foreach (ThingDef thingDef in DefDatabase<ThingDef>.AllDefs.Where(x => x.HasComp<Comp_DeflateBucket>()))
			bucketDefs.Add(thingDef);
	}

	public static void GetThingDefsClean()
	{
		foreach (ThingDef thingDef in DefDatabase<ThingDef>.AllDefs.Where(x => x.HasComp<Comp_DeflateClean>()))
			cleanDefs.Add(thingDef);
	}
}

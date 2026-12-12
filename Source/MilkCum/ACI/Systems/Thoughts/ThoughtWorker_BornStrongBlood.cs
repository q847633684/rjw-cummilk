using ACI.Core.Mod;
using ACI.Core.Utilities;
using RimWorld;
using Verse;

namespace ACI.Systems.Thoughts;

public class ThoughtWorker_BornStrongBlood : ThoughtWorker
{
	protected override ThoughtState CurrentStateInternal(Pawn p)
	{
		return ACIMod.Settings.enableMoodThoughts && p != null && p.Spawned && !p.Dead && BloodlineUtility.HasStrongBloodGene(p);
	}
}

using MilkCum.ACI.Core.Mod;
using MilkCum.ACI.Core.Utilities;
using RimWorld;
using Verse;

namespace MilkCum.ACI.Systems.Thoughts;

public class ThoughtWorker_BornStrongBlood : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        return ACIMod.Settings.enableMoodThoughts && p != null && p.Spawned && !p.Dead && BloodlineUtility.HasStrongBloodGene(p);
    }
}

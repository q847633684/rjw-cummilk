using RimWorld;
using Verse;

namespace BodyFluid.ACI;

public class ThoughtWorker_BornStrongBlood : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        return ACIMod.Settings.enableMoodThoughts && p != null && p.Spawned && !p.Dead && BloodlineUtility.HasStrongBloodGene(p);
    }
}

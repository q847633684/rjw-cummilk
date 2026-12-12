using MilkCum.Core;
using Verse;

namespace MilkCum.Milk.Filters;

public abstract class SpecialThingFilterWorker_HumanMilkBase : SpecialThingFilterWorker
{
    protected static bool IsHumanMilkProduct(ThingDef def)
    {
        if (def == null) return false;
        if (def == EMDefOf.EM_HumanMilk) return true;
        string n = def.defName ?? "";
        return n.StartsWith("EM_HumanMilk") || n == "EM_AlienMilk" || n == "VCE_HumanMilkCheese"
            || n == "EM_PhytokinSapMilk" || n == "EM_FungoidSporeMilk" || n == "EM_FrozenBreastMilk";
    }
}

public class SpecialThingFilterWorker_HumanMilk : SpecialThingFilterWorker_HumanMilkBase
{
    public override bool Matches(Thing t) => t?.def != null && IsHumanMilkProduct(t.def);
    public override bool AlwaysMatches(ThingDef def) => IsHumanMilkProduct(def);
    public override bool CanEverMatch(ThingDef def) => IsHumanMilkProduct(def);
}

public class SpecialThingFilterWorker_NoHumanMilk : SpecialThingFilterWorker_HumanMilkBase
{
    public override bool Matches(Thing t) => t?.def != null && !IsHumanMilkProduct(t.def);
    public override bool AlwaysMatches(ThingDef def) => !IsHumanMilkProduct(def);
    public override bool CanEverMatch(ThingDef def) => !IsHumanMilkProduct(def);
}

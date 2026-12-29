using MilkCum.Core;
using MilkCum.Milk.Helpers;
using Verse;

namespace MilkCum.Milk.Filters;

public abstract class SpecialThingFilterWorker_HumanMilkBase : SpecialThingFilterWorker
{
    protected static bool IsHumanMilkProduct(ThingDef def)
    {
        if (def == null) return false;
        if (def == MilkCumDefOf.MilkCum_HumanMilk) return true;
        string n = def.defName ?? "";
        return n.StartsWith("MilkCum_HumanMilk") || n == "MilkCum_AlienMilk" || n == "VCE_HumanMilkCheese"
            || n == "MilkCum_PhytokinSapMilk" || n == "MilkCum_FungoidSporeMilk" || n == "MilkCum_FrozenBreastMilk";
    }
}

public class SpecialThingFilterWorker_HumanMilk : SpecialThingFilterWorker_HumanMilkBase
{
    public override bool Matches(Thing t) =>
        t?.def != null && (IsHumanMilkProduct(t.def) || FluidRecipeExtender.HasHumanMilk(t));
    public override bool AlwaysMatches(ThingDef def) => IsHumanMilkProduct(def);
    public override bool CanEverMatch(ThingDef def) =>
        IsHumanMilkProduct(def) || FluidRecipeExtender.IsExtendedProduct(def);
}

public class SpecialThingFilterWorker_NoHumanMilk : SpecialThingFilterWorker_HumanMilkBase
{
    public override bool Matches(Thing t) =>
        t?.def != null && !IsHumanMilkProduct(t.def) && !FluidRecipeExtender.HasHumanMilk(t);
    public override bool AlwaysMatches(ThingDef def) =>
        !IsHumanMilkProduct(def) && !FluidRecipeExtender.IsExtendedProduct(def);
    public override bool CanEverMatch(ThingDef def) =>
        !IsHumanMilkProduct(def) || FluidRecipeExtender.IsExtendedProduct(def);
}

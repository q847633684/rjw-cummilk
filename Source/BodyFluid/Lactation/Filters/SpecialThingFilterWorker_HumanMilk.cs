using BodyFluid.Core;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

public abstract class SpecialThingFilterWorker_HumanMilkBase : SpecialThingFilterWorker
{
    protected static bool IsHumanMilkProduct(ThingDef def)
    {
        if (def == null) return false;
        if (def == BodyFluidDefOf.BodyFluid_HumanMilk) return true;
        string n = def.defName ?? "";
        return n.StartsWith("BodyFluid_HumanMilk")
            || n == "BodyFluid_AlienMilk"
            || n == "VCE_HumanMilkCheese"
            || n == "BodyFluid_PhytokinSapMilk"
            || n == "BodyFluid_FungoidSporeMilk"
            || n == "BodyFluid_FrozenBreastMilk"
            || n == "BodyFluid_AgedReserveMilk"
            || n == "BodyFluid_AgedReserveCheese"
            || n == "BodyFluid_ForemilkProteinPaste"
            || n == "BodyFluid_CrimsonBloodMilk"
            || n == "BodyFluid_HighmateNectarMilk"
            || n == "BodyFluid_ImpidSpiceMilk"
            || n == "BodyFluid_DirtmoleMineralMilk";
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

using rjw;

namespace BodyFluid.Gear;

/// <summary>Legbinder bondage gear; adds <see cref="blocks_legs"/> (no field on base bondage_gear_def in RJW).</summary>
public class legbinder_gear_def : bondage_gear_def
{
    public bool blocks_legs;
}
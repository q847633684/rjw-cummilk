using Verse;

namespace MilkCum.Milk.Data;

/// <summary>
/// Optional per-side overrides stored keyed by (parentBreastLoadID, L/R).
/// Negative numeric values or null/empty defNames mean "inherit from parent RJW breast Hediff".
/// </summary>
public class BreastSideOverride : IExposable
{
    public float sizeOverride = -1f;
    public string milkDefNameOverride;
    public string breastTypeDefNameOverride;
    public float fluidMultOverride = -1f;

    public bool IsEmpty
        => sizeOverride < 0f
            && string.IsNullOrEmpty(milkDefNameOverride)
            && string.IsNullOrEmpty(breastTypeDefNameOverride)
            && fluidMultOverride < 0f;

    public void ExposeData()
    {
        Scribe_Values.Look(ref sizeOverride, "sizeOverride", -1f);
        Scribe_Values.Look(ref milkDefNameOverride, "milkDefNameOverride", null);
        Scribe_Values.Look(ref breastTypeDefNameOverride, "breastTypeDefNameOverride", null);
        Scribe_Values.Look(ref fluidMultOverride, "fluidMultOverride", -1f);
    }

    public BreastSideOverride Copy()
    {
        return new BreastSideOverride
        {
            sizeOverride = sizeOverride,
            milkDefNameOverride = milkDefNameOverride,
            breastTypeDefNameOverride = breastTypeDefNameOverride,
            fluidMultOverride = fluidMultOverride,
        };
    }
}

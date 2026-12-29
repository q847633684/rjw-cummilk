using RimWorld;

namespace MilkCum.ACI.Core.Constants;

[DefOf]
public static class ACITraitDefOf
{
    [MayRequire("rim.job.world")]
    public static TraitDef? ACI_Incestuous;

    static ACITraitDefOf()
    {
        DefOfHelper.EnsureInitializedInCtor(typeof(ACITraitDefOf));
    }
}
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimWorld;
using rjw;
using Verse;

namespace MilkCum.Fluids.Cum.Reactions;

public class ReactionUtility
{
    private static MethodInfo _hasQuirkMethod;
    private static bool _quirkLookupResolved;

    public static bool PawnHasFittingTrait(Pawn pawn, IEnumerable<TraitDef> traits)
    {
        if (pawn == null || pawn.story == null || pawn.story.traits == null || traits == null) return false;

        foreach (TraitDef trait in traits)
            if (pawn.story.traits.allTraits.Any(t => t.def == trait))
                return true;
        return false;
    }

    /// <summary>RJW 1.6 Quirk 在可选子 mod；反射查找 <c>rjw.xxx.has_quirk</c>，无则 false。</summary>
    public static bool PawnHasFittingQuirk(Pawn pawn, IEnumerable<string> quirks)
    {
        if (pawn == null || quirks == null) return false;
        MethodInfo hasQuirk = ResolveHasQuirkMethod();
        if (hasQuirk == null) return false;

        foreach (string quirk in quirks)
        {
            if (string.IsNullOrEmpty(quirk)) continue;
            try
            {
                if ((bool)hasQuirk.Invoke(null, new object[] { pawn, quirk }))
                    return true;
            }
            catch
            {
                return false;
            }
        }
        return false;
    }

    private static MethodInfo ResolveHasQuirkMethod()
    {
        if (_quirkLookupResolved) return _hasQuirkMethod;
        _quirkLookupResolved = true;
        try
        {
            Type xxx = GenTypes.GetTypeInAnyAssembly("rjw.xxx", "rjw");
            _hasQuirkMethod = xxx?.GetMethod("has_quirk", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(Pawn), typeof(string) }, null);
        }
        catch
        {
            _hasQuirkMethod = null;
        }
        return _hasQuirkMethod;
    }

    public static Fluid_Record_Mapping LookupFluid(SexFluidDef fluid)
    {
        return DefDatabase<Fluid_Record_Mapping>.AllDefs.FirstOrFallback(f => f.fluid == fluid);
    }

    public static ThoughtDef LookupThought(RecordDef record)
    {
        return DefDatabase<ThoughtDef>.AllDefs
            .FirstOrFallback(p =>
            {
                var ext = p.GetModExtension<ThoughtDefExtension_StageFromConsumption>();
                if (ext == null) return false;
                return ext.recordDef == record;
            }, null);
    }

    public static void TryGiveThought(Fluid_Record_Mapping recordMapping, Pawn pawn)
    {
        if (recordMapping == null || pawn == null) return;
        ThoughtDef thoughtDef = LookupThought(recordMapping.numConsumedRecord);
        if (thoughtDef == null) return;
        pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(thoughtDef);
    }

    public static void PrintFluidRecordInfo()
    {
        IEnumerable<Fluid_Record_Mapping> defs = DefDatabase<Fluid_Record_Mapping>.AllDefs;
        var relevantThoughtDefs = DefDatabase<ThoughtDef>.AllDefs
            .Where(p => p.GetModExtension<ThoughtDefExtension_StageFromConsumption>() != null);
        ModLog.Debug($"Found {defs.Count()} Fluid_Record_Mapping, and {relevantThoughtDefs.Count()} Thoughts with a relevant ThoughtDefExtension");
    }
}

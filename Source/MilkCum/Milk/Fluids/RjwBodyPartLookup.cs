using RimWorld;
using Verse;

namespace MilkCum.Milk.Fluids;

/// <summary>RJW 人体部位 Def 静态缓存（按 defName 解析一次）。</summary>
internal static class RjwBodyPartLookup
{
    static BodyPartDef genitals;
    static BodyPartDef bladder;
    static BodyPartDef pelvis;
    static BodyPartDef torso;

    public static BodyPartDef Genitals => genitals ??= Resolve("Genitals");
    public static BodyPartDef Bladder => bladder ??= Resolve("Bladder");
    public static BodyPartDef Pelvis => pelvis ??= Resolve("Pelvis");
    public static BodyPartDef Torso => torso ??= BodyPartDefOf.Torso;

    static BodyPartDef Resolve(string defName)
    {
        if (string.IsNullOrEmpty(defName)) return null;
        return DefDatabase<BodyPartDef>.GetNamedSilentFail(defName);
    }
}
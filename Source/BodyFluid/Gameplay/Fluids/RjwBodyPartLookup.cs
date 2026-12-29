using RimWorld;
using Verse;

namespace BodyFluid.Fluids;

/// <summary>RJW 与本模真实人体部位 Def 静态缓存（按 defName 解析一次）。</summary>
internal static class RjwBodyPartLookup
{
    static BodyPartDef genitals;
    static BodyPartDef bladder;
    static BodyPartDef rectum;
    static BodyPartDef anus;
    static BodyPartDef pelvis;
    static BodyPartDef torso;
    static BodyPartDef leftBreast;
    static BodyPartDef rightBreast;
    static BodyPartDef leftNipple;
    static BodyPartDef rightNipple;

    public static BodyPartDef Genitals => genitals ??= Resolve("Genitals");
    public static BodyPartDef Bladder => bladder ??= (Resolve("BodyFluid_Bladder") ?? Resolve("Bladder"));
    public static BodyPartDef Rectum => rectum ??= Resolve("BodyFluid_Rectum");
    public static BodyPartDef Anus => anus ??= Resolve("Anus");
    public static BodyPartDef Pelvis => pelvis ??= Resolve("Pelvis");
    public static BodyPartDef Torso => torso ??= BodyPartDefOf.Torso;
    public static BodyPartDef LeftBreast => leftBreast ??= Resolve("BodyFluid_LeftBreast");
    public static BodyPartDef RightBreast => rightBreast ??= Resolve("BodyFluid_RightBreast");
    public static BodyPartDef LeftNipple => leftNipple ??= Resolve("BodyFluid_LeftNipple");
    public static BodyPartDef RightNipple => rightNipple ??= Resolve("BodyFluid_RightNipple");

    static BodyPartDef Resolve(string defName)
    {
        if (string.IsNullOrEmpty(defName)) return null;
        return DefDatabase<BodyPartDef>.GetNamedSilentFail(defName);
    }
}
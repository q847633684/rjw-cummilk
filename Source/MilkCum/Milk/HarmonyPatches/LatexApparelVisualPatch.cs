using System;
using System.Reflection;
using HarmonyLib;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>
/// Routes active-opaque, active-transparent, and nano bodysuit worn apparel graphics
/// through LatexApparelVisualCache for both vanilla PawnRenderTree and Sized Apparel.
/// </summary>
[HarmonyPatch(typeof(ApparelGraphicRecordGetter), nameof(ApparelGraphicRecordGetter.TryGetGraphicApparel))]
public static class Patch_ApparelGraphicRecordGetter_LatexStylized
{
    [HarmonyPriority(Priority.Last)]
    public static void Postfix(Apparel apparel, ref ApparelGraphicRecord rec, ref bool __result)
    {
        if (!__result || apparel == null || rec.graphic == null) return;
        Graphic stylized = LatexApparelVisualCache.StylizeWornGraphic(rec.graphic, apparel);
        if (!ReferenceEquals(stylized, rec.graphic))
            rec = new ApparelGraphicRecord(stylized, rec.sourceApparel);
    }
}

[HarmonyPatch]
public static class Patch_SizedApparel_LatexStylized
{
    private static MethodBase _target;

    public static bool Prepare()
    {
        Type t = AccessTools.TypeByName("SizedApparel.SizedApparelApparelRenderNode");
        _target = t != null ? AccessTools.Method(t, "TryGetGraphicApparel") : null;
        return _target != null;
    }

    public static MethodBase TargetMethod() => _target;

    [HarmonyPriority(Priority.Last)]
    public static void Postfix(ref ApparelGraphicRecord __result)
    {
        if (__result.sourceApparel == null || __result.graphic == null) return;
        Graphic stylized = LatexApparelVisualCache.StylizeWornGraphic(__result.graphic, __result.sourceApparel);
        if (!ReferenceEquals(stylized, __result.graphic))
            __result = new ApparelGraphicRecord(stylized, __result.sourceApparel);
    }
}

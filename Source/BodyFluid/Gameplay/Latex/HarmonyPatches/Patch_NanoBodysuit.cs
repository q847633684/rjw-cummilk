using System.Reflection;
using BodyFluid.Core;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Latex;

public static class Patch_NanoBodysuitGraphic
{
    internal static bool TryHandlePrefix(Apparel apparel, BodyTypeDef bodyType, ref bool __result, ref ApparelGraphicRecord rec)
    {
        if (!NanoBodysuitUtility.IsNanoSuit(apparel)) return true;
        Comp_NanoBodysuit comp = apparel.TryGetComp<Comp_NanoBodysuit>();
        if (comp != null
            && LatexApparelVisualCache.UsesRuntimeNanoStyle(apparel.def)
            && comp.BodyStyle == NanoVisualStyle.Invisible)
        {
            rec = new ApparelGraphicRecord(null, apparel);
            __result = false;
            return false;
        }

        bool usesMorphSuitPath = NanoSuitCoveragePolicy.IsDynamicMorphSuit(apparel.def)
            || apparel.def == BodyFluidDefOf.BodyFluid_NanoBodysuit
            || (apparel.def?.apparel?.wornGraphicPath?.Contains("BodyFluid_NanoSuit") ?? false);
        if (!usesMorphSuitPath)
            return true;

        string basePath = NanoBodysuitUtility.BodyPath(comp);
        if (basePath.NullOrEmpty())
        {
            rec = new ApparelGraphicRecord(null, apparel);
            __result = false;
            return false;
        }

        Pawn pawn = apparel.Wearer;
        string path = NanoBodysuitUtility.ResolveBodyGraphicPath(pawn, bodyType, basePath);
        Vector2 drawSize = apparel.def.graphicData?.drawSize ?? Vector2.one;
        Graphic graphic = GraphicDatabase.Get<Graphic_Multi>(path, ShaderDatabase.Cutout, drawSize, apparel.DrawColor);
        graphic = LatexApparelVisualCache.StylizeWornGraphic(graphic, apparel, isHood: false);
        rec = new ApparelGraphicRecord(graphic, apparel);
        __result = graphic != null;
        return false;
    }
}

[HarmonyPatch(typeof(FoodUtility), nameof(FoodUtility.WillEat), typeof(Pawn), typeof(Thing), typeof(Pawn), typeof(bool), typeof(bool))]
public static class Patch_NanoBodysuitWillEatThing
{
    public static void Postfix(Pawn p, ref bool __result)
    {
        if (!__result || p == null) return;
        if (BodyPortResolver.IsMouthBlocked(p, out _))
            __result = false;
    }
}

[HarmonyPatch(typeof(FoodUtility), nameof(FoodUtility.WillEat), typeof(Pawn), typeof(ThingDef), typeof(Pawn), typeof(bool), typeof(bool))]
public static class Patch_NanoBodysuitWillEatDef
{
    public static void Postfix(Pawn p, ref bool __result)
    {
        if (!__result || p == null) return;
        if (BodyPortResolver.IsMouthBlocked(p, out _))
            __result = false;
    }
}

[HarmonyPatch(typeof(Pawn_InteractionsTracker), nameof(Pawn_InteractionsTracker.TryInteractWith))]
public static class Patch_NanoBodysuitSocial
{
    public static bool Prefix(Pawn ___pawn, ref bool __result)
    {
        if (___pawn == null) return true;
        if (NanoBodysuitUtility.MouthCovered(___pawn))
        {
            if (NanoBodysuitUtility.TryOpenMouth(___pawn)) return true;
            __result = false;
            return false;
        }
        if (BodyPortResolver.IsMouthBlocked(___pawn, out _))
        {
            __result = false;
            return false;
        }
        return true;
    }
}

[HarmonyPatch(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.StartJob))]
public static class Patch_NanoBodysuitStartJob
{
    static AccessTools.FieldRef<Pawn_JobTracker, Pawn> _pawnField;

    public static bool Prepare()
    {
        _pawnField = AccessTools.FieldRefAccess<Pawn_JobTracker, Pawn>("pawn");
        return _pawnField != null;
    }

    public static void Postfix(Pawn_JobTracker __instance, Job newJob)
    {
        if (__instance == null || newJob?.def == null) return;
        Pawn pawn = _pawnField(__instance);
        if (pawn == null || pawn.CurJob != newJob) return;
        // 12.6：经统一外部任务开口桥接入（无喂食机豁免）
        var ports = BodyFluid.Data.UnifiedBodyPort.None;
        if (NanoBodysuitUtility.NeedsExternalMouthBridge(newJob.def))
            ports |= BodyFluid.Data.UnifiedBodyPort.Head;
        if (NanoBodysuitUtility.NeedsExternalToiletBridge(newJob.def))
            ports |= BodyFluid.Data.UnifiedBodyPort.Urethra | BodyFluid.Data.UnifiedBodyPort.Anus;
        if (ports != BodyFluid.Data.UnifiedBodyPort.None)
            BodyFluid.Lactation.ExternalJobOpeningBridge.TryOpenForExternalJob(pawn, pawn, ports, out _);
        if (NanoBodysuitUtility.NeedsExternalBodyBridge(newJob.def))
        {
            const BodyFluid.Data.UnifiedBodyPort bodyPorts = BodyFluid.Data.UnifiedBodyPort.Genitals | BodyFluid.Data.UnifiedBodyPort.Anus;
            BodyFluid.Lactation.ExternalJobOpeningBridge.TryOpenForExternalJob(pawn, pawn, bodyPorts, out _);
            if (newJob.targetA.Thing is Pawn tA && tA != pawn)
                BodyFluid.Lactation.ExternalJobOpeningBridge.TryOpenForExternalJob(pawn, tA, bodyPorts, out _);
            if (newJob.targetB.Thing is Pawn tB && tB != pawn)
                BodyFluid.Lactation.ExternalJobOpeningBridge.TryOpenForExternalJob(pawn, tB, bodyPorts, out _);
        }
    }
}

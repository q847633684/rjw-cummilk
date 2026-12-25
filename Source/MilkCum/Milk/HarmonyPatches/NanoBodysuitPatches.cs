using System.Reflection;
using HarmonyLib;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Permissions;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.HarmonyPatches;

public static class Patch_NanoBodysuitGraphic
{
    internal static bool TryHandlePrefix(Apparel apparel, BodyTypeDef bodyType, ref bool __result, ref ApparelGraphicRecord rec)
    {
        if (!NanoBodysuitUtility.IsNanoSuit(apparel)) return true;
        Comp_NanoBodysuit comp = apparel.TryGetComp<Comp_NanoBodysuit>();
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
        if (BodyPortResolver.IsMouthBlocked(p, out _) || !NanoBodysuitUtility.CanQueryMouth(p))
            __result = false;
    }
}

[HarmonyPatch(typeof(FoodUtility), nameof(FoodUtility.WillEat), typeof(Pawn), typeof(ThingDef), typeof(Pawn), typeof(bool), typeof(bool))]
public static class Patch_NanoBodysuitWillEatDef
{
    public static void Postfix(Pawn p, ref bool __result)
    {
        if (!__result || p == null) return;
        if (BodyPortResolver.IsMouthBlocked(p, out _) || !NanoBodysuitUtility.CanQueryMouth(p))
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
        if (__instance == null || newJob == null) return;
        Pawn pawn = _pawnField(__instance);
        if (pawn == null || pawn.CurJob != newJob) return;
        NanoBodysuitUtility.NotifyJobStarting(pawn, newJob);
    }
}

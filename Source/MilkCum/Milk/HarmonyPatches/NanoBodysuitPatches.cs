using System.Reflection;
using HarmonyLib;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.HarmonyPatches;

[HarmonyPatch(typeof(ApparelGraphicRecordGetter), nameof(ApparelGraphicRecordGetter.TryGetGraphicApparel))]
public static class Patch_NanoBodysuitGraphic
{
    public static bool Prefix(Apparel apparel, BodyTypeDef bodyType, ref bool __result, ref ApparelGraphicRecord rec)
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
        rec = new ApparelGraphicRecord(graphic, apparel);
        __result = graphic != null;
        return false;
    }
}

[HarmonyPatch]
public static class Patch_NanoBodysuitHoodDraw
{
    static MethodBase _target;
    static AccessTools.FieldRef<PawnRenderer, Pawn> _pawnField;

    public static bool Prepare()
    {
        _target = AccessTools.Method(typeof(PawnRenderer), "RenderPawnAt");
        if (_target == null) return false;
        _pawnField = AccessTools.FieldRefAccess<PawnRenderer, Pawn>("pawn");
        return true;
    }

    public static MethodBase TargetMethod() => _target;

    public static void Postfix(PawnRenderer __instance)
    {
        Pawn pawn = _pawnField(__instance);
        if (pawn?.Map == null || !pawn.Spawned || pawn.Dead) return;
        Comp_NanoBodysuit comp = NanoBodysuitUtility.GetWornComp(pawn);
        string path = NanoBodysuitUtility.HoodPath(comp);
        if (path.NullOrEmpty()) return;
        Graphic graphic = GraphicDatabase.Get<Graphic_Multi>(path, ShaderDatabase.Cutout, Vector2.one, Color.white);
        graphic?.Draw(pawn.DrawPos, pawn.Rotation, pawn);
    }
}

[HarmonyPatch(typeof(Pawn_ApparelTracker), nameof(Pawn_ApparelTracker.IsLocked))]
public static class Patch_NanoBodysuitIsLocked
{
    public static void Postfix(Apparel apparel, ref bool __result)
    {
        if (__result || apparel == null) return;
        Comp_NanoBodysuit comp = apparel.TryGetComp<Comp_NanoBodysuit>();
        if (comp != null && comp.AnyLocked)
            __result = true;
    }
}

[HarmonyPatch]
public static class Patch_NanoBodysuitTryDrop
{
    static AccessTools.FieldRef<Pawn_ApparelTracker, Pawn> _pawnField;

    public static bool Prepare()
    {
        _pawnField = AccessTools.FieldRefAccess<Pawn_ApparelTracker, Pawn>("pawn");
        return _pawnField != null;
    }

    public static MethodBase TargetMethod()
        => AccessTools.Method(typeof(Pawn_ApparelTracker), nameof(Pawn_ApparelTracker.TryDrop),
            new[] { typeof(Apparel), typeof(Apparel).MakeByRefType(), typeof(IntVec3), typeof(bool) });

    public static bool Prefix(Pawn_ApparelTracker __instance, Apparel ap, ref bool __result)
    {
        Comp_NanoBodysuit comp = ap?.TryGetComp<Comp_NanoBodysuit>();
        if (comp == null || !comp.AnyLocked) return true;
        Pawn pawn = __instance != null ? _pawnField(__instance) : null;
        if (pawn != null && pawn.Dead) return true;
        __result = false;
        return false;
    }
}

[HarmonyPatch(typeof(FoodUtility), nameof(FoodUtility.WillEat), typeof(Pawn), typeof(Thing), typeof(Pawn), typeof(bool), typeof(bool))]
public static class Patch_NanoBodysuitWillEatThing
{
    public static void Postfix(Pawn p, ref bool __result)
    {
        if (!__result || p == null) return;
        if (!NanoBodysuitUtility.CanQueryMouth(p))
            __result = false;
    }
}

[HarmonyPatch(typeof(FoodUtility), nameof(FoodUtility.WillEat), typeof(Pawn), typeof(ThingDef), typeof(Pawn), typeof(bool), typeof(bool))]
public static class Patch_NanoBodysuitWillEatDef
{
    public static void Postfix(Pawn p, ref bool __result)
    {
        if (!__result || p == null) return;
        if (!NanoBodysuitUtility.CanQueryMouth(p))
            __result = false;
    }
}

[HarmonyPatch(typeof(Pawn_InteractionsTracker), nameof(Pawn_InteractionsTracker.TryInteractWith))]
public static class Patch_NanoBodysuitSocial
{
    public static bool Prefix(Pawn ___pawn, ref bool __result)
    {
        if (___pawn == null || !NanoBodysuitUtility.MouthCovered(___pawn)) return true;
        if (NanoBodysuitUtility.TryOpenMouth(___pawn)) return true;
        __result = false;
        return false;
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

    public static void Prefix(Pawn_JobTracker __instance, Job newJob)
    {
        if (__instance == null) return;
        NanoBodysuitUtility.NotifyJobStarting(_pawnField(__instance), newJob);
    }
}

[HarmonyPatch(typeof(CompUnlockBondageGear), nameof(CompUnlockBondageGear.DoEffect))]
public static class Patch_NanoBodysuitHolokey
{
    public static bool Prefix(CompUnlockBondageGear __instance, Pawn p)
    {
        if (p?.apparel?.WornApparel == null) return true;
        CompHoloCryptoStamped keyStamp = __instance.parent?.TryGetComp<CompHoloCryptoStamped>();
        if (keyStamp == null) return true;

        Apparel lockedApp = null;
        var worn = p.apparel.WornApparel;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel app = worn[i];
            CompHoloCryptoStamped stamp = app?.TryGetComp<CompHoloCryptoStamped>();
            if (stamp == null || !stamp.matches(keyStamp)) continue;
            lockedApp = app;
            break;
        }
        Comp_NanoBodysuit nano = lockedApp?.TryGetComp<Comp_NanoBodysuit>();
        if (nano == null) return true;

        nano.SetSideLocked(true, false);
        nano.SetSideLocked(false, false);
        Messages.Message("MilkCum.NanoSuitUnlockedByKey".Translate(lockedApp.LabelCap), p, MessageTypeDefOf.SilentInput);
        __instance.parent.Destroy();
        return false;
    }
}

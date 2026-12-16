using System;
using System.Reflection;
using HarmonyLib;
using Cumpilation.Bukkake;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Compat;

/// <summary>[DUR] Aftermath Visuals：覆精最上层随 topWet01 变薄、发暗；不重画贴图。</summary>
public static class DurAftermathVisualsCompat
{
    const string PackageId = "dur.cumpilation.visuals";
    const int DryBuckets = 12;
    static bool _applied;
    static MethodInfo _getTier;
    static Type _overlayNodeType;

    public static bool Installed =>
        ModsConfig.IsActive(PackageId) || ModLister.GetActiveModWithIdentifier(PackageId) != null;

    /// <summary>DUR 身体覆精已画在 pawn 上时，乳井地图腹股精液叠层让位。</summary>
    public static bool PrefersBodyCumRenderOverlay(Pawn pawn)
    {
        if (!Installed || pawn == null || !pawn.IsAdult()) return false;
        EnsureTierLookup();
        var ctrl = DefDatabase<HediffDef>.GetNamedSilentFail("Cumpilation_Hediff_BukkakeController");
        var hediff = ctrl != null ? pawn.health?.hediffSet?.GetFirstHediffOfDef(ctrl) : null;
        if (hediff == null || hediff.Severity < 0.2f) return false;
        if (_getTier != null)
        {
            try
            {
                object boxed = _getTier.Invoke(null, new object[] { pawn, hediff, false });
                int tier = boxed is byte b ? b : System.Convert.ToInt32(boxed);
                return tier > 0;
            }
            catch
            {
                /* fall through */
            }
        }

        return hediff.Severity >= 0.25f;
    }

    static void EnsureTierLookup()
    {
        if (_getTier != null) return;
        var tierCache = GenTypes.GetTypeInAnyAssembly("PersonalWhoring.CumpilationVisuals.BukkakeTierCache");
        _getTier = tierCache?.GetMethod("GetTier", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
    }

    public static void ApplyPatches(Harmony harmony)
    {
        if (_applied || harmony == null || !Installed) return;
        _applied = true;

        _overlayNodeType = GenTypes.GetTypeInAnyAssembly("PersonalWhoring.CumpilationVisuals.PawnRenderNode_BukkakeOverlay");
        EnsureTierLookup();

        var workerType = GenTypes.GetTypeInAnyAssembly("PersonalWhoring.CumpilationVisuals.PawnRenderNodeWorker_BukkakeOverlay");
        var getMaterial = workerType != null
            ? AccessTools.Method(workerType, "GetMaterial", new[] { typeof(PawnRenderNode), typeof(PawnDrawParms) })
            : null;

        if (getMaterial != null)
        {
            harmony.Patch(getMaterial,
                postfix: new HarmonyMethod(typeof(DurAftermathVisualsCompat), nameof(GetMaterial_Postfix)));
            Log.Message("[MilkCum] DUR Aftermath Visuals bukkake dry overlay hook active.");
        }
        else
            Log.Warning("[MilkCum] DUR Aftermath Visuals present but PawnRenderNodeWorker_BukkakeOverlay.GetMaterial not found.");
    }

    public static void GetMaterial_Postfix(PawnRenderNode node, PawnDrawParms parms, ref Material __result)
    {
        if (__result == null || node?.hediff == null || parms.pawn == null) return;
        if (!parms.Portrait && parms.flags.FlagSet(PawnRenderFlags.Invisible)) return;

        var wetComp = node.hediff.TryGetComp<HediffComp_BukkakeSurfaceWet>();
        if (wetComp == null) return;

        bool isHead = IsHeadOverlay(node);
        int tier = ResolveTier(parms.pawn, node.hediff, isHead);
        if (tier < 3) return;

        float wet01 = wetComp.Wet01ForOverlay(isHead);
        float dry = 1f - Mathf.Clamp01(wet01);
        if (dry <= 0.001f) return;

        Color c = __result.color;
        int dryBucket = Mathf.Clamp(Mathf.FloorToInt(dry * DryBuckets), 0, DryBuckets - 1);
        float effect = (dryBucket + 0.5f) / DryBuckets;
        float alphaMult = Mathf.Lerp(1f, 0.32f, effect);
        Color dried = new Color(
            Mathf.Lerp(c.r, 0.50f, effect * 0.9f),
            Mathf.Lerp(c.g, 0.46f, effect * 0.9f),
            Mathf.Lerp(c.b, 0.40f, effect * 0.9f),
            c.a * alphaMult);
        if (__result.mainTexture is Texture2D tex)
            __result = MaterialPool.MatFrom(tex, __result.shader, dried);
    }

    static bool IsHeadOverlay(PawnRenderNode node)
    {
        if (_overlayNodeType == null || node == null || !_overlayNodeType.IsInstanceOfType(node)) return false;
        var propsField = AccessTools.Field(node.GetType().BaseType ?? node.GetType(), "props");
        var props = propsField?.GetValue(node);
        if (props == null) return false;
        var isHead = AccessTools.Field(props.GetType(), "isHead");
        return isHead != null && (bool)isHead.GetValue(props);
    }

    static int ResolveTier(Pawn pawn, Hediff controller, bool isHead)
    {
        if (_getTier == null || controller == null) return 0;
        try
        {
            object boxed = _getTier.Invoke(null, new object[] { pawn, controller, isHead });
            return boxed is byte b ? b : Convert.ToInt32(boxed);
        }
        catch
        {
            return 0;
        }
    }
}
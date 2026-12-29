using System;
using System.Reflection;
using Cumpilation.Bukkake;
using Cumpilation.Bukkake.Visuals;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Compat;

/// <summary>
/// 内置 <see cref="PawnRenderNodeWorker_BukkakeOverlay"/> 已含风干叠色；
/// 仅在外部 [DUR] Aftermath Visuals 仍被加载时给其 GetMaterial 打同款 postfix（与 incompatibleWith 双保险）。
/// </summary>
public static class DurAftermathVisualsCompat
{
    const string PackageId = "dur.cumpilation.visuals";
    static bool _applied;
    static MethodInfo _externalGetTier;
    static Func<Pawn, Hediff, bool, int> _externalGetTierDel;
    static Type _externalOverlayNodeType;
    static FieldInfo _externalOverlayPropsField;
    static FieldInfo _externalOverlayIsHeadField;
    static HediffDef _bukkakeCtrl;
    static HediffDef _spunkkakeCtrl;
    static readonly object[] _tierInvokeBuffer = new object[3];

    static HediffDef BukkakeCtrl =>
        _bukkakeCtrl ??= DefDatabase<HediffDef>.GetNamedSilentFail("Cumpilation_Hediff_BukkakeController");

    static HediffDef SpunkkakeCtrl =>
        _spunkkakeCtrl ??= DefDatabase<HediffDef>.GetNamedSilentFail("Cumpilation_Hediff_SpunkkakeController");

    public static bool ExternalModActive =>
        ModsConfig.IsActive(PackageId) || ModLister.GetActiveModWithIdentifier(PackageId) != null;

    static Hediff PrimaryBodyCumController(Pawn pawn)
    {
        var set = pawn?.health?.hediffSet;
        if (set == null) return null;
        Hediff best = null;
        float bestSev = 0.2f;
        if (BukkakeCtrl != null)
        {
            var h = set.GetFirstHediffOfDef(BukkakeCtrl);
            if (h != null && h.Severity >= bestSev) { best = h; bestSev = h.Severity; }
        }
        if (SpunkkakeCtrl != null)
        {
            var h = set.GetFirstHediffOfDef(SpunkkakeCtrl);
            if (h != null && h.Severity >= 0.2f && (best == null || h.Severity > best.Severity))
                best = h;
        }
        return best;
    }

    /// <summary>乳井内置或多层 T3 身体覆精时，地图腹股精液叠层让位。</summary>
    public static bool PrefersBodyCumRenderOverlay(Pawn pawn)
    {
        if (pawn == null) return false;

        var hediff = PrimaryBodyCumController(pawn);
        if (hediff == null) return false;

        if (ExternalModActive)
        {
            int tier = ResolveExternalTier(pawn, hediff, false);
            if (tier > 0) return true;
        }
        else
        {
            if (BukkakeTierCache.GetTier(pawn, hediff, false) > 0) return true;
        }

        return hediff.Severity >= 0.25f;
    }

    public static void ApplyPatches(Harmony harmony)
    {
        if (_applied || harmony == null || !ExternalModActive) return;
        _applied = true;

        _externalOverlayNodeType = GenTypes.GetTypeInAnyAssembly("PersonalWhoring.CumpilationVisuals.PawnRenderNode_BukkakeOverlay");
        EnsureExternalTierLookup();
        if (_externalOverlayNodeType != null)
        {
            var propsType = _externalOverlayNodeType.BaseType ?? _externalOverlayNodeType;
            _externalOverlayPropsField = AccessTools.Field(propsType, "props");
            var sampleProps = _externalOverlayPropsField?.FieldType;
            if (sampleProps != null)
                _externalOverlayIsHeadField = AccessTools.Field(sampleProps, "isHead");
        }

        var workerType = GenTypes.GetTypeInAnyAssembly("PersonalWhoring.CumpilationVisuals.PawnRenderNodeWorker_BukkakeOverlay");
        var getMaterial = workerType != null
            ? AccessTools.Method(workerType, "GetMaterial", new[] { typeof(PawnRenderNode), typeof(PawnDrawParms) })
            : null;

        if (getMaterial != null)
        {
            harmony.Patch(getMaterial,
                postfix: new HarmonyMethod(typeof(DurAftermathVisualsCompat), nameof(GetMaterial_Postfix)));
            Log.Warning("[BodyFluid] External DUR Aftermath Visuals detected alongside BodyFluid; dry overlay hooked on external worker. Prefer disabling dur.cumpilation.visuals.");
        }
        else
            Log.Warning("[BodyFluid] External DUR Aftermath Visuals present but PawnRenderNodeWorker_BukkakeOverlay.GetMaterial not found.");
    }

    public static void GetMaterial_Postfix(PawnRenderNode node, PawnDrawParms parms, ref Material __result)
    {
        if (__result == null || node?.hediff == null || parms.pawn == null) return;
        if (!parms.Portrait && parms.flags.FlagSet(PawnRenderFlags.Invisible)) return;

        bool isHead = IsExternalHeadOverlay(node);
        int tier = ExternalModActive ? ResolveExternalTier(parms.pawn, node.hediff, isHead) : BukkakeTierCache.GetTier(parms.pawn, node.hediff, isHead);
        __result = BukkakeOverlayDryMaterial.ApplySurfaceDry(__result, node.hediff, isHead, tier);
    }

    static void EnsureExternalTierLookup()
    {
        if (_externalGetTier != null) return;
        var tierCache = GenTypes.GetTypeInAnyAssembly("PersonalWhoring.CumpilationVisuals.BukkakeTierCache");
        _externalGetTier = tierCache?.GetMethod("GetTier", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        if (_externalGetTier == null || !_externalGetTier.IsStatic) return;
        try
        {
            _externalGetTierDel = (Func<Pawn, Hediff, bool, int>)Delegate.CreateDelegate(
                typeof(Func<Pawn, Hediff, bool, int>), _externalGetTier);
        }
        catch
        {
            _externalGetTierDel = null;
        }
    }

    static int ResolveExternalTier(Pawn pawn, Hediff controller, bool isHead)
    {
        EnsureExternalTierLookup();
        if (controller == null) return 0;
        if (_externalGetTierDel != null)
        {
            try { return _externalGetTierDel(pawn, controller, isHead); }
            catch { return 0; }
        }
        if (_externalGetTier == null) return 0;
        try
        {
            _tierInvokeBuffer[0] = pawn;
            _tierInvokeBuffer[1] = controller;
            _tierInvokeBuffer[2] = isHead;
            object boxed = _externalGetTier.Invoke(null, _tierInvokeBuffer);
            return boxed is byte b ? b : Convert.ToInt32(boxed);
        }
        catch
        {
            return 0;
        }
    }

    static bool IsExternalHeadOverlay(PawnRenderNode node)
    {
        if (node is PawnRenderNode_BukkakeOverlay builtin)
            return builtin.Props.isHead;
        if (_externalOverlayNodeType == null || node == null || !_externalOverlayNodeType.IsInstanceOfType(node)) return false;
        if (_externalOverlayPropsField == null || _externalOverlayIsHeadField == null) return false;
        var props = _externalOverlayPropsField.GetValue(node);
        return props != null && (bool)_externalOverlayIsHeadField.GetValue(props);
    }
}
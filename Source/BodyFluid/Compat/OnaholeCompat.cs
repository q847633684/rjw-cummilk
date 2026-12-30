using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using HarmonyLib;
using BodyFluid.Core;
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

/// <summary>RJW Onahole Extension 软联动：未装则无效果。</summary>
public static class OnaholeCompat
{
    struct PumpPauseState
    {
        public bool BreastWasOn;
        public bool GenitalWasOn;
    }

    static bool _applied;
    static Func<Pawn, bool> _isOnaholeDel;
    static MethodInfo _milkingDoEffects;
    static Action<object, float, ThingDef> _bedPumpMilkDel;
    static Func<object, Hediff> _milkingParentGetter;
    static Func<object, object> _milkingPropsGetter;
    static Func<object, object> _milkingBedGetter;
    static Func<object, List<float>> _milkingMilkPerTickGetter;
    static ThingDef _cumpilationPlugDef;
    static readonly Dictionary<int, PumpPauseState> PauseByPawnId = new();
    static readonly List<string> OnaholeModPackageIds = new()
    {
        "rjw.onahole",
        "rim.job.world.onahole",
        "rim.job.world.onahole.ext"
    };
    static bool? _installed;

    public static bool Installed
    {
        get
        {
            if (!_installed.HasValue)
                _installed = ModLister.AnyFromListActive(OnaholeModPackageIds);
            return _installed.Value;
        }
    }

    public static void ClearTransientCaches() => PauseByPawnId.Clear();

    public static void ApplyPatches(Harmony harmony)
    {
        if (_applied || harmony == null || !Installed) return;
        _applied = true;
        try
        {
            Type bedType = AccessTools.TypeByName("RJW_Onahole.Building_OnaholeBed");
            if (bedType == null)
            {
                Log.Message("[BodyFluid] Onahole bed type not found; soft link inactive.");
                return;
            }

            var bind = AccessTools.Method(bedType, "Notify_PawnBind");
            var unbind = AccessTools.Method(bedType, "Notify_PawnUnbind");
            if (bind != null)
                harmony.Patch(bind, postfix: new HarmonyMethod(typeof(OnaholeCompat), nameof(OnBind_Postfix)));
            if (unbind != null)
                harmony.Patch(unbind, postfix: new HarmonyMethod(typeof(OnaholeCompat), nameof(OnUnbind_Postfix)));

            harmony.Patch(
                AccessTools.Method(typeof(Comp_PortableBreastPump), nameof(Comp_PortableBreastPump.CompTickRare)),
                prefix: new HarmonyMethod(typeof(OnaholeCompat), nameof(BreastPumpTick_Prefix)));
            harmony.Patch(
                AccessTools.Method(typeof(Comp_PortableGenitalPumpBase), nameof(Comp_PortableGenitalPumpBase.CompTickRare)),
                prefix: new HarmonyMethod(typeof(OnaholeCompat), nameof(GenitalPumpTick_Prefix)));

            harmony.Patch(
                AccessTools.Method(typeof(ApparelGraphicRecordGetter), nameof(ApparelGraphicRecordGetter.TryGetGraphicApparel)),
                prefix: new HarmonyMethod(typeof(OnaholeCompat), nameof(PlugGraphic_Prefix)));

            Type hediffMilking = AccessTools.TypeByName("RJW_Onahole.Hediffs.HediffComp_MilkingMachine");
            _milkingDoEffects = hediffMilking != null
                ? AccessTools.Method(hediffMilking, "DoEffects")
                : null;
            PropertyInfo milkingBedProperty = null;
            if (_milkingDoEffects != null)
            {
                var hediffParentField = AccessTools.Field(typeof(HediffComp), "parent");
                var milkingPropsProperty = AccessTools.Property(hediffMilking, "Props");
                var propsType = milkingPropsProperty?.PropertyType;
                FieldInfo milkPerTickField = propsType != null
                    ? AccessTools.Field(propsType, "milkPerTick")
                    : null;
                var compBase = hediffMilking.BaseType ?? hediffMilking;
                milkingBedProperty = AccessTools.Property(compBase, "Bed");
                if (hediffParentField != null)
                    _milkingParentGetter = CompileFieldGetter<Hediff>(hediffParentField);
                if (milkingPropsProperty != null)
                    _milkingPropsGetter = CompilePropertyGetter(milkingPropsProperty);
                if (milkingBedProperty != null)
                    _milkingBedGetter = CompilePropertyGetter(milkingBedProperty);
                if (milkPerTickField != null)
                    _milkingMilkPerTickGetter = CompileFieldGetter<List<float>>(milkPerTickField);
                harmony.Patch(_milkingDoEffects,
                    prefix: new HarmonyMethod(typeof(OnaholeCompat), nameof(MilkingMachine_DoEffects_Prefix)));
            }

            Type bedTypeForPump = AccessTools.TypeByName("RJW_Onahole.Building_OnaholeBed");
            var bedPumpMilk = bedTypeForPump != null
                ? AccessTools.Method(bedTypeForPump, "PumpMilk", new[] { typeof(float), typeof(ThingDef) })
                : null;
            if (bedPumpMilk != null)
                _bedPumpMilkDel = CompilePumpMilk(bedPumpMilk);

            var isOnahole = AccessTools.Method("RJW_Onahole.Extensions.OnaholeExt:IsOnahole", new[] { typeof(Pawn) });
            if (isOnahole != null && isOnahole.IsStatic)
                _isOnaholeDel = (Func<Pawn, bool>)Delegate.CreateDelegate(typeof(Func<Pawn, bool>), isOnahole);

            _cumpilationPlugDef = DefDatabase<ThingDef>.GetNamedSilentFail("Cumpilation_Apparel_Plug");

            Log.Message("[BodyFluid] Onahole soft link active (bind/unbind, portable pump, plug hide, milk pool).");
        }
        catch (Exception ex)
        {
            Log.Warning($"[BodyFluid] Onahole compat skipped: {ex.Message}");
        }
    }

    static Func<object, T> CompileFieldGetter<T>(FieldInfo field)
    {
        var obj = Expression.Parameter(typeof(object), "o");
        Expression access = Expression.Field(Expression.Convert(obj, field.DeclaringType), field);
        if (access.Type != typeof(T))
            access = Expression.Convert(access, typeof(T));
        return Expression.Lambda<Func<object, T>>(access, obj).Compile();
    }

    static Func<object, object> CompilePropertyGetter(PropertyInfo property)
    {
        var obj = Expression.Parameter(typeof(object), "o");
        Expression access = Expression.Property(Expression.Convert(obj, property.DeclaringType), property);
        if (access.Type != typeof(object))
            access = Expression.Convert(access, typeof(object));
        return Expression.Lambda<Func<object, object>>(access, obj).Compile();
    }

    static Action<object, float, ThingDef> CompilePumpMilk(MethodInfo method)
    {
        var bed = Expression.Parameter(typeof(object), "bed");
        var drained = Expression.Parameter(typeof(float), "drained");
        var milkDef = Expression.Parameter(typeof(ThingDef), "milkDef");
        var call = Expression.Call(Expression.Convert(bed, method.DeclaringType), method, drained, milkDef);
        return Expression.Lambda<Action<object, float, ThingDef>>(call, bed, drained, milkDef).Compile();
    }

    // Harmony passes Bed + Pawn from Building_OnaholeBed.Notify_PawnBind — keep signature compatible via object pawn param.
    public static void OnBind_Postfix(Pawn pawn)
    {
        if (pawn == null) return;
        PausePortableGear(pawn);
        BodyFluidVisualHelper.PulseActivity(pawn, cum: 0.12f, girl: 0.1f);
    }

    public static void OnUnbind_Postfix(Pawn pawn)
    {
        if (pawn == null) return;
        if (!PauseByPawnId.TryGetValue(pawn.thingIDNumber, out PumpPauseState state))
            return;
        PauseByPawnId.Remove(pawn.thingIDNumber);
        Comp_PortableBreastPump.TryResumePumpAfterAccess(pawn, state.BreastWasOn);
        Comp_PortableGenitalPumpBase.TryResumeGenitalPumpAfterAccess(pawn, state.GenitalWasOn);
    }

    static void PausePortableGear(Pawn pawn)
    {
        var state = new PumpPauseState();
        Comp_PortableBreastPump.TryStopPumpForAccess(pawn, pawn, out state.BreastWasOn);
        Comp_PortableGenitalPumpBase.TryStopGenitalPumpForAccess(pawn, pawn, out state.GenitalWasOn);
        PauseByPawnId[pawn.thingIDNumber] = state;
    }

    public static bool IsPawnBound(Pawn pawn)
    {
        if (pawn == null || !Installed) return false;
        if (_isOnaholeDel == null) return PauseByPawnId.ContainsKey(pawn.thingIDNumber);
        return _isOnaholeDel(pawn);
    }

    public static bool ShouldHidePlug(Pawn wearer, Apparel apparel)
    {
        if (wearer == null || apparel == null || !IsPawnBound(wearer)) return false;
        return _cumpilationPlugDef != null && apparel.def == _cumpilationPlugDef;
    }

    public static bool BreastPumpTick_Prefix(Comp_PortableBreastPump __instance)
    {
        if (!Installed) return true;
        Pawn wearer = (__instance.parent as Apparel)?.Wearer;
        if (wearer == null || !IsPawnBound(wearer)) return true;
        if (__instance.AutoPump)
            Comp_PortableBreastPump.TryStopPumpForAccess(wearer, wearer, out _);
        return false;
    }

    public static bool GenitalPumpTick_Prefix(Comp_PortableGenitalPumpBase __instance)
    {
        if (!Installed) return true;
        Pawn wearer = (__instance.parent as Apparel)?.Wearer;
        if (wearer == null || !IsPawnBound(wearer)) return true;
        if (__instance.AutoPump)
            Comp_PortableGenitalPumpBase.TryStopGenitalPumpForAccess(wearer, wearer, out _);
        return false;
    }

    public static bool PlugGraphic_Prefix(Apparel apparel, ref bool __result, ref ApparelGraphicRecord rec)
    {
        if (!ShouldHidePlug(apparel?.Wearer, apparel)) return true;
        rec = new ApparelGraphicRecord(null, null);
        __result = false;
        return false;
    }

    /// <summary>Onahole 挤奶模块改走乳井双池扣量，避免 fullness 对账与床储奶各抽一遍。</summary>
    public static bool MilkingMachine_DoEffects_Prefix(object __instance)
    {
        if (!Installed || __instance == null) return true;
        Hediff parent = _milkingParentGetter?.Invoke(__instance);
        Pawn pawn = parent?.pawn;
        if (pawn == null) return true;
        var eq = pawn.Comp_BodyFluidMilkable();
        if (eq == null || !pawn.IsLactating()) return true;

        var props = _milkingPropsGetter?.Invoke(__instance);
        var milkPerTick = props != null ? _milkingMilkPerTickGetter?.Invoke(props) : null;
        if (milkPerTick == null || parent == null || parent.CurStageIndex < 0 || parent.CurStageIndex >= milkPerTick.Count)
            return false;

        float pumped = milkPerTick[parent.CurStageIndex];
        if (pumped <= 0f) return false;

        float poolTotal = eq.TotalPoolEquivalent();
        if (poolTotal <= DualMilkStoreMath.Epsilon) return false;

        float request = pumped * Mathf.Max(poolTotal, eq.maxFullness * 0.01f);
        float drained = eq.DrainDualStore(request, ignoreBreastLock: true, countAsEmptying: true, wantIsNutrition: false);
        if (drained <= DualMilkStoreMath.Epsilon) return false;

        object bed = _milkingBedGetter?.Invoke(__instance);
        if (bed != null && _bedPumpMilkDel != null)
        {
            ThingDef milkDef = pawn.MilkDef();
            float pumpUnits = ConvertDrainedPoolToBedItems(drained, milkDef);
            _bedPumpMilkDel(bed, pumpUnits, milkDef);
        }
        return false;
    }

    /// <summary>
    /// 将乳池当量换算为 Onahole 床储奶件数：人奶基准 1 池单位 = 1 瓶（0.85 营养），
    /// 动物奶（如原版 Milk，0.05 营养/份）按营养等价换算为 17 份/池单位，排除精液等极低营养体液。
    /// </summary>
    static float ConvertDrainedPoolToBedItems(float drainedPool, ThingDef milkDef)
    {
        if (drainedPool <= 0f || milkDef == null) return drainedPool;
        ThingDef humanMilk = BodyFluidDefOf.BodyFluid_HumanMilk;
        if (milkDef == humanMilk) return drainedPool;
        if (milkDef.defName == "Cumpilation_Cum" || milkDef.defName == "BodyFluid_FrozenSemenStraw")
            return drainedPool;

        float humanNut = humanMilk?.ingestible?.CachedNutrition ?? 0.85f;
        if (humanNut <= 0.01f) humanNut = 0.85f;

        if (milkDef.defName == "Milk")
            return drainedPool * (humanNut / FluidRecipeMath.VanillaMilkNutrition);

        float itemNut = milkDef.ingestible?.CachedNutrition ?? 0f;
        if (itemNut >= 0.04f && itemNut < humanNut - 0.01f)
            return drainedPool * Mathf.Clamp(humanNut / itemNut, 1f, 30f);

        return drainedPool;
    }
}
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
using rjw;
using Cumpilation.Gathering;

namespace BodyFluid.Compat;

/// <summary>RJW Onahole Extension 软联动：未装则无效果。</summary>
public static class OnaholeCompat
{
    struct MilkStampContext
    {
        public Pawn Pawn;
        public Comp_BodyFluidMilkable Milkable;
        public float Quality;
        public bool Active;
    }

    [ThreadStatic] static MilkStampContext _milkStampCtx;
    [ThreadStatic] static int _cumCollectorConvertDepth;
    static readonly List<string> MilkingDrainedKeysScratch = new(4);
    static ThingDef _vanillaMilkDef;
    static Func<Pawn, object> _getOnaholeBedDel;
    static Func<object, float, ThingDef, float> _bedTryStoreCumDel;
    static Action<SexFluidDef, float> _setFluidPerBedUnitDel;
    public static bool ShouldSelfDivertLeakedCum { get; private set; }

    static bool _applied;
    static Func<Pawn, bool> _isOnaholeDel;
    static MethodInfo _milkingDoEffects;
    static Action<object, float, ThingDef> _bedPumpMilkDel;
    static Func<object, Hediff> _milkingParentGetter;
    static Func<object, object> _milkingPropsGetter;
    static Func<object, object> _milkingBedGetter;
    static Func<object, List<float>> _milkingMilkPerTickGetter;
    static ThingDef _cumpilationPlugDef;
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

    public static void ClearTransientCaches() { }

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
            if (bind != null)
                harmony.Patch(bind, postfix: new HarmonyMethod(typeof(OnaholeCompat), nameof(OnBind_Postfix)));
            var tryStore = AccessTools.Method(bedType, "TryStore", new[] { typeof(Thing) });
            if (tryStore != null)
                harmony.Patch(tryStore, prefix: new HarmonyMethod(typeof(OnaholeCompat), nameof(BedTryStore_Prefix)));
            Type collectorType = AccessTools.TypeByName("RJW_Onahole.Comps.CompCumCollector");
            var convert = collectorType != null ? AccessTools.Method(collectorType, "TryConvertFilth") : null;
            if (convert != null)
                harmony.Patch(convert,
                    prefix: new HarmonyMethod(typeof(OnaholeCompat), nameof(CumCollector_TryConvertFilth_Prefix)),
                    finalizer: new HarmonyMethod(typeof(OnaholeCompat), nameof(CumCollector_TryConvertFilth_Finalizer)));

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

            SetupCumpilationSelfBridge();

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
        if (pawn == null || !IsPawnBound(pawn)) return;
        ClearBoundPumpStim(pawn);
        BodyFluidVisualHelper.PulseActivity(pawn, cum: 0.12f, girl: 0.1f);
    }

    static void ClearBoundPumpStim(Pawn pawn)
    {
        Comp_BodyFluidMilkable eq = pawn?.Comp_BodyFluidMilkable();
        if (eq == null) return;
        if (Find.TickManager != null && eq.portablePumpStimUntilTick > Find.TickManager.TicksGame)
            eq.portablePumpStimUntilTick = 0;
        LactationPhysiologyHelper.EndSessionDrain(eq);
    }
    public static bool IsPawnBound(Pawn pawn)
    {
        if (pawn == null || !Installed) return false;
        if (_isOnaholeDel == null) return false;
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
        ClearBoundPumpStim(wearer);
        return false;
    }

    public static bool GenitalPumpTick_Prefix(Comp_PortableGenitalPumpBase __instance)
    {
        if (!Installed) return true;
        Pawn wearer = (__instance.parent as Apparel)?.Wearer;
        if (wearer == null || !IsPawnBound(wearer)) return true;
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
        if (eq == null || eq.UseVanillaAnimalTrack || !pawn.IsMilkable() || !pawn.IsLactating()) return true;

        var props = _milkingPropsGetter?.Invoke(__instance);
        var milkPerTick = props != null ? _milkingMilkPerTickGetter?.Invoke(props) : null;
        if (milkPerTick == null || parent == null || parent.CurStageIndex < 0 || parent.CurStageIndex >= milkPerTick.Count)
            return false;

        float pumped = milkPerTick[parent.CurStageIndex];
        if (pumped <= 0f) return false;

        float poolTotal = eq.TotalPoolEquivalent();
        if (poolTotal <= DualMilkStoreMath.Epsilon) return false;

        float request = pumped * Mathf.Max(poolTotal, eq.maxFullness * 0.01f);
        MilkingDrainedKeysScratch.Clear();
        float drained = eq.DrainDualStore(request, MilkingDrainedKeysScratch, ignoreBreastLock: true, countAsEmptying: true, wantIsNutrition: false);
        if (drained <= DualMilkStoreMath.Epsilon) return false;

        // 泌乳维持由 DrainDualStore 内 NotifyCountedDrain 负责；不碰原版 Severity（本模 Severity = 产量档）。
        var lactHediff = pawn.LactatingHediffWithComps();
        lactHediff?.OnGatheredLetdownByKeys(MilkingDrainedKeysScratch, 0.3f);
        lactHediff?.OnGathered(drained * 0.25f);

        object bed = _milkingBedGetter?.Invoke(__instance);
        if (bed != null && _bedPumpMilkDel != null)
        {
            string primaryKey = MilkingDrainedKeysScratch.Count > 0 ? MilkingDrainedKeysScratch[0] : null;
            ThingDef milkDef = (!string.IsNullOrEmpty(primaryKey) ? eq.ResolveMilkDefForSide(primaryKey) : null) ?? pawn.MilkDef();
            if (milkDef == null)
            {
                milkDef = pawn.RaceProps?.Humanlike == true
                    ? BodyFluidDefOf.BodyFluid_HumanMilk
                    : (_vanillaMilkDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("Milk"));
            }
            float pumpUnits = ConvertDrainedPoolToBedItems(drained, milkDef);
            float stampQuality = MilkQualityHelper.QualityForGather(pawn, MilkingDrainedKeysScratch);
            try
            {
                _milkStampCtx = new MilkStampContext { Pawn = pawn, Milkable = eq, Quality = stampQuality, Active = true };
                _bedPumpMilkDel(bed, pumpUnits, milkDef);
            }
            finally
            {
                _milkStampCtx = default;
            }
        }
        return false;
    }

    public static void BedTryStore_Prefix(Thing thing)
    {
        if (thing == null) return;
        MilkStampContext ctx = _milkStampCtx;
        if (ctx.Active && ctx.Pawn != null)
        {
            if (thing.TryGetComp<Comp_ShowProducer>() is Comp_ShowProducer show)
            {
                if (ctx.Pawn.RaceProps?.Humanlike == true)
                {
                    show.producer = ctx.Pawn;
                    show.producerKind = ctx.Pawn.kindDef;
                }
                if (ctx.Quality >= 0f) show.milkQuality = ctx.Quality;
                LactationPhysiologyHelper.ApplyColostrumStamp(show, ctx.Milkable);
                var fo = Comp_ShowProducer.FlavorFromDef(thing.def);
                if (fo != MilkFlavorOrigin.None) show.ApplyFlavorStamp(fo);
            }
            if (thing.TryGetComp<Comp_DonorSemen>() is Comp_DonorSemen donor)
            {
                donor.donor = ctx.Pawn;
                donor.donorKind = ctx.Pawn.kindDef;
                float vitality = GenitalStateSync.ComputeSpermVitality(ctx.Pawn);
                HediffDef prepDef = DefDatabase<HediffDef>.GetNamedSilentFail(Recipe_HighVitalitySemenPrep.HediffDefName);
                if (vitality > 0.001f && prepDef != null && ctx.Pawn.health?.hediffSet?.HasHediff(prepDef) == true)
                    vitality = Mathf.Clamp01(Mathf.Max(vitality + 0.18f, 0.95f));
                donor.vitality = vitality;
                donor.filledAtTick = Find.TickManager?.TicksGame ?? -1;
            }
            return;
        }
        if (_cumCollectorConvertDepth > 0
            && thing.TryGetComp<Comp_ShowProducer>() is Comp_ShowProducer mixed && mixed.producer == null)
            mixed.mixedProducer = true;
    }

    public static void CumCollector_TryConvertFilth_Prefix() => _cumCollectorConvertDepth++;

    public static void CumCollector_TryConvertFilth_Finalizer(Exception __exception)
    {
        if (_cumCollectorConvertDepth > 0) _cumCollectorConvertDepth--;
    }

    static void SetupCumpilationSelfBridge()
    {
        if (AccessTools.TypeByName("RJW_Onahole.CumpilationBootstrap") != null) return; // 上游空壳桥已接管
        try
        {
            var getBed = AccessTools.Method("RJW_Onahole.Extensions.OnaholeExt:OnaholeBed", new[] { typeof(Pawn) });
            Type bedType = AccessTools.TypeByName("RJW_Onahole.Building_OnaholeBed");
            var tryStoreCum = bedType != null ? AccessTools.Method(bedType, "TryStoreCum", new[] { typeof(float), typeof(ThingDef) }) : null;
            var setUnit = AccessTools.Method("RJW_Onahole.Data.FluidBedUnits:SetFluidPerBedUnit", new[] { typeof(SexFluidDef), typeof(float) });
            if (getBed != null)
            {
                var p = Expression.Parameter(typeof(Pawn), "p");
                _getOnaholeBedDel = Expression.Lambda<Func<Pawn, object>>(Expression.Convert(Expression.Call(getBed, p), typeof(object)), p).Compile();
            }
            if (tryStoreCum != null)
            {
                var b = Expression.Parameter(typeof(object), "b");
                var a = Expression.Parameter(typeof(float), "a");
                var d = Expression.Parameter(typeof(ThingDef), "d");
                _bedTryStoreCumDel = Expression.Lambda<Func<object, float, ThingDef, float>>(
                    Expression.Call(Expression.Convert(b, bedType), tryStoreCum, a, d), b, a, d).Compile();
            }
            if (setUnit != null)
                _setFluidPerBedUnitDel = (Action<SexFluidDef, float>)Delegate.CreateDelegate(typeof(Action<SexFluidDef, float>), setUnit);

            SexFluidDef cumDef = DefDatabase<SexFluidDef>.GetNamedSilentFail("Cum");
            ThingDef cumThing = DefDatabase<ThingDef>.GetNamedSilentFail("Cumpilation_Cum");
            FluidGatheringDef gathering = cumDef != null ? GatheringUtility.LookupFluidGatheringDef(cumDef) : null;
            if (cumDef != null && cumThing != null && gathering != null && gathering.fluidRequiredForOneUnit > 0f)
            {
                if (cumDef.consumable == null)
                {
                    cumDef.baseNutrition = 0f;
                    cumDef.consumable = cumThing;
                    cumDef.consumableFluidRatio = 1f / gathering.fluidRequiredForOneUnit;
                }
                if (gathering.filthNecessaryForOneUnit > 0 && _setFluidPerBedUnitDel != null)
                    _setFluidPerBedUnitDel(cumDef, gathering.fluidRequiredForOneUnit / gathering.filthNecessaryForOneUnit);
            }

            if (_getOnaholeBedDel != null && _bedTryStoreCumDel != null)
            {
                ShouldSelfDivertLeakedCum = true;
                Log.Message("[BodyFluid] Onahole Cumpilation self-bridge active (vegapnk.cumpilation stub not required).");
            }
            else
                Log.Warning("[BodyFluid] Onahole Extension detected without vegapnk.cumpilation stub and self-bridge reflection failed; enable BodyFluid.Stub.Cumpilation if cum collection is needed.");
        }
        catch (Exception ex)
        {
            Log.Warning($"[BodyFluid] Onahole Cumpilation self-bridge failed: {ex.Message}; enable BodyFluid.Stub.Cumpilation if cum collection is needed.");
        }
    }

    public static float TryDivertLeakedCum(Pawn pawn, float amountLeaked, SexFluidDef fluid, FluidGatheringDef gathering)
    {
        if (!ShouldSelfDivertLeakedCum || pawn == null || amountLeaked <= 0f || fluid?.filth == null) return amountLeaked;
        if (gathering == null || gathering.filthNecessaryForOneUnit <= 0 || gathering.fluidRequiredForOneUnit <= 0f) return amountLeaked;
        object bed = _getOnaholeBedDel(pawn);
        if (bed == null) return amountLeaked;
        float fluidPerFilth = gathering.fluidRequiredForOneUnit / gathering.filthNecessaryForOneUnit;
        return _bedTryStoreCumDel(bed, amountLeaked / fluidPerFilth, fluid.filth) * fluidPerFilth;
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
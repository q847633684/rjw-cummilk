using System;
using System.Collections;
using System.Reflection;
using Cumpilation.Cumflation;
using HarmonyLib;
using BodyFluid.Core;
using RimWorld;
using rjw;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Compat;

/// <summary>
/// RJW Genes（Vegapnk.rjw.genes）软桥：不引用 Rjw-Genes.dll / CumpilationPatcher.dll，不参与 Scribe。
/// 由 <see cref="BodyFluid.Core.PatchBootstrap"/> 显式调用；无独立 Harmony id / StaticConstructor。
/// </summary>
public static class RjwGenesCompat
{
    const string RjwGenesPackageId = "Vegapnk.rjw.genes";
    const string RjwGenesPackageIdLower = "vegapnk.rjw.genes";

    static bool _activeChecked;
    static bool _isActive;

    static bool _defsResolved;
    static GeneDef _noBreastsGene;
    static GeneDef _inflatableGene;
    static GeneDef _elasticityGene;
    static GeneDef _cumBreastsGene;
    static GeneDef _milkPenisGene;
    static GeneDef _generousDonorGene;
    static GeneDef _livingCumbucketGene;
    static GeneDef _electricSatisfactionGene;
    static GeneDef _unbreakableGene;
    static GeneDef _orgasmRushGene;
    static GeneDef _lifeForceGene;

    static bool _inflatableMethodResolved;
    static MethodInfo _addCounterHediffsMethod;

    public static bool IsActive
    {
        get
        {
            if (!_activeChecked)
            {
                _activeChecked = true;
                _isActive = ModsConfig.IsActive(RjwGenesPackageId) || ModsConfig.IsActive(RjwGenesPackageIdLower);
            }
            return _isActive;
        }
    }

    static void EnsureDefsResolved()
    {
        if (_defsResolved) return;
        _defsResolved = true;
        _noBreastsGene = DefDatabase<GeneDef>.GetNamedSilentFail("rjw_genes_no_breasts");
        _inflatableGene = DefDatabase<GeneDef>.GetNamedSilentFail("rjw_genes_inflatable");
        _elasticityGene = DefDatabase<GeneDef>.GetNamedSilentFail("rjw_genes_elasticity");
        _cumBreastsGene = DefDatabase<GeneDef>.GetNamedSilentFail("rjw_genes_fluid_cum_breasts");
        _milkPenisGene = DefDatabase<GeneDef>.GetNamedSilentFail("rjw_genes_fluid_milk_penis");
        _generousDonorGene = DefDatabase<GeneDef>.GetNamedSilentFail("rjw_genes_generous_donor");
        _livingCumbucketGene = DefDatabase<GeneDef>.GetNamedSilentFail("rjw_genes_living_cumbucket");
        _electricSatisfactionGene = DefDatabase<GeneDef>.GetNamedSilentFail("rjw_genes_electric_satisfaction");
        _unbreakableGene = DefDatabase<GeneDef>.GetNamedSilentFail("rjw_genes_unbreakable");
        _orgasmRushGene = DefDatabase<GeneDef>.GetNamedSilentFail("rjw_genes_orgasm_rush");
        _lifeForceGene = DefDatabase<GeneDef>.GetNamedSilentFail("rjw_genes_lifeforce");
    }

    public static bool HasGene(Pawn pawn, GeneDef gene)
        => IsActive && pawn?.genes != null && gene != null && pawn.genes.HasActiveGene(gene);

    public static bool HasCumBreasts(Pawn pawn)
    {
        EnsureDefsResolved();
        return HasGene(pawn, _cumBreastsGene);
    }

    public static bool HasMilkPenis(Pawn pawn)
    {
        EnsureDefsResolved();
        return HasGene(pawn, _milkPenisGene);
    }

    public static float HungerCostFactor(Pawn pawn)
    {
        EnsureDefsResolved();
        return HasGene(pawn, _generousDonorGene) ? 0.25f : 1f;
    }

    public static float InflationMoveFactor(Pawn pawn)
    {
        EnsureDefsResolved();
        return (HasGene(pawn, _elasticityGene) || HasGene(pawn, _inflatableGene)) ? 0.5f : 1f;
    }

    public static bool IsSemenProduct(Thing thing)
        => thing?.def?.defName == "Cumpilation_Cum" || thing?.def?.defName == "BodyFluid_FrozenSemenStraw";

    public static bool BlocksMilkPipe(Thing thing) => IsSemenProduct(thing);

    public static void NotifyLifeForceFromCumScaled(Pawn consumer, Thing cum, float fraction)
    {
        if (!IsActive || consumer?.genes == null || cum == null || !IsSemenProduct(cum)) return;
        if (fraction <= 0f) return;
        EnsureDefsResolved();
        if (!HasGene(consumer, _lifeForceGene)) return;
        try
        {
            Gene gene = consumer.genes.GetGene(_lifeForceGene);
            PropertyInfo resource = gene?.GetType().GetProperty("Resource");
            object need = resource?.GetValue(gene);
            PropertyInfo value = need?.GetType().GetProperty("Value");
            if (value == null) return;
            float cur = (float)value.GetValue(need);
            value.SetValue(need, Math.Min(1f, cur + fraction * Math.Max(1, cum.stackCount)));
        }
        catch (Exception ex)
        {
            Log.WarningOnce("[BodyFluid] RjwGenesCompat life force feed failed: " + ex.Message, 0x524A4703);
        }
    }

    public static void NotifyElectricSatisfaction(Pawn pawn)
    {
        if (!IsActive || pawn?.Map == null) return;
        EnsureDefsResolved();
        if (!HasGene(pawn, _electricSatisfactionGene)) return;
        CompPowerTrader power = pawn.CurrentBed()?.TryGetComp<CompPowerTrader>();
        if (power == null)
            power = pawn.Position.GetFirstThingWithComp<CompPowerTrader>(pawn.Map)?.TryGetComp<CompPowerTrader>();
        if (power?.PowerNet?.batteryComps == null) return;
        float remaining = 100f;
        for (int i = 0; i < power.PowerNet.batteryComps.Count && remaining > 0.01f; i++)
        {
            CompPowerBattery battery = power.PowerNet.batteryComps[i];
            if (battery == null) continue;
            float accept = battery.AmountCanAccept;
            if (accept <= 0.01f) continue;
            float add = Math.Min(remaining, accept);
            battery.AddEnergy(add);
            remaining -= add;
        }
    }

    public static bool UnbreakableKeepsLock(Pawn pawn)
    {
        EnsureDefsResolved();
        return HasGene(pawn, _unbreakableGene);
    }

    public static float OrgasmRushDrainFactor(Pawn pawn)
    {
        EnsureDefsResolved();
        return HasGene(pawn, _orgasmRushGene) ? 1.35f : 1f;
    }

    public static bool HasNoBreastsGene(Pawn pawn)
    {
        if (!IsActive || pawn?.genes == null) return false;
        EnsureDefsResolved();
        return _noBreastsGene != null && pawn.genes.HasActiveGene(_noBreastsGene);
    }

    public static void ApplyPatches(Harmony harmony)
    {
        if (harmony == null || !IsActive) return;
        try
        {
            Type jobGiverType = AccessTools.TypeByName("RJW_Genes.JobGiver_GetLifeForce");
            if (jobGiverType == null)
            {
                BodyFluidLog.DevMessage("[BodyFluid] RJW_Genes.JobGiver_GetLifeForce not found; skip GetStoredCum patch.");
                return;
            }
            MethodInfo getStoredCum = AccessTools.Method(jobGiverType, "GetStoredCum", new[] { typeof(Pawn) });
            if (getStoredCum == null)
            {
                Log.Warning("[BodyFluid] RJW_Genes.JobGiver_GetLifeForce.GetStoredCum(Pawn) missing.");
                return;
            }
            var postfix = new HarmonyMethod(typeof(RjwGenesCompat), nameof(GetStoredCum_Postfix))
            {
                priority = Priority.Last
            };
            harmony.Patch(getStoredCum, postfix: postfix);
            PatchRequired(harmony, "RJW_Genes.FluidUtility", "ChangeFluids", nameof(ChangeFluids_Prefix), prefix: true);
            PatchRequired(harmony, "CumpilationPatcher.Patch_ProcessingCumbucket", "PostFix", nameof(Cumbucket_Prefix), prefix: true);
            PatchRequired(harmony, "CumpilationPatcher.Patch_SexTicks_ChangePsyfocus", "DrinkCumflation", nameof(DrinkCumflation_Prefix), prefix: true);
            PatchRequired(harmony, "RJW_Genes.Gene_UdderBreasts", "AddUdders", nameof(AddUdders_Postfix), prefix: false);
            PatchRequired(harmony, "RJW_Genes.Gene_ChangeFluidAmount", "PostRemove", nameof(ChangeFluidAmount_PostRemove_Prefix), prefix: true);
            PatchOptional(harmony, "RJW_Genes.Patch_SatisfyPersonal_LifeForceGain", "TransferFertilin", nameof(TransferFertilin_Prefix), prefix: true);
            PatchOptional(harmony, "RJW_Genes.Patch_SatisfyPersonal_LifeForceGain", "Postfix", nameof(SatisfyPersonalLifeForceGain_Postfix_Prefix), prefix: true);
            BodyFluidLog.DevMessage("[BodyFluid] RJW Genes bridge active.");
        }
        catch (Exception ex)
        {
            Log.Warning($"[BodyFluid] RJW Genes bridge failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Priority.Last：在 CumpilationPatcher.Patch_JobGiver_GetLifeForce.PostFix 之后执行，
    /// 若选中的精液不符合本模产主/消费者规则（CanConsumeMilkProduct），改选最近的合法精液堆，避免 AI 反复接取消循环。
    /// </summary>
    public static void GetStoredCum_Postfix(Pawn pawn, ref Thing __result)
    {
        try
        {
            if (pawn == null || __result == null) return;
            if (pawn.CanConsumeMilkProduct(__result)) return;

            ThingDef cumDef = __result.def;
            if (cumDef == null)
            {
                __result = null;
                return;
            }

            Thing carried = pawn.carryTracker?.CarriedThing;
            if (carried != null && carried.def == cumDef && pawn.CanConsumeMilkProduct(carried))
            {
                __result = carried;
                return;
            }

            var inv = pawn.inventory?.innerContainer;
            if (inv != null)
            {
                for (int i = 0; i < inv.Count; i++)
                {
                    Thing item = inv[i];
                    if (item != null && item.def == cumDef && pawn.CanConsumeMilkProduct(item))
                    {
                        __result = item;
                        return;
                    }
                }
            }

            if (pawn.Map != null)
            {
                __result = GenClosest.ClosestThing_Global_Reachable(
                    pawn.Position,
                    pawn.Map,
                    pawn.Map.listerThings.ThingsOfDef(cumDef),
                    PathEndMode.OnCell,
                    TraverseParms.For(pawn, Danger.Deadly, TraverseMode.ByPawn, false, false, false),
                    9999f,
                    t => t != null && pawn.CanReserve(t, 1, -1, null, false) && !t.IsForbidden(pawn) && pawn.CanConsumeMilkProduct(t));
                return;
            }

            __result = null;
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[BodyFluid] RjwGenesCompat.GetStoredCum_Postfix failed: {ex.Message}", 0x524A4701);
        }
    }

    /// <summary>
    /// 外部灌注（如自动椅/假阳具工位）不经 SexUtility.TransferFluids，手动触发 RJW Genes 的膨胀抵消 Hediff 同步。
    /// 若未加载 CumpilationPatcher（如未启 BodyFluid.Stub.Cumpilation），则静默跳过。
    /// </summary>
    public static void NotifyExternalInflation(Pawn inflated)
    {
        if (!IsActive || inflated?.genes == null || inflated.health?.hediffSet == null) return;
        EnsureDefsResolved();
        bool hasGene = (_inflatableGene != null && inflated.genes.HasActiveGene(_inflatableGene))
            || (_elasticityGene != null && inflated.genes.HasActiveGene(_elasticityGene));
        if (!hasGene) return;

        if (!_inflatableMethodResolved)
        {
            _inflatableMethodResolved = true;
            Type patchType = AccessTools.TypeByName("CumpilationPatcher.Patch_Cumpilation_Inflatable");
            if (patchType != null)
                _addCounterHediffsMethod = AccessTools.Method(patchType, "AddOrIncreaseCumflationCounterHediffs", new[] { typeof(Pawn) });
        }

        if (_addCounterHediffsMethod == null) return;
        try
        {
            _addCounterHediffsMethod.Invoke(null, new object[] { inflated });
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[BodyFluid] RjwGenesCompat.NotifyExternalInflation failed: {ex.Message}", 0x524A4702);
        }
    }

    static void PatchRequired(Harmony harmony, string typeName, string methodName, string patchName, bool prefix)
    {
        Type type = AccessTools.TypeByName(typeName);
        MethodInfo method = type != null ? AccessTools.Method(type, methodName) : null;
        if (method == null)
        {
            Log.WarningOnce($"[BodyFluid] RJW Genes bridge missing {typeName}.{methodName}.", typeName.GetHashCode() ^ methodName.GetHashCode());
            return;
        }
        var hm = new HarmonyMethod(typeof(RjwGenesCompat), patchName);
        if (prefix) harmony.Patch(method, prefix: hm);
        else harmony.Patch(method, postfix: hm);
    }

    static void PatchOptional(Harmony harmony, string typeName, string methodName, string patchName, bool prefix)
    {
        Type type = AccessTools.TypeByName(typeName);
        MethodInfo method = type != null ? AccessTools.Method(type, methodName) : null;
        if (method == null) return;
        var hm = new HarmonyMethod(typeof(RjwGenesCompat), patchName);
        if (prefix) harmony.Patch(method, prefix: hm);
        else harmony.Patch(method, postfix: hm);
    }

    static bool LifeForceDrainAllowed(Pawn source, Pawn consumer)
    {
        if (source == null || consumer == null) return false;
        return BodyFluid.Lactation.AccessPolicy.CanUsePort(consumer, source, BodyFluid.Data.UnifiedBodyPort.Genitals, out _);
    }

    public static bool TransferFertilin_Prefix(SexProps props)
    {
        if (props?.pawn == null || props.partner == null) return true;
        if (!LifeForceDrainAllowed(props.partner, props.pawn) && !LifeForceDrainAllowed(props.pawn, props.partner))
            return false;
        return true;
    }

    public static bool SatisfyPersonalLifeForceGain_Postfix_Prefix(SexProps props)
    {
        if (props?.pawn == null || props.partner == null) return true;
        if (!LifeForceDrainAllowed(props.partner, props.pawn) && !LifeForceDrainAllowed(props.pawn, props.partner))
            return false;
        return true;
    }

    public static bool ChangeFluids_Prefix(Pawn pawn, object penisFluidDefs, object vaginaFluidDefs, object breastFluidDefs, object otherFluidDefs)
    {
        if (pawn == null) return false;
        try
        {
            SexFluidDef penisFluid = AsFluidDef(penisFluidDefs);
            SexFluidDef vaginaFluid = AsFluidDef(vaginaFluidDefs);
            SexFluidDef breastFluid = AsFluidDef(breastFluidDefs);
            SexFluidDef otherFluid = AsFluidDef(otherFluidDefs);
            var parts = Genital_Helper.get_AllPartsHediffList(pawn);
            if (parts == null) return false;
            for (int i = 0; i < parts.Count; i++)
            {
                Hediff part = parts[i];
                HediffComp_SexPart comp = part?.TryGetComp<HediffComp_SexPart>();
                if (comp == null) continue;
                if (penisFluid != null && Genital_Helper.is_penis(part))
                    comp.Fluid = penisFluid;
                else if (vaginaFluid != null && Genital_Helper.is_vagina(part))
                    comp.Fluid = vaginaFluid;
                else if (breastFluid != null && IsBreastPart(part))
                    comp.Fluid = breastFluid;
                else if (otherFluid != null)
                    comp.Fluid = otherFluid;
            }
            return false;
        }
        catch (Exception ex)
        {
            Log.WarningOnce("[BodyFluid] ChangeFluids prefix failed: " + ex.Message, 0x524A4704);
            return false;
        }
    }

    static SexFluidDef AsFluidDef(object value)
    {
        if (value == null) return null;
        if (value is SexFluidDef def) return def;
        if (value is IEnumerable list)
        {
            foreach (object item in list)
            {
                if (item is SexFluidDef nested) return nested;
            }
        }
        return null;
    }

    static bool IsBreastPart(Hediff part)
    {
        Type genUtil = AccessTools.TypeByName("RJW_Genes.GenitaliaUtility");
        MethodInfo isBreasts = genUtil != null ? AccessTools.Method(genUtil, "IsBreasts") : null;
        if (isBreasts == null || part == null) return false;
        return (bool)isBreasts.Invoke(null, new object[] { part });
    }

    public static bool Cumbucket_Prefix(Pawn pawn, IntVec3 cell, Map map)
    {
        if (pawn?.health?.hediffSet == null || map == null) return false;
        HediffDef filled = DefDatabase<HediffDef>.GetNamedSilentFail("rjw_genes_filled_living_cumbucket");
        Hediff hediff = filled != null ? pawn.health.hediffSet.GetFirstHediffOfDef(filled) : null;
        if (hediff == null) return false;
        HediffComp_SourceStorage storage = hediff.TryGetComp<HediffComp_SourceStorage>();
        FluidSource entry = PickCumbucketSource(storage);
        ThingDef spawnDef = entry?.fluid?.consumable
            ?? DefDatabase<ThingDef>.GetNamedSilentFail("Cumpilation_Cum");
        if (spawnDef == null) return false;
        Pawn stamp = entry?.pawn ?? pawn;
        bool partial = hediff.Severity <= 10f;
        int stacks = Math.Max(1, (int)(hediff.Severity * 1.5f));
        if (partial)
            stacks = Math.Min(stacks, 75);
        while (stacks > 0)
        {
            int cur = Math.Min(stacks, spawnDef.stackLimit > 0 ? spawnDef.stackLimit : 75);
            Thing cum = ThingMaker.MakeThing(spawnDef);
            cum.stackCount = cur;
            StampSemen(cum, stamp);
            GenPlace.TryPlaceThing(cum, cell, map, ThingPlaceMode.Near);
            hediff.Severity = Math.Max(0f, hediff.Severity - cur / 50f);
            stacks -= cur;
            if (partial) break;
        }
        return false;
    }

    static void StampSemen(Thing thing, Pawn producer)
    {
        if (thing == null) return;
        var show = thing.TryGetComp<BodyFluid.Gear.Comp_ShowProducer>();
        if (show != null)
        {
            show.producer = producer;
            show.producerKind = producer?.kindDef;
        }
        var donor = thing.TryGetComp<BodyFluid.Lactation.Comp_DonorSemen>();
        if (donor != null)
        {
            donor.donor = producer;
            donor.donorKind = producer?.kindDef;
        }
    }

    static FluidSource PickCumbucketSource(HediffComp_SourceStorage storage)
    {
        if (storage?.sources == null || storage.sources.Count == 0) return null;
        FluidSource best = null;
        float bestAmount = -1f;
        for (int i = 0; i < storage.sources.Count; i++)
        {
            FluidSource src = storage.sources[i];
            if (src == null || src.amount <= bestAmount) continue;
            best = src;
            bestAmount = src.amount;
        }
        return best;
    }

    public static bool DrinkCumflation_Prefix(Pawn source, Pawn consumer)
    {
        if (source == null || consumer == null) return false;
        HediffDef cumflationDef = DefDatabase<HediffDef>.GetNamedSilentFail("Cumpilation_Cumflation");
        Hediff cumflation = cumflationDef != null ? source.health?.hediffSet?.GetFirstHediffOfDef(cumflationDef) : null;
        if (cumflation == null) return false;
        FluidSource drinkEntry = PickCumbucketSource(cumflation.TryGetComp<HediffComp_SourceStorage>());
        ThingDef cumDef = drinkEntry?.fluid?.consumable
            ?? DefDatabase<ThingDef>.GetNamedSilentFail("Cumpilation_Cum");
        Thing sample = cumDef != null ? ThingMaker.MakeThing(cumDef) : null;
        try
        {
            if (sample != null)
            {
                StampSemen(sample, drinkEntry?.pawn ?? source);
                if (!consumer.CanConsumeMilkProduct(sample))
                    return false;
            }
            if (!LifeForceDrainAllowed(source, consumer))
                return false;
            const float drainTarget = 0.10f;
            float drained = CumflationUtility.DrainCumflation(source, cumflation, drainTarget);
            if (drained <= 0.0001f) return false;
            if (sample != null)
                NotifyLifeForceFromCumScaled(consumer, sample, 0.05f * (drained / drainTarget));
            return false;
        }
        finally
        {
            if (sample != null && !sample.Destroyed)
                sample.Destroy();
        }
    }

    public static void AddUdders_Postfix(object __instance)
    {
        try
        {
            FieldInfo added = AccessTools.Field(__instance.GetType(), "added_udders");
            FieldInfo pawnField = AccessTools.Field(__instance.GetType(), "pawn")
                ?? AccessTools.Field(__instance.GetType().BaseType, "pawn");
            Hediff hediff = added?.GetValue(__instance) as Hediff;
            Pawn pawn = pawnField?.GetValue(__instance) as Pawn;
            object comp = hediff?.TryGetComp<rjw.HediffComp_SexPart>();
            if (comp == null) return;
            AccessTools.Method(comp.GetType(), "Init")?.Invoke(comp, new object[] { pawn });
            AccessTools.Method(comp.GetType(), "UpdateSeverity")?.Invoke(comp, null);
        }
        catch (Exception ex)
        {
            Log.WarningOnce("[BodyFluid] AddUdders postfix failed: " + ex.Message, 0x524A4705);
        }
    }

    public static bool ChangeFluidAmount_PostRemove_Prefix(object __instance)
    {
        try
        {
            AccessTools.Method(__instance.GetType().BaseType, "PostRemove")?.Invoke(__instance, null);
            FieldInfo fired = AccessTools.Field(__instance.GetType(), "has_been_fired");
            FieldInfo pawnField = AccessTools.Field(__instance.GetType(), "pawn")
                ?? AccessTools.Field(__instance.GetType().BaseType, "pawn");
            if (fired == null || !(bool)fired.GetValue(__instance)) return false;
            Pawn pawn = pawnField?.GetValue(__instance) as Pawn;
            Type util = AccessTools.TypeByName("RJW_Genes.FluidUtility");
            MethodInfo lookup = util != null ? AccessTools.Method(util, "LookupFluidMultiplier") : null;
            MethodInfo multiply = util != null ? AccessTools.Method(util, "MultiplyFluidAmountBy") : null;
            if (lookup != null && multiply != null && pawn != null)
            {
                float mult = (float)lookup.Invoke(null, new[] { __instance });
                if (Math.Abs(mult) > 0.0001f)
                    multiply.Invoke(null, new object[] { pawn, 1f / mult });
            }
            fired.SetValue(__instance, false);
            return false;
        }
        catch (Exception ex)
        {
            Log.WarningOnce("[BodyFluid] Gene_ChangeFluidAmount.PostRemove prefix failed: " + ex.Message, 0x524A4706);
            return true;
        }
    }
}

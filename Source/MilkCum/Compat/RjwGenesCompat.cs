using System;
using System.Reflection;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Compat;

/// <summary>
/// RJW Genes（Vegapnk.rjw.genes）软桥：不引用 Rjw-Genes.dll / CumpilationPatcher.dll，不参与 Scribe。
/// 由 <see cref="MilkCum.Core.PatchBootstrap"/> 显式调用；无独立 Harmony id / StaticConstructor。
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
        => thing?.def?.defName == "Cumpilation_Cum" || thing?.def?.defName == "MilkCum_FrozenSemenStraw";

    public static bool BlocksMilkPipe(Thing thing) => IsSemenProduct(thing);

    public static void NotifyLifeForceFromCum(Pawn consumer, Thing cum)
    {
        if (!IsActive || consumer?.genes == null || cum == null || !IsSemenProduct(cum)) return;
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
            value.SetValue(need, Math.Min(1f, cur + 0.02f * Math.Max(1, cum.stackCount)));
        }
        catch (Exception ex)
        {
            Log.WarningOnce("[MilkCum] RjwGenesCompat life force feed failed: " + ex.Message, 0x524A4703);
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
        if (power?.PowerNet == null) return;
        power.PowerNet.CurrentStoredEnergy();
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
                MilkCumLog.DevMessage("[MilkCum] RJW_Genes.JobGiver_GetLifeForce not found; skip GetStoredCum patch.");
                return;
            }
            MethodInfo getStoredCum = AccessTools.Method(jobGiverType, "GetStoredCum", new[] { typeof(Pawn) });
            if (getStoredCum == null)
            {
                Log.Warning("[MilkCum] RJW_Genes.JobGiver_GetLifeForce.GetStoredCum(Pawn) missing.");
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
            MilkCumLog.DevMessage("[MilkCum] RJW Genes bridge active.");
        }
        catch (Exception ex)
        {
            Log.Warning($"[MilkCum] RJW Genes bridge failed: {ex.Message}");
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
            Log.WarningOnce($"[MilkCum] RjwGenesCompat.GetStoredCum_Postfix failed: {ex.Message}", 0x524A4701);
        }
    }

    /// <summary>
    /// 外部灌注（如自动椅/假阳具工位）不经 SexUtility.TransferFluids，手动触发 RJW Genes 的膨胀抵消 Hediff 同步。
    /// 若未加载 CumpilationPatcher（如未启 MilkCum.Stub.Cumpilation），则静默跳过。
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
            Log.WarningOnce($"[MilkCum] RjwGenesCompat.NotifyExternalInflation failed: {ex.Message}", 0x524A4702);
        }
    }

    static void PatchRequired(Harmony harmony, string typeName, string methodName, string patchName, bool prefix)
    {
        Type type = AccessTools.TypeByName(typeName);
        MethodInfo method = type != null ? AccessTools.Method(type, methodName) : null;
        if (method == null)
        {
            Log.WarningOnce($"[MilkCum] RJW Genes bridge missing {typeName}.{methodName}.", typeName.GetHashCode() ^ methodName.GetHashCode());
            return;
        }
        var hm = new HarmonyMethod(typeof(RjwGenesCompat), patchName);
        if (prefix) harmony.Patch(method, prefix: hm);
        else harmony.Patch(method, postfix: hm);
    }

    public static bool ChangeFluids_Prefix(Pawn pawn, object penisFluidDefs, object vaginaFluidDefs, object breastFluidDefs, object otherFluidDefs)
    {
        if (pawn == null) return false;
        try
        {
            Type helper = AccessTools.TypeByName("rjw.Genital_Helper");
            MethodInfo allParts = helper != null ? AccessTools.Method(helper, "get_AllPartsHediffList") : null;
            MethodInfo isPenis = helper != null ? AccessTools.Method(helper, "is_penis") : null;
            MethodInfo isVagina = helper != null ? AccessTools.Method(helper, "is_vagina") : null;
            Type genUtil = AccessTools.TypeByName("RJW_Genes.GenitaliaUtility");
            MethodInfo isBreasts = genUtil != null ? AccessTools.Method(genUtil, "IsBreasts") : null;
            if (allParts == null) return true;
            var parts = allParts.Invoke(null, new object[] { pawn }) as System.Collections.IEnumerable;
            if (parts == null) return true;
            foreach (object part in parts)
            {
                if (part is not Hediff hediff) continue;
                object sexPart = hediff;
                MethodInfo getComp = AccessTools.Method(part.GetType(), "GetPartComp");
                object comp = getComp?.Invoke(sexPart, null);
                if (comp == null) continue;
                PropertyInfo fluid = AccessTools.Property(comp.GetType(), "Fluid");
                if (fluid == null) continue;
                bool penis = isPenis != null && (bool)isPenis.Invoke(null, new object[] { hediff });
                bool vagina = isVagina != null && (bool)isVagina.Invoke(null, new object[] { hediff });
                bool breasts = isBreasts != null && (bool)isBreasts.Invoke(null, new object[] { hediff });
                if (penisFluidDefs != null && penis) fluid.SetValue(comp, penisFluidDefs);
                else if (vaginaFluidDefs != null && vagina) fluid.SetValue(comp, vaginaFluidDefs);
                else if (breastFluidDefs != null && breasts) fluid.SetValue(comp, breastFluidDefs);
                else if (otherFluidDefs != null) fluid.SetValue(comp, otherFluidDefs);
            }
            return false;
        }
        catch (Exception ex)
        {
            Log.WarningOnce("[MilkCum] ChangeFluids prefix failed: " + ex.Message, 0x524A4704);
            return true;
        }
    }

    public static bool Cumbucket_Prefix(Pawn pawn, IntVec3 cell, Map map)
    {
        if (pawn?.health?.hediffSet == null || map == null) return false;
        HediffDef filled = DefDatabase<HediffDef>.GetNamedSilentFail("rjw_genes_filled_living_cumbucket");
        Hediff hediff = filled != null ? pawn.health.hediffSet.GetFirstHediffOfDef(filled) : null;
        if (hediff == null) return false;
        ThingDef cumDef = DefDatabase<ThingDef>.GetNamedSilentFail("Cumpilation_Cum");
        if (cumDef == null) return false;
        int stacks = Math.Max(1, (int)(hediff.Severity * 1.5f));
        while (stacks > 0)
        {
            int cur = Math.Min(stacks, cumDef.stackLimit > 0 ? cumDef.stackLimit : 75);
            Thing cum = ThingMaker.MakeThing(cumDef);
            cum.stackCount = cur;
            GenPlace.TryPlaceThing(cum, cell, map, ThingPlaceMode.Near);
            var show = cum.TryGetComp<MilkCum.Milk.Comps.CompShowProducer>();
            if (show != null) show.producer = pawn;
            hediff.Severity = Math.Max(0f, hediff.Severity - cur / 50f);
            stacks -= cur;
        }
        return false;
    }

    public static bool DrinkCumflation_Prefix(Pawn source, Pawn consumer)
    {
        if (source == null || consumer == null) return false;
        HediffDef cumflationDef = DefDatabase<HediffDef>.GetNamedSilentFail("Cumpilation_Cumflation");
        Hediff cumflation = cumflationDef != null ? source.health?.hediffSet?.GetFirstHediffOfDef(cumflationDef) : null;
        if (cumflation == null) return false;
        ThingDef cumDef = DefDatabase<ThingDef>.GetNamedSilentFail("Cumpilation_Cum");
        Thing sample = cumDef != null ? ThingMaker.MakeThing(cumDef) : null;
        if (sample != null)
        {
            var show = sample.TryGetComp<MilkCum.Milk.Comps.CompShowProducer>();
            if (show != null) show.producer = source;
            if (!consumer.CanConsumeMilkProduct(sample))
            {
                sample.Destroy();
                return false;
            }
        }
        Cumpilation.Cumflation.CumflationUtility.DrainCumflation(source, cumflation, 0.02f);
        if (sample != null)
        {
            NotifyLifeForceFromCum(consumer, sample);
            sample.Destroy();
        }
        return false;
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
            Log.WarningOnce("[MilkCum] AddUdders postfix failed: " + ex.Message, 0x524A4705);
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
            Log.WarningOnce("[MilkCum] Gene_ChangeFluidAmount.PostRemove prefix failed: " + ex.Message, 0x524A4706);
            return true;
        }
    }
}

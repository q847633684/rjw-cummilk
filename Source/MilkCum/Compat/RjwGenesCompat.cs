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
}

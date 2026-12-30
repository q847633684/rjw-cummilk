using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Fluids;

/// <summary>供体精液/冻精管/注射器配方共享规则：单产主分组 + 活力加权传递。</summary>
internal static class DonorSemenRecipeRule
{
    static ThingDef cumpilationCum;

    static ThingDef CumpilationCum =>
        cumpilationCum ??= DefDatabase<ThingDef>.GetNamedSilentFail("Cumpilation_Cum");

    public static bool IsSingleDonorRecipe(RecipeDef recipeDef)
    {
        if (recipeDef == null) return false;
        return recipeDef == BodyFluidDefOf.BodyFluid_MakeFrozenSemenStraw
            || recipeDef == BodyFluidDefOf.BodyFluid_MakeSemenInjectionSyringe_Fresh
            || recipeDef == BodyFluidDefOf.BodyFluid_MakeSemenInjectionSyringe_Frozen;
    }

    public static bool IsCopyDonorRecipe(RecipeDef recipeDef)
    {
        if (recipeDef == null) return false;
        return recipeDef == BodyFluidDefOf.BodyFluid_MakeDonorSyringe
            || recipeDef == BodyFluidDefOf.BodyFluid_MakeDonorSyringeFromStraw
            || IsSingleDonorRecipe(recipeDef);
    }

    public static bool IsTrackedSemenDef(ThingDef def)
    {
        if (def == null) return false;
        return def == CumpilationCum || def == BodyFluidDefOf.BodyFluid_FrozenSemenStraw;
    }

    public static bool IsDonorProductDef(ThingDef def)
    {
        if (def == null) return false;
        return def == BodyFluidDefOf.BodyFluid_DonorInseminationSyringe
            || def == BodyFluidDefOf.BodyFluid_FrozenSemenStraw
            || def == BodyFluidDefOf.BodyFluid_SemenInjectionSyringe;
    }

    public static Pawn GetDonorPawn(Thing thing)
    {
        if (thing == null) return null;
        return thing.TryGetComp<Comp_DonorSemen>()?.donor ?? thing.TryGetComp<Comp_ShowProducer>()?.producer;
    }

    public static bool HasMixedDonors(List<Thing> ingredients)
    {
        if (ingredients == null) return false;
        Pawn first = null;
        bool seen = false;
        for (int i = 0; i < ingredients.Count; i++)
        {
            Thing ing = ingredients[i];
            if (ing == null || !IsTrackedSemenDef(ing.def)) continue;
            Pawn donor = GetDonorPawn(ing);
            if (!seen)
            {
                first = donor;
                seen = true;
            }
            else if (donor != first)
            {
                return true;
            }
        }
        return false;
    }
}

/// <summary>单供体精液/冻精配方在 WorkGiver 找料阶段按 donor 分组，禁止跨供体混料。</summary>
[HarmonyPatch(typeof(WorkGiver_DoBill), "TryFindBestBillIngredientsInSet")]
public static class Patch_WorkGiver_DoBill_SingleDonorSemen
{
    [ThreadStatic]
    static bool _inSingleDonorSelection;

    delegate bool TryFindDelegate(
        List<Thing> availableThings,
        Bill bill,
        List<ThingCount> chosen,
        IntVec3 rootCell,
        bool alreadySorted,
        List<IngredientCount> missingIngredients);

    static readonly MethodInfo VanillaMethod = AccessTools.Method(
        typeof(WorkGiver_DoBill),
        "TryFindBestBillIngredientsInSet",
        new[]
        {
            typeof(List<Thing>),
            typeof(Bill),
            typeof(List<ThingCount>),
            typeof(IntVec3),
            typeof(bool),
            typeof(List<IngredientCount>)
        });

    static readonly TryFindDelegate VanillaInvoker = VanillaMethod != null
        ? (TryFindDelegate)Delegate.CreateDelegate(typeof(TryFindDelegate), VanillaMethod)
        : null;

    public static bool Prefix(
        List<Thing> availableThings,
        Bill bill,
        List<ThingCount> chosen,
        IntVec3 rootCell,
        bool alreadySorted,
        List<IngredientCount> missingIngredients,
        ref bool __result)
    {
        if (_inSingleDonorSelection || VanillaInvoker == null) return true;
        if (bill?.recipe == null || !DonorSemenRecipeRule.IsSingleDonorRecipe(bill.recipe)) return true;
        if (availableThings == null || availableThings.Count == 0) return true;

        var byDonor = new Dictionary<int, List<Thing>>();
        var otherItems = new List<Thing>();
        var donorOrder = new List<int>();
        for (int i = 0; i < availableThings.Count; i++)
        {
            Thing t = availableThings[i];
            if (t == null) continue;
            if (DonorSemenRecipeRule.IsTrackedSemenDef(t.def))
            {
                Pawn donor = DonorSemenRecipeRule.GetDonorPawn(t);
                int key = donor?.thingIDNumber ?? -1;
                if (!byDonor.TryGetValue(key, out List<Thing> group))
                {
                    group = new List<Thing>();
                    byDonor[key] = group;
                    donorOrder.Add(key);
                }
                group.Add(t);
            }
            else
            {
                otherItems.Add(t);
            }
        }

        if (donorOrder.Count <= 1) return true;

        donorOrder.Sort((a, b) =>
        {
            int da = MinDistSq(byDonor[a], rootCell);
            int db = MinDistSq(byDonor[b], rootCell);
            return da.CompareTo(db);
        });

        _inSingleDonorSelection = true;
        try
        {
            for (int i = 0; i < donorOrder.Count; i++)
            {
                var candidateSet = new List<Thing>(otherItems.Count + byDonor[donorOrder[i]].Count);
                candidateSet.AddRange(byDonor[donorOrder[i]]);
                candidateSet.AddRange(otherItems);
                chosen.Clear();
                if (VanillaInvoker(candidateSet, bill, chosen, rootCell, false, missingIngredients))
                {
                    __result = true;
                    return false;
                }
            }
        }
        finally
        {
            _inSingleDonorSelection = false;
        }

        chosen.Clear();
        __result = false;
        return false;
    }

    static int MinDistSq(List<Thing> list, IntVec3 root)
    {
        int best = int.MaxValue;
        for (int i = 0; i < list.Count; i++)
        {
            int d = (list[i].Position - root).LengthHorizontalSquared;
            if (d < best) best = d;
        }
        return best;
    }
}

/// <summary>灌装冻精管 / 授精管 / 精液灌注注射器时传递供体与加权活力快照。</summary>
public static class Patch_Recipe_DonorSyringe_CopyDonor
{
    public static bool Prefix(RecipeDef recipeDef, Pawn worker, List<Thing> ingredients, ref IEnumerable<Thing> __result)
    {
        if (!DonorSemenRecipeRule.IsSingleDonorRecipe(recipeDef)) return true;
        if (!DonorSemenRecipeRule.HasMixedDonors(ingredients)) return true;

        if (ingredients != null && worker?.Map != null)
        {
            for (int i = 0; i < ingredients.Count; i++)
            {
                Thing ing = ingredients[i];
                if (ing != null && !ing.Spawned)
                    GenPlace.TryPlaceThing(ing, worker.Position, worker.Map, ThingPlaceMode.Near);
            }
        }
        Messages.Message("BodyFluid.DonorSemenMixedBlocked".Translate(), worker, MessageTypeDefOf.RejectInput, false);
        __result = Enumerable.Empty<Thing>();
        return false;
    }

    public static void Postfix(RecipeDef recipeDef, List<Thing> ingredients, Pawn worker, Thing dominantIngredient, ref IEnumerable<Thing> __result)
    {
        if (!DonorSemenRecipeRule.IsCopyDonorRecipe(recipeDef) || __result == null || ingredients == null) return;
        var products = __result as List<Thing> ?? __result.ToList();

        Pawn donor = null;
        PawnKindDef donorKind = null;
        float weightedVitality = 0f;
        int totalCount = 0;
        bool anyZero = false;

        for (int i = 0; i < ingredients.Count; i++)
        {
            Thing semen = ingredients[i];
            if (semen == null || !DonorSemenRecipeRule.IsTrackedSemenDef(semen.def)) continue;
            int cnt = Mathf.Max(1, semen.stackCount);
            var from = semen.TryGetComp<Comp_DonorSemen>();
            var show = semen.TryGetComp<Comp_ShowProducer>();
            if (donor == null)
            {
                donor = from?.donor ?? show?.producer;
                donorKind = from?.donorKind ?? show?.producerKind ?? donor?.kindDef;
            }

            float v;
            if (from != null)
                v = from.EffectiveVitality();
            else if (show?.producer != null)
                v = BodyFluid.Lactation.GenitalStateSync.ComputeSpermVitality(show.producer);
            else
                v = 0.85f;

            HediffDef prepDef = DefDatabase<HediffDef>.GetNamedSilentFail(Recipe_HighVitalitySemenPrep.HediffDefName);
            if (v > 0.001f && donor != null && prepDef != null && donor.health?.hediffSet?.HasHediff(prepDef) == true)
                v = Mathf.Clamp01(Mathf.Max(v + 0.15f, 0.95f));

            if (v <= 0.001f) anyZero = true;
            weightedVitality += v * cnt;
            totalCount += cnt;
        }

        if (totalCount <= 0)
        {
            __result = products;
            return;
        }
        float finalVitality = anyZero && weightedVitality <= 0.001f ? 0f : weightedVitality / totalCount;
        int now = Find.TickManager?.TicksGame ?? -1;

        for (int i = 0; i < products.Count; i++)
        {
            Thing prod = products[i];
            if (prod == null || !DonorSemenRecipeRule.IsDonorProductDef(prod.def)) continue;
            var to = prod.TryGetComp<Comp_DonorSemen>();
            if (to != null)
            {
                to.donor = donor;
                to.donorKind = donorKind;
                to.vitality = finalVitality;
                to.filledAtTick = now;
            }
            var showOut = prod.TryGetComp<Comp_ShowProducer>();
            if (showOut != null && donor != null)
            {
                showOut.producer = donor;
                showOut.producerKind = donorKind;
            }
        }
        __result = products;
    }
}
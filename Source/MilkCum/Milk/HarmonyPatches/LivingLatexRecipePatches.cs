using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>
/// Shared tracking helpers for living latex synthesis and suit crafting recipes.
/// Strictly enforces single non-null producer selection (and allows mixing
/// different fluid lineages from that same producer for suit crafting).
/// </summary>
internal static class LivingLatexRecipeRule
{
    public readonly struct StampKey
    {
        public readonly Pawn Producer;
        public readonly PawnKindDef ProducerKind;
        public readonly LivingLatexLineage Lineage;

        public StampKey(Pawn producer, PawnKindDef producerKind, LivingLatexLineage lineage)
        {
            Producer = producer;
            ProducerKind = producerKind;
            Lineage = lineage;
        }
    }

    public static bool TryGetRule(RecipeDef recipeDef, out string trackedDefName, out LivingLatexLineage fixedLineage, out bool isSuitCrafting)
    {
        trackedDefName = null;
        fixedLineage = LivingLatexLineage.None;
        isSuitCrafting = false;
        if (recipeDef == null) return false;

        if (recipeDef == MilkCumDefOf.MilkCum_SynthesizeLivingLatex_HumanMilk)
        {
            trackedDefName = "MilkCum_HumanMilk";
            fixedLineage = LivingLatexLineage.HumanMilk;
            return true;
        }
        if (recipeDef == MilkCumDefOf.MilkCum_SynthesizeLivingLatex_Cum)
        {
            trackedDefName = "Cumpilation_Cum";
            fixedLineage = LivingLatexLineage.Cum;
            return true;
        }
        if (MilkCumDefOf.MilkCum_SynthesizeLivingLatex_GirlCum != null
            && recipeDef == MilkCumDefOf.MilkCum_SynthesizeLivingLatex_GirlCum)
        {
            trackedDefName = "MilkCum_GirlCum";
            fixedLineage = LivingLatexLineage.GirlCum;
            return true;
        }

        if (RecipeProducesLivingLatexSuit(recipeDef))
        {
            isSuitCrafting = true;
            return true;
        }

        if (recipeDef.workerClass == typeof(MilkCum.Milk.Jobs.Recipe_UpgradeWornLockedLatex))
        {
            isSuitCrafting = true;
            return true;
        }

        return false;
    }

    public static Comp_LockableApparel FindFirstLockedIngredient(List<Thing> ingredients)
    {
        if (ingredients == null) return null;
        for (int i = 0; i < ingredients.Count; i++)
        {
            Comp_LockableApparel lockComp = ingredients[i]?.TryGetComp<Comp_LockableApparel>();
            if (lockComp != null && lockComp.IsLocked)
                return lockComp;
        }
        return null;
    }

    public static bool IsTrackedIngredient(Thing ing, string trackedDefName, bool isSuitCrafting)
    {
        if (ing?.def == null) return false;
        return isSuitCrafting
            ? ing.TryGetComp<Comp_LivingLatexSuit>() != null || ing.TryGetComp<Comp_LivingLatexFluid>() != null
            : string.Equals(ing.def.defName, trackedDefName, StringComparison.Ordinal);
    }

    public static void ExtractBaseApparelMetadata(
        List<Thing> ingredients,
        out QualityCategory? bestQuality,
        out Color? dyeColor,
        out bool hadApparelIngredient)
    {
        bestQuality = null;
        dyeColor = null;
        hadApparelIngredient = false;
        Color? fallbackColor = null;
        if (ingredients == null) return;
        for (int i = 0; i < ingredients.Count; i++)
        {
            if (ingredients[i] is not Apparel ap) continue;
            hadApparelIngredient = true;

            CompQuality q = ap.TryGetComp<CompQuality>();
            if (q != null && (!bestQuality.HasValue || q.Quality > bestQuality.Value))
                bestQuality = q.Quality;

            CompColorable c = ap.TryGetComp<CompColorable>();
            if (c != null && c.Active)
            {
                if (ap.TryGetComp<Comp_LivingLatexSuit>() != null)
                {
                    if (!dyeColor.HasValue)
                        dyeColor = c.Color;
                }
                else if (!fallbackColor.HasValue)
                {
                    fallbackColor = c.Color;
                }
            }
        }
        if (!dyeColor.HasValue)
            dyeColor = fallbackColor;
    }

    static bool RecipeProducesLivingLatexSuit(RecipeDef recipeDef)
    {
        if (recipeDef?.products == null) return false;
        for (int i = 0; i < recipeDef.products.Count; i++)
        {
            ThingDef td = recipeDef.products[i]?.thingDef;
            if (td?.GetCompProperties<CompProperties_LivingLatexSuit>() != null)
                return true;
        }
        return false;
    }

    /// <summary>
    /// Validates that all tracked ingredients share a single non-null producer.
    /// For suit crafting, allows mixing different fluid lineages from the same producer
    /// and selects the dominant lineage by total stack count.
    /// </summary>
    public static bool TryResolveSingleStamp(
        List<Thing> ingredients,
        string trackedDefName,
        LivingLatexLineage fixedLineage,
        bool isSuitCrafting,
        out StampKey stamp)
    {
        stamp = default;
        if (ingredients == null || (!isSuitCrafting && trackedDefName == null)) return false;

        bool foundAny = false;
        Pawn producer = null;
        PawnKindDef kind = null;
        LivingLatexLineage lineage = fixedLineage;
        Dictionary<LivingLatexLineage, int> lineageCounts = null;
        List<LivingLatexLineage> lineageOrder = null;

        for (int i = 0; i < ingredients.Count; i++)
        {
            Thing ing = ingredients[i];
            if (!IsTrackedIngredient(ing, trackedDefName, isSuitCrafting)) continue;

            CompShowProducer show = ing.TryGetComp<CompShowProducer>();
            Pawn ingProducer = show?.producer;
            if (ingProducer == null)
                return false;

            LivingLatexLineage ingLineage = fixedLineage;
            int weight = ing.stackCount > 0 ? ing.stackCount : 1;
            if (isSuitCrafting)
            {
                Comp_LivingLatexSuit baseSuit = ing.TryGetComp<Comp_LivingLatexSuit>();
                if (baseSuit != null)
                {
                    ingLineage = baseSuit.lineage;
                    weight = 10;
                }
                else
                {
                    Comp_LivingLatexFluid fluid = ing.TryGetComp<Comp_LivingLatexFluid>();
                    if (fluid == null)
                        return false;
                    ingLineage = fluid.lineage;
                }
            }

            if (!foundAny)
            {
                foundAny = true;
                producer = ingProducer;
                kind = show.producerKind ?? ingProducer.kindDef;
                lineage = ingLineage;
            }
            else if (ingProducer != producer)
            {
                return false;
            }

            if (isSuitCrafting)
            {
                lineageCounts ??= new Dictionary<LivingLatexLineage, int>();
                lineageOrder ??= new List<LivingLatexLineage>();
                if (!lineageCounts.TryGetValue(ingLineage, out int existing))
                {
                    lineageOrder.Add(ingLineage);
                    lineageCounts[ingLineage] = weight;
                }
                else
                {
                    lineageCounts[ingLineage] = existing + weight;
                }
            }
        }

        if (!foundAny)
            return false;

        if (isSuitCrafting && lineageCounts != null && lineageOrder != null)
        {
            int bestCount = -1;
            for (int i = 0; i < lineageOrder.Count; i++)
            {
                LivingLatexLineage cand = lineageOrder[i];
                int count = lineageCounts[cand];
                if (count > bestCount)
                {
                    bestCount = count;
                    lineage = cand;
                }
            }
        }

        stamp = new StampKey(producer, kind, lineage);
        return true;
    }
}

/// <summary>
/// Strict single-producer workbench ingredient selection for living latex synthesis and suit crafting.
/// Partitions tracked stacks strictly by producer (allowing mixed lineages from the same producer
/// for suits), rejects unstamped stacks, and invokes vanilla selection once per isolated group
/// until one satisfies the entire bill.
/// </summary>
[HarmonyPatch(typeof(WorkGiver_DoBill), "TryFindBestBillIngredientsInSet")]
public static class LivingLatexIngredientGroupPatch
{
    [ThreadStatic]
    static bool _inLivingLatexGroupSelection;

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

    readonly struct GroupKey : IEquatable<GroupKey>
    {
        public readonly Pawn Producer;
        public readonly LivingLatexLineage Lineage;

        public GroupKey(Pawn producer, LivingLatexLineage lineage)
        {
            Producer = producer;
            Lineage = lineage;
        }

        public bool Equals(GroupKey other) => Producer == other.Producer && Lineage == other.Lineage;

        public override bool Equals(object obj) => obj is GroupKey other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                return ((Producer?.thingIDNumber ?? 0) * 397) ^ (int)Lineage;
            }
        }
    }

    sealed class CandidateGroup
    {
        public readonly GroupKey Key;
        public readonly List<Thing> Stacks = new();
        public int MinDistSq = int.MaxValue;
        public int TotalCount;

        public CandidateGroup(GroupKey key)
        {
            Key = key;
        }
    }

    public static bool Prefix(
        List<Thing> availableThings,
        Bill bill,
        List<ThingCount> chosen,
        IntVec3 rootCell,
        bool alreadySorted,
        List<IngredientCount> missingIngredients,
        ref bool __result)
    {
        if (_inLivingLatexGroupSelection) return true;
        if (bill?.recipe == null || VanillaInvoker == null) return true;
        if (!LivingLatexRecipeRule.TryGetRule(bill.recipe, out string trackedDefName, out LivingLatexLineage fixedLineage, out bool isSuitCrafting))
            return true;

        Pawn pinnedProducer = null;
        if (bill is Bill_Medical medBill && medBill.recipe?.workerClass == typeof(MilkCum.Milk.Jobs.Recipe_UpgradeWornLockedLatex))
        {
            if (MilkCum.Milk.Jobs.Recipe_UpgradeWornLockedLatex.TryFindTargetApparelAndHolder(
                    medBill.GiverPawn, medBill.recipe, out Apparel wornSource, out _, out _))
            {
                pinnedProducer = wornSource?.TryGetComp<CompShowProducer>()?.producer;
            }
        }

        var nonTracked = new List<Thing>();
        var groupMap = new Dictionary<GroupKey, CandidateGroup>();

        if (availableThings != null)
        {
            for (int i = 0; i < availableThings.Count; i++)
            {
                Thing t = availableThings[i];
                if (t?.def == null) continue;

                if (!LivingLatexRecipeRule.IsTrackedIngredient(t, trackedDefName, isSuitCrafting))
                {
                    nonTracked.Add(t);
                    continue;
                }

                Pawn producer = t.TryGetComp<CompShowProducer>()?.producer;
                if (producer == null)
                    continue;
                if (pinnedProducer != null && producer != pinnedProducer)
                    continue;

                var key = new GroupKey(producer, isSuitCrafting ? LivingLatexLineage.None : fixedLineage);
                if (!groupMap.TryGetValue(key, out CandidateGroup group))
                {
                    group = new CandidateGroup(key);
                    groupMap[key] = group;
                }

                group.Stacks.Add(t);
                group.TotalCount += t.stackCount > 0 ? t.stackCount : 1;
                int distSq = (t.PositionHeld - rootCell).LengthHorizontalSquared;
                if (distSq < group.MinDistSq)
                    group.MinDistSq = distSq;
            }
        }

        if (groupMap.Count == 0)
        {
            chosen?.Clear();
            __result = false;
            return false;
        }

        var ordered = groupMap.Values.ToList();
        ordered.Sort((a, b) =>
        {
            int cmp = a.MinDistSq.CompareTo(b.MinDistSq);
            if (cmp != 0) return cmp;
            cmp = b.TotalCount.CompareTo(a.TotalCount);
            if (cmp != 0) return cmp;
            cmp = a.Key.Producer.thingIDNumber.CompareTo(b.Key.Producer.thingIDNumber);
            if (cmp != 0) return cmp;
            return ((int)a.Key.Lineage).CompareTo((int)b.Key.Lineage);
        });

        var filtered = new List<Thing>(nonTracked.Count + 8);
        for (int i = 0; i < ordered.Count; i++)
        {
            filtered.Clear();
            filtered.AddRange(nonTracked);
            filtered.AddRange(ordered[i].Stacks);

            bool ok;
            _inLivingLatexGroupSelection = true;
            try
            {
                ok = VanillaInvoker(filtered, bill, chosen, rootCell, false, missingIngredients);
            }
            finally
            {
                _inLivingLatexGroupSelection = false;
            }

            if (ok)
            {
                __result = true;
                return false;
            }
        }

        chosen?.Clear();
        __result = false;
        return false;
    }
}

/// <summary>
/// Living latex synthesis &amp; crafting safety-net guard, single-producer/lineage stamping,
/// worn suit Hediff sync, and worn 1 HP floor guard.
/// </summary>
[HarmonyPatch(typeof(GenRecipe), nameof(GenRecipe.MakeRecipeProducts))]
public static class LivingLatexRecipePatches
{
    [HarmonyPrefix]
    public static bool Prefix(RecipeDef recipeDef, Pawn worker, List<Thing> ingredients, ref IEnumerable<Thing> __result)
    {
        if (!LivingLatexRecipeRule.TryGetRule(recipeDef, out string trackedDefName, out LivingLatexLineage fixedLineage, out bool isSuitCrafting))
            return true;

        if (LivingLatexRecipeRule.TryResolveSingleStamp(ingredients, trackedDefName, fixedLineage, isSuitCrafting, out _))
            return true;

        RefundIngredients(worker, ingredients);
        Messages.Message("MilkCum.LivingLatex.MixedProducerBlocked".Translate(), worker, MessageTypeDefOf.RejectInput, false);
        __result = Enumerable.Empty<Thing>();
        return false;
    }

    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    public static void Postfix(RecipeDef recipeDef, List<Thing> ingredients, ref IEnumerable<Thing> __result)
    {
        if (recipeDef?.products == null || ingredients == null || __result == null) return;

        var products = __result as List<Thing> ?? __result.ToList();
        if (products.Count == 0)
        {
            __result = products;
            return;
        }

        if (!LivingLatexRecipeRule.TryGetRule(recipeDef, out string trackedDefName, out LivingLatexLineage fixedLineage, out bool isSuitCrafting))
        {
            // Universal quality/color/lock inheritance for non-active apparel upgrades (e.g. Vacuum -> Armored Vacuum).
            LivingLatexRecipeRule.ExtractBaseApparelMetadata(ingredients, out QualityCategory? upgQuality, out Color? upgColor, out bool upgHadApparel);
            if (upgHadApparel)
                ApplyApparelUpgradeMetadata(products, upgQuality, upgColor, resetFullHitPoints: true, LivingLatexRecipeRule.FindFirstLockedIngredient(ingredients));
            __result = products;
            return;
        }

        if (!LivingLatexRecipeRule.TryResolveSingleStamp(ingredients, trackedDefName, fixedLineage, isSuitCrafting, out LivingLatexRecipeRule.StampKey stamp))
        {
            __result = products;
            return;
        }

        if (!isSuitCrafting)
        {
            StampSynthesizedFluid(products, stamp);
        }
        else
        {
            LivingLatexRecipeRule.ExtractBaseApparelMetadata(ingredients, out QualityCategory? baseQuality, out Color? baseColor, out bool hadApparel);
            StampCraftedSuits(products, stamp, baseQuality, baseColor, resetFullHitPoints: hadApparel, LivingLatexRecipeRule.FindFirstLockedIngredient(ingredients));
        }

        __result = products;
    }

    static void ApplyApparelUpgradeMetadata(
        List<Thing> products,
        QualityCategory? minQuality,
        Color? preserveColor,
        bool resetFullHitPoints,
        Comp_LockableApparel inheritedLock = null)
    {
        for (int i = 0; i < products.Count; i++)
        {
            if (products[i] is not Apparel product) continue;
            if (minQuality.HasValue)
            {
                CompQuality prodQual = product.TryGetComp<CompQuality>();
                if (prodQual != null && minQuality.Value > prodQual.Quality)
                    prodQual.SetQuality(minQuality.Value, ArtGenerationContext.Colony);
            }
            if (preserveColor.HasValue && product.TryGetComp<CompColorable>() != null)
                product.SetColor(preserveColor.Value, false);
            if (resetFullHitPoints && product.def?.useHitPoints == true)
                product.HitPoints = product.MaxHitPoints;
            if (inheritedLock != null)
            {
                Comp_LockableApparel prodLock = product.TryGetComp<Comp_LockableApparel>();
                if (prodLock != null && !prodLock.IsLocked)
                    prodLock.CopyLockFrom(inheritedLock);
            }
        }
    }

    static void StampSynthesizedFluid(List<Thing> products, LivingLatexRecipeRule.StampKey stamp)
    {
        for (int i = 0; i < products.Count; i++)
        {
            Thing product = products[i];
            Comp_LivingLatexFluid fluidComp = product?.TryGetComp<Comp_LivingLatexFluid>();
            if (fluidComp == null) continue;

            fluidComp.lineage = stamp.Lineage;
            CompShowProducer show = product.TryGetComp<CompShowProducer>();
            if (show != null)
            {
                show.producer = stamp.Producer;
                show.producerKind = stamp.ProducerKind;
                show.milkQuality = -1f;
                show.isColostrum = false;
                show.flavorOrigin = MilkFlavorOrigin.None;
                show.mixedProducer = false;
            }
        }
    }

    static void StampCraftedSuits(
        List<Thing> products,
        LivingLatexRecipeRule.StampKey stamp,
        QualityCategory? minQuality,
        Color? preserveColor,
        bool resetFullHitPoints,
        Comp_LockableApparel inheritedLock = null)
    {
        for (int i = 0; i < products.Count; i++)
        {
            Thing product = products[i];
            Comp_LivingLatexSuit suit = product?.TryGetComp<Comp_LivingLatexSuit>();
            if (suit == null) continue;

            suit.lineage = stamp.Lineage;
            CompShowProducer show = product.TryGetComp<CompShowProducer>();
            if (show != null)
            {
                show.producer = stamp.Producer;
                show.producerKind = stamp.ProducerKind;
                show.milkQuality = -1f;
                show.isColostrum = false;
                show.flavorOrigin = MilkFlavorOrigin.None;
                show.mixedProducer = false;
            }

            if (minQuality.HasValue)
            {
                CompQuality prodQual = product.TryGetComp<CompQuality>();
                if (prodQual != null && minQuality.Value > prodQual.Quality)
                    prodQual.SetQuality(minQuality.Value, ArtGenerationContext.Colony);
            }

            if (preserveColor.HasValue && product.TryGetComp<CompColorable>() != null)
                product.SetColor(preserveColor.Value, false);

            if (resetFullHitPoints && product.def?.useHitPoints == true)
                product.HitPoints = product.MaxHitPoints;

            if (inheritedLock != null)
            {
                Comp_LockableApparel prodLock = product.TryGetComp<Comp_LockableApparel>();
                if (prodLock != null && !prodLock.IsLocked)
                    prodLock.CopyLockFrom(inheritedLock);
            }
        }
    }

    static void RefundIngredients(Pawn worker, List<Thing> ingredients)
    {
        if (worker?.Map == null || ingredients == null) return;
        IntVec3 cell = worker.Position;
        for (int i = 0; i < ingredients.Count; i++)
        {
            Thing src = ingredients[i];
            if (src?.def == null) continue;

            int count = src.stackCount > 0 ? src.stackCount : 1;
            ThingDef stuff = src.def.MadeFromStuff ? src.Stuff : null;
            Thing copy = ThingMaker.MakeThing(src.def, stuff);
            copy.stackCount = count;

            CompShowProducer fromShow = src.TryGetComp<CompShowProducer>();
            CompShowProducer toShow = copy.TryGetComp<CompShowProducer>();
            if (fromShow != null && toShow != null)
            {
                toShow.producer = fromShow.producer;
                toShow.producerKind = fromShow.producerKind;
                toShow.milkQuality = fromShow.milkQuality;
                toShow.isColostrum = fromShow.isColostrum;
                toShow.craftedAtTick = fromShow.craftedAtTick;
                toShow.mixedProducer = fromShow.mixedProducer;
                if (fromShow.flavorOrigin != MilkFlavorOrigin.None)
                    toShow.ApplyFlavorStamp(fromShow.flavorOrigin);
            }

            Comp_LivingLatexFluid fromFluid = src.TryGetComp<Comp_LivingLatexFluid>();
            Comp_LivingLatexFluid toFluid = copy.TryGetComp<Comp_LivingLatexFluid>();
            if (fromFluid != null && toFluid != null)
                toFluid.lineage = fromFluid.lineage;

            Comp_LivingLatexSuit fromSuit = src.TryGetComp<Comp_LivingLatexSuit>();
            Comp_LivingLatexSuit toSuit = copy.TryGetComp<Comp_LivingLatexSuit>();
            if (fromSuit != null && toSuit != null)
                toSuit.lineage = fromSuit.lineage;

            CompQuality fromQuality = src.TryGetComp<CompQuality>();
            CompQuality toQuality = copy.TryGetComp<CompQuality>();
            if (fromQuality != null && toQuality != null)
                toQuality.SetQuality(fromQuality.Quality, ArtGenerationContext.Colony);

            if (src.TryGetComp<CompColorable>() != null && copy.TryGetComp<CompColorable>() != null)
                copy.SetColor(src.DrawColor, false);

            if (!GenPlace.TryPlaceThing(copy, cell, worker.Map, ThingPlaceMode.Near))
                copy.Destroy();
        }
    }
}

[HarmonyPatch(typeof(Pawn_ApparelTracker), nameof(Pawn_ApparelTracker.Notify_ApparelAdded))]
public static class Patch_Pawn_ApparelTracker_Notify_ApparelAdded_LivingLatex
{
    public static void Postfix(Pawn ___pawn, Apparel apparel)
    {
        if (___pawn == null || apparel?.TryGetComp<Comp_LivingLatexSuit>() == null) return;
        Comp_LivingLatexSuit.SyncPawnLivingLatexHediffs(___pawn);
    }
}

[HarmonyPatch(typeof(Pawn_ApparelTracker), nameof(Pawn_ApparelTracker.Notify_ApparelRemoved))]
public static class Patch_Pawn_ApparelTracker_Notify_ApparelRemoved_LivingLatex
{
    public static void Postfix(Pawn ___pawn, Apparel apparel)
    {
        if (___pawn == null || apparel?.TryGetComp<Comp_LivingLatexSuit>() == null) return;
        Comp_LivingLatexSuit.SyncPawnLivingLatexHediffs(___pawn);
    }
}

[HarmonyPatch(typeof(Thing), nameof(Thing.HitPoints), MethodType.Setter)]
public static class Patch_LivingLatexSuit_HitPointsFloor
{
    public static void Prefix(Thing __instance, ref int value)
    {
        if (value >= 1) return;
        if (Scribe.mode != LoadSaveMode.Inactive) return;
        if (__instance?.def?.useHitPoints != true) return;
        if (__instance is not Apparel ap) return;
        Pawn wearer = ap.Wearer;
        if (wearer == null || wearer.Dead || wearer.Destroyed) return;
        if (ap.TryGetComp<Comp_LivingLatexSuit>() == null) return;
        value = 1;
    }
}

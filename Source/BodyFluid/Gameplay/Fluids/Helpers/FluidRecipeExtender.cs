using System;
using System.Collections.Generic;
using System.Linq;
using Cumpilation;
using HarmonyLib;
using BodyFluid.Core;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Fluids;

public enum FluidMealKind : byte
{
    None = 0,
    HumanMilk = 1,
    Cum = 2,
    GirlCum = 3,
    Mixed = 4
}

/// <summary>把含牛奶的料理配方原地扩成可用人乳、精液、潮吹液，并按营养折算消耗。</summary>
public static class FluidRecipeExtender
{
    static readonly HashSet<string> ExtendedRecipes = new();
    static readonly HashSet<ThingDef> ExtendedProducts = new();
    static bool scanned;
    static ThingDef _cachedMilkDef;
    static bool _milkDefResolved;
    static ThingCategoryDef _foodMealsCategory;
    static ThingCategoryDef FoodMealsCategory
        => _foodMealsCategory ??= DefDatabase<ThingCategoryDef>.GetNamedSilentFail("FoodMeals");
    static ThingDef _cachedCumDef;
    static bool _cumDefResolved;
    static ThingDef _cachedGirlCumDef;
    static bool _girlCumDefResolved;

    public static void ScanAndExtend()
    {
        if (scanned) return;
        int scannedCount = 0;
        int success = 0;
        int skipped = 0;
        int errors = 0;
        ThingDef milk = MilkDef();
        if (milk == null)
        {
            Log.Warning("[BodyFluid] Fluid recipes skipped: Milk def missing.");
            return;
        }

        List<RecipeDef> recipes = DefDatabase<RecipeDef>.AllDefsListForReading;
        for (int i = 0; i < recipes.Count; i++)
        {
            RecipeDef recipe = recipes[i];
            scannedCount++;
            try
            {
                if (!ShouldExtend(recipe, milk))
                {
                    skipped++;
                    continue;
                }
                ExtendRecipe(recipe);
                ExtendedRecipes.Add(recipe.defName);
                success++;
            }
            catch (Exception ex)
            {
                errors++;
                Log.Warning($"[BodyFluid] Fluid recipe extend failed for {recipe?.defName}: {ex.Message}");
            }
        }

        EnsureFluidProducerComps();
        ApplyDefaultFilters();
        scanned = true;
        Log.Message($"[BodyFluid] Fluid recipes scanned {scannedCount}, extended {success}, skipped {skipped}, errors {errors}.");
    }

    public static bool IsExtended(RecipeDef recipe) =>
        recipe != null && ExtendedRecipes.Contains(recipe.defName);

    public static bool IsSpecialFluid(ThingDef def)
    {
        if (def == null) return false;
        if (BodyFluidDefOf.BodyFluid_HumanMilk != null && def == BodyFluidDefOf.BodyFluid_HumanMilk) return true;
        ThingDef cum = CumDef();
        if (cum != null && def == cum) return true;
        ThingDef girl = GirlCumDef();
        return girl != null && def == girl;
    }

    /// <summary>扩展料理挂了产主组件，只用于名称、来源和合堆。食用名单、偷喝和喝奶社交不按奶制品处理。</summary>
    public static bool IsExtendedMeal(Thing thing) =>
        thing?.def != null && ExtendedProducts.Contains(thing.def);

    public static bool IsExtendedProduct(ThingDef def) =>
        def != null && ExtendedProducts.Contains(def);

    public static bool HasHumanMilk(Thing thing) => HasFluid(thing, FluidHumanMilk);

    public static bool HasCum(Thing thing) => HasFluid(thing, FluidCum);

    public static bool HasGirlCum(Thing thing) => HasFluid(thing, FluidGirlCum);

    /// <summary>料理实际用过的特殊体液。合堆裁掉原料名单后仍以入档掩码为准。</summary>
    public static byte FluidMaskOf(Thing thing)
    {
        Comp_ShowProducer show = thing?.TryGetComp<Comp_ShowProducer>();
        if (show != null && show.fluidMealMask != 0)
            return show.fluidMealMask;
        byte fromKind = MaskFromKind(show?.fluidMealKind ?? FluidMealKind.None);
        if (fromKind != 0) return fromKind;
        // 人奶酸奶、奶酪也挂着产主和原料组件，不能从原料名单回推成扩展料理。
        if (!IsExtendedMeal(thing)) return 0;
        return MaskFromThing(thing);
    }

    public static bool AllowsSpecialFluidUse(Bill bill)
    {
        if (!BodyFluidSettings.enableFluidRecipes || bill?.recipe == null || !IsExtended(bill.recipe))
            return false;
        if (IsBlacklisted(bill.recipe.defName)) return false;
        foreach (ThingDef fluid in SpecialFluids())
        {
            if (fluid != null && bill.ingredientFilter != null && bill.ingredientFilter.Allows(fluid))
                return true;
        }
        return false;
    }

    public static bool BlocksSpecialFluid(RecipeDef recipe, ThingDef def)
    {
        if (!IsSpecialFluid(def)) return false;
        if (!BodyFluidSettings.enableFluidRecipes) return true;
        if (recipe != null && IsBlacklisted(recipe.defName)) return true;
        return false;
    }

    public static void ApplyNewBillDefaults(Bill bill)
    {
        if (bill?.recipe == null || bill.ingredientFilter == null || !IsExtended(bill.recipe)) return;
        foreach (ThingDef fluid in SpecialFluids())
        {
            if (fluid == null) continue;
            bill.ingredientFilter.SetAllow(fluid, DefaultAllowed(fluid) && BodyFluidSettings.enableFluidRecipes && !IsBlacklisted(bill.recipe.defName));
        }
    }

    public static void ApplyDefaultFilters()
    {
        if (!scanned && ExtendedRecipes.Count == 0) return;
        foreach (string defName in ExtendedRecipes)
        {
            RecipeDef recipe = DefDatabase<RecipeDef>.GetNamedSilentFail(defName);
            if (recipe?.defaultIngredientFilter == null) continue;
            foreach (ThingDef fluid in SpecialFluids())
            {
                if (fluid == null) continue;
                recipe.defaultIngredientFilter.SetAllow(fluid, DefaultAllowed(fluid) && BodyFluidSettings.enableFluidRecipes && !IsBlacklisted(defName));
            }
        }
    }

    public static bool TrySelectIngredients(List<Thing> availableThings, Bill bill, List<ThingCount> chosen, IntVec3 rootCell, List<IngredientCount> missingIngredients)
    {
        chosen.Clear();
        missingIngredients?.Clear();
        if (availableThings == null || bill?.recipe?.ingredients == null) return false;

        List<Thing> ordered = new List<Thing>(availableThings);
        ordered.SortBy(t => (t.PositionHeld - rootCell).LengthHorizontalSquared);

        for (int i = 0; i < bill.recipe.ingredients.Count; i++)
        {
            IngredientCount slot = bill.recipe.ingredients[i];
            bool filled = IsMilkSlot(slot, bill.recipe)
                ? FillMilkSlot(slot, bill, ordered, chosen, rootCell)
                : FillNormalSlot(slot, bill, ordered, chosen, rootCell);
            if (!filled)
            {
                if (missingIngredients == null) return false;
                missingIngredients.Add(slot);
            }
        }

        return missingIngredients == null || missingIngredients.Count == 0;
    }

    public static FluidMealKind KindOf(Thing thing)
    {
        byte mask = FluidMaskOf(thing);
        if (mask != 0) return KindFromMask(mask);
        Comp_ShowProducer show = thing?.TryGetComp<Comp_ShowProducer>();
        if (show != null && show.fluidMealKind != FluidMealKind.None)
            return show.fluidMealKind;
        return FluidMealKind.None;
    }

    public static void RecordDroppedMealFluids(Pawn ingester, Thing meal)
    {
        if (ingester == null || meal == null) return;
        CompIngredients ingredients = meal.TryGetComp<CompIngredients>();
        RecordDroppedFluid(ingester, meal, ingredients, CumDef(), HasCum(meal));
        RecordDroppedFluid(ingester, meal, ingredients, GirlCumDef(), HasGirlCum(meal));
    }

    /// <summary>合堆会裁到最多 3 种原料。扩展料理按掩码把体液写回名单，并优先丢掉别的原料。</summary>
    public static void RestoreMealFluidsAfterMerge(CompIngredients ingredients)
    {
        Thing meal = ingredients?.parent;
        if (meal == null || !IsExtendedMeal(meal) || ingredients.ingredients == null) return;
        byte mask = FluidMaskOf(meal);
        if (mask == 0) return;
        RestoreFluid(ingredients, mask, FluidHumanMilk, BodyFluidDefOf.BodyFluid_HumanMilk);
        RestoreFluid(ingredients, mask, FluidCum, CumDef());
        RestoreFluid(ingredients, mask, FluidGirlCum, GirlCumDef());
        while (ingredients.ingredients.Count > CompIngredients.MaxNumIngredients)
        {
            int removeAt = -1;
            for (int i = ingredients.ingredients.Count - 1; i >= 0; i--)
            {
                if (!IsSpecialFluid(ingredients.ingredients[i]))
                {
                    removeAt = i;
                    break;
                }
            }
            if (removeAt < 0) break;
            ingredients.ingredients.RemoveAt(removeAt);
        }
        if (IngredientMergeTagsField != null)
            IngredientMergeTagsField.SetValue(ingredients, null);
    }

    static readonly System.Reflection.FieldInfo IngredientMergeTagsField =
        AccessTools.Field(typeof(CompIngredients), "cachedMergeCompatibilityTags");

    static void RestoreFluid(CompIngredients ingredients, byte mask, byte bit, ThingDef fluid)
    {
        if (fluid == null || (mask & bit) == 0) return;
        if (!ingredients.ingredients.Contains(fluid))
            ingredients.RegisterIngredient(fluid);
    }

    const byte FluidHumanMilk = 1;
    const byte FluidCum = 2;
    const byte FluidGirlCum = 4;

    static bool HasFluid(Thing thing, byte bit) => (FluidMaskOf(thing) & bit) != 0;

    static byte MaskFromKind(FluidMealKind kind)
    {
        return kind switch
        {
            FluidMealKind.HumanMilk => FluidHumanMilk,
            FluidMealKind.Cum => FluidCum,
            FluidMealKind.GirlCum => FluidGirlCum,
            _ => 0
        };
    }

    static FluidMealKind KindFromMask(byte mask)
    {
        int kinds = 0;
        if ((mask & FluidHumanMilk) != 0) kinds++;
        if ((mask & FluidCum) != 0) kinds++;
        if ((mask & FluidGirlCum) != 0) kinds++;
        if (kinds >= 2) return FluidMealKind.Mixed;
        if ((mask & FluidHumanMilk) != 0) return FluidMealKind.HumanMilk;
        if ((mask & FluidCum) != 0) return FluidMealKind.Cum;
        if ((mask & FluidGirlCum) != 0) return FluidMealKind.GirlCum;
        return FluidMealKind.None;
    }

    static byte MaskFromThing(Thing thing)
    {
        CompIngredients ingredients = thing?.TryGetComp<CompIngredients>();
        if (ingredients?.ingredients == null || ingredients.ingredients.Count == 0) return 0;
        byte mask = 0;
        for (int i = 0; i < ingredients.ingredients.Count; i++)
            mask |= MaskOfDef(ingredients.ingredients[i]);
        return mask;
    }

    static byte MaskFromIngredientList(List<Thing> ingredients)
    {
        if (ingredients == null) return 0;
        byte mask = 0;
        for (int i = 0; i < ingredients.Count; i++)
            mask |= MaskOfDef(ingredients[i]?.def);
        return mask;
    }

    static byte MaskOfDef(ThingDef def)
    {
        if (def == null) return 0;
        if (BodyFluidDefOf.BodyFluid_HumanMilk != null && def == BodyFluidDefOf.BodyFluid_HumanMilk) return FluidHumanMilk;
        if (CumDef() != null && def == CumDef()) return FluidCum;
        if (GirlCumDef() != null && def == GirlCumDef()) return FluidGirlCum;
        return 0;
    }

    static void RecordDroppedFluid(Pawn ingester, Thing meal, CompIngredients ingredients, ThingDef fluid, bool used)
    {
        if (!used || fluid?.ingestible?.outcomeDoers == null) return;
        if (ingredients?.ingredients != null && ingredients.ingredients.Contains(fluid)) return;
        for (int i = 0; i < fluid.ingestible.outcomeDoers.Count; i++)
        {
            if (fluid.ingestible.outcomeDoers[i] is Cumpilation.Reactions.IngestionOutcomeDoer_RecordEatenFluid doer)
                doer.DoIngestionOutcome(ingester, meal, 10);
        }
    }

    public static string PrefixLabel(FluidMealKind kind, string label)
    {
        return kind switch
        {
            FluidMealKind.HumanMilk => "BodyFluid.FluidMealHuman".Translate(label),
            FluidMealKind.Cum => "BodyFluid.FluidMealCum".Translate(label),
            FluidMealKind.GirlCum => "BodyFluid.FluidMealGirlCum".Translate(label),
            FluidMealKind.Mixed => "BodyFluid.FluidMealMixed".Translate(label),
            _ => label
        };
    }

    public static void StampProducts(RecipeDef recipe, List<Thing> ingredients, List<Thing> products)
    {
        if (!IsExtended(recipe) || ingredients == null || products == null) return;

        byte mask = MaskFromIngredientList(ingredients);
        FluidMealKind kind = KindFromMask(mask);
        Pawn unique = null;
        PawnKindDef uniqueKind = null;
        bool mixed = false;
        bool anyProducer = false;
        bool anyUnstamped = false;
        for (int i = 0; i < ingredients.Count; i++)
        {
            Thing ingredient = ingredients[i];
            if (ingredient?.def == null || !IsSpecialFluid(ingredient.def)) continue;
            Comp_ShowProducer comp = ingredient.TryGetComp<Comp_ShowProducer>();
            Pawn producer = comp?.producer;
            if (producer == null)
            {
                anyUnstamped = true;
                continue;
            }
            if (!anyProducer)
            {
                unique = producer;
                uniqueKind = comp.producerKind;
                anyProducer = true;
            }
            else if (unique != producer)
            {
                mixed = true;
                unique = null;
                uniqueKind = null;
            }
        }
        if (anyProducer && anyUnstamped)
        {
            mixed = true;
            unique = null;
            uniqueKind = null;
        }

        for (int i = 0; i < products.Count; i++)
        {
            Thing product = products[i];
            Comp_ShowProducer comp = product?.TryGetComp<Comp_ShowProducer>();
            if (comp == null) continue;
            comp.fluidMealKind = kind;
            comp.fluidMealMask = mask;
            comp.mixedProducer = mixed;
            if (mixed || !anyProducer)
            {
                comp.producer = null;
                comp.producerKind = null;
            }
            else
            {
                comp.producer = unique;
                comp.producerKind = uniqueKind;
            }
        }
    }

    static bool ShouldExtend(RecipeDef recipe, ThingDef milk)
    {
        if (recipe?.ingredients == null || recipe.products == null || recipe.products.Count == 0) return false;
        if (IsHardSkipped(recipe)) return false;
        if (!HasMilkSlot(recipe, milk)) return false;
        bool food = false;
        for (int i = 0; i < recipe.products.Count; i++)
        {
            ThingDef product = recipe.products[i]?.thingDef;
            if (product == null) continue;
            if ((MilkDef() != null && product == MilkDef()) || IsSpecialFluid(product)) return false;
            if (IsFoodProduct(product)) food = true;
        }
        return food;
    }

    static bool IsFoodProduct(ThingDef product)
    {
        if (product?.ingestible == null || product.IsDrug) return false;
        if (!product.IsNutritionGivingIngestible) return false;
        if (ThingDefOf.Kibble != null && product == ThingDefOf.Kibble) return false;
        if (product.thingCategories != null)
        {
            for (int i = 0; i < product.thingCategories.Count; i++)
            {
                string name = product.thingCategories[i]?.defName;
                if (name == "AnimalFood" || name == "PlantFoodRaw") return false;
            }
        }
        return product.ingestible.preferability >= FoodPreferability.MealAwful
            || (FoodMealsCategory != null && product.thingCategories != null
                && product.thingCategories.Contains(FoodMealsCategory));
    }

    static bool HasMilkSlot(RecipeDef recipe, ThingDef milk)
    {
        for (int i = 0; i < recipe.ingredients.Count; i++)
        {
            if (IsMilkSlot(recipe.ingredients[i], recipe, milk)) return true;
        }
        return false;
    }

    static bool IsMilkSlot(IngredientCount slot, RecipeDef recipe, ThingDef milk = null)
    {
        milk ??= MilkDef();
        if (slot?.filter == null || milk == null) return false;
        return slot.filter.Allows(milk);
    }

    static void ExtendRecipe(RecipeDef recipe)
    {
        ThingDef milk = MilkDef();
        recipe.fixedIngredientFilter ??= new ThingFilter();
        recipe.defaultIngredientFilter ??= new ThingFilter();
        // 原料槽加上体液后不再是单一固定原料，固定过滤和默认工单都必须继续允许牛奶。
        if (milk != null)
        {
            recipe.fixedIngredientFilter.SetAllow(milk, true);
            recipe.defaultIngredientFilter.SetAllow(milk, true);
        }
        foreach (ThingDef fluid in SpecialFluids())
        {
            if (fluid == null) continue;
            for (int i = 0; i < recipe.ingredients.Count; i++)
            {
                IngredientCount slot = recipe.ingredients[i];
                if (!IsMilkSlot(slot, recipe)) continue;
                slot.filter.SetAllow(fluid, true);
                slot.filter.ResolveReferences();
            }
            recipe.fixedIngredientFilter.SetAllow(fluid, true);
        }
        recipe.fixedIngredientFilter.ResolveReferences();
        // FoodRaw 会在 ResolveReferences 里把精液、潮吹液重新勾上，默认勾选必须放在这之后。
        recipe.defaultIngredientFilter.ResolveReferences();
        foreach (ThingDef fluid in SpecialFluids())
        {
            if (fluid == null) continue;
            recipe.defaultIngredientFilter.SetAllow(fluid, DefaultAllowed(fluid) && BodyFluidSettings.enableFluidRecipes && !IsBlacklisted(recipe.defName));
        }

        for (int i = 0; i < recipe.products.Count; i++)
        {
            ThingDef product = recipe.products[i]?.thingDef;
            if (product == null || !IsFoodProduct(product)) continue;
            EnsureProductComps(product);
            ExtendedProducts.Add(product);
        }
    }

    static void EnsureProductComps(ThingDef product)
    {
        product.comps ??= new List<CompProperties>();
        bool hasIngredients = false;
        bool hasProducer = false;
        for (int i = 0; i < product.comps.Count; i++)
        {
            if (product.comps[i] is CompProperties_Ingredients) hasIngredients = true;
            if (product.comps[i]?.compClass == typeof(Comp_ShowProducer)) hasProducer = true;
        }
        if (!hasIngredients)
            product.comps.Add(new CompProperties_Ingredients());
        if (!hasProducer)
            product.comps.Add(new CompProperties_ShowProducer());
    }

    static void EnsureFluidProducerComps()
    {
        foreach (ThingDef fluid in SpecialFluids())
        {
            if (fluid == null) continue;
            EnsureProducerComp(fluid);
        }
        ThingDef milk = MilkDef();
        if (milk != null) EnsureProducerComp(milk);
    }

    static void EnsureProducerComp(ThingDef def)
    {
        def.comps ??= new List<CompProperties>();
        for (int i = 0; i < def.comps.Count; i++)
        {
            if (def.comps[i]?.compClass == typeof(Comp_ShowProducer)) return;
        }
        def.comps.Add(new CompProperties_ShowProducer());
    }

    static bool FillMilkSlot(IngredientCount slot, Bill bill, List<Thing> ordered, List<ThingCount> chosen, IntVec3 rootCell)
    {
        ThingDef milk = MilkDef();
        float milkNutrition = milk?.GetStatValueAbstract(StatDefOf.Nutrition) ?? FluidRecipeMath.VanillaMilkNutrition;
        bool nutritionRecipe = bill.recipe.IngredientValueGetter is IngredientValueGetter_Nutrition;
        float requiredNutrition = FluidRecipeMath.RequiredNutrition(slot.GetBaseCount(), nutritionRecipe, milkNutrition);
        if (requiredNutrition <= 0f) return true;

        if (!bill.recipe.allowMixingIngredients)
            return FillMilkSlotNoMix(slot, bill, ordered, chosen, nutritionRecipe, requiredNutrition);

        List<Thing> slotOrder = new List<Thing>(ordered);
        if (nutritionRecipe)
            slotOrder.SortBy(t => bill.recipe.IngredientValueGetter.ValuePerUnitOf(t.def), t => (t.PositionHeld - rootCell).LengthHorizontalSquared);

        if (nutritionRecipe)
        {
            float remaining = slot.GetBaseCount();
            if (milk != null)
                remaining = TakeMatching(slot, bill, slotOrder, chosen, remaining, milk.GetStatValueAbstract(StatDefOf.Nutrition), t => t.def == milk, forceAllow: MilkLocked(slot, milk));
            remaining = TakeMatching(slot, bill, slotOrder, chosen, remaining, 0f, t => t.def != milk && !IsSpecialFluid(t.def), bill.recipe.IngredientValueGetter);
            remaining = TakeBestFluid(slot, bill, slotOrder, chosen, remaining);
            return remaining <= 0.0001f;
        }

        float remainingVolume = slot.GetBaseCount();
        if (milk != null)
            remainingVolume = TakeMatching(slot, bill, slotOrder, chosen, remainingVolume, 1f, t => t.def == milk, forceAllow: MilkLocked(slot, milk));
        remainingVolume = TakeMatching(slot, bill, slotOrder, chosen, remainingVolume, 0f, t => t.def != milk && !IsSpecialFluid(t.def), bill.recipe.IngredientValueGetter);
        if (remainingVolume <= 0.0001f) return true;
        float fluidNeed = FluidRecipeMath.RequiredNutrition(remainingVolume, nutritionRecipe: false, milkNutrition);
        fluidNeed = TakeBestFluid(slot, bill, slotOrder, chosen, fluidNeed);
        return fluidNeed <= 0.0001f;
    }

    static bool FillMilkSlotNoMix(IngredientCount slot, Bill bill, List<Thing> ordered, List<ThingCount> chosen, bool nutritionRecipe, float requiredNutrition)
    {
        ThingDef milk = MilkDef();
        if (milk != null && TryTakeSingleDef(slot, bill, ordered, chosen, milk, nutritionRecipe, requiredNutrition, MilkLocked(slot, milk))) return true;
        for (int d = 0; d < ordered.Count; d++)
        {
            ThingDef def = ordered[d].def;
            if (def == milk || IsSpecialFluid(def)) continue;
            if (TryTakeSingleDef(slot, bill, ordered, chosen, def, nutritionRecipe, requiredNutrition)) return true;
        }
        ThingDef best = null;
        float bestWaste = float.MaxValue;
        foreach (ThingDef fluid in SpecialFluids())
        {
            if (fluid == null || !CanTakeSingleDef(slot, bill, ordered, chosen, fluid, nutritionRecipe: true, requiredNutrition, forceAllow: false))
                continue;
            float nutrition = fluid.GetStatValueAbstract(StatDefOf.Nutrition);
            int need = FluidRecipeMath.UnitsNeeded(requiredNutrition, nutrition);
            float waste = need * nutrition - requiredNutrition;
            if (waste < bestWaste)
            {
                bestWaste = waste;
                best = fluid;
            }
        }
        return best != null && TryTakeSingleDef(slot, bill, ordered, chosen, best, nutritionRecipe: true, requiredNutrition);
    }

    static bool MilkLocked(IngredientCount slot, ThingDef milk)
    {
        if (slot?.filter == null || milk == null || !slot.filter.Allows(milk)) return false;
        foreach (ThingDef def in slot.filter.AllowedThingDefs)
        {
            if (def != milk && !IsSpecialFluid(def)) return false;
        }
        return true;
    }

    static float TakeBestFluid(IngredientCount slot, Bill bill, List<Thing> ordered, List<ThingCount> chosen, float remaining)
    {
        while (remaining > 0.0001f)
        {
            ThingDef best = null;
            float bestWaste = float.MaxValue;
            foreach (ThingDef fluid in SpecialFluids())
            {
                if (fluid == null || !slot.filter.Allows(fluid) || !bill.ingredientFilter.Allows(fluid)) continue;
                if (!HasAvailable(ordered, chosen, fluid)) continue;
                float nutrition = fluid.GetStatValueAbstract(StatDefOf.Nutrition);
                int need = FluidRecipeMath.UnitsNeeded(remaining, nutrition);
                float waste = need * nutrition - remaining;
                if (waste < bestWaste)
                {
                    bestWaste = waste;
                    best = fluid;
                }
            }
            if (best == null) return remaining;
            float next = TakeMatching(slot, bill, ordered, chosen, remaining, best.GetStatValueAbstract(StatDefOf.Nutrition), t => t.def == best);
            if (next >= remaining - 0.0001f) return remaining;
            remaining = next;
        }
        return remaining;
    }

    static bool HasAvailable(List<Thing> ordered, List<ThingCount> chosen, ThingDef def)
    {
        for (int i = 0; i < ordered.Count; i++)
        {
            if (ordered[i].def == def && ordered[i].stackCount - ThingCountUtility.CountOf(chosen, ordered[i]) > 0)
                return true;
        }
        return false;
    }

    static bool CanTakeSingleDef(IngredientCount slot, Bill bill, List<Thing> ordered, List<ThingCount> chosen, ThingDef def, bool nutritionRecipe, float requiredNutrition, bool forceAllow)
    {
        if (def == null || !slot.filter.Allows(def) || (!forceAllow && !slot.IsFixedIngredient && !bill.ingredientFilter.Allows(def))) return false;
        int need = IsSpecialFluid(def) || nutritionRecipe
            ? FluidRecipeMath.UnitsNeeded(requiredNutrition, def.GetStatValueAbstract(StatDefOf.Nutrition))
            : slot.CountRequiredOfFor(def, bill.recipe, bill);
        if (need <= 0) return false;
        int have = 0;
        for (int i = 0; i < ordered.Count; i++)
        {
            if (ordered[i].def == def)
                have += ordered[i].stackCount - ThingCountUtility.CountOf(chosen, ordered[i]);
        }
        return have >= need;
    }

    static bool TryTakeSingleDef(IngredientCount slot, Bill bill, List<Thing> ordered, List<ThingCount> chosen, ThingDef def, bool nutritionRecipe, float requiredNutrition, bool forceAllow = false)
    {
        if (!CanTakeSingleDef(slot, bill, ordered, chosen, def, nutritionRecipe, requiredNutrition, forceAllow)) return false;
        int need;
        if (IsSpecialFluid(def))
            need = FluidRecipeMath.UnitsNeeded(requiredNutrition, def.GetStatValueAbstract(StatDefOf.Nutrition));
        else if (nutritionRecipe)
            need = FluidRecipeMath.UnitsNeeded(requiredNutrition, def.GetStatValueAbstract(StatDefOf.Nutrition));
        else
            need = slot.CountRequiredOfFor(def, bill.recipe, bill);
        if (need <= 0) return false;
        int have = 0;
        for (int i = 0; i < ordered.Count; i++)
        {
            if (ordered[i].def == def)
                have += ordered[i].stackCount - ThingCountUtility.CountOf(chosen, ordered[i]);
        }
        if (have < need) return false;
        int left = need;
        for (int i = 0; i < ordered.Count && left > 0; i++)
        {
            Thing thing = ordered[i];
            if (thing.def != def) continue;
            int available = thing.stackCount - ThingCountUtility.CountOf(chosen, thing);
            if (available <= 0) continue;
            int take = Math.Min(left, available);
            ThingCountUtility.AddToList(chosen, thing, take);
            left -= take;
        }
        return left <= 0;
    }

    static float TakeMatching(IngredientCount slot, Bill bill, List<Thing> ordered, List<ThingCount> chosen, float remaining, float fixedValue, Predicate<Thing> match, IngredientValueGetter getter = null, bool forceAllow = false)
    {
        for (int i = 0; i < ordered.Count && remaining > 0.0001f; i++)
        {
            Thing thing = ordered[i];
            if (!match(thing) || !slot.filter.Allows(thing) || (!forceAllow && !slot.IsFixedIngredient && !bill.ingredientFilter.Allows(thing))) continue;
            float value = getter != null ? getter.ValuePerUnitOf(thing.def) : fixedValue;
            if (value <= 0f) continue;
            int available = thing.stackCount - ThingCountUtility.CountOf(chosen, thing);
            if (available <= 0) continue;
            int take = Math.Min(FluidRecipeMath.UnitsNeeded(remaining, value), available);
            if (take <= 0) continue;
            ThingCountUtility.AddToList(chosen, thing, take);
            remaining -= take * value;
        }
        return remaining;
    }

    static bool FillNormalSlot(IngredientCount slot, Bill bill, List<Thing> ordered, List<ThingCount> chosen, IntVec3 rootCell)
    {
        if (bill.recipe.allowMixingIngredients)
        {
            List<Thing> slotOrder = new List<Thing>(ordered);
            slotOrder.SortBy(t => bill.recipe.IngredientValueGetter.ValuePerUnitOf(t.def), t => (t.PositionHeld - rootCell).LengthHorizontalSquared);
            float remaining = slot.GetBaseCount();
            remaining = TakeMatching(slot, bill, slotOrder, chosen, remaining, 0f, t => !IsSpecialFluid(t.def) || bill.ingredientFilter.Allows(t.def), bill.recipe.IngredientValueGetter);
            return remaining <= 0.0001f;
        }

        for (int d = 0; d < ordered.Count; d++)
        {
            ThingDef def = ordered[d].def;
            if (!slot.filter.Allows(def) || (!slot.IsFixedIngredient && !bill.ingredientFilter.Allows(def))) continue;
            int need = slot.CountRequiredOfFor(def, bill.recipe, bill);
            int have = 0;
            for (int i = 0; i < ordered.Count; i++)
            {
                if (ordered[i].def == def)
                    have += ordered[i].stackCount - ThingCountUtility.CountOf(chosen, ordered[i]);
            }
            if (have < need) continue;
            int left = need;
            for (int i = 0; i < ordered.Count && left > 0; i++)
            {
                Thing thing = ordered[i];
                if (thing.def != def) continue;
                int available = thing.stackCount - ThingCountUtility.CountOf(chosen, thing);
                if (available <= 0) continue;
                int take = Math.Min(left, available);
                ThingCountUtility.AddToList(chosen, thing, take);
                left -= take;
            }
            return left <= 0;
        }
        return false;
    }

    static bool DefaultAllowed(ThingDef fluid)
    {
        if (BodyFluidDefOf.BodyFluid_HumanMilk != null && fluid == BodyFluidDefOf.BodyFluid_HumanMilk)
            return BodyFluidSettings.fluidRecipeDefaultHumanMilk;
        if (CumDef() != null && fluid == CumDef())
            return BodyFluidSettings.fluidRecipeDefaultCum;
        if (GirlCumDef() != null && fluid == GirlCumDef())
            return BodyFluidSettings.fluidRecipeDefaultGirlCum;
        return false;
    }

    static bool IsHardSkipped(RecipeDef recipe) =>
        recipe == BodyFluidDefOf.BodyFluid_BottleHumanMilkToVanillaMilk
        || recipe == BodyFluidDefOf.BodyFluid_PasteurizeHumanMilk;

    static bool IsHardSkipped(string defName)
    {
        if (string.IsNullOrEmpty(defName)) return false;
        return IsHardSkipped(DefDatabase<RecipeDef>.GetNamedSilentFail(defName));
    }

    static bool IsBlacklisted(string defName)
    {
        if (string.IsNullOrEmpty(defName)) return false;
        if (IsHardSkipped(defName)) return true;
        List<string> list = BodyFluidSettings.fluidRecipeBlacklist;
        if (list == null) return false;
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i], defName, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    static IEnumerable<ThingDef> SpecialFluids()
    {
        yield return BodyFluidDefOf.BodyFluid_HumanMilk;
        yield return CumDef();
        yield return GirlCumDef();
    }

    static ThingDef MilkDef()
    {
        if (!_milkDefResolved)
        {
            _cachedMilkDef = DefDatabase<ThingDef>.GetNamedSilentFail("Milk");
            _milkDefResolved = true;
        }
        return _cachedMilkDef;
    }

    static ThingDef CumDef()
    {
        if (!_cumDefResolved)
        {
            _cachedCumDef = DefOfs.Cumpilation_Cum ?? DefDatabase<ThingDef>.GetNamedSilentFail("Cumpilation_Cum");
            _cumDefResolved = true;
        }
        return _cachedCumDef;
    }

    static ThingDef GirlCumDef()
    {
        if (!_girlCumDefResolved)
        {
            _cachedGirlCumDef = DefDatabase<ThingDef>.GetNamedSilentFail("BodyFluid_GirlCum");
            _girlCumDefResolved = true;
        }
        return _cachedGirlCumDef;
    }
}

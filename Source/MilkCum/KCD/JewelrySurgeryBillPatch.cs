using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace KCDsPiercings;

/// <summary>健康页与物品菜单下的饰品手术单改记具体穿孔；原版 CreateSurgeryBill 只存部位。</summary>
public static class JewelrySurgeryBillUtility
{
    static int pendingPiercingLoadId = -1;
    static Pawn pendingPawn;
    static BodyPartRecord pendingPart;
    static readonly List<Hediff_Piercing> HoleScratch = new();

    public static void SetPending(Pawn pawn, BodyPartRecord part, int loadId)
    {
        pendingPawn = pawn;
        pendingPart = part;
        pendingPiercingLoadId = loadId;
    }

    static void ClearPending()
    {
        pendingPawn = null;
        pendingPart = null;
        pendingPiercingLoadId = -1;
    }

    public static Bill_Medical UpgradeIfNeeded(Pawn pawn, RecipeDef recipe, BodyPartRecord part, Bill_Medical bill)
    {
        if (pawn == null || bill == null || !Recipe_InstallPiercingJewelry.IsSinglePiercingJewelryRecipe(recipe))
        {
            ClearPending();
            return bill;
        }

        int loadId = -1;
        if (pendingPawn == pawn && pendingPart == part)
            loadId = pendingPiercingLoadId;
        ClearPending();
        if (loadId < 0)
        {
            Recipe_InstallPiercingJewelry.CollectRecipeInstallablePiercingsOnPart(pawn, part, recipe, HoleScratch);
            if (HoleScratch.Count == 1)
                loadId = HoleScratch[0].loadID;
        }

        var custom = new Bill_InstallPiercingJewelry(recipe, bill.uniqueRequiredIngredients);
        custom.ingredientFilter.CopyAllowancesFrom(bill.ingredientFilter);
        pawn.BillStack.Delete(bill);
        pawn.BillStack.AddBill(custom);
        custom.Part = part;
        custom.PiercingLoadId = loadId;
        return custom;
    }

    public static void OfferHoleThenBill(Pawn pawn, RecipeDef recipe, BodyPartRecord part, Action createBill)
    {
        if (createBill == null) return;
        if (pawn == null || !Recipe_InstallPiercingJewelry.IsSinglePiercingJewelryRecipe(recipe))
        {
            createBill();
            return;
        }

        ClearPending();
        Recipe_InstallPiercingJewelry.CollectRecipeInstallablePiercingsOnPart(pawn, part, recipe, HoleScratch);
        if (HoleScratch.Count <= 1)
        {
            SetPending(pawn, part, HoleScratch.Count == 1 ? HoleScratch[0].loadID : -1);
            createBill();
            return;
        }

        var options = new List<FloatMenuOption>(HoleScratch.Count);
        for (int i = 0; i < HoleScratch.Count; i++)
        {
            Hediff_Piercing piercing = HoleScratch[i];
            int loadId = piercing.loadID;
            string label = Recipe_InstallPiercingJewelry.HoleOptionLabel(piercing, i + 1, HoleScratch.Count);
            options.Add(new FloatMenuOption(label, () =>
            {
                SetPending(pawn, part, loadId);
                createBill();
            }));
        }

        Find.WindowStack.Add(new FloatMenu(options));
    }
}

[HarmonyPatch(typeof(HealthCardUtility), nameof(HealthCardUtility.CreateSurgeryBill))]
public static class CreateSurgeryBill_JewelryPiercing_Patch
{
    public static void Postfix(Pawn medPawn, RecipeDef recipe, BodyPartRecord part, ref Bill_Medical __result)
    {
        __result = JewelrySurgeryBillUtility.UpgradeIfNeeded(medPawn, recipe, part, __result);
    }
}

[HarmonyPatch(typeof(HealthCardUtility), "GenerateSurgeryOption")]
public static class GenerateSurgeryOption_JewelryPiercing_Patch
{
    public static void Postfix(Pawn pawn, RecipeDef recipe, BodyPartRecord part, FloatMenuOption __result)
    {
        if (__result?.action == null) return;
        if (!Recipe_InstallPiercingJewelry.IsSinglePiercingJewelryRecipe(recipe)) return;

        Action original = __result.action;
        __result.action = () => JewelrySurgeryBillUtility.OfferHoleThenBill(pawn, recipe, part, original);
    }
}

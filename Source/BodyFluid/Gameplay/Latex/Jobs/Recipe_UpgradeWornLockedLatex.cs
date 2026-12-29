using System;
using System.Collections.Generic;
using HarmonyLib;
using BodyFluid.RJW;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Latex;

public class DefModExtension_WornLatexUpgrade : DefModExtension
{
    public ThingDef sourceApparelDef;
    public ThingDef targetApparelDef;
    public ResearchProjectDef requiredResearch;
}

/// <summary>
/// 原位升级穿着中的已锁活性/透明乳胶衣（仅限唯一脑内持钥者执刀，无技能门槛、不失败伤人）。
/// </summary>
public class Recipe_UpgradeWornLockedLatex : Recipe_Surgery
{
    [System.ThreadStatic]
    internal static bool InInternalUpgradeWear;
    public static bool TryFindTargetApparelAndHolder(
        Pawn patient,
        RecipeDef recipe,
        out Apparel wornSource,
        out Comp_LockableApparel lockComp,
        out Pawn keyholder)
    {
        wornSource = null;
        lockComp = null;
        keyholder = null;
        if (!RjwBondageHelper.Active) return false;
        if (patient == null || patient.Dead || !patient.Spawned || patient.Map == null) return false;
        if (patient.apparel?.WornApparel == null) return false;

        DefModExtension_WornLatexUpgrade ext = recipe?.GetModExtension<DefModExtension_WornLatexUpgrade>();
        if (ext?.sourceApparelDef == null || ext.targetApparelDef == null) return false;
        if (ext.requiredResearch != null && !ext.requiredResearch.IsFinished) return false;

        List<Apparel> worn = patient.apparel.WornApparel;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap == null || ap.def != ext.sourceApparelDef) continue;
            Comp_LockableApparel lc = ap.TryGetComp<Comp_LockableApparel>();
            if (lc == null || !lc.IsLocked) continue;

            Pawn holder = NeuralKeyringUtility.FindLiveKeyHolderOnMap(patient.Map, lc.LockKey);
            if (holder == null || holder == patient) continue;

            wornSource = ap;
            lockComp = lc;
            keyholder = holder;
            return true;
        }
        return false;
    }

    public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
        => thing is Pawn patient && TryFindTargetApparelAndHolder(patient, recipe, out _, out _, out _);

    public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
    {
        DefModExtension_WornLatexUpgrade ext = recipe?.GetModExtension<DefModExtension_WornLatexUpgrade>();
        if (ext == null || pawn == null) return;

        if (!TryFindTargetApparelAndHolder(pawn, recipe, out Apparel wornSource, out Comp_LockableApparel lockComp, out Pawn keyholder))
            return;

        if (billDoer != null && billDoer != keyholder)
        {
            Messages.Message("BodyFluid.WornUpgrade.OnlyKeyholder".Translate(keyholder.LabelShort),
                pawn, MessageTypeDefOf.RejectInput, false);
            return;
        }

        // 校验全部带产主原料与在身主衣一致。
        var allToCheck = new List<Thing>(ingredients?.Count + 1 ?? 1) { wornSource };
        if (ingredients != null)
            allToCheck.AddRange(ingredients);

        if (!LivingLatexRecipeRule.TryResolveSingleStamp(allToCheck, null, LivingLatexLineage.None, true, out LivingLatexRecipeRule.StampKey stamp))
        {
            Messages.Message("BodyFluid.LivingLatex.MixedProducerBlocked".Translate(),
                pawn, MessageTypeDefOf.RejectInput, false);
            return;
        }

        LivingLatexRecipeRule.ExtractBaseApparelMetadata(allToCheck, out QualityCategory? bestQuality, out Color? dyeColor, out _);

        ThingDef stuff = ext.targetApparelDef.MadeFromStuff ? wornSource.Stuff : null;
        Apparel upgraded = (Apparel)ThingMaker.MakeThing(ext.targetApparelDef, stuff);

        Comp_ShowProducer show = upgraded.TryGetComp<Comp_ShowProducer>();
        if (show != null)
        {
            show.producer = stamp.Producer;
            show.producerKind = stamp.ProducerKind;
            show.milkQuality = -1f;
            show.isColostrum = false;
            show.flavorOrigin = MilkFlavorOrigin.None;
            show.mixedProducer = false;
        }

        Comp_LivingLatexSuit upgradedSuit = upgraded.TryGetComp<Comp_LivingLatexSuit>();
        if (upgradedSuit != null)
            upgradedSuit.lineage = stamp.Lineage;

        if (bestQuality.HasValue)
        {
            CompQuality prodQual = upgraded.TryGetComp<CompQuality>();
            if (prodQual != null && bestQuality.Value > prodQual.Quality)
                prodQual.SetQuality(bestQuality.Value, ArtGenerationContext.Colony);
        }

        if (dyeColor.HasValue && upgraded.TryGetComp<CompColorable>() != null)
            upgraded.SetColor(dyeColor.Value, false);

        if (upgraded.def?.useHitPoints == true)
            upgraded.HitPoints = upgraded.MaxHitPoints;

        string lockKey = lockComp.LockKey;
        Comp_LockableApparel upgradedLock = upgraded.TryGetComp<Comp_LockableApparel>();
        upgradedLock?.CopyLockFrom(lockComp);
        NeuralKeyringUtility.GetKeyring(keyholder)?.UpdateKeyItemLabel(lockKey, upgraded.def.label);

        // 原位替换：绕过 IsLocked / has_lock 直接移除旧衣并穿入成品（内部穿戴上下文，防 11.2 误杀）。
        lockComp.ClearLockForReplacement();
        pawn.apparel.Remove(wornSource);
        wornSource.Destroy(DestroyMode.Vanish);
        bool prevUpgrade = InInternalUpgradeWear;
        InInternalUpgradeWear = true;
        try
        {
            pawn.apparel.Wear(upgraded, dropReplacedApparel: false, locked: false);
        }
        finally
        {
            InInternalUpgradeWear = prevUpgrade;
        }

        Comp_LivingLatexSuit.SyncPawnLivingLatexHediffs(pawn);
        pawn.Drawer?.renderer?.SetAllGraphicsDirty();

        Messages.Message("BodyFluid.WornUpgrade.Completed".Translate(pawn.LabelShort, upgraded.LabelCap),
            pawn, MessageTypeDefOf.PositiveEvent, false);
    }
}

[HarmonyPatch(typeof(Bill), nameof(Bill.PawnAllowedToStartAnew))]
public static class Patch_Bill_PawnAllowedToStartAnew_WornLatexUpgrade
{
    public static void Postfix(Bill __instance, Pawn p, ref bool __result)
    {
        if (!__result || __instance is not Bill_Medical medBill) return;
        if (medBill.recipe?.workerClass != typeof(Recipe_UpgradeWornLockedLatex)) return;
        if (!Recipe_UpgradeWornLockedLatex.TryFindTargetApparelAndHolder(
                medBill.GiverPawn, medBill.recipe, out _, out _, out Pawn keyholder))
        {
            __result = false;
            return;
        }
        if (p != keyholder)
        {
            __result = false;
            JobFailReason.Is("BodyFluid.WornUpgrade.OnlyKeyholder".Translate(keyholder.LabelShort));
        }
    }
}

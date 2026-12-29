using System;
using System.Reflection;
using HarmonyLib;
using BodyFluid.RJW;
using RimWorld;
using rjw;
using Verse;
using Verse.AI;

namespace BodyFluid.Lactation;

/// <summary>
/// 启动末尾轻量自检：核心补丁未挂上打 Warning；可选联动在目标 mod IsActive 但反射签名未命中时 WarningOnce。
/// 便于 RimWorld/RJW 1.7 上游改 API 时第一时间发现。见 记忆库/兼容.md。
/// </summary>
public static class HarmonyPatchSelfCheck
{
    const string HarmonyId = "tiantian.rimworld.mod.bodyfluids";

    public static void RunAll(Harmony harmony)
    {
        RunCore(harmony);
        RunRjw(harmony);
        RunMenstruationBridges();
        RunNiceHealthTabBridges();
    }

    public static void RunCore(Harmony harmony)
    {
        if (harmony == null) return;
        try
        {
            CheckPatched(harmony,
                AccessTools.Method(typeof(RelationsUtility), nameof(RelationsUtility.RomanceEligible)),
                "RelationsUtility.RomanceEligible");
            CheckPatched(harmony,
                AccessTools.Method(typeof(RelationsUtility), nameof(RelationsUtility.RomanceEligiblePair)),
                "RelationsUtility.RomanceEligiblePair");
            CheckPatched(harmony,
                AccessTools.Method(typeof(Pawn_RelationsTracker), nameof(Pawn_RelationsTracker.SecondaryLovinChanceFactor)),
                "Pawn_RelationsTracker.SecondaryLovinChanceFactor");
            CheckPatched(harmony,
                AccessTools.Method(typeof(Pawn_RelationsTracker), nameof(Pawn_RelationsTracker.LovinAgeFactor)),
                "Pawn_RelationsTracker.LovinAgeFactor");
            CheckPatched(harmony,
                AccessTools.Method(typeof(SocialCardUtility), "CanDrawTryRomance", new[] { typeof(Pawn) }),
                "SocialCardUtility.CanDrawTryRomance");
            CheckPatched(harmony,
                AccessTools.Method(typeof(Recipe_ExtractOvum), nameof(Recipe_ExtractOvum.AvailableReport)),
                "Recipe_ExtractOvum.AvailableReport");
            CheckPatched(harmony,
                AccessTools.Method(typeof(Recipe_ImplantIUD), nameof(Recipe_ImplantIUD.AvailableOnNow)),
                "Recipe_ImplantIUD.AvailableOnNow");
            CheckPatched(harmony,
                AccessTools.Method(typeof(RecipeWorker), nameof(RecipeWorker.AvailableReport)),
                "RecipeWorker.AvailableReport");
            CheckPatched(harmony,
                AccessTools.Method(typeof(HumanEmbryo), "CanImplantReport"),
                "HumanEmbryo.CanImplantReport");
            CheckPatched(harmony,
                AccessTools.Method(typeof(Recipe_ImplantEmbryo), nameof(Recipe_ImplantEmbryo.ApplyOnPawn)),
                "Recipe_ImplantEmbryo.ApplyOnPawn");
            CheckPatched(harmony,
                AccessTools.Method(typeof(CompAbilityEffect_WordOfLove), nameof(CompAbilityEffect_WordOfLove.ValidateTarget)),
                "CompAbilityEffect_WordOfLove.ValidateTarget");
            CheckPatched(harmony,
                AccessTools.Method(typeof(LovePartnerRelationUtility), nameof(LovePartnerRelationUtility.LovePartnerRelationGenerationChance)),
                "LovePartnerRelationUtility.LovePartnerRelationGenerationChance");
            CheckPatched(harmony,
                AccessTools.Method(typeof(LovePartnerRelationUtility), nameof(LovePartnerRelationUtility.GetLovinMtbHours)),
                "LovePartnerRelationUtility.GetLovinMtbHours");
            CheckPatched(harmony,
                AccessTools.Method(typeof(Bill), nameof(Bill.PawnAllowedToStartAnew)),
                "Bill.PawnAllowedToStartAnew");
            CheckPatched(harmony,
                AccessTools.Method(typeof(CompRottable), "TickInterval", new[] { typeof(int) }),
                "CompRottable.TickInterval");
            CheckPatched(harmony,
                AccessTools.Method(typeof(GenRecipe), nameof(GenRecipe.MakeRecipeProducts)),
                "GenRecipe.MakeRecipeProducts");
            CheckPatched(harmony,
                AccessTools.PropertyGetter(typeof(CompMilkable), "Active"),
                "CompMilkable.Active");
            CheckPatched(harmony,
                AccessTools.Method(typeof(CompHasGatherableBodyResource), nameof(CompHasGatherableBodyResource.Gathered), new[] { typeof(Pawn) }),
                "CompHasGatherableBodyResource.Gathered");

            CheckPatched(harmony,
                AccessTools.Method(typeof(HediffComp_Lactating), nameof(HediffComp_Lactating.AddedNutritionPerDay)),
                "HediffComp_Lactating.AddedNutritionPerDay");
            CheckPatched(harmony,
                AccessTools.PropertyGetter(typeof(HediffComp_Chargeable), nameof(HediffComp_Chargeable.CanActivate)),
                "HediffComp_Chargeable.CanActivate");
            CheckPatched(harmony,
                AccessTools.Method(typeof(HediffComp_Chargeable), nameof(HediffComp_Chargeable.GreedyConsume)),
                "HediffComp_Chargeable.GreedyConsume");

            CheckPatched(harmony,
                AccessTools.Method(typeof(ChildcareUtility), nameof(ChildcareUtility.FindAutofeedBaby)),
                "ChildcareUtility.FindAutofeedBaby");
            CheckPatched(harmony,
                AccessTools.Method(typeof(ChildcareUtility), nameof(ChildcareUtility.CanFeed)),
                "ChildcareUtility.CanFeed");
            CheckPatched(harmony,
                AccessTools.Method(typeof(ChildcareUtility), nameof(ChildcareUtility.CanSuckle)),
                "ChildcareUtility.CanSuckle");
            CheckPatched(harmony,
                AccessTools.Method(typeof(ChildcareUtility), nameof(ChildcareUtility.SuckleFromLactatingPawn)),
                "ChildcareUtility.SuckleFromLactatingPawn");
            CheckPatched(harmony,
                AccessTools.Method(typeof(ChildcareUtility), nameof(ChildcareUtility.CanMomBreastfeedBabyNow)),
                "ChildcareUtility.CanMomBreastfeedBabyNow");
            CheckPatched(harmony,
                AccessTools.Method(typeof(ChildcareUtility), nameof(ChildcareUtility.Translate)),
                "ChildcareUtility.Translate");
            CheckPatched(harmony,
                AccessTools.Method(typeof(JobDriver_Breastfeed), "Breastfeed"),
                "JobDriver_Breastfeed.Breastfeed");
            CheckPatched(harmony,
                AccessTools.Method(typeof(ITab_Pawn_Feeding), nameof(ITab_Pawn_Feeding.FillTab),
                    new[] { typeof(Pawn), typeof(UnityEngine.Rect), typeof(UnityEngine.Vector2).MakeByRefType(), typeof(UnityEngine.Vector2).MakeByRefType(), typeof(System.Collections.Generic.List<Pawn>) }),
                "ITab_Pawn_Feeding.FillTab");
            CheckPatched(harmony,
                AccessTools.Method(typeof(ITab_Pawn_Feeding), nameof(ITab_Pawn_Feeding.GenerateFloatMenuOption)),
                "ITab_Pawn_Feeding.GenerateFloatMenuOption");
            CheckPatched(harmony,
                AccessTools.Method(typeof(Pawn_MindState), nameof(Pawn_MindState.AutofeedSetting)),
                "Pawn_MindState.AutofeedSetting");
            CheckPatched(harmony,
                AccessTools.Method(typeof(Pawn_MindState), nameof(Pawn_MindState.SetAutofeeder)),
                "Pawn_MindState.SetAutofeeder");
            CheckPatched(harmony,
                AccessTools.Method(typeof(WorkGiver_Breastfeed), nameof(WorkGiver_Breastfeed.PotentialWorkThingsGlobal)),
                "WorkGiver_Breastfeed.PotentialWorkThingsGlobal");

            CheckPatched(harmony,
                AccessTools.Method(typeof(BodyFluid.Lactation.PawnMilkQueryExtensions), nameof(BodyFluid.Lactation.PawnMilkQueryExtensions.MilkAmount)),
                "PawnMilkQueryExtensions.MilkAmount");
            CheckPatched(harmony,
                AccessTools.Method(typeof(BodyFluid.Lactation.PawnMilkQueryExtensions), nameof(BodyFluid.Lactation.PawnMilkQueryExtensions.MilkDef)),
                "PawnMilkQueryExtensions.MilkDef");

            CheckPatched(harmony,
                AccessTools.Method(typeof(Need_Food), nameof(Need_Food.GetTipString)),
                "Need_Food.GetTipString");
            CheckPatched(harmony,
                AccessTools.PropertyGetter(typeof(Need_Food), nameof(Need_Food.PercentageThreshHungry)),
                "Need_Food.PercentageThreshHungry");
            CheckPatched(harmony,
                AccessTools.PropertyGetter(typeof(Need_Food), nameof(Need_Food.PercentageThreshUrgentlyHungry)),
                "Need_Food.PercentageThreshUrgentlyHungry");
            CheckPatched(harmony,
                AccessTools.Method(typeof(FoodUtility), nameof(FoodUtility.WillIngestStackCountOf)),
                "FoodUtility.WillIngestStackCountOf");
            CheckPatched(harmony,
                AccessTools.Method(typeof(Thing), "IngestedCalculateAmounts"),
                "Thing.IngestedCalculateAmounts");
            CheckPatched(harmony,
                AccessTools.Method(typeof(Thing), nameof(Thing.Ingested)),
                "Thing.Ingested");
            CheckPatched(harmony,
                AccessTools.Method(typeof(Hediff_Pregnant), nameof(Hediff_Pregnant.DoBirthSpawn)),
                "Hediff_Pregnant.DoBirthSpawn");
            CheckPatched(harmony,
                AccessTools.Method(typeof(PawnRenderer), "GetDrawParms"),
                "PawnRenderer.GetDrawParms");
            CheckPatched(harmony,
                AccessTools.PropertyGetter(typeof(HediffComp_SexPart), "CompTipStringExtra")
                    ?? AccessTools.Method(typeof(HediffComp_SexPart), "get_CompTipStringExtra"),
                "HediffComp_SexPart.CompTipStringExtra");
            CheckPatched(harmony,
                AccessTools.Method(typeof(HealthCardUtility), nameof(HealthCardUtility.CreateSurgeryBill)),
                "HealthCardUtility.CreateSurgeryBill");
            CheckPatched(harmony,
                AccessTools.Method(typeof(HealthCardUtility), "GenerateSurgeryOption"),
                "HealthCardUtility.GenerateSurgeryOption");
            CheckPatched(harmony,
                AccessTools.Method(typeof(ApparelGraphicRecordGetter), nameof(ApparelGraphicRecordGetter.TryGetGraphicApparel)),
                "ApparelGraphicRecordGetter.TryGetGraphicApparel");
            CheckPatched(harmony,
                AccessTools.Method(typeof(Pawn_ApparelTracker), nameof(Pawn_ApparelTracker.IsLocked)),
                "Pawn_ApparelTracker.IsLocked");
            CheckPatched(harmony,
                AccessTools.Method(typeof(PawnRenderer), "RenderPawnAt"),
                "PawnRenderer.RenderPawnAt");
            CheckPatched(harmony,
                AccessTools.Method(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.StartJob)),
                "Pawn_JobTracker.StartJob");
            CheckPatched(harmony,
                AccessTools.Method(typeof(FoodUtility), nameof(FoodUtility.WillEat),
                    new[] { typeof(Pawn), typeof(Thing), typeof(Pawn), typeof(bool), typeof(bool) }),
                "FoodUtility.WillEat(Thing)");
            CheckPatched(harmony,
                AccessTools.Method(typeof(FoodUtility), nameof(FoodUtility.WillEat),
                    new[] { typeof(Pawn), typeof(ThingDef), typeof(Pawn), typeof(bool), typeof(bool) }),
                "FoodUtility.WillEat(ThingDef)");
            Type compUnlock = AccessTools.TypeByName("rjw.Modules.Bondage.CompUnlockBondageGear")
                ?? AccessTools.TypeByName("rjw.CompUnlockBondageGear");
            MethodInfo compUnlockDoEffect = compUnlock != null
                ? AccessTools.Method(compUnlock, "DoEffect", new[] { typeof(Pawn) })
                : null;
            CheckPatched(harmony, compUnlockDoEffect, "CompUnlockBondageGear.DoEffect");

            if (ModsConfig.BiotechActive)
            {
                CheckPatched(harmony,
                    AccessTools.Method(typeof(MeditationUtility), "PsyfocusGainPerTick"),
                    "MeditationUtility.PsyfocusGainPerTick");
            }

            MethodInfo getRelationsString = AccessTools.Method(typeof(SocialCardUtility), "GetRelationsString");
            CheckMethodExists(getRelationsString, "SocialCardUtility.GetRelationsString", core: true);
            CheckPatched(harmony, getRelationsString, "SocialCardUtility.GetRelationsString");
            Type entryType = AccessTools.Inner(typeof(SocialCardUtility), "CachedSocialTabEntry");
            if (entryType == null
                || AccessTools.Field(entryType, "otherPawn") == null
                || AccessTools.Field(entryType, "relations") == null)
            {
                Log.Warning("[BodyFluid] SocialCardUtility.CachedSocialTabEntry fields otherPawn/relations missing; Chinese kinship labels may not apply.");
            }

            CheckMethodExists(
                AccessTools.Method(typeof(PawnRenderer), "GetDrawParms"),
                "PawnRenderer.GetDrawParms",
                core: true);

            CheckMethodExists(
                AccessTools.Method(typeof(ModsConfig), nameof(ModsConfig.IsActive), new[] { typeof(string) }),
                "ModsConfig.IsActive(string)",
                core: true);

            CheckMethodExists(
                AccessTools.Method(typeof(ThingMaker), nameof(ThingMaker.MakeThing), new[] { typeof(ThingDef), typeof(ThingDef) }),
                "ThingMaker.MakeThing(ThingDef,ThingDef)",
                core: true);
            CheckPatched(harmony,
                AccessTools.Method(typeof(WorkGiver_DoBill), "TryFindBestBillIngredientsInSet"),
                "WorkGiver_DoBill.TryFindBestBillIngredientsInSet");
            CheckPatched(harmony,
                AccessTools.Constructor(typeof(Bill), new[] { typeof(RecipeDef), typeof(Precept_ThingStyle) }),
                "Bill(RecipeDef,Precept_ThingStyle)");
            CheckPatched(harmony,
                AccessTools.Method(typeof(Bill), nameof(Bill.IsFixedOrAllowedIngredient), new[] { typeof(Thing) }),
                "Bill.IsFixedOrAllowedIngredient(Thing)");
            CheckPatched(harmony,
                AccessTools.Method(typeof(Bill), nameof(Bill.IsFixedOrAllowedIngredient), new[] { typeof(ThingDef) }),
                "Bill.IsFixedOrAllowedIngredient(ThingDef)");
            CheckPatched(harmony,
                AccessTools.Method(typeof(CompIngredients), nameof(CompIngredients.PreAbsorbStack)),
                "CompIngredients.PreAbsorbStack");

            WarnOptionalBridge(
                new[] { "RJW.GonadzReloaded" },
                () =>
                {
                    var hormones = AccessTools.TypeByName("Gonadz.ITab_Pawn_Hormones");
                    return AccessTools.Method(hormones, "CalculateEstrogenStatic", new[] { typeof(Pawn) });
                },
                "Gonadz.CalculateEstrogenStatic");

            WarnOptionalBridge(
                new[] { "abscon.privacy.please", "Abscon.Privacy.Please" },
                () =>
                {
                    var t = AccessTools.TypeByName("Privacy_Please.PrivacyUtility");
                    return AccessTools.Method(t, "PrivacyCheckForPawn", new[] { typeof(Pawn), typeof(float) });
                },
                "PrivacyPlease.PrivacyCheckForPawn");

            WarnOptionalBridge(
                new[] { "rjw.quirks" },
                () =>
                {
                    // 现行 rjw-quirks：ThingComp_QuirkTracker.HasQuirk(QuirkDef)
                    var quirkDef = AccessTools.TypeByName("RJWQuirks.QuirkDef");
                    var tracker = AccessTools.TypeByName("RJWQuirks.ThingComp_QuirkTracker");
                    if (quirkDef == null || tracker == null) return null;
                    return AccessTools.Method(tracker, "HasQuirk", new[] { quirkDef });
                },
                "RJW Quirks.ThingComp_QuirkTracker.HasQuirk(QuirkDef)");

            WarnOptionalBridge(
                new[] { "VanillaExpanded.VMemesE", "vanillaexpanded.vmemese" },
                () =>
                {
                    var t = AccessTools.TypeByName("VanillaMemesExpanded.MapComponent_RoyaltyInheritance");
                    if (t == null) return null;
                    var m = AccessTools.Method(t, "CheckFirstBorn", new[] { typeof(Pawn) });
                    if (m == null || m.IsStatic || m.ReturnType != typeof(Pawn)) return null;
                    return m;
                },
                "VME.MapComponent_RoyaltyInheritance.CheckFirstBorn");
        }
        catch (Exception ex)
        {
            Log.Warning($"[BodyFluid] Harmony self-check failed: {ex.Message}");
        }
    }

    /// <summary>RJW 补丁注册后调用。</summary>
    public static void RunRjw(Harmony harmony)
    {
        try
        {
            if (!ModsConfig.IsActive("rim.job.world")) return;
            CheckPatched(harmony,
                AccessTools.Method(typeof(PawnExtensions), nameof(PawnExtensions.GetAgeCategory), new[] { typeof(Pawn) }),
                "PawnExtensions.GetAgeCategory");
            var after = RJWSexAndFertility.FindAftersexMethod();
            var end = RJWSexAndFertility.FindSexEndFallbackMethod();
            if (after == null && end == null)
            {
                Log.Warning("[BodyFluid] RJW sex finish hook missing: SexUtility.Aftersex and JobDriver_SexBaseInitiator.End not found. Post-sex lactation/letdown bridges disabled until RJW API matches.");
            }

            var fert = AccessTools.Method(AccessTools.TypeByName("rjw.PawnCapacityWorker_Fertility"), "CalculateCapacityLevel");
            if (fert == null)
                Log.WarningOnce("[BodyFluid] RJW PawnCapacityWorker_Fertility.CalculateCapacityLevel not found; lactation fertility factor bridge inactive.", 0x524A5746);
        }
        catch (Exception ex)
        {
            Log.Warning($"[BodyFluid] RJW self-check failed: {ex.Message}");
        }
    }

    static void RunMenstruationBridges()
    {
        try
        {
            WarnOptionalBridge(
                new[] { "rjw.menstruation" },
                () =>
                {
                    var util = AccessTools.TypeByName("RJW_Menstruation.MenstruationUtility");
                    return AccessTools.Method(util, "GetFirstMenstruationComp", new[] { typeof(Pawn) });
                },
                "RJW_Menstruation.MenstruationUtility.GetFirstMenstruationComp");

            WarnOptionalBridge(
                new[] { "rjw.menstruation" },
                () =>
                {
                    var utility = AccessTools.TypeByName("RJW_Menstruation.Utility");
                    var menstruUtil = AccessTools.TypeByName("RJW_Menstruation.MenstruationUtility");
                    return AccessTools.Method(utility, "GetBreastComp", new[] { typeof(Pawn) })
                        ?? AccessTools.Method(menstruUtil, "GetBreastComp", new[] { typeof(Pawn) });
                },
                "RJW_Menstruation GetBreastComp");

            WarnOptionalBridge(
                new[] { "rjw.menstruation" },
                () =>
                {
                    var t = AccessTools.TypeByName("RJW_Menstruation.JobDriver_VaginaWashing");
                    return AccessTools.Method(t, "MakeNewToils");
                },
                "JobDriver_VaginaWashing.MakeNewToils");

            WarnOptionalBridge(
                new[] { "rjw.menstruation" },
                () =>
                {
                    var t = AccessTools.TypeByName("RJW_Menstruation.FloatMenuOptionVaginalWashing");
                    return AccessTools.Method(t, "GetSingleOptionFor", new[] { typeof(Pawn), typeof(FloatMenuContext) });
                },
                "FloatMenuOptionVaginalWashing.GetSingleOptionFor");

            WarnOptionalBridge(
                new[] { "eltoro.rjw.menstruation.fluids" },
                () =>
                {
                    var t = AccessTools.TypeByName("RJW_Menstruation_Fluids.Patch_Utility_DrawBreastIcon_MilkLeakOverlay");
                    return AccessTools.Method(t, "MilkFullness", new[] { typeof(Pawn) });
                },
                "Menstruation Fluids MilkFullness");
        }
        catch (Exception ex)
        {
            Log.Warning($"[BodyFluid] Menstruation self-check failed: {ex.Message}");
        }
    }

    static void RunNiceHealthTabBridges()
    {
        try
        {
            string[] nhtPkg = { "Andromeda.NiceHealthTab" };
            WarnOptionalBridge(
                nhtPkg,
                () =>
                {
                    var r = GenTypes.GetTypeInAnyAssembly("NiceHealthTab.DollPartRenderer");
                    var d = GenTypes.GetTypeInAnyAssembly("NiceHealthTab.DollDrawer");
                    return (r != null ? AccessTools.Method(r, "DrawPart") : null)
                        ?? (d != null ? AccessTools.Method(d, "DrawPart") : null);
                },
                "NiceHealthTab DollPartRenderer/DollDrawer.DrawPart");

            WarnOptionalBridge(
                nhtPkg,
                () =>
                {
                    var w = GenTypes.GetTypeInAnyAssembly("NiceHealthTab.DollWidget");
                    return w != null ? AccessTools.Method(w, "DrawOverlay") : null;
                },
                "NiceHealthTab.DollWidget.DrawOverlay");

            WarnOptionalBridge(
                nhtPkg,
                () =>
                {
                    var w = GenTypes.GetTypeInAnyAssembly("NiceHealthTab.DollWidget");
                    return w != null ? AccessTools.Method(w, "get_HoverFilterPart") : null;
                },
                "NiceHealthTab.DollWidget.get_HoverFilterPart");

            WarnOptionalBridge(
                nhtPkg,
                () =>
                {
                    var t = AccessTools.TypeByName("NiceHealthTab.BodyPartIndexesRemapDefaultHuman");
                    return t?.GetMethod("Get", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly, null, new[] { typeof(int) }, null);
                },
                "NiceHealthTab.BodyPartIndexesRemapDefaultHuman.Get(int)");

            if (ModsConfig.IsActive("Andromeda.NiceHealthTab"))
            {
                var cache = AccessTools.TypeByName("NiceHealthTab.HediffCache");
                if (cache == null || AccessTools.Field(cache, "IgnoreHediffs") == null)
                    Log.WarningOnce(
                        "[BodyFluid] Optional mod is active but field missing: NiceHealthTab.HediffCache.IgnoreHediffs. Benign Hediff hiding disabled.",
                        Gen.HashCombineInt("NiceHealthTab.HediffCache.IgnoreHediffs".GetHashCode(), 0x4F505442));
            }
        }
        catch (Exception ex)
        {
            Log.Warning($"[BodyFluid] Nice Health Tab self-check failed: {ex.Message}");
        }
    }

    static void CheckMethodExists(MethodBase method, string label, bool core)
    {
        if (method != null) return;
        if (core)
            Log.Warning($"[BodyFluid] Core API missing: {label}. Related Harmony patches may be inactive after an upstream update.");
        else
            Log.WarningOnce($"[BodyFluid] Optional API missing: {label}.", Gen.HashCombineInt(label.GetHashCode(), 0x53454C46));
    }

    static void CheckPatched(Harmony harmony, MethodBase method, string label)
    {
        if (method == null)
        {
            Log.Warning($"[BodyFluid] Core patch target missing: {label}");
            return;
        }
        var info = Harmony.GetPatchInfo(method);
        if (info == null)
        {
            Log.Warning($"[BodyFluid] Core patch not applied: {label} (no PatchInfo)");
            return;
        }
        bool ours = false;
        foreach (var p in info.Prefixes)
            if (IsOurs(p.owner)) { ours = true; break; }
        if (!ours)
            foreach (var p in info.Postfixes)
                if (IsOurs(p.owner)) { ours = true; break; }
        if (!ours)
            foreach (var p in info.Transpilers)
                if (IsOurs(p.owner)) { ours = true; break; }
        if (!ours)
            Log.Warning($"[BodyFluid] Core patch not applied by this mod: {label}");
    }

    static bool IsOurs(string owner)
    {
        if (string.IsNullOrEmpty(owner)) return false;
        return owner.IndexOf(HarmonyId, StringComparison.OrdinalIgnoreCase) >= 0
            || owner.IndexOf("equalmilking", StringComparison.OrdinalIgnoreCase) >= 0
            || owner.IndexOf("bodyfluid", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    static void WarnOptionalBridge(string[] packageIds, Func<MethodBase> resolve, string label)
    {
        bool active = false;
        foreach (string id in packageIds)
        {
            if (!string.IsNullOrEmpty(id) && ModsConfig.IsActive(id))
            {
                active = true;
                break;
            }
        }
        if (!active) return;
        MethodBase m = null;
        try { m = resolve(); }
        catch { /* ignore */ }
        if (m == null)
            Log.WarningOnce(
                $"[BodyFluid] Optional mod is active but bridge API missing: {label}. Soft bridge disabled until signatures match.",
                Gen.HashCombineInt(label.GetHashCode(), 0x4F505442));
    }

    static readonly bool _auditQueued = TryHookAudit();
    static bool TryHookAudit()
    {
        try { BodyFluid.Lactation.AnatomyRaceAudit.LogHumanlikeBodyCoverage(); }
        catch { /* ignore */ }
        return true;
    }
}

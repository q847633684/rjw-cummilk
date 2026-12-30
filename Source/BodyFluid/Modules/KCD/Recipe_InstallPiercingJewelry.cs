using System.Collections.Generic;
using RimWorld;
using Verse;

namespace BodyFluid.KCD;
    /// <summary>在已有孔上装饰品或按路线穿链；不打新孔。</summary>
    public class Recipe_InstallPiercingJewelry : Recipe_Surgery
    {
        public override IEnumerable<BodyPartRecord> GetPartsToApplyOn(Pawn pawn, RecipeDef recipe)
        {
            var route = recipe.GetModExtension<ChainRouteExtension>();
            if (route != null && route.route != ChainRouteKind.SinglePiercing)
                yield break;

            if (pawn?.health?.hediffSet?.hediffs == null) yield break;
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            HashSet<BodyPartRecord> seen = null;
            for (int i = 0; i < hediffs.Count; i++)
            {
                if (hediffs[i] is not Hediff_Piercing piercing || piercing.Part == null) continue;
                if (!AnyNonChainJewelryFits(pawn, piercing, recipe)) continue;
                seen ??= new HashSet<BodyPartRecord>();
                if (!seen.Add(piercing.Part)) continue;
                yield return piercing.Part;
            }
        }

        public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
        {
            if (thing is not Pawn pawn) return false;

            var route = recipe.GetModExtension<ChainRouteExtension>();
            if (route != null && route.route != ChainRouteKind.SinglePiercing)
                return AnyChainJewelryFitsRoute(pawn, recipe, route.route);

            if (part == null) return false;
            return AnyPiercingOnPartFitsRecipe(pawn, part, recipe);
        }

        public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
        {
            Thing jewelry = JewelryUtility.PickFromIngredients(ingredients, out _);
            ThingDef jewelryDef = jewelry?.def;
            if (jewelryDef == null) return;

            ThingDef stuff = jewelry.Stuff;
            QualityCategory quality = QualityCategory.Normal;
            jewelry.TryGetQuality(out quality);
            Pawn crafter = jewelry.TryGetComp<CompJewelryInstall>()?.crafter;

            var route = recipe.GetModExtension<ChainRouteExtension>();
            if (route != null && route.route != ChainRouteKind.SinglePiercing
                && PiercingJewelryHelper.IsChainJewelry(jewelryDef))
            {
                ApplyChainRoute(pawn, billDoer, jewelryDef, stuff, quality, route.route, crafter);
                return;
            }

            Hediff_Piercing piercing = ResolveInstallTarget(pawn, part, jewelryDef, bill);
            if (piercing == null)
            {
                Refund(pawn, jewelryDef, stuff, quality);
                if (JewelryUtility.WouldBreakUniqueLimit(pawn, jewelryDef))
                {
                    Messages.Message(
                        "BodyFluid.KCD.AlreadyWearsUniqueJewelry".Translate(
                            pawn.LabelShortCap.Named("PAWN"), jewelryDef.label.Named("JEWELRY")),
                        pawn, MessageTypeDefOf.NegativeEvent, historical: false);
                }
                else
                {
                    Messages.Message("BodyFluid.KCD.JewelryInstallRefused".Translate(pawn.LabelShortCap.Named("PAWN")),
                        pawn, MessageTypeDefOf.RejectInput, historical: false);
                }
                return;
            }

            if (pawn.IsPrisoner || pawn.IsSlave)
                Recipe_CosmeticSurgery.RememberForcedPiercing(pawn, billDoer);

            int count = PiercingJewelryHelper.JewelryCountForInstall(jewelryDef, piercing);
            piercing.SetJewelry(jewelryDef, stuff, quality, count, crafter, billDoer);
        }

        void ApplyChainRoute(Pawn pawn, Pawn billDoer, ThingDef jewelryDef, ThingDef stuff, QualityCategory quality,
            ChainRouteKind route, Pawn crafter = null)
        {
            if (!ChainInstallHelper.RouteAvailable(pawn, route, jewelryDef))
            {
                Refund(pawn, jewelryDef, stuff, quality);
                Messages.Message("BodyFluid.KCD.ChainInstallRefused".Translate(pawn.LabelShortCap.Named("PAWN")),
                    pawn, MessageTypeDefOf.RejectInput, historical: false);
                return;
            }

            if (pawn.IsPrisoner || pawn.IsSlave)
                Recipe_CosmeticSurgery.RememberForcedPiercing(pawn, billDoer);

            if (!ChainInstallHelper.TryApplyRoute(pawn, route, jewelryDef, stuff, quality, crafter, billDoer))
                Refund(pawn, jewelryDef, stuff, quality);
        }

        static void Refund(Pawn pawn, ThingDef jewelryDef, ThingDef stuff, QualityCategory quality)
            => JewelryUtility.Spawn(pawn, jewelryDef, stuff, quality, 1);

        internal static bool IsSinglePiercingJewelryRecipe(RecipeDef recipe)
        {
            if (recipe?.Worker is not Recipe_InstallPiercingJewelry) return false;
            var route = recipe.GetModExtension<ChainRouteExtension>();
            return route == null || route.route == ChainRouteKind.SinglePiercing;
        }

        internal static Hediff_Piercing FindPiercingByLoadId(Pawn pawn, int loadId)
        {
            if (pawn?.health?.hediffSet?.hediffs == null || loadId < 0) return null;
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                if (hediffs[i] is Hediff_Piercing piercing && piercing.loadID == loadId)
                    return piercing;
            }
            return null;
        }

        internal static Hediff_Piercing ResolveInstallTarget(Pawn pawn, BodyPartRecord part, ThingDef jewelryDef, Bill bill)
        {
            if (bill is Bill_InstallPiercingJewelry targeted && targeted.PiercingLoadId >= 0)
            {
                Hediff_Piercing piercing = FindPiercingByLoadId(pawn, targeted.PiercingLoadId);
                if (piercing == null || piercing.Part != part) return null;
                return PiercingJewelryHelper.CanInstallOnPiercing(pawn, piercing, jewelryDef) ? piercing : null;
            }

            return FindInstallablePiercingOnPart(pawn, part, jewelryDef);
        }

        internal static Hediff_Piercing FindInstallablePiercingOnPart(Pawn pawn, BodyPartRecord part, ThingDef jewelryDef)
        {
            if (pawn?.health?.hediffSet?.hediffs == null || part == null || jewelryDef == null) return null;
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                if (hediffs[i] is not Hediff_Piercing piercing || piercing.Part != part) continue;
                if (PiercingJewelryHelper.CanInstallOnPiercing(pawn, piercing, jewelryDef))
                    return piercing;
            }
            return null;
        }

        internal static bool BillCanInstallOnPiercing(Pawn pawn, Hediff_Piercing piercing, Bill_Medical bill)
        {
            if (pawn == null || piercing == null || bill?.recipe == null) return false;
            ThingDef[] defs = AllowedJewelryDefs(bill.recipe);
            for (int i = 0; i < defs.Length; i++)
            {
                ThingDef jewelry = defs[i];
                if (PiercingJewelryHelper.IsChainJewelry(jewelry)) continue;
                if (bill.ingredientFilter != null && !bill.ingredientFilter.Allows(jewelry)) continue;
                if (PiercingJewelryHelper.CanInstallOnPiercing(pawn, piercing, jewelry))
                    return true;
            }
            return false;
        }

        internal static void CollectInstallablePiercingsOnPart(Pawn pawn, BodyPartRecord part, ThingDef jewelryDef,
            List<Hediff_Piercing> dest)
        {
            dest.Clear();
            if (pawn?.health?.hediffSet?.hediffs == null || part == null || jewelryDef == null) return;
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                if (hediffs[i] is not Hediff_Piercing piercing || piercing.Part != part) continue;
                if (PiercingJewelryHelper.CanInstallOnPiercing(pawn, piercing, jewelryDef))
                    dest.Add(piercing);
            }
        }

        internal static void CollectRecipeInstallablePiercingsOnPart(Pawn pawn, BodyPartRecord part, RecipeDef recipe,
            List<Hediff_Piercing> dest)
        {
            dest.Clear();
            if (pawn?.health?.hediffSet?.hediffs == null || part == null || recipe == null) return;
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                if (hediffs[i] is not Hediff_Piercing piercing || piercing.Part != part) continue;
                if (AnyNonChainJewelryFits(pawn, piercing, recipe))
                    dest.Add(piercing);
            }
        }

        internal static string HoleOptionLabel(Hediff_Piercing piercing, int ordinal, int total, bool includePart = true)
        {
            if (piercing == null) return "";
            string label = piercing.LabelCap;
            if (includePart && piercing.Part != null)
                label += " (" + piercing.Part.Label + ")";
            if (total > 1)
                label += " #" + ordinal;
            return label;
        }

        internal static string HoleBillLabel(Pawn pawn, Hediff_Piercing piercing)
        {
            if (piercing == null) return "";
            int ordinal = 1;
            int total = 1;
            if (pawn?.health?.hediffSet?.hediffs != null && piercing.Part != null)
            {
                ordinal = 0;
                total = 0;
                List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
                for (int i = 0; i < hediffs.Count; i++)
                {
                    if (hediffs[i] is not Hediff_Piercing other || other.Part != piercing.Part) continue;
                    if (other.def != piercing.def) continue;
                    total++;
                    if (other == piercing || other.loadID == piercing.loadID)
                        ordinal = total;
                }
                if (ordinal <= 0) ordinal = 1;
                if (total <= 0) total = 1;
            }
            return HoleOptionLabel(piercing, ordinal, total, includePart: false);
        }

        static bool AnyPiercingOnPartFitsRecipe(Pawn pawn, BodyPartRecord part, RecipeDef recipe)
        {
            if (pawn?.health?.hediffSet?.hediffs == null || part == null) return false;
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                if (hediffs[i] is not Hediff_Piercing piercing || piercing.Part != part) continue;
                if (AnyNonChainJewelryFits(pawn, piercing, recipe)) return true;
            }
            return false;
        }

        static readonly Dictionary<RecipeDef, ThingDef[]> jewelryByRecipe = new();

        static ThingDef[] AllowedJewelryDefs(RecipeDef recipe)
        {
            if (recipe == null) return System.Array.Empty<ThingDef>();
            if (jewelryByRecipe.TryGetValue(recipe, out ThingDef[] cached)) return cached;

            var list = new List<ThingDef>();
            if (recipe.fixedIngredientFilter != null)
            {
                List<ThingDef> all = DefDatabase<ThingDef>.AllDefsListForReading;
                for (int i = 0; i < all.Count; i++)
                {
                    ThingDef def = all[i];
                    if (!def.HasModExtension<JewelryExtension>()) continue;
                    if (!recipe.fixedIngredientFilter.Allows(def)) continue;
                    list.Add(def);
                }
            }

            ThingDef[] arr = list.ToArray();
            if (arr.Length > 0) jewelryByRecipe[recipe] = arr;
            return arr;
        }

        static bool AnyNonChainJewelryFits(Pawn pawn, Hediff_Piercing piercing, RecipeDef recipe)
        {
            ThingDef[] defs = AllowedJewelryDefs(recipe);
            for (int i = 0; i < defs.Length; i++)
            {
                ThingDef jewelry = defs[i];
                if (PiercingJewelryHelper.IsChainJewelry(jewelry)) continue;
                if (PiercingJewelryHelper.CanInstallOnPiercing(pawn, piercing, jewelry)) return true;
            }
            return false;
        }

        static bool AnyChainJewelryFitsRoute(Pawn pawn, RecipeDef recipe, ChainRouteKind route)
        {
            ThingDef[] defs = AllowedJewelryDefs(recipe);
            for (int i = 0; i < defs.Length; i++)
            {
                ThingDef jewelry = defs[i];
                if (!PiercingJewelryHelper.IsChainJewelry(jewelry)) continue;
                if (ChainInstallHelper.RouteAvailable(pawn, route, jewelry)) return true;
            }
            return false;
        }
    }

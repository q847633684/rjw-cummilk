using System.Collections.Generic;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace KCDsPiercings
{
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
            for (int i = 0; i < hediffs.Count; i++)
            {
                if (hediffs[i] is not Hediff_Piercing piercing || piercing.Part == null) continue;
                ThingDef jewelry = ExpectedJewelryDef(recipe);
                if (jewelry == null) continue;
                if (PiercingJewelryHelper.IsChainJewelry(jewelry)) continue;
                if (!PiercingJewelryHelper.CanInstallOnPiercing(pawn, piercing, jewelry)) continue;
                yield return piercing.Part;
            }
        }

        public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
        {
            if (!(thing is Pawn pawn) || !pawn.IsAdult()) return false;

            var route = recipe.GetModExtension<ChainRouteExtension>();
            if (route != null && route.route != ChainRouteKind.SinglePiercing)
            {
                ThingDef chain = ExpectedJewelryDef(recipe);
                return chain != null && ChainInstallHelper.RouteAvailable(pawn, route.route, chain);
            }

            if (part == null) return false;
            Hediff_Piercing piercing = FindPiercingOnPart(pawn, part);
            ThingDef jewelry = ExpectedJewelryDef(recipe);
            return piercing != null
                   && jewelry != null
                   && !PiercingJewelryHelper.IsChainJewelry(jewelry)
                   && PiercingJewelryHelper.CanInstallOnPiercing(pawn, piercing, jewelry);
        }

        public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
        {
            Thing jewelry = JewelryUtility.PickFromIngredients(ingredients, out _);
            ThingDef jewelryDef = jewelry?.def;
            if (jewelryDef == null) return;

            ThingDef stuff = jewelry.Stuff;
            QualityCategory quality = QualityCategory.Normal;
            jewelry.TryGetQuality(out quality);

            var route = recipe.GetModExtension<ChainRouteExtension>();
            if (route != null && route.route != ChainRouteKind.SinglePiercing
                && PiercingJewelryHelper.IsChainJewelry(jewelryDef))
            {
                ApplyChainRoute(pawn, billDoer, jewelryDef, stuff, quality, route.route);
                return;
            }

            Hediff_Piercing piercing = FindPiercingOnPart(pawn, part);
            if (piercing == null)
            {
                Refund(pawn, jewelryDef, stuff, quality);
                return;
            }

            if (!PiercingJewelryHelper.CanInstallOnPiercing(pawn, piercing, jewelryDef))
            {
                Refund(pawn, jewelryDef, stuff, quality);
                Messages.Message("KCD_JewelryInstallRefused".Translate(pawn.LabelShortCap.Named("PAWN")),
                    pawn, MessageTypeDefOf.RejectInput, historical: false);
                return;
            }

            if (JewelryUtility.WouldBreakUniqueLimit(pawn, jewelryDef))
            {
                Refund(pawn, jewelryDef, stuff, quality);
                Messages.Message(
                    "KCD_AlreadyWearsUniqueJewelry".Translate(
                        pawn.LabelShortCap.Named("PAWN"), jewelryDef.label.Named("JEWELRY")),
                    pawn, MessageTypeDefOf.NegativeEvent, historical: false);
                return;
            }

            if (pawn.IsPrisoner || pawn.IsSlave)
                Recipe_CosmeticSurgery.RememberForcedPiercing(pawn, billDoer);

            int count = PiercingJewelryHelper.JewelryCountForInstall(jewelryDef, piercing);
            piercing.SetJewelry(jewelryDef, stuff, quality, count);
        }

        void ApplyChainRoute(Pawn pawn, Pawn billDoer, ThingDef jewelryDef, ThingDef stuff, QualityCategory quality,
            ChainRouteKind route)
        {
            if (!ChainInstallHelper.RouteAvailable(pawn, route, jewelryDef))
            {
                Refund(pawn, jewelryDef, stuff, quality);
                Messages.Message("KCD_ChainInstallRefused".Translate(pawn.LabelShortCap.Named("PAWN")),
                    pawn, MessageTypeDefOf.RejectInput, historical: false);
                return;
            }

            if (pawn.IsPrisoner || pawn.IsSlave)
                Recipe_CosmeticSurgery.RememberForcedPiercing(pawn, billDoer);

            if (!ChainInstallHelper.TryApplyRoute(pawn, route, jewelryDef, stuff, quality))
                Refund(pawn, jewelryDef, stuff, quality);
        }

        static void Refund(Pawn pawn, ThingDef jewelryDef, ThingDef stuff, QualityCategory quality)
            => JewelryUtility.Spawn(pawn, jewelryDef, stuff, quality, 1);

        static Hediff_Piercing FindPiercingOnPart(Pawn pawn, BodyPartRecord part)
        {
            if (pawn?.health?.hediffSet?.hediffs == null || part == null) return null;
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = hediffs.Count - 1; i >= 0; i--)
            {
                if (hediffs[i] is Hediff_Piercing piercing && piercing.Part == part)
                    return piercing;
            }
            return null;
        }

        internal static ThingDef ExpectedJewelryDef(RecipeDef recipe)
        {
            if (recipe?.fixedIngredientFilter == null) return null;
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (!def.HasModExtension<JewelryExtension>()) continue;
                if (recipe.fixedIngredientFilter.Allows(def)) return def;
            }
            return DefDatabase<ThingDef>.GetNamedSilentFail("KCD_Jewelry_Chain");
        }
    }
}
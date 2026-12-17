using System.Collections.Generic;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace KCDsPiercings
{
    /// <summary>
    /// 在已有穿孔上挂链（不新开孔）。乳头：一条链跨双侧（jewelryCount=2）。
    /// </summary>
    public class Recipe_InstallPiercingJewelry : Recipe_Surgery
    {
        public override IEnumerable<BodyPartRecord> GetPartsToApplyOn(Pawn pawn, RecipeDef recipe)
        {
            if (pawn?.health?.hediffSet?.hediffs == null) yield break;
            ThingDef chain = RecipeIngredientJewelryDef(recipe);
            if (chain == null) yield break;

            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                if (hediffs[i] is not Hediff_Piercing piercing || piercing.Part == null) continue;
                if (!PiercingJewelryHelper.CanInstallOnPiercing(pawn, piercing, chain)) continue;
                yield return piercing.Part;
            }
        }

        public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
        {
            if (!(thing is Pawn pawn) || !pawn.IsAdult()) return false;
            if (part == null) return false;
            Hediff_Piercing piercing = FindPiercingOnPart(pawn, part);
            ThingDef chain = RecipeIngredientJewelryDef(recipe);
            return piercing != null && PiercingJewelryHelper.CanInstallOnPiercing(pawn, piercing, chain);
        }

        public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
        {
            Hediff_Piercing piercing = FindPiercingOnPart(pawn, part);
            Thing jewelry = JewelryUtility.PickFromIngredients(ingredients, out _);
            ThingDef jewelryDef = jewelry?.def;
            if (piercing == null || jewelryDef == null)
            {
                return;
            }

            ThingDef stuff = jewelry.Stuff;
            QualityCategory quality = QualityCategory.Normal;
            jewelry.TryGetQuality(out quality);

            if (!PiercingJewelryHelper.CanInstallOnPiercing(pawn, piercing, jewelryDef))
            {
                JewelryUtility.Spawn(pawn, jewelryDef, stuff, quality, 1);
                Messages.Message(
                    "KCD_ChainInstallRefused".Translate(pawn.LabelShortCap.Named("PAWN")),
                    pawn,
                    MessageTypeDefOf.RejectInput,
                    historical: false);
                return;
            }

            if (JewelryUtility.WouldBreakUniqueLimit(pawn, jewelryDef))
            {
                JewelryUtility.Spawn(pawn, jewelryDef, stuff, quality, 1);
                Messages.Message(
                    "KCD_AlreadyWearsUniqueJewelry".Translate(
                        pawn.LabelShortCap.Named("PAWN"),
                        jewelryDef.label.Named("JEWELRY")),
                    pawn,
                    MessageTypeDefOf.NegativeEvent,
                    historical: false);
                return;
            }

            if (pawn.IsPrisoner || pawn.IsSlave)
            {
                Recipe_CosmeticSurgery.RememberForcedPiercing(pawn, billDoer);
            }

            int installCount = PiercingJewelryHelper.JewelryCountForInstall(jewelryDef, piercing.def);
            piercing.SetJewelry(jewelryDef, stuff, quality, installCount);
        }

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

        static ThingDef RecipeIngredientJewelryDef(RecipeDef recipe)
            => DefDatabase<ThingDef>.GetNamedSilentFail("KCD_Jewelry_Chain");
    }
}
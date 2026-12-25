using System.Collections.Generic;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace KCDsPiercings;
    /// <summary>
    /// Taking a piercing back out, and handing the jewelry back with it.
    ///
    /// Jewelry is a crafted good now rather than five steel off the pile, so a routine removal
    /// quietly destroying a legendary gold dangle would read as a bug. A botched removal still
    /// destroys it — that's the cost of a clumsy surgeon, and it keeps skill load-bearing at both
    /// ends of a piercing's life.
    /// </summary>
    public class Recipe_CosmeticRemoval : Recipe_RemoveHediff
    {
        public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
        {
            if (!base.AvailableOnNow(thing, part))
            {
                return false;
            }

            return thing is Pawn pawn && pawn.IsAdult();
        }

        public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
        {
            Hediff target = FindTarget(pawn, part);
            var piercing = target as Hediff_Piercing;

            ThingDef jewelryDef = null;
            ThingDef stuff = null;
            QualityCategory quality = QualityCategory.Normal;
            int count = 0;

            if (piercing != null && piercing.HasJewelry && !BodyModExtension.IsBotched(piercing.def))
            {
                jewelryDef = piercing.jewelryDef;
                stuff = piercing.jewelryStuff;
                quality = piercing.jewelryQuality;
                count = Mathf.Max(1, piercing.jewelryCount);
            }

            // 仅取下饰品：孔道保留（足够久佩戴后不再自行闭合）。
            if (piercing != null && jewelryDef != null)
            {
                piercing.ClearJewelryKeepHole();
                JewelryUtility.Spawn(pawn, jewelryDef, stuff, quality, count);
                return;
            }

            base.ApplyOnPawn(pawn, part, billDoer, ingredients, bill);

            if (jewelryDef == null || target == null || StillPresent(pawn, target))
                return;

            JewelryUtility.Spawn(pawn, jewelryDef, stuff, quality, count);
        }

        private Hediff FindTarget(Pawn pawn, BodyPartRecord part)
        {
            List<Hediff> hediffs = pawn?.health?.hediffSet?.hediffs;
            if (hediffs == null || recipe.removesHediff == null)
            {
                return null;
            }

            Hediff fallback = null;
            foreach (Hediff hediff in hediffs)
            {
                if (hediff.def != recipe.removesHediff) continue;
                if (part != null && hediff.Part == part)
                    return hediff;
                if (fallback == null)
                    fallback = hediff;
            }

            return part == null ? fallback : null;
        }

        private static bool StillPresent(Pawn pawn, Hediff hediff)
        {
            List<Hediff> hediffs = pawn?.health?.hediffSet?.hediffs;
            return hediffs != null && hediffs.Contains(hediff);
        }

    }

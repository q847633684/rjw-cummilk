using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using RimWorld;
using Verse;

namespace KCDsPiercings
{
    /// <summary>
    /// Adds the jewelry in a pawn's clean piercings to its market value, the way vanilla adds an
    /// installed bionic's item value. Botched piercings add nothing, since their jewelry can't be
    /// recovered. Vanilla adds this offset after the health factor, so pain doesn't discount it.
    /// </summary>
    [HarmonyPatch(typeof(PriceUtility), nameof(PriceUtility.PawnQualityPriceOffset))]
    public static class PawnPricePatch
    {
        public static void Postfix(Pawn pawn, StringBuilder explanation, ref float __result)
        {
            List<Hediff> hediffs = pawn?.health?.hediffSet?.hediffs;
            if (hediffs == null)
            {
                return;
            }

            foreach (Hediff hediff in hediffs)
            {
                if (!(hediff is Hediff_Piercing piercing)
                    || !piercing.HasJewelry
                    || piercing.jewelryDef == null
                    || BodyModExtension.IsBotched(piercing.def))
                {
                    continue;
                }

                StatRequest jewelry =
                    StatRequest.For(piercing.jewelryDef, piercing.jewelryStuff, piercing.jewelryQuality);
                float value = StatDefOf.MarketValue.Worker.GetValue(jewelry) * piercing.jewelryCount;

                __result += value;
                explanation?.AppendLine(piercing.LabelBaseCap + ": " + value.ToStringMoneyOffset());
            }
        }
    }
}

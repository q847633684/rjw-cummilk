using Cumpilation.Common;
using rjw;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse;

namespace Cumpilation.Cumflation
{
    public class StuffingUtility
    {

        /// <summary>
        /// Manages Stuffing by adding and increasing the relevant Hediff, checked for each Genital.
        /// If the pawn is already "fully stuffed", old liquids get pushed out by reducing their severity.
        /// See the bottom of `StuffingUtility` for examples on the Behaviour.
        /// 
        /// Also does the check IF a pawn should be stuffed.
        /// </summary>
        /// <param name="inflator">Donor of the fluid</param>
        /// <param name="inflated">Receiver of the fluid</param>
        /// <param name="props">Sexprops, always useful.</param>
        public static void StuffPawn(Pawn inflator, Pawn inflated, SexProps props)
        {
            if (inflated == null || inflator == null || props == null) return;
            if (props.usedCondom) return;
            if (!IsSexTypeThatCanCumstuff(props)) return;


            if (!CanBeStuffed(inflated)) return;

            //TODO: can we add a check/filter for the involved genitals? 
            var inflatorGenitals =
                FluidUtility.GetGenitalsWithFluids(inflator)
                .Where(genital => CanStuff(genital));

            // Due to logic, we have to go over one genital after the other. 
            foreach (ISexPartHediff genital in inflatorGenitals)
            {
                if (inflated.IsAnimal() && !CanStuffAnimals(genital.GetPartComp().Fluid)) continue; 

                ModLog.Debug($"Stuffing {inflated} with {inflator}s {genital}, adding {genital.GetPartComp().Fluid}");
                float necessaryAmount = FluidAmountRequiredToStuffPawn(inflated, genital.GetPartComp().Fluid);
                float incomingSeverity = DetermineStuffingSeverity(inflated, genital.GetPartComp().FluidAmount, genital.GetPartComp().Fluid);

                float accumulatedExistingSeverity = SumUpAllStuffingSeverities(inflated);
                float overflow = accumulatedExistingSeverity + incomingSeverity - GetMaximumCombinedStuffingSeverity(inflated);

                if (overflow > 0)
                    ModLog.Debug($"Adding {incomingSeverity} to {accumulatedExistingSeverity} in {inflated}, overflow {overflow}");
                else
                    ModLog.Debug($"Adding {incomingSeverity} to {accumulatedExistingSeverity} in {inflated} (no overflow)");

                if (incomingSeverity > 0)
                {
                    Hediff stuffedHediff = GetOrCreateStuffHediff(inflated, genital.GetPartComp().Fluid);
                    // 同种流体也参与上限：先加再按总量 clamp（复审 S1）
                    stuffedHediff.Severity = Math.Min(1.0f, stuffedHediff.Severity + Math.Min(1.0f, incomingSeverity));
                    ModLog.Debug($"Added or increased severity of {stuffedHediff} to Severity {stuffedHediff.Severity}");

                    if (overflow > 0)
                    {
                        var others = GetAllSharedSeverityHediffsInPawn(inflated)
                            .Where(h => h != null && h.def != stuffedHediff.def)
                            .ToList();
                        int otherCount = others.Count;
                        if (otherCount > 0)
                        {
                            float reduction = overflow / otherCount;
                            foreach (Hediff sharedSeverityHediff in others)
                            {
                                ModLog.Debug($"Overflow {overflow}: reducing {sharedSeverityHediff} by {reduction}");
                                sharedSeverityHediff.Severity = Math.Max(0f, sharedSeverityHediff.Severity - reduction);
                            }
                        }
                        // 若仍超上限，压同种 hediff
                        float maxCombined = GetMaximumCombinedStuffingSeverity(inflated);
                        float after = SumUpAllStuffingSeverities(inflated);
                        if (after > maxCombined)
                            stuffedHediff.Severity = Math.Max(0f, stuffedHediff.Severity - (after - maxCombined));
                    }
                    FluidUtility.StoreFluidSource(stuffedHediff, inflator, genital.GetPartComp().Fluid, genital.GetPartComp().FluidAmount);

                    // TODO: add thoughts ... 
                    // TODO: something fancier for the Overflow?
                }
            }
        }

        /// <summary>
        /// Modding - Hook. 
        /// Default: All Pawns can be Stuffed.
        /// </summary>
        /// <param name="pawn">The pawn that might be stuffed.</param>
        /// <returns>True, unless patched.</returns>
        public static bool CanBeStuffed(Pawn pawn)
        {
            if (pawn == null) return false;
            return true;
        }

        public static bool CanStuffAnimals(SexFluidDef fluid)
        {
            var stuffDef = DefDatabase<StuffingDef>.AllDefs.FirstOrDefault(stuffingDef => stuffingDef.fluid == fluid);
            return stuffDef != null ? stuffDef.canStuffAnimals : false;
        }

        public static IEnumerable<Hediff> GetAllSharedSeverityHediffsInPawn(Pawn pawn)
        {
            return pawn.health
                .hediffSet.hediffs.Where(
                hediff => hediff.TryGetComp<HediffComp_SharedSeverityPerDay>() != null);
        }

        public static float SumUpAllStuffingSeverities(Pawn pawn) => GetAllSharedSeverityHediffsInPawn(pawn).Sum(hediff => hediff.Severity);

        /// <summary>
        /// Mod-Hook, no initial behaviour planned. 
        /// Default: All pawns can have 1 total stuffing severity. 
        /// </summary>
        /// <param name="pawn">The pawn that might be stuffed</param>
        /// <returns>1.0 as default</returns>
        public static float GetMaximumCombinedStuffingSeverity(Pawn pawn)
        {
            return 1.0f;
        }

        /// <summary>
        /// Gets (or creates) a Stuffing Hediff for the `inflated`-pawn, 
        /// located in the Genitals BodyPart. 
        /// The severity is set later in case of a new creation.
        /// </summary>
        /// <param name="inflated"></param>
        /// <returns>A Stuffed Hediff of the inflated pawn.</returns>
        public static Hediff GetOrCreateStuffHediff(Pawn inflated, SexFluidDef fluid)
        {
            BodyPartRecord bodyPartRecord = Genital_Helper.get_stomachBPR(inflated);
            StuffingDef stuffDef = DefDatabase<StuffingDef>.AllDefs.FirstOrDefault(stuffingDef => stuffingDef.fluid == fluid);
            if (stuffDef == null)
            {
                ModLog.Warning($"Tried to stuff {inflated} with {fluid}, but did not find a StuffingDef for it");
                return null;
            }

            Hediff stuffingHediff = inflated.health.hediffSet.GetFirstHediffOfDef(stuffDef.resultingStuffedHediff);
            if (stuffingHediff == null)
            {
                stuffingHediff = HediffMaker.MakeHediff(stuffDef.resultingStuffedHediff, inflated, bodyPartRecord);
                stuffingHediff.Severity = 0;
                inflated.health.AddHediff(stuffingHediff, bodyPartRecord);
            }
            return stuffingHediff;
        }


        public static bool IsSexTypeThatCanCumstuff(SexProps props)
        {
            return props.sexType == xxx.rjwSextype.Anal
                || props.sexType == xxx.rjwSextype.DoublePenetration
                || props.sexType == xxx.rjwSextype.Oral
                || props.sexType == xxx.rjwSextype.Cunnilingus
                || props.sexType == xxx.rjwSextype.Fellatio
                || props.sexType == xxx.rjwSextype.Sixtynine;
        }

        /// <summary>
        /// Calculates the resulting severity for a given pawn.
        /// Will return a float bigger than 0.0, potentially bigger than 1.0;
        /// There is no limit at 1 because this method is also used for the overflow. 
        /// </summary>
        /// <param name="pawn">The pawn that will be checked for - bodysize is important.</param>
        /// <param name="fluidAmount">The amount of incoming fluid</param>
        /// <param name="def">The incoming fluid</param>
        /// <returns>The severity of a stuffing-hediff given bodysize and fluid-amount.</returns>
        public static float DetermineStuffingSeverity(Pawn pawn, float fluidAmount, SexFluidDef def)
        {
            if (pawn == null || fluidAmount <= 0) return 0;

            float requiredAmount = FluidAmountRequiredToStuffPawn(pawn, def);

            if (requiredAmount <= 0)
            {
                ModLog.Warning($"Received a impossible Value for Required-Cumstuffing-Amount - 0.0 for stuffing {pawn} with {def}");
                return 0;
            }

            return fluidAmount / requiredAmount;
        }

        public static float FluidAmountRequiredToStuffPawn(Pawn pawn, SexFluidDef fluid)
        {
            StuffingDef sDef = DefDatabase<StuffingDef>.AllDefs.FirstOrDefault(stuffingDef => stuffingDef.fluid == fluid);
            if (pawn != null)
                return sDef.amountOfFluidForFullStuffing * pawn.BodySize * Settings.GlobalStuffingModifier;

            return sDef.amountOfFluidForFullStuffing * Settings.GlobalStuffingModifier;
        }
        public static bool CanStuff(ISexPartHediff part)
        {
            return part.Def.genitalTags.Contains(GenitalTag.CanPenetrate) && CanStuff(part.GetPartComp().Fluid);
        }
        public static bool CanStuff(SexFluidDef def) => DefDatabase<StuffingDef>.AllDefs.Any(stuffingDef => stuffingDef.fluid == def);

        // Math Example 1 for Cumstuffing: Pawn has 0.6 Stuffing for Cum, then 1.2 InsectSpunk -> total 1.8, 0.8 overflow; pawn ends with 1.0 InsectSpunk.
        // Math Example 2: 0.4 ChocciCum + 0.4 InsectSpunk + 0.4 Cum = 1.2, 0.2 overflow; overflow evenly subtracted -> 0.3, 0.3, 0.4.
    }
}

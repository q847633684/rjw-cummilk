using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RDFGenes
{
    /// <summary>
    /// RDF synthetic energy buffer. The need itself has no passive fall rate: natural food
    /// consumption is redirected into this buffer by the Need_Food patch below so all normal
    /// hunger-rate modifiers remain authoritative.
    /// </summary>
    public class Need_RDFEnergy : Need
    {
        public Need_RDFEnergy(Pawn pawn) : base(pawn) { }

        public override void SetInitialLevel()
        {
            CurLevel = MaxLevel;
        }

        public override void NeedInterval()
        {
            // Deliberately empty. Energy is spent when ordinary Food would have fallen and is
            // restored only by an RDF-compatible charging job. Reaching zero has no penalty.
        }
    }

    public static class RDFChargingUtility
    {
        public const int NormalFullChargeTicks = 5000; // 2 in-game hours
        public const int FastFullChargeTicks = 2500;   // 1 in-game hour

        public static Need_RDFEnergy EnergyNeed(Pawn pawn)
        {
            return pawn != null && pawn.needs != null ? pawn.needs.TryGetNeed<Need_RDFEnergy>() : null;
        }

        public static bool CanPawnCharge(Pawn pawn)
        {
            return pawn != null &&
                   RDFRoboticsHeritageUtility.HasBatteryInterface(pawn) &&
                   (RDFRoboticsHeritageUtility.HasChargingPort(pawn) || RDFRoboticsHeritageUtility.HasNeuralComputingPort(pawn));
        }

        public static bool UsesFastPort(Pawn pawn)
        {
            return pawn != null && RDFRoboticsHeritageUtility.HasNeuralComputingPort(pawn);
        }

        public static float ChargePerTick(Pawn pawn)
        {
            return UsesFastPort(pawn) ? 1f / FastFullChargeTicks : 1f / NormalFullChargeTicks;
        }

        /// <summary>
        /// Compatibility is capability/type based rather than a DefName allow-list. Vanilla
        /// Building_MechCharger and subclasses work automatically. For modded stations, common
        /// standard mech-charging component/type names are recognized as a fallback bridge.
        /// </summary>
        public static bool IsCompatibleMechCharger(Thing thing)
        {
            if (thing == null) return false;
            if (thing is Building_MechCharger) return true;

            Type type = thing.GetType();
            while (type != null)
            {
                string fullName = type.FullName ?? type.Name ?? string.Empty;
                if (LooksLikeStandardChargingType(fullName)) return true;
                type = type.BaseType;
            }

            ThingWithComps withComps = thing as ThingWithComps;
            if (withComps != null && withComps.AllComps != null)
            {
                for (int i = 0; i < withComps.AllComps.Count; i++)
                {
                    ThingComp comp = withComps.AllComps[i];
                    if (comp == null) continue;
                    Type compType = comp.GetType();
                    string fullName = compType.FullName ?? compType.Name ?? string.Empty;
                    if (LooksLikeStandardChargingType(fullName)) return true;
                }
            }
            return false;
        }

        private static bool LooksLikeStandardChargingType(string typeName)
        {
            if (string.IsNullOrEmpty(typeName)) return false;
            return typeName.IndexOf("MechCharger", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("MechCharging", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("MachineChargingStation", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool ChargerHasPower(Thing thing)
        {
            ThingWithComps withComps = thing as ThingWithComps;
            if (withComps == null) return true;
            CompPowerTrader power = withComps.TryGetComp<CompPowerTrader>();
            return power == null || power.PowerOn;
        }

        private static readonly MethodInfo NeedIsFrozenGetter = AccessTools.PropertyGetter(typeof(Need), "IsFrozen");

        /// <summary>
        /// RimWorld 1.6 exposes Need.IsFrozen with a non-public getter. Access it through
        /// reflection so EasyCompile does not attempt an illegal direct C# access. If the
        /// property ever disappears, fail open and allow normal food/energy processing.
        /// </summary>
        public static bool IsNeedFrozen(Need need)
        {
            if (need == null || NeedIsFrozenGetter == null) return false;
            try
            {
                object value = NeedIsFrozenGetter.Invoke(need, null);
                return value is bool && (bool)value;
            }
            catch
            {
                return false;
            }
        }
    }

    /// <summary>
    /// RimWorld 1.6 native right-click provider. It exposes charging on any compatible standard
    /// mech charger while keeping vanilla/modded charger DefNames out of RDF's code.
    /// </summary>
    public class FloatMenuOptionProvider_RDFChargeAtMechStation : FloatMenuOptionProvider
    {
        protected override bool Drafted
        {
            get { return true; }
        }

        protected override bool Undrafted
        {
            get { return true; }
        }

        protected override bool Multiselect
        {
            get { return false; }
        }

        protected override FloatMenuOption GetSingleOptionFor(Thing clickedThing, FloatMenuContext context)
        {
            Pawn pawn = context.FirstSelectedPawn;
            if (pawn == null || clickedThing == null || !RDFChargingUtility.IsCompatibleMechCharger(clickedThing)) return null;
            if (!RDFChargingUtility.CanPawnCharge(pawn)) return null;

            Need_RDFEnergy energy = RDFChargingUtility.EnergyNeed(pawn);
            if (energy == null) return null;
            if (energy.CurLevelPercentage >= 0.999f)
                return new FloatMenuOption("RDF_CannotChargeFull".Translate(), null);
            if (!RDFChargingUtility.ChargerHasPower(clickedThing))
                return new FloatMenuOption("RDF_CannotChargeNoPower".Translate(clickedThing.LabelShort), null);
            if (!pawn.CanReach(clickedThing, PathEndMode.InteractionCell, Danger.Deadly))
                return new FloatMenuOption("RDF_CannotChargeNoPath".Translate(), null);

            JobDef jobDef = DefDatabase<JobDef>.GetNamedSilentFail("RDF_ChargeAtMechStation");
            if (jobDef == null) return null;

            string label = RDFChargingUtility.UsesFastPort(pawn)
                ? "RDF_ChargeAtMechStationFast".Translate(clickedThing.LabelShort)
                : "RDF_ChargeAtMechStation".Translate(clickedThing.LabelShort);

            return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(label, delegate
            {
                Job job = JobMaker.MakeJob(jobDef, clickedThing);
                pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc, false);
            }), pawn, clickedThing);
        }
    }

    public class JobDriver_RDFChargeAtMechStation : JobDriver
    {
        private const TargetIndex ChargerIndex = TargetIndex.A;

        private Thing Charger
        {
            get { return job.GetTarget(ChargerIndex).Thing; }
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            Thing charger = Charger;
            return charger != null && pawn.Reserve(charger, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            yield return Toils_Goto.GotoThing(ChargerIndex, PathEndMode.InteractionCell);

            Toil charge = ToilMaker.MakeToil("RDFChargeAtMechStation");
            charge.defaultCompleteMode = ToilCompleteMode.Never;
            charge.tickAction = delegate
            {
                Thing charger = Charger;
                if (charger == null || charger.Destroyed || !charger.Spawned ||
                    !RDFChargingUtility.IsCompatibleMechCharger(charger) ||
                    !RDFChargingUtility.ChargerHasPower(charger) ||
                    !RDFChargingUtility.CanPawnCharge(pawn))
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }

                Need_RDFEnergy energy = RDFChargingUtility.EnergyNeed(pawn);
                if (energy == null)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }

                if (energy.CurLevelPercentage >= 0.9999f)
                {
                    energy.CurLevel = energy.MaxLevel;
                    EndJobWith(JobCondition.Succeeded);
                    return;
                }

                energy.CurLevel = Math.Min(energy.MaxLevel, energy.CurLevel + energy.MaxLevel * RDFChargingUtility.ChargePerTick(pawn));
                pawn.rotationTracker.FaceCell(charger.Position);
            };
            yield return charge;
        }
    }

    [StaticConstructorOnStartup]
    public static class RDFBatteryHarmonyInit
    {
        private const int NeedIntervalTicks = 150;

        static RDFBatteryHarmonyInit()
        {
            MethodInfo foodInterval = AccessTools.Method(typeof(Need_Food), "NeedInterval");
            MethodInfo prefix = AccessTools.Method(typeof(RDFBatteryHarmonyInit), "NeedFoodIntervalPrefix");
            if (foodInterval != null && prefix != null)
            {
                new Harmony("RDF.RubberDollFactory.Genes.RoboticsHeritage.Battery").Patch(foodInterval, prefix: new HarmonyMethod(prefix));
            }
        }

        /// <summary>
        /// While Energy remains, spend the exact normalized amount that the pawn's Food need
        /// would have spent this interval and suppress the Food interval. Food resumes normally
        /// on the following interval after Energy reaches zero. No shutdown or zero-energy debuff.
        /// </summary>
        public static bool NeedFoodIntervalPrefix(Need_Food __instance, Pawn ___pawn)
        {
            Pawn pawn = ___pawn;
            if (pawn == null || !RDFRoboticsHeritageUtility.HasBatteryInterface(pawn)) return true;

            Need_RDFEnergy energy = RDFChargingUtility.EnergyNeed(pawn);
            if (energy == null || energy.CurLevel <= 0f) return true;
            if (RDFChargingUtility.IsNeedFrozen(__instance)) return false;

            float maxFood = Math.Max(0.0001f, __instance.MaxLevel);
            float normalizedDrain = Math.Max(0f, __instance.FoodFallPerTick * NeedIntervalTicks / maxFood);
            energy.CurLevel = Math.Max(0f, energy.CurLevel - energy.MaxLevel * normalizedDrain);
            return false;
        }
    }
}

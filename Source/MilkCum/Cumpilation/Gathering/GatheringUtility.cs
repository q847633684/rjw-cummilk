using RimWorld;
using rjw;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Verse;
using Cumpilation.Common;
using rjw.Modules.Shared.Logs;
using Verse.AI;
using MilkCum.Milk.Comps;

namespace Cumpilation.Gathering
{
    public class GatheringUtility
    {
        
        public static void FillFluidGatherers(SexProps props)
        {
            Pawn pawn = props.pawn;

            if (pawn == null || pawn.Map == null || !pawn.Spawned)
                return;

            if (!FluidUtility.IsSexWithFluidFlyingAround(props))
                return; 

            // 多格建筑去重；分母只用「本 pawn 可用」的桶数（复审 N6）
            List<Building> gatherersInRange = FindGatherersInRangeInRoom(pawn, max_check_range: (int) Settings.MaxGatheringCheckDistance)
                .Distinct()
                .Where(g =>
                {
                    var link = g.TryGetComp<CompCumBucketLink>();
                    return link == null || link.CanPawnUse(pawn);
                })
                .ToList();

            int usableCount = gatherersInRange.Count;
            foreach (Building gatherer in gatherersInRange)
            {
                FluidGatheringBuilding ext = gatherer.def.GetModExtension<FluidGatheringBuilding>();
                ModLog.Debug($"Triggering Behaviour for {gatherer.def.defName}@{gatherer.PositionHeld} (has {ext})");
                HandleFluidGatherer(gatherer, props, usableCount);
            }
        }

        /// <summary>将流体均分到 N 个收集器（审查 1.7：旧公式 F/(N-1)+1 会复制流体）。</summary>
        public static void HandleFluidGatherer(Building gatherer, SexProps props, int numberOfBuildings = 1)
        {

            if (!(gatherer is RimWorld.Building_Storage))
            {
                ModLog.Debug($"The Gatherer {gatherer.def.defName}@{gatherer.PositionHeld} trying to gather Cum is not a Rimworld.Building_Storage");
            }

            FluidGatheringBuilding ext = gatherer.def.GetModExtension<FluidGatheringBuilding>();

            var relevantGenitals = FluidUtility.GetGenitalsWithFluids(props.pawn, true);
            int shareN = Math.Max(1, numberOfBuildings);

            foreach (Hediff genital in relevantGenitals)
            {
                ISexPartHediff sexPartHediff = (ISexPartHediff)genital;
                var fluid = sexPartHediff.GetPartComp().Fluid;

                if (ext.supportedFluids.Contains(fluid))
                {
                    FluidGatheringDef fgDef = LookupFluidGatheringDef(fluid);
                    float fluidAmount = sexPartHediff.GetPartComp().FluidAmount / shareN;

                    // Case 1: There is a FluidGatheringDef - This will have highest Priority
                    if (fgDef != null) {
                        ModLog.Debug($"Found a fitting gatherer for {fluid} - and it has a FluidGatheringDef {fgDef.defName}");

                        float units = fluidAmount / Mathf.Max(0.001f, fgDef.fluidRequiredForOneUnit);
                        int toMake = fgDef.roundUp ? Mathf.CeilToInt(units) : Mathf.RoundToInt(units);
                        if (!fgDef.canProduceMoreThanOne) toMake = Math.Min(1, Math.Max(0, toMake));
                        if (toMake <= 0) continue;
                        Thing gatheredFluid = ThingMaker.MakeThing(fgDef.thingDef);
                        gatheredFluid.stackCount = toMake;
                        GenPlace.TryPlaceThing(gatheredFluid, gatherer.PositionHeld, gatherer.Map, ThingPlaceMode.Direct, out Thing res);
                        gatherer.TryGetComp<CompCumBucketLink>()?.NotifyPawnUsed(props.pawn);
                    } 
                    // Case 2: There is no FluidGatheringDef, but there is a Consumable Def
                    else if (fluid.consumable != null)
                    {
                        // Relevant RJW: consumableFluidRatio = number of consumables per unit fluid; rate 1 -> 10 fluid = 10 ingestions, 0.5 -> 10 fluid = 5.
                        ModLog.Debug($"Found a fitting gatherer for {fluid} - but no FluidGatheringDef. Falling back to {fluid.consumable.defName}");

                        int toMake = Mathf.RoundToInt(fluid.consumableFluidRatio * fluidAmount);
                        if (toMake <= 0) continue;
                        Thing gatheredFluid = ThingMaker.MakeThing(fluid.consumable);
                        gatheredFluid.stackCount = toMake;
                        GenPlace.TryPlaceThing(gatheredFluid, gatherer.PositionHeld, gatherer.Map, ThingPlaceMode.Direct, out Thing res);
                        gatherer.TryGetComp<CompCumBucketLink>()?.NotifyPawnUsed(props.pawn);
                    }
                    // Case 3: Nothing is given, Nothing will happen.
                    else
                    {
                        // Maybe Print here?
                    }
                }
                else
                {
                    ModLog.Debug($"{gatherer} tried to gather {fluid} but was unsupported - continuing.");
                }
            }
        }

        public static List<Building> FindGatherersInRangeInRoom(Pawn pawn, int max_check_range)
        {
            List<Building> results = new List<Building>();
            int cells = 0, buildings = 0, gatherers = 0;

            if (max_check_range <= 3)
            {
                ModLog.Warning($" `FindGatherersInRangeInRoom` Received a very little check-range for fining gatherers --- max_check_range = {max_check_range}");
            }

            // 户外「房间」可达整张室外；只扫半径内格子（审查 1.6）
            Room room = pawn.GetRoom();
            foreach (var cell in GenRadial.RadialCellsAround(pawn.PositionHeld, max_check_range, true))
            {
                if (!cell.InBounds(pawn.Map)) continue;
                if (room != null && cell.GetRoom(pawn.Map) != room) continue;
                cells++;

                Building building = cell.GetFirstBuilding(pawn.Map);
                if (building == null) continue;
                buildings++;

                FluidGatheringBuilding ext = building.def.GetModExtension<FluidGatheringBuilding>();
                if (ext == null) continue;
                if (building.PositionHeld.InHorDistOf(pawn.PositionHeld, ext.range))
                {
                    gatherers++;
                    results.Add(building);
                }
            }

            ModLog.Debug($"Found {cells} cells in range {max_check_range} with {gatherers} gatherers of {buildings} buildings");
            return results;
        }

        public static FluidGatheringDef LookupFluidGatheringDef(SexFluidDef def)
        {
            if (def == null) return null;

            IEnumerable<FluidGatheringDef> defs = DefDatabase<FluidGatheringDef>.AllDefs;
            return defs.FirstOrFallback(fgDef => fgDef.fluidDef == def);
        }

        /// <summary>没有收集 Def 的流体（粘液等）仍按精液的 25/10 漏到地上。filth 为空则返回 false。</summary>
        public static bool TryGetFilthStep(SexFluidDef fluid, out float fluidPerFilth)
        {
            fluidPerFilth = 0f;
            if (fluid?.filth == null) return false;
            FluidGatheringDef gathering = LookupFluidGatheringDef(fluid);
            if (gathering != null && gathering.fluidRequiredForOneUnit > 0f && gathering.filthNecessaryForOneUnit > 0f)
                fluidPerFilth = gathering.fluidRequiredForOneUnit / gathering.filthNecessaryForOneUnit;
            else
                fluidPerFilth = 2.5f;
            return fluidPerFilth > 0f;
        }

        /// <summary>能收成物品时返回每件所需流体。没有收集 Def 或物品 Def 时返回 false，调用方不要 MakeThing。</summary>
        public static bool TryGetItemStep(SexFluidDef fluid, out float fluidPerItem, out ThingDef item)
        {
            fluidPerItem = 0f;
            item = null;
            FluidGatheringDef gathering = LookupFluidGatheringDef(fluid);
            if (gathering?.thingDef == null || gathering.fluidRequiredForOneUnit <= 0f) return false;
            fluidPerItem = gathering.fluidRequiredForOneUnit;
            item = gathering.thingDef;
            return true;
        }


        public static FluidGatheringDef LookupGatheringDef(ThingDef filth)
        {
            return DefDatabase<FluidGatheringDef>.AllDefs
                .Where(def => def.canBeRetrievedFromFilth)
                .Where(def => (def.fluidDef != null && def.fluidDef.filth == filth) || def.filth == filth)
                .FirstOrFallback();
        }


        public static void PrintFluidGatheringDefInfo()
        {
            IEnumerable<FluidGatheringDef> defs = DefDatabase<FluidGatheringDef>.AllDefs;
            ModLog.Debug($"Found {defs.Count()} FluidGatheringDefs.");
            foreach (FluidGatheringDef def in defs)
            {
                ModLog.Debug($"\tFluidGatheringDef {def.defName}: {def.fluidRequiredForOneUnit} {def.fluidDef} => 1 {def.thingDef}");
            }
        }

        public static bool CanStore(Thing storage, SexFluidDef fluid)
        {
            // From Discord:
            // took me a moment, but from the looks of it
            // Building.MaxItemsInCell to get the capacity, and compare against GridsUtility.GetItemCount
            // (or GridsUtility.GetItems for the actual things in there)

            // There is a building_storage.Accepts(thing thing) which might help
            return true;
        }


        /// <summary>
        /// Returns a list of all Filths that are within a given range, and within the same room of this Comps parent.
        /// When `onlyFluidFilth` is true, only filth that is specified in a rjw.SexFluidDef will be considered. 
        /// </summary>
        /// <param name="onlyFluidFilth">If true, only Filth that is mentioned in rjw.SexFluidDefs are returned</param>
        /// <param name="range">Filter for the horicontal distance to the parent.</param>
        /// <returns>A list of Fitlhs in the same room of the parent, filtered for SexFluids and/or range.</returns>
        public static IEnumerable<Filth> GetNearbyFilth(Thing origin, bool onlyFluidFilth = true, int range = 50)
        {
            var results = new List<Filth>();

            if (origin.Map == null) return results;
            if (origin.GetRoom() == null) return results;
            if (!origin.PositionHeld.InBounds(origin.Map)) return results;
            if (origin.IsBrokenDown()) return results;

            var room = origin.GetRoom();
            var knownFluids = FluidUtility.GetAllSexFluidDefs();

            // DevNote: I first was checking the cells of the room, but I checked the Cleaning Methods from BaseRW and they use the CotnainedAndAdjacentThings. 
            // So I went with that too.
            return room.ContainedAndAdjacentThings
                .OfType<Filth>()
                .Cast<Filth>()
                .Where(filth => filth.PositionHeld.InHorDistOf(origin.PositionHeld, range))
                .Where(filth => !onlyFluidFilth || knownFluids.Any(fluid => fluid.filth == filth.def));
        }

        /// <summary>
        /// Small helper that checks for a filth if the Gatherer can handle is. 
        /// This consist of checking if the filth is in a (supported) fluidDef, 
        /// or if there is a filth specified in a gatheringDef. 
        /// </summary>
        /// <param name="filth"></param>
        /// <returns></returns>
        public static bool IsSupportedFilthType(Filth filth, IEnumerable<SexFluidDef> supportedFluids)
        {
            bool isInFluidDefsAsFilth = supportedFluids.Select(fluid => fluid.filth).Any(f => f == filth.def);
            //TODO: Make this check a bit better if the gathering-defs fluid is also supported ...
            bool isInFluidGatheringDefsAsBackup = DefDatabase<FluidGatheringDef>.AllDefs
                .Where(def => def.canBeRetrievedFromFilth && def.filth != null)
                .Select(def => def.filth)
                .Any(f => f == filth.def);
            return isInFluidDefsAsFilth || isInFluidGatheringDefsAsBackup;
        }

        /// <summary>
        /// Other big method, used when there are other sources of fluid coming into the Sinks. 
        /// This happens for example on JobDrivers that Clean Bukkake.
        /// 
        /// If everything works out, the correct item is spawned, following the FluidGatheringDef.
        /// </summary>
        /// <param name="fluid">The fluid coming in, can be unsupported and nothing will happen.</param>
        /// <param name="fluidAmount">The amount of fluid coming in.</param>
        /// <param name="sink">The potential sink that the building </param>
        public static void AddFluidToSink(SexFluidDef fluid, float fluidAmount, Building sink)
        {
            if (fluid == null || fluidAmount <= 0 || sink == null || sink.Map == null || !sink.PositionHeld.InBounds(sink.Map) ) return;
            if (!IsFluidSinkFor(sink,fluid)) return;

            FluidGatheringDef fgDef = LookupFluidGatheringDef(fluid);
            if (fgDef == null) return;

            //TODO: I had some logging here, but it was rather noisy. 

            float units = fluidAmount / Mathf.Max(0.001f, fgDef.fluidRequiredForOneUnit);
            int toMake = fgDef.roundUp ? Mathf.CeilToInt(units) : Mathf.RoundToInt(units);
            if (!fgDef.canProduceMoreThanOne) toMake = Math.Min(1, Math.Max(0, toMake));
            if (toMake <= 0) return;
            Thing gatheredFluid = ThingMaker.MakeThing(fgDef.thingDef);
            gatheredFluid.stackCount = toMake;
            GenPlace.TryPlaceThing(gatheredFluid, sink.PositionHeld, sink.Map, ThingPlaceMode.Direct, out Thing res);
        }

        public static bool IsFluidSink(Building building) => building.def.GetModExtension<FluidGatheringBuilding>() != null;


        public static bool IsFluidSinkFor(Building building, FluidGatheringDef fluidGatheringDef) => IsFluidSinkFor(building, fluidGatheringDef.fluidDef);

        public static bool IsFluidSinkFor(Building building, SexFluidDef fluid)
        {
            var def = building.def.GetModExtension<FluidGatheringBuilding>();
            if (def == null) return false;
            return def.supportedFluids.Contains(fluid);
        }

        public static bool HasAnySupportedFluidGatheringDefs(ISexPartHediff part) => HasAnySupportedFluidGatheringDefs(part.GetPartComp().Fluid);
        public static bool HasAnySupportedFluidGatheringDefs(SexFluidDef fluidDef) => LookupFluidGatheringDef(fluidDef) != null;

        public static Building FindClosestFluidSink(Pawn pawn, SexFluidDef fluid)
        {
            List<Building> potentialSinks = pawn.Map.listerBuildings.allBuildingsColonist.FindAll(x =>
                x is Building sink &&
                IsFluidSinkFor(sink,fluid) &&
                CanStore(sink, fluid) &&
                !x.Position.IsForbidden(pawn) &&
                pawn.CanReach(sink, PathEndMode.ClosestTouch, Danger.Some));

            var linkFilter = potentialSinks.Where(x =>
            {
                var link = x.TryGetComp<CompCumBucketLink>();
                return link == null || link.CanPawnUse(pawn);
            }).ToList();

            ModLog.Debug($"Found {linkFilter.Count} reachable Fluid-Sinks for {pawn}s {fluid}");

            return linkFilter.OrderBy(f => f.Position.DistanceTo(pawn.Position)).FirstOrFallback();
        }

    }
}

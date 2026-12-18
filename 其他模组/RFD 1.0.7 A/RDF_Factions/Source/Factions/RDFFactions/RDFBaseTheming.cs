using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RDFFactions
{
    [StaticConstructorOnStartup]
    public static class RDFBaseThemeBootstrap
    {
        static RDFBaseThemeBootstrap()
        {
            try
            {
                Harmony harmony = new Harmony("RDF.RubberDollFactory.Factions.BaseTheming");
                harmony.PatchAll();
                Log.Message("[RDF Factions] v0.3 vanilla-base RDF theming patch loaded.");
            }
            catch (Exception ex)
            {
                Log.Error("[RDF Factions] Failed to install v0.3 base theming patch: " + ex);
            }
        }
    }

    [HarmonyPatch(typeof(GenStep_Scatterer), "Generate")]
    public static class RDFGenStepSettlementPatch
    {
        public static void Postfix(GenStep_Scatterer __instance, Map map, GenStepParams parms)
        {
            if (!(__instance is GenStep_Settlement) || map == null) return;
            try
            {
                RDFBaseThemeUtility.ThemeSettlement(map);
            }
            catch (Exception ex)
            {
                Log.Error("[RDF Factions] RDF settlement theming failed safely: " + ex);
            }
        }
    }

    public static class RDFBaseThemeUtility
    {
        private static readonly HashSet<string> TribalFactions = new HashSet<string>
        {
            "RDF_TribeCivil", "RDF_TribeHostile"
        };

        private static readonly HashSet<string> SpacerFactions = new HashSet<string>
        {
            "RDF_SpacerCivil", "RDF_SpacerHostile"
        };

        private static readonly Dictionary<string, string[]> SharedFurnitureMap = new Dictionary<string, string[]>
        {
            { "DiningChair", new [] { "RDF_DiningChair" } },
            { "Armchair", new [] { "RDF_Armchair" } },
            { "Table1x2c", new [] { "RDF_DiningTable" } },
            { "Table2x2c", new [] { "RDF_DiningTableSquare" } },
            { "Table2x4c", new [] { "RDF_DiningTable2x4", "RDF_DiningTable2x4c" } },
            { "EndTable", new [] { "RDF_EndTable", "RDF_BedsideTable" } },
            { "Dresser", new [] { "RDF_Dresser" } }
        };

        private static readonly Dictionary<string, string[]> TribalWorkbenchMap = new Dictionary<string, string[]>
        {
            { "HandTailoringBench", new [] { "RDF_TailoringBench", "RDF_HandTailoringBench" } },
            { "FueledSmithy", new [] { "RDF_Smithy", "RDF_FueledSmithy" } },
            { "TableStonecutter", new [] { "RDF_StonecutterTable", "RDF_TableStonecutter" } },
            { "TableSculpting", new [] { "RDF_SculptorTable", "RDF_TableSculpting" } }
        };

        private static readonly Dictionary<string, string[]> SpacerWorkbenchMap = new Dictionary<string, string[]>
        {
            { "HandTailoringBench", new [] { "RDF_TailoringBench", "RDF_HandTailoringBench" } },
            { "ElectricTailoringBench", new [] { "RDF_TailoringBench", "RDF_ElectricTailoringBench" } },
            { "FueledSmithy", new [] { "RDF_Smithy", "RDF_FueledSmithy" } },
            { "ElectricSmithy", new [] { "RDF_Smithy", "RDF_ElectricSmithy" } },
            { "MachiningTable", new [] { "RDF_MachiningTable" } },
            { "FabricationBench", new [] { "RDF_FabricationBench" } },
            { "DrugLab", new [] { "RDF_DrugLab" } },
            { "ElectricSmelter", new [] { "RDF_Smelter", "RDF_ElectricSmelter" } },
            { "BiofuelRefinery", new [] { "RDF_ChemfuelRefinery", "RDF_BiofuelRefinery" } },
            { "TableStonecutter", new [] { "RDF_StonecutterTable", "RDF_TableStonecutter" } },
            { "TableSculpting", new [] { "RDF_SculptorTable", "RDF_TableSculpting" } }
        };

        private static readonly Dictionary<string, string[]> SpacerOnlyFurnitureMap = new Dictionary<string, string[]>
        {
            { "Bed", new [] { "RDF_VacuumBedSingle" } },
            { "DoubleBed", new [] { "RDF_VacuumBedDouble" } },
            { "StandingLamp", new [] { "RDF_FloorLamp", "RDF_StandingLamp" } },
            { "WallLamp", new [] { "RDF_WallLamp" } }
        };

        private static bool resolutionLogged;
        private static ThingDef sinkholeDef;
        private static ThingDef coatingTurretDef;

        public static void ThemeSettlement(Map map)
        {
            Faction faction = map.ParentFaction;
            if (faction == null || faction.def == null) return;
            string factionDefName = faction.def.defName;
            bool tribal = TribalFactions.Contains(factionDefName);
            bool spacer = SpacerFactions.Contains(factionDefName);
            if (!tribal && !spacer) return;

            ResolveSecurityDefs();

            int furniture = 0;
            int workbenches = 0;
            int beds = 0;
            List<Thing> snapshot = new List<Thing>();
            List<Thing> allThings = map.listerThings.AllThings;
            for (int i = 0; i < allThings.Count; i++) snapshot.Add(allThings[i]);

            for (int i = 0; i < snapshot.Count; i++)
            {
                Thing thing = snapshot[i];
                if (thing == null || thing.Destroyed || thing.def == null) continue;
                if (thing.Faction != faction) continue;
                string oldName = thing.def.defName;
                ThingDef replacement = null;

                string[] candidates;
                if (SharedFurnitureMap.TryGetValue(oldName, out candidates))
                {
                    replacement = FindReplacement(candidates, thing.def, SemanticFor(oldName));
                    if (TryReplace(thing, replacement, map, faction)) furniture++;
                    continue;
                }

                Dictionary<string, string[]> workMap = tribal ? TribalWorkbenchMap : SpacerWorkbenchMap;
                if (workMap.TryGetValue(oldName, out candidates))
                {
                    replacement = FindReplacement(candidates, thing.def, SemanticFor(oldName));
                    if (TryReplace(thing, replacement, map, faction)) workbenches++;
                    continue;
                }

                if (spacer && SpacerOnlyFurnitureMap.TryGetValue(oldName, out candidates))
                {
                    replacement = FindReplacement(candidates, thing.def, SemanticFor(oldName));
                    if (TryReplace(thing, replacement, map, faction))
                    {
                        if (oldName == "Bed" || oldName == "DoubleBed") beds++; else furniture++;
                    }
                }
            }

            int specialTurrets = 0;
            int sinkholes = 0;
            if (spacer)
            {
                bool hostile = factionDefName == "RDF_SpacerHostile";
                int turretGoal = hostile ? 2 : Rand.RangeInclusive(1, 2);
                int sinkholeGoal = hostile ? 2 : Rand.RangeInclusive(1, 2);
                specialTurrets = AddSecurityBuildings(map, faction, turretGoal, true);
                sinkholes = AddSecurityBuildings(map, faction, sinkholeGoal, false);
            }

            Log.Message("[RDF Factions] Themed " + factionDefName + " vanilla settlement: furniture=" + furniture +
                ", workbenches=" + workbenches + ", spacerBeds=" + beds + ", RDFturrets=" + specialTurrets +
                ", sinkholes=" + sinkholes + ".");
        }

        private static void ResolveSecurityDefs()
        {
            if (sinkholeDef == null)
                sinkholeDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_CaptureSinkhole");

            if (coatingTurretDef == null)
            {
                coatingTurretDef = FirstExactOrSemantic(
                    new [] { "RDF_CoatingTurret", "RDF_ConstrainingCoatingTurret", "RDF_ConstrainingTurret" },
                    new [] { "coating", "turret" }, new IntVec2(0, 0));
            }

            if (!resolutionLogged)
            {
                resolutionLogged = true;
                Log.Message("[RDF Factions] v0.3 security defs: coatingTurret=" + NameOf(coatingTurretDef) +
                    ", sinkhole=" + NameOf(sinkholeDef) + ".");
            }
        }

        private static string NameOf(ThingDef def)
        {
            return def == null ? "MISSING" : def.defName;
        }

        private static string[] SemanticFor(string vanillaDef)
        {
            switch (vanillaDef)
            {
                case "DiningChair": return new [] { "dining", "chair" };
                case "Armchair": return new [] { "armchair" };
                case "Table1x2c": return new [] { "dining", "table", "1x2" };
                case "Table2x2c": return new [] { "dining", "table", "2x2" };
                case "Table2x4c": return new [] { "dining", "table", "2x4" };
                case "EndTable": return new [] { "end", "table" };
                case "Dresser": return new [] { "dresser" };
                case "HandTailoringBench":
                case "ElectricTailoringBench": return new [] { "tailoring" };
                case "FueledSmithy":
                case "ElectricSmithy": return new [] { "smith" };
                case "MachiningTable": return new [] { "machining" };
                case "FabricationBench": return new [] { "fabrication" };
                case "DrugLab": return new [] { "drug", "lab" };
                case "ElectricSmelter": return new [] { "smelter" };
                case "BiofuelRefinery": return new [] { "refinery" };
                case "TableStonecutter": return new [] { "stonecutter" };
                case "TableSculpting": return new [] { "sculpt" };
                case "Bed": return new [] { "vacuum", "bed" };
                case "DoubleBed": return new [] { "vacuum", "bed" };
                case "StandingLamp": return new [] { "floor", "lamp" };
                case "WallLamp": return new [] { "wall", "lamp" };
                default: return new string[0];
            }
        }

        private static ThingDef FindReplacement(string[] exactNames, ThingDef oldDef, string[] semantic)
        {
            for (int i = 0; i < exactNames.Length; i++)
            {
                ThingDef exact = DefDatabase<ThingDef>.GetNamedSilentFail(exactNames[i]);
                if (UsableReplacement(exact, oldDef)) return exact;
            }
            return FirstExactOrSemantic(new string[0], semantic, oldDef.Size);
        }

        private static ThingDef FirstExactOrSemantic(string[] exactNames, string[] semantic, IntVec2 desiredSize)
        {
            int i;
            for (i = 0; i < exactNames.Length; i++)
            {
                ThingDef exact = DefDatabase<ThingDef>.GetNamedSilentFail(exactNames[i]);
                if (exact != null && exact.category == ThingCategory.Building) return exact;
            }

            List<ThingDef> defs = DefDatabase<ThingDef>.AllDefsListForReading;
            for (i = 0; i < defs.Count; i++)
            {
                ThingDef def = defs[i];
                if (def == null || def.defName == null || !def.defName.StartsWith("RDF_")) continue;
                if (def.category != ThingCategory.Building) continue;
                if ((desiredSize.x != 0 || desiredSize.z != 0) && (def.Size.x != desiredSize.x || def.Size.z != desiredSize.z)) continue;
                string haystack = ((def.label ?? "") + " " + def.defName).ToLowerInvariant();
                bool matches = true;
                for (int j = 0; j < semantic.Length; j++)
                {
                    if (haystack.IndexOf(semantic[j].ToLowerInvariant(), StringComparison.Ordinal) < 0)
                    {
                        matches = false;
                        break;
                    }
                }
                if (matches) return def;
            }
            return null;
        }

        private static bool UsableReplacement(ThingDef replacement, ThingDef oldDef)
        {
            if (replacement == null || replacement.category != ThingCategory.Building || oldDef == null) return false;
            return replacement.Size.x == oldDef.Size.x && replacement.Size.z == oldDef.Size.z;
        }

        private static bool TryReplace(Thing oldThing, ThingDef replacement, Map map, Faction faction)
        {
            if (oldThing == null || replacement == null || oldThing.Destroyed) return false;
            if (replacement.Size.x != oldThing.def.Size.x || replacement.Size.z != oldThing.def.Size.z) return false;

            IntVec3 pos = oldThing.Position;
            Rot4 rot = oldThing.Rotation;
            ThingDef stuff = null;
            if (replacement.MadeFromStuff)
            {
                stuff = replacement.defaultStuff;
                if (stuff == null) return false;
            }

            try
            {
                oldThing.Destroy(DestroyMode.Vanish);
                Thing newThing = ThingMaker.MakeThing(replacement, stuff);
                GenSpawn.Spawn(newThing, pos, map, rot);
                if (faction != null) newThing.SetFactionDirect(faction);
                return true;
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Factions] Could not replace " + oldThing.def.defName + " with " + replacement.defName + ": " + ex.Message);
                return false;
            }
        }

        private static int AddSecurityBuildings(Map map, Faction faction, int goal, bool turret)
        {
            if (goal <= 0) return 0;
            List<ThingDef> choices = new List<ThingDef>();
            if (turret)
            {
                if (coatingTurretDef != null) choices.Add(coatingTurretDef);
            }
            else if (sinkholeDef != null)
            {
                choices.Add(sinkholeDef);
            }
            if (choices.Count == 0) return 0;

            List<IntVec3> anchors = FindSecurityAnchors(map, faction);
            if (anchors.Count == 0) return 0;

            int placed = 0;
            int attempts = 0;
            while (placed < goal && attempts < 160)
            {
                attempts++;
                IntVec3 anchor = anchors[Rand.Range(0, anchors.Count)];
                ThingDef def = choices[Rand.Range(0, choices.Count)];
                Rot4 rot = Rot4.Random;
                int radius = turret ? 3 : 5;
                IntVec3 cell = new IntVec3(anchor.x + Rand.RangeInclusive(-radius, radius), 0, anchor.z + Rand.RangeInclusive(-radius, radius));
                if (!CanPlaceSecurity(def, cell, rot, map)) continue;
                if (SpawnSecurity(def, cell, rot, map, faction)) placed++;
            }
            return placed;
        }

        private static List<IntVec3> FindSecurityAnchors(Map map, Faction faction)
        {
            List<IntVec3> turretAnchors = new List<IntVec3>();
            List<IntVec3> buildingAnchors = new List<IntVec3>();
            List<Thing> all = map.listerThings.AllThings;
            for (int i = 0; i < all.Count; i++)
            {
                Thing thing = all[i];
                if (thing == null || thing.Destroyed || thing.Faction != faction || thing.def == null) continue;
                if (thing.def.category != ThingCategory.Building) continue;
                buildingAnchors.Add(thing.Position);
                if (thing is Building_Turret) turretAnchors.Add(thing.Position);
            }
            return turretAnchors.Count > 0 ? turretAnchors : buildingAnchors;
        }

        private static bool CanPlaceSecurity(ThingDef def, IntVec3 center, Rot4 rot, Map map)
        {
            if (def == null || !center.InBounds(map)) return false;
            CellRect rect = GenAdj.OccupiedRect(center, rot, def.Size);
            foreach (IntVec3 cell in rect.Cells)
            {
                if (!cell.InBounds(map) || !cell.Standable(map)) return false;
                List<Thing> things = cell.GetThingList(map);
                for (int i = 0; i < things.Count; i++)
                {
                    Thing t = things[i];
                    if (t != null && t.def != null && t.def.category == ThingCategory.Building) return false;
                }
            }
            return true;
        }

        private static bool SpawnSecurity(ThingDef def, IntVec3 cell, Rot4 rot, Map map, Faction faction)
        {
            ThingDef stuff = null;
            if (def.MadeFromStuff)
            {
                stuff = def.defaultStuff;
                if (stuff == null) return false;
            }
            try
            {
                Thing thing = ThingMaker.MakeThing(def, stuff);
                GenSpawn.Spawn(thing, cell, map, rot);
                thing.SetFactionDirect(faction);
                return true;
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Factions] Could not spawn RDF base security " + def.defName + ": " + ex.Message);
                return false;
            }
        }
    }
}

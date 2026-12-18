using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RubberDollFactory.Deco
{
    public enum RDFSurfaceKind { Table, Chair, Wall }
    public enum RDFDecorationFrequency { Rare = 0, Low = 1, Normal = 2, High = 3, VeryHigh = 4, Custom = 5 }

    public class RDFDecoSettings : ModSettings
    {
        public bool autonomousDecorating = true;
        // Kept for backwards compatibility with v0.4 settings files.
        public float frequencyMultiplier = 1f;
        public int frequencyMode = (int)RDFDecorationFrequency.Normal;
        public float customIntervalHours = 48f;
        public float chancePerAttempt = 0.35f;
        public bool ownBedroom = true;
        public bool recreationRooms = true;
        public bool diningRooms = true;
        public bool kitchens = true;
        public bool otherBedrooms = false;
        public bool tableDecorations = true;
        public bool chairDecorations = true;
        public bool wallDecorations = true;
        public bool carpetDecorations = true;
        public bool chairInteractionThoughts = true;
        public bool chairInteractionSexNeed = true;
        public bool nightstandToySleep = true;
        public bool allowStorage = false;
        public bool allowWorkshops = false;
        public bool allowOutdoors = false;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref autonomousDecorating, "autonomousDecorating", true);
            Scribe_Values.Look(ref frequencyMultiplier, "frequencyMultiplier", 1f);
            Scribe_Values.Look(ref frequencyMode, "frequencyMode", (int)RDFDecorationFrequency.Normal);
            Scribe_Values.Look(ref customIntervalHours, "customIntervalHours", 48f);
            Scribe_Values.Look(ref chancePerAttempt, "chancePerAttempt", 0.35f);
            Scribe_Values.Look(ref ownBedroom, "ownBedroom", true);
            Scribe_Values.Look(ref recreationRooms, "recreationRooms", true);
            Scribe_Values.Look(ref diningRooms, "diningRooms", true);
            Scribe_Values.Look(ref kitchens, "kitchens", true);
            Scribe_Values.Look(ref otherBedrooms, "otherBedrooms", false);
            Scribe_Values.Look(ref tableDecorations, "tableDecorations", true);
            Scribe_Values.Look(ref chairDecorations, "chairDecorations", true);
            Scribe_Values.Look(ref wallDecorations, "wallDecorations", true);
            Scribe_Values.Look(ref carpetDecorations, "carpetDecorations", true);
            Scribe_Values.Look(ref chairInteractionThoughts, "chairInteractionThoughts", true);
            Scribe_Values.Look(ref chairInteractionSexNeed, "chairInteractionSexNeed", true);
            Scribe_Values.Look(ref nightstandToySleep, "nightstandToySleep", true);
            Scribe_Values.Look(ref allowStorage, "allowStorage", false);
            Scribe_Values.Look(ref allowWorkshops, "allowWorkshops", false);
            Scribe_Values.Look(ref allowOutdoors, "allowOutdoors", false);
        }
    }

    public class RDFDecoMod : Mod
    {
        public static RDFDecoSettings Settings;
        public RDFDecoMod(ModContentPack content) : base(content) { Settings = GetSettings<RDFDecoSettings>(); }
        public override string SettingsCategory() => "Rubber Doll Factory - Deco";
        public override void DoSettingsWindowContents(Rect inRect)
        {
            var l = new Listing_Standard(); l.Begin(inRect);
            l.CheckboxLabeled("Autonomous RDF decorating", ref Settings.autonomousDecorating, "Master switch for RDF table, chair, wall-decoration and carpet jobs.");
            l.Label("Decoration frequency");
            Rect frequencyRect = l.GetRect(30f);
            if (Widgets.ButtonText(frequencyRect, FrequencyLabel(Settings.frequencyMode)))
                Settings.frequencyMode = (Settings.frequencyMode + 1) % 6;
            l.Label("Minimum interval: " + IntervalText(GetIntervalHours()));
            if ((RDFDecorationFrequency)Settings.frequencyMode == RDFDecorationFrequency.Custom)
            {
                l.Label("Custom interval: " + IntervalText(Settings.customIntervalHours));
                Settings.customIntervalHours = Mathf.Round(l.Slider(Settings.customIntervalHours, 2f, 360f));
                l.Label("2 hours                                                   15 days");
            }
            l.Label("Chance per decoration attempt: " + Mathf.RoundToInt(Settings.chancePerAttempt * 100f) + "%");
            Settings.chancePerAttempt = l.Slider(Settings.chancePerAttempt, 0.05f, 1f);
            l.GapLine();
            l.Label("Eligible rooms");
            l.CheckboxLabeled("Own bedroom", ref Settings.ownBedroom);
            l.CheckboxLabeled("Other colonists' bedrooms", ref Settings.otherBedrooms);
            l.CheckboxLabeled("Recreation rooms", ref Settings.recreationRooms);
            l.CheckboxLabeled("Dining rooms", ref Settings.diningRooms);
            l.CheckboxLabeled("Kitchens", ref Settings.kitchens);
            l.CheckboxLabeled("Storage rooms", ref Settings.allowStorage);
            l.CheckboxLabeled("Workshops / factory rooms", ref Settings.allowWorkshops);
            l.CheckboxLabeled("Outdoors", ref Settings.allowOutdoors);
            l.GapLine();
            l.Label("Surface types");
            l.CheckboxLabeled("Table / counter decorations", ref Settings.tableDecorations);
            l.CheckboxLabeled("Chair / stool decorations", ref Settings.chairDecorations);
            l.CheckboxLabeled("Decorative wall signs / posters", ref Settings.wallDecorations, "Allows autonomous placement of decorative RDF wall art. Hazard, authorization, QC and decontamination signs remain player-only.");
            l.CheckboxLabeled("RDF carpets", ref Settings.carpetDecorations, "Allows autonomous placement of RDF carpets in eligible rooms.");
            l.GapLine();
            l.Label("Adult chair interaction");
            l.CheckboxLabeled("Chair decoration mood + acclimation", ref Settings.chairInteractionThoughts, "Adult pawns using a decorated chair can receive a family/size-specific thought. Compatible RJW anatomy is detected without making RJW a hard dependency. Acclimation is stored in hidden Hediffs.");
            l.CheckboxLabeled("Refill RJW sex need a little", ref Settings.chairInteractionSexNeed, "When a valid adult chair interaction resolves, refill the detected RJW sex need by 12%. This uses optional detection and does not make RJW a hard dependency.");
            l.GapLine();
            l.Label("Adult nightstand toy interaction");
            l.CheckboxLabeled("Nightstand toy sleep effects", ref Settings.nightstandToySleep, "Adult pawns sleeping beside RDF toy-decorated end tables can receive toy/size-specific morning thoughts, hidden per-opening acclimation, and a small one-day positive boost after a comfortable night. Up to two nearby nightstand toys can be used with different compatible openings.");
            l.End();
        }
        public static float GetIntervalHours()
        {
            switch ((RDFDecorationFrequency)Settings.frequencyMode)
            {
                case RDFDecorationFrequency.Rare: return 240f;      // 10 days
                case RDFDecorationFrequency.Low: return 120f;       // 5 days
                case RDFDecorationFrequency.High: return 24f;       // 1 day
                case RDFDecorationFrequency.VeryHigh: return 12f;   // half a day
                case RDFDecorationFrequency.Custom: return Mathf.Clamp(Settings.customIntervalHours, 2f, 360f);
                default: return 48f;                                // Normal: 2 days
            }
        }

        private static string FrequencyLabel(int mode)
        {
            switch ((RDFDecorationFrequency)mode)
            {
                case RDFDecorationFrequency.Rare: return "Rare";
                case RDFDecorationFrequency.Low: return "Low";
                case RDFDecorationFrequency.High: return "High";
                case RDFDecorationFrequency.VeryHigh: return "Very high";
                case RDFDecorationFrequency.Custom: return "Custom";
                default: return "Normal";
            }
        }

        private static string IntervalText(float hours)
        {
            if (hours < 24f) return Mathf.RoundToInt(hours) + " hours";
            float days = hours / 24f;
            return (Mathf.Abs(days - Mathf.Round(days)) < 0.01f ? Mathf.RoundToInt(days).ToString() : days.ToString("0.0")) + " days";
        }
    }

    public class RDFDecoCooldownTracker : GameComponent
    {
        private Dictionary<int, int> nextAllowedTickByPawn = new Dictionary<int, int>();

        public RDFDecoCooldownTracker(Game game) { }

        public bool Ready(Pawn pawn)
        {
            if (pawn == null) return false;
            int nextTick;
            return !nextAllowedTickByPawn.TryGetValue(pawn.thingIDNumber, out nextTick) || Find.TickManager.TicksGame >= nextTick;
        }

        public void MarkDecorated(Pawn pawn)
        {
            if (pawn == null) return;
            int intervalTicks = Mathf.RoundToInt(RDFDecoMod.GetIntervalHours() * 2500f);
            nextAllowedTickByPawn[pawn.thingIDNumber] = Find.TickManager.TicksGame + Mathf.Max(1, intervalTicks);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref nextAllowedTickByPawn, "rdfDecoNextAllowedTickByPawn", LookMode.Value, LookMode.Value);
            if (nextAllowedTickByPawn == null) nextAllowedTickByPawn = new Dictionary<int, int>();
        }
    }

    public static class SurfaceDecorationUtility
    {
        private static readonly string[] TableWords = { "table", "desk", "counter" };
        private static readonly string[] BedsideWords = { "endtable", "end table", "nightstand", "bedside" };
        private static readonly string[] StorageWords = { "stockpile", "storage", "warehouse" };
        private static readonly string[] WorkshopWords = { "workshop", "laboratory", "factory", "production" };
        private static readonly string[] KitchenWords = { "kitchen" };
        private static readonly string[] DiningWords = { "dining" };
        private static readonly string[] RecreationWords = { "recreation", "rec room" };
        private static readonly string[] BedroomWords = { "bedroom", "barracks" };

        private static readonly string[] TableDecorationDefs = { "RDF_EquineDisplay_Tabletop_S", "RDF_EquineDisplay_Tabletop", "RDF_EquineDisplay_Tabletop_L", "RDF_EquineDisplay_Tabletop_XL", "RDF_CanineDisplay_Tabletop_S", "RDF_CanineDisplay_Tabletop", "RDF_CanineDisplay_Tabletop_L", "RDF_CanineDisplay_Tabletop_XL", "RDF_DragonDisplay_Tabletop_S", "RDF_DragonDisplay_Tabletop", "RDF_DragonDisplay_Tabletop_L", "RDF_DragonDisplay_Tabletop_XL", "RDF_TentacleDisplay_Tabletop_S", "RDF_TentacleDisplay_Tabletop", "RDF_TentacleDisplay_Tabletop_L", "RDF_TentacleDisplay_Tabletop_XL", "RDF_DildoDisplay_Tabletop", "RDF_SmoothPlugDisplay_Tabletop_S", "RDF_PlugDisplay_Tabletop", "RDF_SmoothPlugDisplay_Tabletop_L", "RDF_SmoothPlugDisplay_Tabletop_XL", "RDF_BeadedPlugDisplay_Tabletop_S", "RDF_BeadDisplay_Tabletop", "RDF_BeadedPlugDisplay_Tabletop_L", "RDF_BeadedPlugDisplay_Tabletop_XL", "RDF_TailPlugDisplay_Tabletop_S", "RDF_TailPlugDisplay_Tabletop_M", "RDF_TailPlugDisplay_Tabletop_L", "RDF_TailPlugDisplay_Tabletop_XL", "RDF_LatexBottleCluster_Tabletop", "RDF_LiquidLatexBottleBlack", "RDF_LiquidLatexBottleWhite", "RDF_LiquidLatexBottlePink", "RDF_LubeBottle", "RDF_LatexBottleClusterDecor", "RDF_QCSampleTray", "RDF_ProductBox", "RDF_ProductBoxesStack", "RDF_SampleDisplayTray", "RDF_SealedPackage", "RDF_DollFigurine", "RDF_MaskCollarDisplay" };
        // v0.5: all S/M/L/XL themed prop families plus smooth, beaded, and tail plugs are valid on chairs.
        private static readonly string[] ChairDecorationDefs = { "RDF_ChairEquineDildoDeco_S", "RDF_ChairEquineDildoDeco", "RDF_ChairEquineDildoDeco_L", "RDF_ChairEquineDildoDeco_XL", "RDF_ChairCanineDildoDeco_S", "RDF_ChairCanineDildoDeco", "RDF_ChairCanineDildoDeco_L", "RDF_ChairCanineDildoDeco_XL", "RDF_ChairDragonDildoDeco_S", "RDF_ChairDragonDildoDeco", "RDF_ChairDragonDildoDeco_L", "RDF_ChairDragonDildoDeco_XL", "RDF_ChairTentacleDildoDeco_S", "RDF_ChairTentacleDildoDeco", "RDF_ChairTentacleDildoDeco_L", "RDF_ChairTentacleDildoDeco_XL", "RDF_ChairSmoothPlugDeco_S", "RDF_ChairPlugDeco", "RDF_ChairSmoothPlugDeco_L", "RDF_ChairSmoothPlugDeco_XL", "RDF_ChairBeadedPlugDeco_S", "RDF_ChairBeadedPlugDeco_M", "RDF_ChairBeadedPlugDeco_L", "RDF_ChairBeadedPlugDeco_XL", "RDF_ChairTailPlugDeco_S", "RDF_ChairTailPlugDeco_M", "RDF_ChairTailPlugDeco_L", "RDF_ChairTailPlugDeco_XL" };

        // Decorative wall art only. Safety / hazard / authorization / QC / decontamination signs are intentionally excluded.
        private static readonly string[] WallDecorationDefs = { "RDF_HeartPawSign", "RDF_LiveLaughLatexSign", "RDF_WavingDollSign", "RDF_WavingDollSignBlue", "RDF_WavingDollSignRed", "RDF_FactoryLogoSign", "RDF_Sign_RDFFactoryGear", "RDF_Sign_HeartPawPink", "RDF_Poster_ShowroomPoster", "RDF_Poster_CatsuitPoster", "RDF_Poster_MaskCollectionPoster", "RDF_Poster_KittyLinePoster", "RDF_Poster_LoveLatexPoster", "RDF_Poster_SyntheticPolymerPoster" };

        private static readonly string[] CarpetDecorationDefs = { "RDF_HeartCarpetLarge", "RDF_PawCarpetLarge", "RDF_HeartBannerCarpet", "RDF_HarnessCarpetLarge", "RDF_StrappedCarpetLarge", "RDF_HeartRowCarpet", "RDF_RoundHeartCarpet", "RDF_KittyCarpet", "RDF_ShowerLogoCarpet", "RDF_WelcomeCarpet", "RDF_SquareLogoCarpet", "RDF_RoundHeartCarpetXL", "RDF_KittyCarpetXL", "RDF_PawCarpetLong" };
        private static readonly HashSet<string> CarpetDecorationDefNames = new HashSet<string>(CarpetDecorationDefs);
        private static readonly Rot4[] CardinalRotations = { Rot4.North, Rot4.East, Rot4.South, Rot4.West };
        private static readonly IntVec3[] CardinalOffsets = { IntVec3.North, IntVec3.East, IntVec3.South, IntVec3.West };

        private static RDFDecoSettings S => RDFDecoMod.Settings ?? new RDFDecoSettings();

        public static RDFSurfaceKind? GetSurfaceKind(ThingDef def)
        {
            if (def == null || def.category != ThingCategory.Building || def.building == null) return null;
            if ((def.defName ?? "").StartsWith("RDF_Chair", StringComparison.OrdinalIgnoreCase)) return null;
            if (def.building.isWall) return RDFSurfaceKind.Wall;
            if (def.building.isSittable) return RDFSurfaceKind.Chair;
            string name = ((def.defName ?? "") + " " + (def.label ?? "")).ToLowerInvariant();
            if (BedsideWords.Any(name.Contains)) return null;
            if (TableWords.Any(name.Contains)) return RDFSurfaceKind.Table;
            return null;
        }

        public static List<ThingDef> DecorationPool(RDFSurfaceKind kind)
        {
            string[] names;
            if (kind == RDFSurfaceKind.Chair) names = ChairDecorationDefs;
            else if (kind == RDFSurfaceKind.Wall) names = WallDecorationDefs;
            else names = TableDecorationDefs;
            return names.Select(DefDatabase<ThingDef>.GetNamedSilentFail).Where(d => d != null).ToList();
        }

        private static List<ThingDef> CarpetPool()
        {
            return CarpetDecorationDefs.Select(DefDatabase<ThingDef>.GetNamedSilentFail).Where(d => d != null).ToList();
        }

        private static bool IsCarpetDef(ThingDef def)
        {
            return def != null && CarpetDecorationDefNames.Contains(def.defName);
        }

        // v0.14.4: a surface is considered occupied by decor if any other building is already
        // on its anchor cell. Carpets are deliberately ignored here so chairs/tables sitting
        // on a carpet can still receive one surface decoration. This also catches manually
        // placed or Colonists' Deco decorations instead of only RDF defs.
        public static bool HasSurfaceDecoration(Thing target, RDFSurfaceKind kind)
        {
            if (target == null || !target.Spawned) return true;
            foreach (Thing t in target.Position.GetThingList(target.Map))
            {
                if (t == target || t == null || t.def == null) continue;
                if (IsCarpetDef(t.def)) continue;
                if (t.def.category == ThingCategory.Building) return true;
            }
            return false;
        }

        private static bool ContainsAny(string value, string[] words) => words.Any(value.Contains);

        private static bool IsPawnOwnBedroom(Pawn pawn, Room room)
        {
            if (pawn?.ownership?.OwnedBed == null || room == null) return false;
            return pawn.ownership.OwnedBed.GetRoom() == room;
        }

        public static bool RoomAllowed(Pawn pawn, Room room, out int priority)
        {
            priority = 99;
            if (room == null || room.PsychologicallyOutdoors)
            {
                priority = 50;
                return S.allowOutdoors;
            }

            if (IsPawnOwnBedroom(pawn, room)) { priority = 0; return S.ownBedroom; }

            string role = ((room.Role?.defName ?? "") + " " + (room.Role?.label ?? "")).ToLowerInvariant();
            if (ContainsAny(role, BedroomWords)) { priority = 10; return S.otherBedrooms; }
            if (ContainsAny(role, RecreationWords)) { priority = 1; return S.recreationRooms; }
            if (ContainsAny(role, DiningWords)) { priority = 2; return S.diningRooms; }
            if (ContainsAny(role, KitchenWords)) { priority = 3; return S.kitchens; }
            if (ContainsAny(role, StorageWords)) { priority = 20; return S.allowStorage; }
            if (ContainsAny(role, WorkshopWords)) { priority = 30; return S.allowWorkshops; }
            return false; // corridors, hospitals, prisons and unknown room roles stay excluded
        }

        public static bool RoomAllowed(Pawn pawn, Thing target, out int priority)
        {
            priority = 99;
            if (target == null || target.Map == null) return false;
            return RoomAllowed(pawn, target.GetRoom(), out priority);
        }

        private static bool TryGetAllowedWallSide(Pawn pawn, Thing wall, out int priority, out Rot4 rotation)
        {
            priority = 99; rotation = Rot4.South;
            if (wall == null || wall.Map == null) return false;
            var options = new List<Tuple<int, Rot4>>();
            for (int i = 0; i < CardinalOffsets.Length; i++)
            {
                IntVec3 cell = wall.Position + CardinalOffsets[i];
                if (!cell.InBounds(wall.Map)) continue;
                Room room = cell.GetRoom(wall.Map);
                int p;
                if (RoomAllowed(pawn, room, out p)) options.Add(Tuple.Create(p, CardinalRotations[i]));
            }
            if (options.Count == 0) return false;
            int best = options.Min(x => x.Item1);
            var pick = options.Where(x => x.Item1 == best).RandomElement();
            priority = pick.Item1; rotation = pick.Item2;
            return true;
        }

        public static Thing FindEligibleSurface(Pawn pawn, RDFSurfaceKind kind)
        {
            if (pawn == null || pawn.Map == null) return null;
            if (kind == RDFSurfaceKind.Table && !S.tableDecorations) return null;
            if (kind == RDFSurfaceKind.Chair && !S.chairDecorations) return null;
            if (kind == RDFSurfaceKind.Wall && !S.wallDecorations) return null;
            var candidates = new List<Tuple<Thing,int>>();
            foreach (Thing thing in pawn.Map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial))
            {
                if (thing == null || !thing.Spawned || thing.Destroyed || GetSurfaceKind(thing.def) != kind) continue;
                if (thing.Faction != null && thing.Faction != pawn.Faction) continue;
                if (HasSurfaceDecoration(thing, kind)) continue;
                if (!pawn.CanReserveAndReach(thing, PathEndMode.Touch, Danger.Some)) continue;
                int p;
                if (kind == RDFSurfaceKind.Wall)
                {
                    Rot4 ignored; if (!TryGetAllowedWallSide(pawn, thing, out p, out ignored)) continue;
                }
                else if (!RoomAllowed(pawn, thing, out p)) continue;
                candidates.Add(Tuple.Create(thing, p));
            }
            if (candidates.Count == 0) return null;
            int best = candidates.Min(x => x.Item2);
            return candidates.Where(x => x.Item2 == best).Select(x => x.Item1).RandomElement();
        }

        private static bool CarpetCanFitAt(Map map, Room room, IntVec3 center, Rot4 rotation, ThingDef carpetDef)
        {
            if (map == null || carpetDef == null || !center.InBounds(map)) return false;
            CellRect rect = GenAdj.OccupiedRect(center, rotation, carpetDef.size);
            foreach (IntVec3 cell in rect.Cells)
            {
                if (!cell.InBounds(map)) return false;
                if (room != null && cell.GetRoom(map) != room) return false;
                foreach (Thing t in cell.GetThingList(map))
                {
                    if (t == null || t.def == null) continue;
                    // Never autonomously place a carpet over another carpet, furniture, wall,
                    // blueprint/frame, or any other building. Pawns still may walk over it later.
                    if (t.def.category == ThingCategory.Building || t.def.entityDefToBuild != null) return false;
                }
            }
            return true;
        }

        private static bool TryChooseCarpetForCell(Map map, Room room, IntVec3 center, out ThingDef carpetDef, out Rot4 rotation)
        {
            carpetDef = null; rotation = Rot4.South;
            var pool = CarpetPool(); if (pool.Count == 0) return false;
            // Random attempts first, then exhaustive fallback so small rooms still work.
            for (int i = 0; i < 24; i++)
            {
                ThingDef d = pool.RandomElement(); Rot4 r = CardinalRotations.RandomElement();
                if (CarpetCanFitAt(map, room, center, r, d)) { carpetDef = d; rotation = r; return true; }
            }
            foreach (ThingDef d in pool)
                foreach (Rot4 r in CardinalRotations)
                    if (CarpetCanFitAt(map, room, center, r, d)) { carpetDef = d; rotation = r; return true; }
            return false;
        }

        public static IntVec3 FindEligibleCarpetCell(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null || !S.carpetDecorations) return IntVec3.Invalid;
            var seen = new HashSet<Room>();
            var rooms = new List<Tuple<Room,int>>();
            foreach (Thing thing in pawn.Map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial))
            {
                if (thing == null || !thing.Spawned || thing.Destroyed) continue;
                Room room = thing.GetRoom();
                if (room == null || !seen.Add(room)) continue;
                int p; if (RoomAllowed(pawn, room, out p)) rooms.Add(Tuple.Create(room, p));
            }
            if (rooms.Count == 0) return IntVec3.Invalid;
            int best = rooms.Min(x => x.Item2);
            var bestRooms = rooms.Where(x => x.Item2 == best).Select(x => x.Item1).ToList();
            for (int attempt = 0; attempt < 100; attempt++)
            {
                Room room = bestRooms.RandomElement();
                var cells = room.Cells.ToList(); if (cells.Count == 0) continue;
                IntVec3 cell = cells.RandomElement();
                if (!pawn.CanReserveAndReach(new LocalTargetInfo(cell), PathEndMode.Touch, Danger.Some)) continue;
                ThingDef d; Rot4 r; if (TryChooseCarpetForCell(pawn.Map, room, cell, out d, out r)) return cell;
            }
            return IntVec3.Invalid;
        }

        public static bool PawnCanDecorate(Pawn pawn)
        {
            if (!S.autonomousDecorating || pawn == null || pawn.Map == null) return false;
            if (pawn.WorkTypeIsDisabled(WorkTypeDefOf.Construction) || pawn.IsPrisoner || pawn.IsSlave || pawn.IsColonyMech) return false;
            if (pawn.story?.traits?.HasTrait(TraitDefOf.Ascetic) == true) return false;
            RDFDecoCooldownTracker tracker = Verse.Current.Game?.GetComponent<RDFDecoCooldownTracker>();
            if (tracker != null && !tracker.Ready(pawn)) return false;
            return Rand.Chance(Mathf.Clamp01(S.chancePerAttempt));
        }

        public static void FinishDecoration(Pawn pawn, Thing target, RDFSurfaceKind kind)
        {
            if (pawn == null || target == null || !target.Spawned || HasSurfaceDecoration(target, kind)) return;
            var pool = DecorationPool(kind); if (pool.Count == 0) return;
            Thing decoration = ThingMaker.MakeThing(pool.RandomElement());
            decoration.SetFactionDirect(pawn.Faction);
            Rot4 rotation = target.Rotation;
            if (kind == RDFSurfaceKind.Wall)
            {
                int ignored; Rot4 wallRotation; if (TryGetAllowedWallSide(pawn, target, out ignored, out wallRotation)) rotation = wallRotation;
            }
            GenSpawn.Spawn(decoration, target.Position, target.Map, rotation);
            Verse.Current.Game?.GetComponent<RDFDecoCooldownTracker>()?.MarkDecorated(pawn);
        }

        public static void FinishCarpetDecoration(Pawn pawn, IntVec3 cell)
        {
            if (pawn == null || pawn.Map == null || !cell.InBounds(pawn.Map)) return;
            Room room = cell.GetRoom(pawn.Map);
            int p; if (!RoomAllowed(pawn, room, out p)) return;
            ThingDef carpetDef; Rot4 rotation; if (!TryChooseCarpetForCell(pawn.Map, room, cell, out carpetDef, out rotation)) return;
            Thing carpet = ThingMaker.MakeThing(carpetDef);
            carpet.SetFactionDirect(pawn.Faction);
            GenSpawn.Spawn(carpet, cell, pawn.Map, rotation);
            Verse.Current.Game?.GetComponent<RDFDecoCooldownTracker>()?.MarkDecorated(pawn);
        }
    }

    public abstract class JoyGiver_DecorateSurfaceBase : JoyGiver
    {
        protected abstract RDFSurfaceKind SurfaceKind { get; }
        public override Job TryGiveJob(Pawn pawn)
        {
            if (!SurfaceDecorationUtility.PawnCanDecorate(pawn)) return null;
            Thing target = SurfaceDecorationUtility.FindEligibleSurface(pawn, SurfaceKind);
            return target == null ? null : JobMaker.MakeJob(def.jobDef, target);
        }
    }
    public class JoyGiver_DecorateTableSurface : JoyGiver_DecorateSurfaceBase { protected override RDFSurfaceKind SurfaceKind => RDFSurfaceKind.Table; }
    public class JoyGiver_DecorateChairSurface : JoyGiver_DecorateSurfaceBase { protected override RDFSurfaceKind SurfaceKind => RDFSurfaceKind.Chair; }
    public class JoyGiver_DecorateWallSurface : JoyGiver_DecorateSurfaceBase { protected override RDFSurfaceKind SurfaceKind => RDFSurfaceKind.Wall; }

    public class JoyGiver_DecorateCarpet : JoyGiver
    {
        public override Job TryGiveJob(Pawn pawn)
        {
            if (!SurfaceDecorationUtility.PawnCanDecorate(pawn)) return null;
            IntVec3 cell = SurfaceDecorationUtility.FindEligibleCarpetCell(pawn);
            return cell.IsValid ? JobMaker.MakeJob(def.jobDef, cell) : null;
        }
    }

    public abstract class JobDriver_DecorateSurfaceBase : JobDriver
    {
        private const int BaseWorkAmount = 100; private float workLeft = BaseWorkAmount;
        protected abstract RDFSurfaceKind SurfaceKind { get; }
        private LocalTargetInfo SurfaceInfo => job.GetTarget(TargetIndex.A);
        public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(SurfaceInfo, job, 1, -1, null, errorOnFailed);
        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnBurningImmobile(TargetIndex.A); this.FailOnDestroyedOrNull(TargetIndex.A);
            yield return Toils_Reserve.Reserve(TargetIndex.A); yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            Toil decorate = new Toil { handlingFacing = true, defaultCompleteMode = ToilCompleteMode.Never, initAction = () => workLeft = BaseWorkAmount, tickAction = delegate { pawn.rotationTracker.FaceTarget(TargetA); pawn.skills?.Learn(SkillDefOf.Construction, .085f); workLeft -= pawn.GetStatValue(StatDefOf.ConstructionSpeed) * 1.7f; if (workLeft <= 0f) { SurfaceDecorationUtility.FinishDecoration(pawn, SurfaceInfo.Thing, SurfaceKind); ReadyForNextToil(); } } };
            decorate.WithProgressBar(TargetIndex.A, () => (BaseWorkAmount - workLeft) / BaseWorkAmount, true); yield return decorate;
        }
        public override void ExposeData() { base.ExposeData(); Scribe_Values.Look(ref workLeft, "workLeft", BaseWorkAmount); }
    }
    public class JobDriver_DecorateTableSurface : JobDriver_DecorateSurfaceBase { protected override RDFSurfaceKind SurfaceKind => RDFSurfaceKind.Table; }
    public class JobDriver_DecorateChairSurface : JobDriver_DecorateSurfaceBase { protected override RDFSurfaceKind SurfaceKind => RDFSurfaceKind.Chair; }
    public class JobDriver_DecorateWallSurface : JobDriver_DecorateSurfaceBase { protected override RDFSurfaceKind SurfaceKind => RDFSurfaceKind.Wall; }

    public class JobDriver_DecorateCarpet : JobDriver
    {
        private const int BaseWorkAmount = 140;
        private float workLeft = BaseWorkAmount;
        public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed);
        protected override IEnumerable<Toil> MakeNewToils()
        {
            yield return Toils_Reserve.Reserve(TargetIndex.A);
            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.Touch);
            Toil decorate = new Toil
            {
                defaultCompleteMode = ToilCompleteMode.Never,
                initAction = () => workLeft = BaseWorkAmount,
                tickAction = delegate
                {
                    pawn.skills?.Learn(SkillDefOf.Construction, .085f);
                    workLeft -= pawn.GetStatValue(StatDefOf.ConstructionSpeed) * 1.7f;
                    if (workLeft <= 0f)
                    {
                        SurfaceDecorationUtility.FinishCarpetDecoration(pawn, TargetA.Cell);
                        ReadyForNextToil();
                    }
                }
            };
            decorate.WithProgressBar(TargetIndex.A, () => (BaseWorkAmount - workLeft) / BaseWorkAmount, true);
            yield return decorate;
        }
        public override void ExposeData() { base.ExposeData(); Scribe_Values.Look(ref workLeft, "workLeft", BaseWorkAmount); }
    }
    // Shared snapshot for the two 60-tick Deco trackers. Both trackers run on the
    // same game tick; building the spawned-pawn list once avoids a second full
    // Find.Maps/mapPawns traversal and avoids per-scan collection allocations.
    internal static class RDFDecoPawnScanCache
    {
        private static int cachedTick = -1;
        private static readonly List<Pawn> cachedPawns = new List<Pawn>();

        public static List<Pawn> SpawnedPawnsForCurrentTick()
        {
            int now = Find.TickManager == null ? -1 : Find.TickManager.TicksGame;
            if (cachedTick == now)
                return cachedPawns;

            cachedTick = now;
            cachedPawns.Clear();

            List<Map> maps = Find.Maps;
            for (int m = 0; m < maps.Count; m++)
            {
                Map map = maps[m];
                if (map == null || map.mapPawns == null) continue;
                IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
                for (int i = 0; i < pawns.Count; i++)
                {
                    Pawn pawn = pawns[i];
                    if (pawn != null)
                        cachedPawns.Add(pawn);
                }
            }

            return cachedPawns;
        }
    }

}

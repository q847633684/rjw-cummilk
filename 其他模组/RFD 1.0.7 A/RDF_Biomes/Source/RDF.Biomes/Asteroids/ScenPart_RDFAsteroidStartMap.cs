using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RDF.Biomes.Asteroids
{
    /// <summary>
    /// Vanilla ScenPart_ForcedMap contains the correct start-map machinery but
    /// does not expose a map-generator picker in RimWorld's Scenario Editor.
    ///
    /// This subclass retains the vanilla behavior and adds a small editor dropdown.
    /// It is also registered as a player-addable ScenPartDef so it can be attached
    /// to normal Crashlanded/custom scenarios.
    /// </summary>
    public class ScenPart_RDFAsteroidStartMap : ScenPart_ForcedMap
    {
        private static readonly FieldInfo MapGeneratorField =
            AccessTools.Field(typeof(ScenPart_ForcedMap), "mapGenerator");

        private static readonly FieldInfo LayerDefField =
            AccessTools.Field(typeof(ScenPart_ForcedMap), "layerDef");

        private static readonly string[] AllowedMapGenerators =
        {
            "Asteroid",
            "AsteroidBasic",
            "RDF_RubberiumAsteroid",
            "RDF_LatexCoreAsteroid"
        };

        public override string Label
        {
            get
            {
                MapGeneratorDef current = CurrentMapGenerator;
                if (current == null)
                {
                    return base.Label;
                }

                return base.Label + ": " + current.LabelCap;
            }
        }

        private MapGeneratorDef CurrentMapGenerator
        {
            get
            {
                if (MapGeneratorField == null)
                {
                    return null;
                }

                return MapGeneratorField.GetValue(this) as MapGeneratorDef;
            }
            set
            {
                if (MapGeneratorField != null)
                {
                    MapGeneratorField.SetValue(this, value);
                }
            }
        }

        private PlanetLayerDef CurrentLayer
        {
            get
            {
                if (LayerDefField == null)
                {
                    return null;
                }

                return LayerDefField.GetValue(this) as PlanetLayerDef;
            }
            set
            {
                if (LayerDefField != null)
                {
                    LayerDefField.SetValue(this, value);
                }
            }
        }

        public override bool Valid()
        {
            EnsureDefaults();

            // Asteroid starts intentionally require the finished RDF Genes vacuum gene.
            // The rest of RDF Biomes remains independent of RDF Genes.
            GeneDef vacuumGene = DefDatabase<GeneDef>.GetNamedSilentFail("RDF_Gene_VacuumProofDoll");

            return base.Valid()
                && CurrentMapGenerator != null
                && CurrentLayer != null
                && ModsConfig.BiotechActive
                && vacuumGene != null;
        }

        public override void DoEditInterface(Listing_ScenEdit listing)
        {
            EnsureDefaults();

            Rect rect = listing.GetScenPartRect(this, RowHeight);
            MapGeneratorDef current = CurrentMapGenerator;
            string buttonLabel = current != null
                ? current.LabelCap
                : "Choose asteroid map";

            if (!Widgets.ButtonText(rect, buttonLabel))
            {
                return;
            }

            List<FloatMenuOption> options = new List<FloatMenuOption>();

            for (int i = 0; i < AllowedMapGenerators.Length; i++)
            {
                MapGeneratorDef def = DefDatabase<MapGeneratorDef>.GetNamedSilentFail(AllowedMapGenerators[i]);
                if (def == null)
                {
                    continue;
                }

                MapGeneratorDef localDef = def;
                string label = DisplayLabel(localDef);

                options.Add(new FloatMenuOption(label, delegate
                {
                    CurrentMapGenerator = localDef;
                    EnsureOrbitLayer();
                }));
            }

            if (options.Count == 0)
            {
                Messages.Message(
                    "RDF Biomes could not find any Odyssey asteroid map generators.",
                    MessageTypeDefOf.RejectInput,
                    historical: false);
                return;
            }

            Find.WindowStack.Add(new FloatMenu(options));
        }

        public override void Randomize()
        {
            EnsureDefaults();

            List<MapGeneratorDef> available = new List<MapGeneratorDef>();
            for (int i = 0; i < AllowedMapGenerators.Length; i++)
            {
                MapGeneratorDef def = DefDatabase<MapGeneratorDef>.GetNamedSilentFail(AllowedMapGenerators[i]);
                if (def != null)
                {
                    available.Add(def);
                }
            }

            if (available.Count > 0)
            {
                CurrentMapGenerator = available.RandomElement();
            }

            EnsureOrbitLayer();
        }

        public override bool CanCoexistWith(ScenPart other)
        {
            // One forced start-map choice at a time.
            if (other is ScenPart_ForcedMap)
            {
                return false;
            }

            return base.CanCoexistWith(other);
        }

        public override string Summary(Scenario scen)
        {
            EnsureDefaults();
            MapGeneratorDef current = CurrentMapGenerator;
            return current == null
                ? "Asteroid starting map"
                : "Starting map: " + DisplayLabel(current);
        }

        private void EnsureDefaults()
        {
            if (CurrentMapGenerator == null)
            {
                CurrentMapGenerator =
                    DefDatabase<MapGeneratorDef>.GetNamedSilentFail("RDF_RubberiumAsteroid")
                    ?? DefDatabase<MapGeneratorDef>.GetNamedSilentFail("Asteroid");
            }

            EnsureOrbitLayer();
        }

        private void EnsureOrbitLayer()
        {
            if (CurrentLayer != null && CurrentLayer.defName == "Orbit")
            {
                return;
            }

            PlanetLayerDef orbit = DefDatabase<PlanetLayerDef>.GetNamedSilentFail("Orbit");
            if (orbit != null)
            {
                CurrentLayer = orbit;
            }
        }

        private static string DisplayLabel(MapGeneratorDef def)
        {
            if (def == null)
            {
                return "Unknown asteroid";
            }

            switch (def.defName)
            {
                case "Asteroid":
                    return "Vanilla resource asteroid";
                case "AsteroidBasic":
                    return "Vanilla basic asteroid";
                case "RDF_RubberiumAsteroid":
                    return "RDF Rubberium asteroid";
                case "RDF_LatexCoreAsteroid":
                    return "RDF Latex Core asteroid";
                default:
                    return def.LabelCap;
            }
        }
    }
}

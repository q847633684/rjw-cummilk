using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RDF.Biomes.Wildlife
{
    public static class RubberizedWildlifeUtility
    {
        private static HediffDef markerDef;
        private static readonly Dictionary<Graphic, Graphic> HorseGraphicCache = new Dictionary<Graphic, Graphic>();

        private static readonly HashSet<string> RdfBiomes = new HashSet<string>
        {
            "RDF_RubberizedWastes",
            "RDF_LatexMarsh",
            "RDF_RubberCrystalFields"
        };

        // Exact vanilla wildlife roster currently used by the three RDF planetary biomes.
        // Horse is marker-enabled now even though its custom sprite is intentionally pending.
        private static readonly HashSet<string> SupportedRaces = new HashSet<string>
        {
            "Fox_Red",
            "Hare",
            "Deer",
            "Turkey",
            "Emu",
            "Wolf_Timber",
            "Rat",
            "Ibex",
            "Iguana",
            "Muffalo",
            "Horse",
            "Thrumbo"
        };

        public static HediffDef MarkerDef
        {
            get
            {
                if (markerDef == null)
                {
                    markerDef = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_RubberizedWildlife");
                }
                return markerDef;
            }
        }

        public static bool IsSupported(Pawn pawn)
        {
            return pawn != null
                && pawn.RaceProps != null
                && pawn.RaceProps.Animal
                && pawn.def != null
                && SupportedRaces.Contains(pawn.def.defName);
        }

        public static bool HasMarker(Pawn pawn)
        {
            HediffDef def = MarkerDef;
            return pawn != null
                && def != null
                && pawn.health != null
                && pawn.health.hediffSet != null
                && pawn.health.hediffSet.HasHediff(def);
        }

        /// <summary>
        /// Only unowned/wild animals are converted when they spawn on an RDF map.
        /// Player/visitor/caravan animals entering an RDF map are deliberately ignored.
        /// Once a wild animal has the marker, it persists normally through saves/taming/travel.
        /// </summary>
        public static void TryMarkWildSpawn(Pawn pawn, Map map)
        {
            if (pawn == null || map == null || map.Biome == null)
            {
                return;
            }

            if (!IsSupported(pawn))
            {
                return;
            }

            // Wild animals have no faction. This prevents existing colony/caravan animals
            // from becoming rubberized merely by visiting an RDF biome.
            if (pawn.Faction != null)
            {
                return;
            }

            if (!RdfBiomes.Contains(map.Biome.defName))
            {
                return;
            }

            HediffDef def = MarkerDef;
            if (def == null || HasMarker(pawn))
            {
                return;
            }

            pawn.health.AddHediff(def);
            pawn.Drawer?.renderer?.SetAllGraphicsDirty();
        }

        private static string RubberGraphicPathForMarked(Pawn pawn)
        {
            if (pawn == null || pawn.def == null)
                return null;

            switch (pawn.def.defName)
            {
                case "Fox_Red":
                    return "RDF/Animals/Fox_Red/Fox_Red";
                case "Hare":
                    return "RDF/Animals/Hare/Hare";
                case "Deer":
                    return pawn.gender == Gender.Male
                        ? "RDF/Animals/DeerMale/DeerMale"
                        : "RDF/Animals/DeerFemale/DeerFemale";
                case "Turkey":
                    return pawn.gender == Gender.Female
                        ? "RDF/Animals/TurkeyHen/TurkeyHen"
                        : "RDF/Animals/TurkeyTom/TurkeyTom";
                case "Emu":
                    return "RDF/Animals/Emu/Emu";
                case "Wolf_Timber":
                    return "RDF/Animals/Wolf_Timber/Wolf_Timber";
                case "Rat":
                    return "RDF/Animals/Rat/Rat";
                case "Ibex":
                    return pawn.gender == Gender.Male
                        ? "RDF/Animals/IbexMale/IbexMale"
                        : "RDF/Animals/IbexFemale/IbexFemale";
                case "Iguana":
                    return "RDF/Animals/Iguana/Iguana";
                case "Muffalo":
                    return "RDF/Animals/Muffalo/Muffalo";
                case "Thrumbo":
                    return "RDF/Animals/Thrumbo/Thrumbo";
                case "Horse":
                    // Horse is recolored from the exact runtime-selected vanilla Graphic instead.
                    return null;
                default:
                    return null;
            }
        }

        public static string RubberGraphicPathFor(Pawn pawn)
        {
            if (!IsSupported(pawn) || !HasMarker(pawn))
                return null;
            return RubberGraphicPathForMarked(pawn);
        }

        public static Graphic RubberGraphicFor(Pawn pawn, Graphic original)
        {
            if (pawn == null || original == null)
            {
                return original;
            }

            PawnRenderer renderer = pawn.Drawer?.renderer;
            if (renderer == null || renderer.CurRotDrawMode != RotDrawMode.Fresh)
            {
                return original;
            }

            // GraphicFor runs for every rendered body. Reject humans and unsupported animals
            // before any Hediff lookup, then resolve the persistent RDF marker exactly once.
            if (!IsSupported(pawn) || !HasMarker(pawn))
            {
                return original;
            }

            // Horse intentionally keeps the exact currently selected vanilla Horse/Horse1..Horse6
            // graphic and only changes its draw colors. This preserves vanilla geometry, variation,
            // orientation, masks and draw size without shipping a guessed replacement sprite.
            if (pawn.def.defName == "Horse")
            {
                Graphic rubberHorse;
                if (!HorseGraphicCache.TryGetValue(original, out rubberHorse))
                {
                    Color neonRose = new Color(1.00f, 0.10f, 0.52f, 1f);
                    Color violetBlack = new Color(0.20f, 0.015f, 0.28f, 1f);
                    rubberHorse = original.GetColoredVersion(original.Shader, neonRose, violetBlack);
                    HorseGraphicCache[original] = rubberHorse;
                }
                return rubberHorse ?? original;
            }

            string path = RubberGraphicPathForMarked(pawn);
            if (path.NullOrEmpty())
            {
                return original;
            }

            // The approved sprites already contain their final neon latex colors.
            // Cutout avoids vanilla animal color/mask tinting from recoloring them again.
            return GraphicDatabase.Get<Graphic_Multi>(
                path,
                ShaderDatabase.Cutout,
                original.drawSize,
                Color.white);
        }
    }
}

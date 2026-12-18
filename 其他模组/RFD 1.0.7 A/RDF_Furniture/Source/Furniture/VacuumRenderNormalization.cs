using RimWorld;
using UnityEngine;
using Verse;

namespace RDF.Furniture
{
    public static class VacuumRenderUtility
    {
        // Set only while Building_VacuumCube explicitly renders its held pawn.
        public static Building_VacuumCube ActiveCubeRender;
        // Set only while Building_VacuumBed explicitly redraws a real sleeper.
        public static Building_VacuumBed ActiveBedRender;

        public static bool IsCubeRenderPawn(Pawn pawn)
        {
            return pawn != null
                && ActiveCubeRender != null
                && ActiveCubeRender.Occupant == pawn;
        }

        public static bool ShouldNormalize(Pawn pawn, Building_Bed bed)
        {
            Building_VacuumBed vacuumBed = bed as Building_VacuumBed;
            if (pawn == null || vacuumBed == null)
            {
                return false;
            }

            if (pawn.RaceProps == null || !pawn.RaceProps.Humanlike)
            {
                return false;
            }

            if ((pawn.DevelopmentalStage & DevelopmentalStage.Adult) == 0)
            {
                return false;
            }

            return vacuumBed.IsActualSleeper(pawn)
                && vacuumBed.GetComp<CompVacuumMembrane>() != null;
        }

        public static float NormalizationFactor(Pawn pawn)
        {
            return pawn == null ? 1f : 0.80f;
        }
    }

    public class PawnRenderSubWorker_VacuumBedNormalize : PawnRenderSubWorker
    {
        public override void TransformScale(PawnRenderNode node, PawnDrawParms parms, ref Vector3 scale)
        {
            Pawn pawn = parms.pawn;

            if (VacuumRenderUtility.IsCubeRenderPawn(pawn))
            {
                if (pawn.RaceProps != null
                    && pawn.RaceProps.Humanlike
                    && (pawn.DevelopmentalStage & DevelopmentalStage.Adult) != 0)
                {
                    scale.x *= 0.80f;
                    scale.z *= 0.80f;
                }
                return;
            }

            Building_Bed bed = parms.bed;
            if (bed == null && pawn != null)
            {
                bed = pawn.CurrentBed();
            }

            if (!VacuumRenderUtility.ShouldNormalize(pawn, bed))
            {
                return;
            }

            // V2 deliberately keeps the vanilla sleeper position/slot anchor.
            // Only the visual scale changes; there is no synthetic head/slot offset.
            float factor = VacuumRenderUtility.NormalizationFactor(pawn);
            scale.x *= factor;
            scale.z *= factor;
        }
    }
}

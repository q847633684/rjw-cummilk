using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RDF.Furniture
{
    /// <summary>
    /// RDF Vacuum Bed V2.
    ///
    /// The bed remains a real Building_Bed. Vanilla still owns reservations,
    /// ownership, LayDown jobs, sleeper slot positions, and sleeper rendering.
    /// The RDF building only adds the taut foreground membrane.
    ///
    /// This is deliberately analogous to the successful Vacuum Cube layering:
    /// bed/backing -> vanilla sleeper -> taut foreground membrane.
    /// </summary>
    public class Building_VacuumBed : Building_Bed
    {
        private Material tautMembraneMaterial;

        public bool PowerAvailable
        {
            get
            {
                CompPowerTrader power = GetComp<CompPowerTrader>();
                return power == null || power.PowerOn;
            }
        }

        public bool IsActualSleeper(Pawn pawn)
        {
            if (pawn == null || !pawn.Spawned || pawn.Map != Map)
            {
                return false;
            }

            if (pawn.CurrentBed() != this)
            {
                return false;
            }

            if (pawn.GetPosture() == PawnPosture.Standing)
            {
                return false;
            }

            return SleepingSlotIndexFor(pawn) >= 0;
        }

        public int SleepingSlotIndexFor(Pawn pawn)
        {
            if (pawn == null)
            {
                return -1;
            }

            int slots = SleepingSlotsCount;
            for (int i = 0; i < slots; i++)
            {
                if (GetSleepingSlotPos(i) == pawn.Position)
                {
                    return i;
                }
            }

            return -1;
        }

        private bool IsEligibleSealedAdult(Pawn pawn)
        {
            if (!PowerAvailable || !IsActualSleeper(pawn))
            {
                return false;
            }

            if (pawn.RaceProps == null || !pawn.RaceProps.Humanlike)
            {
                return false;
            }

            return (pawn.DevelopmentalStage & DevelopmentalStage.Adult) != 0;
        }

        private Material TautMembraneMaterial
        {
            get
            {
                if (tautMembraneMaterial == null)
                {
                    tautMembraneMaterial = MaterialPool.MatFrom(
                        "RDF/VacuumBeds/PawnVacuumFilm",
                        ShaderDatabase.TransparentPostLight
                    );
                    // Draw after the explicitly rendered pawn and normal transparent
                    // pawn extras. This is the bed equivalent of the Cube front layer.
                    tautMembraneMaterial.renderQueue = 4010;
                }
                return tautMembraneMaterial;
            }
        }

        private void DrawTautMembrane(Pawn pawn)
        {
            if (!IsEligibleSealedAdult(pawn))
            {
                return;
            }

            int slotIndex = SleepingSlotIndexFor(pawn);
            if (slotIndex < 0)
            {
                return;
            }

            // The vanilla sleeping slot is a head-end anchor, not the visual
            // centre of the mattress. Using it as the film centre pushes the
            // capsule about one cell beyond the headboard.
            //
            // Use the building's real draw centre for the longitudinal axis and
            // preserve only the slot's LEFT/RIGHT lane component. This keeps 1P
            // centred and puts each 2P film directly over its own mattress panel,
            // independent of bed rotation.
            Vector3 bedCenter = DrawPos;
            Vector3 slotWorld = GetSleepingSlotPos(slotIndex).ToVector3Shifted();
            IntVec3 facingCell = Rotation.FacingCell;
            Vector3 forward = new Vector3(facingCell.x, 0f, facingCell.z);
            Vector3 right = new Vector3(forward.z, 0f, -forward.x);
            float lateral = Vector3.Dot(slotWorld - bedCenter, right);

            Vector3 drawPos = bedCenter + right * lateral;
            drawPos.y = pawn.DrawPos.y + 0.09f;

            // Start slightly larger than the mattress lane so common HAR/custom
            // ears, tails and oversized body graphics stay under the film. Then
            // expand further for genuinely larger pawns using BodySize, following
            // the same safe BodySize-driven pattern used by the supplied basis mods.
            // Keep hard caps so a giant pawn cannot recreate the old huge floating
            // capsule problem.
            float bodySize = Mathf.Max(1f, pawn.BodySize);
            float bodyScale = Mathf.Clamp(Mathf.Sqrt(bodySize), 1f, 1.22f);
            float filmWidth = Mathf.Clamp(1.36f * bodyScale, 1.36f, 1.66f);
            float filmLength = Mathf.Clamp(1.50f * bodyScale, 1.50f, 1.78f);

            Quaternion rotation = Quaternion.AngleAxis(Rotation.AsAngle, Vector3.up);
            Vector3 scale = new Vector3(filmWidth, 1f, filmLength);
            Matrix4x4 matrix = Matrix4x4.TRS(drawPos, rotation, scale);
            Graphics.DrawMesh(MeshPool.plane10, matrix, TautMembraneMaterial, 0);
        }

        public override void DynamicDrawPhaseAt(DrawPhase drawPhase, Vector3 drawLoc, bool flip = false)
        {
            // RimWorld 1.6 owns sleeper rendering. Never recursively render the
            // sleeper from inside the building draw pass; that can re-enter the
            // PawnRenderTree while its internal queue is already in use.
            base.DynamicDrawPhaseAt(drawPhase, drawLoc, flip);

            // Only add the RDF taut foreground membrane. The sleeping pawn is
            // rendered exactly once by vanilla via bed_showSleeperBody=true.
            foreach (Pawn pawn in CurOccupants)
            {
                if (IsActualSleeper(pawn))
                {
                    DrawTautMembrane(pawn);
                }
            }
        }
    }
}

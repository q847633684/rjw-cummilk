using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RDF.Furniture
{
    public class CompProperties_VacuumMembrane : CompProperties
    {
        public string membraneTexPath;
        public string unpoweredTexPath;
        public string readyTexPath;
        public string sealedTexPath;
        public float widthPadding = 0.06f;
        public float lengthPadding = 0.06f;
        public float forwardOffset = 0f;

        public CompProperties_VacuumMembrane()
        {
            compClass = typeof(CompVacuumMembrane);
        }
    }

    public enum VacuumMembraneState
    {
        None,
        Unpowered,
        Ready,
        Sealed
    }

    public class CompVacuumMembrane : ThingComp
    {
        private readonly Dictionary<string, Material> materialCache = new Dictionary<string, Material>();
        private readonly Dictionary<Pawn, int> trackedSleepTicks = new Dictionary<Pawn, int>();
        private readonly HashSet<Pawn> currentSleepers = new HashSet<Pawn>();
        private readonly List<Pawn> endedSleepers = new List<Pawn>();
        private int moodSampleTicks;

        public CompProperties_VacuumMembrane Props
        {
            get { return (CompProperties_VacuumMembrane)props; }
        }

        private Building_VacuumBed VacuumBed
        {
            get { return parent as Building_VacuumBed; }
        }

        private Material MaterialFor(string texPath)
        {
            if (string.IsNullOrEmpty(texPath))
            {
                return null;
            }

            Material material;
            if (!materialCache.TryGetValue(texPath, out material) || material == null)
            {
                material = MaterialPool.MatFrom(texPath, ShaderDatabase.TransparentPostLight);
                materialCache[texPath] = material;
            }

            // Bed-level state graphic stays below the pawn-render membrane.
            material.renderQueue = 3990;
            return material;
        }

        private int OccupantCount(Building_VacuumBed bed)
        {
            int count = 0;
            foreach (Pawn pawn in bed.CurOccupants)
            {
                if (bed.IsActualSleeper(pawn))
                {
                    count++;
                }
            }
            return count;
        }

        private VacuumMembraneState CurrentState(Building_VacuumBed bed, out int occupants)
        {
            occupants = OccupantCount(bed);
            bool hasStateSet = !string.IsNullOrEmpty(Props.unpoweredTexPath)
                || !string.IsNullOrEmpty(Props.readyTexPath)
                || !string.IsNullOrEmpty(Props.sealedTexPath);

            bool powerOn = bed.PowerAvailable;

            if (hasStateSet)
            {
                if (!powerOn)
                {
                    return VacuumMembraneState.Unpowered;
                }

                if (occupants > 0)
                {
                    return VacuumMembraneState.Sealed;
                }

                return VacuumMembraneState.Ready;
            }

            if (!powerOn || occupants == 0)
            {
                return VacuumMembraneState.None;
            }

            return VacuumMembraneState.Sealed;
        }

        private string TextureForState(VacuumMembraneState state)
        {
            switch (state)
            {
                case VacuumMembraneState.Unpowered:
                    return string.IsNullOrEmpty(Props.unpoweredTexPath) ? Props.membraneTexPath : Props.unpoweredTexPath;
                case VacuumMembraneState.Ready:
                    return string.IsNullOrEmpty(Props.readyTexPath) ? Props.membraneTexPath : Props.readyTexPath;
                case VacuumMembraneState.Sealed:
                    // V2: the taut seal itself is per-pawn in the pawn render tree.
                    // The building layer remains the ready/backing membrane.
                    if (!string.IsNullOrEmpty(Props.readyTexPath))
                    {
                        return Props.readyTexPath;
                    }
                    return null;
                default:
                    return null;
            }
        }

        public override void CompTick()
        {
            base.CompTick();

            moodSampleTicks++;
            if (moodSampleTicks < 250)
            {
                return;
            }
            moodSampleTicks = 0;

            Building_VacuumBed bed = VacuumBed;
            if (bed == null)
            {
                return;
            }

            currentSleepers.Clear();

            foreach (Pawn pawn in bed.CurOccupants)
            {
                if (!bed.IsActualSleeper(pawn) || !VacuumMoodUtility.IsEligibleAdult(pawn))
                {
                    continue;
                }

                currentSleepers.Add(pawn);

                int ticks;
                trackedSleepTicks.TryGetValue(pawn, out ticks);
                trackedSleepTicks[pawn] = ticks + 250;
            }

            endedSleepers.Clear();
            foreach (KeyValuePair<Pawn, int> pair in trackedSleepTicks)
            {
                if (!currentSleepers.Contains(pair.Key))
                {
                    endedSleepers.Add(pair.Key);
                }
            }

            for (int i = 0; i < endedSleepers.Count; i++)
            {
                Pawn pawn = endedSleepers[i];
                int ticks = trackedSleepTicks[pawn];
                trackedSleepTicks.Remove(pawn);

                if (ticks >= 2500)
                {
                    VacuumMoodUtility.ApplyThought(pawn, VacuumMoodContext.BedSleep);
                }
            }
        }

        public override void PostDraw()
        {
            base.PostDraw();

            Building_VacuumBed bed = VacuumBed;
            if (bed == null)
            {
                return;
            }

            int occupants;
            VacuumMembraneState state = CurrentState(bed, out occupants);
            if (state == VacuumMembraneState.None)
            {
                return;
            }

            string texPath = TextureForState(state);
            if (string.IsNullOrEmpty(texPath))
            {
                return;
            }

            Material material = MaterialFor(texPath);
            if (material == null)
            {
                return;
            }

            Vector3 drawPos = parent.DrawPos;
            drawPos.y += 0.58f;

            if (Props.forwardOffset != 0f)
            {
                drawPos += new Vector3(
                    parent.Rotation.FacingCell.x * Props.forwardOffset,
                    0f,
                    parent.Rotation.FacingCell.z * Props.forwardOffset
                );
            }

            float width = parent.def.size.x;
            float length = parent.def.size.z;

            if (parent.Graphic != null)
            {
                width = parent.Graphic.drawSize.x;
                length = parent.Graphic.drawSize.y;
            }

            width += Props.widthPadding;
            length += Props.lengthPadding;

            Matrix4x4 matrix = Matrix4x4.TRS(
                drawPos,
                Quaternion.AngleAxis(parent.Rotation.AsAngle, Vector3.up),
                new Vector3(width, 1f, length)
            );

            Graphics.DrawMesh(MeshPool.plane10, matrix, material, 0);
        }

        public override string CompInspectStringExtra()
        {
            Building_VacuumBed bed = VacuumBed;
            if (bed == null)
            {
                return null;
            }

            int occupants;
            VacuumMembraneState state = CurrentState(bed, out occupants);
            string text = "Vacuum bed state: " + state.ToString().ToLowerInvariant()
                + " | occupied slots: " + occupants + "/" + bed.SleepingSlotsCount;

            for (int i = 0; i < bed.SleepingSlotsCount; i++)
            {
                Pawn found = null;
                foreach (Pawn pawn in bed.CurOccupants)
                {
                    if (bed.IsActualSleeper(pawn) && bed.SleepingSlotIndexFor(pawn) == i)
                    {
                        found = pawn;
                        break;
                    }
                }

                if (found != null)
                {
                    text += "\nSlot " + (i + 1) + ": " + found.LabelShort;
                    if (VacuumRenderUtility.ShouldNormalize(found, bed))
                    {
                        text += " (render x0.80)";
                    }
                }
            }

            return text;
        }
    }
}

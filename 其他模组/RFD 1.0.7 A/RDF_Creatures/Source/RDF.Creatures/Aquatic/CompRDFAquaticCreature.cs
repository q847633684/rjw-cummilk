using RimWorld;
using Verse;

namespace RDF.Creatures
{
    public class CompProperties_RDFAquaticCreature : CompProperties
    {
        public bool waterOnly;
        public float landMoveFactor = 0.25f;
        public bool landCanKill;
        public string landHediffDefName;
        public float landSeverityPerRareTick;

        public CompProperties_RDFAquaticCreature()
        {
            compClass = typeof(CompRDFAquaticCreature);
        }
    }

    /// <summary>
    /// Shared persistent state for Siren/Jellyray aquatic behavior.
    ///
    /// v0.17a deliberately relies on RimWorld 1.6's native animal water pathing
    /// (RaceProperties.waterSeeker + waterCellCost) instead of replacing pathfinding.
    /// This comp only maintains RDF-specific land/water state and the optional
    /// nonlethal land penalty. A stricter water-only Jellyray pass can reuse it later.
    /// </summary>
    public class CompRDFAquaticCreature : ThingComp
    {
        private IntVec3 preferredWaterCell = IntVec3.Invalid;
        private bool hasPreferredWaterCell;
        private bool lastKnownInWater;

        private Pawn Pawn => parent as Pawn;
        public CompProperties_RDFAquaticCreature Props => (CompProperties_RDFAquaticCreature)props;
        public bool HasPreferredWaterCell => hasPreferredWaterCell && preferredWaterCell.IsValid;
        public IntVec3 PreferredWaterCell => preferredWaterCell;
        public bool InWater => lastKnownInWater;

        public void SetPreferredWaterCell(IntVec3 cell)
        {
            preferredWaterCell = cell;
            hasPreferredWaterCell = cell.IsValid;
        }

        public void ClearPreferredWaterCell()
        {
            preferredWaterCell = IntVec3.Invalid;
            hasPreferredWaterCell = false;
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            UpdateAquaticState();
        }

        public override void CompTickRare()
        {
            base.CompTickRare();
            UpdateAquaticState();
        }

        private void UpdateAquaticState()
        {
            Pawn pawn = Pawn;
            if (pawn == null || !pawn.Spawned || pawn.Map == null || !pawn.Position.IsValid)
                return;

            TerrainDef terrain = pawn.Position.GetTerrain(pawn.Map);
            bool inWater = terrain != null && terrain.IsWater;
            lastKnownInWater = inWater;

            HediffDef landDef = string.IsNullOrEmpty(Props.landHediffDefName)
                ? null
                : DefDatabase<HediffDef>.GetNamedSilentFail(Props.landHediffDefName);

            if (landDef == null)
                return;

            Hediff existing = pawn.health?.hediffSet?.GetFirstHediffOfDef(landDef);
            if (inWater)
            {
                if (existing != null)
                    pawn.health.RemoveHediff(existing);
            }
            else
            {
                if (existing == null)
                {
                    pawn.health.AddHediff(landDef);
                    existing = pawn.health.hediffSet.GetFirstHediffOfDef(landDef);
                }

                // Used by water-only creatures such as the Jellyray. Siren leaves this at 0,
                // so the already-working nonlethal Siren land behavior is unchanged.
                if (Props.landCanKill && Props.landSeverityPerRareTick > 0f && existing != null)
                    existing.Severity += Props.landSeverityPerRareTick;
            }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref preferredWaterCell, "rdfPreferredWaterCell", IntVec3.Invalid);
            Scribe_Values.Look(ref hasPreferredWaterCell, "rdfHasPreferredWaterCell", false);
            Scribe_Values.Look(ref lastKnownInWater, "rdfLastKnownInWater", false);
        }

        public override string CompInspectStringExtra()
        {
            Pawn pawn = Pawn;
            if (pawn == null || !pawn.Spawned)
                return null;

            if (lastKnownInWater)
                return "Aquatic state: in water";

            if (Props.waterOnly)
                return "Aquatic state: stranded on land";

            return "Aquatic state: on land (movement reduced)";
        }
    }
}

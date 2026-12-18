using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RDF.Furniture
{
    // 2x1 low-power automatic processing door.
    // The building deliberately inherits RimWorld's vanilla Building_MultiTileDoor,
    // so room separation, door opening/closing, pathing and multi-cell support-door
    // behavior remain vanilla. RDF only adds the crossing treatment and mode UI.
    // It inspects only its own two occupied cells every three ticks, and a pawn
    // can trigger it only on a fresh entry after fully leaving the door cells.
    [StaticConstructorOnStartup]
    public class Building_RDFCoatingDeconGate : Building_MultiTileDoor
    {
        private const int ScanIntervalTicks = 3;
        private const int EffectDurationTicks = 75;

        // 0 = coat +1, 1 = remove one, 2 = full decontamination, 3 = full coat.
        private int gateMode;

        // Access defaults intentionally preserve the approved/vanilla-like p3 behavior.
        private bool allowColonists = true;
        private bool allowStrangers = true;
        private bool allowEnemies = false;

        // 0 = two-way, 1 = opposite-facing side -> facing side, 2 = reverse.
        private int directionMode;

        private HashSet<int> pawnsInsidePrevious = new HashSet<int>();
        private HashSet<int> pawnsInsideCurrent = new HashSet<int>();

        private int effectTicks;
        private bool effectUsesCoatingColor;
        private Color effectColor = RDFLatexCoatingRenderUtility.FallbackPurple;
        private int lastEffectDrawFrame = -1;

        private static Graphic coatReadyGraphic;
        private static Graphic coatUnpoweredGraphic;
        private static Graphic deconReadyGraphic;
        private static Graphic deconUnpoweredGraphic;

        private static readonly Vector2 GateDrawSize = new Vector2(2.0f, 1.0f);
        private static readonly Vector2 MistDrawSize = new Vector2(2.55f, 1.70f);

        public bool IsPowered
        {
            get
            {
                CompPowerTrader power = GetComp<CompPowerTrader>();
                return power == null || power.PowerOn;
            }
        }

        private int SafeMode
        {
            get
            {
                if (gateMode < 0 || gateMode > 3)
                {
                    gateMode = 0;
                }
                return gateMode;
            }
        }

        private string ModeLabel
        {
            get
            {
                if (SafeMode == 1) return "Decoat -1 stage";
                if (SafeMode == 2) return "Full decoat";
                if (SafeMode == 3) return "Full coat";
                return "Coat +1 stage";
            }
        }

        private string ModeDescription
        {
            get
            {
                if (SafeMode == 1)
                {
                    return "Each eligible humanlike pawn passing through the door has exactly one liquid-latex coating stage removed.";
                }
                if (SafeMode == 2)
                {
                    return "Each eligible humanlike pawn passing through the door has its entire liquid-latex coating removed.";
                }
                if (SafeMode == 3)
                {
                    return "Each eligible humanlike pawn passing through the door is immediately brought to the full 15-stage liquid-latex coating. This automatic door does not use the Coating Arc cooldown.";
                }
                return "Each eligible humanlike pawn passing through the door gains exactly one liquid-latex coating stage. This automatic door does not use the Coating Arc cooldown.";
            }
        }

        private static Graphic CoatReadyGraphic
        {
            get
            {
                if (coatReadyGraphic == null)
                {
                    coatReadyGraphic = GraphicDatabase.Get<Graphic_Single>(
                        "RDF/Hygiene/CoatingDeconGate_CoatReady",
                        ShaderTypeDefOf.Transparent.Shader,
                        GateDrawSize,
                        Color.white);
                }
                return coatReadyGraphic;
            }
        }

        private static Graphic CoatUnpoweredGraphic
        {
            get
            {
                if (coatUnpoweredGraphic == null)
                {
                    coatUnpoweredGraphic = GraphicDatabase.Get<Graphic_Single>(
                        "RDF/Hygiene/CoatingDeconGate_CoatUnpowered",
                        ShaderTypeDefOf.Transparent.Shader,
                        GateDrawSize,
                        Color.white);
                }
                return coatUnpoweredGraphic;
            }
        }

        private static Graphic DeconReadyGraphic
        {
            get
            {
                if (deconReadyGraphic == null)
                {
                    deconReadyGraphic = GraphicDatabase.Get<Graphic_Single>(
                        "RDF/Hygiene/CoatingDeconGate_DeconReady",
                        ShaderTypeDefOf.Transparent.Shader,
                        GateDrawSize,
                        Color.white);
                }
                return deconReadyGraphic;
            }
        }

        private static Graphic DeconUnpoweredGraphic
        {
            get
            {
                if (deconUnpoweredGraphic == null)
                {
                    deconUnpoweredGraphic = GraphicDatabase.Get<Graphic_Single>(
                        "RDF/Hygiene/CoatingDeconGate_DeconUnpowered",
                        ShaderTypeDefOf.Transparent.Shader,
                        GateDrawSize,
                        Color.white);
                }
                return deconUnpoweredGraphic;
            }
        }

        public override Graphic Graphic
        {
            get
            {
                if (SafeMode == 0 || SafeMode == 3)
                {
                    return IsPowered ? CoatReadyGraphic : CoatUnpoweredGraphic;
                }
                return IsPowered ? DeconReadyGraphic : DeconUnpoweredGraphic;
            }
        }

        private bool IsHumanlikeDoorSubject(Pawn pawn)
        {
            return pawn != null && pawn.RaceProps != null && pawn.RaceProps.Humanlike;
        }

        private bool PawnIsInsideDoor(Pawn pawn)
        {
            if (pawn == null || !Spawned || Map == null)
            {
                return false;
            }

            CellRect rect = GenAdj.OccupiedRect(this);
            return rect.Contains(pawn.Position);
        }

        private int PawnAccessGroup(Pawn pawn)
        {
            // 0 = colonist/player faction, 1 = stranger/non-hostile, 2 = enemy.
            if (pawn != null && pawn.Faction == Faction.OfPlayer)
            {
                return 0;
            }
            if (pawn != null && pawn.HostileTo(this))
            {
                return 2;
            }
            return 1;
        }

        private bool AccessAllows(Pawn pawn)
        {
            int group = PawnAccessGroup(pawn);
            if (group == 0) return allowColonists;
            if (group == 2) return allowEnemies;
            return allowStrangers;
        }

        private bool DirectionAllows(Pawn pawn)
        {
            if (directionMode <= 0 || pawn == null || !Spawned || Map == null)
            {
                return true;
            }

            if (PawnIsInsideDoor(pawn))
            {
                // Never trap a pawn if settings change while it occupies a door cell.
                return true;
            }

            CellRect rect = GenAdj.OccupiedRect(this);
            Vector3 center = rect.CenterVector3;
            IntVec3 facing = Rotation.FacingCell;
            float dx = pawn.Position.x - center.x;
            float dz = pawn.Position.z - center.z;
            float side = dx * facing.x + dz * facing.z;

            // A pawn directly beside the long edge can be exactly centered on the
            // axis. Do not deadlock ambiguous/perpendicular approaches; the normal
            // adjacent approach on either passage side produces a clear +/- value.
            if (Mathf.Abs(side) < 0.10f)
            {
                return true;
            }

            if (directionMode == 1)
            {
                return side < 0f;
            }
            return side > 0f;
        }

        private bool RDFAllowsDoorUse(Pawn pawn)
        {
            if (!IsHumanlikeDoorSubject(pawn))
            {
                return base.PawnCanOpen(pawn);
            }

            if (PawnIsInsideDoor(pawn))
            {
                return true;
            }

            if (!pawn.CanOpenDoors)
            {
                return false;
            }

            return AccessAllows(pawn) && DirectionAllows(pawn);
        }

        public override bool PawnCanOpen(Pawn pawn)
        {
            return RDFAllowsDoorUse(pawn);
        }

        public override bool BlocksPawn(Pawn pawn)
        {
            if (IsHumanlikeDoorSubject(pawn) && !PawnIsInsideDoor(pawn)
                && (!AccessAllows(pawn) || !DirectionAllows(pawn)))
            {
                // Unlike vanilla faction access, this remains a real access barrier
                // while the door happens to be open for somebody else.
                return true;
            }
            return base.BlocksPawn(pawn);
        }

        private void NotifyAccessSettingsChanged()
        {
            if (!Spawned || Map == null || Map.reachability == null)
            {
                return;
            }

            // Access/direction changes are infrequent player actions. Clearing the
            // reachability cache here avoids stale routing without adding any tick cost.
            Map.reachability.ClearCache();
        }

        private string CardinalName(IntVec3 direction)
        {
            if (direction.x > 0) return "East";
            if (direction.x < 0) return "West";
            if (direction.z > 0) return "North";
            return "South";
        }

        private string DirectionLabel
        {
            get
            {
                if (directionMode <= 0)
                {
                    return "Two-way";
                }

                IntVec3 forward = Rotation.FacingCell;
                IntVec3 backward = new IntVec3(-forward.x, 0, -forward.z);
                if (directionMode == 1)
                {
                    return CardinalName(backward) + " -> " + CardinalName(forward);
                }
                return CardinalName(forward) + " -> " + CardinalName(backward);
            }
        }

        protected override void Tick()
        {
            base.Tick();

            if (effectTicks > 0)
            {
                effectTicks--;
            }

            if (!Spawned || Map == null || Find.TickManager == null)
            {
                return;
            }

            int now = Find.TickManager.TicksGame;
            if ((now + thingIDNumber) % ScanIntervalTicks != 0)
            {
                return;
            }

            ScanOccupiedCells();
        }

        private void ScanOccupiedCells()
        {
            if (pawnsInsideCurrent == null)
            {
                pawnsInsideCurrent = new HashSet<int>();
            }
            if (pawnsInsidePrevious == null)
            {
                pawnsInsidePrevious = new HashSet<int>();
            }

            pawnsInsideCurrent.Clear();
            CellRect rect = GenAdj.OccupiedRect(this);

            foreach (IntVec3 cell in rect)
            {
                List<Thing> things = Map.thingGrid.ThingsListAt(cell);
                for (int i = 0; i < things.Count; i++)
                {
                    Pawn pawn = things[i] as Pawn;
                    if (pawn == null || !RDFLatexCoatingUtility.Eligible(pawn))
                    {
                        continue;
                    }

                    int id = pawn.thingIDNumber;
                    if (!pawnsInsideCurrent.Add(id))
                    {
                        continue;
                    }

                    // Power is checked only for treatment. We still record a pawn as
                    // being inside while unpowered, so switching power on cannot zap a
                    // pawn who is already standing in the doorway; they must leave and
                    // cross it again.
                    if (!pawnsInsidePrevious.Contains(id) && IsPowered)
                    {
                        ProcessEnteringPawn(pawn);
                    }
                }
            }

            HashSet<int> swap = pawnsInsidePrevious;
            pawnsInsidePrevious = pawnsInsideCurrent;
            pawnsInsideCurrent = swap;
        }

        private void ProcessEnteringPawn(Pawn pawn)
        {
            if (pawn == null || !RDFLatexCoatingUtility.Eligible(pawn))
            {
                return;
            }

            bool changed = false;
            int mode = SafeMode;

            if (mode == 0 || mode == 3)
            {
                int currentStage = RDFLatexCoatingUtility.CoverageStage(pawn);
                if (currentStage < RDFLatexCoatingUtility.MaxStages)
                {
                    int stagesToApply = mode == 3
                        ? RDFLatexCoatingUtility.MaxStages - currentStage
                        : 1;
                    changed = RDFLatexCoatingUtility.ApplyPoolStages(pawn, stagesToApply);
                    if (changed)
                    {
                        RDFLatexCoatingMoodUtility.ApplyMemory(pawn, LatexCoatingMoodContext.CoatingApplied);
                        effectColor = RDFLatexCoatingRenderUtility.CoatingColor(pawn);
                        effectColor.a = 1f;
                        effectUsesCoatingColor = true;
                    }
                }
            }
            else if (mode == 1)
            {
                if (RDFLatexCoatingUtility.RemoveOneStage(pawn))
                {
                    changed = true;
                    if (RDFLatexCoatingUtility.CoverageStage(pawn) <= 0)
                    {
                        RDFLatexCoatingMoodUtility.ApplyMemory(pawn, LatexCoatingMoodContext.FullRemoval);
                    }
                    else
                    {
                        RDFLatexCoatingMoodUtility.ApplyMemory(pawn, LatexCoatingMoodContext.PartialRemoval);
                    }
                    effectColor = new Color(0.74f, 0.98f, 1.0f, 1f);
                    effectUsesCoatingColor = false;
                }
            }
            else
            {
                if (RDFLatexCoatingUtility.Clear(pawn))
                {
                    changed = true;
                    RDFLatexCoatingMoodUtility.ApplyMemory(pawn, LatexCoatingMoodContext.FullRemoval);
                    effectColor = new Color(0.74f, 0.98f, 1.0f, 1f);
                    effectUsesCoatingColor = false;
                }
            }

            if (changed)
            {
                effectTicks = EffectDurationTicks;
            }
        }

        public override void DynamicDrawPhaseAt(DrawPhase drawPhase, Vector3 drawLoc, bool flip = false)
        {
            base.DynamicDrawPhaseAt(drawPhase, drawLoc, flip);

            if (effectTicks <= 0 || lastEffectDrawFrame == Time.frameCount)
            {
                return;
            }
            lastEffectDrawFrame = Time.frameCount;

            // Three fixed fade levels avoid creating dozens of tint variants in
            // GraphicDatabase during one crossing while still giving a clear pulse.
            float strength = effectTicks > 50 ? 0.78f : (effectTicks > 25 ? 0.52f : 0.28f);

            Color tint = effectColor;
            tint.a = strength;
            string path = effectUsesCoatingColor ? "RDF/Hygiene/CoatingDeconGate_CoatMist" : "RDF/Hygiene/CoatingDeconGate_DeconMist";
            Graphic mist = GraphicDatabase.Get<Graphic_Single>(
                path,
                ShaderTypeDefOf.Transparent.Shader,
                MistDrawSize,
                tint);

            Vector3 mistLoc = drawLoc;
            mistLoc.y = drawLoc.y + 0.12f;
            mist.Draw(mistLoc, Rotation, this);
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo gizmo in base.GetGizmos() ?? new List<Gizmo>())
            {
                yield return gizmo;
            }

            if (Faction != Faction.OfPlayer)
            {
                yield break;
            }

            Command_Action modeCommand = new Command_Action();
            modeCommand.defaultLabel = "Door: " + ModeLabel;
            modeCommand.defaultDesc = ModeDescription + " Pawns trigger only on a fresh crossing after completely leaving the two door cells.";
            modeCommand.icon = TexCommand.DesirePower;
            modeCommand.action = delegate
            {
                gateMode++;
                if (gateMode > 3)
                {
                    gateMode = 0;
                }
            };
            yield return modeCommand;

            Command_Action directionCommand = new Command_Action();
            directionCommand.defaultLabel = "Door direction: " + DirectionLabel;
            directionCommand.defaultDesc = "Cycle between two-way travel and the two one-way directions. Rotate the door to change its forward direction.";
            directionCommand.icon = TexCommand.DesirePower;
            directionCommand.action = delegate
            {
                directionMode++;
                if (directionMode > 2)
                {
                    directionMode = 0;
                }
                NotifyAccessSettingsChanged();
            };
            yield return directionCommand;

            Command_Toggle colonistToggle = new Command_Toggle();
            colonistToggle.defaultLabel = "Allow colonists";
            colonistToggle.defaultDesc = "Allow humanlike pawns of the player faction to open and pass through this RDF door.";
            colonistToggle.icon = TexCommand.DesirePower;
            colonistToggle.isActive = delegate { return allowColonists; };
            colonistToggle.toggleAction = delegate
            {
                allowColonists = !allowColonists;
                NotifyAccessSettingsChanged();
            };
            yield return colonistToggle;

            Command_Toggle strangerToggle = new Command_Toggle();
            strangerToggle.defaultLabel = "Allow strangers";
            strangerToggle.defaultDesc = "Allow non-hostile humanlikes that are not player-faction colonists, including ordinary visitors and other neutral pawns.";
            strangerToggle.icon = TexCommand.DesirePower;
            strangerToggle.isActive = delegate { return allowStrangers; };
            strangerToggle.toggleAction = delegate
            {
                allowStrangers = !allowStrangers;
                NotifyAccessSettingsChanged();
            };
            yield return strangerToggle;

            Command_Toggle enemyToggle = new Command_Toggle();
            enemyToggle.defaultLabel = "Allow enemies";
            enemyToggle.defaultDesc = "Allow hostile humanlikes to deliberately open and pass through this RDF door. Leave this disabled when the door should function as a security barrier.";
            enemyToggle.icon = TexCommand.DesirePower;
            enemyToggle.isActive = delegate { return allowEnemies; };
            enemyToggle.toggleAction = delegate
            {
                allowEnemies = !allowEnemies;
                NotifyAccessSettingsChanged();
            };
            yield return enemyToggle;
        }

        public override string GetInspectString()
        {
            string text = base.GetInspectString();
            if (!string.IsNullOrEmpty(text))
            {
                text += "\n";
            }
            text += "Processing mode: " + ModeLabel;
            text += "\nTravel direction: " + DirectionLabel;
            text += "\nAccess: colonists " + (allowColonists ? "ON" : "OFF")
                + ", strangers " + (allowStrangers ? "ON" : "OFF")
                + ", enemies " + (allowEnemies ? "ON" : "OFF");
            text += "\nVanilla 2x1 sliding-door behavior";
            text += "\nAutomatic on crossing; no coating-preference check";
            return text;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref gateMode, "rdfCoatingDeconGateMode", 0);
            Scribe_Values.Look(ref directionMode, "rdfCoatingDeconGateDirectionMode", 0);
            Scribe_Values.Look(ref allowColonists, "rdfCoatingDeconGateAllowColonists", true);
            Scribe_Values.Look(ref allowStrangers, "rdfCoatingDeconGateAllowStrangers", true);
            Scribe_Values.Look(ref allowEnemies, "rdfCoatingDeconGateAllowEnemies", false);
        }
    }
}

using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;
using RJWQuirks;

namespace ShinyExpansion
{
    public class Building_LatexVacbed : Building
    {
        private bool isSealed;
        private Pawn boundPawn;

        // Empty vs occupied textures (occupied when a pawn is sealed)
        [Unsaved] private Graphic graphicEmpty;
        [Unsaved] private Graphic graphicOccupied;
        [Unsaved] private bool graphicsInited;


        // Random one-shots while a female is sealed (ticks)
        private int nextOccupiedSoundTick;
        private int nextExhibitionTick;
        private const int OccupiedSoundMinInterval = 600;   // 10s at 60tps
        private const int OccupiedSoundMaxInterval = 1800;  // 30s

        public bool IsSealed => this.isSealed;
        public Pawn BoundPawn => this.boundPawn;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref this.isSealed, "isSealed", false);
            Scribe_References.Look(ref this.boundPawn, "boundPawn");
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            LongEventHandler.ExecuteWhenFinished(this.InitGraphics);
        }

        private void InitGraphics()
        {
            if (this.graphicsInited) return;
            this.graphicsInited = true;
            this.graphicEmpty = this.LoadGraphic("Things/Building/Furniture/Vacbed/Vacbed_empty");
            this.graphicOccupied = this.LoadGraphic("Things/Building/Furniture/Vacbed/Vacbed_occupied");
        }

        private Graphic LoadGraphic(string texPath)
        {
            GraphicData gd = new GraphicData();
            if (this.def.graphicData != null)
                gd.CopyFrom(this.def.graphicData);
            gd.texPath = texPath;
            gd.graphicClass = typeof(Graphic_Multi);
            return gd.Graphic;
        }

        public override Graphic Graphic
        {
            get
            {
                if (!this.graphicsInited)
                    this.InitGraphics();
                if (this.isSealed && this.graphicOccupied != null)
                    return this.graphicOccupied;
                return this.graphicEmpty ?? this.DefaultGraphic;
            }
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            Graphic g = this.Graphic;
            if (g == null)
            {
                base.DrawAt(drawLoc, flip);
                return;
            }
            g.Draw(drawLoc, this.Rotation, this);
            // Same soft shadow as XML shadowData (vanilla double-bed volume)
            if (g.ShadowGraphic != null)
                g.ShadowGraphic.Draw(drawLoc, this.Rotation, this);
        }


        public void BindOccupant(Pawn pawn)
        {
            if (pawn == null) return;

            this.boundPawn = pawn;
            this.isSealed = true;

            if (ShinyExpansionDefOf.LatexVacbedSealed != null &&
                pawn.health != null &&
                !pawn.health.hediffSet.HasHediff(ShinyExpansionDefOf.LatexVacbedSealed))
            {
                pawn.health.AddHediff(ShinyExpansionDefOf.LatexVacbedSealed);
            }

            if (pawn.Spawned)
            {
                IntVec3 center = this.OccupiedRect().CenterCell;
                pawn.Position = center;
                pawn.Notify_Teleported(false, true);
                pawn.pather?.StopDead();
            }

            if (pawn.gender == Gender.Female)
                this.ScheduleNextOccupiedSound(immediateWindow: true);
        }

        public void UnbindOccupant()
        {
            Pawn pawn = this.boundPawn;
            this.isSealed = false;
            this.boundPawn = null;

            if (pawn == null || pawn.Destroyed)
                return;

            if (pawn.health?.hediffSet != null && ShinyExpansionDefOf.LatexVacbedSealed != null)
            {
                Hediff sealedH = pawn.health.hediffSet.GetFirstHediffOfDef(ShinyExpansionDefOf.LatexVacbedSealed);
                if (sealedH != null)
                    pawn.health.RemoveHediff(sealedH);
            }

            if (pawn.jobs == null) return;

            if (ShinyExpansionDefOf.VacbedToy != null && pawn.CurJobDef == ShinyExpansionDefOf.VacbedToy)
                pawn.jobs.EndCurrentJob(JobCondition.Succeeded, true);
            else
                pawn.jobs.EndCurrentJob(JobCondition.InterruptForced, true);
        }

        public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
        {
            if (this.isSealed)
                this.UnbindOccupant();
            base.Destroy(mode);
        }

        public override void TickRare()
        {
            base.TickRare();
            this.TryPlayOccupiedFemaleSound();
            this.TryApplyExhibitionismReaction();
        }

        /// <summary>
        /// Vacbed use in sight of another human counts as public sexual activity.
        /// Only Exhibitionists gain a positive memory (Shiny Expansion LatexVacbedSeenExhibitionist only).
        /// Non-exhibitionists get nothing.
        /// </summary>
        private void TryApplyExhibitionismReaction()
        {
            if (!this.isSealed || this.boundPawn == null || this.boundPawn.Dead)
                return;
            if (this.boundPawn.Map == null || !this.boundPawn.Spawned)
                return;
            if (Find.TickManager.TicksGame < this.nextExhibitionTick)
                return;

            this.nextExhibitionTick = Find.TickManager.TicksGame + 2500;

            if (!IsExhibitionist(this.boundPawn))
                return;

            Pawn subject = this.boundPawn;
            bool seenByHuman = false;
            foreach (Pawn other in subject.Map.mapPawns.AllPawnsSpawned)
            {
                if (other == null || other == subject || other.Dead || other.Downed)
                    continue;
                if (other.RaceProps == null || !other.RaceProps.Humanlike)
                    continue;
                if (subject.Position.DistanceTo(other.Position) > 15f)
                    continue;
                if (!other.CanSee(subject))
                    continue;
                seenByHuman = true;
                break;
            }

            if (!seenByHuman)
                return;

            ThoughtDef def = ShinyExpansionDefOf.LatexVacbedSeenExhibitionist;
            if (def == null)
                return;
            subject.needs?.mood?.thoughts?.memories?.TryGainMemory(def);
        }

        private static bool IsExhibitionist(Pawn pawn)
        {
            if (pawn == null) return false;
            // RJW Quirks only — xxx.has_quirk was removed in modern RJW
            var tracker = pawn.TryGetComp<ThingComp_QuirkTracker>();
            if (tracker == null || RqDefOf.Quirk.Exhibitionist == null)
                return false;
            return tracker.HasQuirk(RqDefOf.Quirk.Exhibitionist);
        }

        private void ScheduleNextOccupiedSound(bool immediateWindow = false)
        {
            int delay = immediateWindow
                ? Rand.Range(OccupiedSoundMinInterval / 2, OccupiedSoundMinInterval)
                : Rand.Range(OccupiedSoundMinInterval, OccupiedSoundMaxInterval);
            this.nextOccupiedSoundTick = Find.TickManager.TicksGame + delay;
        }

        private void TryPlayOccupiedFemaleSound()
        {
            if (ModMain.Settings == null || !ModMain.Settings.enableOccupiedFemaleSounds)
                return;
            if (!this.isSealed || this.boundPawn == null || this.boundPawn.Dead)
                return;
            if (this.boundPawn.gender != Gender.Female)
                return;
            if (ShinyExpansionDefOf.LatexVacbedOccupiedFemale == null)
                return;
            if (Find.TickManager.TicksGame < this.nextOccupiedSoundTick)
                return;

            // MapOneShot from the bed — directional + distance attenuation like vanilla
            SoundStarter.PlayOneShot(ShinyExpansionDefOf.LatexVacbedOccupiedFemale, new TargetInfo(this));
            this.ScheduleNextOccupiedSound();
        }



        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (var g in base.GetGizmos())
                yield return g;

            if (ShinyExpansionDefOf.VacbedToy == null || ShinyExpansionDefOf.UnsealLatexVacbed == null)
                yield break;

            if (!this.isSealed)
            {
                yield return new Command_Action
                {
                    defaultLabel = "ShinyExpansion.VacbedToy".Translate(),
                    defaultDesc = "ShinyExpansion.VacbedToyDesc".Translate(),
                    icon = TexCommand.ForbidOn,
                    action = () => StartBindTargeting()
                };
            }
            else
            {
                yield return new Command_Action
                {
                    defaultLabel = "ShinyExpansion.UnsealVacbed".Translate(),
                    defaultDesc = "ShinyExpansion.UnsealVacbedDesc".Translate(),
                    icon = TexCommand.CannotShoot,
                    action = () => StartUnsealTargeting()
                };
            }
        }

        private void StartBindTargeting()
        {
            Find.Targeter.BeginTargeting(
                new TargetingParameters
                {
                    canTargetPawns = true,
                    canTargetBuildings = false,
                    canTargetAnimals = false,
                    canTargetMechs = false,
                    canTargetItems = false
                },
                target =>
                {
                    Pawn p = target.Pawn;
                    if (p == null || p.Dead || p.Downed || p.IsPrisonerOfColony == false && !p.IsColonist)
                        return;
                    if (!p.IsColonistPlayerControlled && !p.IsPrisonerOfColony)
                        return;
                    if (!p.CanReach(this, PathEndMode.Touch, Danger.Deadly))
                    {
                        Messages.Message("NoPath".Translate(), MessageTypeDefOf.RejectInput, false);
                        return;
                    }
                    Job job = JobMaker.MakeJob(ShinyExpansionDefOf.VacbedToy, this);
                    p.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                },
                null,
                null,
                null);
        }

        private void StartUnsealTargeting()
        {
            Find.Targeter.BeginTargeting(
                new TargetingParameters
                {
                    canTargetPawns = true,
                    canTargetBuildings = false,
                    canTargetAnimals = false,
                    canTargetMechs = false,
                    canTargetItems = false
                },
                target =>
                {
                    Pawn p = target.Pawn;
                    if (p == null || p.Dead || p.Downed)
                        return;
                    if (p == this.boundPawn)
                    {
                        Messages.Message("ShinyExpansion.CannotSelfUnbind".Translate(), MessageTypeDefOf.RejectInput, false);
                        return;
                    }
                    if (!p.IsColonistPlayerControlled && !p.IsPrisonerOfColony)
                        return;
                    if (!p.CanReach(this, PathEndMode.Touch, Danger.Deadly))
                    {
                        Messages.Message("NoPath".Translate(), MessageTypeDefOf.RejectInput, false);
                        return;
                    }
                    Job job = JobMaker.MakeJob(ShinyExpansionDefOf.UnsealLatexVacbed, this);
                    p.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                },
                null,
                null,
                null);
        }

        public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn selPawn)
        {
            foreach (var opt in base.GetFloatMenuOptions(selPawn))
                yield return opt;

            if (selPawn == null || selPawn.Dead || selPawn.Downed || selPawn.Drafted)
                yield break;
            if (ShinyExpansionDefOf.VacbedToy == null || ShinyExpansionDefOf.UnsealLatexVacbed == null)
                yield break;

            if (!this.isSealed)
            {
                if (!selPawn.CanReach(this, PathEndMode.Touch, Danger.Deadly))
                {
                    yield return new FloatMenuOption(
                        "ShinyExpansion.VacbedToy".Translate() + " (" + "NoPath".Translate() + ")", null);
                    yield break;
                }
                if (!selPawn.CanReserve(this))
                {
                    yield return new FloatMenuOption(
                        "ShinyExpansion.VacbedToy".Translate() + " (" + "Reserved".Translate() + ")", null);
                    yield break;
                }
                yield return new FloatMenuOption(
                    "ShinyExpansion.VacbedToy".Translate(),
                    () =>
                    {
                        Job job = JobMaker.MakeJob(ShinyExpansionDefOf.VacbedToy, this);
                        selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                    });
                yield break;
            }

            if (selPawn == this.boundPawn)
            {
                yield return new FloatMenuOption(
                    "ShinyExpansion.UnsealVacbed".Translate() + " (" + "ShinyExpansion.CannotSelfUnbind".Translate() + ")",
                    null);
                yield break;
            }

            if (!selPawn.CanReach(this, PathEndMode.Touch, Danger.Deadly))
            {
                yield return new FloatMenuOption(
                    "ShinyExpansion.UnsealVacbed".Translate() + " (" + "NoPath".Translate() + ")", null);
                yield break;
            }
            yield return new FloatMenuOption(
                "ShinyExpansion.UnsealVacbed".Translate(),
                () =>
                {
                    Job job = JobMaker.MakeJob(ShinyExpansionDefOf.UnsealLatexVacbed, this);
                    selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                });
        }
    }
}

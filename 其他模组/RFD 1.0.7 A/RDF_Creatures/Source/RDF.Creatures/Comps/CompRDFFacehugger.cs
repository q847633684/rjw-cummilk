
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RDF.Creatures
{
    public class CompProperties_RDFFacehugger : CompProperties
    {
        public CompProperties_RDFFacehugger()
        {
            compClass = typeof(CompRDFFacehugger);
        }
    }

    public class CompRDFFacehugger : ThingComp
    {
        private Pawn Pawn => parent as Pawn;
        private string state = "searching";
        private string lastSearchInfo = "not scanned yet";
        private int juvenileMatureTick = -1;
        private bool needsNestReturn;
        private int nextHostSearchTick = -1;
        private bool implantationAllowedWhenTamed;

        public string State
        {
            get { return state ?? "searching"; }
            set { state = value; }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref state, "rdfFacehuggerState", "searching");
            Scribe_Values.Look(ref lastSearchInfo, "rdfFacehuggerSearchInfo", "not scanned yet");
            Scribe_Values.Look(ref juvenileMatureTick, "rdfFacehuggerJuvenileMatureTick", -1);
            Scribe_Values.Look(ref needsNestReturn, "rdfFacehuggerNeedsNestReturn", false);
            Scribe_Values.Look(ref nextHostSearchTick, "rdfFacehuggerNextHostSearchTick", -1);
            Scribe_Values.Look(ref implantationAllowedWhenTamed, "rdfFacehuggerImplantationAllowedWhenTamed", false);
        }

        public override void CompTickRare()
        {
            base.CompTickRare();

            Pawn pawn = Pawn;
            if (pawn == null || !pawn.Spawned || pawn.Map == null || pawn.Dead || pawn.Downed)
                return;

            if (RDFFacehuggerLifecycleUtility.IsJuvenile(pawn))
            {
                TickJuvenileGrowth(pawn);
                return;
            }

            // Tamed Facehuggers are passive by default. The player can explicitly
            // enable autonomous implantation with the gizmo below.
            if (pawn.Faction == Faction.OfPlayer && !implantationAllowedWhenTamed)
            {
                State = "tamed / implantation disabled";
                lastSearchInfo = "player toggle disabled";
                return;
            }

            if (pawn.jobs == null)
                return;

            if (needsNestReturn && TryStartNestReturn(pawn))
                return;

            if (nextHostSearchTick > Find.TickManager.TicksGame)
            {
                State = "resting after nest return";
                lastSearchInfo = "host search cooldown";
                return;
            }

            JobDef attachDef = DefDatabase<JobDef>.GetNamedSilentFail("RDF_FacehuggerAttach");
            if (attachDef == null)
            {
                lastSearchInfo = "attach JobDef missing";
                return;
            }

            // Do not restart the job while already approaching/attaching.
            if (pawn.CurJobDef == attachDef)
                return;

            // v0.9a only allowed Wait/LayDown/"Wander". Wild animals commonly
            // use other wander job defs, so the Facehugger could remain
            // permanently in "searching". The aggressive wild parasite now
            // scans every rare tick and may interrupt normal wandering/resting.
            Pawn target = FindHost(pawn);
            if (target == null)
            {
                State = "searching";
                lastSearchInfo = "no reachable adult host within 40 tiles";
                return;
            }

            Job job = JobMaker.MakeJob(attachDef, target);
            job.playerForced = false;

            bool started = pawn.jobs.TryTakeOrderedJob(job, new JobTag?(JobTag.Misc), false);
            if (started)
            {
                State = "approaching host";
                lastSearchInfo = target.LabelShortCap;
            }
            else
            {
                State = "searching";
                lastSearchInfo = "found " + target.LabelShortCap + ", job could not start";
            }
        }

        private static Pawn FindHost(Pawn hunter)
        {
            HediffDef attachedDef =
                DefDatabase<HediffDef>.GetNamedSilentFail("RDF_FacehuggerAttached");
            HediffDef eggDef =
                DefDatabase<HediffDef>.GetNamedSilentFail("RDF_FacehuggerEggs");

            return hunter.Map.mapPawns.AllPawnsSpawned
                .Where(p => ValidHost(hunter, p, attachedDef, eggDef))
                .Where(p => p.Position.DistanceToSquared(hunter.Position) <= 40 * 40)
                .Where(p => hunter.CanReach(p, PathEndMode.Touch, Danger.Deadly))
                .OrderBy(p => p.Position.DistanceToSquared(hunter.Position))
                .FirstOrDefault();
        }

        private static bool ValidHost(Pawn hunter, Pawn target, HediffDef attachedDef, HediffDef eggDef)
        {
            if (target == null ||
                target == hunter ||
                target.Dead ||
                target.Downed ||
                !target.Spawned)
                return false;

            if (target.def == hunter.def)
                return false;

            if (target.RaceProps == null || target.RaceProps.IsMechanoid)
                return false;

            // Adult-only rule for both humanoids and animals.
            if (target.ageTracker != null && !target.ageTracker.Adult)
                return false;

            if (target.health != null)
            {
                if (attachedDef != null && target.health.hediffSet.HasHediff(attachedDef))
                    return false;

                // Once a Facehugger has implanted this host, other wild Facehuggers
                // leave it alone until the implanted-egg Hediff is removed.
                if (eggDef != null && target.health.hediffSet.HasHediff(eggDef))
                    return false;
            }

            return true;
        }


        public bool CanShowImplantationToggle
        {
            get
            {
                Pawn pawn = Pawn;
                return pawn != null &&
                       pawn.Faction == Faction.OfPlayer &&
                       !RDFFacehuggerLifecycleUtility.IsJuvenile(pawn);
            }
        }

        public Gizmo MakeImplantationToggleGizmo()
        {
            return new Command_Toggle
            {
                defaultLabel = implantationAllowedWhenTamed
                    ? "Implantation allowed"
                    : "Implantation disabled",
                defaultDesc = "Controls autonomous implantation for this tamed adult RDF Facehugger. Disabled is the safe default.",
                icon = TexCommand.ForbidOff,
                activateSound = SoundDefOf.Tick_Tiny,
                isActive = () => implantationAllowedWhenTamed,
                toggleAction = ToggleImplantationAllowed
            };
        }

        private void ToggleImplantationAllowed()
        {
            implantationAllowedWhenTamed = !implantationAllowedWhenTamed;
            State = implantationAllowedWhenTamed
                ? "tamed / implantation allowed"
                : "tamed / implantation disabled";
            lastSearchInfo = implantationAllowedWhenTamed
                ? "player toggle enabled"
                : "player toggle disabled";
        }

        public void MarkNeedsNestReturn()
        {
            needsNestReturn = true;
            State = "returning to nest";
            lastSearchInfo = "implant complete; seeking nest";
        }

        public void CompleteNestReturn()
        {
            needsNestReturn = false;
            nextHostSearchTick = Find.TickManager.TicksGame + Rand.RangeInclusive(15000, 30000);
            State = "resting after nest return";
            lastSearchInfo = "nest cycle complete";
        }

        private bool TryStartNestReturn(Pawn pawn)
        {
            JobDef returnDef = DefDatabase<JobDef>.GetNamedSilentFail("RDF_FacehuggerReturnNest");
            ThingDef nestDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_FacehuggerNest");
            if (returnDef == null || nestDef == null || pawn.Map == null)
                return false;

            if (pawn.CurJobDef == returnDef)
                return true;

            Thing nest = pawn.Map.listerThings.ThingsOfDef(nestDef)
                .Where(t => t != null && t.Spawned)
                .Where(t => t.Position.DistanceToSquared(pawn.Position) <= 80 * 80)
                .Where(t => pawn.CanReach(t, PathEndMode.Touch, Danger.Deadly))
                .OrderBy(t => t.Position.DistanceToSquared(pawn.Position))
                .FirstOrDefault();

            if (nest == null)
            {
                State = "searching";
                lastSearchInfo = "implant complete; no reachable nest, continuing search";
                return false;
            }

            Job job = JobMaker.MakeJob(returnDef, nest);
            job.playerForced = false;
            bool started = pawn.jobs.TryTakeOrderedJob(job, new JobTag?(JobTag.Misc), false);
            if (started)
            {
                State = "returning to nest";
                lastSearchInfo = "returning to " + nest.LabelCap;
                return true;
            }

            lastSearchInfo = "nest found; return job could not start";
            return false;
        }

        public void InitializeJuvenileTimer()
        {
            juvenileMatureTick = Find.TickManager.TicksGame + RDFFacehuggerLifecycleUtility.JuvenileGrowthTicks;
            State = "juvenile / growing";
            lastSearchInfo = "too young to seek a host";
        }

        private void TickJuvenileGrowth(Pawn juvenile)
        {
            State = "juvenile / growing";
            lastSearchInfo = "too young to seek a host";

            if (juvenileMatureTick < 0)
                InitializeJuvenileTimer();

            if (Find.TickManager.TicksGame < juvenileMatureTick)
                return;

            PawnKindDef adultKind = DefDatabase<PawnKindDef>.GetNamedSilentFail(
                RDFFacehuggerLifecycleUtility.AdultKindDefName);
            if (adultKind == null)
            {
                lastSearchInfo = "adult Facehugger PawnKindDef missing";
                return;
            }

            Map map = juvenile.Map;
            IntVec3 cell = juvenile.Position;
            Faction faction = juvenile.Faction;

            Pawn adult;
            try
            {
                adult = PawnGenerator.GeneratePawn(adultKind, faction);
            }
            catch (System.Exception ex)
            {
                Log.Error("[RDF Creatures] Failed maturing Facehugger juvenile: " + ex);
                juvenileMatureTick = Find.TickManager.TicksGame + 2500;
                return;
            }

            GenSpawn.Spawn(adult, cell, map, WipeMode.VanishOrMoveAside);
            juvenile.Destroy(DestroyMode.Vanish);
        }

        public override string CompInspectStringExtra()
        {
            return "Facehugger state: " + State +
                   "\nSearch: " + (lastSearchInfo ?? "unknown") +
                   "\nNest return: " + (needsNestReturn ? "pending" : "no");
        }
    }
    /// <summary>
    /// Pawn gizmos are injected directly from Pawn.GetGizmos. RimVore/RJW use
    /// this pattern for pawn UI and it is more reliable for tamed animals than
    /// relying on ThingComp.CompGetGizmosExtra alone.
    /// </summary>
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
    public static class Patch_RDFFacehugger_PawnGetGizmos
    {
        [HarmonyPostfix]
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Pawn __instance)
        {
            foreach (Gizmo gizmo in __result)
                yield return gizmo;

            if (__instance == null || __instance.def == null || __instance.def.defName != "RDF_Facehugger")
                yield break;

            CompRDFFacehugger comp = __instance.TryGetComp<CompRDFFacehugger>();
            if (comp == null || !comp.CanShowImplantationToggle)
                yield break;

            yield return comp.MakeImplantationToggleGizmo();
        }
    }

}

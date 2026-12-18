using System;
using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RDF.Furniture
{
    [DefOf]
    public static class RDFLatexCoatingDefOf
    {
        public static HediffDef RDF_LiquidLatexCoating;
        public static ThingDef RDF_CoatingArc;
        public static JobDef RDF_UseCoatingArc;
        public static ThingDef RDF_Shower;
        public static JobDef RDF_UseShower;
        public static ThingDef RDF_DeconArc;
        public static JobDef RDF_UseDeconArc;

        static RDFLatexCoatingDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(RDFLatexCoatingDefOf));
        }
    }

    // Stores only the per-pawn full-stage cooldown on the coating Hediff itself.
    // The coating does NOT naturally decay. Removal is handled explicitly by
    // Decon Arc / Shower systems in later passes.
    public class Hediff_LiquidLatexCoating : HediffWithComps
    {
        public int lastFullStageApplicationTick = -1;
        private int lastFullImmunitySweepTick = -999999;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref lastFullStageApplicationTick, "rdfLastFullCoatingStageTick", -1);
        }

        public override void Tick()
        {
            base.Tick();
            if (pawn == null || pawn.health == null)
            {
                return;
            }

            int now = Find.TickManager.TicksGame;
            if (Severity >= RDFLatexCoatingUtility.MaxStages - 0.0001f)
            {
                if (now - lastFullImmunitySweepTick >= RDFLatexCoatingUtility.FullImmunitySweepTicks)
                {
                    lastFullImmunitySweepTick = now;
                    RDFLatexCoatingUtility.EnforceFullCoatingImmunity(pawn);
                }
            }
            else if (now % 250 == pawn.thingIDNumber % 250)
            {
                RDFLatexCoatingUtility.RemoveMutationShieldGene(pawn);
            }
        }
    }

    // Internal helper gene used only while Mutagen and Mutation is installed.
    // The conditional GeneDef carries that mod's own TransformationImmunity
    // marker. The gene removes itself if the pawn is no longer fully coated.
    public class Gene_FullCoatingMutationShield : Gene
    {
        public override void Tick()
        {
            base.Tick();
            if (pawn == null || pawn.genes == null)
            {
                return;
            }

            if (Find.TickManager.TicksGame % 250 == pawn.thingIDNumber % 250
                && !RDFLatexCoatingUtility.IsFullyCoated(pawn))
            {
                pawn.genes.RemoveGene(this);
            }
        }
    }

    public static class RDFLatexCoatingUtility
    {
        public const int MaxStages = 15;
        public const int StageCooldownTicks = 10000; // 4 RimWorld hours
        public const int PoolStagesPerCompletedSession = 2;
        public const int FullImmunitySweepTicks = 120;
        public const string FullCoatingMutationShieldGeneDefName = "RDF_Gene_Internal_FullCoatingMutationImmunity";

        // Rendering can ask for coating stage many times for the same pawn in one
        // game tick (vanilla render nodes + Sized Apparel's two graphic paths).
        // Cache only the integer stage for the current game tick. Functional
        // immunity/removal checks still use the live Hediff directly.
        private static readonly Dictionary<Pawn, int> coverageStageCache = new Dictionary<Pawn, int>();
        private static int coverageStageCacheTick = int.MinValue;

        private static void PrepareCoverageStageCache()
        {
            int tick = Find.TickManager != null ? Find.TickManager.TicksGame : int.MinValue;
            if (tick != coverageStageCacheTick)
            {
                coverageStageCacheTick = tick;
                coverageStageCache.Clear();
            }
        }

        public static void InvalidateCoverageStageCache(Pawn pawn)
        {
            if (pawn != null) coverageStageCache.Remove(pawn);
        }

        public static bool Eligible(Pawn pawn)
        {
            return pawn != null
                && !pawn.Dead
                && pawn.health != null
                && pawn.RaceProps != null
                && pawn.RaceProps.Humanlike;
        }

        public static Hediff_LiquidLatexCoating GetCoating(Pawn pawn)
        {
            if (!Eligible(pawn) || RDFLatexCoatingDefOf.RDF_LiquidLatexCoating == null)
            {
                return null;
            }

            Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(RDFLatexCoatingDefOf.RDF_LiquidLatexCoating);
            return h as Hediff_LiquidLatexCoating;
        }

        public static int CoverageStage(Pawn pawn)
        {
            if (pawn == null) return 0;

            PrepareCoverageStageCache();
            int cached;
            if (coverageStageCache.TryGetValue(pawn, out cached))
            {
                return cached;
            }

            Hediff_LiquidLatexCoating h = GetCoating(pawn);
            int stage = 0;
            if (h != null && h.Severity > 0f)
            {
                stage = (int)Math.Floor(h.Severity + 0.0001f);
                if (stage < 1) stage = 1;
                if (stage > MaxStages) stage = MaxStages;
            }

            coverageStageCache[pawn] = stage;
            return stage;
        }

        public static bool IsFullyCoated(Pawn pawn)
        {
            Hediff_LiquidLatexCoating h = GetCoating(pawn);
            return h != null && h.Severity >= MaxStages - 0.0001f;
        }

        public static void RefreshFullCoatingState(Pawn pawn)
        {
            if (IsFullyCoated(pawn))
            {
                EnforceFullCoatingImmunity(pawn);
            }
            else
            {
                RemoveMutationShieldGene(pawn);
            }
        }

        public static void EnforceFullCoatingImmunity(Pawn pawn)
        {
            if (!Eligible(pawn) || !IsFullyCoated(pawn))
            {
                RemoveMutationShieldGene(pawn);
                return;
            }

            EnsureMutationShieldGene(pawn);

            List<Hediff> snapshot = new List<Hediff>(pawn.health.hediffSet.hediffs);
            Hediff_LiquidLatexCoating coating = GetCoating(pawn);
            for (int i = 0; i < snapshot.Count; i++)
            {
                Hediff h = snapshot[i];
                if (h == null || h == coating || h.def == null)
                {
                    continue;
                }

                if (ShouldFullCoatingRemove(h))
                {
                    pawn.health.RemoveHediff(h);
                }
            }
        }

        private static bool ShouldFullCoatingRemove(Hediff h)
        {
            if (h == null || h.def == null || string.IsNullOrEmpty(h.def.defName))
            {
                return false;
            }

            string n = h.def.defName.ToLowerInvariant();

            // Reuses the working RDF Genes Toxproof pattern, expanded to the
            // explicit vanilla exposure Hediffs. ToxicResistance/ToxicEnvironmentResistance
            // at stage 15 prevent further buildup; this sweep clears transient exposure.
            if (n == "toxicbuildup" || n == "toxgasexposure" || n == "lungrotexposure"
                || n.Contains("rotstink") || n.Contains("rotgas"))
            {
                return true;
            }

            // Vanilla and most well-behaved mod diseases expose the Immunizable comp.
            if (HasImmunizableComp(h.def))
            {
                return true;
            }

            // Compatibility fallback for modded diseases/STDs that do not use the vanilla
            // Immunizable comp. Only remove bad Hediffs so similarly-named beneficial
            // effects are left alone. RJW transmission is additionally blocked at source
            // by the conditional std.IsImmune Harmony bridge.
            if (h.def.isBad && LooksLikeDiseaseName(n))
            {
                return true;
            }

            // Anomaly's organic mutation body parts are marked organicAddedBodypart.
            // Restrict this generic rule to the Anomaly content pack so ordinary organic
            // implants from unrelated mods are not stripped.
            if (h.def.organicAddedBodypart && h.def.modContentPack != null)
            {
                string packageId = h.def.modContentPack.PackageId;
                if (!string.IsNullOrEmpty(packageId)
                    && packageId.Equals("ludeon.rimworld.anomaly", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            // Name fallback for mutation frameworks whose Hediffs clearly identify themselves.
            if (n.Contains("biomutation") || n.Contains("mutation") || n.Contains("mutagen"))
            {
                return true;
            }

            return false;
        }

        private static bool HasImmunizableComp(HediffDef def)
        {
            if (def == null || def.comps == null)
            {
                return false;
            }

            for (int i = 0; i < def.comps.Count; i++)
            {
                if (def.comps[i] is HediffCompProperties_Immunizable)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool LooksLikeDiseaseName(string n)
        {
            return n.Contains("infection")
                || n.Contains("disease")
                || n.Contains("virus")
                || n.Contains("bacter")
                || n.Contains("foodpoison")
                || n.Contains("plague")
                || n.Contains("malaria")
                || n.Contains("flu")
                || n.Contains("pox")
                || n.Contains("parasite")
                || n.Contains("mechanite")
                || n.Contains("syphil")
                || n.Contains("gonorr")
                || n.Contains("herpes")
                || n.Contains("chlam")
                || n == "hiv"
                || n.StartsWith("hiv_")
                || n.Contains("sexuallytransmitted")
                || n.Contains("venereal")
                || n.StartsWith("std_")
                || n.EndsWith("_std");
        }

        public static void EnsureMutationShieldGene(Pawn pawn)
        {
            if (pawn == null || pawn.genes == null || !ModsConfig.IsActive("mutagen.mixed.method")
                || !IsFullyCoated(pawn))
            {
                return;
            }

            GeneDef def = DefDatabase<GeneDef>.GetNamedSilentFail(FullCoatingMutationShieldGeneDefName);
            if (def == null)
            {
                return;
            }

            List<Gene> genes = pawn.genes.GenesListForReading;
            for (int i = 0; i < genes.Count; i++)
            {
                Gene gene = genes[i];
                if (gene != null && gene.def == def)
                {
                    return;
                }
            }

            pawn.genes.AddGene(def, true);
        }

        public static void RemoveMutationShieldGene(Pawn pawn)
        {
            if (pawn == null || pawn.genes == null)
            {
                return;
            }

            List<Gene> genes = pawn.genes.GenesListForReading;
            for (int i = genes.Count - 1; i >= 0; i--)
            {
                Gene gene = genes[i];
                if (gene != null && gene.def != null
                    && gene.def.defName == FullCoatingMutationShieldGeneDefName)
                {
                    pawn.genes.RemoveGene(gene);
                }
            }
        }

        public static int CooldownTicksRemaining(Pawn pawn)
        {
            Hediff_LiquidLatexCoating h = GetCoating(pawn);
            if (h == null || h.lastFullStageApplicationTick < 0)
            {
                return 0;
            }

            int elapsed = Find.TickManager.TicksGame - h.lastFullStageApplicationTick;
            int remaining = StageCooldownTicks - elapsed;
            return remaining > 0 ? remaining : 0;
        }

        public static bool CanApplyFullStage(Pawn pawn, out string reason)
        {
            reason = null;
            if (!Eligible(pawn))
            {
                reason = "Pawn cannot receive liquid latex coating.";
                return false;
            }

            Hediff_LiquidLatexCoating h = GetCoating(pawn);
            if (h != null && h.Severity >= MaxStages - 0.0001f)
            {
                reason = "Liquid latex coating is already at stage 15/15.";
                return false;
            }

            int remaining = CooldownTicksRemaining(pawn);
            if (remaining > 0)
            {
                reason = "Coating stage cooldown: " + TicksToHoursText(remaining) + " remaining.";
                return false;
            }

            return true;
        }

        public static bool TryApplyFullStage(Pawn pawn, out string reason)
        {
            if (!CanApplyFullStage(pawn, out reason))
            {
                return false;
            }

            Hediff_LiquidLatexCoating h = GetCoating(pawn);
            if (h == null)
            {
                h = HediffMaker.MakeHediff(RDFLatexCoatingDefOf.RDF_LiquidLatexCoating, pawn) as Hediff_LiquidLatexCoating;
                if (h == null)
                {
                    reason = "Could not create liquid latex coating Hediff.";
                    return false;
                }

                h.Severity = 1f;
                pawn.health.AddHediff(h);
            }
            else
            {
                h.Severity = Math.Min(MaxStages, h.Severity + 1f);
            }

            h.lastFullStageApplicationTick = Find.TickManager.TicksGame;
            RefreshFullCoatingState(pawn);
            MarkCoatingGraphicsDirty(pawn);
            RDFLatexCoatingMoodUtility.ApplyMemory(pawn, LatexCoatingMoodContext.CoatingApplied);
            reason = null;
            return true;
        }

        // A completed Latex Pool session applies full coating layers, but it
        // deliberately does not touch the Coating Arc's per-pawn cooldown.
        // Unlike the old residue-only behavior, swimming can create the Hediff
        // on a clean pawn.
        public static bool ApplyPoolStages(Pawn pawn, int stages)
        {
            if (!Eligible(pawn) || stages <= 0)
            {
                return false;
            }

            Hediff_LiquidLatexCoating h = GetCoating(pawn);
            if (h == null)
            {
                h = HediffMaker.MakeHediff(RDFLatexCoatingDefOf.RDF_LiquidLatexCoating, pawn) as Hediff_LiquidLatexCoating;
                if (h == null)
                {
                    return false;
                }

                h.Severity = Math.Min(MaxStages, (float)stages);
                pawn.health.AddHediff(h);
            }
            else
            {
                h.Severity = Math.Min(MaxStages, h.Severity + stages);
            }

            RefreshFullCoatingState(pawn);
            MarkCoatingGraphicsDirty(pawn);
            return true;
        }

        public static bool RemoveAmount(Pawn pawn, float amount)
        {
            if (amount <= 0f)
            {
                return false;
            }

            Hediff_LiquidLatexCoating h = GetCoating(pawn);
            if (h == null)
            {
                return false;
            }

            h.Severity -= amount;
            if (h.Severity <= 0.0001f)
            {
                pawn.health.RemoveHediff(h);
            }
            RefreshFullCoatingState(pawn);
            MarkCoatingGraphicsDirty(pawn);
            return true;
        }

        public static bool RemoveOneStage(Pawn pawn)
        {
            return RemoveAmount(pawn, 1f);
        }

        public static bool Clear(Pawn pawn)
        {
            Hediff_LiquidLatexCoating h = GetCoating(pawn);
            if (h == null)
            {
                return false;
            }
            pawn.health.RemoveHediff(h);
            RemoveMutationShieldGene(pawn);
            MarkCoatingGraphicsDirty(pawn);
            return true;
        }

        public static void MarkCoatingGraphicsDirty(Pawn pawn)
        {
            if (pawn == null)
            {
                return;
            }

            InvalidateCoverageStageCache(pawn);

            // Sized Apparel caches nude anatomy graphics separately from the vanilla
            // render tree. Reset those caches only when coating changes so the optional
            // v0.17g anatomy integration can immediately swap between normal and coated
            // breast/genital graphics without a hard compile-time dependency on SAZ.
            if (pawn.AllComps != null)
            {
                for (int i = 0; i < pawn.AllComps.Count; i++)
                {
                    ThingComp comp = pawn.AllComps[i];
                    if (comp == null || comp.GetType() == null
                        || comp.GetType().FullName != "SizedApparel.ApparelRecorderComp")
                    {
                        continue;
                    }

                    try
                    {
                        Type t = comp.GetType();
                        MethodInfo resetSkeleton = t.GetMethod("ResetSkeleton", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        MethodInfo resetBody = t.GetMethod("ResetBodyAddons", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (resetSkeleton != null) resetSkeleton.Invoke(comp, null);
                        if (resetBody != null) resetBody.Invoke(comp, null);
                    }
                    catch
                    {
                        // Optional visual bridge only. Never let an external cache API
                        // interfere with coating mechanics.
                    }
                    break;
                }
            }

            if (pawn.Drawer != null && pawn.Drawer.renderer != null)
            {
                pawn.Drawer.renderer.SetAllGraphicsDirty();
            }
        }

        public static string TicksToHoursText(int ticks)
        {
            if (ticks <= 0)
            {
                return "0h";
            }

            float hours = ticks / 2500f;
            if (hours < 0.1f)
            {
                hours = 0.1f;
            }
            return hours.ToString("0.0") + "h";
        }
    }

    // Stationary treatment baseline: reserve the arc, enter its treatment cell,
    // remain centered during the spray cycle, then apply exactly one full stage.
    [StaticConstructorOnStartup]
    public class Building_CoatingArc : Building, IThingHolder
    {
        private Pawn visualPawn;
        private int visualCycleTicks;
        private int residualMistTicks;
        private bool visualCycleActive;
        private Color residualMistColor = RDFLatexCoatingRenderUtility.FallbackPurple;
        private int lastMistDrawFrame = -1;

        // Exact apparel preservation for coating treatment. This intentionally mirrors
        // the already-confirmed Shower/Decon/Pool storage pattern: strip only after the
        // pawn reaches the treatment cell, then restore the same Apparel instances on
        // normal completion or interruption.
        private ThingOwner<Thing> treatmentInnerContainer;
        private string treatmentStoredPawnId;
        private List<Apparel> treatmentStoredApparel = new List<Apparel>();

        private ThingOwner<Thing> TreatmentInnerContainer
        {
            get
            {
                if (treatmentInnerContainer == null)
                {
                    treatmentInnerContainer = new ThingOwner<Thing>(this, LookMode.Deep, removeContentsIfDestroyed: false);
                }
                return treatmentInnerContainer;
            }
        }

        private static Graphic unpoweredGraphic;
        private static Graphic readyGraphic;

        private static Graphic UnpoweredGraphic
        {
            get
            {
                if (unpoweredGraphic == null)
                {
                    unpoweredGraphic = GraphicDatabase.Get<Graphic_Single>(
                        "RDF/Hygiene/CoatingArc_Unpowered",
                        ShaderTypeDefOf.Transparent.Shader,
                        new Vector2(2.4f, 3.2f),
                        Color.white);
                }
                return unpoweredGraphic;
            }
        }

        private static Graphic ReadyGraphic
        {
            get
            {
                if (readyGraphic == null)
                {
                    readyGraphic = GraphicDatabase.Get<Graphic_Single>(
                        "RDF/Hygiene/CoatingArc_Ready",
                        ShaderTypeDefOf.Transparent.Shader,
                        new Vector2(2.4f, 3.2f),
                        Color.white);
                }
                return readyGraphic;
            }
        }

        public override Graphic Graphic
        {
            get { return IsPowered ? ReadyGraphic : UnpoweredGraphic; }
        }

        public bool IsPowered
        {
            get
            {
                CompPowerTrader power = GetComp<CompPowerTrader>();
                return power == null || power.PowerOn;
            }
        }

        public IntVec3 TreatmentCell
        {
            get
            {
                // Keep the physical job target on the lower occupied cell. v0.18a4 shifts
                // only the Arc artwork downward inside its texture canvas, which moves the
                // pawn visually a little higher without forcing a full one-cell jump.
                return Position;
            }
        }

        private bool PawnStillUsingThisArc(Pawn pawn)
        {
            if (pawn == null || pawn.CurJob == null || pawn.CurJob.def != RDFLatexCoatingDefOf.RDF_UseCoatingArc)
            {
                return false;
            }

            return pawn.CurJob.targetA.Thing == this;
        }

        public void BeginVisualCycle(Pawn pawn)
        {
            visualPawn = pawn;
            visualCycleTicks = 0;
            residualMistTicks = 0;
            visualCycleActive = pawn != null;
        }

        public void FinishVisualCycle(Pawn pawn)
        {
            residualMistColor = RDFLatexCoatingRenderUtility.CoatingColor(pawn);
            residualMistColor.a = 1f;
            residualMistTicks = 150;
            visualCycleActive = false;
            visualPawn = null;
            visualCycleTicks = 0;
        }

        private Pawn ResolveVisualPawn()
        {
            // Do NOT search map pawns by job. The job is assigned before the pawn arrives,
            // which made the spray appear immediately on click/approach. Only BeginVisualCycle
            // may activate the spray after the GotoCell toil has completed.
            if (!visualCycleActive || visualPawn == null)
            {
                return null;
            }

            if (!PawnStillUsingThisArc(visualPawn) || !visualPawn.Spawned)
            {
                visualCycleActive = false;
                visualPawn = null;
                visualCycleTicks = 0;
                return null;
            }

            return visualPawn;
        }

        private static Graphic MistGraphic(Color color)
        {
            color.a = 1f;
            return GraphicDatabase.Get<Graphic_Single>(
                "RDF/Hygiene/CoatingArc_Mist",
                ShaderTypeDefOf.Transparent.Shader,
                new Vector2(2.0f, 2.65f),
                color);
        }

        private Color CurrentMistColor(Pawn pawn)
        {
            Color color = pawn == null ? residualMistColor : RDFLatexCoatingRenderUtility.CoatingColor(pawn);
            color.a = 1f;
            return color;
        }

        private float CurrentMistStrength(Pawn pawn)
        {
            if (pawn == null)
            {
                return residualMistTicks > 0 ? 0.28f : 0f;
            }

            if (visualCycleTicks < 90) return 0.58f;
            if (visualCycleTicks < 760) return 1f;
            return 0.78f;
        }

        protected override void Tick()
        {
            base.Tick();

            Pawn pawn = ResolveVisualPawn();
            if (pawn != null)
            {
                visualCycleTicks++;
            }
            else if (visualPawn != null)
            {
                visualCycleActive = false;
                visualPawn = null;
                visualCycleTicks = 0;
            }

            if (residualMistTicks > 0)
            {
                residualMistTicks--;
            }
        }

        public override void DynamicDrawPhaseAt(DrawPhase drawPhase, Vector3 drawLoc, bool flip = false)
        {
            base.DynamicDrawPhaseAt(drawPhase, drawLoc, flip);

            Pawn pawn = ResolveVisualPawn();
            if (pawn == null && residualMistTicks <= 0)
            {
                return;
            }

            // DynamicDrawPhaseAt can be entered more than once in one Unity frame.
            // Draw the favorite-color spray only once to avoid accidental over-brightening.
            if (lastMistDrawFrame == Time.frameCount)
            {
                return;
            }
            lastMistDrawFrame = Time.frameCount;

            float strength = CurrentMistStrength(pawn);
            if (strength <= 0f)
            {
                return;
            }

            Color color = CurrentMistColor(pawn);
            // Texture alpha contains the mist shape. Multiplying the tint alpha gives
            // a restrained pre-spray / fade without creating extra cached geometry.
            color.a = strength;

            Graphic mist = GraphicDatabase.Get<Graphic_Single>(
                "RDF/Hygiene/CoatingArc_Mist",
                ShaderTypeDefOf.Transparent.Shader,
                new Vector2(2.0f, 2.65f),
                color);

            // Keep spray physically attached to the Arc, never to a selected/walking pawn.
            Vector3 mistLoc = TreatmentCell.ToVector3Shifted();
            mistLoc.y = drawLoc.y + 0.12f;
            mist.Draw(mistLoc, Rot4.North, this);
        }

        public bool StripForTreatment(Pawn pawn)
        {
            if (pawn == null || pawn.apparel == null || pawn.apparel.WornApparel == null)
            {
                return true;
            }

            string key = pawn.GetUniqueLoadID();
            if (!string.IsNullOrEmpty(treatmentStoredPawnId) && treatmentStoredPawnId == key)
            {
                return true;
            }
            if (!string.IsNullOrEmpty(treatmentStoredPawnId) && treatmentStoredPawnId != key)
            {
                return false;
            }

            if (treatmentStoredApparel == null)
            {
                treatmentStoredApparel = new List<Apparel>();
            }

            List<Apparel> worn = new List<Apparel>();
            for (int i = 0; i < pawn.apparel.WornApparel.Count; i++)
            {
                Apparel apparel = pawn.apparel.WornApparel[i];
                if (apparel != null)
                {
                    worn.Add(apparel);
                }
            }

            treatmentStoredPawnId = key;
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel apparel = worn[i];
                pawn.apparel.Remove(apparel);
                if (!TreatmentInnerContainer.TryAdd(apparel))
                {
                    pawn.apparel.Wear(apparel, false);
                    RestoreAfterTreatment(pawn);
                    return false;
                }
                treatmentStoredApparel.Add(apparel);
            }

            if (pawn.Drawer != null && pawn.Drawer.renderer != null)
            {
                pawn.Drawer.renderer.SetAllGraphicsDirty();
            }
            return true;
        }

        public void RestoreAfterTreatment(Pawn pawn)
        {
            if (pawn == null || pawn.apparel == null || treatmentStoredApparel == null)
            {
                return;
            }

            string key = pawn.GetUniqueLoadID();
            if (treatmentStoredPawnId != key)
            {
                return;
            }

            for (int i = treatmentStoredApparel.Count - 1; i >= 0; i--)
            {
                Apparel apparel = treatmentStoredApparel[i];
                treatmentStoredApparel.RemoveAt(i);
                if (apparel == null)
                {
                    continue;
                }

                Thing taken = TreatmentInnerContainer.Take(apparel);
                Apparel toWear = taken as Apparel;
                if (toWear == null)
                {
                    continue;
                }

                try
                {
                    pawn.apparel.Wear(toWear, false);
                }
                catch
                {
                    if (pawn.Spawned && pawn.Map != null)
                    {
                        GenPlace.TryPlaceThing(toWear, pawn.Position, pawn.Map, ThingPlaceMode.Near);
                    }
                    else
                    {
                        TreatmentInnerContainer.TryAdd(toWear);
                        treatmentStoredApparel.Add(toWear);
                    }
                }
            }

            if (treatmentStoredApparel.Count == 0)
            {
                treatmentStoredPawnId = null;
            }

            if (pawn.Drawer != null && pawn.Drawer.renderer != null)
            {
                pawn.Drawer.renderer.SetAllGraphicsDirty();
            }
        }

        public ThingOwner GetDirectlyHeldThings()
        {
            return TreatmentInnerContainer;
        }

        public void GetChildHolders(List<IThingHolder> outChildren)
        {
            ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref treatmentStoredPawnId, "rdfCoatingArcStoredPawnId");
            Scribe_Collections.Look(ref treatmentStoredApparel, "rdfCoatingArcStoredApparel", LookMode.Reference);
            Scribe_Deep.Look(ref treatmentInnerContainer, "rdfCoatingArcInnerContainer", this);

            if (treatmentStoredApparel == null)
            {
                treatmentStoredApparel = new List<Apparel>();
            }
            if (treatmentInnerContainer == null)
            {
                treatmentInnerContainer = new ThingOwner<Thing>(this, LookMode.Deep, removeContentsIfDestroyed: false);
            }
        }

        public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn selPawn)
        {
            foreach (FloatMenuOption option in base.GetFloatMenuOptions(selPawn))
            {
                yield return option;
            }

            if (selPawn == null || selPawn.RaceProps == null || !selPawn.RaceProps.Humanlike)
            {
                yield break;
            }

            if (!IsPowered)
            {
                yield return new FloatMenuOption("Apply liquid latex coating (no power)", null);
                yield break;
            }

            if (!selPawn.CanReach(TreatmentCell, PathEndMode.OnCell, Danger.Some))
            {
                yield return new FloatMenuOption("Apply liquid latex coating (no path)", null);
                yield break;
            }

            string reason;
            if (!RDFLatexCoatingUtility.CanApplyFullStage(selPawn, out reason))
            {
                yield return new FloatMenuOption("Apply liquid latex coating (" + reason + ")", null);
                yield break;
            }

            yield return new FloatMenuOption(
                "Apply liquid latex coating",
                delegate
                {
                    Job job = JobMaker.MakeJob(RDFLatexCoatingDefOf.RDF_UseCoatingArc, this);
                    job.targetB = TreatmentCell;
                    selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                });
        }

        public override string GetInspectString()
        {
            string text = base.GetInspectString();
            if (!string.IsNullOrEmpty(text))
            {
                text += "\n";
            }

            Pawn pawn = ResolveVisualPawn();
            if (!IsPowered)
            {
                text += "Coating arc: unpowered";
            }
            else if (pawn != null)
            {
                int percent = Mathf.Clamp((visualCycleTicks * 100) / 900, 0, 100);
                text += "Coating arc: spraying " + percent.ToString() + "%";
            }
            else if (residualMistTicks > 0)
            {
                text += "Coating arc: cycle complete";
            }
            else
            {
                text += "Coating arc: ready";
            }

            text += "\nApplies one Liquid Latex stage per treatment.";
            text += "\nStage cooldown: 4 hours.";
            return text;
        }
    }


    // Autonomous use is deliberately routed through RimWorld's normal recreation
    // selection, matching the proven Vacuum Cube / Latex Pool JoyGiver pattern.
    // Crucially, only pawns whose existing coating disposition is Positive may
    // volunteer. Neutral/negative pawns remain manual-order only.
    public class JoyGiver_CoatingArc : JoyGiver
    {
        public override Job TryGiveJob(Pawn pawn)
        {
            if (!CanVolunteerForCoating(pawn))
            {
                return null;
            }

            List<Thing> arcs = pawn.Map.listerThings.ThingsOfDef(RDFLatexCoatingDefOf.RDF_CoatingArc);
            if (arcs == null || arcs.Count == 0)
            {
                return null;
            }

            Building_CoatingArc bestArc = null;
            float bestDistance = 999999f;

            for (int i = 0; i < arcs.Count; i++)
            {
                Building_CoatingArc arc = arcs[i] as Building_CoatingArc;
                if (arc == null || !arc.IsPowered)
                {
                    continue;
                }

                if (!pawn.CanReserve(arc))
                {
                    continue;
                }

                if (!pawn.CanReach(arc.TreatmentCell, PathEndMode.OnCell, Danger.Some))
                {
                    continue;
                }

                float distance = pawn.Position.DistanceToSquared(arc.TreatmentCell);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestArc = arc;
                }
            }

            if (bestArc == null)
            {
                return null;
            }

            Job job = JobMaker.MakeJob(RDFLatexCoatingDefOf.RDF_UseCoatingArc, bestArc);
            job.targetB = bestArc.TreatmentCell;
            return job;
        }

        private static bool CanVolunteerForCoating(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null || pawn.RaceProps == null || !pawn.RaceProps.Humanlike)
            {
                return false;
            }

            if ((pawn.DevelopmentalStage & DevelopmentalStage.Adult) == 0)
            {
                return false;
            }

            if (pawn.Dead || pawn.Downed || pawn.InMentalState)
            {
                return false;
            }

            if (pawn.drafter != null && pawn.drafter.Drafted)
            {
                return false;
            }

            // Furniture autonomous use is for free player pawns only. Manual
            // right-click orders remain available independently of this AI gate.
            if (pawn.Faction != Faction.OfPlayer || pawn.IsPrisonerOfColony)
            {
                return false;
            }

            // The user's rule: a pawn only seeks the Arc voluntarily when the
            // same trait/RDF-Traits scoring used by coating Thoughts says they
            // actually enjoy being coated. Neutral and negative = never auto-use.
            if (RDFLatexCoatingMoodUtility.GetDisposition(pawn) != LatexCoatingDisposition.Positive)
            {
                return false;
            }

            string reason;
            return RDFLatexCoatingUtility.CanApplyFullStage(pawn, out reason);
        }
    }

    public static class RDFTreatmentFacingUtility
    {
        public static void HoldFrontFacing(Pawn pawn)
        {
            if (pawn == null)
            {
                return;
            }

            try
            {
                if (pawn.rotationTracker != null)
                {
                    pawn.rotationTracker.FaceCell(pawn.Position + IntVec3.South);
                }
            }
            catch
            {
            }

            pawn.Rotation = Rot4.South;
        }
    }

    public class JobDriver_UseCoatingArc : JobDriver
    {
        private Building_CoatingArc Arc
        {
            get { return job.GetTarget(TargetIndex.A).Thing as Building_CoatingArc; }
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.GetTarget(TargetIndex.A), job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOn(delegate
            {
                Building_CoatingArc arc = Arc;
                return arc == null || !arc.IsPowered;
            });

            AddFinishAction(delegate
            {
                Building_CoatingArc arc = Arc;
                if (arc != null)
                {
                    arc.RestoreAfterTreatment(pawn);
                }
            });

            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);

            Toil prepare = ToilMaker.MakeToil("RDF_PrepareForLiquidLatexCoating");
            prepare.initAction = delegate
            {
                Building_CoatingArc arc = Arc;
                if (arc == null || !arc.StripForTreatment(pawn))
                {
                    EndJobWith(JobCondition.Incompletable);
                }
            };
            prepare.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return prepare;

            Toil treatment = ToilMaker.MakeToil("RDF_LiquidLatexCoatingCycle");
            treatment.initAction = delegate
            {
                Building_CoatingArc arc = Arc;
                if (arc != null)
                {
                    arc.BeginVisualCycle(pawn);
                }
            };
            treatment.defaultCompleteMode = ToilCompleteMode.Delay;
            treatment.defaultDuration = 900;
            treatment.socialMode = RandomSocialMode.Off;
            treatment.tickAction = delegate
            {
                Building_CoatingArc arc = Arc;
                if (arc != null)
                {
                    RDFTreatmentFacingUtility.HoldFrontFacing(pawn);
                    if (pawn.Position != arc.TreatmentCell && pawn.pather != null && !pawn.pather.Moving)
                    {
                        pawn.pather.StartPath(arc.TreatmentCell, PathEndMode.OnCell);
                    }
                }
            };
            yield return treatment;

            // Apply in a separate instant toil so an interrupted/failed treatment
            // cycle cannot grant a coating stage through a cleanup/finish action.
            Toil apply = ToilMaker.MakeToil("RDF_ApplyLiquidLatexCoatingStage");
            apply.initAction = delegate
            {
                string reason;
                if (!RDFLatexCoatingUtility.TryApplyFullStage(pawn, out reason))
                {
                    if (!string.IsNullOrEmpty(reason))
                    {
                        Messages.Message(reason, pawn, MessageTypeDefOf.RejectInput, false);
                    }
                    return;
                }

                Building_CoatingArc arc = Arc;
                if (arc != null)
                {
                    arc.FinishVisualCycle(pawn);
                }

                int stage = RDFLatexCoatingUtility.CoverageStage(pawn);
                Messages.Message("Liquid latex coating increased to stage " + stage.ToString() + "/15.", pawn, MessageTypeDefOf.PositiveEvent, false);
            };
            apply.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return apply;
        }
    }

    // Shared single-user treatment shell for the Shower and Decon Arc.
    // The apparel storage pattern intentionally mirrors the confirmed-working
    // Latex Pool strip/restore implementation, but remains isolated from the
    // pool so the locked v0.16k swimming code is not touched.
    public abstract class Building_RDFRemovalTreatment : Building, IThingHolder
    {
        private ThingOwner<Thing> innerContainer;
        private string storedPawnId;
        private List<Apparel> storedApparel = new List<Apparel>();

        private ThingOwner<Thing> InnerContainer
        {
            get
            {
                if (innerContainer == null)
                {
                    innerContainer = new ThingOwner<Thing>(this, LookMode.Deep, removeContentsIfDestroyed: false);
                }
                return innerContainer;
            }
        }

        public bool IsPowered
        {
            get
            {
                CompPowerTrader power = GetComp<CompPowerTrader>();
                return power == null || power.PowerOn;
            }
        }

        public IntVec3 TreatmentCell
        {
            get { return Position; }
        }

        public bool CanTreat(Pawn pawn)
        {
            return pawn != null
                && pawn.Spawned
                && !pawn.Dead
                && !pawn.Downed
                && pawn.RaceProps != null
                && pawn.RaceProps.Humanlike
                && IsPowered
                && RDFLatexCoatingUtility.GetCoating(pawn) != null;
        }

        public bool StripForTreatment(Pawn pawn)
        {
            if (pawn == null || pawn.apparel == null || pawn.apparel.WornApparel == null)
            {
                return true;
            }

            string key = pawn.GetUniqueLoadID();
            if (!string.IsNullOrEmpty(storedPawnId) && storedPawnId == key)
            {
                return true;
            }

            // A reserved single-user treatment station should never contain
            // another pawn's outfit, but fail safely rather than mixing items.
            if (!string.IsNullOrEmpty(storedPawnId) && storedPawnId != key)
            {
                return false;
            }

            if (storedApparel == null)
            {
                storedApparel = new List<Apparel>();
            }

            List<Apparel> worn = new List<Apparel>();
            for (int i = 0; i < pawn.apparel.WornApparel.Count; i++)
            {
                Apparel apparel = pawn.apparel.WornApparel[i];
                if (apparel != null)
                {
                    worn.Add(apparel);
                }
            }

            storedPawnId = key;
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel apparel = worn[i];
                pawn.apparel.Remove(apparel);
                if (!InnerContainer.TryAdd(apparel))
                {
                    pawn.apparel.Wear(apparel, false);
                    RestoreAfterTreatment(pawn);
                    return false;
                }
                storedApparel.Add(apparel);
            }

            if (pawn.Drawer != null && pawn.Drawer.renderer != null)
            {
                pawn.Drawer.renderer.SetAllGraphicsDirty();
            }
            return true;
        }

        public void RestoreAfterTreatment(Pawn pawn)
        {
            if (pawn == null || pawn.apparel == null || storedApparel == null)
            {
                return;
            }

            string key = pawn.GetUniqueLoadID();
            if (storedPawnId != key)
            {
                return;
            }

            for (int i = storedApparel.Count - 1; i >= 0; i--)
            {
                Apparel apparel = storedApparel[i];
                storedApparel.RemoveAt(i);
                if (apparel == null)
                {
                    continue;
                }

                Thing taken = InnerContainer.Take(apparel);
                Apparel toWear = taken as Apparel;
                if (toWear == null)
                {
                    continue;
                }

                try
                {
                    pawn.apparel.Wear(toWear, false);
                }
                catch
                {
                    if (pawn.Spawned && pawn.Map != null)
                    {
                        GenPlace.TryPlaceThing(toWear, pawn.Position, pawn.Map, ThingPlaceMode.Near);
                    }
                    else
                    {
                        InnerContainer.TryAdd(toWear);
                        storedApparel.Add(toWear);
                    }
                }
            }

            if (storedApparel.Count == 0)
            {
                storedPawnId = null;
            }

            if (pawn.Drawer != null && pawn.Drawer.renderer != null)
            {
                pawn.Drawer.renderer.SetAllGraphicsDirty();
            }
        }

        public ThingOwner GetDirectlyHeldThings()
        {
            return InnerContainer;
        }

        public void GetChildHolders(List<IThingHolder> outChildren)
        {
            ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref storedPawnId, "rdfTreatmentStoredPawnId");
            Scribe_Collections.Look(ref storedApparel, "rdfTreatmentStoredApparel", LookMode.Reference);
            Scribe_Deep.Look(ref innerContainer, "rdfTreatmentInnerContainer", this);

            if (storedApparel == null)
            {
                storedApparel = new List<Apparel>();
            }
            if (innerContainer == null)
            {
                innerContainer = new ThingOwner<Thing>(this, LookMode.Deep, removeContentsIfDestroyed: false);
            }
        }
    }

    [StaticConstructorOnStartup]
    public class Building_RDFShower : Building_RDFRemovalTreatment
    {
        private Pawn visualPawn;
        private int visualCycleTicks;
        private int residualWaterTicks;
        private bool visualCycleActive;
        private int lastWaterDrawFrame = -1;

        private static Graphic showerUnpoweredGraphic;
        private static Graphic showerReadyGraphic;

        private static Graphic ShowerUnpoweredGraphic
        {
            get
            {
                if (showerUnpoweredGraphic == null)
                {
                    showerUnpoweredGraphic = GraphicDatabase.Get<Graphic_Single>(
                        "RDF/Hygiene/Shower_Unpowered",
                        ShaderTypeDefOf.Transparent.Shader,
                        new Vector2(1.65f, 2.65f),
                        Color.white);
                }
                return showerUnpoweredGraphic;
            }
        }

        private static Graphic ShowerReadyGraphic
        {
            get
            {
                if (showerReadyGraphic == null)
                {
                    showerReadyGraphic = GraphicDatabase.Get<Graphic_Single>(
                        "RDF/Hygiene/Shower_Ready",
                        ShaderTypeDefOf.Transparent.Shader,
                        new Vector2(1.65f, 2.65f),
                        Color.white);
                }
                return showerReadyGraphic;
            }
        }

        public override Graphic Graphic
        {
            get { return IsPowered ? ShowerReadyGraphic : ShowerUnpoweredGraphic; }
        }

        private bool PawnStillUsingThisShower(Pawn pawn)
        {
            if (pawn == null || pawn.CurJob == null || pawn.CurJob.def != RDFLatexCoatingDefOf.RDF_UseShower)
            {
                return false;
            }
            return pawn.CurJob.targetA.Thing == this;
        }

        public void BeginVisualCycle(Pawn pawn)
        {
            visualPawn = pawn;
            visualCycleTicks = 0;
            residualWaterTicks = 0;
            visualCycleActive = pawn != null;
        }

        public void FinishVisualCycle()
        {
            residualWaterTicks = 120;
            visualCycleActive = false;
            visualPawn = null;
            visualCycleTicks = 0;
        }

        public void CancelVisualCycle()
        {
            visualCycleActive = false;
            visualPawn = null;
            visualCycleTicks = 0;
        }

        private Pawn ResolveVisualPawn()
        {
            if (!visualCycleActive || visualPawn == null)
            {
                return null;
            }
            if (!PawnStillUsingThisShower(visualPawn) || !visualPawn.Spawned)
            {
                CancelVisualCycle();
                return null;
            }
            return visualPawn;
        }

        private float CurrentWaterStrength(Pawn pawn)
        {
            if (pawn == null)
            {
                return residualWaterTicks > 0 ? 0.24f : 0f;
            }
            if (visualCycleTicks < 100) return 0.50f;
            if (visualCycleTicks < 1320) return 0.90f;
            return 0.60f;
        }

        protected override void Tick()
        {
            base.Tick();
            Pawn pawn = ResolveVisualPawn();
            if (pawn != null)
            {
                visualCycleTicks++;
            }
            if (residualWaterTicks > 0)
            {
                residualWaterTicks--;
            }
        }

        public override void DynamicDrawPhaseAt(DrawPhase drawPhase, Vector3 drawLoc, bool flip = false)
        {
            base.DynamicDrawPhaseAt(drawPhase, drawLoc, flip);

            Pawn pawn = ResolveVisualPawn();
            if (pawn == null && residualWaterTicks <= 0)
            {
                return;
            }
            if (lastWaterDrawFrame == Time.frameCount)
            {
                return;
            }
            lastWaterDrawFrame = Time.frameCount;

            float strength = CurrentWaterStrength(pawn);
            if (strength <= 0f)
            {
                return;
            }

            Color waterColor = new Color(0.82f, 0.98f, 1.0f, strength);
            Graphic water = GraphicDatabase.Get<Graphic_Single>(
                "RDF/Hygiene/Shower_Water",
                ShaderTypeDefOf.Transparent.Shader,
                new Vector2(1.55f, 2.55f),
                waterColor);

            Vector3 waterLoc = TreatmentCell.ToVector3Shifted();
            waterLoc.y = drawLoc.y + 0.12f;
            water.Draw(waterLoc, Rot4.North, this);
        }

        public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn selPawn)
        {
            foreach (FloatMenuOption option in base.GetFloatMenuOptions(selPawn))
            {
                yield return option;
            }

            if (selPawn == null || selPawn.RaceProps == null || !selPawn.RaceProps.Humanlike)
            {
                yield break;
            }
            if (!IsPowered)
            {
                yield return new FloatMenuOption("Rinse off liquid latex (no power)", null);
                yield break;
            }
            if (RDFLatexCoatingUtility.GetCoating(selPawn) == null)
            {
                yield return new FloatMenuOption("Rinse off liquid latex (not coated)", null);
                yield break;
            }
            if (!selPawn.CanReach(TreatmentCell, PathEndMode.OnCell, Danger.Some))
            {
                yield return new FloatMenuOption("Rinse off liquid latex (no path)", null);
                yield break;
            }

            yield return new FloatMenuOption("Rinse off one liquid latex stage", delegate
            {
                Job job = JobMaker.MakeJob(RDFLatexCoatingDefOf.RDF_UseShower, this);
                job.targetB = TreatmentCell;
                selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            });
        }

        public override string GetInspectString()
        {
            string text = base.GetInspectString();
            if (!string.IsNullOrEmpty(text)) text += "\n";

            Pawn pawn = ResolveVisualPawn();
            if (!IsPowered)
            {
                text += "RDF shower: unpowered";
            }
            else if (pawn != null)
            {
                int percent = Mathf.Clamp((visualCycleTicks * 100) / 1500, 0, 100);
                text += "RDF shower: rinsing " + percent.ToString() + "%";
            }
            else if (residualWaterTicks > 0)
            {
                text += "RDF shower: wash complete";
            }
            else
            {
                text += "RDF shower: ready";
            }

            text += "\nRemoves one Liquid Latex coating stage per completed wash.";
            return text;
        }
    }

    [StaticConstructorOnStartup]
    public class Building_RDFDeconArc : Building_RDFRemovalTreatment
    {
        private Pawn visualPawn;
        private int visualCycleTicks;
        private int residualRinseTicks;
        private bool visualCycleActive;
        private int lastRinseDrawFrame = -1;

        private static Graphic deconUnpoweredGraphic;
        private static Graphic deconReadyGraphic;

        private static Graphic DeconUnpoweredGraphic
        {
            get
            {
                if (deconUnpoweredGraphic == null)
                {
                    deconUnpoweredGraphic = GraphicDatabase.Get<Graphic_Single>(
                        "RDF/Hygiene/DeconArc_Unpowered",
                        ShaderTypeDefOf.Transparent.Shader,
                        new Vector2(2.4f, 3.2f),
                        Color.white);
                }
                return deconUnpoweredGraphic;
            }
        }

        private static Graphic DeconReadyGraphic
        {
            get
            {
                if (deconReadyGraphic == null)
                {
                    deconReadyGraphic = GraphicDatabase.Get<Graphic_Single>(
                        "RDF/Hygiene/DeconArc_Ready",
                        ShaderTypeDefOf.Transparent.Shader,
                        new Vector2(2.4f, 3.2f),
                        Color.white);
                }
                return deconReadyGraphic;
            }
        }

        public override Graphic Graphic
        {
            get { return IsPowered ? DeconReadyGraphic : DeconUnpoweredGraphic; }
        }

        private bool PawnStillUsingThisArc(Pawn pawn)
        {
            if (pawn == null || pawn.CurJob == null || pawn.CurJob.def != RDFLatexCoatingDefOf.RDF_UseDeconArc)
            {
                return false;
            }

            return pawn.CurJob.targetA.Thing == this;
        }

        public void BeginVisualCycle(Pawn pawn)
        {
            visualPawn = pawn;
            visualCycleTicks = 0;
            residualRinseTicks = 0;
            visualCycleActive = pawn != null;
        }

        public void FinishVisualCycle()
        {
            residualRinseTicks = 150;
            visualCycleActive = false;
            visualPawn = null;
            visualCycleTicks = 0;
        }

        public void CancelVisualCycle()
        {
            visualCycleActive = false;
            visualPawn = null;
            visualCycleTicks = 0;
        }

        private Pawn ResolveVisualPawn()
        {
            if (!visualCycleActive || visualPawn == null)
            {
                return null;
            }

            if (!PawnStillUsingThisArc(visualPawn) || !visualPawn.Spawned)
            {
                CancelVisualCycle();
                return null;
            }

            return visualPawn;
        }

        private float CurrentRinseStrength(Pawn pawn)
        {
            if (pawn == null)
            {
                return residualRinseTicks > 0 ? 0.25f : 0f;
            }

            if (visualCycleTicks < 90) return 0.55f;
            if (visualCycleTicks < 760) return 1.0f;
            return 0.72f;
        }

        protected override void Tick()
        {
            base.Tick();

            Pawn pawn = ResolveVisualPawn();
            if (pawn != null)
            {
                visualCycleTicks++;
            }

            if (residualRinseTicks > 0)
            {
                residualRinseTicks--;
            }
        }

        public override void DynamicDrawPhaseAt(DrawPhase drawPhase, Vector3 drawLoc, bool flip = false)
        {
            base.DynamicDrawPhaseAt(drawPhase, drawLoc, flip);

            Pawn pawn = ResolveVisualPawn();
            if (pawn == null && residualRinseTicks <= 0)
            {
                return;
            }

            if (lastRinseDrawFrame == Time.frameCount)
            {
                return;
            }
            lastRinseDrawFrame = Time.frameCount;

            float strength = CurrentRinseStrength(pawn);
            if (strength <= 0f)
            {
                return;
            }

            Color rinseColor = new Color(0.74f, 0.98f, 1.0f, strength);
            Graphic mist = GraphicDatabase.Get<Graphic_Single>(
                "RDF/Hygiene/DeconArc_Mist",
                ShaderTypeDefOf.Transparent.Shader,
                new Vector2(2.0f, 2.65f),
                rinseColor);

            Vector3 mistLoc = TreatmentCell.ToVector3Shifted();
            mistLoc.y = drawLoc.y + 0.12f;
            mist.Draw(mistLoc, Rot4.North, this);
        }

        public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn selPawn)
        {
            foreach (FloatMenuOption option in base.GetFloatMenuOptions(selPawn))
            {
                yield return option;
            }

            if (selPawn == null || selPawn.RaceProps == null || !selPawn.RaceProps.Humanlike)
            {
                yield break;
            }
            if (!IsPowered)
            {
                yield return new FloatMenuOption("Run full latex decontamination (no power)", null);
                yield break;
            }
            if (RDFLatexCoatingUtility.GetCoating(selPawn) == null)
            {
                yield return new FloatMenuOption("Run full latex decontamination (not coated)", null);
                yield break;
            }
            if (!selPawn.CanReach(TreatmentCell, PathEndMode.OnCell, Danger.Some))
            {
                yield return new FloatMenuOption("Run full latex decontamination (no path)", null);
                yield break;
            }

            yield return new FloatMenuOption("Run full latex decontamination", delegate
            {
                Job job = JobMaker.MakeJob(RDFLatexCoatingDefOf.RDF_UseDeconArc, this);
                job.targetB = TreatmentCell;
                selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            });
        }

        public override string GetInspectString()
        {
            string text = base.GetInspectString();
            if (!string.IsNullOrEmpty(text)) text += "\n";

            Pawn pawn = ResolveVisualPawn();
            if (!IsPowered)
            {
                text += "Decon arc: unpowered";
            }
            else if (pawn != null)
            {
                int percent = Mathf.Clamp((visualCycleTicks * 100) / 900, 0, 100);
                text += "Decon arc: rinsing " + percent.ToString() + "%";
            }
            else if (residualRinseTicks > 0)
            {
                text += "Decon arc: cycle complete";
            }
            else
            {
                text += "Decon arc: ready";
            }

            text += "\nA completed cycle removes the entire Liquid Latex coating.";
            return text;
        }
    }

    public class JobDriver_UseRDFShower : JobDriver
    {
        private Building_RDFShower Shower
        {
            get { return job.GetTarget(TargetIndex.A).Thing as Building_RDFShower; }
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.GetTarget(TargetIndex.A), job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOn(delegate
            {
                Building_RDFShower shower = Shower;
                return shower == null || !shower.IsPowered || RDFLatexCoatingUtility.GetCoating(pawn) == null;
            });

            AddFinishAction(delegate
            {
                Building_RDFShower shower = Shower;
                if (shower != null)
                {
                    shower.CancelVisualCycle();
                    shower.RestoreAfterTreatment(pawn);
                }
            });

            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);

            Toil prepare = ToilMaker.MakeToil("RDF_PrepareForCoatingRinse");
            prepare.initAction = delegate
            {
                Building_RDFShower shower = Shower;
                if (shower == null || !shower.StripForTreatment(pawn))
                {
                    EndJobWith(JobCondition.Incompletable);
                }
            };
            prepare.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return prepare;

            Toil wash = ToilMaker.MakeToil("RDF_RinseLiquidLatexStage");
            wash.initAction = delegate
            {
                Building_RDFShower shower = Shower;
                if (shower != null)
                {
                    shower.BeginVisualCycle(pawn);
                }
            };
            wash.defaultCompleteMode = ToilCompleteMode.Delay;
            wash.defaultDuration = 1500;
            wash.socialMode = RandomSocialMode.Off;
            wash.tickAction = delegate
            {
                Building_RDFShower shower = Shower;
                if (shower != null)
                {
                    RDFTreatmentFacingUtility.HoldFrontFacing(pawn);
                }
                if (shower != null && pawn.Position != shower.TreatmentCell && pawn.pather != null && !pawn.pather.Moving)
                {
                    pawn.pather.StartPath(shower.TreatmentCell, PathEndMode.OnCell);
                }
            };
            yield return wash;

            Toil remove = ToilMaker.MakeToil("RDF_RemoveOneLiquidLatexStage");
            remove.initAction = delegate
            {
                if (RDFLatexCoatingUtility.RemoveOneStage(pawn))
                {
                    Building_RDFShower shower = Shower;
                    if (shower != null)
                    {
                        shower.FinishVisualCycle();
                    }
                    int stage = RDFLatexCoatingUtility.CoverageStage(pawn);
                    if (stage <= 0)
                    {
                        RDFLatexCoatingMoodUtility.ApplyMemory(pawn, LatexCoatingMoodContext.FullRemoval);
                        Messages.Message("Liquid latex coating completely rinsed away.", pawn, MessageTypeDefOf.PositiveEvent, false);
                    }
                    else
                    {
                        RDFLatexCoatingMoodUtility.ApplyMemory(pawn, LatexCoatingMoodContext.PartialRemoval);
                        Messages.Message("Liquid latex coating reduced to stage " + stage.ToString() + "/15.", pawn, MessageTypeDefOf.PositiveEvent, false);
                    }
                }
            };
            remove.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return remove;
        }
    }

    public class JobDriver_UseRDFDeconArc : JobDriver
    {
        private Building_RDFDeconArc Arc
        {
            get { return job.GetTarget(TargetIndex.A).Thing as Building_RDFDeconArc; }
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.GetTarget(TargetIndex.A), job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOn(delegate
            {
                Building_RDFDeconArc arc = Arc;
                return arc == null || !arc.IsPowered || RDFLatexCoatingUtility.GetCoating(pawn) == null;
            });

            AddFinishAction(delegate
            {
                Building_RDFDeconArc arc = Arc;
                if (arc != null)
                {
                    arc.CancelVisualCycle();
                    arc.RestoreAfterTreatment(pawn);
                }
            });

            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);

            Toil prepare = ToilMaker.MakeToil("RDF_PrepareForDecontamination");
            prepare.initAction = delegate
            {
                Building_RDFDeconArc arc = Arc;
                if (arc == null || !arc.StripForTreatment(pawn))
                {
                    EndJobWith(JobCondition.Incompletable);
                }
            };
            prepare.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return prepare;

            Toil cycle = ToilMaker.MakeToil("RDF_FullLatexDecontaminationCycle");
            cycle.initAction = delegate
            {
                Building_RDFDeconArc arc = Arc;
                if (arc != null)
                {
                    arc.BeginVisualCycle(pawn);
                }
            };
            cycle.defaultCompleteMode = ToilCompleteMode.Delay;
            cycle.defaultDuration = 900;
            cycle.socialMode = RandomSocialMode.Off;
            cycle.tickAction = delegate
            {
                Building_RDFDeconArc arc = Arc;
                if (arc != null)
                {
                    RDFTreatmentFacingUtility.HoldFrontFacing(pawn);
                    if (pawn.Position != arc.TreatmentCell && pawn.pather != null && !pawn.pather.Moving)
                    {
                        pawn.pather.StartPath(arc.TreatmentCell, PathEndMode.OnCell);
                    }
                }
            };
            yield return cycle;

            Toil clear = ToilMaker.MakeToil("RDF_ClearLiquidLatexCoating");
            clear.initAction = delegate
            {
                if (RDFLatexCoatingUtility.Clear(pawn))
                {
                    Building_RDFDeconArc arc = Arc;
                    if (arc != null)
                    {
                        arc.FinishVisualCycle();
                    }
                    RDFLatexCoatingMoodUtility.ApplyMemory(pawn, LatexCoatingMoodContext.FullRemoval);
                    Messages.Message("Liquid latex coating fully removed by decontamination.", pawn, MessageTypeDefOf.PositiveEvent, false);
                }
            };
            clear.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return clear;
        }
    }

}

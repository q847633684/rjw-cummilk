using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RDF.Furniture
{
    public static class RDFConstrainingDollCoatingUtility
    {
        public const int MaxStage = 15;
        public static readonly Color CoatingPurple = new Color(0.53f, 0.06f, 0.72f, 1f);
        private static HediffDef cachedDef;
        private static JobDef cachedFullyConstrainedJobDef;
        private static readonly Dictionary<Pawn, int> stageCache = new Dictionary<Pawn, int>();
        private static int stageCacheTick = int.MinValue;

        public static HediffDef Def
        {
            get
            {
                if (cachedDef == null) cachedDef = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_ConstrainingDollCoating");
                return cachedDef;
            }
        }

        public static JobDef FullyConstrainedJobDef
        {
            get
            {
                if (cachedFullyConstrainedJobDef == null) cachedFullyConstrainedJobDef = DefDatabase<JobDef>.GetNamedSilentFail("RDF_FullyConstrainedByDollCoating");
                return cachedFullyConstrainedJobDef;
            }
        }

        private static void PrepareStageCache()
        {
            int tick = Find.TickManager != null ? Find.TickManager.TicksGame : int.MinValue;
            if (tick != stageCacheTick)
            {
                stageCacheTick = tick;
                stageCache.Clear();
            }
        }

        public static void InvalidateStageCache(Pawn pawn)
        {
            if (pawn != null) stageCache.Remove(pawn);
        }

        public static int Stage(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || Def == null) return 0;
            PrepareStageCache();
            int cached;
            if (stageCache.TryGetValue(pawn, out cached)) return cached;
            Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(Def);
            int stage = h == null ? 0 : Mathf.Clamp(Mathf.FloorToInt(h.Severity), 0, MaxStage);
            stageCache[pawn] = stage;
            return stage;
        }

        public static float BodyOpacity(int stage)
        {
            if (stage <= 0) return 0f;
            if (stage <= 3) return 0.24f;
            if (stage <= 6) return 0.42f;
            if (stage <= 9) return 0.60f;
            if (stage <= 12) return 0.78f;
            if (stage <= 14) return 0.90f;
            return 0.98f;
        }

        public static float HeadOpacity(int stage)
        {
            if (stage < 13) return 0f;
            if (stage == 13) return 0.32f;
            if (stage == 14) return 0.68f;
            return 1f;
        }

        public static float SheenOpacity(int stage)
        {
            if (stage <= 0) return 0f;
            return Mathf.Clamp01(0.25f + stage / 15f * 0.75f);
        }

        public static Graphic Recolored(Graphic source, float opacity)
        {
            if (source == null || opacity <= 0f) return null;
            Color c = CoatingPurple;
            c.a = Mathf.Clamp01(opacity);
            try
            {
                return source.GetColoredVersion(ShaderTypeDefOf.Transparent.Shader, c, c);
            }
            catch
            {
                return null;
            }
        }

        public static Graphic RecoloredOpaqueBlend(Graphic source, float blend)
        {
            if (source == null || blend <= 0f) return source;
            try
            {
                float t = Mathf.Clamp01(blend);
                Color coat = CoatingPurple;
                coat.a = 1f;
                Color c1 = Color.Lerp(source.Color, coat, t);
                Color c2 = Color.Lerp(source.ColorTwo, coat, t);
                c1.a = 1f;
                c2.a = 1f;
                return source.GetColoredVersion(source.Shader, c1, c2);
            }
            catch
            {
                return source;
            }
        }

        public static void AddStage(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.health == null || Def == null) return;

            Hediff_ConstrainingDollCoating coating = pawn.health.hediffSet.GetFirstHediffOfDef(Def)
                as Hediff_ConstrainingDollCoating;
            if (coating == null)
            {
                coating = HediffMaker.MakeHediff(Def, pawn) as Hediff_ConstrainingDollCoating;
                if (coating == null) return;
                coating.Severity = 1f;
                pawn.health.AddHediff(coating);
            }
            else
            {
                coating.Severity = Mathf.Min(MaxStage, coating.Severity + 1f);
            }

            InvalidateStageCache(pawn);
            coating.ApplyCurrentStageNow();
            PortraitsCache.SetDirty(pawn);
            GlobalTextureAtlasManager.TryMarkPawnFrameSetDirty(pawn);
        }
    }

    public class Hediff_ConstrainingDollCoating : HediffWithComps
    {
        private int lastProcessedStage;
        private bool weaponDropped;
        private int nextSafetyEnforcementTick;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref lastProcessedStage, "rdfConstrainingCoatingLastStage", 0);
            Scribe_Values.Look(ref weaponDropped, "rdfConstrainingCoatingWeaponDropped", false);
        }

        public void ApplyCurrentStageNow()
        {
            Pawn p = pawn;
            if (p == null || p.Dead) return;

            int stage = RDFConstrainingDollCoatingUtility.Stage(p);
            if (stage <= 0) return;

            if (stage > lastProcessedStage)
            {
                for (int s = lastProcessedStage + 1; s <= stage; s++)
                {
                    if (s == 4 || s == 6 || s == 8 || s == 10)
                    {
                        StripOneApparelPiece(p);
                    }
                    else if (s == 12)
                    {
                        StripAllRemainingApparel(p);
                    }
                    else if (s == 13)
                    {
                        DropWeapon(p);
                    }
                }
                lastProcessedStage = stage;
            }

            if (stage >= 13 && !weaponDropped)
            {
                DropWeapon(p);
            }

            if (stage >= 15)
            {
                EnforceFullyConstrained(p);
            }
        }

        private void SafetyEnforcementTick()
        {
            Pawn p = pawn;
            if (p == null || p.Dead) return;
            int now = Find.TickManager.TicksGame;
            if (now < nextSafetyEnforcementTick) return;
            nextSafetyEnforcementTick = now + 60;
            ApplyCurrentStageNow();
        }

        public override void PostTick()
        {
            base.PostTick();
            SafetyEnforcementTick();
        }

        public override void PostTickInterval(int delta)
        {
            base.PostTickInterval(delta);
            SafetyEnforcementTick();
        }

        public override void PostRemoved()
        {
            Pawn p = pawn;
            RDFConstrainingDollCoatingUtility.InvalidateStageCache(p);
            if (p != null && p.jobs != null && p.CurJobDef == RDFConstrainingDollCoatingUtility.FullyConstrainedJobDef)
            {
                p.jobs.EndCurrentJob(JobCondition.InterruptForced, true, true);
                p.jobs.posture = PawnPosture.Standing;
            }
            base.PostRemoved();
        }

        private static int ApparelPriority(Apparel apparel)
        {
            if (apparel == null || apparel.def == null || apparel.def.apparel == null
                || apparel.def.apparel.layers == null) return 0;

            int score = 0;
            for (int i = 0; i < apparel.def.apparel.layers.Count; i++)
            {
                ApparelLayerDef layer = apparel.def.apparel.layers[i];
                string name = layer == null ? string.Empty : (layer.defName ?? string.Empty);
                if (name.IndexOf("Shell", StringComparison.OrdinalIgnoreCase) >= 0) score = Math.Max(score, 500);
                else if (name.IndexOf("Overhead", StringComparison.OrdinalIgnoreCase) >= 0) score = Math.Max(score, 450);
                else if (name.IndexOf("Middle", StringComparison.OrdinalIgnoreCase) >= 0) score = Math.Max(score, 350);
                else if (name.IndexOf("OnSkin", StringComparison.OrdinalIgnoreCase) >= 0) score = Math.Max(score, 250);
                else if (name.IndexOf("Belt", StringComparison.OrdinalIgnoreCase) >= 0) score = Math.Max(score, 150);
                else score = Math.Max(score, 100);
            }
            return score;
        }

        private static void StripOneApparelPiece(Pawn p)
        {
            if (p == null || p.apparel == null || p.apparel.WornApparel == null || p.apparel.WornApparel.Count == 0) return;

            Apparel best = null;
            int bestScore = int.MinValue;
            for (int i = 0; i < p.apparel.WornApparel.Count; i++)
            {
                Apparel a = p.apparel.WornApparel[i];
                int score = ApparelPriority(a);
                if (best == null || score > bestScore)
                {
                    best = a;
                    bestScore = score;
                }
            }
            DropApparel(p, best);
        }

        private static void StripAllRemainingApparel(Pawn p)
        {
            if (p == null || p.apparel == null || p.apparel.WornApparel == null) return;
            List<Apparel> worn = new List<Apparel>(p.apparel.WornApparel);
            for (int i = 0; i < worn.Count; i++) DropApparel(p, worn[i]);
        }

        private static void DropApparel(Pawn p, Apparel apparel)
        {
            if (p == null || apparel == null || p.apparel == null) return;
            p.apparel.Remove(apparel);
            if (p.Spawned && p.Map != null)
            {
                GenPlace.TryPlaceThing(apparel, p.Position, p.Map, ThingPlaceMode.Near);
            }
            if (p.Drawer != null && p.Drawer.renderer != null) p.Drawer.renderer.SetAllGraphicsDirty();
        }

        private void DropWeapon(Pawn p)
        {
            if (weaponDropped || p == null || p.equipment == null)
            {
                weaponDropped = true;
                return;
            }

            ThingWithComps weapon = p.equipment.Primary;
            if (weapon != null && p.Spawned && p.Map != null)
            {
                ThingWithComps dropped;
                p.equipment.TryDropEquipment(weapon, out dropped, p.Position, false);
            }
            weaponDropped = true;
        }

        private static void EnforceFullyConstrained(Pawn p)
        {
            if (p == null || p.Dead || p.jobs == null) return;
            JobDef def = RDFConstrainingDollCoatingUtility.FullyConstrainedJobDef;
            if (def == null) return;

            // Stage 15 now sets Moving to zero through the HediffDef. Vanilla can
            // therefore mark the pawn downed, making normal Rescue / Carry-to-bed
            // available. Never fight that state with the legacy standing lock.
            // !Spawned also covers pawns currently being carried.
            if (p.Downed || !p.Spawned)
            {
                if (p.CurJobDef == def)
                {
                    p.jobs.EndCurrentJob(JobCondition.InterruptForced, true, true);
                }
                return;
            }

            // Fallback for unusual races/mod interactions that remain standing
            // despite zero Moving capacity: keep the original hard immobilization.
            if (p.CurJobDef != def)
            {
                Job job = JobMaker.MakeJob(def);
                p.jobs.StartJob(job, JobCondition.InterruptForced);
            }
        }
    }

    public class JobDriver_RDFFullyConstrainedByDollCoating : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.AddEndCondition(delegate
            {
                // A fully coated pawn that Vanilla has downed must be left to
                // normal rescue/carry behavior instead of being forced standing.
                if (pawn.Downed || !pawn.Spawned) return JobCondition.Succeeded;
                return RDFConstrainingDollCoatingUtility.Stage(pawn) >= 15
                    ? JobCondition.Ongoing : JobCondition.Succeeded;
            });

            Toil held = ToilMaker.MakeToil("RDF_FullyConstrainedByDollCoating");
            held.defaultCompleteMode = ToilCompleteMode.Never;
            held.handlingFacing = true;
            held.socialMode = RandomSocialMode.Off;
            held.initAction = delegate
            {
                if (pawn.Downed || !pawn.Spawned) return;
                if (pawn.pather != null) pawn.pather.StopDead();
                pawn.jobs.posture = PawnPosture.Standing;
            };
            held.tickAction = delegate
            {
                if (pawn.Downed || !pawn.Spawned) return;
                if (pawn.pather != null && pawn.pather.Moving) pawn.pather.StopDead();
                if (pawn.jobs.posture != PawnPosture.Standing) pawn.jobs.posture = PawnPosture.Standing;
            };
            yield return held;
        }
    }

    public abstract class PawnRenderNode_ConstrainingDollCoatingBase : PawnRenderNode
    {
        protected PawnRenderNode_ConstrainingDollCoatingBase(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }

        protected abstract Graphic SourceGraphic(Pawn pawn);
        protected abstract float Opacity(Pawn pawn);

        public override Graphic GraphicFor(Pawn pawn)
        {
            return RDFConstrainingDollCoatingUtility.Recolored(SourceGraphic(pawn), Opacity(pawn));
        }
    }

    public class PawnRenderNode_ConstrainingDollCoatingBody : PawnRenderNode_ConstrainingDollCoatingBase
    {
        public PawnRenderNode_ConstrainingDollCoatingBody(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }
        protected override Graphic SourceGraphic(Pawn pawn) { return RDFLatexCoatingRenderUtility.BodyGraphic(pawn, tree); }
        protected override float Opacity(Pawn pawn) { return RDFConstrainingDollCoatingUtility.BodyOpacity(RDFConstrainingDollCoatingUtility.Stage(pawn)); }
    }

    public class PawnRenderNode_ConstrainingDollCoatingBodySheen : PawnRenderNode
    {
        public PawnRenderNode_ConstrainingDollCoatingBodySheen(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }
        public override Graphic GraphicFor(Pawn pawn)
        {
            int stage = RDFConstrainingDollCoatingUtility.Stage(pawn);
            return RDFLatexCoatingRenderUtility.BodyTypeGlossGraphic(pawn, tree, RDFConstrainingDollCoatingUtility.SheenOpacity(stage));
        }
    }

    public class PawnRenderNode_ConstrainingDollCoatingHead : PawnRenderNode_ConstrainingDollCoatingBase
    {
        public PawnRenderNode_ConstrainingDollCoatingHead(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }
        protected override Graphic SourceGraphic(Pawn pawn) { return RDFLatexCoatingRenderUtility.HeadGraphic(pawn, tree); }
        protected override float Opacity(Pawn pawn) { return RDFConstrainingDollCoatingUtility.HeadOpacity(RDFConstrainingDollCoatingUtility.Stage(pawn)); }
    }

    public class PawnRenderNode_ConstrainingDollCoatingHair : PawnRenderNode_ConstrainingDollCoatingBase
    {
        public PawnRenderNode_ConstrainingDollCoatingHair(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }
        protected override Graphic SourceGraphic(Pawn pawn) { return RDFLatexCoatingRenderUtility.HairGraphic(pawn, tree); }
        protected override float Opacity(Pawn pawn) { return RDFConstrainingDollCoatingUtility.HeadOpacity(RDFConstrainingDollCoatingUtility.Stage(pawn)); }
    }

    public class PawnRenderNodeWorker_ConstrainingDollCoatingBody : PawnRenderNodeWorker
    {
        public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
        {
            return base.CanDrawNow(node, parms) && parms.pawn != null && RDFConstrainingDollCoatingUtility.Stage(parms.pawn) > 0;
        }
    }

    public class PawnRenderNodeWorker_ConstrainingDollCoatingHead : PawnRenderNodeWorker
    {
        public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
        {
            return base.CanDrawNow(node, parms) && parms.pawn != null && RDFConstrainingDollCoatingUtility.Stage(parms.pawn) >= 13;
        }
    }
}

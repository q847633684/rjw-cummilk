using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using rjw;
using RJW_Onahole.Extensions;
using RJW_Onahole.Jobs;

namespace RDF.Anomaly.Onahole
{
    [StaticConstructorOnStartup]
    public static class MetallicSinkholeOnaholeBootstrap
    {
        static MetallicSinkholeOnaholeBootstrap()
        {
            Building_RDFMetallicSinkhole.OnaholeIntegrationLoaded = true;
            Harmony harmony = new Harmony("rdf.rubberdollfactory.anomaly.metallicsinkhole.onahole.v04b0j2c");
            harmony.PatchAll(Assembly.GetExecutingAssembly());
            Log.Message("[RDF Anomaly] v0.4b0j2c Metallic Sinkhole Onahole integration loaded (exact Furniture DrawPos geometry).");
        }
    }

    [HarmonyPatch(typeof(Pawn), "ThreatDisabled")]
    public static class Patch_Pawn_ThreatDisabled_MetallicSinkhole
    {
        public static void Postfix(Pawn __instance, ref bool __result)
        {
            if (__result || __instance == null) return;
            if (MetallicSinkholeUtility.TrapForCurrentOccupant(__instance) != null) __result = true;
        }
    }

    [HarmonyPatch(typeof(Thing), "TakeDamage")]
    public static class Patch_Thing_TakeDamage_MetallicSinkhole
    {
        public static bool Prefix(Thing __instance, ref DamageWorker.DamageResult __result)
        {
            Pawn pawn = __instance as Pawn;
            if (pawn == null || MetallicSinkholeUtility.TrapForCurrentOccupant(pawn) == null) return true;
            __result = new DamageWorker.DamageResult();
            return false;
        }
    }

    public class JobDriver_BeOnahole_MetallicSinkhole : JobDriver_BeOnahole
    {
        private static readonly FieldInfo LastStimulationField = typeof(JobDriver_BeOnahole).GetField("lastStimulation", BindingFlags.Instance | BindingFlags.NonPublic);
        private bool rdfSexPropsWarningLogged;

        private bool EnsureRDFMachineSexProps()
        {
            if (pawn == null) return false;
            try
            {
                SexProps props = SexUtility.SelectSextype(pawn, null, false, false);
                if (props == null)
                {
                    if (!rdfSexPropsWarningLogged)
                    {
                        rdfSexPropsWarningLogged = true;
                        Log.Warning("[RDF Anomaly] Onahole 3.2.6 could not create machine SexProps for " + pawn.LabelShort + "; stimulation is skipped instead of throwing.");
                    }
                    this.Sexprops = null;
                    return false;
                }
                props.pawn = pawn;
                props.partner = null;
                props.isRape = true;
                props.isWhoring = false;
                this.Sexprops = props;
                return true;
            }
            catch (Exception ex)
            {
                if (!rdfSexPropsWarningLogged)
                {
                    rdfSexPropsWarningLogged = true;
                    Log.Warning("[RDF Anomaly] Onahole machine SexProps initialization failed for " + pawn.LabelShort + ": " + ex.Message);
                }
                this.Sexprops = null;
                return false;
            }
        }

        private Building_RDFMetallicSinkhole Sinkhole
        {
            get { return job == null ? null : job.GetTarget(TargetIndex.B).Thing as Building_RDFMetallicSinkhole; }
        }

        public override Rot4 ForcedLayingRotation
        {
            get { return Sinkhole != null ? Rot4.South : base.ForcedLayingRotation; }
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            Building_RDFMetallicSinkhole sinkhole = Sinkhole;
            if (sinkhole == null)
            {
                IEnumerable<Toil> original = base.MakeNewToils();
                if (original != null) foreach (Toil toil in original) yield return toil;
                yield break;
            }

            pawn.jobs.posture = PawnPosture.LayingInBedFaceUp;
            EnsureRDFMachineSexProps();
            this.neverendingsex = true;

            this.AddEndCondition(delegate
            {
                if (!sinkhole.Spawned || !sinkhole.IsLiveOnaholeUser(pawn)) return JobCondition.Succeeded;
                return JobCondition.Ongoing;
            });

            this.AddFinishAction(delegate(JobCondition condition)
            {
                if (pawn != null && pawn.jobs != null) pawn.jobs.posture = PawnPosture.Standing;
            });

            Toil contained = ToilMaker.MakeToil("RDF_RealBeOnaholeInMetallicSinkhole");
            contained.defaultCompleteMode = ToilCompleteMode.Never;
            contained.handlingFacing = true;
            contained.socialMode = RandomSocialMode.Off;
            contained.initAction = delegate
            {
                if (pawn.pather != null) pawn.pather.StopDead();
                pawn.jobs.curDriver.asleep = false;
                pawn.jobs.posture = PawnPosture.LayingInBedFaceUp;
                pawn.Position = sinkhole.Position;
                pawn.Rotation = Rot4.South;
                PortraitsCache.SetDirty(pawn);
                GlobalTextureAtlasManager.TryMarkPawnFrameSetDirty(pawn);
            };
            contained.tickAction = delegate
            {
                if (!sinkhole.IsLiveOnaholeUser(pawn)) return;
                if (pawn.Position != sinkhole.Position) pawn.Position = sinkhole.Position;
                pawn.Rotation = Rot4.South;
                pawn.jobs.curDriver.asleep = false;

                if (pawn.IsHashIntervalTick(60) && (this.Sexprops != null || EnsureRDFMachineSexProps()))
                {
                    this.AddOrgasmProgress(Rand.RangeInclusive(5, 10));
                    this.AddOrgasmProgress(Rand.RangeInclusive(5, 10));
                    if (LastStimulationField != null) LastStimulationField.SetValue(this, Find.TickManager.TicksGame);
                }
            };
            yield return contained;
        }
    }

    [HarmonyPatch(typeof(OnaholeExt), "IsOnahole")]
    public static class Patch_OnaholeExt_IsOnahole_MetallicSinkhole
    {
        public static void Postfix(Pawn pawn, ref bool __result)
        {
            if (__result || pawn == null || pawn.CurJob == null || pawn.CurJob.def == null) return;
            if (pawn.CurJob.def.defName != "RDF_BeOnaholeMetallicSinkhole") return;
            Building_RDFMetallicSinkhole sinkhole = pawn.CurJob.GetTarget(TargetIndex.B).Thing as Building_RDFMetallicSinkhole;
            if (sinkhole != null && sinkhole.IsLiveOnaholeUser(pawn)) __result = true;
        }
    }


    // Furniture v1.0 RC1 p13 only redirects Pawn.DrawPos while the captive is in
    // the full Onahole sinkhole job. Do not shift the pawn during stages 1-14.
    [HarmonyPatch]
    public static class Patch_Pawn_DrawPos_MetallicSinkhole
    {
        public static MethodBase TargetMethod()
        {
            return AccessTools.PropertyGetter(typeof(Pawn), "DrawPos");
        }

        public static void Postfix(Pawn __instance, ref Vector3 __result)
        {
            Building_RDFMetallicSinkhole sinkhole = MetallicSinkholeUtility.TrapForCurrentOccupant(__instance);
            if (sinkhole == null || __instance.CurJobDef != MetallicSinkholeDefCache.OnaholeJob) return;
            __result = sinkhole.GetNativeOnaholeDrawPos(__result);
        }
    }

    [HarmonyPatch(typeof(PawnRenderer))]
    public static class Patch_PawnRenderer_BodyAngle_MetallicSinkhole
    {
        private static readonly FieldInfo PawnField = AccessTools.Field(typeof(PawnRenderer), "pawn");
        [HarmonyPostfix]
        [HarmonyPatch("BodyAngle")]
        public static void Postfix(PawnRenderer __instance, ref float __result)
        {
            if (__instance == null || PawnField == null) return;
            Pawn pawn = PawnField.GetValue(__instance) as Pawn;
            Building_RDFMetallicSinkhole sinkhole = MetallicSinkholeUtility.TrapForCurrentOccupant(pawn);
            if (sinkhole != null && pawn.CurJobDef == MetallicSinkholeDefCache.OnaholeJob) __result = 0f;
        }
    }

    [HarmonyPatch]
    public static class Patch_PawnRenderer_RenderPawnAt_MetallicSinkhole
    {
        private static readonly FieldInfo PawnField = AccessTools.Field(typeof(PawnRenderer), "pawn");
        public static IEnumerable<MethodBase> TargetMethods()
        {
            List<MethodInfo> methods = AccessTools.GetDeclaredMethods(typeof(PawnRenderer));
            for (int i = 0; i < methods.Count; i++)
            {
                MethodInfo method = methods[i];
                if (method != null && method.Name == "RenderPawnAt") yield return method;
            }
        }
        public static void Postfix(PawnRenderer __instance)
        {
            if (__instance == null || PawnField == null) return;
            Pawn pawn = PawnField.GetValue(__instance) as Pawn;
            Building_RDFMetallicSinkhole sinkhole = MetallicSinkholeUtility.TrapForCurrentOccupant(pawn);
            if (sinkhole != null && pawn.CurJobDef != MetallicSinkholeDefCache.OnaholeJob) sinkhole = null;
            if (sinkhole != null) sinkhole.DrawNativeOnaholeAfterPawn(pawn.DrawPos);
        }
    }
}

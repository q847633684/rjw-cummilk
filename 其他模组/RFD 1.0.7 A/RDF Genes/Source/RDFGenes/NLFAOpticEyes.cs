using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RDFGenes
{
    /// <summary>
    /// NL Facial Animation 1.6 stock does not expose targetGeneDefs on EyeballTypeDef.
    /// Keep RDF eyes as ordinary probability=0 NLFA EyeballTypeDefs, then select the
    /// correct Def through NLFA's existing EyeballControllerComp.FaceTypeDefName.
    /// No FacialAnimation assembly reference is required: the bridge is reflection-only.
    /// </summary>
    public static class RDFNLFAOpticEyeBridge
    {
        private const string ControllerTypeName = "FacialAnimation.EyeballControllerComp";
        private const string PropertyName = "FaceTypeDefName";
        private const string Prefix = "RDF_OpticEye";

        private static Type cachedControllerType;
        private static MethodInfo cachedGetter;
        private static MethodInfo cachedSetter;
        private static bool reflectionResolved;
        private static bool reflectionAvailable;

        private static void ResolveReflection()
        {
            if (reflectionResolved) return;
            reflectionResolved = true;

            cachedControllerType = AccessTools.TypeByName(ControllerTypeName);
            if (cachedControllerType == null) return;

            PropertyInfo prop = AccessTools.Property(cachedControllerType, PropertyName);
            if (prop == null) return;

            cachedGetter = prop.GetGetMethod(true);
            cachedSetter = prop.GetSetMethod(true);
            reflectionAvailable = cachedGetter != null && cachedSetter != null;

            if (reflectionAvailable)
                Log.Message("[RDF Genes] NLFA Optic Sensor bridge ready: EyeballControllerComp.FaceTypeDefName will be driven by RDF_Gene_OpticSensorMesh.");
            else
                Log.Warning("[RDF Genes] NLFA EyeballControllerComp was found, but FaceTypeDefName getter/setter was unavailable.");
        }

        private static ThingComp FindController(Pawn pawn)
        {
            ResolveReflection();
            if (!reflectionAvailable || pawn == null || pawn.AllComps == null) return null;

            List<ThingComp> comps = pawn.AllComps;
            for (int i = 0; i < comps.Count; i++)
            {
                ThingComp comp = comps[i];
                if (comp == null) continue;
                Type t = comp.GetType();
                if (t == cachedControllerType || t.FullName == ControllerTypeName) return comp;
            }
            return null;
        }

        public static string GetCurrentEyeType(Pawn pawn)
        {
            ThingComp comp = FindController(pawn);
            if (comp == null) return null;
            try
            {
                object value = cachedGetter.Invoke(comp, null);
                return value as string;
            }
            catch { return null; }
        }

        public static bool IsRDFEyeType(string value)
        {
            return !string.IsNullOrEmpty(value) && value.StartsWith(Prefix, StringComparison.Ordinal);
        }

        public static string DeterministicEyeType(Pawn pawn)
        {
            if (pawn == null) return "RDF_OpticEyeNormal";
            bool female = pawn.gender == Gender.Female;
            int count = female ? 4 : 3;
            int id = pawn.thingIDNumber;
            if (id < 0) id = -id;
            switch (id % count)
            {
                case 1: return "RDF_OpticEyeWide";
                case 2: return "RDF_OpticEyePointy";
                case 3: return "RDF_OpticEyeDull";
                default: return "RDF_OpticEyeNormal";
            }
        }

        public static bool SetEyeType(Pawn pawn, string defName)
        {
            if (string.IsNullOrEmpty(defName)) return false;
            ThingComp comp = FindController(pawn);
            if (comp == null) return false;

            try
            {
                string current = cachedGetter.Invoke(comp, null) as string;
                if (current == defName) return true;
                cachedSetter.Invoke(comp, new object[] { defName });
                RDFGeneUtility.RefreshVisuals(pawn);
                return true;
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Genes] NLFA Optic Sensor eye selection failed for " + (pawn != null ? pawn.LabelShortCap : "pawn") + ": " + ex.GetType().Name + ": " + ex.Message);
                return false;
            }
        }
    }

    public class Gene_RDFOpticSensorMesh : Gene_RDFPermanentHediff
    {
        private string previousNLFAEyeType;
        private string assignedNLFAEyeType;
        private bool loggedMissingController;

        public override void PostAdd()
        {
            base.PostAdd();
            if (!ModsConfig.IsActive("Nals.FacialAnimation")) return;

            string current = RDFNLFAOpticEyeBridge.GetCurrentEyeType(pawn);
            if (!RDFNLFAOpticEyeBridge.IsRDFEyeType(current) && !string.IsNullOrEmpty(current))
                previousNLFAEyeType = current;

            EnsureOpticEye();
        }

        public override void Tick()
        {
            base.Tick();
            if (pawn == null || !pawn.IsHashIntervalTick(300) || !ModsConfig.IsActive("Nals.FacialAnimation")) return;
            EnsureOpticEye();
        }

        private void EnsureOpticEye()
        {
            if (pawn == null) return;
            if (string.IsNullOrEmpty(assignedNLFAEyeType))
                assignedNLFAEyeType = RDFNLFAOpticEyeBridge.DeterministicEyeType(pawn);

            string current = RDFNLFAOpticEyeBridge.GetCurrentEyeType(pawn);
            if (!RDFNLFAOpticEyeBridge.IsRDFEyeType(current) && !string.IsNullOrEmpty(current) && string.IsNullOrEmpty(previousNLFAEyeType))
                previousNLFAEyeType = current;

            if (current == assignedNLFAEyeType)
            {
                loggedMissingController = false;
                return;
            }

            if (RDFNLFAOpticEyeBridge.SetEyeType(pawn, assignedNLFAEyeType))
            {
                loggedMissingController = false;
                return;
            }

            // Gene/face comps may be initialized in different order during generation or Character Editor changes.
            // Retry quietly on the normal 300-tick gene interval; log only once per pawn.
            if (!loggedMissingController)
            {
                Log.Message("[RDF Genes] Optic Sensor Mesh is waiting for NLFA EyeballControllerComp on " + pawn.LabelShortCap + "; it will retry automatically.");
                loggedMissingController = true;
            }
        }

        public override void PostRemove()
        {
            if (ModsConfig.IsActive("Nals.FacialAnimation"))
            {
                string restore = !string.IsNullOrEmpty(previousNLFAEyeType) ? previousNLFAEyeType : "EyeNormal";
                RDFNLFAOpticEyeBridge.SetEyeType(pawn, restore);
            }
            base.PostRemove();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref previousNLFAEyeType, "rdfPreviousNLFAEyeType");
            Scribe_Values.Look(ref assignedNLFAEyeType, "rdfAssignedNLFAEyeType");
        }
    }
}

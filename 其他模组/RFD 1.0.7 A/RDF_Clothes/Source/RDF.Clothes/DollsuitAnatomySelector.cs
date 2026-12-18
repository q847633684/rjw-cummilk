using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using SizedApparel;
using UnityEngine;
using Verse;

namespace RDF.Clothes
{
    [StaticConstructorOnStartup]
    public static class RDFClothesBootstrap
    {
        static RDFClothesBootstrap()
        {
            new Harmony("rdf.clothes.v03v.armored-petsuit").PatchAll();
            Log.Message("[RDF Clothes] v0.3v: locked Dollsuit + Armored Vacsuit + integrated RDF Pet Suit active; TPS pass 2 shared map scanner enabled.");
        }
    }

    internal static class RDFDollsuitFixedDragon
    {
        internal const string DollsuitDefName = "RDF_Dollsuit";

        internal static bool WearingDollsuit(Pawn pawn)
        {
            if (pawn == null || pawn.apparel == null || pawn.apparel.WornApparel == null) return false;
            List<Apparel> worn = pawn.apparel.WornApparel;
            int i;
            for (i = 0; i < worn.Count; i++)
            {
                Apparel a = worn[i];
                if (a != null && a.def != null && a.def.defName == DollsuitDefName) return true;
            }
            return false;
        }
    }

    // Keep the already-tested original Sized Apparel Penis bone position/pivot.
    // Sized Apparel builds differ in the declaring Comp class and RimWorld 1.6 changed
    // DrawData's directional member layout. Resolve both dynamically so this remains
    // compatible without changing the already-approved Dollsuit behavior.
    [HarmonyPatch]
    internal static class Patch_RDFDollsuitUseNativePenisBoneAnchor
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            Assembly asm = typeof(SizedApparelApparelRenderNode).Assembly;
            Type[] types;
            try
            {
                types = asm.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = ex.Types;
            }

            if (types == null) yield break;
            for (int i = 0; i < types.Length; i++)
            {
                Type type = types[i];
                if (type == null) continue;
                MethodInfo[] methods;
                try
                {
                    methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                }
                catch
                {
                    continue;
                }

                for (int j = 0; j < methods.Length; j++)
                {
                    MethodInfo method = methods[j];
                    if (method != null && method.Name == "MakeApparelPartRenderNode" &&
                        typeof(SizedApparelApparelRenderNode).IsAssignableFrom(method.ReturnType))
                    {
                        yield return method;
                    }
                }
            }
        }

        private static void CopyRotationalData(DrawData target, DrawData source)
        {
            if (target == null || source == null) return;

            // Scale exists on DrawData in the current RimWorld API and is part of the
            // approved native Sized Apparel anchor we preserve.
            target.scale = source.scale;

            Type drawDataType = typeof(DrawData);
            Type rotationType = typeof(DrawData.RotationalData);
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            FieldInfo[] fields = drawDataType.GetFields(flags);
            for (int i = 0; i < fields.Length; i++)
            {
                FieldInfo field = fields[i];
                if (field != null && field.FieldType == rotationType && !field.IsInitOnly)
                {
                    field.SetValue(target, field.GetValue(source));
                }
            }

            PropertyInfo[] properties = drawDataType.GetProperties(flags);
            for (int i = 0; i < properties.Length; i++)
            {
                PropertyInfo property = properties[i];
                if (property == null || property.PropertyType != rotationType || !property.CanRead || !property.CanWrite) continue;
                if (property.GetIndexParameters().Length != 0) continue;
                try
                {
                    property.SetValue(target, property.GetValue(source, null), null);
                }
                catch
                {
                    // A non-public accessor can differ between RimWorld builds; fields above
                    // already cover the normal implementation, so an inaccessible property is safe to skip.
                }
            }
        }

        static void Postfix(SizedApparelApparelRenderNode __result)
        {
            if (__result == null || __result.apparel == null || __result.apparel.def == null ||
                __result.apparel.def.defName != RDFDollsuitFixedDragon.DollsuitDefName ||
                __result.renderPartName != "Penis" || __result.part == null || __result.Props == null)
            {
                return;
            }

            __result.part.UpdateOffsetsAndLayers();
            DrawData source = __result.part.drawData;
            DrawData target = __result.Props.drawData;
            CopyRotationalData(target, source);
        }
    }

    // SA's apparel part discovery still decides whether this pawn has a penis. We only ensure
    // that a severity of -1 never creates a phantom fixed overlay.
    [HarmonyPatch(typeof(SizedApparelApparelRenderNodeWorker), "CanDrawNow")]
    internal static class Patch_RDFDollsuitNoPhantomFixedDragon
    {
        static void Postfix(PawnRenderNode node, PawnDrawParms parms, ref bool __result)
        {
            if (!__result) return;
            SizedApparelApparelRenderNode n = node as SizedApparelApparelRenderNode;
            if (n == null || n.apparel == null || n.apparel.def == null ||
                n.apparel.def.defName != RDFDollsuitFixedDragon.DollsuitDefName ||
                n.renderPartName != "Penis") return;

            if (n.part == null || n.part.currentSeverityInt < 0) __result = false;
        }
    }

    // Prevent the normal naked SA/RJW penis and balls from being drawn through/over the suit.
    [HarmonyPatch(typeof(SizedApparelRenderNodeWorker), "CanDrawNow")]
    internal static class Patch_RDFDollsuitHideNativePenisAndBalls
    {
        static void Postfix(PawnRenderNode node, PawnDrawParms parms, ref bool __result)
        {
            if (!__result || parms.pawn == null) return;
            SizedApparelRenderNode nativeNode = node as SizedApparelRenderNode;
            if (nativeNode == null || nativeNode.part == null) return;

            SizedApparelBodyPartOf partOf = nativeNode.part.bodyPartOf;
            if (partOf != SizedApparelBodyPartOf.Penis && partOf != SizedApparelBodyPartOf.Balls) return;
            if (!RDFDollsuitFixedDragon.WearingDollsuit(parms.pawn)) return;

            __result = false;
        }
    }
}

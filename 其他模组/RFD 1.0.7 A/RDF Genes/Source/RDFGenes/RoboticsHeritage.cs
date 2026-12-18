using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RDFGenes
{

    /// <summary>
    /// Stable per-pawn renderer for the six approved Synthetic Dermis patch layouts.
    /// The variant is derived only from the pawn's persistent thingIDNumber, so it
    /// never rerolls per frame and requires no ticking or global render patch.
    /// </summary>
    public class RDFDermisRenderNodeProperties : PawnRenderNodeProperties
    {
        public string textureBasePath;
        public int variantCount = 6;

        public RDFDermisRenderNodeProperties()
        {
            pawnType = RenderNodePawnType.Any;
            nodeClass = typeof(RDFDermisRenderNode);
            workerClass = typeof(PawnRenderNodeWorker_AttachmentBody);
        }
    }

    public class RDFDermisRenderNode : PawnRenderNode
    {
        private readonly RDFDermisRenderNodeProperties rdfProps;
        private readonly Pawn rdfPawn;

        public RDFDermisRenderNode(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree) : base(pawn, props, tree)
        {
            rdfPawn = pawn;
            rdfProps = props as RDFDermisRenderNodeProperties;
        }

        public override Graphic GraphicFor(Pawn pawn)
        {
            Pawn usePawn = pawn ?? rdfPawn;
            if (usePawn == null || rdfProps == null || string.IsNullOrEmpty(rdfProps.textureBasePath)) return null;

            int count = Math.Max(1, rdfProps.variantCount);
            int id = usePawn.thingIDNumber;
            if (id < 0) id = -id;
            int variant = (id % count) + 1;
            string path = rdfProps.textureBasePath + "/Variant" + variant.ToString("00") + "/RDF_SyntheticDermis_FemaleStandard";
            return GraphicDatabase.Get<Graphic_Multi>(path, ShaderDatabase.Cutout, UnityEngine.Vector2.one, UnityEngine.Color.white);
        }
    }

    /// <summary>
    /// Stable public hooks for RDF Robotics and other RDF modules.
    /// These methods deliberately use the existing per-pawn gene cache instead of new tick/render scans.
    /// </summary>
    public static class RDFRoboticsHeritageUtility
    {
        public static bool HasBatteryInterface(Pawn pawn)
        {
            return RDFGeneUtility.HasGene(pawn, "RDF_Gene_BatteryInterface");
        }

        public static bool HasChargingPort(Pawn pawn)
        {
            return RDFGeneUtility.HasGene(pawn, "RDF_Gene_ChargingPort");
        }

        public static bool HasNeuralComputingPort(Pawn pawn)
        {
            return RDFGeneUtility.HasGene(pawn, "RDF_Gene_NeuralComputingPort");
        }

        public static bool CanUseRDFChargingDock(Pawn pawn)
        {
            return HasBatteryInterface(pawn) && (HasChargingPort(pawn) || HasNeuralComputingPort(pawn));
        }
    }

    /// <summary>
    /// Adds one permanent RDF Hediff to every matching vanilla body part.
    /// This is used for the visible Living Latex Organ entries and performs no periodic polling.
    /// </summary>
    public class Gene_RDFLivingLatexOrgans : Gene
    {
        private static readonly string[] OrganPartNames = { "Heart", "Lung", "Liver", "Kidney" };

        public override void PostAdd()
        {
            base.PostAdd();
            EnsureOrgans(pawn);
        }

        public override void PostRemove()
        {
            RemoveOrgans(pawn);
            base.PostRemove();
        }

        private static HediffDef DefForPart(string partDefName)
        {
            switch (partDefName)
            {
                case "Heart": return RDFGeneUtility.GetHediffDefCached("RDF_LivingLatexHeart");
                case "Lung": return RDFGeneUtility.GetHediffDefCached("RDF_LivingLatexLung");
                case "Liver": return RDFGeneUtility.GetHediffDefCached("RDF_LivingLatexLiver");
                case "Kidney": return RDFGeneUtility.GetHediffDefCached("RDF_LivingLatexKidney");
                default: return null;
            }
        }

        private static void EnsureOrgans(Pawn p)
        {
            if (p == null || p.health == null || p.RaceProps == null || p.RaceProps.body == null) return;
            List<BodyPartRecord> parts = p.RaceProps.body.AllParts;
            for (int i = 0; i < parts.Count; i++)
            {
                BodyPartRecord part = parts[i];
                if (part == null || part.def == null) continue;
                if (p.health.hediffSet.PartIsMissing(part)) continue;
                string name = part.def.defName;
                if (Array.IndexOf(OrganPartNames, name) < 0) continue;
                HediffDef hDef = DefForPart(name);
                if (hDef == null) continue;
                bool found = false;
                List<Hediff> hediffs = p.health.hediffSet.hediffs;
                for (int h = 0; h < hediffs.Count; h++)
                {
                    Hediff existing = hediffs[h];
                    if (existing != null && existing.def == hDef && existing.Part == part)
                    {
                        found = true;
                        break;
                    }
                }
                if (!found) p.health.AddHediff(hDef, part);
            }
        }

        private static void RemoveOrgans(Pawn p)
        {
            if (p == null || p.health == null) return;
            List<Hediff> hediffs = p.health.hediffSet.hediffs;
            for (int i = hediffs.Count - 1; i >= 0; i--)
            {
                Hediff h = hediffs[i];
                if (h == null || h.def == null) continue;
                string name = h.def.defName;
                if (name == "RDF_LivingLatexHeart" || name == "RDF_LivingLatexLung" ||
                    name == "RDF_LivingLatexLiver" || name == "RDF_LivingLatexKidney")
                {
                    p.health.RemoveHediff(h);
                }
            }
        }
    }

    /// <summary>
    /// Charging Port is the TWO-port lower-back interface. It grants Battery Interface once.
    /// It intentionally does not remove Battery Interface when the port gene is later removed.
    /// </summary>
    public class Gene_RDFChargingPort : Gene
    {
        private static readonly FieldInfo XenogeneField = AccessTools.Field(typeof(Gene), "xenogene");

        public override void PostAdd()
        {
            base.PostAdd();
            if (pawn == null || pawn.genes == null) return;
            if (RDFGeneUtility.HasGene(pawn, "RDF_Gene_BatteryInterface")) return;

            GeneDef battery = RDFGeneUtility.GetGeneDefCached("RDF_Gene_BatteryInterface");
            if (battery == null) return;

            // Preserve inheritance semantics when the private Gene.xenogene field is available.
            // If RimWorld changes that field, fall back to xenogene=true rather than failing.
            bool asXenogene = true;
            try
            {
                if (XenogeneField != null)
                {
                    object value = XenogeneField.GetValue(this);
                    if (value is bool) asXenogene = (bool)value;
                }
            }
            catch { }

            pawn.genes.AddGene(battery, asXenogene);
        }
    }

    /// <summary>
    /// Atomic RDF-owned anatomy package. The core assembly never references RJW types directly.
    /// If RJW is absent, the four HediffDefs do not exist and the gene remains a harmless marker.
    /// If RJW is present, it replaces sex-part Hediffs on Chest/Genitals/Anus exactly once during setup.
    /// </summary>
    public class Gene_RDFMechGenitals : Gene
    {
        private bool initializationComplete;
        private int initializationAttempts;
        private bool rjwInteractionBridgeInitialized;
        private bool loggedRJWBridgeStatus;

        private static bool rjwReflectionResolved;
        private static Type rjwSexPartCompType;
        private static MethodInfo rjwTryGetSexPartCompMethod;
        private static MethodInfo rjwSexPartInitMethod;
        private static MethodInfo rjwSexPartUpdateSeverityMethod;
        private static MethodInfo rjwSexPartSetSeverityMethod;
        private static FieldInfo rjwSexPartFluidMultiplierField;
        private static MethodInfo rjwSexPartAdderMakePartMethod;
        private static MethodInfo rjwGenderChangeSexMethod;
        private int rjwNativeCompatibilityVersion;
        private const int CurrentRJWNativeCompatibilityVersion = 1;

        public override void PostAdd()
        {
            base.PostAdd();
            bool wasCorrect = IsAnatomyCorrect(pawn);
            initializationComplete = TryInitialize(pawn);
            if (initializationComplete)
            {
                rjwInteractionBridgeInitialized = RefreshRJWInteractionState(pawn);
                if (rjwInteractionBridgeInitialized)
                    rjwNativeCompatibilityVersion = CurrentRJWNativeCompatibilityVersion;
                LogRJWBridgeStatusOnce();
            }
            if (initializationComplete && !wasCorrect)
                RDFGeneUtility.RefreshVisuals(pawn);
        }

        public override void Tick()
        {
            base.Tick();
            if (pawn == null || !pawn.IsHashIntervalTick(300)) return;

            // RJW, Character Editor and xenotype setup can rebuild normal anatomy AFTER Gene.PostAdd.
            // Therefore Mech Genitals is authoritative while active. In addition to the visible Hediffs,
            // keep RJW's HediffComp_SexPart / GenderHelper state initialized so RMB "Have sex with"
            // and the interaction selector see the custom parts as normal human-compatible sex parts.
            if (IsAnatomyCorrect(pawn))
            {
                initializationComplete = true;
                initializationAttempts = 0;
                if (!rjwInteractionBridgeInitialized || rjwNativeCompatibilityVersion < CurrentRJWNativeCompatibilityVersion)
                {
                    rjwInteractionBridgeInitialized = RefreshRJWInteractionState(pawn);
                    if (rjwInteractionBridgeInitialized)
                        rjwNativeCompatibilityVersion = CurrentRJWNativeCompatibilityVersion;
                    LogRJWBridgeStatusOnce();
                }
                return;
            }

            initializationAttempts++;
            initializationComplete = TryInitialize(pawn);
            if (initializationComplete)
            {
                initializationAttempts = 0;
                rjwInteractionBridgeInitialized = RefreshRJWInteractionState(pawn);
                if (rjwInteractionBridgeInitialized)
                    rjwNativeCompatibilityVersion = CurrentRJWNativeCompatibilityVersion;
                LogRJWBridgeStatusOnce();
                RDFGeneUtility.RefreshVisuals(pawn);
            }
            else if (initializationAttempts == 20)
            {
                Log.Warning("[RDF Genes] RDF Mech Genitals still cannot establish its RJW anatomy. The gene will keep checking at a low frequency so late RJW/Character Editor initialization can recover automatically.");
            }
        }

        public override void PostRemove()
        {
            RemoveRDFMechParts(pawn);
            rjwInteractionBridgeInitialized = false;
            RDFGeneUtility.RefreshVisuals(pawn);
            base.PostRemove();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref initializationComplete, "rdfMechAnatomyInitialized", false);
            Scribe_Values.Look(ref initializationAttempts, "rdfMechAnatomyAttempts", 0);
            Scribe_Values.Look(ref rjwInteractionBridgeInitialized, "rdfMechRJWInteractionBridgeInitialized", false);
            Scribe_Values.Look(ref rjwNativeCompatibilityVersion, "rdfMechRJWNativeCompatibilityVersion", 0);
        }

        private void LogRJWBridgeStatusOnce()
        {
            if (loggedRJWBridgeStatus || pawn == null || !ModsConfig.IsActive("rim.job.world")) return;
            loggedRJWBridgeStatus = true;
            bool humanlike = pawn.RaceProps != null && pawn.RaceProps.Humanlike;
            string raceName = pawn.def != null ? pawn.def.defName : "<null>";
            Log.Message("[RDF Genes] Mech Genitals RJW interaction bridge: pawn=" + pawn.LabelShortCap +
                ", race=" + raceName + ", humanlike=" + humanlike +
                ", sex-part bridge=" + (rjwInteractionBridgeInitialized ? "ready" : "waiting") + ".");
        }

        private static bool IsAnatomyCorrect(Pawn p)
        {
            if (p == null || p.health == null || p.RaceProps == null || p.RaceProps.body == null) return false;

            HediffDef breastsDef = RDFGeneUtility.GetHediffDefCached("RDF_MechBreasts");
            HediffDef anusDef = RDFGeneUtility.GetHediffDefCached("RDF_MechAnus");
            HediffDef implanterDef = RDFGeneUtility.GetHediffDefCached("RDF_MechImplanter");
            HediffDef vaginaDef = RDFGeneUtility.GetHediffDefCached("RDF_MechVagina");

            // Without RJW there are intentionally no RDF private-part HediffDefs.
            if (breastsDef == null && anusDef == null && implanterDef == null && vaginaDef == null) return true;
            if (breastsDef == null || anusDef == null || implanterDef == null || vaginaDef == null) return false;

            BodyPartRecord chest = FindBodyPart(p, "Chest");
            BodyPartRecord genitals = FindBodyPart(p, "Genitals");
            BodyPartRecord anus = FindBodyPart(p, "Anus");
            if (chest == null || genitals == null || anus == null) return false;

            if (!HasPart(p, breastsDef, chest) || !HasPart(p, implanterDef, genitals) ||
                !HasPart(p, vaginaDef, genitals) || !HasPart(p, anusDef, anus)) return false;

            if (HasUnexpectedRJWSexPart(p, chest, breastsDef)) return false;
            if (HasUnexpectedRJWSexPart(p, genitals, implanterDef, vaginaDef)) return false;
            if (HasUnexpectedRJWSexPart(p, anus, anusDef)) return false;

            return true;
        }

        private static bool HasUnexpectedRJWSexPart(Pawn p, BodyPartRecord part, params HediffDef[] keep)
        {
            List<Hediff> hediffs = p.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                if (h == null || h.Part != part || h.def == null || !IsRJWSexPartDef(h.def)) continue;

                bool preserved = false;
                for (int k = 0; k < keep.Length; k++)
                {
                    if (h.def == keep[k]) { preserved = true; break; }
                }
                if (!preserved) return true;
            }
            return false;
        }

        private static bool TryInitialize(Pawn p)
        {
            if (p == null || p.health == null || p.RaceProps == null || p.RaceProps.body == null) return false;

            HediffDef breastsDef = RDFGeneUtility.GetHediffDefCached("RDF_MechBreasts");
            HediffDef anusDef = RDFGeneUtility.GetHediffDefCached("RDF_MechAnus");
            HediffDef implanterDef = RDFGeneUtility.GetHediffDefCached("RDF_MechImplanter");
            HediffDef vaginaDef = RDFGeneUtility.GetHediffDefCached("RDF_MechVagina");

            if (breastsDef == null && anusDef == null && implanterDef == null && vaginaDef == null) return true;
            if (breastsDef == null || anusDef == null || implanterDef == null || vaginaDef == null) return false;

            BodyPartRecord chest = FindBodyPart(p, "Chest");
            BodyPartRecord genitals = FindBodyPart(p, "Genitals");
            BodyPartRecord anus = FindBodyPart(p, "Anus");
            if (chest == null || genitals == null || anus == null) return false;

            float breastSeverity = FindExistingFamilySeverity(p, chest, "breast", 0.40f);
            float penisSeverity = FindExistingFamilySeverity(p, genitals, "penis", 0.40f);
            float vaginaSeverity = FindExistingFamilySeverity(p, genitals, "vagina", 0.40f);
            float anusSeverity = FindExistingFamilySeverity(p, anus, "anus", 0.40f);

            bool actionSucceeded = false;
            RunInsideRJWGenderChange(p, delegate
            {
                RemoveRJWSexPartsOnPartExcept(p, chest, breastsDef);
                RemoveRJWSexPartsOnPartExcept(p, genitals, implanterDef, vaginaDef);
                RemoveRJWSexPartsOnPartExcept(p, anus, anusDef);

                EnsurePart(p, breastsDef, chest, breastSeverity);
                EnsurePart(p, implanterDef, genitals, penisSeverity);
                EnsurePart(p, vaginaDef, genitals, vaginaSeverity);
                EnsurePart(p, anusDef, anus, anusSeverity);

                actionSucceeded = HasPart(p, breastsDef, chest) && HasPart(p, implanterDef, genitals) &&
                                  HasPart(p, vaginaDef, genitals) && HasPart(p, anusDef, anus);
            });

            return actionSucceeded;
        }

        private static BodyPartRecord FindBodyPart(Pawn p, string defName)
        {
            List<BodyPartRecord> parts = p.RaceProps.body.AllParts;
            for (int i = 0; i < parts.Count; i++)
            {
                BodyPartRecord part = parts[i];
                if (part != null && part.def != null && part.def.defName == defName) return part;
            }
            return null;
        }

        private static bool IsRJWSexPartDef(HediffDef def)
        {
            if (def == null) return false;
            Type t = def.GetType();
            while (t != null)
            {
                if (t.FullName == "rjw.HediffDef_SexPart" || t.FullName == "rjw.HediffDef_PartBase") return true;
                t = t.BaseType;
            }
            return false;
        }

        private static float FindExistingFamilySeverity(Pawn p, BodyPartRecord part, string familyWord, float fallback)
        {
            List<Hediff> hediffs = p.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                if (h == null || h.Part != part || h.def == null || !IsRJWSexPartDef(h.def)) continue;
                string name = h.def.defName ?? string.Empty;
                if (name.IndexOf(familyWord, StringComparison.OrdinalIgnoreCase) >= 0)
                    return Math.Max(0.01f, h.Severity);
            }
            return fallback;
        }

        private static void RemoveRJWSexPartsOnPartExcept(Pawn p, BodyPartRecord part, params HediffDef[] keep)
        {
            List<Hediff> hediffs = p.health.hediffSet.hediffs;
            for (int i = hediffs.Count - 1; i >= 0; i--)
            {
                Hediff h = hediffs[i];
                if (h == null || h.Part != part || h.def == null || !IsRJWSexPartDef(h.def)) continue;
                bool preserved = false;
                for (int k = 0; k < keep.Length; k++)
                {
                    if (h.def == keep[k]) { preserved = true; break; }
                }
                if (!preserved) p.health.RemoveHediff(h);
            }
        }

        private static bool HasPart(Pawn p, HediffDef def, BodyPartRecord part)
        {
            return FindPartHediff(p, def, part) != null;
        }

        private static Hediff FindPartHediff(Pawn p, HediffDef def, BodyPartRecord part)
        {
            if (p == null || p.health == null || def == null || part == null) return null;
            List<Hediff> hediffs = p.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                if (h != null && h.def == def && h.Part == part) return h;
            }
            return null;
        }

        private static void EnsurePart(Pawn p, HediffDef def, BodyPartRecord part, float severity)
        {
            Hediff existing = FindPartHediff(p, def, part);
            if (existing != null)
            {
                PrepareRJWSexPart(existing, p, severity);
                return;
            }

            ResolveRJWReflection();

            Hediff h = null;
            if (ModsConfig.IsActive("rim.job.world") && rjwSexPartAdderMakePartMethod != null)
            {
                try
                {
                    h = rjwSexPartAdderMakePartMethod.Invoke(null, new object[] { def, p, part }) as Hediff;
                }
                catch (Exception ex)
                {
                    Log.Warning("[RDF Genes] RJW SexPartAdder.MakePart failed for " + def.defName +
                        "; using vanilla HediffMaker fallback. " + ex.GetType().Name + ": " + ex.Message);
                }
            }

            if (h == null)
                h = HediffMaker.MakeHediff(def, p, part);
            if (h == null) return;

            PrepareRJWSexPart(h, p, severity);
            p.health.AddHediff(h, part);
        }

        private static bool RefreshRJWInteractionState(Pawn p)
        {
            if (p == null || !ModsConfig.IsActive("rim.job.world")) return true;

            HediffDef breastsDef = RDFGeneUtility.GetHediffDefCached("RDF_MechBreasts");
            HediffDef anusDef = RDFGeneUtility.GetHediffDefCached("RDF_MechAnus");
            HediffDef implanterDef = RDFGeneUtility.GetHediffDefCached("RDF_MechImplanter");
            HediffDef vaginaDef = RDFGeneUtility.GetHediffDefCached("RDF_MechVagina");
            if (breastsDef == null || anusDef == null || implanterDef == null || vaginaDef == null) return false;

            BodyPartRecord chest = FindBodyPart(p, "Chest");
            BodyPartRecord genitals = FindBodyPart(p, "Genitals");
            BodyPartRecord anus = FindBodyPart(p, "Anus");
            if (chest == null || genitals == null || anus == null) return false;

            Hediff breasts = FindPartHediff(p, breastsDef, chest);
            Hediff implanter = FindPartHediff(p, implanterDef, genitals);
            Hediff vagina = FindPartHediff(p, vaginaDef, genitals);
            Hediff rear = FindPartHediff(p, anusDef, anus);
            if (breasts == null || implanter == null || vagina == null || rear == null) return false;

            bool success = true;
            RunInsideRJWGenderChange(p, delegate
            {
                success = PrepareRJWSexPart(breasts, p, breasts.Severity) && success;
                success = PrepareRJWSexPart(implanter, p, implanter.Severity) && success;
                success = PrepareRJWSexPart(vagina, p, vagina.Severity) && success;
                success = PrepareRJWSexPart(rear, p, rear.Severity) && success;
            });
            return success;
        }

        private static bool PrepareRJWSexPart(Hediff h, Pawn p, float desiredSeverity)
        {
            ResolveRJWReflection();
            float clampedSeverity = Math.Max(0.01f, desiredSeverity);

            if (!ModsConfig.IsActive("rim.job.world"))
            {
                if (h != null) h.Severity = clampedSeverity;
                return true;
            }

            if (h == null || p == null || rjwSexPartCompType == null || rjwTryGetSexPartCompMethod == null)
                return false;

            try
            {
                object comp = rjwTryGetSexPartCompMethod.Invoke(h, null);
                if (comp == null) return false;

                // Existing v1.0.4z parts may have been created outside RJW's native path.
                // Init(false) fills missing internal state without rerolling a valid size/fluid multiplier.
                if (rjwSexPartInitMethod != null)
                    rjwSexPartInitMethod.Invoke(comp, new object[] { p, false });

                // RJW keeps baseSize separately from Hediff.Severity.
                // Use the native setter so both values stay synchronized.
                if (rjwSexPartSetSeverityMethod != null)
                    rjwSexPartSetSeverityMethod.Invoke(comp, new object[] { clampedSeverity, true });
                else
                {
                    h.Severity = clampedSeverity;
                    if (rjwSexPartUpdateSeverityMethod != null)
                        rjwSexPartUpdateSeverityMethod.Invoke(comp, null);
                }

                // Calibrate the RDF synthetic fluid source. RJW normally rolls 0.75-1.25
                // per part; RDF hardware uses a deterministic 1.0 multiplier so the
                // Def's x25 setting is about 500 ml for an average adult/average-size part.
                string defName = h.def != null ? h.def.defName : string.Empty;
                if (rjwSexPartFluidMultiplierField != null &&
                    (defName == "RDF_MechImplanter" || defName == "RDF_MechVagina"))
                {
                    rjwSexPartFluidMultiplierField.SetValue(comp, 1.0f);
                }

                return true;
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Genes] Failed to initialize native RJW sex-part component for " +
                    (h.def != null ? h.def.defName : "<unknown>") + ": " + ex.GetType().Name + ": " + ex.Message);
                return false;
            }
        }

        private static void ResolveRJWReflection()
        {
            if (rjwReflectionResolved) return;
            rjwReflectionResolved = true;

            rjwSexPartCompType = AccessTools.TypeByName("rjw.HediffComp_SexPart");
            if (rjwSexPartCompType != null)
            {
                MethodInfo[] methods = typeof(HediffWithComps).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo method = methods[i];
                    if (method.Name == "TryGetComp" && method.IsGenericMethodDefinition && method.GetParameters().Length == 0)
                    {
                        rjwTryGetSexPartCompMethod = method.MakeGenericMethod(rjwSexPartCompType);
                        break;
                    }
                }

                rjwSexPartInitMethod = rjwSexPartCompType.GetMethod(
                    "Init", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null, new Type[] { typeof(Pawn), typeof(bool) }, null);
                rjwSexPartUpdateSeverityMethod = rjwSexPartCompType.GetMethod(
                    "UpdateSeverity", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null, Type.EmptyTypes, null);
                rjwSexPartSetSeverityMethod = rjwSexPartCompType.GetMethod(
                    "SetSeverity", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null, new Type[] { typeof(float), typeof(bool) }, null);
                rjwSexPartFluidMultiplierField = rjwSexPartCompType.GetField(
                    "partFluidMultiplier", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            }

            Type sexPartAdder = AccessTools.TypeByName("rjw.SexPartAdder");
            if (sexPartAdder != null)
            {
                rjwSexPartAdderMakePartMethod = sexPartAdder.GetMethod(
                    "MakePart", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                    null, new Type[] { typeof(HediffDef), typeof(Pawn), typeof(BodyPartRecord) }, null);
            }

            Type genderHelper = AccessTools.TypeByName("rjw.GenderHelper");
            if (genderHelper != null)
            {
                MethodInfo[] methods = genderHelper.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo method = methods[i];
                    if (method.Name != "ChangeSex") continue;
                    ParameterInfo[] parameters = method.GetParameters();
                    if (parameters.Length == 2 && parameters[0].ParameterType == typeof(Pawn) && parameters[1].ParameterType == typeof(Action))
                    {
                        rjwGenderChangeSexMethod = method;
                        break;
                    }
                }
            }
        }

        private static void RunInsideRJWGenderChange(Pawn p, Action action)
        {
            if (action == null) return;
            ResolveRJWReflection();
            if (!ModsConfig.IsActive("rim.job.world") || rjwGenderChangeSexMethod == null)
            {
                action();
                return;
            }

            bool actionRan = false;
            Action wrapped = delegate
            {
                actionRan = true;
                action();
            };

            try
            {
                rjwGenderChangeSexMethod.Invoke(null, new object[] { p, wrapped });
            }
            catch (Exception ex)
            {
                if (!actionRan) action();
                Log.Warning("[RDF Genes] RJW GenderHelper.ChangeSex bridge failed; used safe direct fallback. " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static void RemoveRDFMechParts(Pawn p)
        {
            if (p == null || p.health == null) return;
            RunInsideRJWGenderChange(p, delegate
            {
                List<Hediff> hediffs = p.health.hediffSet.hediffs;
                for (int i = hediffs.Count - 1; i >= 0; i--)
                {
                    Hediff h = hediffs[i];
                    if (h == null || h.def == null) continue;
                    string name = h.def.defName;
                    if (name == "RDF_MechBreasts" || name == "RDF_MechAnus" ||
                        name == "RDF_MechImplanter" || name == "RDF_MechVagina")
                    {
                        p.health.RemoveHediff(h);
                    }
                }
            });
        }
    }

    [StaticConstructorOnStartup]
    public static class RDFRoboticsHeritageHarmonyInit
    {
        static RDFRoboticsHeritageHarmonyInit()
        {
            Harmony harmony = new Harmony("RDF.RubberDollFactory.Genes.RoboticsHeritage");

            MethodInfo glowActive = AccessTools.Method(typeof(StatPart_Glow), "ActiveFor");
            MethodInfo glowPost = AccessTools.Method(typeof(RDFRoboticsHeritageHarmonyInit), "GlowActiveForPostfix");
            if (glowActive != null && glowPost != null)
                harmony.Patch(glowActive, postfix: new HarmonyMethod(glowPost));

            MethodInfo nullifier = AccessTools.Method(typeof(ThoughtUtility), "NullifyingHediff");
            MethodInfo nullifierPost = AccessTools.Method(typeof(RDFRoboticsHeritageHarmonyInit), "NullifyingHediffPostfix");
            if (nullifier != null && nullifierPost != null)
                harmony.Patch(nullifier, postfix: new HarmonyMethod(nullifierPost));
        }

        // Vanilla WorkSpeedGlobal uses StatPart_Glow with 0.80x at darkness and 1.00x at >= 0.30 glow.
        // Turning this StatPart off only for Optic Sensor Mesh pawns removes that light-based penalty
        // without inventing a generic GlobalWorkSpeed multiplier.
        public static void GlowActiveForPostfix(Thing t, ref bool __result)
        {
            if (!__result) return;
            Pawn p = t as Pawn;
            if (p != null && RDFGeneUtility.HasGene(p, "RDF_Gene_OpticSensorMesh")) __result = false;
        }

        // Ordinary darkness mood thought only. Supernatural Anomaly darkness is intentionally untouched.
        public static void NullifyingHediffPostfix(ThoughtDef def, Pawn pawn, ref Hediff __result)
        {
            if (__result != null || def == null || pawn == null) return;
            if (def.defName != "EnvironmentDark" || !RDFGeneUtility.HasGene(pawn, "RDF_Gene_OpticSensorMesh")) return;
            HediffDef effect = RDFGeneUtility.GetHediffDefCached("RDF_OpticSensorMeshEffect");
            if (effect != null && pawn.health != null)
                __result = pawn.health.hediffSet.GetFirstHediffOfDef(effect);
        }
    }
}

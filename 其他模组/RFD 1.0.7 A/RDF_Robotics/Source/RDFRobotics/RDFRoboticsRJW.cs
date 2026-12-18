using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using rjw;
using rjw.RMB;
using rjw.Modules.Interactions;

namespace RDFRobotics
{
    public class CompProperties_RDFDroneSystems : CompProperties
    {
        public CompProperties_RDFDroneSystems() { compClass = typeof(CompRDFDroneSystems); }
    }

    public class CompRDFDroneSystems : ThingComp
    {
        private bool fertilityEnabled = true;
        private int nextServiceTick;
        private int nextDeflateTick;
        private bool anatomyReady;
        private bool wasPregnant;
        private bool securityUseShotgun;

        public Pawn Pawn { get { return parent as Pawn; } }
        public bool IsComfort { get { return RDFDroneUtility.IsComfort(Pawn); } }
        public bool FertilityEnabled { get { return IsComfort && fertilityEnabled; } }
        public bool IsSecurity { get { return RDFDroneUtility.IsSecurity(Pawn); } }
        public bool IsOverseer { get { return RDFDroneUtility.IsOverseer(Pawn); } }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            Pawn p = Pawn;
            if (p == null) return;
            if (p.gender != Gender.Female) p.gender = Gender.Female;
            EnsureAnatomy();
            if (IsSecurity) RDFSecurityWeaponUtility.EnsureSelectedWeapon(p, securityUseShotgun);
            if (IsOverseer) RDFOverseerWeaponUtility.EnsureSelectedWeapon(p);
            if (IsComfort) RDFMenstruationBridge.RefreshComfortFertility(p);
            int now = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            nextServiceTick = now + Rand.RangeInclusive(120, 360);
            nextDeflateTick = now + Rand.RangeInclusive(90, 240);
            wasPregnant = RDFPregnancyTracker.IsPregnant(p);
        }

        public override void CompTickRare()
        {
            base.CompTickRare();
            Pawn p = Pawn;
            if (p == null || !p.Spawned || p.Dead) return;
            if (!anatomyReady) EnsureAnatomy();
            if (IsSecurity) RDFSecurityWeaponUtility.EnsureSelectedWeapon(p, securityUseShotgun);
            if (IsOverseer) RDFOverseerWeaponUtility.EnsureSelectedWeapon(p);
            if (!IsComfort) return;
            CheckPregnancyTransition();
            int now = Find.TickManager.TicksGame;
            if (now >= nextDeflateTick)
            {
                nextDeflateTick = now + 250;
                if (TryAutoDeflate()) return;
            }
            if (now >= nextServiceTick)
            {
                nextServiceTick = now + 600;
                TryServiceLowNeedPawn();
            }
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo g in base.CompGetGizmosExtra()) yield return g;
            if (Pawn == null || Pawn.Faction != Faction.OfPlayer) yield break;

            if (IsSecurity && RDFSecurityWeaponUtility.WeaponsAvailable)
            {
                Command_Action weaponSwitch = new Command_Action();
                bool switchToShotgun = !securityUseShotgun;
                ThingDef targetDef = RDFSecurityWeaponUtility.GetWeaponDef(switchToShotgun);
                weaponSwitch.defaultLabel = switchToShotgun ? "Switch to RDF combat shotgun" : "Switch to RDF precision LMG";
                weaponSwitch.defaultDesc = switchToShotgun
                    ? "Switch this Security Drone from its precision LMG to the RDF automatic combat shotgun for close-range fighting."
                    : "Switch this Security Drone from its combat shotgun to the RDF precision LMG for sustained accurate ranged fire.";
                if (targetDef != null && targetDef.uiIcon != null) weaponSwitch.icon = targetDef.uiIcon;
                weaponSwitch.action = delegate
                {
                    bool old = securityUseShotgun;
                    securityUseShotgun = !securityUseShotgun;
                    if (RDFSecurityWeaponUtility.EnsureSelectedWeapon(Pawn, securityUseShotgun))
                    {
                        Messages.Message(securityUseShotgun ? "Security Drone switched to RDF automatic combat shotgun." : "Security Drone switched to RDF precision LMG.", Pawn, MessageTypeDefOf.TaskCompletion, false);
                    }
                    else
                    {
                        securityUseShotgun = old;
                        Messages.Message("RDF Weapons is unavailable; Security Drone weapon was not changed.", Pawn, MessageTypeDefOf.RejectInput, false);
                    }
                };
                yield return weaponSwitch;
            }

            if (!IsComfort) yield break;
            Command_Toggle cmd = new Command_Toggle();
            cmd.defaultLabel = "Comfort fertility";
            cmd.defaultDesc = "Allow this RDF Comfort Drone to become pregnant. Other RDF drones remain sterile.";
            cmd.isActive = delegate { return fertilityEnabled; };
            cmd.toggleAction = delegate
            {
                fertilityEnabled = !fertilityEnabled;
                RDFMenstruationBridge.RefreshComfortFertility(Pawn);
            };
            Texture2D tex = ContentFinder<Texture2D>.Get("UI/Commands/TogglePower", false);
            if (tex != null) cmd.icon = tex;
            yield return cmd;

            Command_Action preg = new Command_Action();
            Hediff pregnancy = RDFPregnancyTracker.GetPregnancy(Pawn);
            preg.defaultLabel = RDFPregnancyTracker.GetLabel(Pawn, pregnancy);
            preg.defaultDesc = RDFPregnancyTracker.GetDescription(Pawn, pregnancy, fertilityEnabled);
            Texture2D wombTex = ContentFinder<Texture2D>.Get("Womb/Womb", false);
            if (wombTex == null) wombTex = ContentFinder<Texture2D>.Get("UI/Commands/TogglePower", false);
            if (wombTex != null) preg.icon = wombTex;
            preg.action = delegate
            {
                if (!RDFMenstruationBridge.TryOpenWombStatus(Pawn))
                    Messages.Message("RJW Menstruation womb status is unavailable for this pawn.", Pawn, MessageTypeDefOf.RejectInput, false);
            };
            yield return preg;
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref fertilityEnabled, "rdfComfortFertilityEnabled", true);
            Scribe_Values.Look(ref nextServiceTick, "rdfComfortNextServiceTick", 0);
            Scribe_Values.Look(ref nextDeflateTick, "rdfComfortNextDeflateTick", 0);
            Scribe_Values.Look(ref anatomyReady, "rdfAnatomyReady", false);
            Scribe_Values.Look(ref wasPregnant, "rdfComfortWasPregnant", false);
            Scribe_Values.Look(ref securityUseShotgun, "rdfSecurityUseShotgun", false);
        }

        private void EnsureAnatomy()
        {
            Pawn p = Pawn;
            if (p == null || p.health == null || p.RaceProps == null || p.RaceProps.body == null) return;
            HediffDef breasts = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_MechBreasts");
            HediffDef anus = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_MechAnus");
            HediffDef implanter = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_MechImplanter");
            HediffDef vagina = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_MechVagina");
            if (breasts == null || anus == null || implanter == null || vagina == null) return;
            BodyPartRecord chest = RDFDroneUtility.FindPart(p, "Chest");
            BodyPartRecord genitals = RDFDroneUtility.FindPart(p, "Genitals");
            BodyPartRecord rear = RDFDroneUtility.FindPart(p, "Anus");
            if (chest == null || genitals == null || rear == null) return;
            EnsureRJWPart(p, breasts, chest, 1.20f);
            EnsureRJWPart(p, implanter, genitals, 1.01f);
            EnsureRJWPart(p, vagina, genitals, 0.01f);
            EnsureRJWPart(p, anus, rear, 0.01f);
            anatomyReady = true;
        }

        private static void EnsureRJWPart(Pawn p, HediffDef def, BodyPartRecord part, float severity)
        {
            Hediff h = p.health.hediffSet.hediffs.FirstOrDefault(x => x.def == def && x.Part == part);
            if (h == null)
            {
                h = SexPartAdder.MakePart(def, p, part);
                if (h == null) return;
                p.health.AddHediff(h, part);
            }
            HediffWithComps hwc = h as HediffWithComps;
            if (hwc != null)
            {
                HediffComp_SexPart comp = hwc.TryGetComp<HediffComp_SexPart>();
                if (comp != null)
                {
                    comp.Init(p, false);
                    comp.SetSeverity(severity, true);
                    if (def.defName == "RDF_MechImplanter" || def.defName == "RDF_MechVagina") comp.partFluidMultiplier = 1.0f;
                    return;
                }
            }
            h.Severity = severity;
        }


        private void CheckPregnancyTransition()
        {
            Pawn p = Pawn;
            if (p == null) return;
            bool pregnant = RDFPregnancyTracker.IsPregnant(p);
            if (pregnant && !wasPregnant)
            {
                Hediff h = RDFPregnancyTracker.GetPregnancy(p);
                Messages.Message(RDFPregnancyTracker.GetLabel(p, h), p, MessageTypeDefOf.PositiveEvent, false);
            }
            wasPregnant = pregnant;
        }

        private void TryServiceLowNeedPawn()
        {
            Pawn p = Pawn;
            if (p == null || p.Map == null || p.Drafted || p.jobs == null) return;
            if (p.CurJob != null && (p.CurJob.def.defName == "Quickie" || p.CurJob.def.defName == "GettingQuickie" || p.CurJob.def.defName == "VaginaWashingwithBucket")) return;

            NeedDef sexDef = DefDatabase<NeedDef>.GetNamedSilentFail("Sex");
            if (sexDef == null) return;

            List<Pawn> candidates = new List<Pawn>();
            foreach (Pawn t in p.Map.mapPawns.AllPawnsSpawned)
            {
                if (t == null || t == p || t.Dead || t.Downed || t.Drafted || t.HostileTo(p)) continue;
                if (!RDFDroneUtility.IsAllowedServiceTarget(t)) continue;
                if (!p.CanReach(t, PathEndMode.Touch, Danger.Some)) continue;
                Need need = t.needs != null ? t.needs.TryGetNeed(sexDef) : null;
                if (need == null || need.CurLevelPercentage >= 0.50f) continue;
                candidates.Add(t);
            }

            candidates.Sort(delegate (Pawn a, Pawn b)
            {
                Need na = a.needs != null ? a.needs.TryGetNeed(sexDef) : null;
                Need nb = b.needs != null ? b.needs.TryGetNeed(sexDef) : null;
                float av = na != null ? na.CurLevelPercentage : 1f;
                float bv = nb != null ? nb.CurLevelPercentage : 1f;
                return av.CompareTo(bv);
            });

            for (int i = 0; i < candidates.Count; i++)
            {
                // Comfort drones are intentionally biased toward the passive/responding side.
                // This is a preference, not a hard lock: if RJW cannot resolve a valid interaction
                // in the preferred direction, TryStartComfortBiasedSex falls back to the opposite
                // orientation so anatomy/interaction compatibility remains authoritative.
                bool preferPassive = Rand.Chance(0.70f);
                if (RDFRJWInteractionUtility.TryStartComfortBiasedSex(p, candidates[i], preferPassive)) return;
            }
        }

        private bool TryAutoDeflate()
        {
            Pawn p = Pawn;
            if (p == null || p.Map == null || p.jobs == null || p.Drafted) return false;
            float total = RDFMenstruationBridge.GetTotalCum(p);
            if (total < 2000f) return false;
            JobDef wash = DefDatabase<JobDef>.GetNamedSilentFail("VaginaWashingwithBucket");
            if (wash == null) return false;
            Thing bucket = RDFMenstruationBridge.FindUsableBucket(p);
            if (bucket == null) return false;
            Job job = JobMaker.MakeJob(wash, null, bucket, bucket.Position);
            p.jobs.StartJob(job, JobCondition.InterruptForced);
            return true;
        }
    }

    public static class RDFPregnancyTracker
    {
        public static Hediff GetPregnancy(Pawn pawn)
        {
            if (pawn == null || pawn.health == null) return null;
            return PregnancyHelper.GetPregnancy(pawn);
        }

        public static bool IsPregnant(Pawn pawn)
        {
            return GetPregnancy(pawn) != null;
        }

        public static float GetProgress(Hediff pregnancy)
        {
            if (pregnancy == null) return 0f;
            return Mathf.Clamp01(PregnancyHelper.GetProgress(pregnancy));
        }

        public static string GetLabel(Pawn pawn, Hediff pregnancy)
        {
            if (pregnancy == null) return "Pregnancy: not pregnant";
            int percent = Mathf.RoundToInt(GetProgress(pregnancy) * 100f);
            return "Pregnancy: active (" + percent + "%)";
        }

        public static string GetDescription(Pawn pawn, Hediff pregnancy, bool fertilityEnabled)
        {
            if (pregnancy == null)
                return "Comfort Drone pregnancy tracker. Current state: not pregnant. Fertility is " + (fertilityEnabled ? "ON." : "OFF.") + " Click to open the RJW Menstruation womb status window when available.";

            int percent = Mathf.RoundToInt(GetProgress(pregnancy) * 100f);
            Pawn father = null;
            Hediff_BasePregnancy rjwPreg = pregnancy as Hediff_BasePregnancy;
            if (rjwPreg != null) father = rjwPreg.father;
            else
            {
                HediffWithParents parents = pregnancy as HediffWithParents;
                if (parents != null) father = parents.Father;
            }

            string text = "Comfort Drone pregnancy detected. Progress: " + percent + "%.";
            if (father != null) text += " Father: " + father.LabelShort + ".";
            text += " Click to open the RJW Menstruation womb status window when available.";
            return text;
        }
    }

    public static class RDFDroneUtility
    {
        public static bool IsRDFDrone(Pawn p)
        {
            return p != null && p.def != null && p.def.defName != null && p.def.defName.StartsWith("RDF_") && p.def.defName.Contains("Drone_Mk");
        }
        public static bool IsComfort(Pawn p)
        {
            return IsRDFDrone(p) && p.def.defName.StartsWith("RDF_ComfortDrone_");
        }
        public static bool IsSecurity(Pawn p)
        {
            return IsRDFDrone(p) && p.def.defName.StartsWith("RDF_SecurityDrone_");
        }
        public static bool IsOverseer(Pawn p)
        {
            return IsRDFDrone(p) && p.def.defName.StartsWith("RDF_OverseerDrone_");
        }
        public static CompRDFDroneSystems GetComp(Pawn p)
        {
            return p != null ? p.GetComp<CompRDFDroneSystems>() : null;
        }
        public static bool ComfortFertile(Pawn p)
        {
            CompRDFDroneSystems c = GetComp(p);
            return c != null && c.FertilityEnabled;
        }
        public static BodyPartRecord FindPart(Pawn p, string defName)
        {
            if (p == null || p.RaceProps == null || p.RaceProps.body == null) return null;
            return p.RaceProps.body.AllParts.FirstOrDefault(x => x.def != null && x.def.defName == defName);
        }
        public static bool IsAllowedServiceTarget(Pawn p)
        {
            if (p == null || p.Faction == null) return false;
            if (p.Faction == Faction.OfPlayer) return true;
            return !p.Faction.HostileTo(Faction.OfPlayer) && !p.IsPrisoner && !p.IsSlave;
        }
        public static readonly string[] RoboticsGenes = new string[] {
            "RDF_Gene_SyntheticSkeleton","RDF_Gene_LivingLatexOrgans","RDF_Gene_PolymerMuscleBundles",
            "RDF_Gene_SelfSealingCirculation","RDF_Gene_BatteryInterface","RDF_Gene_ChargingPort",
            "RDF_Gene_NeuralComputingPort","RDF_Gene_OpticSensorMesh","RDF_Gene_MechGenitals",
            "RDF_Gene_SyntheticFutanari","RDF_Gene_InterfaceSeamlines","RDF_Gene_CirculationGlow",
            "RDF_Gene_SyntheticDermisPatches"
        };
        public static void AddRandomRobotGenes(Pawn baby)
        {
            if (baby == null || baby.genes == null) return;
            List<GeneDef> pool = new List<GeneDef>();
            for (int i = 0; i < RoboticsGenes.Length; i++)
            {
                GeneDef g = DefDatabase<GeneDef>.GetNamedSilentFail(RoboticsGenes[i]);
                if (g != null) pool.Add(g);
            }
            if (pool.Count == 0) return;
            bool added = false;
            for (int i = 0; i < pool.Count; i++)
            {
                if (!Rand.Chance(0.5f)) continue;
                GeneDef g = pool[i];
                if (!baby.genes.HasGene(g)) baby.genes.AddGene(g, false);
                added = true;
            }
            if (!added)
            {
                GeneDef g = pool.RandomElement();
                if (!baby.genes.HasGene(g)) baby.genes.AddGene(g, false);
            }
        }
    }

    /// <summary>
    /// Uses RJW's own interaction resolver and job starter for both manual RMB commands and
    /// Comfort Drone autonomous service. This intentionally does not create a parallel sex job.
    /// </summary>
    public static class RDFRJWInteractionUtility
    {
        public static bool CanPair(Pawn initiator, Pawn partner)
        {
            if (initiator == null || partner == null || initiator == partner) return false;
            if (initiator.Dead || partner.Dead || partner.Downed) return false;
            if (initiator.jobs == null || !initiator.Spawned || !partner.Spawned) return false;
            if (partner.HostileTo(initiator)) return false;
            if (!initiator.HasComp<CompRJW>() || !partner.HasComp<CompRJW>()) return false;
            return true;
        }

        public static IEnumerable<FloatMenuOption> GetManualOptions(Pawn initiator, Pawn partner)
        {
            if (!CanPair(initiator, partner)) yield break;

            FloatMenuOption normal = MakeCategoryOption(initiator, partner, false);
            if (normal != null) yield return normal;

            FloatMenuOption reverse = MakeCategoryOption(initiator, partner, true);
            if (reverse != null) yield return reverse;
        }

        private static FloatMenuOption MakeCategoryOption(Pawn initiator, Pawn partner, bool reverse)
        {
            string text = reverse ? "RJW_RMB_Sex_Reverse".Translate(partner) : "RJW_RMB_Sex".Translate(partner);
            FloatMenuOption option = new FloatMenuOption(text, delegate
            {
                JobDef job = partner.InBed() ? xxx.casual_sex : xxx.quick_sex;
                List<FloatMenuOption> valid = RMB_Menu.GenerateNonSoloSexRoleOptions(initiator, partner, job, false, reverse).Where(x => x != null && x.action != null).ToList();
                if (valid.Count > 0)
                {
                    FloatMenuUtility.MakeMenu(valid, delegate (FloatMenuOption x) { return x.Label; }, delegate (FloatMenuOption x) { return x.action; });
                }
                else
                {
                    Messages.Message("RJW_RMB_NoValidInteractions".Translate(text), MessageTypeDefOf.RejectInput, false);
                }
            }, MenuOptionPriority.High);
            return FloatMenuUtility.DecoratePrioritizedTask(option, initiator, partner);
        }

        public static bool TryStartComfortBiasedSex(Pawn comfort, Pawn partner, bool preferPassive)
        {
            if (!RDFDroneUtility.IsComfort(comfort))
                return TryStartConsensualSex(comfort, partner);

            // In RJW the initiator/partner direction strongly influences which role set is
            // resolved. For the requested ~70% passive Comfort behavior, try the other pawn as
            // initiator first. RJW still performs the real anatomy and interaction resolution.
            if (preferPassive)
            {
                if (TryStartConsensualSex(partner, comfort)) return true;
                return TryStartConsensualSex(comfort, partner);
            }

            if (TryStartConsensualSex(comfort, partner)) return true;
            return TryStartConsensualSex(partner, comfort);
        }

        public static bool TryStartConsensualSex(Pawn initiator, Pawn partner)
        {
            if (!CanPair(initiator, partner)) return false;

            List<Tuple<InteractionDef, SexInteractionResolved>> valid = new List<Tuple<InteractionDef, SexInteractionResolved>>();
            foreach (InteractionDef def in SexUtility.SexInteractions)
            {
                if (def == null) continue;
                SexInteraction interaction = new SexInteraction(def);
                if (interaction.Extension == null) continue;
                if (interaction.Sextype == xxx.rjwSextype.None || interaction.Sextype == xxx.rjwSextype.Masturbation) continue;
                if (!interaction.HasInteractionTag(SexInteractionTag.Consensual)) continue;
                SexProps props = new SexProps { pawn = initiator, partner = partner, interaction = interaction };
                SexInteractionResolved resolved = SexInteractionHelper.ResolveInteraction(props);
                if (resolved != null) valid.Add(Tuple.Create(def, resolved));
            }

            if (valid.Count == 0) return false;
            Tuple<InteractionDef, SexInteractionResolved> chosen = valid.RandomElement();
            JobDef job = partner.InBed() ? xxx.casual_sex : xxx.quick_sex;
            RMB_Menu.HaveSex(initiator, job, partner, chosen.Item1, chosen.Item2);
            return true;
        }
    }

    public static class RDFSecurityWeaponUtility
    {
        public const string PrecisionLMGDefName = "RDF_PrecisionLMG";
        public const string CombatShotgunDefName = "RDF_AutomaticCombatShotgun";

        public static bool WeaponsAvailable
        {
            get
            {
                return DefDatabase<ThingDef>.GetNamedSilentFail(PrecisionLMGDefName) != null
                    && DefDatabase<ThingDef>.GetNamedSilentFail(CombatShotgunDefName) != null;
            }
        }

        public static ThingDef GetWeaponDef(bool shotgun)
        {
            return DefDatabase<ThingDef>.GetNamedSilentFail(shotgun ? CombatShotgunDefName : PrecisionLMGDefName);
        }

        public static bool EnsureSelectedWeapon(Pawn pawn, bool shotgun)
        {
            if (pawn == null || pawn.equipment == null || !WeaponsAvailable) return false;
            ThingDef desired = GetWeaponDef(shotgun);
            if (desired == null) return false;

            ThingWithComps current = pawn.equipment.Primary;
            if (current != null && current.def == desired) return true;

            ThingWithComps created = ThingMaker.MakeThing(desired) as ThingWithComps;
            if (created == null) return false;
            CompQuality quality = created.TryGetComp<CompQuality>();
            if (quality != null) quality.SetQuality(QualityCategory.Normal, ArtGenerationContext.Colony);

            if (current != null)
            {
                pawn.equipment.Remove(current);
                if (!current.Destroyed) current.Destroy(DestroyMode.Vanish);
            }
            pawn.equipment.AddEquipment(created);
            return true;
        }
    }

    public static class RDFOverseerWeaponUtility
    {
        public const string AntiMaterialRifleDefName = "RDF_AntiMaterialRifle";

        public static ThingDef WeaponDef
        {
            get { return DefDatabase<ThingDef>.GetNamedSilentFail(AntiMaterialRifleDefName); }
        }

        public static bool WeaponsAvailable
        {
            get { return WeaponDef != null; }
        }

        public static bool EnsureSelectedWeapon(Pawn pawn)
        {
            if (pawn == null || pawn.equipment == null || !WeaponsAvailable) return false;
            ThingDef desired = WeaponDef;
            if (desired == null) return false;

            ThingWithComps current = pawn.equipment.Primary;
            if (current != null && current.def == desired) return true;

            ThingWithComps created = ThingMaker.MakeThing(desired) as ThingWithComps;
            if (created == null) return false;
            CompQuality quality = created.TryGetComp<CompQuality>();
            if (quality != null) quality.SetQuality(QualityCategory.Normal, ArtGenerationContext.Colony);

            if (current != null)
            {
                pawn.equipment.Remove(current);
                if (!current.Destroyed) current.Destroy(DestroyMode.Vanish);
            }
            pawn.equipment.AddEquipment(created);
            return true;
        }
    }

    public static class RDFInternalDroneWeaponUtility
    {
        public static bool IsManagedInternalWeapon(Pawn pawn, ThingWithComps eq)
        {
            if (pawn == null || eq == null || eq.def == null) return false;
            string defName = eq.def.defName;
            if (RDFDroneUtility.IsSecurity(pawn))
            {
                return defName == RDFSecurityWeaponUtility.PrecisionLMGDefName
                    || defName == RDFSecurityWeaponUtility.CombatShotgunDefName;
            }
            if (RDFDroneUtility.IsOverseer(pawn))
                return defName == RDFOverseerWeaponUtility.AntiMaterialRifleDefName;
            return false;
        }
    }

    // Security and Overseer weapons are internal combat equipment. They use the same
    // real RDF weapon ThingDefs as colonists, but the drone-created instances are not
    // allowed to become free loot when a drone is stripped, killed or otherwise drops gear.
    [HarmonyPatch(typeof(Pawn_EquipmentTracker), "TryDropEquipment")]
    public static class Patch_RDF_InternalDroneWeaponNoDrop
    {
        public static bool Prefix(Pawn_EquipmentTracker __instance, ThingWithComps eq, ref ThingWithComps resultingEq, ref bool __result)
        {
            Pawn pawn = __instance != null ? __instance.pawn : null;
            if (!RDFInternalDroneWeaponUtility.IsManagedInternalWeapon(pawn, eq)) return true;
            resultingEq = null;
            if (eq != null)
            {
                __instance.Remove(eq);
                if (!eq.Destroyed) eq.Destroy(DestroyMode.Vanish);
            }
            __result = true;
            return false;
        }
    }

    [HarmonyPatch(typeof(Pawn_EquipmentTracker), "TryTransferEquipmentToContainer")]
    public static class Patch_RDF_InternalDroneWeaponNoTransfer
    {
        public static bool Prefix(Pawn_EquipmentTracker __instance, ThingWithComps eq, ref bool __result)
        {
            Pawn pawn = __instance != null ? __instance.pawn : null;
            if (!RDFInternalDroneWeaponUtility.IsManagedInternalWeapon(pawn, eq)) return true;
            if (eq != null)
            {
                __instance.Remove(eq);
                if (!eq.Destroyed) eq.Destroy(DestroyMode.Vanish);
            }
            __result = true;
            return false;
        }
    }

    // The Overseer sprite already carries its visual weapon language. Keep the real
    // RDF_AntiMaterialRifle equipped for combat/verbs, but suppress only that drone-owned
    // instance in the normal RimWorld equipment renderer. Colonists render the same rifle normally.
    [HarmonyPatch(typeof(PawnRenderUtility), "DrawEquipmentAiming")]
    public static class Patch_RDF_HideInternalDroneWeaponRender
    {
        public static bool Prefix(Thing eq)
        {
            ThingWithComps twc = eq as ThingWithComps;
            if (twc == null || twc.def == null) return true;
            Pawn_EquipmentTracker tracker = twc.ParentHolder as Pawn_EquipmentTracker;
            Pawn pawn = tracker != null ? tracker.pawn : null;
            if (!RDFDroneUtility.IsOverseer(pawn)) return true;
            return twc.def.defName != RDFOverseerWeaponUtility.AntiMaterialRifleDefName;
        }
    }

    /// <summary>
    /// Optional Rimworld Animations compatibility for all RDF Drones. The drone keeps its real
    /// mech race and AI; it is only treated as Human/humanlike while c0ffee's animation tests
    /// decide which animation family may be used.
    /// </summary>
    public static class RDFComfortAnimationFamilyUtility
    {
        public const string AnimationsPackageId = "c0ffee.rimworld.animations";
        private static FieldInfo raceListField;

        public static void SetRaceListField(FieldInfo field)
        {
            raceListField = field;
        }

        public static bool UsesHumanlikeAnimationFamily(Pawn pawn)
        {
            return RDFDroneUtility.IsRDFDrone(pawn);
        }

        public static bool MatchesHumanRaceAlias(object pawnTest, Pawn pawn)
        {
            if (pawnTest == null || !RDFDroneUtility.IsRDFDrone(pawn) || raceListField == null)
                return false;

            System.Collections.IEnumerable rawRaces;
            try
            {
                rawRaces = raceListField.GetValue(pawnTest) as System.Collections.IEnumerable;
            }
            catch
            {
                return false;
            }

            if (rawRaces == null) return false;
            foreach (object entry in rawRaces)
            {
                ThingDef def = entry as ThingDef;
                if (def != null && string.Equals(def.defName, "Human", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
    }

    public static class Patch_RJWAnimations_ComfortHumanlikeFamily
    {
        public static void Postfix(Pawn pawn, ref bool __result)
        {
            if (!__result && RDFComfortAnimationFamilyUtility.UsesHumanlikeAnimationFamily(pawn))
                __result = true;
        }
    }

    public static class Patch_RJWAnimations_ComfortHumanRace
    {
        public static void Postfix(object __instance, Pawn pawn, ref bool __result)
        {
            if (!__result && RDFComfortAnimationFamilyUtility.MatchesHumanRaceAlias(__instance, pawn))
                __result = true;
        }
    }

    /// <summary>
    /// Rimworld Animations assumes Pawn.story/bodyType exists when PawnTest_BodyType runs.
    /// Real Biotech mechs do not necessarily have that human story/bodyType data, so RDF drones
    /// must bypass only this animation-family body-type gate. Their real mech race, AI and defs
    /// remain unchanged. Returning false skips the original method only for RDF drones.
    /// </summary>
    public static class Patch_RJWAnimations_RDFDroneBodyType
    {
        public static bool Prefix(Pawn pawn, ref bool __result)
        {
            if (!RDFComfortAnimationFamilyUtility.UsesHumanlikeAnimationFamily(pawn))
                return true;

            __result = true;
            return false;
        }
    }

    /// <summary>
    /// RimWorld 1.6 discovers FloatMenuOptionProvider subclasses automatically. RJW's stock
    /// provider only treats RaceProps.Humanlike pawns as normal sex targets and also rejects
    /// player-controlled Biotech mechs at its control gate. This narrow provider only activates
    /// when an RDF Drone is one side of the pair and delegates the actual interaction list/job
    /// creation back to RJW.
    /// </summary>
    public class RDFDroneRMBProvider : FloatMenuOptionProvider
    {
        protected override bool Drafted { get { return false; } }
        protected override bool Undrafted { get { return true; } }
        protected override bool Multiselect { get { return false; } }
        protected override bool MechanoidCanDo { get { return true; } }

        // RimWorld 1.6's public FloatMenuOptionProvider API hands pawn targets to providers
        // through GetOptionsFor/TargetPawnValid. Do not touch FloatMenuContext's internal
        // cached-click collection; that member is not part of the public 1.6 API.
        public override bool TargetPawnValid(Pawn clickedPawn, FloatMenuContext context)
        {
            Pawn initiator = context.FirstSelectedPawn;
            if (initiator == null || clickedPawn == null || clickedPawn == initiator) return false;
            if (initiator.jobs == null || initiator.Drafted || !initiator.Spawned || !clickedPawn.Spawned) return false;
            if (initiator.Faction != Faction.OfPlayer) return false;
            if (!RDFDroneUtility.IsRDFDrone(initiator) && !RDFDroneUtility.IsRDFDrone(clickedPawn)) return false;
            if (!RDFRJWInteractionUtility.CanPair(initiator, clickedPawn)) return false;
            if (!initiator.CanReach(clickedPawn, PathEndMode.ClosestTouch, Danger.Deadly)) return false;
            return true;
        }

        public override IEnumerable<FloatMenuOption> GetOptionsFor(Pawn clickedPawn, FloatMenuContext context)
        {
            Pawn initiator = context.FirstSelectedPawn;
            if (initiator == null || clickedPawn == null) yield break;
            if (!TargetPawnValid(clickedPawn, context)) yield break;

            foreach (FloatMenuOption option in RDFRJWInteractionUtility.GetManualOptions(initiator, clickedPawn))
                yield return option;
        }
    }

    public static class RDFMenstruationBridge
    {
        private static Type menstruationType;
        private static PropertyInfo totalCumProperty;
        private static Type wombDialogType;
        private static MethodInfo toggleWombMethod;
        private static MethodInfo dirtyStatsMethod;
        private static MethodInfo clearFertilityCacheMethod;
        private static MethodInfo infertileActionMethod;
        private static FieldInfo currentStageField;
        public static float GetTotalCum(Pawn pawn)
        {
            if (pawn == null || pawn.health == null) return 0f;
            Resolve();
            if (menstruationType == null || totalCumProperty == null) return 0f;
            float total = 0f;
            foreach (Hediff h in pawn.health.hediffSet.hediffs)
            {
                HediffWithComps hwc = h as HediffWithComps;
                if (hwc == null || hwc.comps == null) continue;
                for (int i = 0; i < hwc.comps.Count; i++)
                {
                    object comp = hwc.comps[i];
                    if (comp == null || !menstruationType.IsInstanceOfType(comp)) continue;
                    object value = totalCumProperty.GetValue(comp, null);
                    if (value is float) total += (float)value;
                }
            }
            return total;
        }
        private static void Resolve()
        {
            if (menstruationType != null) return;
            menstruationType = AccessTools.TypeByName("RJW_Menstruation.HediffComp_Menstruation");
            if (menstruationType != null)
            {
                totalCumProperty = AccessTools.Property(menstruationType, "TotalCum");
                wombDialogType = AccessTools.TypeByName("RJW_Menstruation.Dialog_WombStatus");
                if (wombDialogType != null)
                    toggleWombMethod = AccessTools.Method(wombDialogType, "ToggleWindow", new Type[] { typeof(Pawn), menstruationType });
                dirtyStatsMethod = AccessTools.Method(menstruationType, "DirtyStats", Type.EmptyTypes);
                clearFertilityCacheMethod = AccessTools.Method(menstruationType, "ClearOvulationImplantationCache", Type.EmptyTypes);
                infertileActionMethod = AccessTools.Method(menstruationType, "InfertileAction", Type.EmptyTypes);
                currentStageField = AccessTools.Field(menstruationType, "curStage");
            }
        }

        public static object GetFirstMenstruationComp(Pawn pawn)
        {
            if (pawn == null || pawn.health == null) return null;
            Resolve();
            if (menstruationType == null) return null;
            foreach (Hediff h in pawn.health.hediffSet.hediffs)
            {
                HediffWithComps hwc = h as HediffWithComps;
                if (hwc == null || hwc.comps == null) continue;
                for (int i = 0; i < hwc.comps.Count; i++)
                {
                    object comp = hwc.comps[i];
                    if (comp != null && menstruationType.IsInstanceOfType(comp)) return comp;
                }
            }
            return null;
        }

        public static bool TryOpenWombStatus(Pawn pawn)
        {
            Resolve();
            if (toggleWombMethod == null || menstruationType == null) return false;
            object comp = GetFirstMenstruationComp(pawn);
            if (comp == null) return false;
            try
            {
                toggleWombMethod.Invoke(null, new object[] { pawn, comp });
                return true;
            }
            catch (Exception e)
            {
                Log.Warning("[RDF Robotics] Could not open RJW Menstruation womb status: " + e.Message);
                return false;
            }
        }

        public static void RefreshComfortFertility(Pawn pawn)
        {
            if (!RDFDroneUtility.IsComfort(pawn) || pawn.health == null) return;
            Resolve();
            object comp = GetFirstMenstruationComp(pawn);
            if (comp == null) return;
            try
            {
                if (dirtyStatsMethod != null) dirtyStatsMethod.Invoke(comp, null);
                if (clearFertilityCacheMethod != null) clearFertilityCacheMethod.Invoke(comp, null);
                pawn.health.capacities.Notify_CapacityLevelsDirty();

                // If an older build left the native womb in Menstruation's Infertile stage,
                // let Menstruation itself leave that stage immediately once the Comfort toggle is ON.
                // No custom cycle stage is invented here.
                if (RDFDroneUtility.ComfortFertile(pawn) && currentStageField != null && infertileActionMethod != null)
                {
                    object stage = currentStageField.GetValue(comp);
                    if (stage != null && stage.ToString() == "Infertile")
                        infertileActionMethod.Invoke(comp, null);
                }
            }
            catch (Exception e)
            {
                Log.Warning("[RDF Robotics] Could not refresh Comfort fertility state: " + e.Message);
            }
        }
        public static Thing FindUsableBucket(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null) return null;
            IEnumerable<Thing> all = pawn.Map.listerThings.AllThings;
            Thing best = null;
            float dist = 999999f;
            foreach (Thing t in all)
            {
                if (t == null || t.def == null || t.def.defName == null) continue;
                string n = t.def.defName.ToLowerInvariant();
                if (!n.Contains("cumbucket") && !n.Contains("cum_bucket")) continue;
                if (!pawn.CanReserveAndReach(t, PathEndMode.Touch, Danger.Some, 1, -1, null, false)) continue;
                float d = pawn.Position.DistanceToSquared(t.Position);
                if (d < dist) { dist = d; best = t; }
            }
            return best;
        }
    }


    // RJW's fertility capacity is the value shown by RJW Menstruation's womb overlay.
    // Comfort is a synthetic reproductive exception: ON exposes a normal positive native
    // RJW_Fertility capacity; OFF and all other RDF drones remain sterile.
    [HarmonyPatch(typeof(PawnCapacityWorker_Fertility), "CalculateCapacityLevel")]
    public static class Patch_RDF_RJWFertilityCapacity
    {
        public static void Postfix(HediffSet diffSet, ref float __result)
        {
            Pawn pawn = diffSet != null ? diffSet.pawn : null;
            if (!RDFDroneUtility.IsRDFDrone(pawn)) return;
            if (!RDFDroneUtility.ComfortFertile(pawn))
            {
                __result = 0f;
                return;
            }

            // Preserve a higher result produced by RJW, but bridge the mech-specific zero
            // baseline to the normal fertile baseline used by the existing RJW cycle.
            if (__result < 1f) __result = 1f;
        }
    }

    // RJW Menstruation explicitly invokes Biotech's fertility-by-age stat part when a pawn
    // is treated as humanlike. RDF drones are reported as humanlike to RJW so its real sex
    // interactions remain available, but their Biotech mech age starts at zero and would
    // therefore force ovulation/implantation to 0%. Only Comfort bypasses that biological
    // age gate; no pawn age and no global fertility curve is changed.
    [HarmonyPatch(typeof(StatPart_FertilityByGenderAge), "TransformValue")]
    public static class Patch_RDF_ComfortFertilityAgeFactor
    {
        public static void Postfix(StatRequest req, ref float val)
        {
            Pawn pawn = req.Thing as Pawn;
            if (!RDFDroneUtility.IsRDFDrone(pawn)) return;
            val = RDFDroneUtility.ComfortFertile(pawn) ? 1f : 0f;
        }
    }

    [HarmonyPatch(typeof(PregnancyHelper), "isFertile")]
    public static class Patch_RDF_IsFertile
    {
        public static void Postfix(Pawn pawn, ref bool __result)
        {
            if (RDFDroneUtility.IsRDFDrone(pawn)) __result = RDFDroneUtility.ComfortFertile(pawn);
        }
    }

    [HarmonyPatch(typeof(Hediff_BasePregnancy), "SelectDnaGivingParent")]
    public static class Patch_RDF_SelectDnaParent
    {
        public static void Postfix(Pawn mother, Pawn father, ref Hediff_BasePregnancy.DnaGivingParent __result)
        {
            if (RDFDroneUtility.IsComfort(mother) && father != null && !RDFDroneUtility.IsRDFDrone(father))
                __result = Hediff_BasePregnancy.DnaGivingParent.Father;
        }
    }

    [StaticConstructorOnStartup]
    public static class RDFRoboticsBootstrap
    {
        static RDFRoboticsBootstrap()
        {
            Harmony h = new Harmony("RDF.Robotics.RJWComfort");
            h.PatchAll(Assembly.GetExecutingAssembly());
            PatchOptional(h);
            AddDroneCompToDefs();
            Log.Message("[RDF Robotics] v0.2a13 Combat roles + Security dual-weapon switch + Overseer RDF AMR bridge + all-drone human-animation BodyType fix + Comfort receptive-mech bridge initialized.");
        }

        private static void AddDroneCompToDefs()
        {
            foreach (ThingDef d in DefDatabase<ThingDef>.AllDefs)
            {
                if (d == null || d.race == null || d.defName == null || !d.defName.StartsWith("RDF_") || !d.defName.Contains("Drone_Mk")) continue;
                if (d.comps == null) d.comps = new List<CompProperties>();
                if (!d.comps.Any(x => x != null && x.compClass == typeof(CompRDFDroneSystems))) d.comps.Add(new CompProperties_RDFDroneSystems());
            }
        }

        private static void PatchOptional(Harmony h)
        {
            Type pawnExt = AccessTools.TypeByName("rjw.PawnExtensions");
            if (pawnExt != null)
            {
                MethodInfo m = AccessTools.Method(pawnExt, "IsUnsexyRobot", new Type[] { typeof(Pawn) });
                if (m != null) h.Patch(m, postfix: new HarmonyMethod(typeof(RDFRoboticsBootstrap), "IsUnsexyRobotPostfix"));
            }
            Type xxxType = AccessTools.TypeByName("rjw.xxx");
            if (xxxType != null)
            {
                MethodInfo m = AccessTools.Method(xxxType, "is_human", new Type[] { typeof(Pawn) });
                if (m != null) h.Patch(m, postfix: new HarmonyMethod(typeof(RDFRoboticsBootstrap), "IsHumanPostfix"));
            }
            // RJW treats mechanoids asymmetrically: can_fuck() accepts mechs directly, while
            // can_be_fucked() first requires MechanoidsCompatibility.IsMechanoidSexy().
            // Comfort Drones intentionally have RDF receptive anatomy, so bridge only that
            // dedicated RJW mechanoid compatibility gate. Do not alter other RDF drones.
            Type mechCompat = AccessTools.TypeByName("rjw.MechanoidsCompatibility");
            if (mechCompat != null)
            {
                MethodInfo sexy = AccessTools.Method(mechCompat, "IsMechanoidSexy", new Type[] { typeof(Pawn) });
                if (sexy != null)
                {
                    h.Patch(sexy, postfix: new HarmonyMethod(typeof(RDFRoboticsBootstrap), "IsMechanoidSexyPostfix"));
                    Log.Message("[RDF Robotics] v0.2a13 Comfort receptive-mech bridge active: RJW MechanoidsCompatibility accepts Comfort Mk-I/II/III as receptive partners.");
                }
                else
                {
                    Log.Warning("[RDF Robotics] v0.2a13 Comfort receptive-mech bridge skipped: IsMechanoidSexy(Pawn) was not found.");
                }
            }
            else
            {
                Log.Warning("[RDF Robotics] v0.2a13 Comfort receptive-mech bridge skipped: rjw.MechanoidsCompatibility was not found.");
            }
            Type preg = AccessTools.TypeByName("rjw.PregnancyHelper") ?? AccessTools.TypeByName("rjw.Pregnancy_Helper");
            if (preg != null)
            {
                MethodInfo get = AccessTools.Method(preg, "RaceCanGetPregnant", new Type[] { typeof(Pawn) });
                MethodInfo imp = AccessTools.Method(preg, "RaceCanImpregnate", new Type[] { typeof(Pawn) });
                if (get != null) h.Patch(get, postfix: new HarmonyMethod(typeof(RDFRoboticsBootstrap), "RaceCanGetPregnantPostfix"));
                if (imp != null) h.Patch(imp, postfix: new HarmonyMethod(typeof(RDFRoboticsBootstrap), "RaceCanImpregnatePostfix"));
            }
            Type mens = AccessTools.TypeByName("RJW_Menstruation.HediffComp_Menstruation");
            if (mens != null)
            {
                MethodInfo cumOut = AccessTools.Method(mens, "CumOut", Type.EmptyTypes);
                if (cumOut != null) h.Patch(cumOut, prefix: new HarmonyMethod(typeof(RDFRoboticsBootstrap), "CumOutPrefix"));
            }
            Type mensUtility = AccessTools.TypeByName("RJW_Menstruation.MenstruationUtility");
            if (mensUtility != null)
            {
                MethodInfo shouldCycle = AccessTools.Method(mensUtility, "ShouldCycle", new Type[] { typeof(Pawn) });
                if (shouldCycle != null) h.Patch(shouldCycle, postfix: new HarmonyMethod(typeof(RDFRoboticsBootstrap), "ShouldCyclePostfix"));
            }
            Type mensGeneralUtility = AccessTools.TypeByName("RJW_Menstruation.Utility");
            if (mensGeneralUtility != null)
            {
                MethodInfo showWomb = AccessTools.Method(mensGeneralUtility, "ShouldShowWombGizmo", new Type[] { typeof(Pawn) });
                if (showWomb != null) h.Patch(showWomb, postfix: new HarmonyMethod(typeof(RDFRoboticsBootstrap), "ShouldShowWombGizmoPostfix"));
            }
            Type basePreg = AccessTools.TypeByName("rjw.Hediff_BasePregnancy");
            if (basePreg != null)
            {
                MethodInfo gen = AccessTools.Method(basePreg, "GenerateBabies");
                if (gen != null) h.Patch(gen, postfix: new HarmonyMethod(typeof(RDFRoboticsBootstrap), "GenerateBabiesPostfix"));
            }

            PatchComfortAnimationFamily(h);
        }

        private static void PatchComfortAnimationFamily(Harmony h)
        {
            if (!ModsConfig.IsActive(RDFComfortAnimationFamilyUtility.AnimationsPackageId)) return;

            try
            {
                Type humanlikeTestType = AccessTools.TypeByName("Rimworld_Animations.PawnTest_Humanlike");
                Type raceTestType = AccessTools.TypeByName("Rimworld_Animations.PawnTest_Race");
                Type bodyTypeTestType = AccessTools.TypeByName("Rimworld_Animations.PawnTest_BodyType");
                if (humanlikeTestType == null || raceTestType == null || bodyTypeTestType == null)
                {
                    Log.Warning("[RDF Robotics] RDF Drone human-animation bridge skipped: Rimworld Animations pawn tests not found.");
                    return;
                }

                MethodInfo humanlikeTarget = AccessTools.Method(humanlikeTestType, "PawnTest", new Type[] { typeof(Pawn) });
                MethodInfo raceTarget = AccessTools.Method(raceTestType, "PawnTest", new Type[] { typeof(Pawn) });
                MethodInfo bodyTypeTarget = AccessTools.Method(bodyTypeTestType, "PawnTest", new Type[] { typeof(Pawn) });
                MethodInfo humanlikePostfix = AccessTools.Method(typeof(Patch_RJWAnimations_ComfortHumanlikeFamily), "Postfix");
                MethodInfo racePostfix = AccessTools.Method(typeof(Patch_RJWAnimations_ComfortHumanRace), "Postfix");
                MethodInfo bodyTypePrefix = AccessTools.Method(typeof(Patch_RJWAnimations_RDFDroneBodyType), "Prefix");
                FieldInfo racesField = AccessTools.Field(raceTestType, "races");

                if (humanlikeTarget == null || raceTarget == null || bodyTypeTarget == null || humanlikePostfix == null || racePostfix == null || bodyTypePrefix == null || racesField == null)
                {
                    Log.Warning("[RDF Robotics] RDF Drone human-animation bridge skipped: expected RimWorld 1.6 animation test members were not found.");
                    return;
                }

                RDFComfortAnimationFamilyUtility.SetRaceListField(racesField);
                h.Patch(humanlikeTarget, postfix: new HarmonyMethod(humanlikePostfix));
                h.Patch(raceTarget, postfix: new HarmonyMethod(racePostfix));
                HarmonyMethod bodyTypeHarmonyPrefix = new HarmonyMethod(bodyTypePrefix);
                bodyTypeHarmonyPrefix.priority = Priority.First;
                h.Patch(bodyTypeTarget, prefix: bodyTypeHarmonyPrefix);
                Log.Message("[RDF Robotics] v0.2a13 RDF Drone animation bridge active: Human/humanlike race alias + safe BodyType bypass for all Mk-I/II/III drone families.");
            }
            catch (Exception ex)
            {
                Log.Error("[RDF Robotics] Failed to install Comfort human-animation bridge: " + ex);
            }
        }

        public static void IsUnsexyRobotPostfix(Pawn pawn, ref bool __result)
        {
            if (RDFDroneUtility.IsRDFDrone(pawn)) __result = false;
        }
        public static void IsHumanPostfix(Pawn pawn, ref bool __result)
        {
            if (RDFDroneUtility.IsRDFDrone(pawn)) __result = true;
        }
        public static void IsMechanoidSexyPostfix(Pawn pawn, ref bool __result)
        {
            if (!__result && RDFDroneUtility.IsComfort(pawn)) __result = true;
        }
        public static void RaceCanGetPregnantPostfix(Pawn pawn, ref bool __result)
        {
            if (!RDFDroneUtility.IsRDFDrone(pawn)) return;
            __result = RDFDroneUtility.ComfortFertile(pawn);
        }
        public static void RaceCanImpregnatePostfix(Pawn pawn, ref bool __result)
        {
            if (RDFDroneUtility.IsRDFDrone(pawn)) __result = RDFDroneUtility.ComfortFertile(pawn);
        }
        public static void ShouldCyclePostfix(Pawn pawn, ref bool __result)
        {
            if (RDFDroneUtility.IsRDFDrone(pawn) && !RDFDroneUtility.IsComfort(pawn)) __result = false;
        }
        public static void ShouldShowWombGizmoPostfix(Pawn pawn, ref bool __result)
        {
            if (RDFDroneUtility.IsRDFDrone(pawn) && !RDFDroneUtility.IsComfort(pawn)) __result = false;
        }

        public static bool CumOutPrefix(object __instance)
        {
            if (__instance == null) return true;
            PropertyInfo pawnProp = AccessTools.Property(__instance.GetType(), "Pawn");
            Pawn p = pawnProp != null ? pawnProp.GetValue(__instance, null) as Pawn : null;
            return !RDFDroneUtility.IsComfort(p);
        }
        public static void GenerateBabiesPostfix(object __instance)
        {
            if (__instance == null) return;
            FieldInfo pawnField = AccessTools.Field(__instance.GetType(), "pawn");
            Pawn mother = pawnField != null ? pawnField.GetValue(__instance) as Pawn : null;
            FieldInfo fatherField = AccessTools.Field(__instance.GetType(), "father");
            Pawn father = fatherField != null ? fatherField.GetValue(__instance) as Pawn : null;
            if (!RDFDroneUtility.IsComfort(mother) && !RDFDroneUtility.IsComfort(father)) return;
            FieldInfo babiesField = AccessTools.Field(__instance.GetType(), "babies");
            object obj = babiesField != null ? babiesField.GetValue(__instance) : null;
            IEnumerable<Pawn> babies = obj as IEnumerable<Pawn>;
            if (babies == null) return;
            foreach (Pawn baby in babies) RDFDroneUtility.AddRandomRobotGenes(baby);
        }
    }
}

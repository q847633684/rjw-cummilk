using System;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RDF.Furniture
{
    public static class RDFDollSealShellUtility
    {
        public const int MaxStage = 5;
        public static readonly Color ShellSilver = new Color(0.82f, 0.84f, 0.90f, 1f);
        public static readonly Color SeamPink = new Color(1.0f, 0.24f, 0.72f, 1f);
        private static HediffDef cachedDef;
        private static JobDef cachedIncapacitatedJobDef;
        private static readonly Dictionary<Pawn, int> stageCache = new Dictionary<Pawn, int>();
        private static int stageCacheTick = int.MinValue;

        public static HediffDef Def
        {
            get
            {
                if (cachedDef == null) cachedDef = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_DollSealShell");
                return cachedDef;
            }
        }
        public static JobDef IncapacitatedJobDef
        {
            get
            {
                if (cachedIncapacitatedJobDef == null) cachedIncapacitatedJobDef = DefDatabase<JobDef>.GetNamedSilentFail("RDF_DollShellIncapacitated");
                return cachedIncapacitatedJobDef;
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

        public static Hediff_DollSealShell GetShell(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null || Def == null) return null;
            return pawn.health.hediffSet.GetFirstHediffOfDef(Def) as Hediff_DollSealShell;
        }

        public static int Stage(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || Def == null) return 0;
            PrepareStageCache();
            int cached;
            if (stageCache.TryGetValue(pawn, out cached)) return cached;
            Hediff_DollSealShell shell = GetShell(pawn);
            int stage = shell == null ? 0 : Mathf.Clamp(Mathf.FloorToInt(shell.Severity), 0, MaxStage);
            stageCache[pawn] = stage;
            return stage;
        }

        public static bool IsFullySealed(Pawn pawn)
        {
            return Stage(pawn) >= MaxStage;
        }

        public static bool IsInFallbackIncapacitatedState(Pawn pawn)
        {
            Hediff_DollSealShell shell = GetShell(pawn);
            return shell != null && shell.IsFallbackIncapacitated;
        }

        public static bool ShouldIgnoreCombatTargeting(Pawn pawn)
        {
            if (Stage(pawn) < MaxStage) return false;
            Hediff_DollSealShell shell = GetShell(pawn);
            if (shell != null && shell.IsFallbackIncapacitated) return true;
            return IsPlayerControlledSlave(pawn);
        }

        public static bool ShouldAbsorbDamage(Pawn pawn)
        {
            return ShouldIgnoreCombatTargeting(pawn);
        }

        public static bool IsViolentMentalState(MentalStateDef def)
        {
            if (def == null) return false;
            try
            {
                PropertyInfo prop = def.GetType().GetProperty("IsAggro", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (prop != null && prop.CanRead)
                {
                    object value = prop.GetValue(def, null);
                    if (value is bool && (bool)value) return true;
                }
            }
            catch { }

            string name = def.defName ?? string.Empty;
            return name.IndexOf("Berserk", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Murder", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Slaughter", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Tantrum", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Rage", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool IsPlayerControlledSlave(Pawn pawn)
        {
            if (pawn == null || pawn.guest == null || pawn.Faction != Faction.OfPlayer) return false;
            try
            {
                PropertyInfo prop = pawn.guest.GetType().GetProperty("IsSlave", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (prop != null && prop.CanRead)
                {
                    object value = prop.GetValue(pawn.guest, null);
                    if (value is bool) return (bool)value;
                }
                MethodInfo method = pawn.guest.GetType().GetMethod("IsSlave", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                if (method != null)
                {
                    object value = method.Invoke(pawn.guest, null);
                    if (value is bool) return (bool)value;
                }
            }
            catch { }
            return false;
        }

        public static float BodyOpacity(int stage)
        {
            if (stage <= 0) return 0f;
            if (stage == 1) return 0.22f;
            if (stage == 2) return 0.40f;
            if (stage == 3) return 0.62f;
            if (stage == 4) return 0.82f;
            return 0.97f;
        }

        public static float HeadOpacity(int stage)
        {
            if (stage < 4) return 0f;
            if (stage == 4) return 0.55f;
            return 1f;
        }

        public static float SheenOpacity(int stage)
        {
            if (stage <= 0) return 0f;
            return Mathf.Clamp01(0.25f + stage / 5f * 0.70f);
        }

        public static Graphic Recolored(Graphic source, float opacity)
        {
            if (source == null || opacity <= 0f) return null;
            Color c = ShellSilver;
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
                Color c1 = Color.Lerp(source.Color, ShellSilver, t);
                Color c2 = Color.Lerp(source.ColorTwo, ShellSilver, t);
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
            Hediff_DollSealShell shell = pawn.health.hediffSet.GetFirstHediffOfDef(Def) as Hediff_DollSealShell;
            if (shell == null)
            {
                shell = HediffMaker.MakeHediff(Def, pawn) as Hediff_DollSealShell;
                if (shell == null) return;
                shell.Severity = 1f;
                pawn.health.AddHediff(shell);
            }
            else
            {
                shell.Severity = Mathf.Min(MaxStage, shell.Severity + 1f);
            }

            InvalidateStageCache(pawn);
            shell.ApplyCurrentStageNow();
            PortraitsCache.SetDirty(pawn);
            GlobalTextureAtlasManager.TryMarkPawnFrameSetDirty(pawn);
        }

        private static Type FindTypeByName(string fullName)
        {
            if (string.IsNullOrEmpty(fullName)) return null;
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    Type type = assembly.GetType(fullName, false);
                    if (type != null) return type;
                }
                catch { }
            }
            return null;
        }

        public static void ApplyRJWRestraintHediffs(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.health == null || pawn.RaceProps == null || pawn.RaceProps.body == null) return;

            HediffDef armDef = DefDatabase<HediffDef>.GetNamedSilentFail("Armbinder");
            HediffDef legDef = DefDatabase<HediffDef>.GetNamedSilentFail("Legbinder");
            HediffDef gagDef = DefDatabase<HediffDef>.GetNamedSilentFail("ClosedGag");

            ApplyHediffToAllParts(pawn, armDef, "Arm");
            ApplyHediffToAllParts(pawn, legDef, "Leg");

            string[] mouthParts = new string[] { "Jaw", "AnimalJaw", "Beak", "InsectMouth", "SnakeMouth" };
            for (int i = 0; i < mouthParts.Length; i++)
            {
                ApplyHediffToAllParts(pawn, gagDef, mouthParts[i]);
            }
        }

        public static void RemoveRJWRestraintHediffs(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null) return;

            HediffDef armDef = DefDatabase<HediffDef>.GetNamedSilentFail("Armbinder");
            HediffDef legDef = DefDatabase<HediffDef>.GetNamedSilentFail("Legbinder");
            HediffDef gagDef = DefDatabase<HediffDef>.GetNamedSilentFail("ClosedGag");
            List<Hediff> remove = new List<Hediff>();

            for (int i = 0; i < pawn.health.hediffSet.hediffs.Count; i++)
            {
                Hediff h = pawn.health.hediffSet.hediffs[i];
                if (h == null || h.Part == null || h.Part.def == null) continue;
                string partName = h.Part.def.defName ?? string.Empty;

                if (h.def == armDef && partName == "Arm") remove.Add(h);
                else if (h.def == legDef && partName == "Leg") remove.Add(h);
                else if (h.def == gagDef && (partName == "Jaw" || partName == "AnimalJaw" || partName == "Beak" || partName == "InsectMouth" || partName == "SnakeMouth")) remove.Add(h);
            }

            for (int i = 0; i < remove.Count; i++)
            {
                pawn.health.RemoveHediff(remove[i]);
            }
        }

        private static void ApplyHediffToAllParts(Pawn pawn, HediffDef hediffDef, string bodyPartDefName)
        {
            if (pawn == null || hediffDef == null || string.IsNullOrEmpty(bodyPartDefName)) return;
            BodyPartDef partDef = DefDatabase<BodyPartDef>.GetNamedSilentFail(bodyPartDefName);
            if (partDef == null) return;

            IEnumerable<BodyPartRecord> parts = pawn.RaceProps.body.GetPartsWithDef(partDef);
            foreach (BodyPartRecord part in parts)
            {
                bool alreadyPresent = false;
                for (int i = 0; i < pawn.health.hediffSet.hediffs.Count; i++)
                {
                    Hediff existing = pawn.health.hediffSet.hediffs[i];
                    if (existing != null && existing.def == hediffDef && existing.Part == part)
                    {
                        alreadyPresent = true;
                        break;
                    }
                }

                if (!alreadyPresent)
                {
                    pawn.health.AddHediff(hediffDef, part);
                }
            }
        }

        public static bool TryConvertToPlayerSlave(Pawn pawn)
        {
            if (!ModsConfig.IdeologyActive || pawn == null || pawn.Dead || Faction.OfPlayer == null || pawn.guest == null)
            {
                return false;
            }

            try
            {
                if (TryInvokeSlaveUtility(pawn))
                {
                    return IsPlayerControlledSlave(pawn);
                }

                // Generic reflective fallback: set guest status to Slave on the player faction.
                if (TrySetGuestStatus(pawn, "Slave"))
                {
                    if (pawn.Faction != Faction.OfPlayer)
                    {
                        pawn.SetFaction(Faction.OfPlayer);
                    }
                    return IsPlayerControlledSlave(pawn);
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Furniture] Could not convert pawn to slave via doll shell: " + ex.Message);
            }
            return false;
        }

        private static bool TryInvokeSlaveUtility(Pawn pawn)
        {
            Type slaveUtility = FindTypeByName("RimWorld.SlaveUtility");
            if (slaveUtility == null) return false;

            foreach (MethodInfo method in slaveUtility.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            {
                string name = method.Name ?? string.Empty;
                if (name.IndexOf("Slave", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                object[] args = BuildReflectionArgs(method.GetParameters(), pawn, Faction.OfPlayer, "Slave");
                if (args == null) continue;
                try
                {
                    method.Invoke(null, args);
                    if (IsPlayerControlledSlave(pawn)) return true;
                }
                catch { }
            }
            return false;
        }

        private static bool TrySetGuestStatus(Pawn pawn, string guestStatusName)
        {
            object guest = pawn.guest;
            if (guest == null) return false;
            foreach (MethodInfo method in guest.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (method.Name != "SetGuestStatus") continue;
                object[] args = BuildReflectionArgs(method.GetParameters(), pawn, Faction.OfPlayer, guestStatusName);
                if (args == null) continue;
                try
                {
                    method.Invoke(guest, args);
                    return true;
                }
                catch { }
            }
            return false;
        }

        private static object[] BuildReflectionArgs(ParameterInfo[] parameters, Pawn pawn, Faction faction, string guestStatusName)
        {
            object[] args = new object[parameters.Length];
            for (int i = 0; i < parameters.Length; i++)
            {
                ParameterInfo p = parameters[i];
                Type t = p.ParameterType;

                if (t == typeof(Pawn))
                {
                    args[i] = pawn;
                }
                else if (t == typeof(Faction))
                {
                    args[i] = faction;
                }
                else if (t == typeof(bool))
                {
                    args[i] = false;
                }
                else if (t.IsEnum && t.Name.IndexOf("GuestStatus", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    try { args[i] = Enum.Parse(t, guestStatusName); }
                    catch { return null; }
                }
                else if (t.IsClass)
                {
                    args[i] = null;
                }
                else if (p.HasDefaultValue)
                {
                    args[i] = p.DefaultValue;
                }
                else if (t.IsValueType)
                {
                    args[i] = Activator.CreateInstance(t);
                }
                else
                {
                    return null;
                }
            }
            return args;
        }
    }

    public class Building_RDFDollSealingSprayTrap : Building_Trap
    {
        private int sprayVisualUntilTick;
        private Graphic armedGraphic;
        private Graphic deployedGraphic;
        private List<Pawn> footprintTouchingPawns = new List<Pawn>();
        private static readonly Vector2 TrapDrawSize = new Vector2(2.2f, 1.2f);

        private Graphic ArmedGraphic
        {
            get
            {
                if (armedGraphic == null)
                {
                    armedGraphic = GraphicDatabase.Get<Graphic_Single>(
                        "RDF/Security/DollSealingTrap_Armed", ShaderTypeDefOf.CutoutComplex.Shader, TrapDrawSize, Color.white);
                }
                return armedGraphic;
            }
        }

        private Graphic DeployedGraphic
        {
            get
            {
                if (deployedGraphic == null)
                {
                    deployedGraphic = GraphicDatabase.Get<Graphic_Single>(
                        "RDF/Security/DollSealingTrap_Deployed", ShaderTypeDefOf.CutoutComplex.Shader, TrapDrawSize, Color.white);
                }
                return deployedGraphic;
            }
        }

        public override bool ShouldShowTrapDamageStat
        {
            get { return false; }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref sprayVisualUntilTick, "rdfDollSealSprayVisualUntilTick", 0);
            if (footprintTouchingPawns == null)
            {
                footprintTouchingPawns = new List<Pawn>();
            }
        }

        protected override void Tick()
        {
            // Vanilla Building_Trap.Tick only checks the building root cell.
            // Keep that exact behavior for the root cell, then extend it to the
            // second occupied tile of this 2x1 trap. A pawn is recorded for the
            // whole footprint so crossing from one half to the other produces
            // exactly one spray layer. The pawn must leave and re-enter before
            // the trap can apply another layer.
            base.Tick();

            if (!Spawned || Map == null) return;
            if (footprintTouchingPawns == null)
            {
                footprintTouchingPawns = new List<Pawn>();
            }

            CellRect rect = GenAdj.OccupiedRect(this);

            foreach (IntVec3 cell in rect.Cells)
            {
                if (cell == Position) continue; // Vanilla Building_Trap already handles root cell.

                List<Thing> things = cell.GetThingList(Map);
                for (int i = 0; i < things.Count; i++)
                {
                    Pawn pawn = things[i] as Pawn;
                    if (pawn == null || footprintTouchingPawns.Contains(pawn)) continue;

                    // Match vanilla trap knowledge/chance rules through SpringChance.
                    // Ineligible targets return 0 from our override.
                    if (Rand.Chance(SpringChance(pawn)))
                    {
                        Spring(pawn);
                    }
                }
            }

            for (int i = footprintTouchingPawns.Count - 1; i >= 0; i--)
            {
                Pawn pawn = footprintTouchingPawns[i];
                if (pawn == null || !pawn.Spawned || pawn.Map != Map || !rect.Contains(pawn.Position))
                {
                    footprintTouchingPawns.RemoveAt(i);
                }
            }
        }

        protected override float SpringChance(Pawn p)
        {
            if (!IsEligibleEnemy(p)) return 0f;
            return base.SpringChance(p);
        }

        protected override void SpringSub(Pawn p)
        {
            if (!IsEligibleEnemy(p)) return;

            if (footprintTouchingPawns == null)
            {
                footprintTouchingPawns = new List<Pawn>();
            }

            // Vanilla may spring the root cell while our footprint bridge springs
            // the second tile. This shared entry list prevents the same crossing
            // from applying two layers when the pawn walks across both cells.
            if (footprintTouchingPawns.Contains(p)) return;
            footprintTouchingPawns.Add(p);

            sprayVisualUntilTick = Find.TickManager.TicksGame + 90;
            RDFDollSealShellUtility.AddStage(p);
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            Graphic graphic = Find.TickManager.TicksGame <= sprayVisualUntilTick ? DeployedGraphic : ArmedGraphic;
            graphic.Draw(drawLoc, Rotation, this);
        }

        public override string GetInspectString()
        {
            string str = base.GetInspectString();
            if (!string.IsNullOrEmpty(str)) str += "\n";
            str += "Applies one permanent layer of constraining doll shell coating per trigger.";
            return str;
        }

        private static bool IsEligibleEnemy(Pawn pawn)
        {
            return pawn != null
                && !pawn.Dead
                && pawn.Spawned
                && pawn.Faction != null
                && pawn.HostileTo(Faction.OfPlayer)
                && pawn.RaceProps != null
                && pawn.RaceProps.Humanlike
                && (pawn.DevelopmentalStage & DevelopmentalStage.Adult) != 0;
        }
    }

    public class Hediff_DollSealShell : HediffWithComps
    {
        private int lastProcessedStage;
        private bool finalWeaponDropped;
        private bool finalizedStageFive;
        private bool fallbackIncapacitated;
        private int nextSafetyEnforcementTick;

        public bool IsFallbackIncapacitated
        {
            get { return fallbackIncapacitated; }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref lastProcessedStage, "rdfDollSealLastStage", 0);
            Scribe_Values.Look(ref finalWeaponDropped, "rdfDollSealWeaponDropped", false);
            Scribe_Values.Look(ref finalizedStageFive, "rdfDollSealFinalizedStageFive", false);
            Scribe_Values.Look(ref fallbackIncapacitated, "rdfDollSealFallbackIncapacitated", false);
        }

        public void ApplyCurrentStageNow()
        {
            Pawn p = pawn;
            if (p == null || p.Dead) return;
            int stage = RDFDollSealShellUtility.Stage(p);
            if (stage <= 0) return;

            if (stage > lastProcessedStage)
            {
                for (int s = lastProcessedStage + 1; s <= stage; s++)
                {
                    if (s == 3)
                    {
                        StripOneApparelPiece(p);
                    }
                    else if (s == 4)
                    {
                        StripOneApparelPiece(p);
                    }
                    else if (s == 5)
                    {
                        StripAllRemainingApparel(p);
                        DropWeapon(p);
                    }
                }
                lastProcessedStage = stage;
            }

            if (stage >= RDFDollSealShellUtility.MaxStage)
            {
                EnforceStageFiveState(p);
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
            RDFDollSealShellUtility.InvalidateStageCache(p);
            if (p != null && p.jobs != null && p.CurJobDef == RDFDollSealShellUtility.IncapacitatedJobDef)
            {
                p.jobs.EndCurrentJob(JobCondition.InterruptForced, true, true);
                p.jobs.posture = PawnPosture.Standing;
            }
            if (p != null)
            {
                RDFDollSealShellUtility.RemoveRJWRestraintHediffs(p);
            }
            base.PostRemoved();
        }

        private void EnforceStageFiveState(Pawn p)
        {
            if (p == null || p.Dead) return;

            if (!finalWeaponDropped)
            {
                StripAllRemainingApparel(p);
                DropWeapon(p);
            }

            // Mirror the real RJW Extension restraint items at stage 5.
            // Armbinder is applied to every Arm, Legbinder to every Leg, and
            // ClosedGag to the pawn's jaw/mouth part exactly like bondage_gear_soul.on_wear.
            RDFDollSealShellUtility.ApplyRJWRestraintHediffs(p);

            SuppressViolence(p);
            SuppressViolentMentalBreaks(p);

            if (!finalizedStageFive)
            {
                finalizedStageFive = true;
                fallbackIncapacitated = !RDFDollSealShellUtility.TryConvertToPlayerSlave(p);
            }

            if (fallbackIncapacitated)
            {
                EnforceFallbackIncapacitation(p);
            }
        }

        private void EnforceFallbackIncapacitation(Pawn p)
        {
            if (p == null || p.jobs == null) return;
            JobDef def = RDFDollSealShellUtility.IncapacitatedJobDef;
            if (def == null) return;
            if (p.CurJobDef == def) return;

            Job job = JobMaker.MakeJob(def);
            job.playerForced = true;
            job.expiryInterval = -1;
            job.checkOverrideOnExpire = false;
            job.collideWithPawns = false;
            p.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
            p.jobs.posture = PawnPosture.Standing;
        }

        private static int ApparelPriority(Apparel apparel)
        {
            if (apparel == null || apparel.def == null || apparel.def.apparel == null || apparel.def.apparel.layers == null) return 0;
            int score = 0;
            for (int i = 0; i < apparel.def.apparel.layers.Count; i++)
            {
                ApparelLayerDef layer = apparel.def.apparel.layers[i];
                string name = layer == null ? string.Empty : (layer.defName ?? string.Empty);
                if (name.IndexOf("Shell", StringComparison.OrdinalIgnoreCase) >= 0) score = Math.Max(score, 500);
                else if (name.IndexOf("Overhead", StringComparison.OrdinalIgnoreCase) >= 0) score = Math.Max(score, 450);
                else if (name.IndexOf("Middle", StringComparison.OrdinalIgnoreCase) >= 0) score = Math.Max(score, 350);
                else if (name.IndexOf("OnSkin", StringComparison.OrdinalIgnoreCase) >= 0) score = Math.Max(score, 250);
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
            if (finalWeaponDropped || p == null || p.equipment == null)
            {
                finalWeaponDropped = true;
                return;
            }
            ThingWithComps weapon = p.equipment.Primary;
            if (weapon != null && p.Spawned && p.Map != null)
            {
                ThingWithComps dropped;
                p.equipment.TryDropEquipment(weapon, out dropped, p.Position, false);
            }
            finalWeaponDropped = true;
        }

        private static void SuppressViolence(Pawn p)
        {
            if (p == null) return;
            if (p.drafter != null && p.Drafted) p.drafter.Drafted = false;
            if (p.equipment != null && p.equipment.Primary != null && p.Spawned && p.Map != null)
            {
                ThingWithComps dropped;
                p.equipment.TryDropEquipment(p.equipment.Primary, out dropped, p.Position, false);
            }
            if (p.jobs != null)
            {
                JobDef cur = p.CurJobDef;
                bool combatJob = cur == JobDefOf.AttackMelee || cur == JobDefOf.AttackStatic || cur == JobDefOf.Wait_Combat;
                if (combatJob)
                {
                    p.jobs.EndCurrentJob(JobCondition.InterruptForced, true, true);
                }
            }
        }

        private static void SuppressViolentMentalBreaks(Pawn p)
        {
            if (p == null || p.MentalStateDef == null || p.MentalState == null) return;
            if (RDFDollSealShellUtility.IsViolentMentalState(p.MentalStateDef))
            {
                p.MentalState.RecoverFromState();
            }
        }
    }

    public class JobDriver_RDFDollShellIncapacitated : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            Toil hold = Toils_General.Wait(60000);
            hold.defaultCompleteMode = ToilCompleteMode.Never;
            hold.socialMode = RandomSocialMode.Off;
            hold.handlingFacing = true;
            hold.initAction = delegate
            {
                pawn.jobs.posture = PawnPosture.Standing;
                if (pawn.pather != null) pawn.pather.StopDead();
            };
            hold.tickAction = delegate
            {
                if (pawn.jobs.posture != PawnPosture.Standing) pawn.jobs.posture = PawnPosture.Standing;
                if (pawn.pather != null && pawn.pather.Moving) pawn.pather.StopDead();
            };
            yield return hold;
        }
    }

    public abstract class ThoughtWorker_DollSealStageBase : ThoughtWorker
    {
        protected abstract int MinStage { get; }
        protected virtual int MaxStageExclusive
        {
            get { return int.MaxValue; }
        }

        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            int stage = RDFDollSealShellUtility.Stage(p);
            return stage >= MinStage && stage < MaxStageExclusive;
        }
    }

    public class ThoughtWorker_DollSealArms : ThoughtWorker_DollSealStageBase
    {
        protected override int MinStage
        {
            get { return 3; }
        }
    }

    public class ThoughtWorker_DollSealLegs : ThoughtWorker_DollSealStageBase
    {
        protected override int MinStage
        {
            get { return 3; }
        }
    }

    public class ThoughtWorker_DollSealGag : ThoughtWorker_DollSealStageBase
    {
        protected override int MinStage
        {
            get { return 4; }
        }
    }

    public class ThoughtWorker_DollSealFullShell : ThoughtWorker_DollSealStageBase
    {
        protected override int MinStage
        {
            get { return 5; }
        }
    }

    public abstract class PawnRenderNode_DollSealShellBase : PawnRenderNode
    {
        protected PawnRenderNode_DollSealShellBase(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree)
        {
        }

        public override Graphic GraphicFor(Pawn pawn)
        {
            return RDFDollSealShellUtility.Recolored(SourceGraphic(pawn), Opacity(pawn));
        }

        protected abstract Graphic SourceGraphic(Pawn pawn);
        protected abstract float Opacity(Pawn pawn);
    }

    public class PawnRenderNode_DollSealShellBody : PawnRenderNode_DollSealShellBase
    {
        public PawnRenderNode_DollSealShellBody(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }
        protected override Graphic SourceGraphic(Pawn pawn) { return RDFLatexCoatingRenderUtility.BodyGraphic(pawn, tree); }
        protected override float Opacity(Pawn pawn) { return RDFDollSealShellUtility.BodyOpacity(RDFDollSealShellUtility.Stage(pawn)); }
    }

    public class PawnRenderNode_DollSealShellBodySheen : PawnRenderNode
    {
        public PawnRenderNode_DollSealShellBodySheen(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }

        public override Graphic GraphicFor(Pawn pawn)
        {
            int stage = RDFDollSealShellUtility.Stage(pawn);
            Graphic source = RDFLatexCoatingRenderUtility.BodyTypeGlossGraphic(pawn, tree, RDFDollSealShellUtility.SheenOpacity(stage));
            if (source == null) return null;
            Color c = RDFDollSealShellUtility.SeamPink;
            c.a = RDFDollSealShellUtility.SheenOpacity(stage);
            try { return source.GetColoredVersion(source.Shader, c, c); }
            catch { return source; }
        }
    }

    public class PawnRenderNode_DollSealShellHead : PawnRenderNode_DollSealShellBase
    {
        public PawnRenderNode_DollSealShellHead(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }
        protected override Graphic SourceGraphic(Pawn pawn) { return RDFLatexCoatingRenderUtility.HeadGraphic(pawn, tree); }
        protected override float Opacity(Pawn pawn) { return RDFDollSealShellUtility.HeadOpacity(RDFDollSealShellUtility.Stage(pawn)); }
    }

    public class PawnRenderNode_DollSealShellHair : PawnRenderNode_DollSealShellBase
    {
        public PawnRenderNode_DollSealShellHair(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }
        protected override Graphic SourceGraphic(Pawn pawn) { return RDFLatexCoatingRenderUtility.HairGraphic(pawn, tree); }
        protected override float Opacity(Pawn pawn) { return RDFDollSealShellUtility.HeadOpacity(RDFDollSealShellUtility.Stage(pawn)); }
    }

    public class PawnRenderNodeWorker_DollSealShellBody : PawnRenderNodeWorker
    {
        public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
        {
            return base.CanDrawNow(node, parms) && parms.pawn != null && RDFDollSealShellUtility.Stage(parms.pawn) > 0;
        }
    }

    public class PawnRenderNodeWorker_DollSealShellHead : PawnRenderNodeWorker
    {
        public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
        {
            return base.CanDrawNow(node, parms) && parms.pawn != null && RDFDollSealShellUtility.Stage(parms.pawn) >= 4;
        }
    }
}

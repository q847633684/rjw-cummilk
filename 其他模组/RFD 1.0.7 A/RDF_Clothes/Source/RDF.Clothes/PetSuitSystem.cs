using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RDF.Clothes
{
    internal static class RDFPetSuitUtility
    {
        internal const string PetSuitDefName = "RDF_PetSuit";
        internal const string ActiveHediffDefName = "RDF_PetSuitSynchronization";
        internal const string FamiliarityHediffDefName = "RDF_PetSuitFamiliarity";

        internal static bool WearingPetSuit(Pawn pawn)
        {
            if (pawn == null || pawn.apparel == null || pawn.apparel.WornApparel == null) return false;
            List<Apparel> worn = pawn.apparel.WornApparel;
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel apparel = worn[i];
                if (apparel != null && apparel.def != null && apparel.def.defName == PetSuitDefName) return true;
            }
            return false;
        }

        internal static Apparel WornPetSuit(Pawn pawn)
        {
            if (pawn == null || pawn.apparel == null || pawn.apparel.WornApparel == null) return null;
            List<Apparel> worn = pawn.apparel.WornApparel;
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel apparel = worn[i];
                if (apparel != null && apparel.def != null && apparel.def.defName == PetSuitDefName) return apparel;
            }
            return null;
        }

        internal static CompRDFPetSuitHardpoint Hardpoint(Pawn pawn)
        {
            Apparel suit = WornPetSuit(pawn);
            return suit == null ? null : suit.GetComp<CompRDFPetSuitHardpoint>();
        }

        internal static void MarkGraphicsDirty(Pawn pawn)
        {
            if (pawn != null && pawn.Drawer != null && pawn.Drawer.renderer != null)
                pawn.Drawer.renderer.SetAllGraphicsDirty();
        }

        internal static bool IsPetSuit(ThingDef def)
        {
            return def != null && def.defName == PetSuitDefName;
        }

        internal static bool IsHeadApparel(ThingDef def)
        {
            if (def == null || def.apparel == null) return false;
            if (def.apparel.layers != null)
            {
                for (int i = 0; i < def.apparel.layers.Count; i++)
                {
                    ApparelLayerDef layer = def.apparel.layers[i];
                    if (layer != null && layer.defName == "Overhead") return true;
                }
            }
            if (def.apparel.bodyPartGroups != null)
            {
                for (int i = 0; i < def.apparel.bodyPartGroups.Count; i++)
                {
                    BodyPartGroupDef group = def.apparel.bodyPartGroups[i];
                    if (group != null && (group.defName == "FullHead" || group.defName == "UpperHead")) return true;
                }
            }
            return false;
        }

        internal static HediffDef ActiveDef
        {
            get { return DefDatabase<HediffDef>.GetNamedSilentFail(ActiveHediffDefName); }
        }

        internal static HediffDef FamiliarityDef
        {
            get { return DefDatabase<HediffDef>.GetNamedSilentFail(FamiliarityHediffDefName); }
        }

        internal static Hediff GetOrCreateFamiliarity(Pawn pawn, float minimum)
        {
            if (pawn == null || pawn.health == null) return null;
            HediffDef def = FamiliarityDef;
            if (def == null) return null;
            Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(def);
            if (h == null)
            {
                h = HediffMaker.MakeHediff(def, pawn);
                h.Severity = minimum;
                pawn.health.AddHediff(h);
            }
            else if (h.Severity < minimum)
            {
                h.Severity = minimum;
            }
            return h;
        }

        internal static void EnsureState(Pawn pawn)
        {
            if (pawn == null || pawn.health == null) return;
            HediffDef activeDef = ActiveDef;
            if (activeDef == null) return;

            Hediff active = pawn.health.hediffSet.GetFirstHediffOfDef(activeDef);
            bool wearing = WearingPetSuit(pawn);

            if (wearing)
            {
                Hediff familiarity = GetOrCreateFamiliarity(pawn, active == null ? 0.001f : active.Severity);
                float remembered = familiarity == null ? 0.001f : familiarity.Severity;
                if (active == null)
                {
                    active = HediffMaker.MakeHediff(activeDef, pawn);
                    active.Severity = remembered > 0.02f ? remembered : 0.02f;
                    pawn.health.AddHediff(active);
                }
                else
                {
                    if (remembered > active.Severity) active.Severity = remembered;
                    if (familiarity != null && active.Severity > familiarity.Severity)
                        familiarity.Severity = active.Severity;
                }
            }
            else if (active != null)
            {
                GetOrCreateFamiliarity(pawn, active.Severity);
                pawn.health.RemoveHediff(active);
            }
        }

        internal static float Synchronization(Pawn pawn)
        {
            if (pawn == null || pawn.health == null) return 0f;
            HediffDef activeDef = ActiveDef;
            Hediff active = activeDef == null ? null : pawn.health.hediffSet.GetFirstHediffOfDef(activeDef);
            if (active != null) return active.Severity;
            HediffDef familiarDef = FamiliarityDef;
            Hediff familiar = familiarDef == null ? null : pawn.health.hediffSet.GetFirstHediffOfDef(familiarDef);
            return familiar == null ? 0f : familiar.Severity;
        }

        internal static int SynchronizationStage(Pawn pawn)
        {
            float s = Synchronization(pawn);
            if (s >= 0.80f) return 4;
            if (s >= 0.60f) return 3;
            if (s >= 0.40f) return 2;
            if (s >= 0.20f) return 1;
            return 0;
        }
    }

    [HarmonyPatch(typeof(Pawn_ApparelTracker), "Notify_ApparelAdded")]
    internal static class Patch_RDFPetSuit_ApparelAdded
    {
        static void Postfix(Pawn_ApparelTracker __instance, Apparel __0)
        {
            if (__0 == null || __0.def == null || !RDFPetSuitUtility.IsPetSuit(__0.def)) return;
            RDFPetSuitUtility.EnsureState(__instance.pawn);
            if (__instance.pawn != null && __instance.pawn.Drawer != null && __instance.pawn.Drawer.renderer != null)
                __instance.pawn.Drawer.renderer.SetAllGraphicsDirty();
        }
    }

    [HarmonyPatch(typeof(Pawn_ApparelTracker), "Notify_ApparelRemoved")]
    internal static class Patch_RDFPetSuit_ApparelRemoved
    {
        static void Postfix(Pawn_ApparelTracker __instance, Apparel __0)
        {
            if (__0 == null || __0.def == null || !RDFPetSuitUtility.IsPetSuit(__0.def)) return;
            RDFPetSuitUtility.EnsureState(__instance.pawn);
            if (__instance.pawn != null && __instance.pawn.Drawer != null && __instance.pawn.Drawer.renderer != null)
                __instance.pawn.Drawer.renderer.SetAllGraphicsDirty();
        }
    }

    // Some apparel-removal paths notify before the item is fully detached from the
    // tracker. Refresh again after Pawn_ApparelTracker.Remove has actually completed
    // so cached render nodes cannot retain the previous Pet Suit state.
    [HarmonyPatch(typeof(Pawn_ApparelTracker), "Remove")]
    internal static class Patch_RDFPetSuit_AfterActualRemovalRefresh
    {
        static void Prefix(Apparel ap, ref Pawn __state)
        {
            __state = (ap != null && ap.def != null && RDFPetSuitUtility.IsPetSuit(ap.def)) ? ap.Wearer : null;
        }

        static void Postfix(Apparel ap, Pawn __state)
        {
            if (__state == null) return;
            RDFPetSuitUtility.EnsureState(__state);
            RDFPetSuitUtility.MarkGraphicsDirty(__state);
        }
    }


    // Robust fallback modeled on the proven Cyber Bitch Suit implementation from Mod Basis.
    // It runs only every 250 ticks and makes sure the visible wearing Hediff exists while the
    // Pet Suit is worn. Familiarity is kept permanently as a hidden Hediff and never decays.
    public class MapComponent_RDFPetSuitAdaptation : MapComponent
    {
        // Retained for save/runtime compatibility. TPS pass 2 dispatches the
        // original 250-tick work through MapComponent_RDFBreathControl so the
        // Clothes systems share one map-pawn scan.
        public MapComponent_RDFPetSuitAdaptation(Map map) : base(map) { }

        public override void MapComponentTick() { }

        internal static void ProcessPawn(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null || pawn.apparel == null) return;
            RDFPetSuitUtility.EnsureState(pawn);
        }
    }

    // Optional Dead Man's Switch dorsal hardpoint core.
    // Deliberately contains no compile-time reference to DMS/Fortified assemblies.
    // DMS weapon classification is read from the loaded HeavyEquippableExtension by reflection.
    internal static class RDFPetSuitDMSUtility
    {
        internal const string DMSPackageId = "Aoba.DeadManSwitch.Core";
        internal const string HeavyExtensionType = "Fortified.HeavyEquippableExtension";

        internal static bool DMSActive
        {
            get { return ModsConfig.IsActive(DMSPackageId); }
        }

        internal static bool TryGetWeaponClass(ThingDef def, out string className, out int requiredStage)
        {
            className = null;
            requiredStage = -1;
            if (!DMSActive || def == null || def.modExtensions == null) return false;

            for (int i = 0; i < def.modExtensions.Count; i++)
            {
                DefModExtension extension = def.modExtensions[i];
                if (extension == null) continue;
                Type type = extension.GetType();
                if (type == null || type.FullName != HeavyExtensionType) continue;

                object value = null;
                FieldInfo field = type.GetField("EquippableDef", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (field != null) value = field.GetValue(extension);
                if (value == null)
                {
                    PropertyInfo property = type.GetProperty("EquippableDef", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (property != null && property.GetIndexParameters().Length == 0) value = property.GetValue(extension, null);
                }

                className = DefNameFromUnknown(value);
                requiredStage = RequiredStageForClass(className);
                return requiredStage >= 0;
            }
            return false;
        }

        private static string DefNameFromUnknown(object value)
        {
            if (value == null) return null;
            Def def = value as Def;
            if (def != null) return def.defName;
            string str = value as string;
            if (!string.IsNullOrEmpty(str)) return str;

            Type type = value.GetType();
            FieldInfo field = type.GetField("defName", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null)
            {
                object result = field.GetValue(value);
                if (result != null) return result.ToString();
            }
            PropertyInfo property = type.GetProperty("defName", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (property != null && property.GetIndexParameters().Length == 0)
            {
                object result = property.GetValue(value, null);
                if (result != null) return result.ToString();
            }
            return value.ToString();
        }

        internal static int RequiredStageForClass(string className)
        {
            if (string.IsNullOrEmpty(className)) return -1;
            switch (className)
            {
                case "AverageHumanCanUse":
                case "LightAutomatroid":
                case "StandardAutomatroid":
                    return 2;
                case "BulkyAutomatroid":
                case "TransHeavyAutomatroid":
                    return 3;
                case "HeavyAutomatroid":
                case "UltraHeavyAutomatroid":
                case "MountedWeapon":
                    return 4;
                default:
                    return -1;
            }
        }

        internal static string StageLabel(int stage)
        {
            if (stage >= 4) return "Full Integration";
            if (stage == 3) return "Synchronized";
            if (stage == 2) return "Adapted";
            if (stage == 1) return "Learning";
            return "Unfamiliar";
        }
    }

    public class CompProperties_RDFPetSuitHardpoint : CompProperties
    {
        public CompProperties_RDFPetSuitHardpoint()
        {
            compClass = typeof(CompRDFPetSuitHardpoint);
        }
    }

    public class CompRDFPetSuitHardpoint : ThingComp, IThingHolder
    {
        private ThingOwner<Thing> innerContainer;
        private bool autoFire = true;
        private int nextAutoFireCheckTick = 0;
        private int turretCooldownTicks = 0;
        private int turretWarmupTicks = 0;
        private int turretBurstShotsLeft = 0;
        private int turretTicksToNextBurstShot = 0;
        private Thing turretTarget = null;

        private ThingOwner<Thing> InnerContainer
        {
            get
            {
                if (innerContainer == null)
                    innerContainer = new ThingOwner<Thing>(this, LookMode.Deep, removeContentsIfDestroyed: false);
                return innerContainer;
            }
        }

        public ThingWithComps MountedWeapon
        {
            get
            {
                if (InnerContainer.InnerListForReading.Count == 0) return null;
                return InnerContainer.InnerListForReading[0] as ThingWithComps;
            }
        }

        public bool AutoFire
        {
            get { return autoFire; }
            set { autoFire = value; }
        }

        private static readonly BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static FieldInfo cachedVerbCasterField;
        private static FieldInfo cachedVerbCurrentTargetField;
        private static PropertyInfo cachedVerbCurrentTargetProperty;
        private static Type cachedTryCastShotVerbType;
        private static MethodInfo cachedTryCastShotMethod;
        private static Type cachedAttackTargetCacheType;
        private static MethodInfo cachedAttackTargetsMethod;

        private static object ReadMember(object instance, string memberName)
        {
            if (instance == null || string.IsNullOrEmpty(memberName)) return null;
            Type type = instance.GetType();
            FieldInfo field = type.GetField(memberName, InstanceFlags);
            if (field != null) return field.GetValue(instance);
            PropertyInfo property = type.GetProperty(memberName, InstanceFlags);
            if (property != null && property.GetIndexParameters().Length == 0)
                return property.GetValue(instance, null);
            return null;
        }

        private static float ReadFloatMember(object instance, string memberName, float fallback)
        {
            object value = ReadMember(instance, memberName);
            if (value == null) return fallback;
            try { return Convert.ToSingle(value); }
            catch { return fallback; }
        }

        private Verb MountedPrimaryVerb()
        {
            ThingWithComps weapon = MountedWeapon;
            if (weapon == null) return null;
            CompEquippable equippable = weapon.GetComp<CompEquippable>();
            return equippable == null ? null : equippable.PrimaryVerb;
        }

        private static int AutoFireIntervalForStage(int stage)
        {
            if (stage >= 4) return 30;
            if (stage == 3) return 45;
            return 60;
        }

        private static float AutoFireRangeFactorForStage(int stage)
        {
            if (stage >= 4) return 1.00f;
            if (stage == 3) return 0.90f;
            return 0.75f;
        }

        private static void AssignVerbCaster(Verb verb, Pawn pawn)
        {
            if (verb == null || pawn == null) return;
            if (cachedVerbCasterField == null)
                cachedVerbCasterField = typeof(Verb).GetField("caster", InstanceFlags);
            if (cachedVerbCasterField != null && cachedVerbCasterField.FieldType.IsAssignableFrom(pawn.GetType()))
                cachedVerbCasterField.SetValue(verb, pawn);
        }

        private static object MakeLocalTarget(Thing target)
        {
            if (target == null) return null;
            try { return Activator.CreateInstance(typeof(LocalTargetInfo), new object[] { target }); }
            catch { return null; }
        }

        private static bool AssignVerbTarget(Verb verb, Thing target)
        {
            if (verb == null || target == null) return false;
            object localTarget = MakeLocalTarget(target);
            if (localTarget == null) return false;

            if (cachedVerbCurrentTargetField == null)
            {
                Type type = verb.GetType();
                while (type != null && cachedVerbCurrentTargetField == null)
                {
                    cachedVerbCurrentTargetField = type.GetField("currentTarget", InstanceFlags | BindingFlags.DeclaredOnly);
                    type = type.BaseType;
                }
            }
            if (cachedVerbCurrentTargetField != null && cachedVerbCurrentTargetField.FieldType == typeof(LocalTargetInfo))
            {
                cachedVerbCurrentTargetField.SetValue(verb, localTarget);
                return true;
            }

            if (cachedVerbCurrentTargetProperty == null)
            {
                Type type = verb.GetType();
                while (type != null && cachedVerbCurrentTargetProperty == null)
                {
                    PropertyInfo property = type.GetProperty("CurrentTarget", InstanceFlags | BindingFlags.DeclaredOnly);
                    if (property != null && property.PropertyType == typeof(LocalTargetInfo) && property.GetSetMethod(true) != null)
                        cachedVerbCurrentTargetProperty = property;
                    type = type.BaseType;
                }
            }
            if (cachedVerbCurrentTargetProperty != null)
            {
                cachedVerbCurrentTargetProperty.SetValue(verb, localTarget, null);
                return true;
            }
            return false;
        }

        private static MethodInfo TryCastShotMethodFor(Verb verb)
        {
            if (verb == null) return null;
            Type verbType = verb.GetType();
            if (cachedTryCastShotVerbType == verbType) return cachedTryCastShotMethod;

            cachedTryCastShotVerbType = verbType;
            cachedTryCastShotMethod = null;
            Type type = verbType;
            while (type != null && cachedTryCastShotMethod == null)
            {
                cachedTryCastShotMethod = type.GetMethod("TryCastShot", InstanceFlags | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
                type = type.BaseType;
            }
            return cachedTryCastShotMethod;
        }

        // Turret-style shot path: deliberately bypasses Pawn stance/job warmup. DMS mobile
        // turrets do the same conceptual job through Fortified.CompMultipleTurretGun.
        // RDF keeps the real stored weapon instance, so we drive its actual Verb shot method
        // directly and manage warmup/burst/cooldown in this hardpoint controller.
        private static bool TryFireTurretShot(Verb verb, Pawn pawn, Thing target)
        {
            if (verb == null || pawn == null || target == null) return false;
            AssignVerbCaster(verb, pawn);
            if (!AssignVerbTarget(verb, target)) return false;

            MethodInfo method = TryCastShotMethodFor(verb);
            if (method == null) return false;
            try
            {
                object result = method.Invoke(verb, null);
                if (method.ReturnType == typeof(bool)) return result is bool && (bool)result;
                return true;
            }
            catch (TargetInvocationException)
            {
                return false;
            }
            catch
            {
                return false;
            }
        }

        private static int ReadIntMember(object instance, string memberName, int fallback)
        {
            object value = ReadMember(instance, memberName);
            if (value == null) return fallback;
            try { return Convert.ToInt32(value); }
            catch { return fallback; }
        }

        private static int WarmupTicksFor(Verb verb)
        {
            object verbProps = ReadMember(verb, "verbProps");
            float seconds = ReadFloatMember(verbProps, "warmupTime", 0f);
            if (seconds <= 0f) return 0;
            return Math.Max(1, (int)Math.Round(seconds * 60f));
        }

        private static int BurstShotCountFor(Verb verb)
        {
            object verbProps = ReadMember(verb, "verbProps");
            return Math.Max(1, ReadIntMember(verbProps, "burstShotCount", 1));
        }

        private static int TicksBetweenBurstShotsFor(Verb verb)
        {
            object verbProps = ReadMember(verb, "verbProps");
            return Math.Max(1, ReadIntMember(verbProps, "ticksBetweenBurstShots", 10));
        }

        private int CooldownTicksForMountedWeapon()
        {
            ThingWithComps weapon = MountedWeapon;
            if (weapon == null) return 30;
            try
            {
                float seconds = weapon.GetStatValue(StatDefOf.RangedWeapon_Cooldown);
                return Math.Max(1, (int)Math.Round(seconds * 60f));
            }
            catch
            {
                return 30;
            }
        }

        private void ResetTurretCycle(bool keepCooldown)
        {
            turretTarget = null;
            turretWarmupTicks = 0;
            turretBurstShotsLeft = 0;
            turretTicksToNextBurstShot = 0;
            if (!keepCooldown) turretCooldownTicks = 0;
        }

        private static List<Thing> PotentialAttackTargets(Pawn shooter)
        {
            List<Thing> result = new List<Thing>();
            if (shooter == null || shooter.Map == null) return result;

            // Prefer RimWorld's own attack-target cache so we do not perform a map-wide
            // Thing scan. Reflection keeps the DMS bridge compile-time optional and
            // tolerates small API shape changes between 1.6 builds.
            try
            {
                object cache = ReadMember(shooter.Map, "attackTargetsCache");
                if (cache != null)
                {
                    Type cacheType = cache.GetType();
                    if (cachedAttackTargetCacheType != cacheType)
                    {
                        cachedAttackTargetCacheType = cacheType;
                        cachedAttackTargetsMethod = null;
                        MethodInfo[] methods = cacheType.GetMethods(InstanceFlags);
                        for (int i = 0; i < methods.Length; i++)
                        {
                            MethodInfo method = methods[i];
                            if (method == null || method.Name != "GetPotentialTargetsFor") continue;
                            ParameterInfo[] parameters = method.GetParameters();
                            if (parameters.Length == 1 && parameters[0].ParameterType.IsInstanceOfType(shooter))
                            {
                                cachedAttackTargetsMethod = method;
                                break;
                            }
                        }
                    }

                    if (cachedAttackTargetsMethod != null)
                    {
                        object raw = cachedAttackTargetsMethod.Invoke(cache, new object[] { shooter });
                        System.Collections.IEnumerable enumerable = raw as System.Collections.IEnumerable;
                        if (enumerable != null)
                        {
                            foreach (object entry in enumerable)
                            {
                                Thing thing = entry as Thing;
                                if (thing == null) thing = ReadMember(entry, "Thing") as Thing;
                                if (thing != null && !result.Contains(thing)) result.Add(thing);
                            }
                            if (result.Count > 0) return result;
                        }
                    }
                }
            }
            catch
            {
                // Fall through to the cheap pawn-only compatibility fallback below.
            }

            var pawns = shooter.Map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
                if (pawns[i] != null) result.Add(pawns[i]);
            return result;
        }

        private static Thing BestHostileTarget(Pawn shooter, Verb verb, int stage)
        {
            if (shooter == null || shooter.Map == null || verb == null) return null;

            object verbProps = ReadMember(verb, "verbProps");
            float fullRange = ReadFloatMember(verbProps, "range", 30f);
            float minRange = ReadFloatMember(verbProps, "minRange", 0f);
            if (fullRange <= 1.5f) return null;

            float maxRange = fullRange * AutoFireRangeFactorForStage(stage);
            float maxRangeSq = maxRange * maxRange;
            float minRangeSq = minRange * minRange;
            Thing best = null;
            float bestDistanceSq = float.MaxValue;

            List<Thing> targets = PotentialAttackTargets(shooter);
            for (int i = 0; i < targets.Count; i++)
            {
                Thing candidate = targets[i];
                if (candidate == null || candidate == shooter || candidate.Destroyed || !candidate.Spawned) continue;
                Pawn candidatePawn = candidate as Pawn;
                if (candidatePawn != null && (candidatePawn.Dead || candidatePawn.Downed)) continue;
                if (!candidate.HostileTo(shooter)) continue;
                if (candidate.Position.Fogged(shooter.Map)) continue;

                float dx = candidate.Position.x - shooter.Position.x;
                float dz = candidate.Position.z - shooter.Position.z;
                float distanceSq = dx * dx + dz * dz;
                if (distanceSq < minRangeSq || distanceSq > maxRangeSq || distanceSq >= bestDistanceSq) continue;
                if (!GenSight.LineOfSight(shooter.Position, candidate.Position, shooter.Map)) continue;

                best = candidate;
                bestDistanceSq = distanceSq;
            }
            return best;
        }

        private static bool TargetStillValid(Pawn shooter, Verb verb, Thing candidate, int stage)
        {
            if (shooter == null || shooter.Map == null || verb == null || candidate == null) return false;
            if (candidate == shooter || candidate.Destroyed || !candidate.Spawned || candidate.Map != shooter.Map) return false;
            Pawn candidatePawn = candidate as Pawn;
            if (candidatePawn != null && (candidatePawn.Dead || candidatePawn.Downed)) return false;
            if (!candidate.HostileTo(shooter)) return false;
            if (candidate.Position.Fogged(shooter.Map)) return false;

            object verbProps = ReadMember(verb, "verbProps");
            float fullRange = ReadFloatMember(verbProps, "range", 30f);
            float minRange = ReadFloatMember(verbProps, "minRange", 0f);
            float maxRange = fullRange * AutoFireRangeFactorForStage(stage);
            float dx = candidate.Position.x - shooter.Position.x;
            float dz = candidate.Position.z - shooter.Position.z;
            float distanceSq = dx * dx + dz * dz;
            if (distanceSq < minRange * minRange || distanceSq > maxRange * maxRange) return false;
            if (!GenSight.LineOfSight(shooter.Position, candidate.Position, shooter.Map)) return false;
            return true;
        }

        internal void AutoFireTick(Pawn pawn)
        {
            if (!RDFPetSuitDMSUtility.DMSActive || pawn == null || pawn.Dead || pawn.Downed || !pawn.Spawned || pawn.Map == null)
            {
                ResetTurretCycle(false);
                return;
            }
            if (MountedWeapon == null)
            {
                ResetTurretCycle(false);
                return;
            }

            Verb verb = MountedPrimaryVerb();
            if (verb == null)
            {
                ResetTurretCycle(false);
                return;
            }

            int stage = RDFPetSuitUtility.SynchronizationStage(pawn);
            if (!autoFire || stage < 2)
            {
                ResetTurretCycle(false);
                return;
            }

            // Unlike the previous TryStartCastOn implementation this controller never puts
            // the pawn into Stance_Warmup and therefore cannot be cancelled by the pawn's
            // current job, draft state or movement stance. It behaves like a mobile turret.
            if (turretCooldownTicks > 0)
            {
                turretCooldownTicks--;
                return;
            }

            if (turretBurstShotsLeft > 0)
            {
                if (!TargetStillValid(pawn, verb, turretTarget, stage))
                {
                    ResetTurretCycle(false);
                    return;
                }

                if (turretTicksToNextBurstShot > 0)
                {
                    turretTicksToNextBurstShot--;
                    return;
                }

                bool fired = TryFireTurretShot(verb, pawn, turretTarget);
                if (!fired)
                {
                    ResetTurretCycle(false);
                    turretCooldownTicks = 15;
                    return;
                }

                turretBurstShotsLeft--;
                if (turretBurstShotsLeft > 0)
                    turretTicksToNextBurstShot = TicksBetweenBurstShotsFor(verb);
                else
                {
                    turretTarget = null;
                    turretCooldownTicks = CooldownTicksForMountedWeapon();
                }
                return;
            }

            if (turretWarmupTicks > 0)
            {
                if (!TargetStillValid(pawn, verb, turretTarget, stage))
                {
                    ResetTurretCycle(false);
                    return;
                }
                turretWarmupTicks--;
                if (turretWarmupTicks > 0) return;
                turretBurstShotsLeft = BurstShotCountFor(verb);
                turretTicksToNextBurstShot = 0;
                return;
            }

            int now = Find.TickManager.TicksGame;
            if (now < nextAutoFireCheckTick) return;
            nextAutoFireCheckTick = now + AutoFireIntervalForStage(stage) + (pawn.thingIDNumber % 7);

            Thing target = BestHostileTarget(pawn, verb, stage);
            if (target == null) return;
            turretTarget = target;
            turretWarmupTicks = WarmupTicksFor(verb);
            if (turretWarmupTicks <= 0)
            {
                turretBurstShotsLeft = BurstShotCountFor(verb);
                turretTicksToNextBurstShot = 0;
            }
        }

        public bool CanMount(Pawn pawn, ThingWithComps weapon, out string reason)
        {
            reason = null;
            if (!RDFPetSuitDMSUtility.DMSActive)
            {
                reason = "Dead Man's Switch is not active.";
                return false;
            }
            if (pawn == null || weapon == null || weapon.def == null)
            {
                reason = "No DMS weapon selected.";
                return false;
            }
            if (MountedWeapon != null)
            {
                reason = "The flank hardpoint already contains a weapon.";
                return false;
            }

            string className;
            int requiredStage;
            if (!RDFPetSuitDMSUtility.TryGetWeaponClass(weapon.def, out className, out requiredStage))
            {
                reason = "The selected weapon has no supported DMS hardpoint class.";
                return false;
            }

            int currentStage = RDFPetSuitUtility.SynchronizationStage(pawn);
            if (currentStage < requiredStage)
            {
                reason = "Requires RDF Pet Suit synchronization stage: " + RDFPetSuitDMSUtility.StageLabel(requiredStage) + ".";
                return false;
            }
            return true;
        }

        private const int GroundMountRadius = 6;

        private bool IsInInventory(Pawn pawn, ThingWithComps weapon)
        {
            if (pawn == null || pawn.inventory == null || weapon == null) return false;
            List<Thing> items = pawn.inventory.innerContainer.InnerListForReading;
            for (int i = 0; i < items.Count; i++)
                if (items[i] == weapon) return true;
            return false;
        }

        private List<ThingWithComps> MountCandidates(Pawn pawn)
        {
            List<ThingWithComps> result = new List<ThingWithComps>();
            if (pawn == null) return result;

            ThingWithComps primary = pawn.equipment == null ? null : pawn.equipment.Primary;
            if (primary != null)
            {
                string primaryClass;
                int primaryStage;
                if (RDFPetSuitDMSUtility.TryGetWeaponClass(primary.def, out primaryClass, out primaryStage))
                    result.Add(primary);
            }

            if (pawn.inventory != null)
            {
                List<Thing> items = pawn.inventory.innerContainer.InnerListForReading;
                for (int i = 0; i < items.Count; i++)
                {
                    ThingWithComps weapon = items[i] as ThingWithComps;
                    if (weapon == null || result.Contains(weapon)) continue;
                    string className;
                    int requiredStage;
                    if (RDFPetSuitDMSUtility.TryGetWeaponClass(weapon.def, out className, out requiredStage))
                        result.Add(weapon);
                }
            }

            if (pawn.Spawned && pawn.Map != null)
            {
                int r = GroundMountRadius;
                int r2 = r * r;
                for (int dx = -r; dx <= r; dx++)
                {
                    for (int dz = -r; dz <= r; dz++)
                    {
                        if (dx * dx + dz * dz > r2) continue;
                        IntVec3 cell = new IntVec3(pawn.Position.x + dx, pawn.Position.y, pawn.Position.z + dz);
                        if (!cell.InBounds(pawn.Map)) continue;
                        List<Thing> things = cell.GetThingList(pawn.Map);
                        for (int i = 0; i < things.Count; i++)
                        {
                            ThingWithComps weapon = things[i] as ThingWithComps;
                            if (weapon == null || result.Contains(weapon)) continue;
                            string className;
                            int requiredStage;
                            if (RDFPetSuitDMSUtility.TryGetWeaponClass(weapon.def, out className, out requiredStage))
                                result.Add(weapon);
                        }
                    }
                }
            }
            return result;
        }

        public bool TryMountWeapon(Pawn pawn, ThingWithComps weapon)
        {
            string reason;
            if (!CanMount(pawn, weapon, out reason)) return false;

            bool fromEquipment = pawn != null && pawn.equipment != null && pawn.equipment.Primary == weapon;
            bool fromInventory = IsInInventory(pawn, weapon);
            bool fromGround = weapon.Spawned;
            Map oldMap = fromGround ? weapon.Map : null;
            IntVec3 oldPos = fromGround ? weapon.Position : IntVec3.Invalid;

            if (fromEquipment)
                pawn.equipment.Remove(weapon);
            else if (fromInventory)
                pawn.inventory.innerContainer.Remove(weapon);
            else if (fromGround)
                weapon.DeSpawn();
            else
                return false;

            if (!InnerContainer.TryAdd(weapon, false))
            {
                if (fromEquipment && pawn != null && pawn.equipment != null)
                    pawn.equipment.AddEquipment(weapon);
                else if (fromInventory && pawn != null && pawn.inventory != null)
                    pawn.inventory.innerContainer.TryAdd(weapon, false);
                else if (fromGround && oldMap != null)
                    GenSpawn.Spawn(weapon, oldPos, oldMap);
                return false;
            }

            RDFPetSuitUtility.MarkGraphicsDirty(pawn);
            return true;
        }

        public bool TryMountEquippedWeapon(Pawn pawn)
        {
            if (pawn == null || pawn.equipment == null) return false;
            return TryMountWeapon(pawn, pawn.equipment.Primary);
        }

        private void OpenMountMenu(Pawn pawn)
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            List<ThingWithComps> candidates = MountCandidates(pawn);

            for (int i = 0; i < candidates.Count; i++)
            {
                ThingWithComps localWeapon = candidates[i];
                string className;
                int requiredStage;
                RDFPetSuitDMSUtility.TryGetWeaponClass(localWeapon.def, out className, out requiredStage);

                string source = "ground";
                if (pawn != null && pawn.equipment != null && pawn.equipment.Primary == localWeapon) source = "hands";
                else if (IsInInventory(pawn, localWeapon)) source = "inventory";

                string reason;
                bool allowed = CanMount(pawn, localWeapon, out reason);
                string label = localWeapon.LabelCap + " [" + className + "] - " + source;
                if (!allowed) label += " (" + reason + ")";

                Action action = allowed ? (Action)delegate
                {
                    if (!TryMountWeapon(pawn, localWeapon))
                        Messages.Message("Could not mount " + localWeapon.LabelCap + " to the Pet Suit flank hardpoint.", MessageTypeDefOf.RejectInput, false);
                } : null;
                options.Add(new FloatMenuOption(label, action));
            }

            if (options.Count == 0)
                options.Add(new FloatMenuOption("No DMS hardpoint weapon in hands, inventory, or within " + GroundMountRadius + " cells.", null));

            Find.WindowStack.Add(new FloatMenu(options));
        }

        public bool TryUnmountWeapon(Pawn pawn)
        {
            ThingWithComps weapon = MountedWeapon;
            if (weapon == null) return false;

            InnerContainer.Remove(weapon);
            if (pawn != null && pawn.equipment != null && pawn.equipment.Primary == null)
            {
                pawn.equipment.AddEquipment(weapon);
                RDFPetSuitUtility.MarkGraphicsDirty(pawn);
                return true;
            }
            if (pawn != null && pawn.inventory != null && pawn.inventory.innerContainer.TryAdd(weapon, false))
            {
                RDFPetSuitUtility.MarkGraphicsDirty(pawn);
                return true;
            }
            if (pawn != null && pawn.Spawned && GenPlace.TryPlaceThing(weapon, pawn.Position, pawn.Map, ThingPlaceMode.Near))
            {
                RDFPetSuitUtility.MarkGraphicsDirty(pawn);
                return true;
            }

            // Never lose the real weapon if no valid destination exists.
            InnerContainer.TryAdd(weapon, false);
            return false;
        }

        internal IEnumerable<Gizmo> PawnGizmos(Pawn pawn)
        {
            if (!RDFPetSuitDMSUtility.DMSActive || pawn == null) yield break;

            ThingWithComps mounted = MountedWeapon;
            if (mounted == null)
            {
                Command_Action mount = new Command_Action();
                mount.defaultLabel = "Mount weapon on RDF Pet Suit flank hardpoint";
                mount.defaultDesc = "Select a compatible Dead Man's Switch weapon from the pawn's hands, inventory, or directly from the ground within 6 cells. Ground mounting bypasses normal hand-equipment body-size and carry-weight restrictions; Pet Suit adaptation/class restrictions still apply.";
                mount.action = delegate { OpenMountMenu(pawn); };
                yield return mount;
            }
            else
            {
                Command_Action unmount = new Command_Action();
                unmount.defaultLabel = "Remove RDF Pet Suit flank weapon";
                unmount.defaultDesc = "Remove " + mounted.LabelCap + " from the Pet Suit flank hardpoint. It returns to the hands if free, otherwise to inventory or the ground.";
                unmount.action = delegate { TryUnmountWeapon(pawn); };
                yield return unmount;

                Command_Toggle auto = new Command_Toggle();
                auto.defaultLabel = "RDF Pet Suit flank weapon: Fire at will";
                auto.defaultDesc = "Toggle the Pet Suit flank weapon between Fire at will and Hold fire. The control is available whether the pawn is drafted or undrafted. Auto-fire unlocks at Adapted synchronization and uses an independent mobile-turret firing cycle, so pawn jobs and stances do not cancel the shot.";
                auto.icon = TexCommand.Attack;
                auto.isActive = delegate { return AutoFire; };
                auto.toggleAction = delegate { AutoFire = !AutoFire; ResetTurretCycle(false); };
                yield return auto;
            }
        }

        public override string CompInspectStringExtra()
        {
            ThingWithComps mounted = MountedWeapon;
            if (mounted == null) return null;
            string className;
            int requiredStage;
            RDFPetSuitDMSUtility.TryGetWeaponClass(mounted.def, out className, out requiredStage);
            return "RDF Pet Suit flank hardpoint: " + mounted.LabelCap + (string.IsNullOrEmpty(className) ? string.Empty : " [" + className + "]") + "\nFlank hardpoint auto-fire: " + (AutoFire ? "Fire at will" : "Hold fire");
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref autoFire, "rdfDorsalAutoFire", true);
            Scribe_Deep.Look(ref innerContainer, "rdfDorsalWeaponContainer", this);
            if (innerContainer == null)
                innerContainer = new ThingOwner<Thing>(this, LookMode.Deep, removeContentsIfDestroyed: false);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (innerContainer.removeContentsIfDestroyed) innerContainer.removeContentsIfDestroyed = false;
                ResetTurretCycle(false);
            }
        }

        public void GetChildHolders(List<IThingHolder> outChildren)
        {
            ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());
        }

        public ThingOwner GetDirectlyHeldThings()
        {
            return InnerContainer;
        }
    }


    public class HediffCompProperties_RDFPetSuitAutoFire : HediffCompProperties
    {
        public HediffCompProperties_RDFPetSuitAutoFire()
        {
            compClass = typeof(HediffComp_RDFPetSuitAutoFire);
        }
    }

    public class HediffComp_RDFPetSuitAutoFire : HediffComp
    {
        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);
            Pawn pawn = Pawn;
            if (pawn == null) return;
            CompRDFPetSuitHardpoint hardpoint = RDFPetSuitUtility.Hardpoint(pawn);
            if (hardpoint != null) hardpoint.AutoFireTick(pawn);
        }
    }

    [StaticConstructorOnStartup]

    internal static class RDFPetSuitRenderUtility
    {
        private static Graphic invisibleGraphic;
        private static readonly Dictionary<string, Graphic> normalizedWeaponGraphics = new Dictionary<string, Graphic>();

        internal static Graphic InvisibleGraphic
        {
            get
            {
                if (invisibleGraphic == null)
                {
                    invisibleGraphic = GraphicDatabase.Get<Graphic_Single>(
                        "RDF/Internal/Transparent",
                        ShaderDatabase.Cutout,
                        new UnityEngine.Vector2(1f, 1f),
                        UnityEngine.Color.white);
                }
                return invisibleGraphic;
            }
        }

        internal static float VisualSizeForClass(string className)
        {
            switch (className)
            {
                case "AverageHumanCanUse": return 0.72f;
                case "LightAutomatroid": return 0.82f;
                case "StandardAutomatroid": return 0.92f;
                case "BulkyAutomatroid": return 1.04f;
                case "TransHeavyAutomatroid": return 1.12f;
                case "HeavyAutomatroid": return 1.18f;
                case "UltraHeavyAutomatroid": return 1.24f;
                case "MountedWeapon": return 1.24f;
                default: return 0.92f;
            }
        }

        internal static Graphic NormalizedWeaponGraphic(ThingWithComps weapon)
        {
            if (weapon == null || weapon.def == null || weapon.def.graphicData == null || string.IsNullOrEmpty(weapon.def.graphicData.texPath))
                return weapon == null ? InvisibleGraphic : (weapon.Graphic ?? InvisibleGraphic);

            string className;
            int requiredStage;
            RDFPetSuitDMSUtility.TryGetWeaponClass(weapon.def, out className, out requiredStage);
            float size = VisualSizeForClass(className);
            string key = weapon.def.defName + "|" + size.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            Graphic cached;
            if (normalizedWeaponGraphics.TryGetValue(key, out cached)) return cached;

            // DMS hand/mech weapons in the inspected 1.6 definitions use a single square texture canvas.
            // We keep the original texture and only normalize visual draw size; the actual Thing/Verb/stats stay untouched.
            Graphic graphic = GraphicDatabase.Get<Graphic_Single>(
                weapon.def.graphicData.texPath,
                ShaderDatabase.Cutout,
                new UnityEngine.Vector2(size, size),
                UnityEngine.Color.white);
            normalizedWeaponGraphics[key] = graphic;
            return graphic;
        }
    }

    // Local render nodes injected only by the Pet Suit synchronization Hediff.
    // They never patch the global Humanlike render tree. Both nodes become
    // invisible when DMS is absent or no weapon is mounted.
    public class PawnRenderNode_RDFPetSuitDorsalMount : PawnRenderNode
    {
        public PawnRenderNode_RDFPetSuitDorsalMount(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }

        public override Graphic GraphicFor(Pawn pawn)
        {
            CompRDFPetSuitHardpoint hardpoint = RDFPetSuitUtility.Hardpoint(pawn);
            if (!RDFPetSuitDMSUtility.DMSActive || hardpoint == null || hardpoint.MountedWeapon == null)
                return base.primaryGraphic = RDFPetSuitRenderUtility.InvisibleGraphic;
            return base.GraphicFor(pawn);
        }

        protected override IEnumerable<Graphic> GraphicsFor(Pawn pawn)
        {
            Graphic graphic = GraphicFor(pawn);
            yield return graphic;
            yield return graphic;
        }
    }

    public class PawnRenderNode_RDFPetSuitDorsalWeapon : PawnRenderNode
    {
        public PawnRenderNode_RDFPetSuitDorsalWeapon(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }

        public override Graphic GraphicFor(Pawn pawn)
        {
            CompRDFPetSuitHardpoint hardpoint = RDFPetSuitUtility.Hardpoint(pawn);
            ThingWithComps weapon = hardpoint == null ? null : hardpoint.MountedWeapon;
            if (!RDFPetSuitDMSUtility.DMSActive || weapon == null)
                return base.primaryGraphic = RDFPetSuitRenderUtility.InvisibleGraphic;

            Graphic graphic = RDFPetSuitRenderUtility.NormalizedWeaponGraphic(weapon);
            return base.primaryGraphic = graphic ?? RDFPetSuitRenderUtility.InvisibleGraphic;
        }

        protected override IEnumerable<Graphic> GraphicsFor(Pawn pawn)
        {
            Graphic graphic = GraphicFor(pawn);
            yield return graphic;
            yield return graphic;
        }
    }

    [HarmonyPatch(typeof(Pawn), "GetGizmos")]
    internal static class Patch_RDFPetSuit_DorsalHardpointGizmos
    {
        [HarmonyPriority(Priority.Last)]
        static void Postfix(Pawn __instance, ref IEnumerable<Gizmo> __result)
        {
            __result = Append(__result, __instance);
        }

        private static IEnumerable<Gizmo> Append(IEnumerable<Gizmo> original, Pawn pawn)
        {
            if (original != null)
            {
                foreach (Gizmo gizmo in original) yield return gizmo;
            }

            CompRDFPetSuitHardpoint hardpoint = RDFPetSuitUtility.Hardpoint(pawn);
            if (hardpoint == null) yield break;
            foreach (Gizmo gizmo in hardpoint.PawnGizmos(pawn)) yield return gizmo;
        }
    }

    // The Pet Suit is one sealed, integrated full-body apparel item. Keep its XML
    // render layer as Shell so RimWorld continues to resolve the body graphic through
    // the normal body-apparel path. Do NOT add Overhead/EyeCover/Belt to its layer
    // list just to create slot conflicts: LastLayer participates in apparel rendering.
    // Instead make the Pet Suit gameplay-exclusive here. This blocks every other
    // apparel item (body clothing, headgear, eye covers, utility gear and RDF devices)
    // while leaving the Pet Suit's proven render path untouched.
    [HarmonyPatch(typeof(ApparelUtility), "CanWearTogether")]
    internal static class Patch_RDFPetSuit_BlocksAllOtherApparel
    {
        static void Postfix(ThingDef __0, ThingDef __1, ref bool __result)
        {
            if (!__result || __0 == null || __1 == null) return;

            bool firstPetSuit = RDFPetSuitUtility.IsPetSuit(__0);
            bool secondPetSuit = RDFPetSuitUtility.IsPetSuit(__1);
            if (firstPetSuit == secondPetSuit) return;

            ThingDef other = firstPetSuit ? __1 : __0;
            if (other.apparel != null) __result = false;
        }
    }

    // v1.0.4 Pet Suit render compatibility:
    // Do NOT make the pawn body graphic transparent merely because the Pet Suit is
    // equipped. Baths, beds and animation mods commonly keep apparel equipped but
    // temporarily render the pawn with clothes disabled. If the body graphic is
    // forced transparent at GraphicFor level, those render passes produce a
    // head-only pawn. The Pet Suit is now exclusive with all other apparel, so its
    // opaque full-body worn texture can safely cover the normal pawn body during
    // ordinary rendering. When another system hides clothes, the normal body is
    // therefore available automatically.

    // v0.3ab: the Pet Suit visually replaces all other worn clothing, but does not
    // unequip or disable it. This removes underlying pants/underlayers without
    // touching their gameplay stats. We patch only apparel-node graphics and keep
    // the Pet Suit's own apparel node intact.
    [HarmonyPatch(typeof(PawnRenderNode_Apparel), "GraphicsFor")]
    internal static class Patch_RDFPetSuit_HideOtherApparelGraphics
    {
        private static readonly FieldInfo SourceApparelField = ResolveSourceApparelField();

        private static FieldInfo ResolveSourceApparelField()
        {
            Type type = typeof(PawnRenderNode_Apparel);
            while (type != null)
            {
                FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                for (int i = 0; i < fields.Length; i++)
                {
                    if (typeof(Apparel).IsAssignableFrom(fields[i].FieldType)) return fields[i];
                }
                type = type.BaseType;
            }
            return null;
        }

        private static Apparel SourceApparel(PawnRenderNode_Apparel node)
        {
            if (node == null || SourceApparelField == null) return null;
            try { return SourceApparelField.GetValue(node) as Apparel; }
            catch { return null; }
        }

        private static IEnumerable<Graphic> InvisibleGraphics()
        {
            Graphic invisible = RDFPetSuitRenderUtility.InvisibleGraphic;
            yield return invisible;
            yield return invisible;
        }

        static void Postfix(PawnRenderNode_Apparel __instance, Pawn pawn, ref IEnumerable<Graphic> __result)
        {
            if (pawn == null || !RDFPetSuitUtility.WearingPetSuit(pawn)) return;

            Apparel source = SourceApparel(__instance);
            // Fail-open if RimWorld changes the private field layout: never risk
            // hiding the Pet Suit or the entire apparel branch by guessing.
            if (source == null || source.def == null) return;
            if (RDFPetSuitUtility.IsPetSuit(source.def)) return;

            __result = InvisibleGraphics();
        }
    }


    // v1.0.6 stability: the sealed Pet Suit suppresses only true tail body
    // attachments.  Do not hide the whole AttachmentBody worker branch: horns,
    // wings, tentacles and unrelated modded body attachments must remain visible.
    internal static class RDFPetSuitTailRenderUtility
    {
        private static bool TokenEqualsTail(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            string normalized = value.Replace('\\', '/');
            string[] slashParts = normalized.Split(new char[] { '/', '_', '-', ' ', '.' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < slashParts.Length; i++)
            {
                if (string.Equals(slashParts[i], "Tail", StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private static bool AttachmentTextureLooksLikeTail(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            string normalized = value.Replace('\\', '/');
            string lower = normalized.ToLowerInvariant();
            if (lower.IndexOf("/bodyattachments/", StringComparison.Ordinal) < 0) return false;

            string[] parts = normalized.Split(new char[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i];
                if (part.IndexOf("ponytail", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    part.IndexOf("pigtail", StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;

                if (string.Equals(part, "Tail", StringComparison.OrdinalIgnoreCase) ||
                    part.StartsWith("Tail_", StringComparison.OrdinalIgnoreCase) ||
                    part.EndsWith("_Tail", StringComparison.OrdinalIgnoreCase) ||
                    part.EndsWith("Tail", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static bool AnyTextureLooksLikeTail(PawnRenderNodeProperties props)
        {
            if (props == null) return false;
            if (AttachmentTextureLooksLikeTail(props.texPath) || AttachmentTextureLooksLikeTail(props.texPathFemale)) return true;
            if (props.texPaths != null)
            {
                for (int i = 0; i < props.texPaths.Count; i++)
                    if (AttachmentTextureLooksLikeTail(props.texPaths[i])) return true;
            }
            if (props.texPathsFemale != null)
            {
                for (int i = 0; i < props.texPathsFemale.Count; i++)
                    if (AttachmentTextureLooksLikeTail(props.texPathsFemale[i])) return true;
            }
            return false;
        }

        internal static bool IsTailNode(PawnRenderNode node)
        {
            if (node == null) return false;

            if (node.gene != null && node.gene.def != null)
            {
                GeneDef def = node.gene.def;
                if (TokenEqualsTail(def.defName)) return true;
                if (def.exclusionTags != null)
                {
                    for (int i = 0; i < def.exclusionTags.Count; i++)
                        if (TokenEqualsTail(def.exclusionTags[i]) || string.Equals(def.exclusionTags[i], "Tail", StringComparison.OrdinalIgnoreCase)) return true;
                }
            }

            if (node.bodyPart != null && node.bodyPart.def != null && TokenEqualsTail(node.bodyPart.def.defName)) return true;
            if (node.hediff != null && node.hediff.def != null && TokenEqualsTail(node.hediff.def.defName)) return true;
            if (node.trait != null && node.trait.def != null && TokenEqualsTail(node.trait.def.defName)) return true;

            // Last-resort compatibility for modded tail nodes that expose no gene,
            // hediff, trait or body-part metadata.  Restrict the path fallback to
            // BodyAttachments so unrelated render nodes are never blanket-hidden.
            return AnyTextureLooksLikeTail(node.Props);
        }
    }

    [HarmonyPatch(typeof(PawnRenderNodeWorker_Body), "CanDrawNow")]
    internal static class Patch_RDFPetSuit_HideTailAttachmentsOnly
    {
        static void Postfix(PawnRenderNodeWorker_Body __instance, PawnRenderNode node, PawnDrawParms parms, ref bool __result)
        {
            if (!__result || __instance == null || node == null || parms.pawn == null) return;
            if (!(__instance is PawnRenderNodeWorker_AttachmentBody)) return;
            if (!RDFPetSuitUtility.WearingPetSuit(parms.pawn)) return;
            if (!RDFPetSuitTailRenderUtility.IsTailNode(node)) return;
            __result = false;
        }
    }

}

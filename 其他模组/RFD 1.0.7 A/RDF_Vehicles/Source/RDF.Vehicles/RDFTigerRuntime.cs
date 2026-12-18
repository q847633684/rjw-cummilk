#nullable disable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using Verse;
using Verse.AI;
using UnityEngine;

namespace RDF.Vehicles
{
    /// <summary>
    /// v0.1.1 retains the proven v0.0.7 removal hardening.
    ///
    /// Vehicle Framework normally owns vehicle destruction/disassembly. On the user's large
    /// mod stack the VF removal path refunds materials but leaves the Tiger present. The log
    /// proves our old postfix was reached repeatedly, so v0.0.7 stops reporting success merely
    /// because Destroy() returned and instead uses a deterministic two-stage removal:
    ///   1) VF-aware DeSpawn() to release vehicle map reservations and OnDeSpawn hooks.
    ///   2) Destroy(Vanish), with Discard() only as a final state fallback.
    ///
    /// Dev-mode Kill/Destroy are intercepted BEFORE vanilla Kill() so they do not create
    /// deconstruction/kill leavings. Vehicle disassembly is patched only for RDF_TigerII:
    /// VF's refund routine still runs via GenLeaving.DoLeavingsFor(...Deconstruct...), then
    /// the vehicle is removed using the hardened vanish path.
    /// </summary>
    [StaticConstructorOnStartup]
    internal static class RDFTigerRemovalPatch
    {
        private const string TigerDefName = "RDF_TigerII";
        private const string HarmonyId = "RDF.Vehicles.TigerRemovalFix.v011";

        static RDFTigerRemovalPatch()
        {
            TryPatchDebugTool("Kill");
            TryPatchDebugTool("Destroy");
            TryPatchVehicleDisassembly();
        }

        private static bool IsTiger(Thing thing)
        {
            return thing != null && thing.def != null && thing.def.defName == TigerDefName;
        }

        private static Pawn FindTigerAt(Map map, IntVec3 clickedCell)
        {
            if (map == null)
                return null;

            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
            {
                if (!IsTiger(pawn) || !pawn.Spawned)
                    continue;

                if (pawn.OccupiedRect().Contains(clickedCell))
                    return pawn;
            }

            return null;
        }

        private static void TryPatchDebugTool(string methodName)
        {
            try
            {
                Type debugToolsType = typeof(Thing).Assembly.GetType("Verse.DebugToolsGeneral", false);
                MethodInfo original = debugToolsType?.GetMethod(
                    methodName, BindingFlags.Static | BindingFlags.NonPublic);
                MethodInfo prefix = typeof(RDFTigerRemovalPatch).GetMethod(
                    nameof(DebugKillDestroyPrefix), BindingFlags.Static | BindingFlags.NonPublic);

                if (original == null || prefix == null)
                {
                    Log.Warning("[RDF Vehicles] Could not find RimWorld Dev Mode method " + methodName + " for v0.1.1 removal patch.");
                    return;
                }

                if (PatchWithHarmony(original, prefix, true))
                    Log.Message("[RDF Vehicles] Installed v0.1.1 RDF Tiger Dev Mode " + methodName + " prefix.");
            }
            catch (Exception ex)
            {
                Log.Error("[RDF Vehicles] Failed installing Dev Mode " + methodName + " prefix: " + ex);
            }
        }

        private static void TryPatchVehicleDisassembly()
        {
            try
            {
                Type driverType = Type.GetType("Vehicles.JobDriver_DisassembleVehicle, Vehicles", false);
                MethodInfo original = driverType?.GetMethod(
                    "FinishedRemoving", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                MethodInfo prefix = typeof(RDFTigerRemovalPatch).GetMethod(
                    nameof(VehicleDisassemblyPrefix), BindingFlags.Static | BindingFlags.NonPublic);

                if (original == null || prefix == null)
                {
                    Log.Warning("[RDF Vehicles] Could not patch Vehicle Framework disassembly finalizer for v0.1.1.");
                    return;
                }

                if (PatchWithHarmony(original, prefix, true))
                    Log.Message("[RDF Vehicles] Installed v0.1.1 RDF Tiger disassembly finalizer.");
            }
            catch (Exception ex)
            {
                Log.Error("[RDF Vehicles] Failed installing Vehicle Framework disassembly finalizer: " + ex);
            }
        }

        private static bool PatchWithHarmony(MethodInfo original, MethodInfo patchMethod, bool prefix)
        {
            Type harmonyType = Type.GetType("HarmonyLib.Harmony, 0Harmony", false);
            Type harmonyMethodType = Type.GetType("HarmonyLib.HarmonyMethod, 0Harmony", false);

            if (harmonyType == null || harmonyMethodType == null)
            {
                Log.Warning("[RDF Vehicles] Harmony unavailable for RDF Tiger v0.1.1 removal patch.");
                return false;
            }

            object harmony = Activator.CreateInstance(harmonyType, new object[] { HarmonyId });
            object harmonyMethod = Activator.CreateInstance(harmonyMethodType, new object[] { patchMethod });

            MethodInfo harmonyPatch = null;
            foreach (MethodInfo candidate in harmonyType.GetMethods(BindingFlags.Instance | BindingFlags.Public))
            {
                ParameterInfo[] parameters = candidate.GetParameters();
                if (candidate.Name == "Patch" && parameters.Length >= 3 &&
                    typeof(MethodBase).IsAssignableFrom(parameters[0].ParameterType))
                {
                    harmonyPatch = candidate;
                    break;
                }
            }

            if (harmonyPatch == null)
            {
                Log.Warning("[RDF Vehicles] Harmony.Patch overload not found.");
                return false;
            }

            ParameterInfo[] patchParameters = harmonyPatch.GetParameters();
            object[] args = new object[patchParameters.Length];
            args[0] = original;
            if (prefix && args.Length > 1)
                args[1] = harmonyMethod;
            else if (!prefix && args.Length > 2)
                args[2] = harmonyMethod;

            harmonyPatch.Invoke(harmony, args);
            return true;
        }

        /// <summary>
        /// Prefix for RimWorld General -> Kill and General -> Destroy.
        /// Return false when an RDF Tiger was under the cursor so vanilla does not call
        /// VehiclePawn.Kill() first. That old order is what allowed VF leavings/state changes
        /// to happen before our v0.0.6 postfix.
        /// </summary>
        private static bool DebugKillDestroyPrefix()
        {
            Map map = Find.CurrentMap;
            Pawn tiger = FindTigerAt(map, UI.MouseCell());
            if (tiger == null)
                return true;

            TryDropVehicleContents(tiger);
            bool removed = ForceVanishTiger(tiger, "Dev Mode");
            return !removed;
        }

        /// <summary>
        /// Prefix for Vehicle Framework's JobDriver_DisassembleVehicle.FinishedRemoving().
        /// For non-RDF vehicles the original VF method runs untouched.
        /// </summary>
        private static bool VehicleDisassemblyPrefix(object __instance)
        {
            try
            {
                JobDriver driver = __instance as JobDriver;
                if (driver == null)
                    return true;

                Job job = GetFieldValue<Job>(driver, "job");
                Thing target = job?.targetA.Thing;
                Pawn tiger = target as Pawn;
                if (!IsTiger(tiger))
                    return true;

                Map map = tiger.Map;
                IntVec3 position = tiger.Position;
                Pawn worker = GetFieldValue<Pawn>(driver, "pawn");

                // Match Vehicle Framework's intended behavior: occupants/cargo first, then its
                // refund mechanism. VF patches GenLeaving.DoLeavingsFor for VehiclePawn and
                // routes this call through VehiclePawn.RefundMaterials(...).
                TryDisembarkAll(tiger);
                try
                {
                    tiger.inventory?.DropAllNearPawn(position);
                }
                catch (Exception ex)
                {
                    Log.Warning("[RDF Vehicles] Could not drop Tiger cargo before disassembly: " + ex.Message);
                }

                try
                {
                    List<Thing> leavings = new List<Thing>();
                    GenLeaving.DoLeavingsFor(tiger, map, DestroyMode.Deconstruct, leavings);
                }
                catch (Exception ex)
                {
                    Log.Error("[RDF Vehicles] Tiger deconstruction refund failed; vehicle will still be removed: " + ex);
                }

                if (map != null)
                    map.designationManager.RemoveAllDesignationsOn(tiger);

                bool removed = ForceVanishTiger(tiger, "Disassembly");

                if (removed && worker?.records != null)
                    worker.records.Increment(RecordDefOf.ThingsDeconstructed);

                // We handled the RDF Tiger ourselves; skip VF's original FinishedRemoving()
                // so it cannot run a second Destroy(Deconstruct) pass.
                return false;
            }
            catch (Exception ex)
            {
                Log.Error("[RDF Vehicles] v0.1.1 disassembly prefix failed; falling back to Vehicle Framework: " + ex);
                return true;
            }
        }

        private static T GetFieldValue<T>(object instance, string fieldName) where T : class
        {
            if (instance == null)
                return null;

            Type type = instance.GetType();
            while (type != null)
            {
                FieldInfo field = type.GetField(
                    fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (field != null)
                    return field.GetValue(instance) as T;
                type = type.BaseType;
            }

            return null;
        }

        private static void TryDisembarkAll(Pawn tiger)
        {
            if (tiger == null)
                return;

            try
            {
                MethodInfo method = tiger.GetType().GetMethod(
                    "DisembarkAll", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null, Type.EmptyTypes, null);
                method?.Invoke(tiger, null);
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Vehicles] Could not disembark Tiger occupants during removal: " + ex.Message);
            }
        }

        private static void TryDropVehicleContents(Pawn tiger)
        {
            if (tiger == null || !tiger.Spawned)
                return;

            TryDisembarkAll(tiger);

            try
            {
                tiger.inventory?.DropAllNearPawn(tiger.Position);
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Vehicles] Could not drop Tiger cargo during Dev Mode removal: " + ex.Message);
            }
        }

        /// <summary>
        /// Removal order is intentionally DeSpawn -> Destroy(Vanish), not Destroy while spawned.
        /// VehiclePawn.DeSpawn releases VF's VehiclePositionManager claim, reservations, repair
        /// listers and comp OnDeSpawn hooks. Destroy then runs VF's OnDestroy cleanup without
        /// entering its spawned GenLeaving/refund path. Discard is a last-resort state fallback.
        /// </summary>
        private static bool ForceVanishTiger(Pawn tiger, string source)
        {
            if (tiger == null)
                return true;

            string id = tiger.ThingID;
            IntVec3 position = tiger.PositionHeld;
            Map map = tiger.MapHeld;

            try
            {
                TryDisembarkAll(tiger);

                if (map != null)
                    map.designationManager.RemoveAllDesignationsOn(tiger);

                if (tiger.Spawned)
                    tiger.DeSpawn(DestroyMode.Vanish);

                if (!tiger.Destroyed)
                    tiger.Destroy(DestroyMode.Vanish);

                if (!tiger.Destroyed)
                    tiger.Discard();

                if (Find.WorldPawns != null && Find.WorldPawns.Contains(tiger))
                    Find.WorldPawns.RemoveAndDiscardPawnViaGC(tiger);

                bool removed = tiger.Destroyed && !tiger.Spawned;
                if (removed)
                {
                    Log.Message("[RDF Vehicles] " + source + " permanently removed " + id +
                                " from " + position + " (v0.1.1).");
                }
                else
                {
                    Log.Error("[RDF Vehicles] " + source + " removal FAILED for " + id +
                              ": Spawned=" + tiger.Spawned + ", Destroyed=" + tiger.Destroyed + ".");
                }

                return removed;
            }
            catch (Exception ex)
            {
                Log.Error("[RDF Vehicles] " + source + " permanent removal threw for " + id + ": " + ex);
                return false;
            }
        }
    }

    public sealed class CompProperties_RDFTigerRuntime : CompProperties
    {
        public CompProperties_RDFTigerRuntime()
        {
            compClass = typeof(CompRDFTigerRuntime);
        }
    }

    public sealed class CompRDFTigerRuntime : ThingComp
    {
        private const string MainTurretKey = "mainTurret";
        private const string SecondaryTurretKey = "secondaryTurret";

        private bool pendingAutoTargetInit;
        private int initRetriesLeft;

        private bool holdFireMain;
        private bool holdFireSecondary;
        private int autoTargetRefreshTicks;

        // Main-gun ammunition reliability. Vehicle Framework can miss an auto-load/reload
        // recache on heavily modded saves or after a turret replacement upgrade. We keep the
        // user's non-zero quota settings, but provide a sane RDF default and periodically ask
        // VF to reload an actually empty finite-ammo main turret from vehicle cargo.
        private int ammoMaintenanceTicks;
        private object lastConfiguredMainTurret;
        private bool ammoMaintenanceErrorLogged;

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref holdFireMain, "rdfHoldFireMain", false);
            Scribe_Values.Look(ref holdFireSecondary, "rdfHoldFireSecondary", false);
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);

            // Do not overwrite the player's saved auto-target state on load.
            // New vehicles initialize auto-target once all VF comps have spawned.
            pendingAutoTargetInit = !respawningAfterLoad;
            initRetriesLeft = pendingAutoTargetInit ? 180 : 0;
            ammoMaintenanceTicks = 30;
            lastConfiguredMainTurret = null;
        }

        public override void CompTick()
        {
            base.CompTick();

            if (pendingAutoTargetInit)
            {
                if (TryEnableVehicleFrameworkAutoTarget())
                {
                    pendingAutoTargetInit = false;
                    initRetriesLeft = 0;
                }
                else
                {
                    initRetriesLeft--;
                    if (initRetriesLeft <= 0)
                    {
                        pendingAutoTargetInit = false;
                        Log.Warning("[RDF Vehicles] Tiger auto-target initialization could not find a compatible Vehicle Framework turret component.");
                    }
                }
            }

            // Turret upgrades replace the live turret object. Newly added VF turrets start with
            // AutoTarget disabled, so periodically enforce the RDF fire-at-will contract unless
            // the dedicated Hold Fire switch is active. This is what makes the Doll Cannon
            // immediately inherit automatic targeting after conversion.
            autoTargetRefreshTicks--;
            if (autoTargetRefreshTicks <= 0)
            {
                autoTargetRefreshTicks = 120;
                if (!holdFireMain)
                    TrySetAutoTarget(FindTurret(MainTurretKey), true);
                if (!holdFireSecondary)
                    TrySetAutoTarget(FindTurret(SecondaryTurretKey), true);
            }

            // Keep the finite-ammo main gun/Doll Cannon supplied and able to reload.
            // This intentionally does not touch the unlimited secondary turret.
            ammoMaintenanceTicks--;
            if (ammoMaintenanceTicks <= 0)
            {
                ammoMaintenanceTicks = 60;
                MaintainMainTurretAmmo();
            }

            // Hold Fire is deliberately stronger than merely disabling AutoTarget:
            // it also invalidates any manual/current target each tick so a held turret
            // cannot fire until the player releases the switch.
            if (holdFireMain)
                ApplyHoldFire(MainTurretKey);
            if (holdFireSecondary)
                ApplyHoldFire(SecondaryTurretKey);
        }

        private bool TryEnableVehicleFrameworkAutoTarget()
        {
            bool foundTurret = false;

            foreach (object turret in EnumerateVehicleFrameworkTurrets())
            {
                string key = GetTurretKey(turret);
                if (key == null)
                    continue;

                foundTurret = true;

                // A newly spawned vehicle should be fire-at-will unless that specific
                // RDF Hold Fire flag is already active for some reason.
                bool held = key == MainTurretKey ? holdFireMain :
                            key == SecondaryTurretKey && holdFireSecondary;

                if (held)
                    ApplyHoldFire(turret);
                else
                    TrySetAutoTarget(turret, true);
            }

            if (foundTurret)
                Log.Message("[RDF Vehicles] RDF Tiger II automatic target acquisition initialized.");

            return foundTurret;
        }

        private IEnumerable EnumerateVehicleFrameworkTurrets()
        {
            if (parent == null || parent.AllComps == null)
                yield break;

            foreach (ThingComp comp in parent.AllComps)
            {
                if (comp == null || comp.GetType().FullName != "Vehicles.CompVehicleTurrets")
                    continue;

                PropertyInfo turretsProperty = comp.GetType().GetProperty("Turrets", BindingFlags.Instance | BindingFlags.Public);
                IEnumerable turrets = turretsProperty?.GetValue(comp, null) as IEnumerable;
                if (turrets == null)
                    yield break;

                foreach (object turret in turrets)
                {
                    if (turret != null)
                        yield return turret;
                }

                yield break;
            }
        }

        private object FindTurret(string key)
        {
            foreach (object turret in EnumerateVehicleFrameworkTurrets())
            {
                if (GetTurretKey(turret) == key)
                    return turret;
            }
            return null;
        }

        private object FindVehicleFrameworkTurretComp()
        {
            if (parent == null || parent.AllComps == null)
                return null;

            foreach (ThingComp comp in parent.AllComps)
            {
                if (comp != null && comp.GetType().FullName == "Vehicles.CompVehicleTurrets")
                    return comp;
            }

            return null;
        }

        private void MaintainMainTurretAmmo()
        {
            object turret = FindTurret(MainTurretKey);
            if (turret == null)
                return;

            try
            {
                if (!ReferenceEquals(lastConfiguredMainTurret, turret))
                {
                    if (TryConfigureMainTurretAutoLoad(turret))
                        lastConfiguredMainTurret = turret;
                }

                // VF normally calls this itself when an empty magazine needs ammo. Calling the
                // public method periodically is harmless when loaded and repairs the observed
                // state where cargo contains Steel but the magazine remains empty forever.
                FieldInfo shellCountField = turret.GetType().GetField(
                    "shellCount", BindingFlags.Instance | BindingFlags.Public);
                object shellValue = shellCountField?.GetValue(turret);
                int shellCount = shellValue is int ? (int)shellValue : -1;

                if (shellCount == 0)
                {
                    MethodInfo reloadIfEmpty = turret.GetType().GetMethod(
                        "ReloadIfEmpty", BindingFlags.Instance | BindingFlags.Public,
                        null, Type.EmptyTypes, null);
                    if (reloadIfEmpty != null)
                    {
                        reloadIfEmpty.Invoke(turret, null);
                    }
                    else
                    {
                        MethodInfo reload = turret.GetType().GetMethod(
                            "Reload", BindingFlags.Instance | BindingFlags.Public,
                            null, Type.EmptyTypes, null);
                        reload?.Invoke(turret, null);
                    }
                }
            }
            catch (Exception ex)
            {
                if (!ammoMaintenanceErrorLogged)
                {
                    ammoMaintenanceErrorLogged = true;
                    Log.Warning("[RDF Vehicles] Main-gun automatic ammo maintenance failed once; " +
                                "Vehicle Framework can still be reloaded manually. " + ex.Message);
                }
            }
        }

        private bool TryConfigureMainTurretAutoLoad(object turret)
        {
            if (turret == null)
                return false;

            ThingDef ammo = ThingDefOf.Steel;
            Type turretType = turret.GetType();
            FieldInfo loadConfigField = turretType.GetField(
                "loadConfig", BindingFlags.Instance | BindingFlags.Public);
            object loadConfig = loadConfigField?.GetValue(turret);

            bool configured = false;
            if (loadConfig != null)
            {
                Type configType = loadConfig.GetType();
                MethodInfo isEnabled = configType.GetMethod(
                    "IsEnabled", BindingFlags.Instance | BindingFlags.Public,
                    null, new[] { typeof(ThingDef) }, null);
                MethodInfo get = configType.GetMethod(
                    "Get", BindingFlags.Instance | BindingFlags.Public,
                    null, new[] { typeof(ThingDef) }, null);
                MethodInfo setEnabled = configType.GetMethod(
                    "SetEnabled", BindingFlags.Instance | BindingFlags.Public,
                    null, new[] { typeof(ThingDef), typeof(bool) }, null);
                MethodInfo set = configType.GetMethod(
                    "Set", BindingFlags.Instance | BindingFlags.Public,
                    null, new[] { typeof(ThingDef), typeof(int) }, null);

                bool enabled = false;
                int count = 0;
                object enabledValue = isEnabled?.Invoke(loadConfig, new object[] { ammo });
                object countValue = get?.Invoke(loadConfig, new object[] { ammo });
                if (enabledValue is bool)
                    enabled = (bool)enabledValue;
                if (countValue is int)
                    count = (int)countValue;

                // Preserve any existing player-configured positive reserve. Only repair the
                // default disabled/zero state. Five magazines = 25 Steel with current test ammo.
                if (!enabled && setEnabled != null)
                    setEnabled.Invoke(loadConfig, new object[] { ammo, true });
                if (count <= 0 && set != null)
                    set.Invoke(loadConfig, new object[] { ammo, 25 });

                configured = setEnabled != null || set != null;
            }

            object comp = FindVehicleFrameworkTurretComp();
            if (comp != null)
            {
                Type compType = comp.GetType();

                // Trigger VF's hauling/request recache immediately after changing the reserve.
                MethodInfo recacheOne = compType.GetMethod(
                    "RecacheTurretAutoLoading", BindingFlags.Instance | BindingFlags.NonPublic);
                if (recacheOne != null)
                {
                    recacheOne.Invoke(comp, new object[] { turret });
                    configured = true;
                }
                else
                {
                    MethodInfo recacheAll = compType.GetMethod(
                        "RecacheAllTurretAutoLoading", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public,
                        null, Type.EmptyTypes, null);
                    if (recacheAll != null)
                    {
                        recacheAll.Invoke(comp, null);
                        configured = true;
                    }
                }
            }

            if (configured)
            {
                Log.Message("[RDF Vehicles] Main-gun Steel auto-load reserve initialized/repaired; " +
                            "empty-magazine cargo reload fallback active.");
            }

            return configured;
        }

        private static string GetTurretKey(object turret)
        {
            if (turret == null)
                return null;

            FieldInfo keyField = turret.GetType().GetField("key", BindingFlags.Instance | BindingFlags.Public);
            return keyField?.GetValue(turret) as string;
        }

        private static bool TrySetAutoTarget(object turret, bool value)
        {
            if (turret == null)
                return false;

            Type turretType = turret.GetType();
            PropertyInfo autoTargetProperty = turretType.GetProperty("AutoTarget", BindingFlags.Instance | BindingFlags.Public);
            if (autoTargetProperty == null || !autoTargetProperty.CanWrite)
                return false;

            if (value)
            {
                PropertyInfo canAutoProperty = turretType.GetProperty("CanAutoTarget", BindingFlags.Instance | BindingFlags.Public);
                object canAutoValue = canAutoProperty?.GetValue(turret, null);
                if (!(canAutoValue is bool) || !(bool)canAutoValue)
                    return false;
            }

            autoTargetProperty.SetValue(turret, value, null);
            return true;
        }

        private static void ClearTurretTarget(object turret)
        {
            if (turret == null)
                return;

            MethodInfo setTarget = turret.GetType().GetMethod(
                "SetTarget",
                BindingFlags.Instance | BindingFlags.Public,
                null,
                new[] { typeof(LocalTargetInfo) },
                null);

            setTarget?.Invoke(turret, new object[] { LocalTargetInfo.Invalid });
        }

        private void ApplyHoldFire(string turretKey)
        {
            ApplyHoldFire(FindTurret(turretKey));
        }

        private static void ApplyHoldFire(object turret)
        {
            if (turret == null)
                return;

            TrySetAutoTarget(turret, false);
            ClearTurretTarget(turret);
        }

        private void SetHoldFire(string turretKey, bool hold)
        {
            if (turretKey == MainTurretKey)
                holdFireMain = hold;
            else if (turretKey == SecondaryTurretKey)
                holdFireSecondary = hold;
            else
                return;

            object turret = FindTurret(turretKey);
            if (turret == null)
                return;

            if (hold)
            {
                ApplyHoldFire(turret);
            }
            else
            {
                // Release returns the turret to automatic fire-at-will behavior.
                ClearTurretTarget(turret);
                TrySetAutoTarget(turret, true);
            }
        }

        private bool IsDeconstructionDesignated()
        {
            return parent != null && parent.Map != null &&
                   parent.Map.designationManager.DesignationOn(parent, DesignationDefOf.Deconstruct) != null;
        }

        private void ToggleDeconstruction()
        {
            if (parent == null || parent.Map == null)
                return;

            DesignationManager manager = parent.Map.designationManager;
            Designation existing = manager.DesignationOn(parent, DesignationDefOf.Deconstruct);

            if (existing != null)
            {
                manager.RemoveDesignation(existing);
                return;
            }

            // Vehicle Framework 1.6 intentionally uses the vanilla Deconstruct designation
            // for its vehicle disassembly WorkGiver / JobDriver. The old v0.0.3-v0.0.4
            // button incorrectly applied the separate DisassembleVehicle DesignationDef,
            // which the worker never watches.
            manager.AddDesignation(new Designation(parent, DesignationDefOf.Deconstruct));
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo gizmo in base.CompGetGizmosExtra())
                yield return gizmo;

            if (parent == null || parent.Map == null || parent.Faction != Faction.OfPlayer)
                yield break;

            yield return new Command_Toggle
            {
                defaultLabel = "Hold fire - Main gun",
                defaultDesc = "Prevent the RDF Tiger II main gun from automatically or manually firing. Release Hold Fire to return the main gun to automatic target acquisition.",
                icon = TexCommand.ForbidOn,
                isActive = () => holdFireMain,
                toggleAction = delegate { SetHoldFire(MainTurretKey, !holdFireMain); }
            };

            yield return new Command_Toggle
            {
                defaultLabel = "Hold fire - Defense turret",
                defaultDesc = "Prevent the RDF Tiger II automatic defense turret from acquiring or firing on targets. Release Hold Fire to return it to automatic fire.",
                icon = TexCommand.ForbidOn,
                isActive = () => holdFireSecondary,
                toggleAction = delegate { SetHoldFire(SecondaryTurretKey, !holdFireSecondary); }
            };

            yield return new Command_Toggle
            {
                defaultLabel = "Disassemble vehicle",
                defaultDesc = "Toggle Vehicle Framework's supported disassembly job for this RDF Tiger II. A construction worker will dismantle the vehicle and Vehicle Framework will handle the deconstruction refund.",
                isActive = IsDeconstructionDesignated,
                toggleAction = ToggleDeconstruction
            };
        }
    }

    /// <summary>
    /// Low-damage Doll Cannon shell. The projectile keeps RimWorld's ordinary explosive
    /// presentation, but before the blast it applies the already-loaded RDF doll-coating
    /// Hediff to hostile pawns in the same radius. RDF Vehicles does not hard-reference the
    /// Furniture assembly: the coating Def is resolved by defName/label at runtime so this
    /// vehicle module stays compile-independent.
    /// </summary>
    /// <summary>
    /// Doll Cannon coating stream.
    ///
    /// Vehicle Framework still owns targeting/collision. The projectile renders a single
    /// animated, flamethrower-style texture stream stretched from the muzzle to its current
    /// endpoint. The texture is RDF magenta coating: narrow at the muzzle and broad at the
    /// front, with a short texture fade at impact. The existing triangular coating gameplay
    /// cone remains unchanged and no explosive blast is produced.
    ///
    /// This deliberately changes only the Doll Cannon delivery VFX. Hull/turret/barrel
    /// graphics and every other RDF Tiger weapon remain untouched.
    /// </summary>
    [StaticConstructorOnStartup]
    public sealed class Projectile_RDFDollCoatingShell : Projectile_Explosive
    {
        private const float SprayHalfAngleDegrees = 18f;
        private const float SprayBaseHalfWidth = 0.55f;
        private const int MainFrameCount = 8;
        private const int FadeFrameCount = 5;
        private const int MainFrameTicks = 2;
        private const int FadeFrameTicks = 3;

        private const string StreamTextureRoot = "Things/Projectile/RDF_DollCoatingStream/RDF_DollCoatingStream";
        private const string FadeTextureRoot = "Things/Projectile/RDF_DollCoatingStreamFadeOut/RDF_DollCoatingStream";

        private static Material[] streamMaterials;
        private static Material[] fadeMaterials;

        private static HediffDef cachedCoatingDef;
        private static bool coatingLookupAttempted;
        private static bool coatingLookupLogged;

        private bool coatingEffectApplied;
        private int fadeTicksRemaining;
        private Vector3 finalStreamEnd;

        private static Material[] LoadMaterials(string root, char firstFrame, int count)
        {
            Material[] result = new Material[count];
            for (int i = 0; i < count; i++)
            {
                string path = root + (char)(firstFrame + i);
                Texture2D texture = ContentFinder<Texture2D>.Get(path, false);
                if (texture != null)
                    result[i] = MaterialPool.MatFrom(texture, ShaderDatabase.MoteGlow, Color.white);
            }
            return result;
        }

        private static Material CurrentStreamMaterial(bool fading, int fadeTicksRemaining)
        {
            if (!fading)
            {
                streamMaterials ??= LoadMaterials(StreamTextureRoot, 'A', MainFrameCount);
                int frame = (Find.TickManager.TicksGame / MainFrameTicks) % MainFrameCount;
                return streamMaterials[frame];
            }

            fadeMaterials ??= LoadMaterials(FadeTextureRoot, 'I', FadeFrameCount);
            int totalTicks = FadeFrameCount * FadeFrameTicks;
            int elapsed = Mathf.Clamp(totalTicks - fadeTicksRemaining, 0, totalTicks - 1);
            int fadeFrame = Mathf.Clamp(elapsed / FadeFrameTicks, 0, FadeFrameCount - 1);
            return fadeMaterials[fadeFrame];
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            Material mat = CurrentStreamMaterial(coatingEffectApplied && landed, fadeTicksRemaining);
            if (mat == null)
            {
                base.DrawAt(drawLoc, flip);
                return;
            }

            Vector3 start = origin;
            Vector3 end = coatingEffectApplied && landed ? finalStreamEnd : ExactPosition;
            start.y = 0f;
            end.y = 0f;

            Vector3 axis = end - start;
            float length = axis.magnitude;
            if (length < 0.08f)
                return;

            Vector3 fullAxis = destination - origin;
            fullAxis.y = 0f;
            float fullLength = Mathf.Max(fullAxis.magnitude, 0.1f);
            float progress = Mathf.Clamp01(length / fullLength);

            // The source frame already has a narrow tail and broad front. Expanding the mesh
            // as the stream grows makes the visible effect read as a dense liquid cone rather
            // than a line of particles.
            float finalWidth = Mathf.Clamp(fullLength * 0.30f, 2.4f, 5.6f);
            float width = Mathf.Lerp(0.65f, finalWidth, Mathf.Pow(progress, 0.82f));

            Quaternion rotation = Quaternion.LookRotation(axis.normalized);
            Vector3 pos = (start + end) * 0.5f;
            pos.y = def.Altitude + 0.03f;

            Matrix4x4 matrix = Matrix4x4.identity;
            matrix.SetTRS(pos, rotation, new Vector3(width, 1f, length * 1.035f));
            Graphics.DrawMesh(MeshPool.plane10, matrix, mat, 0);
        }

        protected override void TickInterval(int delta)
        {
            if (coatingEffectApplied && landed)
            {
                fadeTicksRemaining -= delta;
                if (fadeTicksRemaining <= 0)
                {
                    Destroy();
                    return;
                }
            }

            base.TickInterval(delta);
        }

        protected override void Impact(Thing hitThing, bool blockedByShield = false)
        {
            if (coatingEffectApplied)
                return;

            Map map = Map;
            Thing source = launcher;
            finalStreamEnd = Position.ToVector3Shifted();
            finalStreamEnd.y = 0f;

            if (map != null && !blockedByShield)
            {
                Vector3 start = origin;
                Vector3 end = finalStreamEnd;
                start.y = 0f;

                Vector3 axis = end - start;
                axis.y = 0f;
                float length = axis.magnitude;

                if (length >= 0.25f)
                {
                    axis /= length;
                    Vector3 right = new Vector3(axis.z, 0f, -axis.x);
                    float halfAngleTangent = Mathf.Tan(SprayHalfAngleDegrees * Mathf.Deg2Rad);
                    ApplyDollCoatingCone(map, start, axis, right, length, halfAngleTangent, source);
                }
            }

            // Do not call Projectile_Explosive.Impact: that would destroy the carrier and
            // remove the full-length stream immediately. Hold the final stream for a short
            // texture-based fadeout instead. No explosion is produced.
            coatingEffectApplied = true;
            landed = true;
            fadeTicksRemaining = FadeFrameCount * FadeFrameTicks;
        }

        private static void ApplyDollCoatingCone(
            Map map,
            Vector3 start,
            Vector3 axis,
            Vector3 right,
            float length,
            float halfAngleTangent,
            Thing source)
        {
            HediffDef coatingDef = ResolveCoatingDef();
            if (coatingDef == null)
                return;

            int affected = 0;

            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
            {
                if (pawn == null || pawn.Destroyed || pawn.Dead || pawn.health == null)
                    continue;

                Type pawnType = pawn.GetType();
                if (pawnType.FullName == "Vehicles.VehiclePawn" ||
                    (pawnType.FullName != null &&
                     pawnType.FullName.StartsWith("Vehicles.VehiclePawn", StringComparison.Ordinal)))
                    continue;

                if (source != null && !pawn.HostileTo(source))
                    continue;

                Vector3 delta = pawn.DrawPos - start;
                delta.y = 0f;

                float forward = Vector3.Dot(delta, axis);
                if (forward < 0f || forward > length + 0.75f)
                    continue;

                float lateral = Mathf.Abs(Vector3.Dot(delta, right));
                float allowedHalfWidth = SprayBaseHalfWidth + (forward * halfAngleTangent);
                if (lateral > allowedHalfWidth + 0.35f)
                    continue;

                Hediff coating = pawn.health.hediffSet.GetFirstHediffOfDef(coatingDef);
                if (coating == null)
                    coating = pawn.health.AddHediff(coatingDef);

                if (coating == null)
                    continue;

                float maxSeverity = coatingDef.maxSeverity;
                float targetSeverity = 1f;
                if (maxSeverity > 0f &&
                    !float.IsInfinity(maxSeverity) &&
                    !float.IsNaN(maxSeverity) &&
                    maxSeverity < 100000f)
                {
                    targetSeverity = maxSeverity;
                }

                if (coating.Severity < targetSeverity)
                    coating.Severity = targetSeverity;

                affected++;
            }

            if (affected > 0)
            {
                Log.Message("[RDF Vehicles] Doll Cannon coating stream applied " + coatingDef.defName +
                            " to " + affected + " hostile pawn(s).");
            }
        }

        private static HediffDef ResolveCoatingDef()
        {
            if (cachedCoatingDef != null)
                return cachedCoatingDef;
            if (coatingLookupAttempted)
                return null;

            coatingLookupAttempted = true;

            // Known/likely RDF naming variants first. GetNamedSilentFail keeps this bridge
            // optional and avoids a hard XML cross-reference dependency.
            string[] candidates =
            {
                "RDF_FullConstrainingDollCoating",
                "RDF_ConstrainingDollCoating",
                "RDF_RestrictiveDollCoating",
                "RDF_DollCoating",
                "RDF_Constraining_Doll_Coating",
                "RDF_Restrictive_Doll_Coating"
            };

            foreach (string candidate in candidates)
            {
                HediffDef found = DefDatabase<HediffDef>.GetNamedSilentFail(candidate);
                if (found != null)
                {
                    cachedCoatingDef = found;
                    break;
                }
            }

            // Fallback for the existing RDF Furniture implementation: choose the most specific
            // loaded Hediff whose defName/label contains Doll + Coating and strongly prefer
            // Constraining / Restrictive / Full. This also survives future rebranding.
            if (cachedCoatingDef == null)
            {
                int bestScore = int.MinValue;
                foreach (HediffDef candidate in DefDatabase<HediffDef>.AllDefsListForReading)
                {
                    if (candidate == null)
                        continue;

                    string text = ((candidate.defName ?? string.Empty) + " " +
                                   (candidate.label ?? string.Empty)).ToLowerInvariant();
                    if (!text.Contains("doll") || !text.Contains("coating"))
                        continue;

                    int score = 10;
                    if (text.Contains("constraining")) score += 30;
                    if (text.Contains("restrictive")) score += 30;
                    if (text.Contains("full")) score += 10;
                    if (text.Contains("rdf")) score += 5;
                    if (text.Contains("metallic")) score -= 20;
                    if (text.Contains("gold")) score -= 20;

                    if (score > bestScore)
                    {
                        bestScore = score;
                        cachedCoatingDef = candidate;
                    }
                }
            }

            if (!coatingLookupLogged)
            {
                coatingLookupLogged = true;
                if (cachedCoatingDef != null)
                {
                    Log.Message("[RDF Vehicles] Doll Cannon linked coating Hediff: " +
                                cachedCoatingDef.defName + " (" + cachedCoatingDef.label + ").");
                }
                else
                {
                    Log.Error("[RDF Vehicles] Doll Cannon could not find the existing Restrictive/Constraining Doll Coating Hediff. " +
                              "The cone spray cannot apply coating until the RDF coating Def is loaded.");
                }
            }

            return cachedCoatingDef;
        }
    }

}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MilkCum.ACI.Core.Mod;
using MilkCum.ACI.Core.Utilities;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MilkCum.ACI.Patches.Harmony;

public static class RoyalSuccessionPatches
{
    private static bool _initialized;

    [HarmonyPatch]
    public static class Patch_GetSuccessor
    {
        public static bool Prepare()
        {
            if (!_initialized)
            {
                _initialized = true;
                Initialize();
            }
            if (IsVIEMemesActive)
            {
                return _getSuccessorMethod != null;
            }
            return false;
        }

        public static MethodBase? TargetMethod()
        {
            return _getSuccessorMethod;
        }

        [HarmonyPrefix]
        public static bool Prefix(Pawn pawn, ref Pawn? __result, Precept_Role ___role)
        {
            if (ACIMod.Settings?.enableBloodlineSuccession != true)
            {
                return true;
            }
            if (pawn?.Ideo == null)
            {
                return true;
            }
            if (!HasInheritedTitlesPrecept(pawn.Ideo))
            {
                return true;
            }
            List<Pawn> list = GetSuccessionCandidates(pawn, ___role).ToList();
            if (!list.Any())
            {
                return true;
            }
            if (!list.Any(BloodlineUtility.HasStrongBloodGene))
            {
                return true;
            }
            __result = FindStrongestSuccessorFromList(list);
            return false;
        }

        private static Pawn? FindStrongestSuccessorFromList(List<Pawn> candidates)
        {
            return (from c in candidates
                select new
                {
                    Pawn = c,
                    Generation = BloodlineUtility.GetBloodlineGeneration(c),
                    HasStrongBlood = BloodlineUtility.HasStrongBloodGene(c),
                    HasInbred = BloodlineUtility.HasInbredGene(c),
                    Age = c.ageTracker.AgeBiologicalYears,
                    Social = (c.skills?.GetSkill(SkillDefOf.Social)?.Level).GetValueOrDefault()
                } into c
                orderby c.Generation descending, c.HasStrongBlood descending, c.HasInbred, c.Social descending, c.Age descending
                select c).ToList().FirstOrDefault()?.Pawn;
        }

        public static bool HasInheritedTitlesPrecept(Ideo ideo)
        {
            if (ideo?.PreceptsListForReading == null)
            {
                return false;
            }
            return ideo.PreceptsListForReading.Any((Precept p) => p.def?.defName == "VME_TitleInheritance_Inherited");
        }

        public static IEnumerable<Pawn> GetSuccessionCandidates(Pawn currentRuler, Precept_Role role)
        {
            if (currentRuler?.Map?.mapPawns == null)
                return Enumerable.Empty<Pawn>();
            return from p in currentRuler.Map.mapPawns.FreeColonistsAndPrisonersSpawned
                where p != null && p != currentRuler && p.Ideo == currentRuler.Ideo && !p.Dead && p.RaceProps?.Humanlike == true && CanHoldRole(p, role)
                where FamilyUtility.IsParentOf(currentRuler, p)
                select p;
        }

        private static bool CanHoldRole(Pawn pawn, Precept_Role role)
        {
            if (role == null || pawn.Ideo == null)
            {
                return false;
            }
            if (role.def.roleRequirements != null)
            {
                foreach (RoleRequirement roleRequirement in role.def.roleRequirements)
                {
                    if (!roleRequirement.Met(pawn, role))
                    {
                        return false;
                    }
                }
            }
            if (pawn.Ideo.GetRole(pawn) != null)
            {
                return false;
            }
            return true;
        }
    }

    private static bool? _vieModDetected;

    private static Type? _successionUtilityType;

    private static MethodInfo? _getSuccessorMethod;

    public static bool IsVIEMemesActive
    {
        get
        {
            bool valueOrDefault = _vieModDetected == true;
            if (!_vieModDetected.HasValue)
            {
                valueOrDefault = ModsConfig.IsActive("vanillaexpanded.vmemese");
                _vieModDetected = valueOrDefault;
            }
            return _vieModDetected.Value;
        }
    }

    public static void Initialize()
    {
        if (!IsVIEMemesActive)
        {
            return;
        }
        try
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                _successionUtilityType = assemblies[i].GetType("VanillaIdeologyExpanded_Memes.RoyalSuccessionUtility");
                if (_successionUtilityType != null)
                {
                    _getSuccessorMethod = _successionUtilityType.GetMethod("GetSuccessor", BindingFlags.Static | BindingFlags.Public);
                    break;
                }
            }
            if (_successionUtilityType == null)
            {
                LogUtility.Warning("VIE Memes detected but RoyalSuccessionUtility not found", LogUtility.LogCategory.Compatibility);
            }
        }
        catch (Exception ex)
        {
            LogUtility.LogException("Error initializing VIE compatibility", ex, LogUtility.LogCategory.Compatibility);
        }
    }
}

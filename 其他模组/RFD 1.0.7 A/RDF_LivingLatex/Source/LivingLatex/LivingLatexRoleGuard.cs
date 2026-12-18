#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace LivingLatex
{
    public static class LivingLatexRoleEligibility
    {
        public const string DollMasterDefName = "LL_IdeoRole_DollMaster";
        public const string RubberDollDefName = "LL_IdeoRole_RubberDoll";

        private static HediffDef RubberDollSymbiosis =>
            DefDatabase<HediffDef>.GetNamedSilentFail("LL_RubberDollSymbiosis");

        private static GeneDef RubberDollGene =>
            DefDatabase<GeneDef>.GetNamedSilentFail("LL_RubberDoll");

        private static ThingDef StandardCatsuit =>
            DefDatabase<ThingDef>.GetNamedSilentFail("LL_LivingLatexCatsuit");

        private static ThingDef TransparentCatsuit =>
            DefDatabase<ThingDef>.GetNamedSilentFail("LL_TransparentLivingLatexCatsuit");

        public static bool IsLivingLatexRole(object role)
        {
            string defName = GetRoleDefName(role);
            return defName == DollMasterDefName || defName == RubberDollDefName;
        }

        public static string GetRoleDefName(object role)
        {
            if (role == null)
                return null;

            if (role is Def directDef)
                return directDef.defName;

            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            foreach (FieldInfo field in role.GetType().GetFields(flags))
            {
                if (!field.Name.ToLowerInvariant().Contains("def"))
                    continue;

                try
                {
                    if (field.GetValue(role) is Def def)
                        return def.defName;
                }
                catch { }
            }

            foreach (PropertyInfo property in role.GetType().GetProperties(flags))
            {
                if (!property.CanRead || property.GetIndexParameters().Length != 0 ||
                    !property.Name.ToLowerInvariant().Contains("def"))
                    continue;

                try
                {
                    if (property.GetValue(role, null) is Def def)
                        return def.defName;
                }
                catch { }
            }

            return null;
        }

        public static bool CanAppointNow(Pawn pawn, out string reason)
        {
            if (pawn == null)
            {
                reason = "No pawn selected.";
                return false;
            }

            if (pawn.Dead || pawn.RaceProps == null || !pawn.RaceProps.Humanlike)
            {
                reason = "Requires a living humanlike pawn.";
                return false;
            }

            if (!HasCompletedSymbiosis(pawn))
            {
                reason = "Requires completed Rubber Doll symbiosis.";
                return false;
            }

            if (ModsConfig.BiotechActive && RubberDollGene != null &&
                (pawn.genes == null || !pawn.genes.GenesListForReading.Any(g => g.def == RubberDollGene)))
            {
                reason = "Requires the acquired Rubber Doll xenogene.";
                return false;
            }

            if (!WearingLivingLatexCatsuit(pawn))
            {
                reason = "Requires an actively worn Living Latex catsuit.";
                return false;
            }

            reason = null;
            return true;
        }

        private static bool HasCompletedSymbiosis(Pawn pawn)
        {
            HediffDef def = RubberDollSymbiosis;
            return def != null &&
                   pawn.health?.hediffSet?.hediffs?.Any(h => h.def == def) == true;
        }

        private static bool WearingLivingLatexCatsuit(Pawn pawn)
        {
            if (pawn?.apparel == null)
                return false;

            return pawn.apparel.WornApparel.Any(a =>
                (StandardCatsuit != null && a.def == StandardCatsuit) ||
                (TransparentCatsuit != null && a.def == TransparentCatsuit));
        }

        public static string RoleLabel(object role)
        {
            return GetRoleDefName(role) == DollMasterDefName ? "Doll Master" : "Rubber Doll";
        }
    }

    // Hard guard: if RimWorld reaches an Assign(...) call for either of our
    // roles, reject the appointment before the role changes.
    [HarmonyPatch]
    public static class Patch_LivingLatex_PreceptRoleSingle_Assign
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            Type type = typeof(Precept_RoleSingle);

            return type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(m =>
                    m.Name == "Assign" &&
                    m.GetParameters().Any(p => p.ParameterType == typeof(Pawn)));
        }

        static bool Prefix(object __instance, object[] __args)
        {
            if (!LivingLatexRoleEligibility.IsLivingLatexRole(__instance))
                return true;

            Pawn pawn = __args?.OfType<Pawn>().FirstOrDefault();
            string reason;
            if (LivingLatexRoleEligibility.CanAppointNow(pawn, out reason))
                return true;

            Messages.Message(
                pawn != null
                    ? pawn.LabelShortCap + " cannot become " +
                      LivingLatexRoleEligibility.RoleLabel(__instance) + ": " + reason
                    : "Cannot assign " + LivingLatexRoleEligibility.RoleLabel(__instance) + ": " + reason,
                pawn,
                MessageTypeDefOf.RejectInput,
                false);

            return false;
        }
    }

    // UI guard: patch compatible boolean CanAssign... checks so invalid
    // pawns are disabled earlier in the appointment flow when vanilla 1.6
    // exposes such a method. If no such method exists, the Assign guard and
    // the existing controller fallback still protect the role.
    [HarmonyPatch]
    public static class Patch_LivingLatex_PreceptRoleSingle_CanAssign
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            Type type = typeof(Precept_RoleSingle);

            return type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(m =>
                    m.ReturnType == typeof(bool) &&
                    m.Name.IndexOf("assign", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    m.GetParameters().Any(p => p.ParameterType == typeof(Pawn)));
        }

        static void Postfix(object __instance, object[] __args, ref bool __result)
        {
            if (!__result || !LivingLatexRoleEligibility.IsLivingLatexRole(__instance))
                return;

            Pawn pawn = __args?.OfType<Pawn>().FirstOrDefault();
            string reason;
            if (!LivingLatexRoleEligibility.CanAppointNow(pawn, out reason))
                __result = false;
        }
    }

    [StaticConstructorOnStartup]
    public static class LivingLatexRoleGuardDiagnostics
    {
        static LivingLatexRoleGuardDiagnostics()
        {
            if (!Prefs.DevMode)
                return;

            try
            {
                Type type = typeof(Precept_RoleSingle);
                int assignCount = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .Count(m => m.Name == "Assign" &&
                                m.GetParameters().Any(p => p.ParameterType == typeof(Pawn)));

                int canAssignCount = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .Count(m => m.ReturnType == typeof(bool) &&
                                m.Name.IndexOf("assign", StringComparison.OrdinalIgnoreCase) >= 0 &&
                                m.GetParameters().Any(p => p.ParameterType == typeof(Pawn)));

                Log.Message("[Living Latex] v0.7a role guard discovered " +
                            assignCount + " Assign method(s) and " +
                            canAssignCount + " boolean assignment-check method(s).");
            }
            catch (Exception ex)
            {
                Log.Warning("[Living Latex] v0.7a role-guard diagnostic failed safely: " + ex.Message);
            }
        }
    }
}

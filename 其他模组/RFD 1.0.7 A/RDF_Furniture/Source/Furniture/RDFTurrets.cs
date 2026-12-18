using System;
using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;

namespace RDF.Furniture
{
    public static class RDFTurretUtility
    {
        private const string RJWPackageId = "rim.job.world";
        private const string RandomRapeMentalStateDefName = "RandomRape";

        public static bool IsAdultHumanlikeOrAnimal(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.health == null || pawn.RaceProps == null)
            {
                return false;
            }

            if (pawn.RaceProps.IsMechanoid)
            {
                return false;
            }

            if (!pawn.RaceProps.Humanlike && !pawn.RaceProps.Animal)
            {
                return false;
            }

            return (pawn.DevelopmentalStage & DevelopmentalStage.Adult) != 0;
        }

        public static bool IsAdultHumanlikeOrMech(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.health == null || pawn.RaceProps == null)
            {
                return false;
            }

            if (pawn.RaceProps.IsMechanoid)
            {
                return true;
            }

            return pawn.RaceProps.Humanlike
                && (pawn.DevelopmentalStage & DevelopmentalStage.Adult) != 0;
        }

        public static void ApplyArousalPulse(Pawn pawn)
        {
            if (!IsAdultHumanlikeOrAnimal(pawn))
            {
                return;
            }

            ForceRJWSexNeedToExtremeHorny(pawn);

            TryStartRJWRandomRapeMentalState(pawn);
            MarkPawnGraphicsDirty(pawn);
        }

        private static void ForceRJWSexNeedToExtremeHorny(Pawn pawn)
        {
            if (pawn == null || pawn.needs == null || pawn.needs.AllNeeds == null)
            {
                return;
            }

            List<Need> needs = pawn.needs.AllNeeds;
            for (int i = 0; i < needs.Count; i++)
            {
                Need need = needs[i];
                if (need == null) continue;

                string typeName = need.GetType().FullName ?? string.Empty;
                string defName = need.def == null ? string.Empty : (need.def.defName ?? string.Empty);

                bool looksLikeRJWSexNeed = typeName.Equals("rjw.Need_Sex", StringComparison.Ordinal)
                    || typeName.EndsWith(".Need_Sex", StringComparison.Ordinal)
                    || (ModsConfig.IsActive(RJWPackageId)
                        && (defName.Equals("Sex", StringComparison.OrdinalIgnoreCase)
                            || defName.Equals("SexNeed", StringComparison.OrdinalIgnoreCase)
                            || defName.IndexOf("RJW", StringComparison.OrdinalIgnoreCase) >= 0
                               && defName.IndexOf("Sex", StringComparison.OrdinalIgnoreCase) >= 0));

                if (!looksLikeRJWSexNeed) continue;

                // RJW's need is satisfaction: low = frustrated/horny, high = satisfied.
                // Put it near empty rather than exactly zero to avoid edge cases in mods
                // that special-case a zeroed need.
                need.CurLevel = Mathf.Min(need.CurLevel, 0.01f);
            }
        }

        private static bool TryStartRJWRandomRapeMentalState(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || !ModsConfig.IsActive(RJWPackageId)
                || pawn.mindState == null || pawn.mindState.mentalStateHandler == null)
            {
                return false;
            }

            MentalStateDef stateDef = DefDatabase<MentalStateDef>.GetNamedSilentFail(RandomRapeMentalStateDefName);
            if (stateDef == null)
            {
                return false;
            }

            if (pawn.MentalStateDef == stateDef)
            {
                return true;
            }

            object handler = pawn.mindState.mentalStateHandler;
            MethodInfo[] methods = handler.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (int m = 0; m < methods.Length; m++)
            {
                MethodInfo method = methods[m];
                if (method == null || method.Name != "TryStartMentalState") continue;

                ParameterInfo[] parameters = method.GetParameters();
                if (parameters.Length == 0 || parameters[0].ParameterType != typeof(MentalStateDef)) continue;

                try
                {
                    object[] args = new object[parameters.Length];
                    for (int i = 0; i < parameters.Length; i++)
                    {
                        ParameterInfo p = parameters[i];
                        Type parameterType = p.ParameterType;

                        if (i == 0)
                        {
                            args[i] = stateDef;
                        }
                        else if (parameterType == typeof(string))
                        {
                            args[i] = "RDF arousal turret overload";
                        }
                        else if (parameterType == typeof(bool))
                        {
                            string n = p.Name ?? string.Empty;
                            args[i] = n.IndexOf("forceWake", StringComparison.OrdinalIgnoreCase) >= 0;
                        }
                        else if (parameterType == typeof(Pawn))
                        {
                            args[i] = null;
                        }
                        else if (p.HasDefaultValue)
                        {
                            args[i] = p.DefaultValue;
                        }
                        else if (parameterType.IsValueType)
                        {
                            args[i] = Activator.CreateInstance(parameterType);
                        }
                        else
                        {
                            args[i] = null;
                        }
                    }

                    object result = method.Invoke(handler, args);
                    if (!(result is bool) || (bool)result)
                    {
                        return pawn.MentalStateDef == stateDef || !(result is bool) || (bool)result;
                    }
                }
                catch
                {
                    // Try the next overload. This deliberately stays silent so one
                    // RJW/RimWorld signature difference cannot spam the log per shot.
                }
            }

            return pawn.MentalStateDef == stateDef;
        }

        public static void ApplyCoatingHit(Pawn pawn)
        {
            if (!IsAdultHumanlikeOrMech(pawn))
            {
                return;
            }

            RDFConstrainingDollCoatingUtility.AddStage(pawn);
            MarkPawnGraphicsDirty(pawn);
        }

        private static void MarkPawnGraphicsDirty(Pawn pawn)
        {
            if (pawn == null) return;
            PortraitsCache.SetDirty(pawn);
            GlobalTextureAtlasManager.TryMarkPawnFrameSetDirty(pawn);
        }
    }

    public class Projectile_RDFArousalPulse : Bullet
    {
        protected override void Impact(Thing hitThing, bool blockedByShield = false)
        {
            Pawn pawn = hitThing as Pawn;
            if (pawn != null)
            {
                RDFTurretUtility.ApplyArousalPulse(pawn);
            }
            base.Impact(hitThing, blockedByShield);
        }
    }

    public class Projectile_RDFCoatingBurst : Bullet
    {
        protected override void Impact(Thing hitThing, bool blockedByShield = false)
        {
            Pawn pawn = hitThing as Pawn;
            if (pawn != null)
            {
                RDFTurretUtility.ApplyCoatingHit(pawn);
            }
            base.Impact(hitThing, blockedByShield);
        }
    }
}

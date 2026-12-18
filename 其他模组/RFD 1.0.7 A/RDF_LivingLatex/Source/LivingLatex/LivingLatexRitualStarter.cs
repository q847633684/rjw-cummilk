#nullable disable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;

namespace LivingLatex
{
    public sealed class CompProperties_LivingLatexRitualStarter : CompProperties
    {
        public CompProperties_LivingLatexRitualStarter()
        {
            compClass = typeof(CompLivingLatexRitualStarter);
        }
    }

    public sealed class CompLivingLatexRitualStarter : ThingComp
    {
        private const string FirstBondingDefName = "LL_Ritual_FirstBonding";
        private const string CommunionDefName = "LL_Ritual_LatexCommunion";

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo gizmo in base.CompGetGizmosExtra())
                yield return gizmo;

            if (!ModsConfig.IdeologyActive || parent == null || !parent.Spawned || parent.Faction != Faction.OfPlayer)
                yield break;

            Precept_Ritual firstBonding = FindPlayerRitual(FirstBondingDefName);
            Precept_Ritual communion = FindPlayerRitual(CommunionDefName);

            if (firstBonding != null)
                yield return MakeStartCommand(firstBonding, "Start First Bonding", "Begin First Bonding using this Living Latex furnishing as the ritual focus.", "UI/Ideology/FirstBonding");

            if (communion != null)
                yield return MakeStartCommand(communion, "Start Latex Communion", "Begin Latex Communion using this Living Latex furnishing as the ritual focus.", "UI/Ideology/LatexCommunion");
        }

        private Command_Action MakeStartCommand(Precept_Ritual ritual, string label, string desc, string iconPath)
        {
            Texture2D icon = ContentFinder<Texture2D>.Get(iconPath, false) ?? BaseContent.BadTex;

            Command_Action command = new Command_Action
            {
                defaultLabel = label,
                defaultDesc = desc,
                icon = icon,
                action = delegate
                {
                    if (!TryOpenBeginRitualDialog(ritual, parent))
                    {
                        Messages.Message(
                            "Living Latex could not open RimWorld's ritual setup dialog for this building. Check the log for the [Living Latex] v0.6d diagnostic line.",
                            MessageTypeDefOf.RejectInput,
                            false);
                    }
                }
            };

            return command;
        }

        private static Precept_Ritual FindPlayerRitual(string defName)
        {
            HashSet<object> ideos = new HashSet<object>(ReferenceEqualityComparer.Instance);

            foreach (Pawn pawn in PawnsFinder.All_AliveOrDead)
            {
                if (pawn == null || pawn.Faction != Faction.OfPlayer || pawn.Ideo == null)
                    continue;

                ideos.Add(pawn.Ideo);
            }

            foreach (object ideo in ideos)
            {
                foreach (object precept in EnumerateMembersContaining(ideo, "precept"))
                {
                    if (precept is Precept_Ritual ritual && ritual.def?.defName == defName)
                        return ritual;
                }
            }

            return null;
        }

        private static bool TryOpenBeginRitualDialog(Precept_Ritual ritual, Thing focus)
        {
            if (ritual == null)
            {
                Log.Error("[Living Latex] v0.6d cannot start ritual: ritual is null.");
                return false;
            }

            if (focus == null || !focus.Spawned || focus.Map == null)
            {
                Log.Error("[Living Latex] v0.6d cannot start ritual: ritual focus is null or not spawned on a map.");
                return false;
            }

            try
            {
                // RimWorld 1.6 already owns the complete ritual setup flow.
                // Let vanilla select any applicable obligation, build the role-assignment
                // dialog, validate participants/roles, calculate quality, and invoke
                // RitualBehaviorWorker.TryExecuteOn with the current API signature.
                ritual.ShowRitualBeginWindow(new TargetInfo(focus));
                return true;
            }
            catch (Exception ex)
            {
                Log.Error(
                    "[Living Latex] v0.6d failed to open RimWorld's native ritual setup dialog for " +
                    (ritual.def?.defName ?? ritual.Label) + ": " + ex);
                return false;
            }
        }

        private static IEnumerable<object> EnumerateMembersContaining(object owner, string fragment)
        {
            if (owner == null)
                yield break;

            string wanted = fragment.ToLowerInvariant();
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            foreach (FieldInfo field in owner.GetType().GetFields(flags))
            {
                if (!field.Name.ToLowerInvariant().Contains(wanted))
                    continue;

                object value = null;
                try { value = field.GetValue(owner); } catch { }

                if (value is IEnumerable enumerable && !(value is string))
                {
                    foreach (object item in enumerable)
                        if (item != null)
                            yield return item;
                }
            }

            foreach (PropertyInfo prop in owner.GetType().GetProperties(flags))
            {
                if (!prop.CanRead || prop.GetIndexParameters().Length != 0 ||
                    !prop.Name.ToLowerInvariant().Contains(wanted))
                    continue;

                object value = null;
                try { value = prop.GetValue(owner, null); } catch { }

                if (value is IEnumerable enumerable && !(value is string))
                {
                    foreach (object item in enumerable)
                        if (item != null)
                            yield return item;
                }
            }
        }

        private sealed class ReferenceEqualityComparer : IEqualityComparer<object>
        {
            public static readonly ReferenceEqualityComparer Instance = new ReferenceEqualityComparer();

            public new bool Equals(object x, object y)
            {
                return ReferenceEquals(x, y);
            }

            public int GetHashCode(object obj)
            {
                return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
            }
        }
    }
}

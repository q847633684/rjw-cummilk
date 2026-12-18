using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using Verse;
using Verse.Sound;

namespace RDF.Storytellers
{
    [StaticConstructorOnStartup]
    public static class StorytellerCommentaryPatch
    {
        private const string HarmonyId = "rdf.storytellers.commentary";
        private static readonly List<TrackedEvent> ActiveEvents = new List<TrackedEvent>();
        private static int lastCommentTick = -99999999;
        private static bool installed;

        private static readonly HashSet<string> SupportedStartEvents = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "RaidEnemy",
            "RDF_PinkLatexFogIncident",
            "RDF_BlackLatexFogIncident",
            "RDF_LatexFlooding",
            "RDF_LatexGeysers",
            "RDF_CreatureMigration",
            "RDF_DollMigration",
            "RDF_DollRaid",
            "RDF_FacehuggerInfestation",
            "RDF_WigglerInfestation",
            "RDF_FeralPulseIncident",
            "MeteoriteImpact",
            "ResourcePodCrash",
            "TraderCaravanArrival",
            // Reserved for future RDF Events builds.
            "RDF_DronePulseIncident",
            "RDF_Mimic"
        };

        static StorytellerCommentaryPatch()
        {
            TryInstall();
        }

        private static void TryInstall()
        {
            try
            {
                Type harmonyType = FindType("HarmonyLib.Harmony");
                Type harmonyMethodType = FindType("HarmonyLib.HarmonyMethod");
                if (harmonyType == null || harmonyMethodType == null)
                {
                    Log.Warning("[RDF Storytellers] Commentary disabled: Harmony was not found. The storytellers themselves still work.");
                    return;
                }

                object harmony = Activator.CreateInstance(harmonyType, new object[] { HarmonyId });
                MethodInfo patchMethod = FindHarmonyPatchMethod(harmonyType, harmonyMethodType);
                if (harmony == null || patchMethod == null)
                {
                    Log.Warning("[RDF Storytellers] Commentary disabled: Harmony.Patch could not be resolved.");
                    return;
                }

                MethodInfo incidentTryExecute = typeof(IncidentWorker).GetMethod(
                    "TryExecute",
                    BindingFlags.Instance | BindingFlags.Public,
                    null,
                    new[] { typeof(IncidentParms) },
                    null);
                PatchPostfix(harmony, patchMethod, harmonyMethodType, incidentTryExecute, nameof(IncidentTryExecutePostfix));

                MethodInfo gameConditionEnd = typeof(GameCondition).GetMethod(
                    "End",
                    BindingFlags.Instance | BindingFlags.Public,
                    null,
                    Type.EmptyTypes,
                    null);
                PatchPostfix(harmony, patchMethod, harmonyMethodType, gameConditionEnd, nameof(GameConditionEndPostfix));

                // RDF Events is optional. These runtime patches are only installed when its types exist.
                PatchOptionalRuntimeMethod(harmony, patchMethod, harmonyMethodType,
                    "RDF.Events.Migration.MapComponent_RDFCreatureMigration", "Clear", nameof(RDFComponentEndPostfix));
                PatchOptionalRuntimeMethod(harmony, patchMethod, harmonyMethodType,
                    "RDF.Events.Migration.MapComponent_RDFDollMigration", "Clear", nameof(RDFComponentEndPostfix));
                PatchOptionalRuntimeMethod(harmony, patchMethod, harmonyMethodType,
                    "RDF.Events.Flooding.MapComponent_RDFLatexFloodTracker", "Cancel", nameof(RDFComponentEndPostfix));
                PatchOptionalRuntimeMethod(harmony, patchMethod, harmonyMethodType,
                    "RDF.Events.Raids.MapComponent_RDFDollRaid", "PruneRaidPawns", nameof(RDFComponentEndPostfix));

                installed = incidentTryExecute != null;
                if (installed)
                {
                    Log.Message("[RDF Storytellers] v0.5b voice-volume commentary installed; TPS pass 4 raid watcher gate active.");
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Storytellers] Commentary patch failed: " + ex);
            }
        }

        private static void PatchOptionalRuntimeMethod(object harmony, MethodInfo patchMethod, Type harmonyMethodType,
            string typeName, string methodName, string postfixName)
        {
            Type type = FindType(typeName);
            if (type == null)
            {
                return;
            }

            MethodInfo target = type.GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            PatchPostfix(harmony, patchMethod, harmonyMethodType, target, postfixName);
        }

        private static void PatchPostfix(object harmony, MethodInfo patchMethod, Type harmonyMethodType,
            MethodInfo target, string postfixName)
        {
            if (target == null)
            {
                return;
            }

            MethodInfo postfixMethod = typeof(StorytellerCommentaryPatch).GetMethod(
                postfixName,
                BindingFlags.Static | BindingFlags.Public);
            if (postfixMethod == null)
            {
                return;
            }

            object postfix = Activator.CreateInstance(harmonyMethodType, new object[] { postfixMethod });
            patchMethod.Invoke(harmony, new object[] { target, null, postfix, null, null });
        }

        private static MethodInfo FindHarmonyPatchMethod(Type harmonyType, Type harmonyMethodType)
        {
            MethodInfo[] methods = harmonyType.GetMethods(BindingFlags.Instance | BindingFlags.Public);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo method = methods[i];
                if (method.Name != "Patch")
                {
                    continue;
                }

                ParameterInfo[] parameters = method.GetParameters();
                if (parameters.Length == 5
                    && parameters[0].ParameterType == typeof(MethodBase)
                    && parameters[1].ParameterType == harmonyMethodType
                    && parameters[2].ParameterType == harmonyMethodType
                    && parameters[3].ParameterType == harmonyMethodType
                    && parameters[4].ParameterType == harmonyMethodType)
                {
                    return method;
                }
            }

            return null;
        }

        public static void IncidentTryExecutePostfix(IncidentWorker __instance, bool __result, object[] __args)
        {
            if (!installed || !__result || __instance == null)
            {
                return;
            }

            IncidentDef incidentDef = ResolveIncidentDef(__instance);
            if (incidentDef == null || !SupportedStartEvents.Contains(incidentDef.defName))
            {
                return;
            }

            Map map = null;
            if (__args != null && __args.Length > 0)
            {
                IncidentParms parms = __args[0] as IncidentParms;
                if (parms != null)
                {
                    map = parms.target as Map;
                }
            }

            NotifyStart(incidentDef.defName, map);
        }

        public static void GameConditionEndPostfix(GameCondition __instance)
        {
            if (!installed || __instance == null || __instance.def == null)
            {
                return;
            }

            switch (__instance.def.defName)
            {
                case "RDF_PinkLatexFog":
                    NotifyEnd("RDF_PinkLatexFogIncident", null);
                    break;
                case "RDF_BlackLatexFog":
                    NotifyEnd("RDF_BlackLatexFogIncident", null);
                    break;
                case "RDF_FeralPulse":
                    NotifyEnd("RDF_FeralPulseIncident", null);
                    break;
            }
        }

        public static void RDFComponentEndPostfix(object __instance)
        {
            if (!installed || __instance == null)
            {
                return;
            }

            string typeName = __instance.GetType().FullName ?? string.Empty;
            if (typeName == "RDF.Events.Migration.MapComponent_RDFCreatureMigration")
            {
                NotifyEnd("RDF_CreatureMigration", ResolveMapFromComponent(__instance));
                return;
            }

            if (typeName == "RDF.Events.Migration.MapComponent_RDFDollMigration")
            {
                NotifyEnd("RDF_DollMigration", ResolveMapFromComponent(__instance));
                return;
            }

            if (typeName == "RDF.Events.Flooding.MapComponent_RDFLatexFloodTracker")
            {
                NotifyEnd("RDF_LatexFlooding", ResolveMapFromComponent(__instance));
                return;
            }

            if (typeName == "RDF.Events.Raids.MapComponent_RDFDollRaid")
            {
                // PruneRaidPawns runs frequently. Only finish once its internal list is empty.
                object listObject = GetFieldValue(__instance, "raidPawns");
                ICollection collection = listObject as ICollection;
                if (collection == null || collection.Count == 0)
                {
                    NotifyEnd("RDF_DollRaid", ResolveMapFromComponent(__instance));
                }
            }
        }

        public static void NotifyStart(string eventDefName, Map map)
        {
            if (string.IsNullOrEmpty(eventDefName))
            {
                return;
            }

            TrackIfEndSupported(eventDefName, map);
            TryComment(eventDefName, false);
        }

        public static void NotifyEnd(string eventDefName, Map map)
        {
            TrackedEvent tracked = FindTracked(eventDefName, map);
            if (tracked == null)
            {
                return;
            }

            ActiveEvents.Remove(tracked);
            TryComment(eventDefName, true);
        }

        private static void TrackIfEndSupported(string eventDefName, Map map)
        {
            if (!SupportsEndTracking(eventDefName))
            {
                return;
            }

            // Do not stack duplicate tracking records for the same event/map.
            for (int i = 0; i < ActiveEvents.Count; i++)
            {
                TrackedEvent existing = ActiveEvents[i];
                if (existing.EventDefName == eventDefName && (map == null || existing.Map == map))
                {
                    existing.StartTick = CurrentTick;
                    return;
                }
            }

            ActiveEvents.Add(new TrackedEvent
            {
                EventDefName = eventDefName,
                Map = map,
                StartTick = CurrentTick
            });
        }

        private static bool SupportsEndTracking(string eventDefName)
        {
            return eventDefName == "RaidEnemy"
                || eventDefName == "RDF_PinkLatexFogIncident"
                || eventDefName == "RDF_BlackLatexFogIncident"
                || eventDefName == "RDF_LatexFlooding"
                || eventDefName == "RDF_CreatureMigration"
                || eventDefName == "RDF_DollMigration"
                || eventDefName == "RDF_DollRaid"
                || eventDefName == "RDF_FeralPulseIncident"
                || eventDefName == "RDF_DronePulseIncident"
                || eventDefName == "RDF_Mimic";
        }

        private static TrackedEvent FindTracked(string eventDefName, Map map)
        {
            for (int i = 0; i < ActiveEvents.Count; i++)
            {
                TrackedEvent tracked = ActiveEvents[i];
                if (!string.Equals(tracked.EventDefName, eventDefName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (map == null || tracked.Map == null || tracked.Map == map)
                {
                    return tracked;
                }
            }

            return null;
        }

        internal static bool HasTrackedRaid(Map map)
        {
            return FindTracked("RaidEnemy", map) != null;
        }

        private static void TryComment(string eventDefName, bool ending)
        {
            RDFStorytellerSettings settings = RDFStorytellerMod.Settings;
            if (settings == null)
            {
                settings = new RDFStorytellerSettings();
            }

            if (!settings.commentaryEnabled
                || (ending && !settings.endComments)
                || (!ending && !settings.startComments))
            {
                return;
            }

            string storyteller = CurrentStorytellerDefName;
            if (string.IsNullOrEmpty(storyteller))
            {
                return;
            }

            bool rdfStoryteller = storyteller == "RDF_PlayDrone" || storyteller == "RDF_Mistress";
            if (!rdfStoryteller && !settings.vanillaStorytellerComments)
            {
                return;
            }

            string[] lines;
            if (!StorytellerCommentaryDatabase.TryGetLines(storyteller, eventDefName, ending, out lines))
            {
                return;
            }

            int cooldownTicks = MathfMax(0, (int)(settings.cooldownHours * 2500f));
            if (CurrentTick - lastCommentTick < cooldownTicks)
            {
                return;
            }

            float chance = Clamp01(settings.commentChance);
            if (chance < 1f && Rand.Value > chance)
            {
                return;
            }

            int lineIndex = 0;
            if (lines.Length > 1)
            {
                lineIndex = (int)(Rand.Value * lines.Length);
                if (lineIndex >= lines.Length)
                {
                    lineIndex = lines.Length - 1;
                }
            }
            string line = lines[lineIndex];
            if (string.IsNullOrEmpty(line))
            {
                return;
            }

            Messages.Message(SpeakerPrefix(storyteller) + line, MessageTypeDefOf.NeutralEvent, false);

            if (settings.voiceLinesEnabled && rdfStoryteller)
            {
                TryPlayVoice(storyteller, eventDefName, ending, lineIndex);
            }

            lastCommentTick = CurrentTick;
        }


        private static void TryPlayVoice(string storytellerDefName, string eventDefName, bool ending, int lineIndex)
        {
            try
            {
                string soundDefName = StorytellerCommentaryDatabase.VoiceDefName(
                    storytellerDefName, eventDefName, ending, lineIndex);
                if (string.IsNullOrEmpty(soundDefName))
                {
                    return;
                }

                SoundDef sound = DefDatabase<SoundDef>.GetNamedSilentFail(soundDefName);
                if (sound != null)
                {
                    RDFStorytellerSettings settings = RDFStorytellerMod.Settings;
                    float volumeFactor = settings != null ? settings.voiceVolume : 1.50f;
                    ApplyVoiceVolume(sound, volumeFactor);
                    sound.PlayOneShotOnCamera();
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Storytellers] Voice line failed: " + ex.Message);
            }
        }

        private static void ApplyVoiceVolume(SoundDef sound, float volumeFactor)
        {
            if (sound == null || sound.subSounds == null)
            {
                return;
            }

            // All RDF storyteller SoundDefs use 28 as their v0.4c baseline.
            // Recalculate from that fixed baseline each time so moving the slider
            // never compounds volume changes across multiple comments.
            float clamped = UnityEngine.Mathf.Clamp(volumeFactor, 0.50f, 2.00f);
            float scaled = 28f * clamped;
            for (int i = 0; i < sound.subSounds.Count; i++)
            {
                SubSoundDef sub = sound.subSounds[i];
                if (sub != null)
                {
                    sub.volumeRange = new FloatRange(scaled, scaled);
                }
            }
        }

        private static string SpeakerPrefix(string storytellerDefName)
        {
            switch (storytellerDefName)
            {
                case "RDF_PlayDrone":
                    return "RDF_ST_Speaker_PlayDrone".Translate();
                case "RDF_Mistress":
                    return "RDF_ST_Speaker_Mistress".Translate();
                case "Cassandra":
                    return "RDF_ST_Speaker_Cassandra".Translate();
                case "Phoebe":
                    return "RDF_ST_Speaker_Phoebe".Translate();
                case "Randy":
                case "Randy_Random":
                    return "RDF_ST_Speaker_Randy".Translate();
                default:
                    return string.Empty;
            }
        }

        private static IncidentDef ResolveIncidentDef(IncidentWorker worker)
        {
            object value = GetFieldValue(worker, "def");
            if (value is IncidentDef)
            {
                return (IncidentDef)value;
            }

            PropertyInfo property = worker.GetType().GetProperty("def", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (property != null)
            {
                return property.GetValue(worker, null) as IncidentDef;
            }

            return null;
        }

        private static Map ResolveMapFromComponent(object component)
        {
            object value = GetFieldValue(component, "map");
            return value as Map;
        }

        private static object GetFieldValue(object instance, string fieldName)
        {
            if (instance == null)
            {
                return null;
            }

            Type type = instance.GetType();
            while (type != null)
            {
                FieldInfo field = type.GetField(fieldName,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (field != null)
                {
                    return field.GetValue(instance);
                }

                type = type.BaseType;
            }

            return null;
        }

        private static Type FindType(string fullName)
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type type = assemblies[i].GetType(fullName, false);
                if (type != null)
                {
                    return type;
                }
            }

            return null;
        }

        private static string CurrentStorytellerDefName
        {
            get
            {
                try
                {
                    return Find.Storyteller != null && Find.Storyteller.def != null
                        ? Find.Storyteller.def.defName
                        : null;
                }
                catch
                {
                    return null;
                }
            }
        }

        private static int CurrentTick
        {
            get
            {
                return Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            }
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }

        private static int MathfMax(int a, int b)
        {
            return a > b ? a : b;
        }

        private sealed class TrackedEvent
        {
            public string EventDefName;
            public Map Map;
            public int StartTick;
        }
    }

    // Vanilla raid-end watcher. This intentionally only tracks RaidEnemy records that
    // were successfully fired while commentary was active; it does not alter raid AI.
    public class GameComponent_RDFStorytellerCommentary : GameComponent
    {
        private const int CheckInterval = 300;
        private int nextCheckTick;

        public GameComponent_RDFStorytellerCommentary(Game game)
        {
        }

        public override void GameComponentTick()
        {
            base.GameComponentTick();

            if (Find.TickManager == null || Find.TickManager.TicksGame < nextCheckTick)
            {
                return;
            }

            nextCheckTick = Find.TickManager.TicksGame + CheckInterval;
            CheckVanillaRaidEnd();
        }

        private static void CheckVanillaRaidEnd()
        {
            // We deliberately ask the patch to end RaidEnemy only when the current map has
            // no active, standing hostile-faction pawns. If another hostile faction is still
            // fighting, the commentary waits rather than declaring victory too early.
            Map map = Find.CurrentMap;
            if (map == null || map.mapPawns == null)
            {
                return;
            }

            // The watcher used to scan every pawn on the current map every 300 ticks,
            // even when RDF had no active vanilla raid to finish. Skip the map-wide scan
            // entirely unless RaidEnemy is actually being tracked for this map.
            if (!StorytellerCommentaryPatch.HasTrackedRaid(map))
            {
                return;
            }

            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (pawn == null || pawn.Dead || pawn.Downed || pawn.Faction == null)
                {
                    continue;
                }

                if (pawn.Faction.HostileTo(Faction.OfPlayer))
                {
                    return;
                }
            }

            StorytellerCommentaryPatch.NotifyEnd("RaidEnemy", map);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref nextCheckTick, "rdfStorytellerCommentaryNextCheckTick", 0);
        }
    }
}

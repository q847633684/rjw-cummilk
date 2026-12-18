using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimWorld;
using Verse;

namespace RDF.Storytellers
{
    /// <summary>
    /// RDF-only replacement for vanilla StrangerInBlackJoin.
    /// The vanilla incident remains untouched for every non-RDF storyteller.
    /// RJW and Living Latex are resolved only through DefDatabase/runtime data,
    /// so the storyteller mod keeps no compile-time dependency on either mod.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class RDFFutaInBlackPatch
    {
        private const string HarmonyId = "rdf.storytellers.futainblack";
        private const string TargetIncidentDefName = "StrangerInBlackJoin";
        private static bool installed;
        private static bool warnedMissingContent;

        static RDFFutaInBlackPatch()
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
                    Log.Warning("[RDF Storytellers] Futa in Black disabled: Harmony was not found.");
                    return;
                }

                object harmony = Activator.CreateInstance(harmonyType, new object[] { HarmonyId });
                MethodInfo patchMethod = FindHarmonyPatchMethod(harmonyType, harmonyMethodType);
                MethodInfo target = typeof(IncidentWorker).GetMethod(
                    "TryExecute",
                    BindingFlags.Instance | BindingFlags.Public,
                    null,
                    new[] { typeof(IncidentParms) },
                    null);

                MethodInfo prefixMethod = typeof(RDFFutaInBlackPatch).GetMethod(
                    nameof(IncidentTryExecutePrefix), BindingFlags.Static | BindingFlags.Public);
                MethodInfo postfixMethod = typeof(RDFFutaInBlackPatch).GetMethod(
                    nameof(IncidentTryExecutePostfix), BindingFlags.Static | BindingFlags.Public);

                if (harmony == null || patchMethod == null || target == null || prefixMethod == null || postfixMethod == null)
                {
                    Log.Warning("[RDF Storytellers] Futa in Black disabled: incident patch target could not be resolved.");
                    return;
                }

                object prefix = Activator.CreateInstance(harmonyMethodType, new object[] { prefixMethod });
                object postfix = Activator.CreateInstance(harmonyMethodType, new object[] { postfixMethod });
                patchMethod.Invoke(harmony, new object[] { target, prefix, postfix, null, null });
                installed = true;
                Log.Message("[RDF Storytellers] v0.5b RDF Futa in Black substitution installed (colony ideology sync).");
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Storytellers] Futa in Black patch failed: " + ex);
            }
        }

        public static void IncidentTryExecutePrefix(IncidentWorker __instance, object[] __args, ref FutaInBlackState __state)
        {
            __state = null;
            if (!installed || __instance == null || !FeatureEnabled)
            {
                return;
            }

            IncidentDef def = ResolveIncidentDef(__instance);
            if (def == null || !string.Equals(def.defName, TargetIncidentDefName, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string storyteller = CurrentStorytellerDefName;
            if (!IsRDFStoryteller(storyteller))
            {
                return;
            }

            if (!RequiredContentAvailable())
            {
                if (!warnedMissingContent)
                {
                    warnedMissingContent = true;
                    Log.Warning("[RDF Storytellers] RDF storyteller triggered Man in Black, but RJW and/or Living Latex defs were missing. Falling back to vanilla Man in Black.");
                }
                return;
            }

            Map map = ResolveTargetMap(__args);
            if (map == null)
            {
                return;
            }

            FutaInBlackState state = new FutaInBlackState();
            state.Active = true;
            state.IncidentDef = def;
            state.Map = map;
            state.StorytellerDefName = storyteller;
            state.ExistingPlayerPawnIds = new HashSet<int>(
                map.mapPawns.AllPawnsSpawned
                    .Where(p => p != null && p.Faction == Faction.OfPlayer)
                    .Select(p => p.thingIDNumber));

            // IncidentDef fields are temporarily changed only around this one execution.
            // This keeps every non-RDF storyteller's normal Man in Black behavior intact.
            state.FixedGenderField = FindField(typeof(IncidentDef), "pawnFixedGender");
            state.LetterLabelField = FindField(typeof(IncidentDef), "letterLabel");
            state.LetterTextField = FindField(typeof(IncidentDef), "letterText");

            if (state.FixedGenderField != null)
            {
                state.OriginalFixedGender = state.FixedGenderField.GetValue(def);
                state.FixedGenderField.SetValue(def, Gender.Female);
            }
            if (state.LetterLabelField != null)
            {
                state.OriginalLetterLabel = state.LetterLabelField.GetValue(def);
                state.LetterLabelField.SetValue(def, "Futa in black");
            }
            if (state.LetterTextField != null)
            {
                state.OriginalLetterText = state.LetterTextField.GetValue(def);
                state.LetterTextField.SetValue(def,
                    "Sensing trouble, a mysterious rescuer in glossy black living latex has arrived.\n\nWill she be able to set things right?");
            }

            __state = state;
        }

        public static void IncidentTryExecutePostfix(bool __result, FutaInBlackState __state)
        {
            if (__state == null || !__state.Active)
            {
                return;
            }

            try
            {
                RestoreIncidentDef(__state);

                if (!__result || __state.Map == null)
                {
                    return;
                }

                Pawn pawn = FindNewPlayerPawn(__state);
                if (pawn == null)
                {
                    Log.Warning("[RDF Storytellers] Futa in Black incident succeeded, but the newly joined pawn could not be identified. No pawn changes were applied.");
                    return;
                }

                CustomizePawn(pawn);
                Log.Message("[RDF Storytellers] Futa in Black substituted for StrangerInBlack under " + __state.StorytellerDefName + ".");

                // Commentary is a separate, optional presentation layer. It only fires after
                // successful RDF customization, so a dependency fallback never gets an RDF line.
                StorytellerCommentaryPatch.NotifyStart("RDF_FutaInBlack", __state.Map);
            }
            catch (Exception ex)
            {
                try { RestoreIncidentDef(__state); } catch { }
                Log.Warning("[RDF Storytellers] Futa in Black customization failed: " + ex);
            }
        }

        private static void CustomizePawn(Pawn pawn)
        {
            if (pawn == null)
            {
                return;
            }

            ConfigureBackstories(pawn);
            ConfigureTraits(pawn);
            ConfigureSkills(pawn);
            ConfigureLivingLatexApparel(pawn);
            ConfigureRJWAnatomy(pawn);
            ConfigureLivingLatexCompletion(pawn);
            ConfigureColonyIdeology(pawn);
        }

        private static void ConfigureColonyIdeology(Pawn pawn)
        {
            if (pawn == null || !ModsConfig.IdeologyActive || Faction.OfPlayer == null)
            {
                return;
            }

            Ideo colonyIdeo = null;
            try
            {
                colonyIdeo = Faction.OfPlayer.ideos != null
                    ? Faction.OfPlayer.ideos.PrimaryIdeo
                    : null;
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Storytellers] Futa in Black could not resolve the colony ideology: " + ex.Message);
                return;
            }

            if (colonyIdeo == null)
            {
                Log.Warning("[RDF Storytellers] Futa in Black ideology assignment skipped: player faction has no primary ideology.");
                return;
            }

            object tracker = GetFieldValue(pawn, "ideo");
            if (tracker == null)
            {
                PropertyInfo trackerProperty = pawn.GetType().GetProperty(
                    "ideo", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (trackerProperty != null)
                {
                    tracker = trackerProperty.GetValue(pawn, null);
                }
            }

            if (tracker == null)
            {
                Log.Warning("[RDF Storytellers] Futa in Black ideology assignment skipped: pawn ideology tracker was unavailable.");
                return;
            }

            try
            {
                MethodInfo selected = null;
                MethodInfo[] methods = tracker.GetType().GetMethods(
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo method = methods[i];
                    if (method.Name != "SetIdeo")
                    {
                        continue;
                    }

                    ParameterInfo[] parameters = method.GetParameters();
                    if (parameters.Length >= 1
                        && parameters[0].ParameterType.IsAssignableFrom(colonyIdeo.GetType()))
                    {
                        selected = method;
                        if (parameters.Length == 1)
                        {
                            break;
                        }
                    }
                }

                if (selected == null)
                {
                    Log.Warning("[RDF Storytellers] Futa in Black ideology assignment skipped: Pawn_IdeoTracker.SetIdeo could not be resolved.");
                    return;
                }

                ParameterInfo[] selectedParams = selected.GetParameters();
                object[] args = new object[selectedParams.Length];
                args[0] = colonyIdeo;
                for (int i = 1; i < selectedParams.Length; i++)
                {
                    if (selectedParams[i].HasDefaultValue)
                    {
                        args[i] = selectedParams[i].DefaultValue;
                    }
                    else if (selectedParams[i].ParameterType == typeof(bool))
                    {
                        args[i] = false;
                    }
                    else if (selectedParams[i].ParameterType.IsValueType)
                    {
                        args[i] = Activator.CreateInstance(selectedParams[i].ParameterType);
                    }
                    else
                    {
                        args[i] = null;
                    }
                }

                selected.Invoke(tracker, args);
                Log.Message("[RDF Storytellers] Futa in Black adopted colony ideology: " + colonyIdeo.name + ".");
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Storytellers] Futa in Black colony ideology assignment failed: " + ex.Message);
            }
        }

        private static void ConfigureBackstories(Pawn pawn)
        {
            if (pawn == null || pawn.story == null)
            {
                return;
            }

            BackstoryDef childhood = DefDatabase<BackstoryDef>.GetNamedSilentFail("RDF_FutaInBlackChildhood");
            BackstoryDef adulthood = DefDatabase<BackstoryDef>.GetNamedSilentFail("RDF_FutaInBlackAdulthood");
            if (childhood == null || adulthood == null)
            {
                Log.Warning("[RDF Storytellers] Futa in Black backstory fix skipped: dedicated RDF backstory defs were not found.");
                return;
            }

            bool childSet = SetBackstory(pawn.story, "Childhood", "childhood", childhood);
            bool adultSet = SetBackstory(pawn.story, "Adulthood", "adulthood", adulthood);
            if (!childSet || !adultSet)
            {
                Log.Warning("[RDF Storytellers] Futa in Black could not replace one or both generated backstories. Random modded work incapabilities may remain.");
                return;
            }

            // RimWorld caches disabled work types on Pawn. Backstory replacement happens
            // after vanilla pawn generation, so clear those caches before the pawn is used.
            ClearPawnWorkCapabilityCaches(pawn);

            // If work settings already exist, rebuild them now that the random backstory
            // restrictions are gone. This only affects the newly-created Futa in Black.
            try
            {
                if (pawn.workSettings != null)
                {
                    pawn.workSettings.EnableAndInitialize();
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Storytellers] Futa in Black work-setting refresh failed: " + ex.Message);
            }
        }

        private static bool SetBackstory(object storyTracker, string propertyName, string fieldName, BackstoryDef value)
        {
            if (storyTracker == null || value == null)
            {
                return false;
            }

            Type type = storyTracker.GetType();
            try
            {
                PropertyInfo property = type.GetProperty(propertyName,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (property != null && property.CanWrite && property.PropertyType.IsAssignableFrom(typeof(BackstoryDef)))
                {
                    property.SetValue(storyTracker, value, null);
                    return true;
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Storytellers] Could not set " + propertyName + " through its property: " + ex.Message);
            }

            try
            {
                FieldInfo field = FindField(type, fieldName);
                if (field != null && field.FieldType.IsAssignableFrom(typeof(BackstoryDef)))
                {
                    field.SetValue(storyTracker, value);
                    return true;
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Storytellers] Could not set " + propertyName + " through its backing field: " + ex.Message);
            }

            return false;
        }

        private static void ClearPawnWorkCapabilityCaches(Pawn pawn)
        {
            if (pawn == null)
            {
                return;
            }

            string[] cacheFields =
            {
                "cachedDisabledWorkTypes",
                "cachedDisabledWorkTypesPermanent",
                "cachedReasonsForDisabledWorkTypes"
            };

            for (int i = 0; i < cacheFields.Length; i++)
            {
                try
                {
                    FieldInfo field = FindField(typeof(Pawn), cacheFields[i]);
                    if (field != null)
                    {
                        field.SetValue(pawn, null);
                    }
                }
                catch (Exception ex)
                {
                    Log.Warning("[RDF Storytellers] Could not clear pawn work cache " + cacheFields[i] + ": " + ex.Message);
                }
            }
        }

        private static void ConfigureTraits(Pawn pawn)
        {
            if (pawn.story == null || pawn.story.traits == null)
            {
                return;
            }

            pawn.story.traits.allTraits.Clear();
            GainTrait(pawn, "Tough", 0);
            GainTrait(pawn, "Beauty", 2);
            GainTrait(pawn, "Nerves", 2);
        }

        private static void GainTrait(Pawn pawn, string defName, int degree)
        {
            TraitDef def = DefDatabase<TraitDef>.GetNamedSilentFail(defName);
            if (def != null)
            {
                pawn.story.traits.GainTrait(new Trait(def, degree));
            }
        }

        private static void ConfigureSkills(Pawn pawn)
        {
            if (pawn.skills == null)
            {
                return;
            }

            RaiseSkill(pawn, SkillDefOf.Shooting, 12);
            RaiseSkill(pawn, SkillDefOf.Melee, 8);
            RaiseSkill(pawn, SkillDefOf.Medicine, 10);
        }

        private static void RaiseSkill(Pawn pawn, SkillDef def, int minimum)
        {
            if (def == null)
            {
                return;
            }

            SkillRecord record = pawn.skills.GetSkill(def);
            if (record != null && record.Level < minimum)
            {
                record.Level = minimum;
            }
        }

        private static void ConfigureLivingLatexApparel(Pawn pawn)
        {
            if (pawn.apparel == null)
            {
                return;
            }

            List<Apparel> oldApparel = pawn.apparel.WornApparel.ToList();
            for (int i = 0; i < oldApparel.Count; i++)
            {
                Apparel apparel = oldApparel[i];
                pawn.apparel.Remove(apparel);
                if (apparel != null && !apparel.Destroyed)
                {
                    apparel.Destroy(DestroyMode.Vanish);
                }
            }

            WearApparel(pawn, "LL_LivingLatexCatsuit");
            WearApparel(pawn, "LL_LivingLatexHarness");
            WearApparel(pawn, "LL_LivingLatexKittenMask");
        }

        private static void WearApparel(Pawn pawn, string defName)
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (def == null)
            {
                return;
            }

            Apparel apparel = ThingMaker.MakeThing(def) as Apparel;
            if (apparel == null)
            {
                return;
            }

            // Standard Living Latex is black by default; no random apparel-generation
            // color is involved because these pieces are created directly here.
            pawn.apparel.Wear(apparel);
        }

        private static void ConfigureRJWAnatomy(Pawn pawn)
        {
            HediffDef penis = DefDatabase<HediffDef>.GetNamedSilentFail("Penis");
            HediffDef vagina = DefDatabase<HediffDef>.GetNamedSilentFail("Vagina");
            HediffDef anus = DefDatabase<HediffDef>.GetNamedSilentFail("Anus");
            HediffDef breasts = DefDatabase<HediffDef>.GetNamedSilentFail("Breasts");

            RemoveHediffs(pawn, penis, vagina, anus, breasts);

            BodyPartRecord genitals = FindBodyPart(pawn, "Genitals");
            BodyPartRecord anusPart = FindBodyPart(pawn, "Anus");
            BodyPartRecord chest = FindBodyPart(pawn, "Chest");

            // Exact current RJW 1.6 stage values from the user's reference build:
            // Breasts 1.20 = Massive; Vagina/Anus 0.01 = Micro.
            // Human penis has no literal Massive stage, so 1.20 is intentionally beyond
            // the Towering threshold and provides the requested ultra-endowed size.
            AddSizedSexPart(pawn, breasts, chest, 1.20f);
            AddSizedSexPart(pawn, penis, genitals, 1.20f);
            AddSizedSexPart(pawn, vagina, genitals, 0.01f);
            AddSizedSexPart(pawn, anus, anusPart, 0.01f);
        }

        private static void RemoveHediffs(Pawn pawn, params HediffDef[] defs)
        {
            if (pawn.health == null)
            {
                return;
            }

            HashSet<HediffDef> set = new HashSet<HediffDef>(defs.Where(d => d != null));
            List<Hediff> remove = pawn.health.hediffSet.hediffs.Where(h => h != null && set.Contains(h.def)).ToList();
            for (int i = 0; i < remove.Count; i++)
            {
                pawn.health.RemoveHediff(remove[i]);
            }
        }

        private static void AddSizedSexPart(Pawn pawn, HediffDef def, BodyPartRecord part, float severity)
        {
            if (pawn.health == null || def == null || part == null)
            {
                return;
            }

            Hediff hediff = HediffMaker.MakeHediff(def, pawn, part);
            pawn.health.AddHediff(hediff, part);

            // RJW's Hediff_NaturalSexPart Severity setter notices an external severity
            // change and updates HediffComp_SexPart's stored base size accordingly.
            hediff.Severity = severity;
        }

        private static void ConfigureLivingLatexCompletion(Pawn pawn)
        {
            if (pawn.health == null)
            {
                return;
            }

            BodyPartRecord mouth = FindBodyPart(pawn, "Mouth");
            BodyPartRecord anus = FindBodyPart(pawn, "Anus");
            BodyPartRecord genitals = FindBodyPart(pawn, "Genitals");

            AddSimpleHediff(pawn, "LL_RubberDollSymbiosis", null, 1f);
            AddSimpleHediff(pawn, "LL_LatexOralIntegration", mouth, 1f);
            AddSimpleHediff(pawn, "LL_LatexAnalIntegration", anus, 1f);
            AddSimpleHediff(pawn, "LL_LatexVaginalIntegration", genitals, 1f);
            AddSimpleHediff(pawn, "LL_LatexPenileIntegration", genitals, 1f);

            if (ModsConfig.BiotechActive && pawn.genes != null)
            {
                GeneDef gene = DefDatabase<GeneDef>.GetNamedSilentFail("LL_RubberDoll");
                if (gene != null && !pawn.genes.GenesListForReading.Any(g => g.def == gene))
                {
                    pawn.genes.AddGene(gene, true);
                }
            }
        }

        private static void AddSimpleHediff(Pawn pawn, string defName, BodyPartRecord part, float severity)
        {
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(defName);
            if (def == null || pawn.health.hediffSet.hediffs.Any(h => h.def == def))
            {
                return;
            }

            Hediff hediff = HediffMaker.MakeHediff(def, pawn, part);
            hediff.Severity = severity;
            pawn.health.AddHediff(hediff, part);
        }

        private static BodyPartRecord FindBodyPart(Pawn pawn, string defName)
        {
            if (pawn == null || pawn.RaceProps == null || pawn.RaceProps.body == null)
            {
                return null;
            }

            return pawn.RaceProps.body.AllParts.FirstOrDefault(p =>
                p != null && p.def != null && string.Equals(p.def.defName, defName, StringComparison.OrdinalIgnoreCase));
        }

        private static Pawn FindNewPlayerPawn(FutaInBlackState state)
        {
            if (state == null || state.Map == null)
            {
                return null;
            }

            return state.Map.mapPawns.AllPawnsSpawned
                .Where(p => p != null
                    && p.Faction == Faction.OfPlayer
                    && (state.ExistingPlayerPawnIds == null || !state.ExistingPlayerPawnIds.Contains(p.thingIDNumber)))
                .OrderByDescending(p => p.thingIDNumber)
                .FirstOrDefault();
        }

        private static bool RequiredContentAvailable()
        {
            return DefDatabase<ThingDef>.GetNamedSilentFail("LL_LivingLatexCatsuit") != null
                && DefDatabase<ThingDef>.GetNamedSilentFail("LL_LivingLatexHarness") != null
                && DefDatabase<ThingDef>.GetNamedSilentFail("LL_LivingLatexKittenMask") != null
                && DefDatabase<HediffDef>.GetNamedSilentFail("LL_RubberDollSymbiosis") != null
                && DefDatabase<HediffDef>.GetNamedSilentFail("Penis") != null
                && DefDatabase<HediffDef>.GetNamedSilentFail("Vagina") != null
                && DefDatabase<HediffDef>.GetNamedSilentFail("Anus") != null
                && DefDatabase<HediffDef>.GetNamedSilentFail("Breasts") != null;
        }

        private static bool FeatureEnabled
        {
            get
            {
                RDFStorytellerSettings settings = RDFStorytellerMod.Settings;
                return settings == null || settings.rdfFutaInBlack;
            }
        }

        private static bool IsRDFStoryteller(string defName)
        {
            return defName == "RDF_PlayDrone" || defName == "RDF_Mistress";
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

        private static Map ResolveTargetMap(object[] args)
        {
            if (args == null || args.Length == 0)
            {
                return null;
            }

            IncidentParms parms = args[0] as IncidentParms;
            return parms != null ? parms.target as Map : null;
        }

        private static IncidentDef ResolveIncidentDef(IncidentWorker worker)
        {
            object value = GetFieldValue(worker, "def");
            if (value is IncidentDef)
            {
                return (IncidentDef)value;
            }

            PropertyInfo property = worker.GetType().GetProperty("def",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return property != null ? property.GetValue(worker, null) as IncidentDef : null;
        }

        private static void RestoreIncidentDef(FutaInBlackState state)
        {
            if (state == null || state.IncidentDef == null)
            {
                return;
            }

            if (state.FixedGenderField != null)
                state.FixedGenderField.SetValue(state.IncidentDef, state.OriginalFixedGender);
            if (state.LetterLabelField != null)
                state.LetterLabelField.SetValue(state.IncidentDef, state.OriginalLetterLabel);
            if (state.LetterTextField != null)
                state.LetterTextField.SetValue(state.IncidentDef, state.OriginalLetterText);
        }

        private static FieldInfo FindField(Type type, string name)
        {
            while (type != null)
            {
                FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (field != null)
                    return field;
                type = type.BaseType;
            }
            return null;
        }

        private static object GetFieldValue(object instance, string fieldName)
        {
            if (instance == null)
                return null;
            FieldInfo field = FindField(instance.GetType(), fieldName);
            return field != null ? field.GetValue(instance) : null;
        }

        private static Type FindType(string fullName)
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type type = assemblies[i].GetType(fullName, false);
                if (type != null)
                    return type;
            }
            return null;
        }

        private static MethodInfo FindHarmonyPatchMethod(Type harmonyType, Type harmonyMethodType)
        {
            MethodInfo[] methods = harmonyType.GetMethods(BindingFlags.Instance | BindingFlags.Public);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo method = methods[i];
                if (method.Name != "Patch")
                    continue;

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

        public sealed class FutaInBlackState
        {
            public bool Active;
            public IncidentDef IncidentDef;
            public Map Map;
            public string StorytellerDefName;
            public HashSet<int> ExistingPlayerPawnIds;
            public FieldInfo FixedGenderField;
            public FieldInfo LetterLabelField;
            public FieldInfo LetterTextField;
            public object OriginalFixedGender;
            public object OriginalLetterLabel;
            public object OriginalLetterText;
        }
    }
}

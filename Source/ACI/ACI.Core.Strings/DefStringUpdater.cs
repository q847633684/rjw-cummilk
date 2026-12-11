using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using ACI.Core.Utilities;
using RimWorld;
using Verse;

namespace ACI.Core.Strings;

public static class DefStringUpdater
{
	private static readonly Regex AciPlaceholderRegex = new Regex("@ACI_[A-Z0-9_]+@", RegexOptions.Compiled);

	private static readonly Dictionary<string, object> PlaceholderToKeyMap = CreatePlaceholderMap();

	private static readonly List<Def> TrackedDefs = new List<Def>();

	private static bool _initialUpdateDone = false;

	public static void ApplyThemeToStrings()
	{
		try
		{
			if (!_initialUpdateDone)
			{
				PopulateTrackedDefs();
				_initialUpdateDone = true;
			}
			foreach (Def trackedDef in TrackedDefs)
			{
				UpdateDef(trackedDef);
			}
		}
		catch (Exception ex)
		{
			LogUtility.LogException("Error applying themed strings to Defs.", ex);
		}
	}

	private static void PopulateTrackedDefs()
	{
		TrackedDefs.Clear();
		foreach (Type item in new List<Type>
		{
			typeof(GeneDef),
			typeof(IssueDef),
			typeof(PreceptDef),
			typeof(ThoughtDef)
		})
		{
			IEnumerable<Def> allDefsInDatabaseForDef = GenDefDatabase.GetAllDefsInDatabaseForDef(item);
			TrackedDefs.AddRange(allDefsInDatabaseForDef.Where((Def d) => d.defName.StartsWith("ACI_")));
		}
	}

	private static void UpdateDef(Def def)
	{
		TryUpdateField(def, "label");
		TryUpdateField(def, "description");
		if (def is ThoughtDef thoughtDef)
		{
			UpdateThoughtDefStages(thoughtDef);
		}
	}

	private static void UpdateThoughtDefStages(ThoughtDef thoughtDef)
	{
		if (thoughtDef.stages == null)
		{
			return;
		}
		foreach (ThoughtStage stage in thoughtDef.stages)
		{
			if (stage != null)
			{
				if (!string.IsNullOrEmpty(stage.label) && stage.label.Contains("@ACI_"))
				{
					stage.label = ReplacePlaceholders(stage.label);
				}
				if (!string.IsNullOrEmpty(stage.description) && stage.description.Contains("@ACI_"))
				{
					stage.description = ReplacePlaceholders(stage.description);
				}
			}
		}
	}

	private static void TryUpdateField(object obj, string fieldName)
	{
		FieldInfo field = obj.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public);
		if (field?.GetValue(obj) is string text && text.Contains("@ACI_"))
		{
			string text2 = ReplacePlaceholders(text);
			if (text2 != text)
			{
				field.SetValue(obj, text2);
				InvalidateFieldCache(obj, fieldName);
			}
		}
	}

	private static void InvalidateFieldCache(object obj, string fieldName)
	{
		string text = ((fieldName == "label") ? "cachedLabelCap" : ((!(fieldName == "description")) ? null : "cachedDescriptionDetailed"));
		string text2 = text;
		if (text2 != null)
		{
			obj.GetType().GetField(text2, BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(obj, null);
		}
	}

	private static string ReplacePlaceholders(string input)
	{
		return AciPlaceholderRegex.Replace(input, (Match match) => PlaceholderToKeyMap.TryGetValue(match.Value, out object value) ? (StringRepository.GetString(value) ?? GetFallback(match.Value)) : GetFallback(match.Value));
	}

	private static string GetFallback(string placeholder)
	{
		return placeholder.Replace("@ACI_", "").Replace("@", "").Replace("_", " ")
			.CapitalizeFirst();
	}

	private static Dictionary<string, object> CreatePlaceholderMap()
	{
		return new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
		{
			["@ACI_INBRED_LABEL@"] = GeneStringKey.InbredGeneLabel,
			["@ACI_INBRED_DESC@"] = GeneStringKey.InbredGeneDesc,
			["@ACI_INBRED_2_LABEL@"] = GeneStringKey.InbredGene2Label,
			["@ACI_INBRED_2_DESC@"] = GeneStringKey.InbredGene2Desc,
			["@ACI_INBRED_3_LABEL@"] = GeneStringKey.InbredGene3Label,
			["@ACI_INBRED_3_DESC@"] = GeneStringKey.InbredGene3Desc,
			["@ACI_STRONG_BLOOD_LABEL@"] = GeneStringKey.StrongBloodGeneLabel,
			["@ACI_STRONG_BLOOD_DESC@"] = GeneStringKey.StrongBloodGeneDesc,
			["@ACI_STRONG_BLOOD_2_LABEL@"] = GeneStringKey.StrongBloodGene2Label,
			["@ACI_STRONG_BLOOD_2_DESC@"] = GeneStringKey.StrongBloodGene2Desc,
			["@ACI_STRONG_BLOOD_3_LABEL@"] = GeneStringKey.StrongBloodGene3Label,
			["@ACI_STRONG_BLOOD_3_DESC@"] = GeneStringKey.StrongBloodGene3Desc,
			["@ACI_KIN_SEEKING_ISSUE_LABEL@"] = IdeologyStringKey.KinSeekingIssueLabel,
			["@ACI_KIN_SEEKING_RARE_LABEL@"] = IdeologyStringKey.KinSeekingRareLabel,
			["@ACI_KIN_SEEKING_RARE_DESC@"] = IdeologyStringKey.KinSeekingRareDesc,
			["@ACI_KIN_SEEKING_UNCOMMON_LABEL@"] = IdeologyStringKey.KinSeekingUncommonLabel,
			["@ACI_KIN_SEEKING_UNCOMMON_DESC@"] = IdeologyStringKey.KinSeekingUncommonDesc,
			["@ACI_KIN_SEEKING_COMMON_LABEL@"] = IdeologyStringKey.KinSeekingCommonLabel,
			["@ACI_KIN_SEEKING_COMMON_DESC@"] = IdeologyStringKey.KinSeekingCommonDesc,
			["@ACI_KIN_SEEKING_FAVORED_LABEL@"] = IdeologyStringKey.KinSeekingFavoredLabel,
			["@ACI_KIN_SEEKING_FAVORED_DESC@"] = IdeologyStringKey.KinSeekingFavoredDesc,
			["@ACI_KINSHIP_PREFERENCE_ISSUE_LABEL@"] = IdeologyStringKey.KinshipPreferenceIssueLabel,
			["@ACI_KINSHIP_PREFERENCE_OPEN_LABEL@"] = IdeologyStringKey.KinshipPreferenceOpenLabel,
			["@ACI_KINSHIP_PREFERENCE_OPEN_DESC@"] = IdeologyStringKey.KinshipPreferenceOpenDesc,
			["@ACI_KINSHIP_PREFERENCE_CLOSE_LABEL@"] = IdeologyStringKey.KinshipPreferenceCloseLabel,
			["@ACI_KINSHIP_PREFERENCE_CLOSE_DESC@"] = IdeologyStringKey.KinshipPreferenceCloseDesc,
			["@ACI_KINSHIP_PREFERENCE_DISTANT_LABEL@"] = IdeologyStringKey.KinshipPreferenceDistantLabel,
			["@ACI_KINSHIP_PREFERENCE_DISTANT_DESC@"] = IdeologyStringKey.KinshipPreferenceDistantDesc,
			["@ACI_KINSHIP_PREFERENCE_EQUAL_LABEL@"] = IdeologyStringKey.KinshipPreferenceEqualLabel,
			["@ACI_KINSHIP_PREFERENCE_EQUAL_DESC@"] = IdeologyStringKey.KinshipPreferenceEqualDesc,
			["@ACI_KINSHIP_PREFERENCE_GENERATIONAL_LABEL@"] = IdeologyStringKey.KinshipPreferenceGenerationalLabel,
			["@ACI_KINSHIP_PREFERENCE_GENERATIONAL_DESC@"] = IdeologyStringKey.KinshipPreferenceGenerationalDesc,
			["@ACI_STRONG_BLOOD_CHILD_THOUGHT_LABEL@"] = ThoughtStringKey.StrongBloodChildThoughtLabel,
			["@ACI_STRONG_BLOOD_CHILD_THOUGHT_DESC@"] = ThoughtStringKey.StrongBloodChildThoughtDesc,
			["@ACI_INBRED_CHILD_THOUGHT_LABEL@"] = ThoughtStringKey.InbredChildThoughtLabel,
			["@ACI_INBRED_CHILD_THOUGHT_DESC@"] = ThoughtStringKey.InbredChildThoughtDesc,
			["@ACI_SHARED_BLOODLINE_THOUGHT_LABEL@"] = ThoughtStringKey.SharedBloodlineThoughtLabel,
			["@ACI_SHARED_BLOODLINE_THOUGHT_DESC@"] = ThoughtStringKey.SharedBloodlineThoughtDesc,
			["@ACI_BORN_STRONG_BLOOD_THOUGHT_LABEL@"] = ThoughtStringKey.BornStrongBloodThoughtLabel,
			["@ACI_BORN_STRONG_BLOOD_THOUGHT_DESC@"] = ThoughtStringKey.BornStrongBloodThoughtDesc,
			["@ACI_KINSHIP_BOND_THOUGHT_LABEL@"] = ThoughtStringKey.KinshipBondThoughtLabel,
			["@ACI_KINSHIP_BOND_THOUGHT_DESC@"] = ThoughtStringKey.KinshipBondThoughtDesc,
			["@ACI_MULTI_GEN_THOUGHT_LABEL@"] = ThoughtStringKey.MultiGenThoughtLabel,
			["@ACI_MULTI_GEN_THOUGHT_DESC@"] = ThoughtStringKey.MultiGenThoughtDesc,
			["@ACI_MEDITATION_LABEL@"] = ThoughtStringKey.MeditationLabel,
			["@ACI_MEDITATION_DESC@"] = ThoughtStringKey.MeditationDesc
		};
	}
}

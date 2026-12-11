using System;
using System.Collections.Generic;
using ACI.Core.Constants;
using ACI.Core.Mod;
using ACI.Core.Strings.Theme;
using Verse;

namespace ACI.Core.Strings;

public static class StringRepository
{
	private static readonly IThemeStrings BaseStrings = BaseTheme.GetStrings();

	private static readonly Dictionary<LoreTheme, IThemeStrings> ThemedStrings = new Dictionary<LoreTheme, IThemeStrings>
	{
		[LoreTheme.Medieval] = MedievalTheme.GetStrings(),
		[LoreTheme.Dynasty] = DynastyTheme.GetStrings(),
		[LoreTheme.Tribal] = TribalTheme.GetStrings(),
		[LoreTheme.Biotech] = BiotechTheme.GetStrings()
	};

	private static LoreTheme CurrentTheme => ACIMod.Settings?.selectedLoreTheme ?? LoreTheme.None;

	private static IThemeStrings CurrentThemeStrings
	{
		get
		{
			if (!ThemedStrings.TryGetValue(CurrentTheme, out IThemeStrings value))
			{
				return BaseStrings;
			}
			return value;
		}
	}

	private static string? GetString<TKey>(TKey key, Func<IThemeStrings, IReadOnlyDictionary<TKey, string>> dictionarySelector) where TKey : struct, Enum
	{
		string keyed = "ACI." + key.ToString();
		if (keyed.CanTranslate())
		{
			return keyed.Translate();
		}
		if (dictionarySelector(CurrentThemeStrings).TryGetValue(key, out var value))
		{
			return value;
		}
		if (dictionarySelector(BaseStrings).TryGetValue(key, out var value2))
		{
			return value2;
		}
		return null;
	}

	public static string? GetString(object key)
	{
		if (!(key is GeneStringKey key2))
		{
			if (!(key is IdeologyStringKey key3))
			{
				if (!(key is ThoughtStringKey key4))
				{
					if (!(key is NotificationStringKey key5))
					{
						if (key is SettingsStringKey key6)
						{
							return GetString(key6, (IThemeStrings t) => t.SettingsStrings);
						}
						return null;
					}
					return GetString(key5, (IThemeStrings t) => t.NotificationStrings);
				}
				return GetString(key4, (IThemeStrings t) => t.ThoughtStrings);
			}
			return GetString(key3, (IThemeStrings t) => t.IdeologyStrings);
		}
		return GetString(key2, (IThemeStrings t) => t.GeneStrings);
	}

	public static void RefreshAllDefsWithCurrentTheme()
	{
		DefStringUpdater.ApplyThemeToStrings();
	}
}

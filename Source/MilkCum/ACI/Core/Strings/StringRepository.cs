using Verse;

namespace ACI.Core.Strings;

/// <summary>
/// Native RimWorld Keyed translation lookup for ACI UI &amp; notification strings.
/// </summary>
public static class StringRepository
{
	public static string GetString(object key)
	{
		if (key == null) return string.Empty;
		string keyed = "ACI." + key.ToString();
		return keyed.CanTranslate() ? keyed.Translate().ToString() : key.ToString();
	}
}

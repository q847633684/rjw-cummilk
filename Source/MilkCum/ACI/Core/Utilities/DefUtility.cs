using System.Collections.Generic;
using RimWorld;
using Verse;

namespace MilkCum.ACI.Core.Utilities;

public static class DefUtility
{
    private static readonly Dictionary<string, GeneDef?> _geneDefCache = new Dictionary<string, GeneDef>();

    private static readonly Dictionary<string, ThoughtDef?> _thoughtDefCache = new Dictionary<string, ThoughtDef>();

    private static readonly Dictionary<string, PreceptDef?> _preceptDefCache = new Dictionary<string, PreceptDef>();

    private static T? GetDef<T>(string defName, Dictionary<string, T?> cache) where T : Def
    {
        if (string.IsNullOrEmpty(defName))
        {
            return null;
        }
        if (!cache.TryGetValue(defName, out T value))
        {
            value = (cache[defName] = DefDatabase<T>.GetNamedSilentFail(defName));
        }
        return value;
    }

    public static GeneDef? GetGeneDef(string defName)
    {
        return GetDef(defName, _geneDefCache);
    }

    public static ThoughtDef? GetThoughtDef(string defName)
    {
        return GetDef(defName, _thoughtDefCache);
    }

    public static PreceptDef? GetPreceptDef(string defName)
    {
        return GetDef(defName, _preceptDefCache);
    }

    public static bool AreAllCoreDefsLoaded()
    {
        if (GetGeneDef("ACI_Inbred") != null && GetThoughtDef("ACI_Inbred_Child_Born") != null)
        {
            return GetPreceptDef("ACI_Kin_Seeking_Rare") != null;
        }
        return false;
    }

    public static void ClearCache()
    {
        _geneDefCache.Clear();
        _thoughtDefCache.Clear();
        _preceptDefCache.Clear();
    }
}

using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace BodyFluid.ACI.Core.Utilities;

public static class DefUtility
{
    private static readonly Dictionary<string, GeneDef?> _geneDefCache = new Dictionary<string, GeneDef>();

    private static readonly Dictionary<string, ThoughtDef?> _thoughtDefCache = new Dictionary<string, ThoughtDef>();

    private static readonly Dictionary<string, PreceptDef?> _preceptDefCache = new Dictionary<string, PreceptDef>();

    private static readonly Dictionary<string, HediffDef?> _hediffDefCache = new Dictionary<string, HediffDef>();

    private static readonly Dictionary<string, ThingDef?> _thingDefCache = new Dictionary<string, ThingDef>();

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

    public static HediffDef? GetHediffDef(string defName)
    {
        return GetDef(defName, _hediffDefCache);
    }

    public static ThingDef? GetThingDef(string defName)
    {
        return GetDef(defName, _thingDefCache);
    }

    public static ThingDef[] GetThingDefs(params string[] defNames)
    {
        if (defNames == null || defNames.Length == 0)
            return Array.Empty<ThingDef>();
        var list = new List<ThingDef>(defNames.Length);
        for (int i = 0; i < defNames.Length; i++)
        {
            ThingDef def = GetThingDef(defNames[i]);
            if (def != null) list.Add(def);
        }
        return list.ToArray();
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
        _hediffDefCache.Clear();
        _thingDefCache.Clear();
    }
}

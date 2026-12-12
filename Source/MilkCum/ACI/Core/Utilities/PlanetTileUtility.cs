using System;
using System.Reflection;
using Verse;

namespace MilkCum.ACI.Core.Utilities;

public static class PlanetTileUtility
{
    private static readonly PropertyInfo? PlanetTileProp = typeof(Map).GetProperty("PlanetTile");

    private static readonly PropertyInfo? LayerProp = PlanetTileProp?.PropertyType.GetProperty("Layer");

    private static readonly PropertyInfo? LayerDefProp = LayerProp?.PropertyType.GetProperty("def");

    private static readonly PropertyInfo? DefNameProp = LayerDefProp?.PropertyType.GetProperty("defName");

    public static bool IsPawnOnSurfaceLayer(Pawn pawn)
    {
        if (pawn?.Map == null)
        {
            return true;
        }
        try
        {
            return IsSurfaceLayer(PlanetTileProp?.GetValue(pawn.Map) ?? ((object)pawn.Map.Tile));
        }
        catch (Exception ex)
        {
            LogUtility.LogException("Checking surface layer for " + pawn.LabelShort, ex);
            return true;
        }
    }

    public static bool IsSurfaceLayer(object? planetTile)
    {
        if (planetTile == null)
        {
            return true;
        }
        try
        {
            object obj = LayerProp?.GetValue(planetTile);
            if (obj == null)
            {
                return true;
            }
            object obj2 = LayerDefProp?.GetValue(obj);
            if (obj2 == null)
            {
                return true;
            }
            if (!(DefNameProp?.GetValue(obj2) is string text))
            {
                return true;
            }
            return string.IsNullOrEmpty(text) || text.Contains("Surface");
        }
        catch (Exception ex)
        {
            LogUtility.LogException("Failed during IsSurfaceLayer check", ex);
            return true;
        }
    }
}

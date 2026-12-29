using BodyFluid.ACI.Core.Mod;
using System;
using Verse;

namespace BodyFluid.ACI.Core.Utilities;

public static class LogUtility
{
    public enum LogCategory
    {
        None,
        Initialization,
        Genetics,
        Relationships,
        Caching,
        StringReplacement,
        Notifications,
        Settings,
        General,
        Compatibility
    }

    private static string FormatMessage(string message, LogCategory category)
    {
        string text = ((category == LogCategory.None) ? "" : $"[{category}] ");
        return "[BodyFluid][ACI] " + text + message;
    }

    public static void DebugMessage(string message)
    {
        if (ACIMod.Settings.enableAdvancedLogging)
        {
            Log.Message(FormatMessage(message, LogCategory.None));
        }
    }

    public static void DebugInfo(string message, LogCategory category = LogCategory.None)
    {
        if (ACIMod.Settings.enableAdvancedLogging)
        {
            Log.Message(FormatMessage(message, category));
        }
    }

    public static void Warning(string message, LogCategory category = LogCategory.None)
    {
        Log.Warning(FormatMessage(message, category));
    }

    public static void Error(string message, LogCategory category = LogCategory.None)
    {
        Log.Error(FormatMessage(message, category));
    }

    public static void LogException(string context, Exception ex, LogCategory category = LogCategory.General)
    {
        string text = (string.IsNullOrEmpty(context) ? "" : ("(" + context + ") "));
        Log.Error(FormatMessage("Exception caught " + text + "- See details below.", category) + $"\n{ex}");
    }

    public static void ValidateRange(int value, int min, int max, string paramName)
    {
        if (value < min || value > max)
        {
            throw new ArgumentOutOfRangeException(paramName, value, $"Value must be between {min} and {max}.");
        }
    }
}

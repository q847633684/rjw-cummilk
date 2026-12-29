using Verse;

namespace BodyFluid.ACI.Core.Strings;

/// <summary>
/// Native RimWorld Keyed translation lookup for ACI UI &amp; notification strings.
/// </summary>
public static class StringRepository
{
    public static string GetString(object key)
    {
        if (key == null) return string.Empty;
        // Keyed 前缀保持 ACI.*（与 Languages/.../Keyed 一致）；命名空间已是 BodyFluid.ACI。
        string keyed = "ACI." + key.ToString();
        return keyed.CanTranslate() ? keyed.Translate().ToString() : key.ToString();
    }
}

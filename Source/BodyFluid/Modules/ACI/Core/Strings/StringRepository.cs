using Verse;

namespace BodyFluid.ACI;

/// <summary>
/// Native RimWorld Keyed translation lookup for ACI UI &amp; notification strings.
/// </summary>
public static class StringRepository
{
    public static string GetString(object key)
    {
        if (key == null) return string.Empty;
        // Keyed 前缀统一为 BodyFluid.ACI.*（与 Integrations/ACI/Languages/.../Keyed 一致）；命名空间为 BodyFluid.ACI。
        string keyed = "BodyFluid.ACI." + key.ToString();
        return keyed.CanTranslate() ? keyed.Translate().ToString() : key.ToString();
    }
}

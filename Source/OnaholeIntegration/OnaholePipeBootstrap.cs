using BodyFluid.Compat;
using Verse;

namespace BodyFluid.OnaholeIntegration;

/// <summary>
/// 奶管只走动物奶。人奶和精液不再接入 Onahole 床管道。未装 Onahole 时本程序集不加载。
/// </summary>
[StaticConstructorOnStartup]
public static class OnaholePipeBootstrap
{
    static OnaholePipeBootstrap()
    {
        if (!OnaholeCompat.Installed) return;
    }
}

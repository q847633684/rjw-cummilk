using System;
using System.IO;
using System.Reflection;
using HarmonyLib;
using Verse;
using BodyFluid.Core;

namespace BodyFluid.Lactation;

/// <summary>
/// 旧 packageId / 旧程序集名探测软保：ModsConfig.IsActive 对 akaster.equalmilking / vegapnk.cumpilation 返回 true
///（本模已加载时），供 Gonadz、月经 Fluids 等软检测。须在 Mod 构造里尽早 Patch。
/// About 硬依赖 / ModLister 仍需 CompatStubs 空壳（见 CompatStubs/README.md）。不伪装 ModLister。
/// AssemblyResolve：Cumpilation / EqualMilking → BodyFluid.dll。不恢复旧 EM_* Def 或 Equal* 类型名。
/// </summary>
public static class Patch_PackageIdAlias
{
    public const string SelfId = "TianTian.BodyFluids";
    public const string CumpilationId = "vegapnk.cumpilation";
    public const string EqualMilkingId = "akaster.equalmilking";
    public const string CumpilationAssemblyName = "Cumpilation";
    public const string EqualMilkingAssemblyName = "EqualMilking";

    static readonly string[] RedirectAssemblyNames =
    {
        CumpilationAssemblyName,
        EqualMilkingAssemblyName,
    };

    static bool applied;
    static bool assemblyResolveHooked;

    public static void ApplyEarly(Harmony harmony)
    {
        HookMergedAssemblyResolve();
        if (applied || harmony == null) return;
        try
        {
            var method = AccessTools.Method(typeof(ModsConfig), nameof(ModsConfig.IsActive), new[] { typeof(string) });
            if (method == null)
            {
                Log.Warning("[BodyFluid] ModsConfig.IsActive(string) not found; packageId alias disabled.");
                return;
            }
            harmony.Patch(method, prefix: new HarmonyMethod(typeof(Patch_PackageIdAlias), nameof(IsActive_Prefix)));
            applied = true;
            BodyFluidLog.DevMessage($"[BodyFluid] PackageId alias active: {CumpilationId} / {EqualMilkingId} → {SelfId}");
        }
        catch (Exception ex)
        {
            Log.Error($"[BodyFluid] Failed to apply packageId alias: {ex.Message}");
        }
    }

    /// <summary>
    /// Fluids / 旧 EqualMilking 扩展等仍引用独立 DLL 名；类型已编入 BodyFluid。
    /// 在 Mod 构造期挂 Resolve，早于多数 StaticConstructorOnStartup。
    /// </summary>
    static void HookMergedAssemblyResolve()
    {
        if (assemblyResolveHooked) return;
        assemblyResolveHooked = true;
        try
        {
            AppDomain.CurrentDomain.AssemblyResolve += ResolveMergedAssembly;
            BodyFluidLog.DevMessage($"[BodyFluid] AssemblyResolve: {CumpilationAssemblyName} / {EqualMilkingAssemblyName} → BodyFluid");
        }
        catch (Exception ex)
        {
            Log.Warning($"[BodyFluid] AssemblyResolve hook failed: {ex.Message}");
        }
    }

    static Assembly ResolveMergedAssembly(object sender, ResolveEventArgs args)
    {
        if (args?.Name == null) return null;
        string name = args.Name;
        string matched = null;
        foreach (string asmName in RedirectAssemblyNames)
        {
            if (!name.StartsWith(asmName, StringComparison.OrdinalIgnoreCase))
                continue;
            if (name.Length > asmName.Length)
            {
                char next = name[asmName.Length];
                if (next != ',' && next != ' ')
                    continue;
            }
            matched = asmName;
            break;
        }
        if (matched == null) return null;

        // 已有真·独立程序集时不抢
        foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
        {
            try
            {
                if (string.Equals(a.GetName().Name, matched, StringComparison.OrdinalIgnoreCase)
                    && a != typeof(Patch_PackageIdAlias).Assembly)
                    return a;
            }
            catch { /* ignore */ }
        }
        return typeof(Patch_PackageIdAlias).Assembly;
    }

    /// <summary>
    /// 若本模已加载且查询的是被合并的旧 id，直接返回 true。
    /// 用 <c>__0</c> 按位置绑定，抗参数改名；先按长度和首字符快速短路，避免高频调用计算哈希。
    /// </summary>
    public static bool IsActive_Prefix(string __0, ref bool __result)
    {
        if (__0 == null) return true;
        int len = __0.Length;
        if (len == CumpilationId.Length)
        {
            char c = __0[0];
            if ((c != 'v' && c != 'V') || !string.Equals(__0, CumpilationId, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        else if (len == EqualMilkingId.Length)
        {
            char c = __0[0];
            if ((c != 'a' && c != 'A') || !string.Equals(__0, EqualMilkingId, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        else
        {
            return true;
        }

        if (!IsSelfReallyActive())
            return true;
        __result = true;
        return false;
    }

    static bool IsSelfReallyActive()
    {
        // Mod 构造里已先赋值 bodyFluidMod，再 ApplyEarly；勿再调 ModsConfig.IsActive 以免递归
        return BodyFluidMod.bodyFluidMod != null;
    }

    /// <summary>
    /// 空壳 stub 无 Assemblies；真·独立 Cumpilation 会带 DLL。同装会导致 Def/类型双重加载。
    /// 同时查 Root/Assemblies 与版本子目录（1.7/Assemblies 等）。
    /// </summary>
    public static void WarnIfRealCumpilationPresent()
    {
        try
        {
            foreach (ModContentPack pack in LoadedModManager.RunningModsListForReading)
            {
                if (pack == null) continue;
                string id = pack.PackageId ?? "";
                if (id.IndexOf(CumpilationId, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                if (id.IndexOf(SelfId, StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;
                bool hasAsm = false;
                try
                {
                    hasAsm = pack.assemblies?.loadedAssemblies != null && pack.assemblies.loadedAssemblies.Count > 0;
                }
                catch { hasAsm = false; }
                if (!hasAsm)
                    hasAsm = PackHasAssemblyDlls(pack.RootDir);
                if (hasAsm)
                {
                    Log.Error("[BodyFluid] Detected a real Cumpilation mod (vegapnk.cumpilation) with assemblies while BodyFluid already includes Cumpilation. Disable the standalone DLL mod. About cannot list incompatibleWith for that id because BodyFluid.Stub.Cumpilation uses the same packageId for dependencies.");
                }
            }
        }
        catch (Exception ex)
        {
            Log.Warning($"[BodyFluid] Cumpilation duplicate check failed: {ex.Message}");
        }
    }

    static bool PackHasAssemblyDlls(string rootDir)
    {
        if (string.IsNullOrEmpty(rootDir) || !Directory.Exists(rootDir))
            return false;
        string rootAsm = Path.Combine(rootDir, "Assemblies");
        if (Directory.Exists(rootAsm) && Directory.GetFiles(rootAsm, "*.dll").Length > 0)
            return true;
        // 版本化目录：1.7/Assemblies、Versions/1.7/Assemblies 等
        try
        {
            foreach (string dir in Directory.GetDirectories(rootDir))
            {
                string name = Path.GetFileName(dir);
                if (string.IsNullOrEmpty(name)) continue;
                if (name.Equals("Assemblies", StringComparison.OrdinalIgnoreCase)
                    || name.Equals("About", StringComparison.OrdinalIgnoreCase)
                    || name.Equals("Defs", StringComparison.OrdinalIgnoreCase)
                    || name.Equals("Languages", StringComparison.OrdinalIgnoreCase)
                    || name.Equals("Textures", StringComparison.OrdinalIgnoreCase)
                    || name.Equals("Sounds", StringComparison.OrdinalIgnoreCase)
                    || name.Equals("Patches", StringComparison.OrdinalIgnoreCase))
                    continue;
                string verAsm = Path.Combine(dir, "Assemblies");
                if (Directory.Exists(verAsm) && Directory.GetFiles(verAsm, "*.dll").Length > 0)
                    return true;
                string nested = Path.Combine(dir, "1.7", "Assemblies");
                if (Directory.Exists(nested) && Directory.GetFiles(nested, "*.dll").Length > 0)
                    return true;
            }
        }
        catch { /* ignore */ }
        return false;
    }
}

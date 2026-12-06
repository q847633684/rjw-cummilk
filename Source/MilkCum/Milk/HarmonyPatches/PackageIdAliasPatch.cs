using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Verse;
using MilkCum.Core;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>
/// 本模已合并 Cumpilation / 继承 Equal Milking：让 ModsConfig.IsActive 对旧 packageId 返回 true，
/// 供 Gonadz 等用软检测的模组识别。须在 Mod 构造里尽早 Patch（早于多数 StaticConstructorOnStartup）。
/// About 硬依赖仍需启用 CompatStubs 空壳（见 CompatStubs/README.md）。
/// 另：把对程序集名 Cumpilation 的解析转到 MilkCum.dll（Fluids Integration / CumpilationPatcher 等编译期引用）。
/// </summary>
public static class PackageIdAliasPatch
{
    public const string SelfId = "TianTian.MilkCum";
    public const string CumpilationId = "vegapnk.cumpilation";
    public const string EqualMilkingId = "akaster.equalmilking";
    public const string CumpilationAssemblyName = "Cumpilation";

    static readonly HashSet<string> AliasedIds = new(StringComparer.OrdinalIgnoreCase)
    {
        CumpilationId,
        EqualMilkingId,
    };

    static bool applied;
    static bool assemblyResolveHooked;

    public static void ApplyEarly(Harmony harmony)
    {
        HookCumpilationAssemblyResolve();
        if (applied || harmony == null) return;
        try
        {
            var method = AccessTools.Method(typeof(ModsConfig), nameof(ModsConfig.IsActive), new[] { typeof(string) });
            if (method == null)
            {
                Log.Warning("[MilkCum] ModsConfig.IsActive(string) not found; packageId alias disabled.");
                return;
            }
            harmony.Patch(method, prefix: new HarmonyMethod(typeof(PackageIdAliasPatch), nameof(IsActive_Prefix)));
            applied = true;
            Log.Message($"[MilkCum] PackageId alias active: {CumpilationId} / {EqualMilkingId} → {SelfId}");
        }
        catch (Exception ex)
        {
            Log.Error($"[MilkCum] Failed to apply packageId alias: {ex.Message}");
        }
    }

    /// <summary>
    /// Fluids / rjw-genes 等仍引用独立 Cumpilation.dll；类型已编入 MilkCum。
    /// 在 Mod 构造期挂 Resolve，早于多数 StaticConstructorOnStartup。
    /// </summary>
    static void HookCumpilationAssemblyResolve()
    {
        if (assemblyResolveHooked) return;
        assemblyResolveHooked = true;
        try
        {
            AppDomain.CurrentDomain.AssemblyResolve += ResolveCumpilationAssembly;
            Log.Message("[MilkCum] AssemblyResolve: Cumpilation → MilkCum");
        }
        catch (Exception ex)
        {
            Log.Warning($"[MilkCum] AssemblyResolve hook failed: {ex.Message}");
        }
    }

    static Assembly ResolveCumpilationAssembly(object sender, ResolveEventArgs args)
    {
        if (args?.Name == null) return null;
        string name = args.Name;
        // 仅 "Cumpilation" / "Cumpilation, Version=..."；排除 CumpilationPatcher、Cumpilation_Integration
        if (!name.StartsWith(CumpilationAssemblyName, StringComparison.OrdinalIgnoreCase))
            return null;
        if (name.Length > CumpilationAssemblyName.Length)
        {
            char next = name[CumpilationAssemblyName.Length];
            if (next != ',' && next != ' ')
                return null;
        }
        // 已有真·Cumpilation 程序集时不抢
        foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
        {
            try
            {
                if (string.Equals(a.GetName().Name, CumpilationAssemblyName, StringComparison.OrdinalIgnoreCase)
                    && a != typeof(PackageIdAliasPatch).Assembly)
                    return a;
            }
            catch { /* ignore */ }
        }
        return typeof(PackageIdAliasPatch).Assembly;
    }

    /// <summary>
    /// 若本模已加载且查询的是被合并的旧 id，直接返回 true。
    /// 参数名须为 <c>id</c>（RimWorld 1.7 ModsConfig.IsActive）；旧版若仍用 modPackageId，Harmony 会按位置匹配失败并打日志。
    /// </summary>
    public static bool IsActive_Prefix(string id, ref bool __result)
    {
        if (string.IsNullOrEmpty(id) || !AliasedIds.Contains(id))
            return true;
        if (!IsSelfReallyActive())
            return true;
        __result = true;
        return false;
    }

    static bool IsSelfReallyActive()
    {
        // Mod 构造里已先赋值 equalMilkingMod，再 ApplyEarly；勿再调 ModsConfig.IsActive 以免递归
        return EqualMilkingMod.equalMilkingMod != null;
    }

    /// <summary>
    /// 空壳 stub 无 Assemblies；真·独立 Cumpilation 会带 DLL。同装会导致 Def/类型双重加载。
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
                // 跳过本模自己
                if (id.IndexOf(SelfId, StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;
                bool hasAsm = false;
                try
                {
                    hasAsm = pack.assemblies?.loadedAssemblies != null && pack.assemblies.loadedAssemblies.Count > 0;
                }
                catch { hasAsm = false; }
                if (!hasAsm)
                {
                    // 检查文件夹内是否有 Assemblies/*.dll（stub 应为空）
                    string asmDir = System.IO.Path.Combine(pack.RootDir, "Assemblies");
                    if (System.IO.Directory.Exists(asmDir)
                        && System.IO.Directory.GetFiles(asmDir, "*.dll").Length > 0)
                        hasAsm = true;
                }
                if (hasAsm)
                {
                    Log.Error("[MilkCum] Detected a real Cumpilation mod with assemblies while MilkCum already includes Cumpilation. Disable the standalone Cumpilation (keep only MilkCum + optional empty stub).");
                }
            }
        }
        catch (Exception ex)
        {
            Log.Warning($"[MilkCum] Cumpilation duplicate check failed: {ex.Message}");
        }
    }
}

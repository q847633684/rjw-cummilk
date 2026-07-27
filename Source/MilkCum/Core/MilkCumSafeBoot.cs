using System;
using System.IO;
using Verse;

namespace MilkCum.Core;

/// <summary>
/// 进图硬崩二分用：模组根目录存在文件 <c>SAFEBOOT</c>（无扩展名）时，跳过全部 Harmony / Comp 替换 / 启动注入。
/// Defs 与贴图仍加载。验证完后删除该文件并重启。
/// </summary>
public static class MilkCumSafeBoot
{
	static bool? cached;

	public static bool Enabled
	{
		get
		{
			if (cached.HasValue) return cached.Value;
			cached = Detect();
			return cached.Value;
		}
	}

	static bool Detect()
	{
		try
		{
			string root = FindModRoot();
			string marker = Path.Combine(root, "SAFEBOOT");
			bool on = File.Exists(marker);
			if (on)
				Log.Warning("[MilkCum] SAFEBOOT 开启：已跳过全部 Harmony/Comp 注入。进图若仍崩=Defs/贴图或其它模组；不崩=本模 C#。删 SAFEBOOT 文件后重启可恢复。");
			return on;
		}
		catch (Exception ex)
		{
			Log.Warning($"[MilkCum] SAFEBOOT 检测失败，按关闭处理: {ex.Message}");
			return false;
		}
	}

	static string FindModRoot()
	{
		string asmDir = Path.GetDirectoryName(typeof(MilkCumSafeBoot).Assembly.Location) ?? ".";
		// Mods/rjw-cummilk/Assemblies
		string a = Path.GetFullPath(Path.Combine(asmDir, ".."));
		if (Directory.Exists(Path.Combine(a, "About"))) return a;
		// Mods/rjw-cummilk/Versions/1.6/Assemblies
		string b = Path.GetFullPath(Path.Combine(asmDir, "..", "..", ".."));
		if (Directory.Exists(Path.Combine(b, "About"))) return b;
		return a;
	}
}

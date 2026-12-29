using System;
using System.Collections.Generic;
using System.Diagnostics;
using Verse;

namespace BodyFluid.Core;

/// <summary>开发模式下记录启动阶段耗时，便于定位 StaticConstructorOnStartup / 首次扫描大头。</summary>
public static class StartupProfiler
{
    static readonly List<(string label, long ms)> Records = new();
    static bool _logged;

    public static IDisposable Scope(string label) => new ScopeTimer(label);

    public static void Record(string label, long elapsedMs)
    {
        if (!Prefs.DevMode) return;
        lock (Records)
            Records.Add((label, elapsedMs));
    }

    public static void LogSummaryOnce()
    {
        if (!Prefs.DevMode || _logged) return;
        _logged = true;
        lock (Records)
        {
            if (Records.Count == 0) return;
            Records.Sort((a, b) => b.ms.CompareTo(a.ms));
            var sb = new System.Text.StringBuilder("[BodyFluid] StartupProfiler (ms, descending):");
            for (int i = 0; i < Records.Count && i < 24; i++)
                sb.Append("\n  ").Append(Records[i].ms).Append("  ").Append(Records[i].label);
            Log.Message(sb.ToString());
        }
    }

    sealed class ScopeTimer : IDisposable
    {
        readonly string _label;
        readonly Stopwatch _sw = Stopwatch.StartNew();

        public ScopeTimer(string label) => _label = label;

        public void Dispose()
        {
            _sw.Stop();
            Record(_label, _sw.ElapsedMilliseconds);
        }
    }
}
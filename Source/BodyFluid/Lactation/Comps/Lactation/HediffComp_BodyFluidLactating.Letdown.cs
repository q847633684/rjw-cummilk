using BodyFluid.Core;
using RimWorld;
using Verse;
using UnityEngine;
using System;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using rjw;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

public partial class HediffComp_BodyFluidLactating : HediffComp_Lactating
{

    /// <summary>四层模型：当前喷乳反射 R∈[0,1]（用于总览显示）。未启用时返回 1；启用时为各侧 R 的加权平均，无数据时不低于 letdownReflexMin。</summary>
    public float GetLetdownReflex()
    {
        if (!BodyFluidSettings.enableLetdownReflex) return 1f;
        var entries = PoolEntriesFor(Pawn);
        if ((entries?.Count ?? 0) == 0) return Mathf.Clamp01(BodyFluidSettings.letdownReflexMin);
        float sumR = 0f;
        int n = 0;
        foreach (var e in entries)
        {
            float r = GetLetdownReflexForSide(e.Key);
            float minR = Mathf.Clamp01(BodyFluidSettings.letdownReflexMin);
            sumR += Mathf.Max(minR, r);
            n++;
        }
        return n > 0 ? Mathf.Clamp01(sumR / n) : Mathf.Clamp01(BodyFluidSettings.letdownReflexMin);
    }

    /// <summary>指定侧（poolKey_L / poolKey_R）的 R 值；无记录时返回 0（流速倍率里会与 min 合并）。</summary>
    private float GetLetdownReflexRaw(string sideKey)
    {
        if (string.IsNullOrEmpty(sideKey) || letdownReflexByKey == null || !letdownReflexByKey.TryGetValue(sideKey, out float r))
            return 0f;
        return Mathf.Clamp01(r);
    }

    /// <summary>指定侧的 R，无记录时为 0（用于显示/平均）。</summary>
    public float GetLetdownReflexForSide(string sideKey)
    {
        if (!BodyFluidSettings.enableLetdownReflex) return 1f;
        return GetLetdownReflexRaw(sideKey);
    }

    /// <summary>
    /// 进水流速的 R 倍率（按侧）：无刺激（无 key）=1。
    /// 加成模式（boost&gt;1）：1+R×(boost−1)，用原始 R、不抬 minR；R≈0 时回到 1（与文档 §12.6 一致）。
    /// 旧模式：倍率=R，衰减后不低于 minR。
    /// </summary>
    public float GetLetdownReflexFlowMultiplier(string sideKey)
    {
        if (!BodyFluidSettings.enableLetdownReflex) return 1f;
        if (string.IsNullOrEmpty(sideKey) || letdownReflexByKey == null || !letdownReflexByKey.TryGetValue(sideKey, out float rVal))
            return 1f;
        float rRaw = Mathf.Clamp01(rVal);
        float boost = Mathf.Clamp(BodyFluidSettings.letdownReflexBoostMultiplier, 1f, 3f);
        if (boost > 1f)
        {
            if (rRaw < 1E-5f) return 1f;
            return Mathf.Max(1f, 1f + rRaw * (boost - 1f));
        }
        float minR = Mathf.Clamp01(BodyFluidSettings.letdownReflexMin);
        return Mathf.Max(minR, rRaw);
    }

    /// <summary>进水流速的 R 倍率（全侧平均，用于总产奶效率一行显示）。</summary>
    public float GetLetdownReflexFlowMultiplier()
    {
        if (!BodyFluidSettings.enableLetdownReflex) return 1f;
        var entries = PoolEntriesFor(Pawn);
        if ((entries?.Count ?? 0) == 0) return 1f;
        float sum = 0f;
        foreach (var e in entries)
            sum += GetLetdownReflexFlowMultiplier(e.Key);
        return entries.Count > 0 ? sum / entries.Count : 1f;
    }

    List<string> letdownKeyScratch;
    List<string> letdownRemoveScratch;
    List<BreastPoolEntry> letdownEntryScratch;

    static bool EntriesContainKey(IReadOnlyList<BreastPoolEntry> entries, string key)
    {
        if (entries == null) return false;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].Key == key) return true;
        }
        return false;
    }

    /// <summary>四层模型：各侧 R 指数衰减；仅保留当前池中存在的 key，避免字典无限增长。</summary>
    /// <param name="entries">可选；UpdateMilkPools 已有 entries 时传入，避免再扫乳池。</param>
    public void DecayLetdownReflex(float deltaTMinutes, IReadOnlyList<BreastPoolEntry> entries = null)
    {
        if (!BodyFluidSettings.enableLetdownReflex || deltaTMinutes <= 0f) return;
        if (letdownReflexByKey == null || letdownReflexByKey.Count == 0) return;
        float lambda = Mathf.Max(0.001f, BodyFluidSettings.letdownReflexDecayLambda);
        bool boostMode = BodyFluidSettings.letdownReflexBoostMultiplier > 1f;
        float minR = Mathf.Clamp01(BodyFluidSettings.letdownReflexMin);
        if (entries == null || entries.Count == 0)
        {
            letdownEntryScratch ??= new List<BreastPoolEntry>(4);
            Pawn?.GetBreastPoolEntries(letdownEntryScratch);
            entries = letdownEntryScratch;
        }
        letdownKeyScratch ??= new List<string>();
        letdownRemoveScratch ??= new List<string>();
        letdownKeyScratch.Clear();
        letdownRemoveScratch.Clear();
        foreach (var kv in letdownReflexByKey)
            letdownKeyScratch.Add(kv.Key);
        for (int i = 0; i < letdownKeyScratch.Count; i++)
        {
            string key = letdownKeyScratch[i];
            if (entries != null && !EntriesContainKey(entries, key))
            {
                letdownRemoveScratch.Add(key);
                continue;
            }
            float r = letdownReflexByKey[key] * Mathf.Exp(-lambda * deltaTMinutes);
            if (!boostMode && minR >= 1E-5f && r < minR) r = minR;
            if (r < 1E-5f)
            {
                // 加成模式：清掉 key，使倍率回到「无刺激=1」；旧模式保留 0 亦可
                letdownRemoveScratch.Add(key);
                continue;
            }
            letdownReflexByKey[key] = r;
        }
        for (int i = 0; i < letdownRemoveScratch.Count; i++)
            letdownReflexByKey.Remove(letdownRemoveScratch[i]);
    }

    /// <summary>四层模型：挤奶/吸奶刺激该侧，R += ΔR，Clamp 至 1。stimulusMult 乘在 ΔR 上（温和台 &gt;1，强力台 &lt;1）。</summary>
    public void AddLetdownReflexStimulus(string sideKey, float stimulusMult = 1f)
    {
        if (!BodyFluidSettings.enableLetdownReflex || string.IsNullOrEmpty(sideKey)) return;
        letdownReflexByKey ??= new Dictionary<string, float>();
        float deltaR = Mathf.Clamp(BodyFluidSettings.letdownReflexStimulusDeltaR, 0f, 1f);
        deltaR *= Pawn.GetLetdownStimulusGeneMultiplier();
        if (BodyFluidDefOf.BodyFluid_RitualLetdownBoost != null && Pawn.health?.hediffSet?.HasHediff(BodyFluidDefOf.BodyFluid_RitualLetdownBoost) == true)
            deltaR *= 1.5f;
        if (BodyFluidDefOf.BodyFluid_OxytocinLetdown != null && Pawn.health?.hediffSet?.HasHediff(BodyFluidDefOf.BodyFluid_OxytocinLetdown) == true)
            deltaR *= 1.65f;
        // 吸/哺/泵/护理路径统一吃停药与应激外乘（Gather 仍会再乘台/氛围）
        deltaR *= LactationPhysiologyHelper.GetLetdownStimulusMultiplier(Pawn, Comp_BodyFluidMilkable);
        deltaR *= Mathf.Max(0f, stimulusMult);
        float r = GetLetdownReflexRaw(sideKey);
        letdownReflexByKey[sideKey] = Mathf.Min(1f, r + Mathf.Clamp(deltaR, 0f, 1f));
    }

    /// <summary>停药等：各侧 R 乘 scale（&lt;1 压低喷乳）。</summary>
    public void ScaleAllLetdownReflex(float scale)
    {
        if (letdownReflexByKey == null || letdownReflexByKey.Count == 0) return;
        scale = Mathf.Clamp(scale, 0f, 2f);
        letdownKeyScratch ??= new List<string>();
        letdownKeyScratch.Clear();
        foreach (var kv in letdownReflexByKey)
            letdownKeyScratch.Add(kv.Key);
        for (int i = 0; i < letdownKeyScratch.Count; i++)
        {
            string key = letdownKeyScratch[i];
            letdownReflexByKey[key] = Mathf.Clamp01(letdownReflexByKey[key] * scale);
        }
    }

    /// <summary>对当前所有池侧施加一次喷乳刺激（仪式等）；scale 乘在设置 ΔR 上。</summary>
    public void ApplyLetdownStimulusToAllSides(float scale = 1f)
    {
        if (!BodyFluidSettings.enableLetdownReflex || scale <= 0f) return;
        var entries = PoolEntriesFor(Pawn);
        if (entries == null) return;
        letdownReflexByKey ??= new Dictionary<string, float>();
        float deltaR = Mathf.Clamp(BodyFluidSettings.letdownReflexStimulusDeltaR * scale, 0f, 1f);
        deltaR *= Pawn.GetLetdownStimulusGeneMultiplier();
        foreach (var e in entries)
        {
            if (string.IsNullOrEmpty(e.Key)) continue;
            float r = GetLetdownReflexRaw(e.Key);
            letdownReflexByKey[e.Key] = Mathf.Min(1f, r + deltaR);
        }
    }
}

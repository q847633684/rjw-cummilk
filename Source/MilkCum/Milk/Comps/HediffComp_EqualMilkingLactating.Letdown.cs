using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.World;
using RimWorld;
using Verse;
using UnityEngine;
using System;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using rjw;

public partial class HediffComp_EqualMilkingLactating : HediffComp_Lactating
{

    /// <summary>四层模型：当前喷乳反射 R∈[0,1]（用于总览显示）。未启用时返回 1；启用时为各侧 R 的加权平均，无数据时不低于 letdownReflexMin。</summary>
    public float GetLetdownReflex()
    {
        if (!EqualMilkingSettings.enableLetdownReflex) return 1f;
        var entries = Pawn?.GetBreastPoolEntries();
        if ((entries?.Count ?? 0) == 0) return Mathf.Clamp01(EqualMilkingSettings.letdownReflexMin);
        float sumR = 0f;
        int n = 0;
        foreach (var e in entries)
        {
            float r = GetLetdownReflexForSide(e.Key);
            float minR = Mathf.Clamp01(EqualMilkingSettings.letdownReflexMin);
            sumR += Mathf.Max(minR, r);
            n++;
        }
        return n > 0 ? Mathf.Clamp01(sumR / n) : Mathf.Clamp01(EqualMilkingSettings.letdownReflexMin);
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
        if (!EqualMilkingSettings.enableLetdownReflex) return 1f;
        return GetLetdownReflexRaw(sideKey);
    }

    /// <summary>
    /// 进水流速的 R 倍率（按侧）：无刺激（无 key）=1。
    /// 加成模式（boost&gt;1）：1+R×(boost−1)，用原始 R、不抬 minR；R≈0 时回到 1（与文档 §12.6 一致）。
    /// 旧模式：倍率=R，衰减后不低于 minR。
    /// </summary>
    public float GetLetdownReflexFlowMultiplier(string sideKey)
    {
        if (!EqualMilkingSettings.enableLetdownReflex) return 1f;
        if (string.IsNullOrEmpty(sideKey) || letdownReflexByKey == null || !letdownReflexByKey.TryGetValue(sideKey, out float rVal))
            return 1f;
        float rRaw = Mathf.Clamp01(rVal);
        float boost = Mathf.Clamp(EqualMilkingSettings.letdownReflexBoostMultiplier, 1f, 3f);
        if (boost > 1f)
        {
            if (rRaw < 1E-5f) return 1f;
            return Mathf.Max(1f, 1f + rRaw * (boost - 1f));
        }
        float minR = Mathf.Clamp01(EqualMilkingSettings.letdownReflexMin);
        return Mathf.Max(minR, rRaw);
    }

    /// <summary>进水流速的 R 倍率（全侧平均，用于总产奶效率一行显示）。</summary>
    public float GetLetdownReflexFlowMultiplier()
    {
        if (!EqualMilkingSettings.enableLetdownReflex) return 1f;
        var entries = Pawn?.GetBreastPoolEntries();
        if ((entries?.Count ?? 0) == 0) return 1f;
        float sum = 0f;
        foreach (var e in entries)
            sum += GetLetdownReflexFlowMultiplier(e.Key);
        return entries.Count > 0 ? sum / entries.Count : 1f;
    }

    /// <summary>四层模型：各侧 R 指数衰减；仅保留当前池中存在的 key，避免字典无限增长。</summary>
    /// <param name="validKeys">可选；UpdateMilkPools 已有 entries 时传入，避免再扫乳池。</param>
    public void DecayLetdownReflex(float deltaTMinutes, HashSet<string> validKeys = null)
    {
        if (!EqualMilkingSettings.enableLetdownReflex || deltaTMinutes <= 0f) return;
        if (letdownReflexByKey == null || letdownReflexByKey.Count == 0) return;
        float lambda = Mathf.Max(0.001f, EqualMilkingSettings.letdownReflexDecayLambda);
        bool boostMode = EqualMilkingSettings.letdownReflexBoostMultiplier > 1f;
        float minR = Mathf.Clamp01(EqualMilkingSettings.letdownReflexMin);
        validKeys ??= Pawn?.GetBreastPoolEntries()?.Select(e => e.Key).ToHashSet();
        var keys = letdownReflexByKey.Keys.ToList();
        var toRemove = new List<string>();
        foreach (string key in keys)
        {
            if (validKeys != null && !validKeys.Contains(key))
            {
                toRemove.Add(key);
                continue;
            }
            float r = letdownReflexByKey[key] * Mathf.Exp(-lambda * deltaTMinutes);
            if (!boostMode && minR >= 1E-5f && r < minR) r = minR;
            if (r < 1E-5f)
            {
                // 加成模式：清掉 key，使倍率回到「无刺激=1」；旧模式保留 0 亦可
                toRemove.Add(key);
                continue;
            }
            letdownReflexByKey[key] = r;
        }
        foreach (string key in toRemove)
            letdownReflexByKey.Remove(key);
    }

    /// <summary>四层模型：挤奶/吸奶刺激该侧，R += ΔR，Clamp 至 1。stimulusMult 乘在 ΔR 上（温和台 &gt;1，强力台 &lt;1）。</summary>
    public void AddLetdownReflexStimulus(string sideKey, float stimulusMult = 1f)
    {
        if (!EqualMilkingSettings.enableLetdownReflex || string.IsNullOrEmpty(sideKey)) return;
        letdownReflexByKey ??= new Dictionary<string, float>();
        float deltaR = Mathf.Clamp(EqualMilkingSettings.letdownReflexStimulusDeltaR, 0f, 1f);
        deltaR *= Pawn.GetLetdownStimulusGeneMultiplier();
        if (EMDefOf.EM_RitualLetdownBoost != null && Pawn.health?.hediffSet?.HasHediff(EMDefOf.EM_RitualLetdownBoost) == true)
            deltaR *= 1.5f;
        deltaR *= Mathf.Max(0f, stimulusMult);
        float r = GetLetdownReflexRaw(sideKey);
        letdownReflexByKey[sideKey] = Mathf.Min(1f, r + Mathf.Clamp(deltaR, 0f, 1f));
    }

    /// <summary>对当前所有池侧施加一次喷乳刺激（仪式等）；scale 乘在设置 ΔR 上。</summary>
    public void ApplyLetdownStimulusToAllSides(float scale = 1f)
    {
        if (!EqualMilkingSettings.enableLetdownReflex || scale <= 0f) return;
        var entries = Pawn?.GetBreastPoolEntries();
        if (entries == null) return;
        letdownReflexByKey ??= new Dictionary<string, float>();
        float deltaR = Mathf.Clamp(EqualMilkingSettings.letdownReflexStimulusDeltaR * scale, 0f, 1f);
        deltaR *= Pawn.GetLetdownStimulusGeneMultiplier();
        foreach (var e in entries)
        {
            if (string.IsNullOrEmpty(e.Key)) continue;
            float r = GetLetdownReflexRaw(e.Key);
            letdownReflexByKey[e.Key] = Mathf.Min(1f, r + deltaR);
        }
    }
}

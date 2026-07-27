using System.Collections.Generic;
using MilkCum.Core.Constants;
using UnityEngine;
using Verse;

namespace MilkCum.Fluids.Shared.Data;

/// <summary>N 池器官网络：将多个独立池抽象为节点图，供进水/导管阻力/扣量统一使用。</summary>
public sealed class FluidPoolNetwork
{
	public readonly struct Node
	{
		public readonly string Key;
		public readonly int PoolIndex;
		public readonly float BaseCapacity;
		public readonly float StretchCapacity;
		public readonly float Fullness;
		public readonly bool IsLeft;
		public readonly BodyPartRecord SourcePart;

		public Node(string key, int poolIndex, float baseCapacity, float stretchCapacity, float fullness, bool isLeft, BodyPartRecord sourcePart)
		{
			Key = key ?? "";
			PoolIndex = poolIndex;
			BaseCapacity = Mathf.Max(0.001f, baseCapacity);
			StretchCapacity = Mathf.Max(BaseCapacity, stretchCapacity);
			Fullness = Mathf.Max(0f, fullness);
			IsLeft = isLeft;
			SourcePart = sourcePart;
		}
	}

	private readonly List<Node> nodes = new();
	private readonly Dictionary<string, int> keyToIndex = new();
	private readonly Dictionary<int, List<int>> adjacency = new();
	/// <summary>Rebuild 排序缓冲，避免每次 LINQ OrderBy/ToList。</summary>
	private readonly List<FluidPoolEntry> sortScratch = new();

	public IReadOnlyList<Node> Nodes => nodes;
	public int Count => nodes.Count;

	public static FluidPoolNetwork Build(IReadOnlyList<FluidPoolEntry> entries, IReadOnlyDictionary<string, float> fullnessByKey)
	{
		var g = new FluidPoolNetwork();
		g.Rebuild(entries, fullnessByKey);
		return g;
	}

	/// <summary>清空并按当前 entries/满度重建；可复用同一实例以减少分配。</summary>
	public void Rebuild(IReadOnlyList<FluidPoolEntry> entries, IReadOnlyDictionary<string, float> fullnessByKey)
	{
		nodes.Clear();
		keyToIndex.Clear();
		foreach (var kv in adjacency)
			kv.Value.Clear();

		if (entries == null || entries.Count == 0) return;

		sortScratch.Clear();
		for (int i = 0; i < entries.Count; i++)
		{
			FluidPoolEntry e = entries[i];
			if (!string.IsNullOrEmpty(e.Key))
				sortScratch.Add(e);
		}
		sortScratch.Sort(static (a, b) =>
		{
			int c = a.PoolIndex.CompareTo(b.PoolIndex);
			return c != 0 ? c : string.CompareOrdinal(a.Key, b.Key);
		});

		for (int i = 0; i < sortScratch.Count; i++)
		{
			var e = sortScratch[i];
			float f = 0f;
			if (fullnessByKey != null && fullnessByKey.TryGetValue(e.Key, out float v)) f = v;
			var n = new Node(e.Key, e.PoolIndex, e.Capacity, PoolModelConstants.CapacityStretchCap(e.Capacity), f, e.IsLeft, e.SourcePart);
			keyToIndex[e.Key] = nodes.Count;
			nodes.Add(n);
		}

		for (int i = 0; i < nodes.Count; i++)
		{
			if (!adjacency.TryGetValue(i, out List<int> adj) || adj == null)
			{
				adj = new List<int>(2);
				adjacency[i] = adj;
			}
			else
				adj.Clear();
			if (i > 0) adj.Add(i - 1);
			if (i + 1 < nodes.Count) adj.Add(i + 1);
		}
	}

	public bool TryGetNode(string key, out Node node)
	{
		node = default;
		if (string.IsNullOrEmpty(key)) return false;
		if (!keyToIndex.TryGetValue(key, out int idx)) return false;
		if (idx < 0 || idx >= nodes.Count) return false;
		node = nodes[idx];
		return true;
	}

	public float GetPressureRatio01(string key)
	{
		if (!TryGetNode(key, out var n)) return 0f;
		return Mathf.Clamp01(n.Fullness / Mathf.Max(0.001f, n.StretchCapacity));
	}

	public float GetOutletHopFactor(string key, float hopPenaltyPerEdge = 0.15f)
	{
		if (!keyToIndex.TryGetValue(key, out int idx) || nodes.Count <= 1) return 1f;
		int minHopsToEdge = Mathf.Min(idx, (nodes.Count - 1) - idx);
		float p = Mathf.Max(0f, hopPenaltyPerEdge);
		return 1f / (1f + p * minHopsToEdge);
	}
}

using System;
using System.Collections.Generic;
using Verse;

namespace BodyFluid.Lactation;

public class LatexPartEssenceEntry
{
    public string bodyPartDefName;
    public float essenceCost = 0.85f;
}

/// <summary>
/// XML-configurable 5-layer anatomical assimilation cost table and organ tier multipliers.
/// Allows tuning or adding alien-race body parts purely via XML without recompiling C#.
/// </summary>
public class LatexAssimilationCostDef : Def
{
    public float tubeEssencePerHour = 0.85f;
    public float passiveSuitEssencePerDay = 0.35f;
    public float defaultPartCost = 0.85f;
    public float defaultMinorBoneCost = 1.70f;

    public float naturalMultiplier = 1.00f;
    public float mechanicalMultiplier = 1.25f;
    public float bionicMultiplier = 1.50f;
    public float archotechMultiplier = 2.00f;

    public List<LatexPartEssenceEntry> partCosts = new();

    Dictionary<string, float> _costCache;

    public bool TryGetPartCost(string bodyPartDefName, out float cost)
    {
        cost = 0f;
        if (string.IsNullOrEmpty(bodyPartDefName)) return false;

        if (_costCache == null)
        {
            _costCache = new Dictionary<string, float>(StringComparer.Ordinal);
            if (partCosts != null)
            {
                for (int i = 0; i < partCosts.Count; i++)
                {
                    LatexPartEssenceEntry e = partCosts[i];
                    if (e != null && !string.IsNullOrEmpty(e.bodyPartDefName))
                        _costCache[e.bodyPartDefName] = e.essenceCost;
                }
            }
        }

        return _costCache.TryGetValue(bodyPartDefName, out cost);
    }
}

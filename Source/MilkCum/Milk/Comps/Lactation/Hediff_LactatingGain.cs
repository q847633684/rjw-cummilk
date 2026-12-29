using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Comps;

/// <summary>药物诱发泌乳时的能力增益。capMods 由设置与产量倍率 yieldMult(Severity) 动态计算。</summary>
public class Hediff_LactatingGain : HediffWithComps
{
    private HediffStage _stage;
    private List<PawnCapacityModifier> _capMods;

    public override HediffStage CurStage
    {
        get
        {
            if (_stage == null) _stage = new HediffStage();
            float gainOffset = 0f;
            if (MilkCumSettings.lactatingGainEnabled)
            {
                var lact = pawn?.LactatingHediffComp();
                float pct = lact != null
                    ? lact.ResolvedDrugLactationGainCapModPercent()
                    : UnityEngine.Mathf.Clamp(MilkCumSettings.lactatingGainCapModPercent, 0f, 0.20f);
                if (pct > 0f)
                {
                    float severity = lact?.Parent?.Severity
                        ?? lact?.CurrentLactationAmount
                        ?? 0f;
                    float yield = MilkCum.Milk.Data.LactationHormoneMath.YieldMult(severity);
                    gainOffset = pct * yield;
                }
            }
            if (_capMods == null)
            {
                _capMods = new List<PawnCapacityModifier>
                {
                    new() { capacity = PawnCapacityDefOf.Consciousness, offset = gainOffset },
                    new() { capacity = PawnCapacityDefOf.Manipulation, offset = gainOffset },
                    new() { capacity = PawnCapacityDefOf.Moving, offset = gainOffset }
                };
            }
            else
            {
                _capMods[0].offset = gainOffset;
                _capMods[1].offset = gainOffset;
                _capMods[2].offset = gainOffset;
            }
            _stage.capMods = _capMods;
            return _stage;
        }
    }
}

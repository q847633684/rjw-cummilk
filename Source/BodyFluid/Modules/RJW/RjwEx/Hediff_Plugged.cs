using System.Linq;
using UnityEngine;
using Verse;
using rjw;

namespace BodyFluid.Gear;

/// <summary>Anal plug wear state; tight stages slowly stretch natural anus. Ported from rjw-ex.</summary>
public class Plugged : HediffWithComps
{
    public override void TickInterval(int delta)
    {
        base.TickInterval(delta);
        if (!pawn.IsHashIntervalTick(6000, delta)) return;
        int index = CurStageIndex;
        if (index <= 1) return;

        Hediff anusHd = GetAnus();
        if (anusHd == null) return;

        float diff = 0.01f * index;
        anusHd.Severity += diff;
        // BUG-10：塞子严重度下限钳到 0.05，避免 0 严重度残留。
        Severity = Mathf.Max(0.05f, Severity - diff);
    }

    Hediff GetAnus()
    {
        var list = pawn.GetAnusList();
        if (list.NullOrEmpty()) return null;
        return list.FirstOrDefault(hed => hed is Hediff_NaturalSexPart);
    }
}

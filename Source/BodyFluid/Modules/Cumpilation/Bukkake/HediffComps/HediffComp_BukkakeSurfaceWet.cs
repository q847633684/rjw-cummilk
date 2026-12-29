using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace Cumpilation.Bukkake;

/// <summary>DUR 覆液最上层：湿层随时间风干（变薄、发暗）；Severity/溅射量只洗浴清除。</summary>
public class HediffCompProperties_BukkakeSurfaceWet : HediffCompProperties
{
    public HediffCompProperties_BukkakeSurfaceWet() => compClass = typeof(HediffComp_BukkakeSurfaceWet);
}

public class HediffComp_BukkakeSurfaceWet : HediffComp
{
    /// <summary>1=刚覆上湿润高光，0=风干精斑（仍留 Severity 直至清洗）。</summary>
    float topWet01 = 1f;

    float headWet01 = 1f;

    public float TopWet01 => topWet01;

    public float Wet01ForOverlay(bool isHead) => isHead ? headWet01 : topWet01;

    public void MarkFresh(bool head, bool body)
    {
        if (head) headWet01 = 1f;
        if (body) topWet01 = 1f;
        if (parent?.pawn != null)
            parent.pawn.Drawer?.renderer?.SetAllGraphicsDirty();
    }

    /// <summary>洗浴/清洗身体：去掉 DUR 最上层风干变暗，不改 Splash Severity。</summary>
    public void ClearDryingTopLayer()
    {
        if (topWet01 >= 1f && headWet01 >= 1f) return;
        topWet01 = 1f;
        headWet01 = 1f;
        parent?.pawn?.Drawer?.renderer?.SetAllGraphicsDirty();
    }

    public override void CompPostMake()
    {
        base.CompPostMake();
        topWet01 = 1f;
        headWet01 = 1f;
    }

    public override void CompPostTickInterval(ref float severityAdjustment, int delta)
    {
        if (parent?.pawn == null) return;
        if (!parent.pawn.IsHashIntervalTick(300, delta)) return;
        float step = 0.0048f;
        bool changed = false;
        if (topWet01 > 0f)
        {
            topWet01 = Mathf.Max(0f, topWet01 - step);
            changed = true;
        }
        if (headWet01 > 0f)
        {
            headWet01 = Mathf.Max(0f, headWet01 - step);
            changed = true;
        }
        if (changed && parent.pawn.IsHashIntervalTick(1200, delta))
            parent.pawn.Drawer?.renderer?.SetAllGraphicsDirty();
    }

    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_Values.Look(ref topWet01, "BodyFluid.Bukkake.TopWet", 1f);
        Scribe_Values.Look(ref headWet01, "BodyFluid.Bukkake.HeadWet", 1f);
    }

    internal static bool IsHeadBodyPart(BodyPartRecord part)
    {
        if (part?.def?.defName == null) return false;
        string n = part.def.defName;
        return n == "Head" || n == "Jaw" || n == "Neck" || n == "Ear" || n == "Eye" || n == "Nose";
    }
}
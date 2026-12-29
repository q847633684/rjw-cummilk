using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>分娩时给 Lactating 写入或叠加分娩回乳储备，并把 Severity 至少抬到 0.5。</summary>
internal static class PoolModelBirthHelper
{
    public static void ApplyBirthPoolValues(Pawn mother)
    {
        var comp = mother?.LactatingHediffComp();
        if (comp == null) return;
        comp.AddFromBirth();
        // 哺育型：略灌池；透支型：保持空/低池（默认不灌）
        float birthMult = mother.GetBirthLactationGeneMultiplier();
        if (birthMult <= 1.05f) return;
        var milk = mother.Comp_BodyFluidMilkable();
        if (milk == null) return;
        // 分娩瞬间可能尚未 CompTick 同步 maxFullness；空池 SetFullness 按容量比例灌入
        milk.EnsureMaxFullnessFromEntries();
        if (milk.maxFullness <= 0.01f) return;
        float target = milk.maxFullness * Mathf.Clamp(0.25f * birthMult, 0.2f, 0.55f);
        if (milk.Fullness < target)
            milk.SetFullness(target);
    }
}

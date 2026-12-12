using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.World;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>分娩时给 Lactating 写入或叠加分娩回乳储备，并把 Severity 至少抬到 0.5。</summary>
internal static class PoolModelBirthHelper
{
    public static void ApplyBirthPoolValues(Pawn mother)
    {
        var hediff = mother?.health?.hediffSet?.GetFirstHediffOfDef(HediffDefOf.Lactating) as HediffWithComps;
        if (hediff?.comps == null) return;
        foreach (var c in hediff.comps)
        {
            if (c is HediffComp_EqualMilkingLactating comp)
            {
                comp.AddFromBirth();
                break;
            }
        }
        // 哺育型：略灌池；透支型：保持空/低池（默认不灌）
        float birthMult = mother.GetBirthLactationGeneMultiplier();
        if (birthMult > 1.05f)
        {
            var milk = mother.CompEquallyMilkable();
            if (milk != null)
            {
                // 分娩瞬间可能尚未 CompTick 同步 maxFullness；空池 SetFullness 按容量比例灌入
                milk.EnsureMaxFullnessFromEntries();
                if (milk.maxFullness > 0.01f)
                {
                    float target = milk.maxFullness * Mathf.Clamp(0.25f * birthMult, 0.2f, 0.55f);
                    if (milk.Fullness < target)
                        milk.SetFullness(target);
                }
            }
        }
    }
}


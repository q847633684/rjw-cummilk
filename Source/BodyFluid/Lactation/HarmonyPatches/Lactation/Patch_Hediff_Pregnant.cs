using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using BodyFluid.Core;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;
/// <summary>1.7：Hediff_Pregnant 在 Verse（不再在 RimWorld）。</summary>
[HarmonyPatch(typeof(Hediff_Pregnant))]
public static class Patch_Hediff_Pregnant
{
    /// <summary>
    /// 设计原则 2/7：仅 Postfix 挂接，不替换原版 DoBirthSpawn。分娩成功结束后再为母亲添加 Lactating / 初始化水池，避免 Prefix 在中途被其它模组拦截时误加，也减少与原版事后 AddHediff 的双次合并。
    /// 1.7 签名：DoBirthSpawn(Pawn mother, Pawn father)。
    /// </summary>
    static int CountChildren(Pawn mother)
    {
        if (mother?.relations?.Children == null) return 0;
        int n = 0;
        foreach (Pawn _ in mother.relations.Children)
            n++;
        return n;
    }

    [HarmonyPrefix]
    [HarmonyPatch(nameof(Hediff_Pregnant.DoBirthSpawn))]
    public static void DoBirthSpawn_Prefix(Pawn mother, ref int __state)
    {
        __state = CountChildren(mother);
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(Hediff_Pregnant.DoBirthSpawn))]
    public static void DoBirthSpawn_Postfix(Pawn mother, Pawn father, int __state)
    {
        if (mother?.health?.hediffSet == null) return;
        int babies = Mathf.Max(1, CountChildren(mother) - __state);
        if (mother.IsNormalAnimal())
        {
            mother.health.GetOrAddHediff(HediffDefOf.Lactating, mother.GetBreastOrChestPart());
            PoolModelBirthHelper.ApplyBirthPoolValues(mother);
            LactationPhysiologyHelper.NotifyBirthLactation(mother, babies);
            return;
        }
        if (mother.RaceProps?.Humanlike == true
            && !mother.health.hediffSet.HasHediff(HediffDefOf.Lactating))
        {
            mother.health.GetOrAddHediff(HediffDefOf.Lactating, mother.GetBreastOrChestPart());
        }
        // 人类分娩：若已有 Lactating（如药物）也叠加剩余天数+10、当前泌乳量+基础值
        if (mother.RaceProps?.Humanlike == true)
            PoolModelBirthHelper.ApplyBirthPoolValues(mother);
        PawnBodyUtilExtensions.TryGiveFirstLactationBirthMemory(mother);
        LactationPhysiologyHelper.NotifyBirthLactation(mother, babies);
    }
}


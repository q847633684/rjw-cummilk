using System;
using System.Collections.Generic;
using HarmonyLib;
using rjw;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Fluids.Cum.Common;

/// <summary>
/// Menstruation Fluids：MF 程序集仅运行时反射加载（见 <see cref="MenstruationFluidsReflection"/>），无 MF 时仍可加载 MilkCum.dll。
/// </summary>
public partial class FluidUtility
{
    public static float GetCumflationFluidCapacity(FluidsCumWithHediff fluidscum)
    {
        if (fluidscum == null)
            return 1f;
        Hediff cumholdheddif = fluidscum.container;
        if (MenstruationFluidsReflection.TryGetFluidsCumComp(cumholdheddif, out var fluidInCumhold))
        {
            float l1 = MenstruationFluidsReflection.TryGetL1AnalCumCapacityOrDefault(1f);
            return l1 * fluidInCumhold.Pawn.BodySize;
        }

        if (cumholdheddif.def is not HediffDef_SexPart sexPart || sexPart.genitalFamily != GenitalFamily.Vagina)
            return 1f;
        HediffComp vaginalCumhold = RjwMenstruationCoreReflection.TryGetMenstruationComp(cumholdheddif);
        if (vaginalCumhold == null)
            return 1f;
        if (!RjwMenstruationCoreReflection.TryGetMaxCumCapacityMl(vaginalCumhold, out float maxCap))
            return 1f;
        return maxCap * vaginalCumhold.Pawn.BodySize;
    }
}

/// <summary>与 MF 肛门列表项对应的池内视图；<see cref="MfAnalCumEntry"/> 为 MF 侧对象句柄（反射修改体积）。</summary>
public class FluidsCumWithHediff
{
    public Pawn sourcePawn;
    public SexFluidDef sexFluid;
    public float fluidVolume;
    public Color fluidColor;
    public Hediff container;
    public object MfAnalCumEntry;
}

public static class CreateFluidList
{
    public static List<FluidsCumWithHediff> GetSources(Hediff cumflationHediff)
    {
        Pawn pawn = cumflationHediff.pawn;
        var list = new List<FluidsCumWithHediff>();
        List<Hediff> cumholder;
        if (cumflationHediff.def == global::MilkCum.Fluids.Cum.MenstruationFluidsCompat.MenstruationCumflationAnal)
            cumholder = Genital_Helper.get_PartsHediffList(pawn, Genital_Helper.get_anusBPR(pawn));
        else
            cumholder = Genital_Helper.get_PartsHediffList(pawn, Genital_Helper.get_genitalsBPR(pawn));

        foreach (Hediff cumholdheddif in cumholder)
        {
            if (MenstruationFluidsReflection.TryGetFluidsCumComp(cumholdheddif, out var fluidInCumhold))
            {
                foreach (object c in MenstruationFluidsReflection.EnumerateAnalCumEntries(fluidInCumhold))
                {
                    MenstruationFluidsReflection.ReadFluidsCumEntry(c, out var sp, out var sf, out var vol, out var col);
                    if (vol <= 0f) continue;
                    list.Add(new FluidsCumWithHediff
                    {
                        sourcePawn = sp,
                        sexFluid = sf ?? DefOfs.Cum,
                        fluidVolume = vol,
                        fluidColor = col,
                        container = cumholdheddif,
                        MfAnalCumEntry = c
                    });
                }
            }
            else
            {
                if (cumholdheddif.def is not HediffDef_SexPart sexPart || sexPart.genitalFamily != GenitalFamily.Vagina)
                    continue;
                HediffComp vaginalCumhold = RjwMenstruationCoreReflection.TryGetMenstruationComp(cumholdheddif);
                if (vaginalCumhold == null) continue;
                foreach (object element in MenstruationFluidsReflection.EnumerateVaginalCumEntries(vaginalCumhold))
                {
                    Thing cumThing = RjwMenstruationCoreReflection.GetCumThing(element);
                    ThingDef filthDef = RjwMenstruationCoreReflection.GetCumFilthDef(element);
                    if (cumThing == null && filthDef == null)
                        continue;
                    List<SexFluidDef> allFluids = DefDatabase<SexFluidDef>.AllDefsListForReading;
                    SexFluidDef correctSexFluid = null;
                    foreach (SexFluidDef fluid in allFluids)
                    {
                        if ((fluid.consumable == cumThing?.def && fluid.consumable != null)
                            || (fluid.filth == filthDef && fluid.filth != null))
                        {
                            correctSexFluid = fluid;
                            break;
                        }
                    }

                    list.Add(new FluidsCumWithHediff
                    {
                        sourcePawn = RjwMenstruationCoreReflection.GetCumPawn(element),
                        sexFluid = correctSexFluid ?? DefOfs.Cum,
                        fluidVolume = RjwMenstruationCoreReflection.GetCumVolume(element),
                        fluidColor = new Color(1f, 1f, 1f),
                        container = cumholdheddif,
                        MfAnalCumEntry = null
                    });
                }
            }
        }

        if (list.Count == 0)
        {
            list.Add(new FluidsCumWithHediff
            {
                sourcePawn = pawn,
                sexFluid = DefDatabase<SexFluidDef>.GetNamed("Cum"),
                fluidVolume = 10f,
                fluidColor = new Color(1f, 1f, 1f),
                container = null,
                MfAnalCumEntry = null
            });
        }

        return list;
    }
}

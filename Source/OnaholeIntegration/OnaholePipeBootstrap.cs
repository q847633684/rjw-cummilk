using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MilkCum.Compat;
using PipeSystem;
using RimWorld;
using Verse;

namespace MilkCum.OnaholeIntegration;

/// <summary>
/// Onahole × VEF 管网：确保人奶与精液瓶能进 Onahole 床接驳的乳井管道（独立程序集，未装 Onahole 不加载）。
/// </summary>
[StaticConstructorOnStartup]
public static class OnaholePipeBootstrap
{
    static OnaholePipeBootstrap()
    {
        if (!OnaholeCompat.Installed) return;
        if (!ModsConfig.IsActive("oskarpotocki.vanillafactionsexpanded.core")) return;

        var harmony = new Harmony("com.akaster.rimworld.mod.milkcum.onahole.pipe");
        Type pipeType = AccessTools.TypeByName("RJW_Onahole.PipeNetwork");
        MethodInfo register = pipeType != null ? AccessTools.Method(pipeType, "RegisterPipeNets") : null;
        if (register == null)
        {
            Log.Message("[MilkCum] Onahole PipeNetwork not found; pipe soft link skipped.");
            return;
        }

        harmony.Patch(register, postfix: new HarmonyMethod(typeof(OnaholePipeBootstrap), nameof(RegisterPipeNets_Postfix)));
        Log.Message("[MilkCum] Onahole pipe soft link active.");
    }

    public static void RegisterPipeNets_Postfix()
    {
        Type pipeType = AccessTools.TypeByName("RJW_Onahole.PipeNetwork");
        FieldInfo netsField = pipeType != null ? AccessTools.Field(pipeType, "pipeNets") : null;
        if (netsField?.GetValue(null) is not Dictionary<ThingDef, PipeNetDef> pipeNets) return;

        TryRegister(pipeNets, "MilkCum_HumanMilk", "MilkCum_HumanMilkNet");
        TryRegister(pipeNets, "Cumpilation_Cum", "MilkCum_SemenNet");
    }

    static void TryRegister(Dictionary<ThingDef, PipeNetDef> pipeNets, string thingDefName, string netDefName)
    {
        ThingDef thing = DefDatabase<ThingDef>.GetNamedSilentFail(thingDefName);
        PipeNetDef net = DefDatabase<PipeNetDef>.GetNamedSilentFail(netDefName);
        if (thing == null || net == null || pipeNets.ContainsKey(thing)) return;
        pipeNets[thing] = net;
    }
}
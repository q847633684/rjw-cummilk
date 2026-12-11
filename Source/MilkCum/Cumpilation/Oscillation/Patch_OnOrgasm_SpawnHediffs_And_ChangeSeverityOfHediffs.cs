using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using rjw;
using Verse;

namespace Cumpilation.Oscillation
{
    [HarmonyPatch(typeof(SexUtility), nameof(SexUtility.SatisfyPersonal))] // Actual on orgasm method
    public static class Patch_OnOrgasm_SpawnHediffs_And_ChangeSeverityOfHediffs
    {
        static List<HediffDef> _spawnOnOrgasmDefs;

        static List<HediffDef> SpawnOnOrgasmDefs
        {
            get
            {
                if (_spawnOnOrgasmDefs == null)
                {
                    _spawnOnOrgasmDefs = new List<HediffDef>();
                    foreach (HediffDef hDef in DefDatabase<HediffDef>.AllDefsListForReading)
                    {
                        if (hDef.HasModExtension<HediffDefModExtension_SpawnOnOrgasm>())
                            _spawnOnOrgasmDefs.Add(hDef);
                    }
                }
                return _spawnOnOrgasmDefs;
            }
        }

        public static void Postfix(SexProps props)
        {
            if (!Settings.EnableOscillationMechanics) return;

            if (props == null || props.pawn == null) return;
            if (props.orgasms <= 0) return;

            Pawn pawn = props.pawn;
            if (pawn.health?.hediffSet == null) return;

            // 写实卫星轻联动：Oscillation 开启且喷乳反射开启时，高潮临时抬各侧 R（不改 L）
            TryBoostLetdownOnOrgasm(pawn);

            // 动物波动需单独开关；喷乳抬 R 已在上方完成
            if (!Settings.EnableOscillationMechanicsForAnimals && pawn.IsAnimal()) return;

            BodyPartRecord bodyPartRecord = Genital_Helper.get_genitalsBPR(pawn);

            // First: Spawn all Hediffs that spawn on Orgasm. This has to be handled first, as maybe "blocking" hediffs appear, or we want to increase the severity of something that first has to spawn.
            foreach (HediffDef hediffDef in SpawnOnOrgasmDefs)
            {
                // If the pawn has the hediff, do nothing
                if (pawn.health.hediffSet.HasHediff(hediffDef)) continue;

                HediffDefModExtension_SpawnOnOrgasm spawnExt = hediffDef.GetModExtension<HediffDefModExtension_SpawnOnOrgasm>();
                if (spawnExt != null && spawnExt.IsValidPawn(pawn) && spawnExt.GetSexPartHediffs(pawn).Count() > 0)
                {
                    // Otherwise: Spawn the Hediff with Severity 0
                    Hediff spawned = pawn.health.AddHediff(hediffDef, bodyPartRecord);
                    spawned.Severity = 0;
                    ModLog.Debug($"Spawned {spawned.def.defName} on {pawn} because of orgasm. {pawn} was valid because of Part(s): {spawnExt.GetSexPartHediffs(pawn).Select(hed => hed.Def.defName).Cast<String>().Join()}");
                }
            }

            var HediffsToRemove = new List<Hediff>();

            // Second: Increase all Relevant Hediffs
            foreach (Hediff hediff in pawn.health.hediffSet.hediffs)
            {
                if (hediff != null && hediff.TryGetComp<HediffComp_ChangeSeverityOnOrgasm>() != null)
                {
                    var comp = hediff.TryGetComp<HediffComp_ChangeSeverityOnOrgasm>();
                    hediff.Severity += comp.Props.severityChange;

                    ModLog.Debug($"Changed Severity for  {hediff.def.defName} on {pawn} by {comp.Props.severityChange} because of orgasm.");
                    if (hediff.Severity <= 0)
                        HediffsToRemove.Add(hediff);
                }
            }

            // Last: Cleanup / Remove all now-0-hediffs. This needs to be done to avoid concurrent-modification-exceptions.
            foreach (Hediff hediff in HediffsToRemove)
            {
                pawn.health.RemoveHediff(hediff);
            }
        }

        /// <summary>
        /// Oscillation×喷乳反射：高潮抬 R。
        /// 若已开 rjwSexBoostLetdown，则由 JobDriver_Sex End 统一抬 R，此处跳过，避免同一次性爱双抬。
        /// </summary>
        static void TryBoostLetdownOnOrgasm(Pawn pawn)
        {
            if (EqualMilkingSettings.rjwSexBoostLetdown) return; // 单入口：End 路径负责
            if (!EqualMilkingSettings.enableLetdownReflex || pawn?.health?.hediffSet == null) return;
            var lactating = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Lactating) as HediffWithComps;
            var comp = lactating?.TryGetComp<HediffComp_EqualMilkingLactating>();
            if (comp == null) return;
            var entries = pawn.GetBreastPoolEntries();
            if (entries == null) return;
            foreach (var e in entries)
                comp.AddLetdownReflexStimulus(e.Key);
        }
    }
}

using System.Collections.Generic;
using System;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.Lactation;

/// <summary>挤奶强度：温和偏 R/低炎；强力偏速度产量、略抬炎症。见 记忆库/逻辑.md §12.10。</summary>
public enum MilkingIntensityMode : byte
{
    Normal = 0,
    Gentle = 1,
    Force = 2
}

public class Building_Milking : Building_Storage
{
    public MilkingIntensityMode intensityMode = MilkingIntensityMode.Normal;

    [Unsaved] int milkingVisualUserId = -1;
    [Unsaved] Pawn milkingVisualUser;
    [Unsaved] float milkingVisualProgress;
    [Unsaved] float milkingVisualWorkTotal = 1f;

    public Pawn MilkingVisualUser => milkingVisualUser;
    public float MilkingVisualProgress01 =>
        Mathf.Clamp01(milkingVisualProgress / Mathf.Max(0.001f, milkingVisualWorkTotal));

    public void SyncMilkingVisual(Pawn user, float progress, float workTotal)
    {
        milkingVisualUser = user;
        milkingVisualUserId = user?.thingIDNumber ?? -1;
        milkingVisualProgress = progress;
        milkingVisualWorkTotal = Mathf.Max(0.001f, workTotal);
    }

    public void ClearMilkingVisual()
    {
        milkingVisualUser = null;
        milkingVisualUserId = -1;
        milkingVisualProgress = 0f;
        milkingVisualWorkTotal = 1f;
    }

    public bool VisualSessionMatches(Pawn user) =>
        user != null && user.thingIDNumber == milkingVisualUserId && milkingVisualProgress > 0.001f;

    /// <summary>PipeSystem 程序集注入的入管桥（委托桥模式，替代原 Harmony 补丁）：返回 true 表示已处理（含部分入管后销毁），调用方不再落地。</summary>
    public static Func<Building_Milking, Thing, bool> TryPlaceMilkToPipeNet;

    public bool IsPowered => this.TryGetComp<CompPowerTrader>() != null && BodyFluid.Lactation.BuildingPowerUtility.IsPowered(this);
    public bool IsPoweredOrManual => BodyFluid.Lactation.BuildingPowerUtility.IsPowered(this);

    public void PlaceMilkThing(Thing milkThing)
    {
        if (!BodyFluid.Compat.RjwGenesCompat.BlocksMilkPipe(milkThing)
            && TryPlaceMilkToPipeNet != null && TryPlaceMilkToPipeNet(this, milkThing))
            return;
        GenPlace.TryPlaceThing(milkThing, this.Position, this.Map, ThingPlaceMode.Near);
    }

    public bool CanBeUsedBy(Pawn pawn)
    {
        if (this.IsForbiddenHeld(pawn)) return false;
        if (!IsPoweredOrManual) return false;
        // 束臂衣拦截自操作/押送他人上挤奶机（无论手动或电动）
        if (BodyFluid.Lactation.BodyPortResolver.IsWearingArmbinder(pawn)) return false;
        if (this.TryGetComp<CompPowerTrader>() != null)
            return true;
        return pawn.RaceProps.Humanlike && pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation);
    }

    float ModeSpeedMult() => intensityMode switch
    {
        MilkingIntensityMode.Gentle => 0.75f,
        MilkingIntensityMode.Force => 1.25f,
        _ => 1f
    };

    float ModeYieldMult() => intensityMode switch
    {
        MilkingIntensityMode.Gentle => 0.9f,
        MilkingIntensityMode.Force => 1.1f,
        _ => 1f
    };

    /// <summary>挤完后对炎症 I 的脉冲（温和负、强力正）；Normal=0。</summary>
    public float InflammationPulse() => intensityMode switch
    {
        MilkingIntensityMode.Gentle => -0.02f,
        MilkingIntensityMode.Force => 0.05f,
        _ => 0f
    };

    /// <summary>喷乳反射刺激倍率；温和抬高。</summary>
    public float LetdownStimulusMult() => intensityMode switch
    {
        MilkingIntensityMode.Gentle => 1.35f,
        MilkingIntensityMode.Force => 0.75f,
        _ => 1f
    };

    public float SpeedOffset()
    {
        if (!IsPoweredOrManual) return 0f;
        // BUG-11：原读 equippedStatOffsets（仅装备生效字段）；已迁移至 statBases。
        float bas = this.def.statBases?.GetStatValueFromList(StatDefOf.AnimalGatherSpeed, 0f) ?? 0f;
        return bas * ModeSpeedMult();
    }

    public float YieldOffset()
    {
        if (!IsPoweredOrManual) return 0f;
        // BUG-11：原读 equippedStatOffsets；已迁移至 statBases。
        float bas = this.def.statBases?.GetStatValueFromList(StatDefOf.AnimalGatherYield, 0f) ?? 0f;
        return bas * ModeYieldMult();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref intensityMode, "BodyFluid.MilkingIntensityMode", MilkingIntensityMode.Normal);
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos())
        {
            if (gizmo is Command_Action command_Action && (command_Action.defaultLabel == "CommandCopyZoneSettingsLabel".Translate()
                                                        || command_Action.defaultLabel == "CommandPasteZoneSettingsLabel".Translate()
                                                        || command_Action.defaultLabel == "LinkStorageSettings".Translate()))
                continue;
            yield return gizmo;
        }

        yield return new Command_Action
        {
            defaultLabel = IntensityLabelKey().Translate(),
            defaultDesc = "BodyFluid.MilkingModeDesc".Translate(),
            icon = TexCommand.ForbidOff,
            action = () =>
            {
                intensityMode = intensityMode switch
                {
                    MilkingIntensityMode.Normal => MilkingIntensityMode.Gentle,
                    MilkingIntensityMode.Gentle => MilkingIntensityMode.Force,
                    _ => MilkingIntensityMode.Normal
                };
            }
        };

        string classicStyleName = ClassicStyleDefName();
        if (classicStyleName != null && this.TryGetComp<CompStyleable>() != null)
        {
            ThingStyleDef classicStyle = DefDatabase<ThingStyleDef>.GetNamedSilentFail(classicStyleName);
            if (classicStyle != null)
            {
                bool isClassic = this.StyleDef == classicStyle;
                string iconPath = isClassic ? this.def.graphicData?.texPath : classicStyle.graphicData?.texPath;
                Texture2D icon = GetCachedStyleIcon(iconPath) ?? TexCommand.RearmTrap;
                yield return new Command_Action
                {
                    defaultLabel = (isClassic ? "BodyFluid.MilkingStyleClassic" : "BodyFluid.MilkingStyleDefault").Translate(),
                    defaultDesc = "BodyFluid.MilkingStyleDesc".Translate(),
                    icon = icon,
                    action = () =>
                    {
                        this.SetStyleDef(isClassic ? null : classicStyle);
                        if (this.Spawned)
                            this.Map.mapDrawer.MapMeshDirty(this.Position, MapMeshFlagDefOf.Things);
                    }
                };
            }
        }
    }

    static readonly Dictionary<string, Texture2D> CachedStyleIcons = new();

    static Texture2D GetCachedStyleIcon(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        if (CachedStyleIcons.TryGetValue(path, out Texture2D tex)) return tex;
        tex = ContentFinder<Texture2D>.Get(path, reportFailure: false);
        CachedStyleIcons[path] = tex;
        return tex;
    }

    string ClassicStyleDefName()
    {
        if (this.def == BodyFluidDefOf.BodyFluid_MilkingPump)
            return "BodyFluid_Style_MilkingPump_Classic";
        if (this.def == BodyFluidDefOf.BodyFluid_MilkingElectric)
            return "BodyFluid_Style_MilkingElectric_Classic";
        return null;
    }

    string IntensityLabelKey() => intensityMode switch
    {
        MilkingIntensityMode.Gentle => "BodyFluid.MilkingModeGentle",
        MilkingIntensityMode.Force => "BodyFluid.MilkingModeForce",
        _ => "BodyFluid.MilkingModeNormal"
    };
}

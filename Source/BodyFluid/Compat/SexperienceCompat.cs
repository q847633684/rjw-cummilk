using System;
using System.Reflection;
using HarmonyLib;
using BodyFluid.Core;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Compat;

/// <summary>Sexperience：挤奶/允许吸奶完成时给 Sex 技能少量 XP；以及处女膜/Virgin 特质双向软反射同步。</summary>
public static class SexperienceCompat
{
    const string ModId = "rjw.sexperience";
    const int DegreeFemaleDamagedVirgin = -1;
    const int DegreeFemaleAfterSurgery = 1;
    const int DegreeFemaleVirgin = 2;

    static bool _resolved;
    static SkillDef _sexSkill;
    static TraitDef _virginTrait;
    static MethodInfo _removeVirginMethod;
    static MethodInfo _addVirginMethod;
    static MethodInfo _generateVirginMethod;
    static bool _syncingExternal;

    public static bool IsActive => ModsConfig.IsActive(ModId);

    static void Ensure()
    {
        if (_resolved) return;
        _resolved = true;
        if (!IsActive) return;
        _sexSkill = DefDatabase<SkillDef>.GetNamedSilentFail("Sex");
        _virginTrait = DefDatabase<TraitDef>.GetNamedSilentFail("Virgin");
        Type handlerType = AccessTools.TypeByName("RJWSexperience.Virginity.TraitHandler");
        if (handlerType != null)
        {
            _removeVirginMethod = AccessTools.Method(handlerType, "RemoveVirginTrait", new[] { typeof(Pawn) });
            _addVirginMethod = AccessTools.Method(handlerType, "AddVirginTrait", new[] { typeof(Pawn) });
            _generateVirginMethod = AccessTools.Method(handlerType, "GenerateVirginTrait", new[] { typeof(Pawn) });
        }
    }

    public static void ApplyPatches(Harmony harmony)
    {
        if (harmony == null || !IsActive) return;
        Ensure();
        var postfix = new HarmonyMethod(typeof(SexperienceCompat), nameof(SyncHymenAfterTraitChange_Postfix));
        TryPatch(harmony, _removeVirginMethod, postfix);
        TryPatch(harmony, _addVirginMethod, postfix);
        TryPatch(harmony, _generateVirginMethod, postfix);
    }

    static void TryPatch(Harmony harmony, MethodInfo target, HarmonyMethod postfix)
    {
        if (target == null) return;
        try
        {
            harmony.Patch(target, postfix: postfix);
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[BodyFluid] Sexperience patch {target.DeclaringType?.Name}.{target.Name} failed: {ex.Message}", 0x53455851);
        }
    }

    static void SyncHymenAfterTraitChange_Postfix(Pawn pawn)
    {
        if (_syncingExternal || pawn == null) return;
        pawn.GetAnatomyComp()?.SyncHymenFromExternal();
    }

    /// <summary>返回 Sexperience 视角下该角色处女膜是否完好；未启用或无特质容器时返回 null。</summary>
    public static bool? TryGetHymenIntact(Pawn pawn)
    {
        if (!IsActive || pawn?.story?.traits == null) return null;
        Ensure();
        if (_virginTrait == null) return null;
        Trait t = pawn.story.traits.GetTrait(_virginTrait);
        return t != null && t.Degree > 0;
    }

    /// <summary>
    /// 同步 BodyFluid 处女膜破裂到 Sexperience。
    /// 返回 true 表示 Sexperience 已启用并接管处理（调用方无需再额外落血）；false 表示未启用或无法处理。
    /// </summary>
    public static bool TryBreakSexperienceHymen(Pawn pawn, bool fromSex)
    {
        if (!IsActive || pawn?.story?.traits == null) return false;
        Ensure();
        if (_virginTrait == null) return false;
        Trait virgin = pawn.story.traits.GetTrait(_virginTrait);
        if (virgin == null || virgin.Degree <= 0) return true;

        _syncingExternal = true;
        try
        {
            if (fromSex || virgin.Degree == DegreeFemaleAfterSurgery)
            {
                if (_removeVirginMethod != null)
                {
                    _removeVirginMethod.Invoke(null, new object[] { pawn });
                }
                else
                {
                    SpawnHymenBloodFilth(pawn);
                    pawn.story.traits.RemoveTrait(virgin);
                }
            }
            else
            {
                SpawnHymenBloodFilth(pawn);
                pawn.story.traits.RemoveTrait(virgin);
                pawn.story.traits.GainTrait(new Trait(_virginTrait, DegreeFemaleDamagedVirgin, forced: true));
            }
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[BodyFluid] Sexperience break hymen sync failed: {ex.Message}", 0x53455852);
            return false;
        }
        finally
        {
            _syncingExternal = false;
        }
        return true;
    }

    /// <summary>同步 BodyFluid 处女膜修复到 Sexperience。</summary>
    public static void NotifyBodyFluidHymenRepaired(Pawn pawn)
    {
        if (!IsActive || pawn?.story?.traits == null) return;
        if (TryGetHymenIntact(pawn) == true) return;
        Ensure();
        if (_addVirginMethod == null) return;

        _syncingExternal = true;
        try
        {
            _addVirginMethod.Invoke(null, new object[] { pawn });
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[BodyFluid] Sexperience repair hymen sync failed: {ex.Message}", 0x53455853);
        }
        finally
        {
            _syncingExternal = false;
        }
    }

    static void SpawnHymenBloodFilth(Pawn pawn)
    {
        if (pawn.Spawned && !pawn.Dead && pawn.Map != null)
            FilthMaker.TryMakeFilth(pawn.Position, pawn.Map, ThingDefOf.Filth_Blood, pawn.LabelShort, 1, FilthSourceFlags.Pawn);
    }

    public static void LearnFromMilking(Pawn doer, float xp = 40f)
    {
        if (!BodyFluidSettings.enableSexperienceMilkingXp || doer?.skills == null) return;
        Ensure();
        if (_sexSkill == null) return;
        try
        {
            doer.skills.Learn(_sexSkill, xp);
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[BodyFluid] Sexperience XP failed: {ex.Message}", 0x53455850);
        }
    }
}

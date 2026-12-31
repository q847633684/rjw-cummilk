using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>
/// 中式精细家庭称谓 UI 补丁。不改 PawnRelationDef，只改社交卡关系文案。
/// Hook：RimWorld.SocialCardUtility 私有方法
///   private static string GetRelationsString(CachedSocialTabEntry entry, Pawn selPawnForSocialInfo)
/// CachedSocialTabEntry 为 SocialCardUtility 私有嵌套类，字段 otherPawn / relations 经反射读取。
/// </summary>
[HarmonyPatch]
public static class Patch_ChineseKinship_GetRelationsString
{
    static FieldInfo _otherPawnField;
    static FieldInfo _relationsField;

    static MethodBase TargetMethod() =>
        AccessTools.Method(typeof(SocialCardUtility), "GetRelationsString");

    /// <summary>目标方法不存在（未来版本改名）时静默跳过补丁。</summary>
    static bool Prepare() => TargetMethod() != null;

    /// <summary>中式精细称谓；无论语言均附加乳母/乳兄弟姐妹标签。</summary>
    public static void Postfix(object entry, Pawn selPawnForSocialInfo, ref string __result)
    {
        if (entry == null || selPawnForSocialInfo == null)
            return;

        EnsureFields(entry.GetType());
        if (_otherPawnField == null || _relationsField == null)
            return;

        Pawn other = _otherPawnField.GetValue(entry) as Pawn;
        var relations = _relationsField.GetValue(entry) as List<PawnRelationDef>;
        if (other == null)
            return;

        try
        {
            if (ChineseKinshipHelper.ShouldApply && relations != null && relations.Count > 0)
                __result = ChineseKinshipHelper.FormatRelationsString(selPawnForSocialInfo, other, relations, __result);
            else
                __result = ChineseKinshipHelper.AppendExtraKinshipLabels(selPawnForSocialInfo, other, __result);
            __result = SocialBondNotesHelper.AppendRowShortTags(selPawnForSocialInfo, other, __result);
        }
        catch (System.Exception ex)
        {
            Log.WarningOnce($"[BodyFluid] Chinese kinship relations UI failed: {ex.Message}",
                selPawnForSocialInfo.thingIDNumber ^ (other.thingIDNumber * 397));
        }
    }

    static void EnsureFields(System.Type entryType)
    {
        if (_otherPawnField != null && _relationsField != null)
            return;
        _otherPawnField = AccessTools.Field(entryType, "otherPawn");
        _relationsField = AccessTools.Field(entryType, "relations");
    }
}

/// <summary>点子 C：社交卡悬停附加多路径宗族/乳亲/活性契约称谓详单。</summary>
[HarmonyPatch]
public static class Patch_ChineseKinship_GetPawnRowTooltip
{
    static FieldInfo _otherPawnField;

    static MethodBase TargetMethod() =>
        AccessTools.Method(typeof(SocialCardUtility), "GetPawnRowTooltip");

    static bool Prepare() => TargetMethod() != null;

    public static void Postfix(object entry, Pawn selPawnForSocialInfo, ref string __result)
    {
        if (entry == null || selPawnForSocialInfo == null) return;
        if (_otherPawnField == null)
            _otherPawnField = AccessTools.Field(entry.GetType(), "otherPawn");
        Pawn other = _otherPawnField?.GetValue(entry) as Pawn;
        if (other == null) return;

        try
        {
            string breakdown = ChineseKinshipHelper.BuildKinshipTooltipBreakdown(selPawnForSocialInfo, other);
            if (!string.IsNullOrEmpty(breakdown))
                __result = string.IsNullOrEmpty(__result) ? breakdown : __result + "\n\n" + breakdown;
            string bondNotes = SocialBondNotesHelper.BuildSocialTooltipNotes(selPawnForSocialInfo, other);
            if (!string.IsNullOrEmpty(bondNotes))
                __result = string.IsNullOrEmpty(__result) ? bondNotes : __result + "\n\n" + bondNotes;
        }
        catch (System.Exception ex)
        {
            Log.WarningOnce($"[BodyFluid] Chinese kinship tooltip UI failed: {ex.Message}",
                selPawnForSocialInfo.thingIDNumber ^ (other.thingIDNumber * 397));
        }
    }
}

using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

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

        if (ChineseKinshipHelper.ShouldApply && relations != null && relations.Count > 0)
            __result = ChineseKinshipHelper.FormatRelationsString(selPawnForSocialInfo, other, relations, __result);
        else
            __result = ChineseKinshipHelper.AppendMilkKinshipLabels(selPawnForSocialInfo, other, __result);
    }

    static void EnsureFields(System.Type entryType)
    {
        if (_otherPawnField != null && _relationsField != null)
            return;
        _otherPawnField = AccessTools.Field(entryType, "otherPawn");
        _relationsField = AccessTools.Field(entryType, "relations");
    }
}

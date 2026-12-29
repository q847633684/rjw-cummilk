using System.Collections.Generic;
using Verse;

namespace BodyFluid.Lactation;

/// <summary>
/// DevMode 启动自检：统计哪些人形/HAR 外星种族 BodyDef 完整命中 6 个真实部位，哪些仍走回退路径。
/// 普通玩家模式下零日志开销。
/// </summary>
public static class AnatomyRaceAudit
{
    public static void LogHumanlikeBodyCoverage()
    {
        if (!Prefs.DevMode) return;

        BodyPartDef leftBreast = DefDatabase<BodyPartDef>.GetNamedSilentFail("BodyFluid_LeftBreast");
        BodyPartDef bladder = DefDatabase<BodyPartDef>.GetNamedSilentFail("BodyFluid_Bladder");
        BodyPartDef rectum = DefDatabase<BodyPartDef>.GetNamedSilentFail("BodyFluid_Rectum");
        if (leftBreast == null && bladder == null && rectum == null) return;

        var seen = new HashSet<string>();
        var matched = new List<string>();
        var fallback = new List<string>();

        var things = DefDatabase<ThingDef>.AllDefsListForReading;
        for (int i = 0; i < things.Count; i++)
        {
            ThingDef td = things[i];
            BodyDef body = td?.race?.Humanlike == true ? td.race.body : null;
            if (body == null || string.IsNullOrEmpty(body.defName) || !seen.Add(body.defName))
                continue;

            bool hasBreast = leftBreast != null && body.AllParts.Exists(p => p?.def == leftBreast);
            bool hasBladder = bladder != null && body.AllParts.Exists(p => p?.def == bladder);
            bool hasRectum = rectum != null && body.AllParts.Exists(p => p?.def == rectum);

            if (hasBreast && hasBladder && hasRectum)
                matched.Add(body.defName);
            else
                fallback.Add($"{body.defName}(B:{(hasBreast ? 1 : 0)}/U:{(hasBladder ? 1 : 0)}/A:{(hasRectum ? 1 : 0)})");
        }

        string okList = matched.Count > 0 ? string.Join(", ", matched) : "none";
        string fbList = fallback.Count > 0 ? string.Join(", ", fallback) : "none";
        Log.Message($"[BodyFluid] Humanlike BodyDef audit — matched real parts ({matched.Count}): [{okList}]; fallback ({fallback.Count}): [{fbList}]");
    }
}

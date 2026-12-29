using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;

namespace BodyFluid.RJW;

/// <summary>
/// 口塞按性别/头宽窄/脸型选 worn 图（移植自 rjw-ex Gag_ResolveApparelGraphics）。
/// 无此补丁时只用通用朝向图，尖脸/宽脸可能对不齐。
/// </summary>
public static class GagApparelGraphicPatch
{
    static BodyPartGroupDef _teeth;
    static readonly object GagTexCacheLock = new();
    static readonly Dictionary<string, bool> GagTexExistsCache = new();

    static bool HasGagTex(string path)
    {
        lock (GagTexCacheLock)
        {
            if (GagTexExistsCache.TryGetValue(path, out bool cached))
                return cached;
        }
        bool exists = ContentFinder<Texture2D>.Get($"{path}_south", reportFailure: false) != null;
        lock (GagTexCacheLock)
        {
            GagTexExistsCache[path] = exists;
        }
        return exists;
    }

    static BodyPartGroupDef Teeth
        => _teeth ??= DefDatabase<BodyPartGroupDef>.GetNamedSilentFail("Teeth");

    /// <summary>仅口塞（牙齿部位的 bondage_gear）走自定义路径；其余放行原版。形参勿绑未使用的 forStatue 名。</summary>
    public static bool TryHandlePrefix(Apparel apparel, ref bool __result, ref ApparelGraphicRecord rec)
    {
        if (Teeth == null
            || apparel is not bondage_gear
            || apparel.def?.apparel?.bodyPartGroups == null
            || !apparel.def.apparel.bodyPartGroups.Contains(Teeth))
            return true;

        Pawn pawn = apparel.Wearer;
        if (pawn?.story?.headType == null)
        {
            rec = new ApparelGraphicRecord(null, null);
            __result = false;
            return false;
        }

        string wornPath = apparel.def.apparel.wornGraphicPath;
        string headPath = pawn.story.headType.graphicPath;
        if (wornPath.NullOrEmpty() || headPath.NullOrEmpty())
            return true;

        string gender = pawn.gender == Gender.None ? "Female" : pawn.gender.ToString();
        string crown = pawn.story.headType.narrow ? "Narrow" : "Average";
        string face = headPath.Contains("Pointy") ? "Pointy"
            : headPath.Contains("Wide") ? "Wide"
            : "Normal";

        string path = $"{wornPath}_{gender}_{crown}_{face}";
        // 第三方口塞若无脸型拆分图，回退原版，避免粉红缺图。
        if (!HasGagTex(path))
            return true;

        Vector2 drawSize = apparel.def.graphicData?.drawSize ?? Vector2.one;
        Graphic graphic = GraphicDatabase.Get<Graphic_Multi>(
            path, ShaderDatabase.Cutout, drawSize, apparel.DrawColor);
        rec = new ApparelGraphicRecord(graphic, apparel);
        __result = true;
        return false;
    }
}

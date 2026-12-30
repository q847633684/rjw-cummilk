using System;
using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.Latex;

/// <summary>
/// 通用服装视觉风格扩展：任意 ThingDef 只需在 XML 中挂载本扩展即可启用
/// 暗黑漆面 / 半透明乳胶 / 轻纱薄透 / 彩色漆面 运行时材质风格化，
/// 以及可选的新版 SAR ApparelBodyParts 贴图别名复用。零 Tick、不进存档。
/// </summary>
public sealed class DefModExtension_ApparelVisualStyle : DefModExtension
{
    public LatexVisualMode visualMode = LatexVisualMode.None;
    /// <summary>透明/轻纱模式基础透明度倍率（&lt; 0 使用预设默认值）。</summary>
    public float alphaScale = -1f;
    /// <summary>高光/透明度增量倍率（&lt; 0 使用预设默认值）。</summary>
    public float glossBoost = -1f;
    /// <summary>乳胶模式压暗系数（&lt; 0 使用预设默认值）。</summary>
    public float darkenFactor = -1f;
    /// <summary>可选染色叠加（默认白色不染色）。</summary>
    public Color tint = Color.white;
    /// <summary>可选：复用另一件服装的新版 SAR ApparelBodyParts/&lt;alias&gt; 文件夹。</summary>
    public string sarApparelPartAlias;
    /// <summary>透明模式启动时自动补齐 SizedApparel_ShowPrivateCrotch，避免底层身体被 SAR 隐藏。</summary>
    public bool revealUnderwearInSar = true;
}

/// <summary>
/// 由 <see cref="StartupThingDefScan"/> 单次扫描填充的通用服装视觉样式与 SAR 别名索引。
/// </summary>
public static class ApparelVisualStyleRegistry
{
    private static readonly Dictionary<string, string> _sarAliases = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, ApparelVisualParams> _groundParams = new(StringComparer.Ordinal);

    public static void CollectDef(ThingDef def)
    {
        DefModExtension_ApparelVisualStyle ext = def?.GetModExtension<DefModExtension_ApparelVisualStyle>();
        if (ext == null) return;

        if (!string.IsNullOrEmpty(ext.sarApparelPartAlias) && !string.IsNullOrEmpty(def.defName))
            _sarAliases[def.defName] = ext.sarApparelPartAlias;

        if (ext.visualMode != LatexVisualMode.None && !string.IsNullOrEmpty(def.graphicData?.texPath))
        {
            _groundParams[GroundKey(def.graphicData.texPath, ext.visualMode)] =
                ApparelVisualParams.FromPreset(ext.visualMode, LivingLatexLineage.None, ext);
        }

        if (ext.revealUnderwearInSar
            && LatexApparelVisualCache.IsTransparent(ext.visualMode)
            && def.apparel != null)
        {
            def.apparel.tags ??= new List<string>();
            if (!def.apparel.tags.Contains("SizedApparel_ShowPrivateCrotch"))
                def.apparel.tags.Add("SizedApparel_ShowPrivateCrotch");
        }

        ApplyGroundGraphic(def, ext);
    }

    static void ApplyGroundGraphic(ThingDef def, DefModExtension_ApparelVisualStyle ext)
    {
        if (def?.graphicData == null || ext.visualMode == LatexVisualMode.None)
            return;
        if (def.graphicData.shaderType == ShaderTypeDefOf.CutoutComplex)
            return;

        Type graphicClass = ext.visualMode switch
        {
            LatexVisualMode.ActiveOpaque => typeof(Graphic_ActiveLatexSingle),
            LatexVisualMode.ActiveTransparent => typeof(Graphic_TransparentLatexSingle),
            LatexVisualMode.Sheer => typeof(Graphic_SheerApparelSingle),
            LatexVisualMode.Glossy => typeof(Graphic_GlossyApparelSingle),
            _ => null,
        };
        if (graphicClass == null)
            return;

        def.graphicData.graphicClass = graphicClass;
        if (LatexApparelVisualCache.IsTransparent(ext.visualMode))
            def.graphicData.shaderType = ShaderTypeDefOf.Transparent;
    }

    public static bool TryGetSarAlias(string defName, out string alias)
    {
        if (string.IsNullOrEmpty(defName))
        {
            alias = null;
            return false;
        }
        StartupThingDefScan.EnsureScanned();
        return _sarAliases.TryGetValue(defName, out alias);
    }

    public static ApparelVisualParams ResolveGroundParams(string path, LatexVisualMode mode)
    {
        StartupThingDefScan.EnsureScanned();
        if (!string.IsNullOrEmpty(path)
            && _groundParams.TryGetValue(GroundKey(path, mode), out ApparelVisualParams registered))
            return registered;
        return ApparelVisualParams.FromPreset(mode);
    }

    static string GroundKey(string path, LatexVisualMode mode)
        => ((int)mode).ToString() + "|" + path;
}

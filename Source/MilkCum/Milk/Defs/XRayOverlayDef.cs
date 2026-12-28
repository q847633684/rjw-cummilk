using System.Collections.Generic;
using MilkCum.Milk.Data;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Defs;

/// <summary>
/// 数据驱动 X-Ray / 纸娃娃扩展图层 Def（类 RJW Menstruation 分层 XML+PNG 扩展架构）。
/// 第三方种族/胎儿/避孕环/器官扩展模组只需编写 XML 与透明 PNG，无需任何 C# 代码。
/// </summary>
public class XRayOverlayDef : Def
{
    /// <summary>目标渲染槽位（如 WombFetus / WombOvum / WombDevice / DollOuter）。</summary>
    public XRayOverlaySlot slot = XRayOverlaySlot.WombDevice;

    /// <summary>性别过滤。</summary>
    public XRayOverlaySexFilter sexFilter = XRayOverlaySexFilter.Any;

    /// <summary>限定种族 defName（空 = 不限）。</summary>
    public List<string> raceDefNames;

    /// <summary>限定异种 defName（Biotech；空 = 不限）。</summary>
    public List<string> xenotypeDefNames;

    /// <summary>要求拥有列表中任意一个 HediffDef（空 = 不限）。</summary>
    public List<string> requiredHediffDefNames;

    /// <summary>要求拥有列表中任意一个 GeneDef（Biotech；空 = 不限）。</summary>
    public List<string> requiredGeneDefNames;

    /// <summary>仅卵生/虫卵妊娠时生效。</summary>
    public bool onlyEggPregnancy = false;

    /// <summary>排除卵生/虫卵妊娠。</summary>
    public bool excludeEggPregnancy = false;

    /// <summary>进度下限（&lt; 0 表示不限；妊娠传孕期 0..1，否则取匹配 Hediff 的 Severity）。</summary>
    public float minProgress = -1f;

    /// <summary>进度上限（&gt; 1.5 表示不限）。</summary>
    public float maxProgress = 2f;

    /// <summary>标准 RimWorld Textures/ 路径（通过 ContentFinder 加载）。</summary>
    public string texPath;

    /// <summary>可选：相对定义本 Def 模组 Assets/ 目录的无损 PNG 路径（不走 DXT 压缩）。</summary>
    public string assetRelPath;

    /// <summary>在目标画布中的归一化中心坐标与宽高。</summary>
    public float uvX = 0.50f;
    public float uvY = 0.45f;
    public float uvW = 0.22f;
    public float uvH = 0.22f;

    /// <summary>是否随进度缩放（如胎儿随孕周长大）。</summary>
    public bool scaleWithProgress = false;
    public float minScale = 0.45f;
    public float maxScale = 1.05f;

    /// <summary>顺时针旋转角度（度）。</summary>
    public float rotationDeg = 0f;

    /// <summary>叠加染色。</summary>
    public Color tint = Color.white;

    /// <summary>同槽位绘制顺序（小在下，大在上）。</summary>
    public int layerOrder = 0;

    /// <summary>同类规则排序优先级微调。</summary>
    public int priority = 0;

    /// <summary>是否替代该槽位的内置默认图形（例如自定义种族胎儿替换人类胎儿/避孕环）。</summary>
    public bool replaceSlotDefault = false;

    /// <summary>多胎/多卵/多寄生虫时是否按数量重复排布。</summary>
    public bool repeatForMultiCount = false;
    public float multiSpreadX = 0.045f;
    public float multiSpreadY = 0.025f;

    /// <summary>最小/最大实例数量筛选（0 = 不限；用于区分单胎 vs 专用双胞胎 3D 构图 vs 3+ 平铺）。</summary>
    public int minMultiCount = 0;
    public int maxMultiCount = 0;

    /// <summary>是否按所在腔室 Mask 像素级裁切透明叠加层（防穿模越出宫腔/膀胱/直肠）。</summary>
    public bool clipToChamberMask = false;

    /// <summary>当 clipToChamberMask 为 true 时，是否按当前帧腔室 Mask 的真实包围盒自动居中并自适应缩放（解决 15 档骨盆扩张后固定 UV 漂出子宫被裁空的问题）。</summary>
    public bool anchorToClipMask = true;

    /// <summary>轻动画帧数与播放帧率（&lt;= 1 为静态单张；推荐 6–8 帧轻动画）。</summary>
    public int frameCount = 1;
    public float fps = 6f;

    /// <summary>限定正在使用或连接的建筑 ThingDef（空 = 不限；如挤奶台、FuckMachine、Building_LatexBed）。</summary>
    public List<string> buildingDefNames;

    /// <summary>透明度脉冲速度与幅度（pulseSpeed &lt;= 0 关闭）。</summary>
    public float pulseSpeed = 0f;
    public float pulseAmplitude = 0f;

    /// <summary>可选：在 X-Ray 侧边栏显示的胶囊标签文本。</summary>
    public string sidebarBadge;
    public Color sidebarBadgeColor = new(0.85f, 0.90f, 1f, 1f);
}

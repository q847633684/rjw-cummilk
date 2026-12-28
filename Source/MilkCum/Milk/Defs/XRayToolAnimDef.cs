using System.Collections.Generic;
using MilkCum.Milk.Data;
using Verse;

namespace MilkCum.Milk.Defs;

/// <summary>
/// 数据驱动 X-Ray 2.0 工具生物力学动画 Def（取代硬编码 <c>XRayV2ThrustKind</c>）。
/// 第三方模组或 Blender 管线只需编写 XML + 分层帧/Mask PNG，即可挂载新的阴道/子宫/肛门/尿道/乳房/口腔工具序列。
/// </summary>
public class XRayToolAnimDef : Def
{
    /// <summary>目标生物力学槽位（Vaginal / Uterine / Anal / Urethral / Mammary / Oral）。</summary>
    public XRayToolAnimSlot slot = XRayToolAnimSlot.Vaginal;

    /// <summary>性别过滤。</summary>
    public XRayOverlaySexFilter sexFilter = XRayOverlaySexFilter.FemaleOnly;

    /// <summary>限定当前 JobDef 名称（支持 *keyword* 子串通配；空 = 不限）。</summary>
    public List<string> jobDefNames;

    /// <summary>要求拥有列表中任意一个 HediffDef（支持 *keyword* 子串通配；空 = 不限）。</summary>
    public List<string> hediffDefNames;

    /// <summary>要求穿戴列表中任意一个 Apparel ThingDef（支持 *keyword* 子串通配；空 = 不限）。</summary>
    public List<string> apparelDefNames;

    /// <summary>要求自身或性伴侣生殖器 Hediff 含列表中任意一个 RJW partTag 或 defName 关键字。</summary>
    public List<string> rjwPartTags;

    /// <summary>要求正在使用或连接的建筑 ThingDef（空 = 不限）。</summary>
    public List<string> buildingDefNames;

    /// <summary>内置语义快捷开关（供核心 XML 无硬编码匹配 RJW 动态性交与便携/纳米泵）。</summary>
    public bool matchLiveVaginalSex = false;
    public bool matchLiveAnalSex = false;
    public bool matchMachineSex = false;
    public bool matchVaginalVibrator = false;
    public bool matchBreastPump = false;

    /// <summary>帧序列目录（相对 Assets/XRayV2/，如 Frames 或 Tools/Vaginal_Vibrator）。</summary>
    public string framesDir;

    /// <summary>视觉帧文件名前缀（加载 &lt;framesDir&gt;/&lt;framePrefix&gt;_00.png）。</summary>
    public string framePrefix = "Frame";

    /// <summary>可选：逐帧动态 Mask 前缀（如 Mask → &lt;framesDir&gt;/Mask_00.png；支持 1/2 分辨率自动上采样）。</summary>
    public string dynamicMaskPrefix;

    /// <summary>可选：静态共享 Mask 相对路径（相对 Assets/XRayV2/，如 Frames/SexMask_F_Base.png；支持 1/2 分辨率）。</summary>
    public string staticMaskRelPath;

    /// <summary>序列帧数量（pingPong=true 时填单程帧数，如 12 帧往复）。</summary>
    public int frameCount = 24;

    /// <summary>对称往复 Ping-Pong 播放（仅导 12 帧单程，运行时正播+倒播）。</summary>
    public bool pingPong = false;

    /// <summary>常规 / 机械 / 射精状态播放频率（Hz）。</summary>
    public float speedHz = 0.85f;
    public float machineSpeedHz = 1.45f;
    public float ejacSpeedHz = 1.05f;

    /// <summary>倍速播放上限钳制（规范：3 倍速 ≤ 1.4x）。</summary>
    public float maxTimeScaleCap = 1.4f;

    /// <summary>射精搏动停留相位区间 [0..1]。</summary>
    public float ejacDwellMin01 = 0.44f;
    public float ejacDwellMax01 = 0.56f;

    /// <summary>孕期或宫内有大体积内容物时禁用（例如宫腔侵入 Path_Uterine 防穿模）。</summary>
    public bool blockDuringPregnancy = false;

    /// <summary>优先级微调（大者优先）。</summary>
    public int priority = 0;

    /// <summary>启用该动画时是否隐藏旧版叠加阴道震动棒贴片（避免双重绘制）。</summary>
    public bool suppressesVaginalVibratorOverlay = false;
}

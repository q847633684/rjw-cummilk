using System.Collections.Generic;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Gear;
using BodyFluid.Lactation;
using BodyFluid.RJW;
using RimWorld;
using Verse;

namespace BodyFluid.Latex;

public enum NanoArmorLayer : byte
{
    Body = 0,
    Robe = 1,
    Hood = 2
}

/// <summary>
/// 活体/纳米紧身衣单一 Def 的动态覆盖部位、图层冲突、分级护甲与防寒隔热策略。
/// 取代旧版 Apparel_NanoOpenings.xml 多 Def 替换方案。
/// </summary>
public static class NanoSuitCoveragePolicy
{
    static readonly HashSet<string> SuitBodyGroups = new()
    {
        "Torso", "Shoulders", "Arms", "Hands", "Legs", "Feet",
        "ChestBPG", "GenitalsBPG", "AnusBPG"
    };

    static readonly HashSet<string> RobeBodyGroups = new()
    {
        "Torso", "Neck", "Shoulders", "Arms", "Legs"
    };

    static readonly HashSet<string> HeadBodyGroups = new()
    {
        "FullHead", "UpperHead", "Eyes", "Teeth", "Mouth"
    };

    static readonly HashSet<string> ExplicitUnderSkinLayers = new()
    {
        "BeltsOnSkinBondage",
        "BodyFluid_Underwear",
        "Underwear",
        "UnderwearTop",
        "BeltsOnSkin"
    };

    static readonly HashSet<string> IntimateOnlyGroups = new()
    {
        "ChestBPG", "GenitalsBPG", "AnusBPG"
    };

    public static bool IsDynamicMorphSuit(ThingDef def)
    {
        string n = def?.defName;
        return n == "BodyFluid_NanoBodysuit" || n == "LL_LivingLatexCatsuit";
    }

    public static bool IsDynamicMorphSuit(Thing thing) => IsDynamicMorphSuit(thing?.def);

    public static bool IsT3NanoBodysuit(ThingDef def) => def?.defName == "BodyFluid_NanoBodysuit";

    public static bool HasBuiltInRobeMorph(ThingDef def) => IsT3NanoBodysuit(def);

    public static bool HasBuiltInHoodMorph(ThingDef def) => IsT3NanoBodysuit(def);

    public static Comp_NanoBodysuit FindDynamicMorphSuit(Pawn pawn)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return null;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap != null && IsDynamicMorphSuit(ap.def))
            {
                Comp_NanoBodysuit comp = ap.TryGetComp<Comp_NanoBodysuit>();
                if (comp != null) return comp;
            }
        }
        return null;
    }

    public static bool CoversBodyPartGroup(Comp_NanoBodysuit nano, BodyPartGroupDef bp)
    {
        if (nano?.Suit?.def == null || bp == null) return false;
        string g = bp.defName;
        if (g.NullOrEmpty()) return false;

        if (nano.BodyForm == NanoBodyForm.Suit)
        {
            if (g == "ChestBPG") return !nano.OpenBreasts;
            if (g == "GenitalsBPG") return !nano.OpenGenitals;
            if (g == "AnusBPG") return !nano.OpenAnus;
            if (SuitBodyGroups.Contains(g)) return true;
        }
        else if (nano.BodyForm == NanoBodyForm.Harness)
        {
            if (g == "Torso") return true;
        }

        if (nano.RobeWorn && HasBuiltInRobeMorph(nano.Suit.def) && RobeBodyGroups.Contains(g))
            return true;

        if (nano.HoodForm != NanoHoodForm.None && HasBuiltInHoodMorph(nano.Suit.def) && HeadBodyGroups.Contains(g))
            return true;

        return false;
    }

    public static bool PartInGroupSet(BodyPartRecord part, HashSet<string> groups)
    {
        if (part?.groups == null || groups == null) return false;
        for (int i = 0; i < part.groups.Count; i++)
        {
            string dn = part.groups[i]?.defName;
            if (dn != null && groups.Contains(dn))
                return true;
        }
        return false;
    }

    public static bool PartHasGroup(BodyPartRecord part, string groupDefName)
    {
        if (part?.groups == null || groupDefName.NullOrEmpty()) return false;
        for (int i = 0; i < part.groups.Count; i++)
        {
            if (part.groups[i]?.defName == groupDefName)
                return true;
        }
        return false;
    }

    public static bool BodyCoversPart(Comp_NanoBodysuit nano, BodyPartRecord part)
    {
        if (nano == null || part == null) return false;
        if (nano.BodyForm == NanoBodyForm.Suit)
            return PartInGroupSet(part, SuitBodyGroups);
        if (nano.BodyForm == NanoBodyForm.Harness)
            return PartHasGroup(part, "Torso");
        return false;
    }

    public static bool RobeCoversPart(Comp_NanoBodysuit nano, BodyPartRecord part)
    {
        if (nano?.Suit?.def == null || part == null) return false;
        return nano.RobeWorn && HasBuiltInRobeMorph(nano.Suit.def) && PartInGroupSet(part, RobeBodyGroups);
    }

    public static bool HoodCoversPart(Comp_NanoBodysuit nano, BodyPartRecord part)
    {
        if (nano?.Suit?.def == null || part == null) return false;
        return nano.HoodForm != NanoHoodForm.None
            && HasBuiltInHoodMorph(nano.Suit.def)
            && PartInGroupSet(part, HeadBodyGroups);
    }

    public static bool CoversBodyPart(Apparel apparel, BodyPartRecord part)
    {
        if (apparel?.def?.apparel == null || part == null) return false;
        if (!IsDynamicMorphSuit(apparel.def))
            return apparel.def.apparel.CoversBodyPart(part);

        Comp_NanoBodysuit nano = apparel.TryGetComp<Comp_NanoBodysuit>();
        if (nano == null) return false;
        return BodyCoversPart(nano, part) || RobeCoversPart(nano, part) || HoodCoversPart(nano, part);
    }

    public static float GetDynamicArmorBase(Comp_NanoBodysuit nano, StatDef armorStat, NanoArmorLayer layer)
    {
        if (nano?.Suit?.def == null || armorStat == null) return 0f;
        bool isT3 = IsT3NanoBodysuit(nano.Suit.def);
        bool sharp = armorStat == StatDefOf.ArmorRating_Sharp;
        bool blunt = armorStat == StatDefOf.ArmorRating_Blunt;
        bool heat = armorStat == StatDefOf.ArmorRating_Heat;
        if (!sharp && !blunt && !heat) return 0f;

        switch (layer)
        {
            case NanoArmorLayer.Body:
                if (nano.BodyForm == NanoBodyForm.Suit)
                {
                    if (isT3) return sharp ? 0.92f : (blunt ? 0.58f : 0.68f);
                    return sharp ? 0.62f : (blunt ? 0.36f : 0.46f);
                }
                if (nano.BodyForm == NanoBodyForm.Harness)
                {
                    if (isT3) return sharp ? 0.30f : (blunt ? 0.20f : 0.24f);
                    return sharp ? 0.22f : (blunt ? 0.14f : 0.18f);
                }
                return 0f;

            case NanoArmorLayer.Robe:
                if (!isT3 || !nano.RobeWorn) return 0f;
                return sharp ? 0.50f : (blunt ? 0.32f : 0.38f);

            case NanoArmorLayer.Hood:
                if (!isT3 || nano.HoodForm == NanoHoodForm.None) return 0f;
                if (nano.HoodForm == NanoHoodForm.Glory)
                    return sharp ? 0.48f : (blunt ? 0.28f : 0.36f);
                return sharp ? 0.55f : (blunt ? 0.32f : 0.40f);

            default:
                return 0f;
        }
    }

    public static float GetDynamicInsulation(Comp_NanoBodysuit nano, bool heat)
    {
        if (nano?.Suit?.def == null) return 0f;
        bool isT3 = IsT3NanoBodysuit(nano.Suit.def);
        float total = 0f;

        if (nano.BodyForm == NanoBodyForm.Suit)
            total += isT3 ? (heat ? 18f : 25f) : (heat ? 14f : 20f);
        else if (nano.BodyForm == NanoBodyForm.Harness)
            total += isT3 ? (heat ? 8f : 10f) : (heat ? 6f : 8f);

        if (isT3 && nano.RobeWorn)
            total += heat ? 18f : 25f;

        if (isT3 && nano.HoodForm != NanoHoodForm.None)
            total += heat ? 10f : 12f;

        return total;
    }

    public static bool ConflictsWithWornNanoSuit(Comp_NanoBodysuit nano, ThingDef otherDef, BodyDef body, out UnifiedBodyPort blockedPort)
    {
        blockedPort = UnifiedBodyPort.None;
        if (nano?.Suit?.def == null || otherDef?.apparel == null) return false;
        return ConflictsWithState(
            nano.Suit.def,
            nano.BodyForm,
            nano.RobeWorn,
            nano.HoodForm,
            nano.OpenBreasts,
            nano.OpenGenitals,
            nano.OpenAnus,
            nano.OpenUrethra,
            otherDef,
            body,
            out blockedPort);
    }

    public static bool ConflictsWithState(
        ThingDef suitDef,
        NanoBodyForm bodyForm,
        bool robeWorn,
        NanoHoodForm hoodForm,
        bool openBreasts,
        bool openGenitals,
        bool openAnus,
        bool openUrethra,
        ThingDef otherDef,
        BodyDef body,
        out UnifiedBodyPort blockedPort)
    {
        blockedPort = UnifiedBodyPort.None;
        if (suitDef == null || otherDef?.apparel == null || otherDef == suitDef) return false;
        if (!IsDynamicMorphSuit(suitDef)) return false;

        // 豁免：纹身、全息锁项链、纯颈部项圈（仅占 Neck）不与紧身衣本体冲突
        if (IsAlwaysAllowedAccessory(otherDef))
            return false;

        // 1. 头套冲突：纳米衣戴着任意头套时占用 Overhead 头部
        if (hoodForm != NanoHoodForm.None && HasBuiltInHoodMorph(suitDef) && IsOverheadHeadgear(otherDef))
        {
            blockedPort = UnifiedBodyPort.Head;
            return true;
        }

        // 2. 乳胶袍冲突：纳米衣开启乳胶袍时占用 Middle 层（躯干/颈/肩/臂/腿）
        if (robeWorn && HasBuiltInRobeMorph(suitDef) && HasLayer(otherDef, "Middle") && OverlapsGroupSet(otherDef, RobeBodyGroups))
            return true;

        // 3. 贴身内搭与功能器具冲突（严格 4 级优先序，绝不对 defName 扫 "bra" 子串）
        if (TryClassifyUnderSkinItem(otherDef, out UnifiedBodyPort devicePorts, out bool isNonDeviceUnderwear, out bool coversTorsoUnderSkin))
        {
            if (bodyForm == NanoBodyForm.Suit)
            {
                if (isNonDeviceUnderwear)
                    return true;
                if (devicePorts != UnifiedBodyPort.None)
                {
                    if ((devicePorts & UnifiedBodyPort.Breasts) != 0 && !openBreasts)
                    {
                        blockedPort |= UnifiedBodyPort.Breasts;
                        return true;
                    }
                    if ((devicePorts & UnifiedBodyPort.Genitals) != 0 && !openGenitals)
                    {
                        blockedPort |= UnifiedBodyPort.Genitals;
                        return true;
                    }
                    if ((devicePorts & UnifiedBodyPort.Anus) != 0 && !openAnus)
                    {
                        blockedPort |= UnifiedBodyPort.Anus;
                        return true;
                    }
                    if ((devicePorts & UnifiedBodyPort.Urethra) != 0 && !openUrethra)
                    {
                        blockedPort |= UnifiedBodyPort.Urethra;
                        return true;
                    }
                }
            }
            else if (bodyForm == NanoBodyForm.Harness)
            {
                // 束带占 BeltsOnSkinBondage + OnSkin，仅覆盖 Torso
                if (coversTorsoUnderSkin)
                    return true;
            }
        }

        // 4. 日常贴身衣层 (OnSkin) 冲突
        if (HasLayer(otherDef, "OnSkin"))
        {
            if (bodyForm == NanoBodyForm.Suit && OverlapsGroupSet(otherDef, SuitBodyGroups))
                return true;
            if (bodyForm == NanoBodyForm.Harness && HasBodyPartGroup(otherDef, "Torso"))
                return true;
        }

        return false;
    }

    /// <summary>
    /// 4 级优先序判定贴身内搭/功能器具：
    /// (1) 已知本模组 Def / Comp / 器具类型 → 映射到对应开口；
    /// (2) 显式贴身内搭层（BeltsOnSkinBondage 等）→ 非功能器具一律按贴身内搭拦截；
    /// (3) bodyPartGroups 严格落于私密部位组且非功能器具 → 按贴身内搭拦截；
    /// (4) 第三方 apparel.tags 含 Underwear / Lingerie → 按贴身内搭拦截。
    /// </summary>
    static bool TryClassifyUnderSkinItem(
        ThingDef def,
        out UnifiedBodyPort devicePorts,
        out bool isNonDeviceUnderwear,
        out bool coversTorsoUnderSkin)
    {
        devicePorts = UnifiedBodyPort.None;
        isNonDeviceUnderwear = false;
        coversTorsoUnderSkin = false;

        if (def?.apparel == null) return false;

        // 优先序 1：已知功能器具（开口开启时允许穿戴）
        UnifiedBodyPort ports = ResolveKnownDevicePorts(def);
        if (ports != UnifiedBodyPort.None)
        {
            devicePorts = ports;
            coversTorsoUnderSkin = HasExplicitUnderSkinLayer(def) && HasBodyPartGroup(def, "Torso");
            return true;
        }

        // 优先序 2：显式贴身内搭层（如 BeltsOnSkinBondage；锁链束身带/乳链手铐/普通内衣内裤/束带均落在此处）
        if (HasExplicitUnderSkinLayer(def))
        {
            isNonDeviceUnderwear = true;
            coversTorsoUnderSkin = HasBodyPartGroup(def, "Torso");
            return true;
        }

        // 优先序 3：bodyPartGroups 严格落于 {ChestBPG, GenitalsBPG, AnusBPG}
        var bpgs = def.apparel.bodyPartGroups;
        if (bpgs != null && bpgs.Count > 0)
        {
            bool allIntimate = true;
            for (int i = 0; i < bpgs.Count; i++)
            {
                string dn = bpgs[i]?.defName;
                if (dn == null || !IntimateOnlyGroups.Contains(dn))
                {
                    allIntimate = false;
                    break;
                }
            }
            if (allIntimate)
            {
                isNonDeviceUnderwear = true;
                return true;
            }
        }

        // 优先序 4：第三方 apparel.tags 仅检查标签（绝不扫 defName 子串）
        var tags = def.apparel.tags;
        if (tags != null)
        {
            for (int i = 0; i < tags.Count; i++)
            {
                string t = tags[i];
                if (t == null) continue;
                if (t == "Underwear" || t == "Lingerie" || t == "RJW_Underwear" || t == "SizedApparel_Underwear")
                {
                    isNonDeviceUnderwear = true;
                    return true;
                }
            }
        }

        return false;
    }

    public static UnifiedBodyPort ResolveKnownDevicePorts(ThingDef def)
    {
        if (def == null) return UnifiedBodyPort.None;
        UnifiedBodyPort ports = UnifiedBodyPort.None;
        string n = def.defName;

        // 胸部器具
        if (def.GetCompProperties<CompProperties_PortableBreastPump>() != null
            || BodyFluidNippleJewelryHelper.IsBodyFluidNippleJewelry(def)
            || BodyFluidNippleJewelryHelper.IsS16ConflictingNippleApparel(def)
            || n == "BodyFluid_NursingPad"
            || n == "BodyFluid_LactationStimBra")
        {
            ports |= UnifiedBodyPort.Breasts;
        }

        // 生殖器器具（便携泵、贞操带/贞操笼、阴道塞、阴道震动棒）
        if (def.GetCompProperties<CompProperties_PortableCumPump>() != null
            || def.GetCompProperties<CompProperties_PortableVaginaPump>() != null
            || n == "Cumpilation_Apparel_Plug"
            || ChastityFluidAccessUtility.IsChastityGear(def)
            || HasLayer(def, "VaginalInsertableBondage"))
        {
            ports |= UnifiedBodyPort.Genitals;
        }

        // 后庭器具（肛塞、肛门震动棒、全封贞操带）
        if (def is anal_plug_def
            || HasLayer(def, "AnalInsertableBondage")
            || (ChastityFluidAccessUtility.IsChastityGear(def) && HasBodyPartGroup(def, "AnusBPG")))
        {
            ports |= UnifiedBodyPort.Anus;
        }

        // 尿道器具（导尿管）
        if (def.GetCompProperties<CompProperties_Catheter>() != null
            || HasLayer(def, "BodyFluid_UrethralInsertable"))
        {
            ports |= UnifiedBodyPort.Urethra;
        }

        return ports;
    }

    static bool IsAlwaysAllowedAccessory(ThingDef def)
    {
        if (def?.apparel == null) return false;
        string n = def.defName;
        if (n != null && (n.Contains("Holokey") || n.Contains("Tattoo")))
            return true;

        // 纯颈部饰品（项圈、项链）：bodyPartGroups 仅含 Neck
        var bpgs = def.apparel.bodyPartGroups;
        if (bpgs != null && bpgs.Count == 1 && bpgs[0]?.defName == "Neck")
            return true;

        // 纹身层
        if (HasLayer(def, "Tattoo") || HasLayer(def, "BodyFluid_Tattoo"))
            return true;

        return false;
    }

    static bool IsOverheadHeadgear(ThingDef def)
    {
        if (!HasLayer(def, "Overhead") && !HasLayer(def, "EyeCover"))
            return false;
        return OverlapsGroupSet(def, HeadBodyGroups);
    }

    static bool HasExplicitUnderSkinLayer(ThingDef def)
    {
        var layers = def?.apparel?.layers;
        if (layers == null) return false;
        for (int i = 0; i < layers.Count; i++)
        {
            string dn = layers[i]?.defName;
            if (dn != null && ExplicitUnderSkinLayers.Contains(dn))
                return true;
        }
        return false;
    }

    static bool HasLayer(ThingDef def, string layerDefName)
    {
        var layers = def?.apparel?.layers;
        if (layers == null || layerDefName.NullOrEmpty()) return false;
        for (int i = 0; i < layers.Count; i++)
        {
            if (layers[i]?.defName == layerDefName)
                return true;
        }
        return false;
    }

    static bool HasBodyPartGroup(ThingDef def, string groupDefName)
    {
        var bpgs = def?.apparel?.bodyPartGroups;
        if (bpgs == null || groupDefName.NullOrEmpty()) return false;
        for (int i = 0; i < bpgs.Count; i++)
        {
            if (bpgs[i]?.defName == groupDefName)
                return true;
        }
        return false;
    }

    static bool OverlapsGroupSet(ThingDef def, HashSet<string> targetSet)
    {
        var bpgs = def?.apparel?.bodyPartGroups;
        if (bpgs == null || targetSet == null) return false;
        for (int i = 0; i < bpgs.Count; i++)
        {
            string dn = bpgs[i]?.defName;
            if (dn != null && targetSet.Contains(dn))
                return true;
        }
        return false;
    }
}

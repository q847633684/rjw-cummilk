using Verse;
using rjw;
using System;
using System.Collections.Generic;

namespace KCDsPiercings;
    /// <summary>
    /// Hung on a piercing HediffDef. Every botched def inherits one from KCD_BotchedBodyModBase;
    /// a clean def carries one only to override implantEquivalent.
    /// </summary>
    public class BodyModExtension : DefModExtension
    {
        public const float DefaultImplantEquivalent = 0.2f;

        /// <summary>
        /// The site's pain and stat penalties are taken as the XML writes them, without the
        /// jewelry-quality scaling a clean piercing gets. A botch is the surgeon's mistake, not the
        /// jewelry's irritation, and a legendary ring does not make a severed nerve hurt less.
        /// The jewelry's own contribution (a bell's suppression, say) still scales with quality.
        /// </summary>
        public bool botched;

        /// <summary>
        /// How much of one vanilla implant a clean piercing at this site counts as, for Body Modder,
        /// Body Purist and the body modification precepts. Ignored on botches. The jewelry's own
        /// implantEquivalent can raise it.
        /// </summary>
        public float implantEquivalent = DefaultImplantEquivalent;

        public static bool IsBotched(HediffDef hediff)
        {
            return hediff.GetModExtension<BodyModExtension>()?.botched ?? false;
        }
    }

    public enum ChainRouteKind
    {
        SinglePiercing,
        NipplesBoth,
        NippleLeft,
        NippleRight,
        NipplesAndVch,
    }

    public class ChainRouteExtension : DefModExtension
    {
        public ChainRouteKind route = ChainRouteKind.SinglePiercing;
    }

    /// <summary>
    /// Extra data hung off a RecipeDef from XML, e.g.
    ///
    ///   &lt;modExtensions&gt;
    ///     &lt;li Class="KCDsPiercings.CosmeticSurgeryExtension"&gt;
    ///       &lt;requiredFamily&gt;Penis&lt;/requiredFamily&gt;
    ///     &lt;/li&gt;
    ///   &lt;/modExtensions&gt;
    ///
    /// A DefModExtension is how you add fields to a def you don't own, without subclassing it.
    /// </summary>
    public class CosmeticSurgeryExtension : DefModExtension
    {
        /// <summary>
        /// Anatomy this surgery needs present.
        /// RJW hangs penis, vagina and ovipositors off the same Genitals BodyPartDef, so
        /// appliedOnFixedBodyParts cannot tell them apart and
        /// the check has to happen in code.
        /// Undefined means "no anatomical requirement".
        /// </summary>
        public GenitalFamily requiredFamily = GenitalFamily.Undefined;
    }

    [Flags]
    public enum NipplePierceSide
    {
        None = 0,
        Left = 1,
        Right = 2,
        Both = Left | Right,
    }

    public class PiercingNippleSideExtension : DefModExtension
    {
        public NipplePierceSide side = NipplePierceSide.Both;
    }

    /// <summary>穿孔手术 Recipe 上声明该孔位可装的饰品类别（打孔手术本身不消耗饰品）。</summary>
    public class PiercingSiteJewelryFilterExtension : DefModExtension
    {
        public List<ThingCategoryDef> jewelryCategories = new();
    }

    /// <summary>挂在干净穿孔 HediffDef 上，声明孔位饰品规则差异化（见 PiercingEffectRules）。</summary>
    public class PiercingSiteJewelryEffectExtension : DefModExtension
    {
        static readonly Dictionary<HediffDef, PiercingSiteJewelryEffectExtension> HediffEffectCache = new();

        public PiercingSiteKind siteKind = PiercingSiteKind.Other;

        /// <summary>愈后佩戴饰品时，孔位自身的性相关 stat 是否参与叠加。</summary>
        public bool allowsHealedSexStats;

        /// <summary>VCH 佩戴链饰时，行走/战斗牵拉疼痛等特殊规则。</summary>
        public bool vchChainPullEffect;

        public static PiercingSiteJewelryEffectExtension ForHediff(HediffDef hediff)
        {
            if (hediff == null) return null;
            if (HediffEffectCache.TryGetValue(hediff, out PiercingSiteJewelryEffectExtension cached))
                return cached;
            HediffDef clean = ResolveCleanPiercingDef(hediff);
            PiercingSiteJewelryEffectExtension merged = clean == null ? null : MergeSiteEffects(clean);
            HediffEffectCache[hediff] = merged;
            return merged;
        }

        static HediffDef ResolveCleanPiercingDef(HediffDef hediff)
        {
            if (hediff == null) return null;
            if (!BodyModExtension.IsBotched(hediff)) return hediff;
            if (hediff.defName == null || !hediff.defName.EndsWith("_Botched", StringComparison.Ordinal))
                return hediff;
            return DefDatabase<HediffDef>.GetNamedSilentFail(hediff.defName[..^"_Botched".Length]) ?? hediff;
        }

        static PiercingSiteJewelryEffectExtension MergeSiteEffects(HediffDef def)
        {
            if (def?.modExtensions == null) return null;
            PiercingSiteJewelryEffectExtension merged = null;
            foreach (DefModExtension ext in def.modExtensions)
            {
                if (ext is not PiercingSiteJewelryEffectExtension site) continue;
                merged ??= new PiercingSiteJewelryEffectExtension();
                if (site.siteKind != PiercingSiteKind.Other) merged.siteKind = site.siteKind;
                if (site.allowsHealedSexStats) merged.allowsHealedSexStats = true;
                if (site.vchChainPullEffect) merged.vchChainPullEffect = true;
            }
            return merged;
        }
    }

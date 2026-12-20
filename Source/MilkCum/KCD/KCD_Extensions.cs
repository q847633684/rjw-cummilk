using Verse;
using rjw;
using System;
using System.Collections.Generic;

namespace KCDsPiercings
{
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
}

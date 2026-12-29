using System.Collections.Generic;
using RimWorld;
using Verse;

namespace KCDsPiercings;
    /// <summary>
    /// Marks a ThingDef as piercing jewelry and says how it behaves once it's in someone.
    ///
    ///   &lt;modExtensions&gt;
    ///     &lt;li Class="KCDsPiercings.JewelryExtension"&gt;
    ///       &lt;labelFragment&gt;dangle&lt;/labelFragment&gt;
    ///       &lt;statFactor&gt;1.25&lt;/statFactor&gt;
    ///     &lt;/li&gt;
    ///   &lt;/modExtensions&gt;
    ///
    /// Carrying this extension is also what identifies an item as jewelry at all: the surgery
    /// picks the jewelry out of its ingredient list by looking for it. That's deliberate, so a
    /// piece of jewelry only has to be filed under the right ThingCategory once, for the
    /// ingredient filter, and nothing has to be kept in sync with it here.
    /// </summary>
    public class JewelryExtension : DefModExtension
    {
        /// <summary>
        /// The word for this jewelry in a composed hediff label, e.g. "gold dangle earlobe
        /// piercing". Keep it a bare noun; the label builder supplies the material and the site.
        /// </summary>
        public string labelFragment;

        /// <summary>
        /// Multiplies the stat offsets the SITE already gives, on top of the multiplier from the
        /// item's quality. 1.0 is the plain stud that everything else is judged against.
        /// </summary>
        public float statFactor = 1f;

        /// <summary>
        /// Same, for the pain the piercing carries. Heavier jewelry nags more, so this generally
        /// moves in the opposite direction from statFactor being generous.
        /// </summary>
        public float painFactor = 1f;

        /// <summary>
        /// The least this jewelry ever hurts, as a fraction of the site's fresh pain. painFactor
        /// can't do this alone, because a clean site's healed pain is 0. Ignored on botches,
        /// which already carry their own permanent pain.
        /// </summary>
        public float painFloorFraction;

        /// <summary>
        /// The least a clean piercing wearing this jewelry counts as toward Body Modder, Body Purist
        /// and the body modification precepts, whatever the site. Zero leaves the site's own
        /// implantEquivalent in charge.
        /// </summary>
        public float implantEquivalent;

        /// <summary>
        /// What this jewelry contributes on its own, whatever site it's in. This is where a type's
        /// character lives: a bell is humiliating in an earlobe and humiliating in a nipple.
        ///
        /// Added to whatever the site declares rather than replacing it, and scaled by quality but
        /// NOT by statFactor, which would double-count a type's own amplification.
        /// </summary>
        public List<StatModifier> statOffsets;

        /// <summary>
        /// 不得作为穿孔手术材料：须先有空孔（或已愈穿孔），再单独挂链/装链。
        /// </summary>
        public bool installOnlyOnExistingPiercing;

        /// <summary>
        /// 挂链时一件饰品连接该穿孔双侧（如乳头一对孔 → jewelryCount=2）。
        /// </summary>
        public bool chainSpansPairedSite;

        /// <summary>刺激棒/撑开塞：装上后孔道永久撑大，取下也不闭合。</summary>
        public bool stretchesPiercingChannel;

        /// <summary>
        /// A pawn may wear at most one of these, anywhere on their body. A leash needs exactly one
        /// point to be led from; a second is not twice as controlling, just silly.
        ///
        /// The limit is per jewelry DEF, not across all unique jewelry, so a pawn could carry one
        /// leash ring and one of some other one-per-body piece later without them fighting.
        ///
        /// Enforced when the surgery runs rather than when the bill is offered. The recipe has no
        /// idea which jewelry it will be handed until the ingredients arrive, so there is nothing
        /// to check at bill time. See Recipe_CosmeticSurgery.ApplyOnPawn.
        /// </summary>
        public bool uniquePerPawn;

        /// <summary>愈后统计是否叠加 SexSatisfaction / SexFrequency / SexAbility。</summary>
        public bool grantsSexualStats;

        /// <summary>愈后统计是否叠加 Vulnerability。</summary>
        public bool grantsVulnerability;

        /// <summary>愈后孔道仍保留饰品带来的疼痛底噪（否则仅 painFactor/painFloorFraction 推断）。</summary>
        public bool healedPain;
    }

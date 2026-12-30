using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.KCD;
    /// <summary>
    /// A piercing that remembers what was put in it.
    ///
    /// Every piercing hediff in the mod uses this class (it's set once, on KCD_BodyModBase).
    /// The surgery stamps the consumed jewelry onto it; from there the material and quality show
    /// up in the label and scale the effects the XML declares.
    ///
    /// The alternative was a HediffDef per quality tier per site, which is 7 x 22 defs to say
    /// something arithmetic could say instead.
    /// </summary>
    public class Hediff_Piercing : HediffWithComps
    {
        public ThingDef jewelryDef;
        public ThingDef jewelryStuff;
        public QualityCategory jewelryQuality = QualityCategory.Normal;
        public int jewelryCount = 1;

        /// <summary>
        /// Whether a surgery ever stamped jewelry onto this. Piercings on pawns from before this
        /// feature existed have none, and must keep behaving exactly as the XML says rather than
        /// being silently treated as normal-quality.
        /// </summary>
        private bool hasJewelry;
        private bool holePermanent;
        private bool holeStretched;
        private int jewelryInstalledTick = -1;
        private int chainGroupId;
        private bool chainPrimary;
        private int chainRouteStartIndex;
        private int stimHolesAtSite = 1;
        private NipplePierceSide nippleSides = NipplePierceSide.None;
        private Pawn imprintPartner;

        private HediffStage scaledStage;
        private int scaledStageIndex = -1;
        private bool scaledVchPullActive;

        public const int TicksJewelryWearForPermanentHole = 60000 * 5;

        public bool HolePermanent => holePermanent;
        public bool HoleStretched => holeStretched;
        public int ChainGroupId => chainGroupId;
        public bool ChainPrimary => chainPrimary;
        public bool IsChainLinkSlave => chainGroupId != 0 && !chainPrimary;
        public NipplePierceSide NippleSides => nippleSides;

        public bool HasJewelry => hasJewelry;
        public int ChainRouteStartIndex => chainRouteStartIndex;
        public int StimHolesAtSite => stimHolesAtSite;
        public Pawn ImprintPartner => imprintPartner;
        public bool HasActivePartnerImprint
            => hasJewelry && imprintPartner != null && !imprintPartner.Destroyed && PiercingEffectRules.IsPartnerOrSpouse(pawn, imprintPartner);

        /// <summary>
        /// Public fields of HediffStage, cached once. See ScaleStage for why this is reflection.
        /// </summary>
        private static readonly FieldInfo[] StageFields =
            typeof(HediffStage).GetFields(BindingFlags.Public | BindingFlags.Instance);

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Defs.Look(ref jewelryDef, "jewelryDef");
            Scribe_Defs.Look(ref jewelryStuff, "jewelryStuff");
            Scribe_Values.Look(ref jewelryQuality, "jewelryQuality", QualityCategory.Normal);
            Scribe_Values.Look(ref jewelryCount, "jewelryCount", 1);
            Scribe_Values.Look(ref hasJewelry, "hasJewelry");
            Scribe_Values.Look(ref holePermanent, "holePermanent");
            Scribe_Values.Look(ref holeStretched, "holeStretched");
            Scribe_Values.Look(ref jewelryInstalledTick, "jewelryInstalledTick", -1);
            Scribe_Values.Look(ref chainGroupId, "chainGroupId");
            Scribe_Values.Look(ref chainPrimary, "chainPrimary");
            Scribe_Values.Look(ref chainRouteStartIndex, "chainRouteStartIndex");
            Scribe_Values.Look(ref stimHolesAtSite, "stimHolesAtSite", 1);
            Scribe_Values.Look(ref nippleSides, "nippleSides", NipplePierceSide.None);
            Scribe_References.Look(ref imprintPartner, "BodyFluid.KCD.ImprintPartner");
        }

        public void SetJewelry(ThingDef def, ThingDef stuff, QualityCategory quality, int count, Pawn crafter = null, Pawn installer = null)
        {
            jewelryDef = def;
            jewelryStuff = stuff;
            jewelryQuality = quality;
            jewelryCount = count;
            hasJewelry = true;
            chainGroupId = 0;
            chainPrimary = false;
            chainRouteStartIndex = 0;
            stimHolesAtSite = Mathf.Max(1, count);
            jewelryInstalledTick = Find.TickManager?.TicksGame ?? 0;
            imprintPartner = ResolvePartnerImprint(pawn, crafter, installer);
            if (def?.GetModExtension<JewelryExtension>() is { stretchesPiercingChannel: true })
                holeStretched = true;
            InvalidateStage();
        }

        static Pawn ResolvePartnerImprint(Pawn wearer, Pawn crafter, Pawn installer)
        {
            if (wearer == null) return null;
            if (crafter != null && PiercingEffectRules.IsPartnerOrSpouse(wearer, crafter))
                return crafter;
            if (installer != null && PiercingEffectRules.IsPartnerOrSpouse(wearer, installer))
                return installer;
            return null;
        }

        public void MergeNippleSide(NipplePierceSide added)
        {
            if (def?.defName != "KCD_Piercing_Nipple") return;
            nippleSides |= added;
            if (nippleSides == NipplePierceSide.Both) { /* ok */ }
        }

        public void SetChainGroup(int groupId, bool isPrimary)
        {
            chainGroupId = groupId;
            chainPrimary = isPrimary;
        }

        public void SetChainRouteHoles(int startIndex, int holesAtSite)
        {
            chainRouteStartIndex = Mathf.Max(0, startIndex);
            stimHolesAtSite = Mathf.Max(1, holesAtSite);
            InvalidateStage();
        }

        public void MirrorChainJewelryFrom(Hediff_Piercing primary)
        {
            if (primary == null) return;
            jewelryDef = primary.jewelryDef;
            jewelryStuff = primary.jewelryStuff;
            jewelryQuality = primary.jewelryQuality;
            jewelryCount = 0;
            hasJewelry = true;
            imprintPartner = primary.imprintPartner;
            InvalidateStage();
        }

        public void ClearChainGroup()
        {
            chainGroupId = 0;
            chainPrimary = false;
            chainRouteStartIndex = 0;
            stimHolesAtSite = 1;
            jewelryDef = null;
            jewelryStuff = null;
            jewelryCount = 1;
            hasJewelry = false;
            imprintPartner = null;
            InvalidateStage();
        }

        /// <summary>取下饰品：通道保留；佩戴足够久则孔不再自行闭合。</summary>
        public void ClearJewelryKeepHole()
        {
            if (hasJewelry && jewelryInstalledTick >= 0 && Find.TickManager != null
                && Find.TickManager.TicksGame - jewelryInstalledTick >= TicksJewelryWearForPermanentHole)
                holePermanent = true;

            if (chainPrimary && ChainGroupId != 0)
                ChainInstallHelper.ClearChainGroup(this);

            jewelryDef = null;
            jewelryStuff = null;
            jewelryCount = 1;
            hasJewelry = false;
            jewelryInstalledTick = -1;
            imprintPartner = null;
            InvalidateStage();

            if (holePermanent && Severity < 0.8f)
                Severity = 0.85f;
        }

        private JewelryExtension Extension => jewelryDef?.GetModExtension<JewelryExtension>();

        string LabelWithJewelryFragment()
        {
            string fragment = Extension?.labelFragment;
            string material = jewelryStuff?.label;
            if (fragment.NullOrEmpty() && material.NullOrEmpty()) return base.LabelBase;
            if (fragment.NullOrEmpty()) return material + " " + base.LabelBase;
            if (material.NullOrEmpty()) return fragment + " " + base.LabelBase;
            return material + " " + fragment + " " + base.LabelBase;
        }

        /// <summary>
        /// "gold dangle earlobe piercing". The site name comes from the def, so plural sites
        /// ("nostril piercings") stay plural.
        /// </summary>
        public override string LabelBase
        {
            get
            {
                if (!hasJewelry)
                {
                    if (IsChainLinkSlave && jewelryDef != null)
                        return LabelWithJewelryFragment();
                    return base.LabelBase;
                }

                string fragment = Extension?.labelFragment;
                string material = jewelryStuff?.label;

                if (fragment.NullOrEmpty() && material.NullOrEmpty())
                {
                    return base.LabelBase;
                }

                if (fragment.NullOrEmpty())
                {
                    return material + " " + base.LabelBase;
                }

                if (material.NullOrEmpty())
                {
                    return fragment + " " + base.LabelBase;
                }

                return material + " " + fragment + " " + base.LabelBase;
            }
        }

        /// <summary>
        /// Quality rides in the brackets alongside the stage, so the label itself stays readable.
        /// Normal is left out; nobody needs telling their piercing is unremarkable.
        /// </summary>
        public override string LabelInBrackets
        {
            get
            {
                string baseLabel = base.LabelInBrackets;
                if (!hasJewelry || jewelryQuality == QualityCategory.Normal)
                {
                    return baseLabel;
                }

                string quality = jewelryQuality.GetLabel();
                return baseLabel.NullOrEmpty() ? quality : baseLabel + ", " + quality;
            }
        }

        /// <summary>
        /// The stage the XML declares, with its numbers scaled by quality and jewelry type.
        ///
        /// Rebuilt only when the underlying stage changes, which for these hediffs is twice over
        /// the whole healing arc.
        /// </summary>
        public override void Tick()
        {
            base.Tick();
            if (!PiercingEffectRules.IsVchChainWorn(this) || pawn?.health?.hediffSet == null) return;
            bool pull = PiercingEffectRules.VchChainPullActive(this);
            if (scaledStage != null && scaledVchPullActive == pull) return;
            InvalidateStage();
            pawn.health.hediffSet.DirtyPainCache();
        }

        public override string TipStringExtra
        {
            get
            {
                string baseTip = base.TipStringExtra;
                if (!HasActivePartnerImprint) return baseTip;
                string line = "BodyFluid.KCD.PartnerImprintTip".Translate(imprintPartner.LabelShort);
                return baseTip.NullOrEmpty() ? line : baseTip + "\n" + line;
            }
        }

        public override HediffStage CurStage
        {
            get
            {
                HediffStage declared = base.CurStage;
                if (declared == null) return null;

                int index = CurStageIndex;
                bool pull = PiercingEffectRules.VchChainPullActive(this);
                if (scaledStage == null || scaledStageIndex != index || scaledVchPullActive != pull)
                {
                    HediffStage working = hasJewelry
                        ? ScaleStage(declared)
                        : PiercingEffectRules.CloneStage(declared);
                    scaledStage = PiercingEffectRules.ApplyStageRules(this, working, hasJewelry);
                    scaledStageIndex = index;
                    scaledVchPullActive = pull;
                }

                return scaledStage;
            }
        }

        private void InvalidateStage()
        {
            scaledStage = null;
            scaledStageIndex = -1;
            scaledVchPullActive = false;
        }

        /// <summary>
        /// Copies a stage and scales what quality and jewelry type are allowed to touch: the
        /// site's pain, its pain relief if it has any, and its stat offsets.
        ///
        /// The copy is done by reflection over HediffStage's fields rather than by hand. A stage
        /// has a lot of fields, and hand-copying the handful this mod happens to use today would
        /// quietly zero out anything added to a hediff later, or anything Ludeon adds in a patch.
        /// Copying everything and then overwriting two fields can't drift that way.
        ///
        /// statOffsets has to be rebuilt rather than shared: the list on the def is the same
        /// object every pawn's hediff would otherwise point at, and scaling it in place would
        /// scale it for everyone, repeatedly.
        /// </summary>
        private HediffStage ScaleStage(HediffStage source)
        {
            JewelryExtension ext = Extension;
            bool botched = BodyModExtension.IsBotched(def);
            float quality = QualityFactor(jewelryQuality);
            float painQuality = botched ? 1f : PainQualityFactor(jewelryQuality);
            float statMultiplier = (botched ? 1f : quality) * (ext?.statFactor ?? 1f);
            float painMultiplier = (ext?.painFactor ?? 1f) * painQuality;

            var stage = new HediffStage();
            foreach (FieldInfo field in StageFields)
            {
                field.SetValue(stage, field.GetValue(source));
            }

            stage.painOffset = source.painOffset * painMultiplier;

            if (!botched && !def.stages.NullOrEmpty())
            {
                float siteFreshPain = def.stages[0].painOffset;
                float painFloor = siteFreshPain * (ext?.painFloorFraction ?? 0f) * painQuality;
                stage.painOffset = Mathf.Max(stage.painOffset, painFloor);
            }

            // Relief runs the other way from pain: better jewelry relieves more, so the gap
            // below 1 is divided by the same factor that multiplies painOffset.
            if (source.painFactor < 1f)
            {
                stage.painFactor = 1f - (1f - source.painFactor) / painQuality;
            }

            var offsets = new List<StatModifier>();

            if (source.statOffsets != null)
            {
                foreach (StatModifier modifier in source.statOffsets)
                {
                    offsets.Add(new StatModifier
                    {
                        stat = modifier.stat,
                        value = modifier.value * statMultiplier,
                    });
                }
            }

            // What the jewelry itself brings, on top of the site. Scaled by quality but not by
            // statFactor: statFactor is this type amplifying the SITE, and applying it here too
            // would count the type's own character twice.
            if (ext?.statOffsets != null)
            {
                foreach (StatModifier modifier in ext.statOffsets)
                {
                    StatModifier existing = offsets.Find(o => o.stat == modifier.stat);
                    if (existing != null)
                    {
                        existing.value += modifier.value * quality;
                    }
                    else
                    {
                        offsets.Add(new StatModifier
                        {
                            stat = modifier.stat,
                            value = modifier.value * quality,
                        });
                    }
                }
            }

            stage.statOffsets = offsets.Count > 0 ? offsets : null;

            return stage;
        }

        /// <summary>
        /// Quality's pull on pain, kept separate from QualityFactor and deliberately narrower: it
        /// spans 2.1x where a stud-to-weight spans 2.2x, so the type of jewelry always has the last
        /// word on how much a piercing hurts, and a legendary weight still bites.
        /// </summary>
        private static float PainQualityFactor(QualityCategory quality)
        {
            switch (quality)
            {
                case QualityCategory.Awful: return 1.5f;
                case QualityCategory.Poor: return 1.25f;
                case QualityCategory.Normal: return 1f;
                case QualityCategory.Good: return 0.9f;
                case QualityCategory.Excellent: return 0.82f;
                case QualityCategory.Masterwork: return 0.75f;
                case QualityCategory.Legendary: return 0.7f;
                default: return 1f;
            }
        }

        private static float QualityFactor(QualityCategory quality)
        {
            switch (quality)
            {
                case QualityCategory.Awful: return 0.55f;
                case QualityCategory.Poor: return 0.8f;
                case QualityCategory.Normal: return 1f;
                case QualityCategory.Good: return 1.2f;
                case QualityCategory.Excellent: return 1.45f;
                case QualityCategory.Masterwork: return 1.8f;
                case QualityCategory.Legendary: return 2.2f;
                default: return 1f;
            }
        }
    }

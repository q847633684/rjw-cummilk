using RimWorld;
using Verse;

namespace KCDsPiercings
{
    /// <summary>穿孔（空孔）与装饰品/挂链分轨。</summary>
    public static class PiercingJewelryHelper
    {
        public const float DefaultMinSeverityToInstall = 0.25f;

        public static bool IsChainJewelry(ThingDef jewelry)
            => jewelry?.GetModExtension<JewelryExtension>()?.installOnlyOnExistingPiercing == true
               || jewelry?.IsWithinCategory(DefDatabase<ThingCategoryDef>.GetNamedSilentFail("KCD_PiercingJewelry_Chain")) == true;

        public static bool CanInstallOnPiercing(Pawn pawn, Hediff_Piercing piercing, ThingDef jewelryDef,
            float minSeverity = DefaultMinSeverityToInstall, bool allowFreshPermanent = true)
        {
            if (pawn == null || piercing == null || jewelryDef == null) return false;
            if (BodyModExtension.IsBotched(piercing.def)) return false;
            if (piercing.HasJewelry || piercing.IsChainLinkSlave) return false;
            if (piercing.ChainGroupId != 0) return false;

            bool isChain = IsChainJewelry(jewelryDef);
            if (isChain)
            {
                if (!PiercingSiteCatalog.SiteAcceptsChain(piercing.def)) return false;
            }
            else if (!PiercingSiteCatalog.SiteAcceptsJewelry(piercing.def, jewelryDef))
                return false;

            if (!MeetsChannelSeverity(piercing, minSeverity, allowFreshPermanent)) return false;
            if (JewelryUtility.WouldBreakUniqueLimit(pawn, jewelryDef)) return false;
            return true;
        }

        static bool MeetsChannelSeverity(Hediff_Piercing piercing, float minSeverity, bool allowPermanent)
        {
            if (piercing.HolePermanent) return allowPermanent;
            return piercing.Severity + 1e-4f >= minSeverity;
        }

        public static int JewelryCountForInstall(ThingDef jewelryDef, Hediff_Piercing piercing)
        {
            if (jewelryDef == null || piercing == null) return 1;
            if (IsChainJewelry(jewelryDef) && piercing.def.defName == "KCD_Piercing_Nipple")
            {
                if (piercing.NippleSides == NipplePierceSide.Both) return 2;
                if (piercing.NippleSides == NipplePierceSide.Left || piercing.NippleSides == NipplePierceSide.Right)
                    return 1;
            }
            var ext = jewelryDef.GetModExtension<JewelryExtension>();
            if (ext?.chainSpansPairedSite == true && piercing.def.defName == "KCD_Piercing_Nipple")
                return piercing.NippleSides == NipplePierceSide.Both ? 2 : 1;
            if (piercing.def.defName is "KCD_Piercing_Nostril" or "KCD_Piercing_SnakeBites")
                return 2;
            return 1;
        }
    }
}
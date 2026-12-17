using RimWorld;
using Verse;

namespace KCDsPiercings
{
    /// <summary>穿孔后挂饰品（链）与穿孔手术分轨。</summary>
    public static class PiercingJewelryHelper
    {
        public const float DefaultMinSeverityToInstall = 0.25f;

        public static bool IsInstallOnlyJewelry(ThingDef jewelry)
            => jewelry?.GetModExtension<JewelryExtension>()?.installOnlyOnExistingPiercing == true;

        public static bool PiercingAcceptsChain(HediffDef hediffDef)
        {
            if (hediffDef == null || BodyModExtension.IsBotched(hediffDef)) return false;
            if (hediffDef.defName == "KCD_Piercing_Corset") return false;
            return true;
        }

        public static bool CanInstallOnPiercing(Pawn pawn, Hediff_Piercing piercing, ThingDef jewelryDef, float minSeverity = DefaultMinSeverityToInstall)
        {
            if (pawn == null || piercing == null || jewelryDef == null) return false;
            if (BodyModExtension.IsBotched(piercing.def)) return false;
            if (!PiercingAcceptsChain(piercing.def)) return false;
            if (!IsInstallOnlyJewelry(jewelryDef)) return false;
            if (piercing.HasJewelry) return false;
            if (piercing.Severity + 1e-4f < minSeverity) return false;
            if (JewelryUtility.WouldBreakUniqueLimit(pawn, jewelryDef)) return false;
            return true;
        }

        public static int JewelryCountForInstall(ThingDef jewelryDef, HediffDef piercingDef)
        {
            var ext = jewelryDef?.GetModExtension<JewelryExtension>();
            if (ext?.chainSpansPairedSite == true
                && piercingDef != null
                && piercingDef.defName == "KCD_Piercing_Nipple")
                return 2;
            return 1;
        }
    }
}
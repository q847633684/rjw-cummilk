using Verse;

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
}

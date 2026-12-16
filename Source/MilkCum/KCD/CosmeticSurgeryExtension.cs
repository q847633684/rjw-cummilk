using rjw;
using Verse;

namespace KCDsPiercings
{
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
}

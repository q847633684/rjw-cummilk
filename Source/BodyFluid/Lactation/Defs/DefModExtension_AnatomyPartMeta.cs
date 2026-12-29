using Verse;

namespace BodyFluid.Lactation;

/// <summary>
/// Shared XML metadata extension for real BodyPartDefs (03 breasts/nipples and 04 bladder/rectum).
/// Keeps regrowth flag data-driven in XML.
/// </summary>
public class DefModExtension_AnatomyPartMeta : DefModExtension
{
    public bool canRegrow = true;
}

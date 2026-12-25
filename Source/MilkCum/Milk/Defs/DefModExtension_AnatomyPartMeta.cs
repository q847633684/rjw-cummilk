using System.Collections.Generic;
using Verse;

namespace MilkCum.Milk.Defs;

/// <summary>
/// Shared XML metadata extension for real BodyPartDefs (03 breasts/nipples and 04 bladder/rectum).
/// Keeps sensitivity, flow coefficient, role, gender scope, regrowth flag, and chamber capacity data-driven in XML.
/// </summary>
public class DefModExtension_AnatomyPartMeta : DefModExtension
{
    public string partRole;
    public string genderScope = "All";
    public float sensitivity = 1f;
    public float flowCoeff = 1f;
    public bool canRegrow = true;
    public float capacityMl = 0f;
    public float comfortMl = 0f;
    public float maxStretchMl = 0f;
    public List<string> acceptedFluids = new List<string>();
}

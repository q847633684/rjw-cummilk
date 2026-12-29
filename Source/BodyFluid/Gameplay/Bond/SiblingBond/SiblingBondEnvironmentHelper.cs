using System.Collections.Generic;
using Cumpilation.Leaking;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Gear;

namespace BodyFluid.Bond;

/// <summary>私密卧室、同床、隐私与对连环境（#9/#12/#35/#41）。</summary>
public static class SiblingBondEnvironmentHelper
{
    static readonly List<Pawn> PrivacyExclude = new(4);

    public static bool ShareBed(Pawn a, Pawn b)
    {
        if (a == null || b == null) return false;
        Building_Bed ba = a.CurrentBed();
        Building_Bed bb = b.CurrentBed();
        return ba != null && ba == bb && ba.def?.building?.bed_humanlike == true;
    }

    /// <summary>卧室床位仅属于这对成年同胞伴侣。</summary>
    public static bool IsPrivateSiblingBedroom(Pawn a, Pawn b)
    {
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(a, b)) return false;
        Room ra = a.GetRoom();
        Room rb = b.GetRoom();
        if (ra == null || rb == null || ra != rb) return false;
        var beds = ra.ContainedAndAdjacentThings;
        HashSet<Pawn> owners = null;
        for (int i = 0; i < beds.Count; i++)
        {
            if (beds[i] is not Building_Bed bed || !bed.def.building.bed_humanlike) continue;
            foreach (Pawn owner in bed.GetBedOwners())
            {
                if (owner == null) continue;
                owners ??= new HashSet<Pawn>();
                owners.Add(owner);
            }
        }
        if (owners == null || owners.Count == 0) return false;
        if (owners.Count != 2) return false;
        return owners.Contains(a) && owners.Contains(b);
    }

    public static bool IsPrivateForPair(Pawn a, Pawn b)
    {
        if (IsPrivateSiblingBedroom(a, b)) return true;
        if (a.Map == null || b.Map == null || a.Map != b.Map) return false;
        PrivacyExclude.Clear();
        PrivacyExclude.Add(a);
        PrivacyExclude.Add(b);
        return !LeakCum_PrivacyUtil.CanSeeDeflateSpot(PrivacyExclude, a.Position, a.Map, out _);
    }

    public static bool SameRoom(Pawn a, Pawn b)
    {
        if (a?.Map == null || b?.Map == null || a.Map != b.Map) return false;
        Room ra = a.GetRoom();
        return ra != null && ra == b.GetRoom();
    }

    public static float CoSleepRestMultiplier(Pawn pawn)
    {
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(pawn, out Pawn partner)) return 1f;
        if (!ShareBed(pawn, partner)) return 1f;
        return 1.05f;
    }
}
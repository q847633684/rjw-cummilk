using MilkCum.ACI.Systems.Relationships;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>可选模块共用入口：亲属偏好与放气脏污。</summary>
public static class OptionalModuleHub
{
    public static bool KinshipAllows(Pawn a, Pawn b)
        => KinshipPreferenceValidator.IsRelationshipAllowedByKinshipPreference(a, b);

    public static void TryMakeDeflateFilth(Pawn pawn, ThingDef filth)
    {
        if (pawn?.MapHeld == null) return;
        FilthMaker.TryMakeFilth(pawn.PositionHeld, pawn.MapHeld, filth ?? ThingDefOf.Filth_Vomit, 1);
    }
}

using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Gear;

namespace BodyFluid.Bond;

/// <summary>#20：同胞伴侣对连断开提示与安全收管（ScanMap 断链时调用）。</summary>
public static class SiblingBondCatheterHelper
{
    public static void NotifyLinkEnded(Pawn a, Pawn b, bool draftOrBusy)
    {
        if (a == null || b == null) return;
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(a, b)) return;
        string key = draftOrBusy
            ? "BodyFluid.SiblingBond.CatheterPausedDuty"
            : "BodyFluid.SiblingBond.CatheterPausedGentle";
        if (a.IsColonistPlayerControlled)
            Messages.Message(key.Translate(b.LabelShort), a, MessageTypeDefOf.NeutralEvent);
        if (b.IsColonistPlayerControlled)
            Messages.Message(key.Translate(a.LabelShort), b, MessageTypeDefOf.NeutralEvent);
    }

    public static void NotifyLinkRestored(Pawn a, Pawn b)
    {
        if (a == null || b == null) return;
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(a, b)) return;
        if (!a.IsColonistPlayerControlled && !b.IsColonistPlayerControlled) return;
        Messages.Message("BodyFluid.SiblingBond.CatheterRejoined".Translate(a.LabelShort, b.LabelShort),
            new LookTargets(a, b), MessageTypeDefOf.PositiveEvent);
    }

    public static bool WantsReconnectBias(Pawn pawn)
    {
        if (pawn?.Map == null || pawn.Downed || pawn.Drafted) return false;
        if (CatheterLinkUtility.IsAutoLinkPaused(pawn)) return false;
        if (CatheterLinkUtility.TryGetActiveLink(pawn, out _)) return false;
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(pawn, out Pawn partner)) return false;
        if (partner.Map != pawn.Map || !partner.Spawned) return false;
        if (!CatheterUtility.TryGetActiveCatheter(pawn, out bool v1, out _, out _, out _) || !v1) return false;
        if (!CatheterUtility.TryGetActiveCatheter(partner, out bool v2, out _, out _, out _) || !v2) return false;
        return true;
    }
}
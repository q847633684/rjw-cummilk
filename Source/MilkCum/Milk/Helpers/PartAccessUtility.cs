using MilkCum.Milk.Comps;
using MilkCum.Milk.Fluids;
using MilkCum.RJW;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Helpers;

public enum BodyAccessPart : byte
{
    Head = 0,
    Breasts = 1,
    Genitals = 2,
    Urethra = 3,
    Anus = 4,
}

public readonly struct PartAccessState
{
    public readonly bool Locked;
    public readonly bool Open;
    public readonly string ReasonKey;

    public PartAccessState(bool locked, bool open, string reasonKey)
    {
        Locked = locked;
        Open = open;
        ReasonKey = reasonKey;
    }

    public bool PhysicallyBlocked => Locked && !Open;
}

/// <summary>五锁对称统一入口：物理门 / 主表锁标 / 弹窗部位卡共用。</summary>
public static class PartAccessUtility
{
    public static PartAccessState Get(Pawn pawn, BodyAccessPart part)
    {
        if (pawn == null) return new PartAccessState(false, true, null);
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(pawn);

        switch (part)
        {
            case BodyAccessPart.Head:
            {
                bool locked = nano != null && nano.HoodLocked;
                bool open = !locked;
                return new PartAccessState(locked, open, locked ? "MilkCum.NanoSuitHoodLocked" : null);
            }
            case BodyAccessPart.Breasts:
            {
                bool externalLocked = RjwBondageHelper.IsBreastChastityLocked(pawn)
                    || Comp_LockableApparel.IsLockedApparel(Comp_PortableBreastPump.GetWornBreastPump(pawn));
                bool locked = (nano != null && nano.BreastsLocked) || externalLocked;
                bool open = !externalLocked && (nano != null ? (nano.OpenBreasts || !nano.BreastsLocked) : !locked);
                return new PartAccessState(locked, open, locked ? "MilkCum.FailBreastChastityLocked" : null);
            }
            case BodyAccessPart.Genitals:
            {
                bool externalLocked = RjwBondageHelper.IsOtherGenitalChastityBlocking(pawn);
                bool locked = (nano != null && nano.GenitalsLocked) || externalLocked;
                bool open = !externalLocked && (nano != null ? (nano.OpenGenitals || !nano.GenitalsLocked) : !locked);
                return new PartAccessState(locked, open, locked ? "MilkCum.FailGenitalChastityLocked" : null);
            }
            case BodyAccessPart.Urethra:
            {
                bool locked = false;
                if (CatheterUtility.TryGetActiveCatheter(pawn, out _, out bool cathLocked, out _, out _))
                    locked = cathLocked;
                if (nano != null && nano.UrethraLocked) locked = true;
                // 与胸/下体同口径：尿道开口打开或尿道未上锁时视为可接触
                bool open = nano != null ? (nano.OpenUrethra || !locked) : !locked;
                return new PartAccessState(locked, open, locked ? "MilkCum.UrethraLocked" : null);
            }
            case BodyAccessPart.Anus:
            {
                bool locked = nano != null && nano.AnusLocked;
                bool blocked = false;
                try { blocked = rjw.Genital_Helper.anus_blocked(pawn); } catch { /* RJW optional */ }
                bool open = !blocked && (nano == null || nano.OpenAnus || !nano.AnusLocked);
                return new PartAccessState(locked || blocked, open, (locked || blocked) ? "MilkCum.AnusBlocked" : null);
            }
            default:
                return new PartAccessState(false, true, null);
        }
    }

    public static bool AnyLockedOrBlocked(Pawn pawn)
    {
        if (pawn == null) return false;
        return Get(pawn, BodyAccessPart.Head).Locked
            || Get(pawn, BodyAccessPart.Breasts).PhysicallyBlocked
            || Get(pawn, BodyAccessPart.Genitals).PhysicallyBlocked
            || Get(pawn, BodyAccessPart.Urethra).Locked
            || Get(pawn, BodyAccessPart.Anus).PhysicallyBlocked;
    }
}

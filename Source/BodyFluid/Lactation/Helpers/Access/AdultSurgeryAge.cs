using BodyFluid.Core;
using Verse;

namespace BodyFluid.Lactation;

/// <summary>爱语、世界生成恋人、同床 lovin，以及原版取卵、节育环、胚胎植入，用人形成年线。</summary>
public static class AdultSurgeryAge
{
    public static bool TooYoung(Pawn pawn)
        => pawn?.RaceProps?.Humanlike == true && !pawn.IsAdult();

    public static AcceptanceReport TooYoungReport()
        => "CannotMustBeAge".Translate(BodyFluidSettings.HumanlikeAdultMinYears.ToString("0")).CapitalizeFirst();
}

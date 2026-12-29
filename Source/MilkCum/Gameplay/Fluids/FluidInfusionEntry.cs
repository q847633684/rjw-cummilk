using Verse;

namespace MilkCum.Milk.Fluids;

/// <summary>按 (sourcePawn, fluidKind) 分项记录的灌注量（0..1 相对满度份额）。</summary>
public class FluidInfusionEntry : IExposable
{
    public InfusedFluidKind kind = InfusedFluidKind.None;
    public float amount;
    public Pawn sourceProducer;

    public void ExposeData()
    {
        Scribe_Values.Look(ref kind, "kind", InfusedFluidKind.None);
        Scribe_Values.Look(ref amount, "amount", 0f);
        Scribe_References.Look(ref sourceProducer, "sourceProducer");
    }
}

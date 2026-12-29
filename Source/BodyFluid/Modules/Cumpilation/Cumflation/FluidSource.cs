using rjw;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse;

namespace Cumpilation.Cumflation;

public class FluidSource : IExposable
{
    public Pawn pawn;
    public SexFluidDef fluid;
    public float amount;

    public void ExposeData()
    {
        // RISK-04：保留已销毁产主引用，读档不丢 FluidSource 关联。
        Scribe_References.Look<Pawn>(ref this.pawn, "pawn", saveDestroyedThings: true);
        Scribe_Defs.Look<SexFluidDef>(ref this.fluid, "fluid");
        Scribe_Values.Look<float>(ref this.amount, "amount");
    }
}

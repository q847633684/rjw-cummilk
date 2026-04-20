using HarmonyLib;
using MilkCum.Fluids.Cum;
using rjw;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MilkCum.Fluids.Cum.Cumflation
{
    public static class TransferFluidsCumflateHandler
    {
        public static void TryHandle(SexProps props)
        {
            if (MenstruationFluidsCompat.MenstruationFluidsCumflationDefsPresent)
                return;
            if (!Settings.EnableCumflation) return;
            if (props == null) return;
            // Case A: pawn fucks partner and shoots; Case B: reverse-fuck and partner shoots.
            if ((!props.isReceiver && !props.isRevese) || (props.isReceiver && props.isRevese))
                CumflationUtility.CumflatePawn(props.pawn, props.partner, props);
        }

    }

}

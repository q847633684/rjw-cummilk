using HarmonyLib;
using rjw;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MilkCum.Fluids.Cum.Cumflation
{
    public static class TransferFluidsStuffHandler
    {
        public static void TryHandle(SexProps props)
        {
            if (!Settings.EnableStuffing || props == null) return;
            // Case A: pawn fucks partner and shoots; Case B: reverse-fuck and partner shoots.
            if ((!props.isReceiver && !props.isRevese) || (props.isReceiver && props.isRevese))
                StuffingUtility.StuffPawn(props.pawn, props.partner, props);
        }
    }

}

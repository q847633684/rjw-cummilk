using MilkCum.Fluids.Cum.Cumflation;
using HarmonyLib;
using rjw;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MilkCum.Fluids.Cum.Bukkake
{
    public static class TransferFluidsBukkakeHandler
    {
        public static void TryHandle(SexProps props)
        {
            if (!Settings.EnableBukkake || props == null) return;
            // Case A: pawn fucks partner and shoots; Case B: reverse-fuck and partner shoots.
            if ((!props.isReceiver && !props.isRevese) || (props.isReceiver && props.isRevese))
                BukkakeUtility.CalculateAndApplyCum(props.pawn, props.partner, props);
        }
    }
}

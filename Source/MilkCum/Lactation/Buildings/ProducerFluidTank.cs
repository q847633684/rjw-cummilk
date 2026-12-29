using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Buildings;

/// <summary>三座流体建筑共用：自动补给开关。容量、产主和血统过滤仍由各建筑自己判断。</summary>
public interface IProducerFluidTank
{
    bool AllowAutoRefuel { get; set; }
    bool AcceptsFluidThing(Thing thing);
}

public static class ProducerFluidTankUi
{
    public static void ExposeAutoRefuel(ref bool allowAutoRefuel)
        => Scribe_Values.Look(ref allowAutoRefuel, "allowAutoRefuel", true);

    public static void ExposeProducer(ref Pawn producer, ref PawnKindDef kind, string producerKey, string kindKey)
    {
        Scribe_References.Look(ref producer, producerKey, saveDestroyedThings: true);
        Scribe_Defs.Look(ref kind, kindKey);
    }

    public static Command_Toggle AutoRefuelToggle(IProducerFluidTank tank, string labelKey, string descKey, Texture2D icon)
    {
        return new Command_Toggle
        {
            defaultLabel = labelKey.Translate(),
            defaultDesc = descKey.Translate(),
            icon = icon,
            isActive = () => tank.AllowAutoRefuel,
            toggleAction = () => tank.AllowAutoRefuel = !tank.AllowAutoRefuel,
        };
    }
}

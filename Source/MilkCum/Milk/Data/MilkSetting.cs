using Verse;

namespace MilkCum.Milk.Data;

/// <summary>逐人：自挤手/机、被喂食。他人名单在 Comp。见 记忆库/要点.md。</summary>
public class MilkSettings : IExposable
{
    public bool allowSelfHand = true;
    public bool allowSelfMachine = true;
    public bool canBeFed = true;

    public void ExposeData()
    {
        Scribe_Values.Look(ref allowSelfHand, "allowSelfHand", true, false);
        Scribe_Values.Look(ref allowSelfMachine, "allowSelfMachine", true, false);
        Scribe_Values.Look(ref canBeFed, "canBeFed", true, false);
    }

    public MilkSettings Copy()
    {
        return new MilkSettings
        {
            allowSelfHand = allowSelfHand,
            allowSelfMachine = allowSelfMachine,
            canBeFed = canBeFed
        };
    }
}

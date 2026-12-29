using RimWorld;
using Verse;

namespace MilkCum.Milk.Thoughts;

/// <summary>饮用后记忆：标签复用瓶身风味 TransformLabel 文案，可无心情偏移。</summary>
public class Thought_Memory_FlavorDairy : Thought_Memory
{
    public string flavorDisplayLabel;

    public override string LabelCap => flavorDisplayLabel.NullOrEmpty() ? base.LabelCap : flavorDisplayLabel;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref flavorDisplayLabel, "MilkCum.FlavorDisplayLabel");
    }
}
using Verse;

namespace ShinyExpansion
{
    public class ShinyExpansionSettings : ModSettings
    {
        public bool enableOccupiedFemaleSounds = true;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref this.enableOccupiedFemaleSounds, "enableOccupiedFemaleSounds", true);
            base.ExposeData();
        }
    }
}

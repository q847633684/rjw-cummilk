using System.Collections.Generic;
using System.Text;
using RimWorld;
using Verse;

namespace KCDsPiercings
{
    /// <summary>饰品手术单记住具体穿孔 loadID，同部位多孔时不会装到第一个空孔。</summary>
    public class Bill_InstallPiercingJewelry : Bill_Medical
    {
        int piercingLoadId = -1;

        public int PiercingLoadId
        {
            get => piercingLoadId;
            set => piercingLoadId = value;
        }

        public Bill_InstallPiercingJewelry()
        {
        }

        public Bill_InstallPiercingJewelry(RecipeDef recipe, List<Thing> uniqueIngredients)
            : base(recipe, uniqueIngredients)
        {
        }

        public override bool CompletableEver
        {
            get
            {
                if (!base.CompletableEver) return false;
                if (piercingLoadId < 0) return true;
                Hediff_Piercing piercing = Recipe_InstallPiercingJewelry.FindPiercingByLoadId(GiverPawn, piercingLoadId);
                return piercing != null && piercing.Part == Part
                    && Recipe_InstallPiercingJewelry.BillCanInstallOnPiercing(GiverPawn, piercing, this);
            }
        }

        public override string Label
        {
            get
            {
                string label = base.Label;
                if (piercingLoadId < 0) return label;
                Hediff_Piercing piercing = Recipe_InstallPiercingJewelry.FindPiercingByLoadId(GiverPawn, piercingLoadId);
                if (piercing == null) return label;
                var sb = new StringBuilder(label);
                sb.Append(": ");
                sb.Append(Recipe_InstallPiercingJewelry.HoleBillLabel(GiverPawn, piercing));
                return sb.ToString();
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref piercingLoadId, "piercingLoadId", -1);
        }

        public override Bill Clone()
        {
            var bill = (Bill_InstallPiercingJewelry)base.Clone();
            bill.piercingLoadId = piercingLoadId;
            return bill;
        }
    }
}

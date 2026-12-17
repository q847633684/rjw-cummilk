using System.Collections.Generic;
using Verse;

namespace KCDsPiercings
{
    /// <summary>穿孔手术 Recipe 上声明该孔位可装的饰品类别（打孔手术本身不消耗饰品）。</summary>
    public class PiercingSiteJewelryFilterExtension : DefModExtension
    {
        public List<ThingCategoryDef> jewelryCategories = new();
    }
}
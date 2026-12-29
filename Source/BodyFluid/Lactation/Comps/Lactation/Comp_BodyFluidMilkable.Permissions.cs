using System.Collections.Generic;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>权限名单与自动喂食判定（无序列化键变更）。</summary>
public partial class Comp_BodyFluidMilkable
{
    /// <summary>确保名单非 null、去掉已销毁引用；吸奶名单只预填一次（仅子女/婴儿）。</summary>
    public void EnsureAllowedLists()
    {
        allowedSucklers ??= new List<Pawn>();
        allowedHandMilkers ??= new List<Pawn>();
        allowedMachineMilkers ??= new List<Pawn>();
        allowedConsumers ??= new List<Pawn>();
        allowedCumConsumers ??= new List<Pawn>();
        allowedSucklers.RemoveAll(p => p == null || p.Destroyed);
        allowedHandMilkers.RemoveAll(p => p == null || p.Destroyed);
        allowedMachineMilkers.RemoveAll(p => p == null || p.Destroyed);
        allowedConsumers.RemoveAll(p => p == null || p.Destroyed);
        allowedCumConsumers.RemoveAll(p => p == null || p.Destroyed);

        if (!sucklersDefaultsApplied && allowedSucklers.Count > 0)
            sucklersDefaultsApplied = true;
        if (!sucklersDefaultsApplied && allowedSucklers.Count == 0 && parent is Pawn p)
        {
            if (p.gender == Gender.Female)
            {
                var defaults = MilkPermissionExtensions.GetDefaultSucklers(p);
                foreach (Pawn pawn in defaults)
                    if (pawn != null && !pawn.Destroyed && !allowedSucklers.Contains(pawn))
                        allowedSucklers.Add(pawn);
            }
            sucklersDefaultsApplied = true;
        }
    }

    /// <summary>是否允许被该泌乳者自动喂食。仅看 canBeFed 开关；不再使用「谁可以喂我」列表。</summary>
    public bool AllowedToBeAutoFedBy(Pawn pawn)
    {
        return MilkSettings?.canBeFed == true;
    }
}

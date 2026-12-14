using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Helpers;

public static class MilkPermissionExtensions
{
    public static bool AllowSelfHand(this Pawn pawn)
    {
        return BreastAccess.Can(BreastAccessKind.HandMilk, pawn, pawn, out _);
    }

    public static bool AllowSelfMachine(this Pawn pawn)
    {
        return BreastAccess.Can(BreastAccessKind.MachineMilk, pawn, pawn, out _);
    }

    public static bool SetAllowSelfHand(this Pawn pawn, bool allow)
    {
        MilkSettings milkSettings = pawn.CompMilkCumMilkable()?.MilkSettings;
        if (milkSettings == null) return false;
        milkSettings.allowSelfHand = allow;
        return true;
    }

    public static bool SetAllowSelfMachine(this Pawn pawn, bool allow)
    {
        MilkSettings milkSettings = pawn.CompMilkCumMilkable()?.MilkSettings;
        if (milkSettings == null) return false;
        milkSettings.allowSelfMachine = allow;
        return true;
    }

    /// <summary>任一手挤或机挤开启，即视为允许自己挤奶。</summary>
    public static bool AllowMilkingSelf(this Pawn pawn) => pawn.AllowSelfHand() || pawn.AllowSelfMachine();

    /// <summary>指定“谁可以使用我的奶”：产奶者名单；吸奶与挤奶均按此名单。ignoreSucklerList=持钥强行跳过名单。</summary>
    public static bool AllowedToBreastFeed(this Pawn pawn, Pawn baby, bool ignoreSucklerList = false)
    {
        if (baby?.MapHeld == null || pawn?.MapHeld == null || baby.MapHeld != pawn.MapHeld) { return false; }
        try
        {
            if (baby.IsForbiddenHeld(pawn)) { return false; }
        }
        catch
        {
            return false;
        }
        if (pawn == baby) { return false; }
        if (!pawn.CanBreastfeedEver(baby)) { return false; }
        if (!ignoreSucklerList && !IsAllowedSuckler(pawn, baby)) { return false; }
        return true;
    }

    /// <summary>默认吸奶名单：子女 + Lover/Fiance/Spouse（首次预填用）。</summary>
    public static List<Pawn> GetDefaultSucklers(Pawn producer)
    {
        var list = new List<Pawn>();
        if (producer?.relations == null) return list;
        if (producer.relations.Children != null)
        {
            foreach (Pawn p in producer.relations.Children)
                if (p != null && !p.Destroyed && !list.Contains(p))
                    list.Add(p);
        }
        foreach (DirectPawnRelation rel in producer.relations.DirectRelations)
        {
            if (rel.def != PawnRelationDefOf.Lover
                && rel.def != PawnRelationDefOf.Fiance
                && rel.def != PawnRelationDefOf.Spouse)
                continue;
            if (rel.otherPawn != null && !rel.otherPawn.Destroyed && !list.Contains(rel.otherPawn))
                list.Add(rel.otherPawn);
        }
        return list;
    }

    /// <summary>他人可否嘴吸/哺乳（仅吸奶名单）。</summary>
    public static bool IsAllowedSuckler(Pawn producer, Pawn doer)
    {
        var comp = producer?.CompMilkCumMilkable();
        if (comp == null) return false;
        if (comp.allowedSucklers == null) return false;
        return comp.allowedSucklers.Count > 0 && comp.allowedSucklers.Contains(doer);
    }

    public static bool IsAllowedHandMilker(Pawn producer, Pawn doer)
    {
        var comp = producer?.CompMilkCumMilkable();
        if (comp == null) return false;
        return comp.allowedHandMilkers != null && comp.allowedHandMilkers.Contains(doer);
    }

    public static bool IsAllowedMachineMilker(Pawn producer, Pawn doer)
    {
        var comp = producer?.CompMilkCumMilkable();
        if (comp == null) return false;
        return comp.allowedMachineMilkers != null && comp.allowedMachineMilkers.Contains(doer);
    }

    /// <summary>他人可否以任意方式工业挤奶（手或机）。</summary>
    public static bool IsAllowedAnyMilker(Pawn producer, Pawn doer)
        => IsAllowedHandMilker(producer, doer) || IsAllowedMachineMilker(producer, doer);

    public static bool AllowedToAutoBreastFeed(this Pawn pawn, Pawn baby)
    {
        if (!pawn.AllowedToBreastFeed(baby)) { return false; }
        // RISK-03：Comp 可能不存在，判空。
        if (baby.CompMilkCumMilkable()?.AllowedToBeAutoFedBy(pawn) != true) { return false; }
        return true;
    }

    public static bool CanBreastfeedButNotChildcare(this Pawn pawn, Pawn baby)
    {
        if (pawn.AllowedToAutoBreastFeed(baby) && pawn.IsLactating()
            && (pawn.WorkTypeIsDisabled(WorkTypeDefOf.Childcare) || pawn.IsWorkTypeDisabledByAge(WorkTypeDefOf.Childcare, out _)))
        {
            return true;
        }
        return false;
    }

    public static string ChildcareText(this Pawn pawn, Pawn baby)
    {
        if (pawn.CanBreastfeedButNotChildcare(baby))
        {
            return Lang.Breastfeed;
        }
        if (pawn.AllowedToAutoBreastFeed(baby) && pawn.IsLactating())
        {
            return AutofeedMode.Childcare.Translate().CapitalizeFirst() + " & " + Lang.Breastfeed;
        }
        return AutofeedMode.Childcare.Translate().CapitalizeFirst();
    }
}

using System;
using BodyFluid.RJW;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.UI;

/// <summary>体液权限弹窗部位焦点（卡片联动权限表）。</summary>
public enum FluidAccessPartFocus : byte
{
    All = 0,
    Wear = 1,
    Breasts = 2,
    Genitals = 3,
    Bladder = 4,
    Anus = 5,
    GenitalsSemen = 6,
    GenitalsVagina = 7,
    Head = 8,
}

/// <summary>体液权限窗 30-Tick 精简快照：仅保留白名单主窗实际读取的 5 项字段。</summary>
public sealed class FluidAccessSnapshot
{
    public bool HasCumProducer;
    public string ProducerLabel;
    public string KeyholderLabel;
    public Pawn MutualPartner;
    public string MutualPartnerLabel;

    public static FluidAccessSnapshot Build(Pawn pawn, Comp_BodyFluidMilkable comp)
    {
        var s = new FluidAccessSnapshot();
        PawnColumnWorker_ProducerRestrictions.TryGetProducerFlags(pawn, out _, out bool hasCum);
        s.HasCumProducer = hasCum;

        Pawn lockProducer = null;
        string keyName = null;
        if (pawn?.apparel?.WornApparel != null)
        {
            for (int i = 0; i < pawn.apparel.WornApparel.Count; i++)
            {
                Apparel ap = pawn.apparel.WornApparel[i];
                if (ap == null) continue;
                var lockComp = ap.TryGetComp<Comp_LockableApparel>();
                var showProd = ap.TryGetComp<Comp_ShowProducer>();
                if (lockComp != null || showProd != null || ap.TryGetComp<Comp_NanoBodysuit>() != null)
                {
                    if (lockComp != null)
                    {
                        lockProducer = lockComp.LockProducer;
                        keyName = ResolveKeyholderLabel(pawn, lockComp);
                    }
                    if (showProd?.producer != null)
                        lockProducer = showProd.producer;
                    break;
                }
            }
        }

        if (lockProducer != null)
            s.ProducerLabel = lockProducer.LabelShort;
        if (!keyName.NullOrEmpty())
            s.KeyholderLabel = keyName;

        try
        {
            var tier = LatexDualResonanceHelper.GetMutualTier(pawn, out Pawn mp, out _);
            s.MutualPartner = mp;
            if (tier != LatexMutualTier.None && mp != null)
                s.MutualPartnerLabel = mp.LabelShort;
        }
        catch { /* dual helper optional */ }

        return s;
    }

    static string ResolveKeyholderLabel(Pawn pawn, Comp_LockableApparel lc)
    {
        if (lc == null) return null;
        if (!string.IsNullOrEmpty(lc.LockKey) && pawn?.MapHeld != null)
        {
            Pawn holder = NeuralKeyringUtility.FindLiveKeyHolderOnMap(pawn.MapHeld, lc.LockKey)
                ?? FindPhysicalKeyHolderOnMap(pawn.MapHeld, lc.LockKey);
            if (holder != null && !holder.LabelShort.NullOrEmpty())
            {
                if (ChineseKinshipHelper.TryGetSiblingPartnerKeyholderSuffix(pawn, holder, out string kin)
                    && !kin.NullOrEmpty())
                    return "BodyFluid.FluidAccessKeyholderKin".Translate(holder.LabelShort, kin);
                return holder.LabelShort;
            }
        }
        return null;
    }

    static Pawn FindPhysicalKeyHolderOnMap(Map map, string key)
    {
        if (map?.mapPawns == null || string.IsNullOrEmpty(key)) return null;
        if (ScanPhysicalKey(map.mapPawns.FreeColonistsSpawned, key, out Pawn found)) return found;
        if (ScanPhysicalKey(map.mapPawns.PrisonersOfColonySpawned, key, out Pawn found2)) return found2;
        if (ScanPhysicalKey(map.mapPawns.SlavesOfColonySpawned, key, out Pawn found3)) return found3;
        return null;
    }

    static bool ScanPhysicalKey(System.Collections.Generic.IReadOnlyList<Pawn> pawns, string key, out Pawn found)
    {
        found = null;
        if (pawns == null) return false;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn p = pawns[i];
            if (p == null || p.Dead || p.Destroyed) continue;
            if (RjwBondageHelper.FindMatchingPhysicalHolokey(p, key) == null) continue;
            found = p;
            return true;
        }
        return false;
    }
}

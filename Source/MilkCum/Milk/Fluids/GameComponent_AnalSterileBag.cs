using System.Collections.Generic;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;
using rjw;
using rjwex;

namespace MilkCum.Milk.Fluids;

/// <summary>独立肛塞外接无菌袋（无导尿管/泵时）的挂法与袋引用。</summary>
public class GameComponent_AnalSterileBag : GameComponent
{
    Dictionary<int, PortState> ports = new();

    public GameComponent_AnalSterileBag(Game game) { }

    public static GameComponent_AnalSterileBag Current
        => Verse.Current.Game?.GetComponent<GameComponent_AnalSterileBag>();

    public static bool HasInterface(Pawn pawn)
    {
        if (pawn == null) return false;
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornCompForPart(pawn, NanoBodysuitQueryPart.Anus);
        if (nano != null && nano.AddedPlug && !nano.OpenAnus) return true;
        HediffDef plugged = PluggedHediffUtil.Def;
        return plugged != null && pawn.health?.hediffSet?.HasHediff(plugged) == true;
    }

    public static bool IsControlLocked(Pawn pawn)
    {
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornCompForPart(pawn, NanoBodysuitQueryPart.Anus);
        if (nano != null && nano.AnusLocked) return true;
        Apparel plug = FindWornAnalPlugApparel(pawn);
        return Comp_LockableApparel.IsLockedApparel(plug);
    }

    public static bool TryGetPort(Pawn pawn, out Thing bag, out BagHangPosition hang)
    {
        bag = null;
        hang = BagHangPosition.None;
        var gc = Current;
        if (pawn == null || gc == null) return false;
        if (!gc.ports.TryGetValue(pawn.thingIDNumber, out PortState st) || st == null) return false;
        bag = st.Bag;
        hang = st.Hang;
        return true;
    }

    public static bool Attach(Pawn pawn, Thing bag)
    {
        var gc = Current;
        if (pawn == null || bag == null || gc == null || !HasInterface(pawn)) return false;
        if (!CatheterUtility.MoveBagToWearerInventory(pawn, bag)) return false;
        if (!gc.ports.TryGetValue(pawn.thingIDNumber, out PortState st) || st == null)
        {
            st = new PortState();
            gc.ports[pawn.thingIDNumber] = st;
        }
        st.Bag = bag;
        if (st.Hang == BagHangPosition.None)
            st.Hang = BagHangPosition.LowDrain;
        return true;
    }

    public static Thing Detach(Pawn pawn)
    {
        var gc = Current;
        if (pawn == null || gc == null) return null;
        if (!gc.ports.TryGetValue(pawn.thingIDNumber, out PortState st) || st?.Bag == null) return null;
        Thing bag = st.Bag;
        st.Bag = null;
        st.Hang = BagHangPosition.None;
        return bag;
    }

    public static bool SetHang(Pawn pawn, BagHangPosition hang)
    {
        var gc = Current;
        if (pawn == null || gc == null || !HasInterface(pawn)) return false;
        if (!gc.ports.TryGetValue(pawn.thingIDNumber, out PortState st) || st?.Bag == null) return false;
        st.Hang = hang;
        return true;
    }

    public static bool IsFlowActive(Pawn pawn, out BagHangPosition hang)
    {
        hang = BagHangPosition.None;
        if (!TryGetPort(pawn, out Thing bag, out hang)) return false;
        return bag != null && hang != BagHangPosition.None;
    }

    public static void ClearIfInvalid(Pawn pawn)
    {
        var gc = Current;
        if (pawn == null || gc == null) return;
        if (!gc.ports.TryGetValue(pawn.thingIDNumber, out PortState st) || st == null) return;
        if (st.Bag != null && st.Bag.Destroyed)
        {
            st.Bag = null;
            st.Hang = BagHangPosition.None;
        }
        if (!HasInterface(pawn))
        {
            st.Bag = null;
            st.Hang = BagHangPosition.None;
        }
    }

    static Apparel FindWornAnalPlugApparel(Pawn pawn)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return null;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel a = worn[i];
            if (a?.def is anal_plug_def) return a;
        }
        return null;
    }

    public override void GameComponentTick()
    {
        base.GameComponentTick();
        if (Find.TickManager.TicksGame % 2500 != 0) return;
        PruneDeadPawnPorts();
    }

    static Pawn FindPawnByThingId(int thingId)
    {
        List<Pawn> alive = Find.WorldPawns?.AllPawnsAlive;
        if (alive != null)
        {
            for (int i = 0; i < alive.Count; i++)
            {
                Pawn p = alive[i];
                if (p?.thingIDNumber == thingId) return p;
            }
        }
        List<Map> maps = Find.Maps;
        if (maps == null) return null;
        foreach (Map map in maps)
        {
            var pawns = map?.mapPawns?.AllPawns;
            if (pawns == null) continue;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn p = pawns[i];
                if (p?.thingIDNumber == thingId) return p;
            }
        }
        return null;
    }

    void PruneDeadPawnPorts()
    {
        if (ports == null || ports.Count == 0) return;
        List<int> stale = null;
        foreach (var kv in ports)
        {
            Pawn p = FindPawnByThingId(kv.Key);
            if (p == null || p.Dead || p.Destroyed)
            {
                stale ??= new List<int>();
                stale.Add(kv.Key);
            }
        }
        if (stale == null) return;
        for (int i = 0; i < stale.Count; i++)
            ports.Remove(stale[i]);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref ports, "MilkCum.AnalSterileBagPorts", LookMode.Value, LookMode.Deep);
        ports ??= new Dictionary<int, PortState>();
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
            PruneDeadPawnPorts();
    }

    class PortState : IExposable
    {
        public Thing Bag;
        public BagHangPosition Hang = BagHangPosition.None;

        public void ExposeData()
        {
            Scribe_References.Look(ref Bag, "bag");
            Scribe_Values.Look(ref Hang, "hang", BagHangPosition.None);
        }
    }
}
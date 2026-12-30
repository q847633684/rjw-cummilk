using System.Collections.Generic;
using RimWorld;
using Verse;
using rjw;
using BodyFluid.Gear;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Latex;
using BodyFluid.Bond;

namespace BodyFluid.Fluids;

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

    static readonly HashSet<int> AliveIdsScratch = new();
    static readonly List<int> StaleIdsScratch = new();
    static readonly List<Pawn> ActivePawnsScratch = new();

    public override void GameComponentTick()
    {
        base.GameComponentTick();
        if (Find.TickManager == null || ports == null || ports.Count == 0) return;
        int ticks = Find.TickManager.TicksGame;
        if (ticks % 2500 == 0)
            PruneDeadPawnPorts();
        if (ticks % 250 == 0)
            TickActivePorts();
    }

    void TickActivePorts()
    {
        if (ports == null || ports.Count == 0) return;
        bool anyActive = false;
        foreach (var kv in ports)
        {
            PortState st = kv.Value;
            if (st != null && st.Bag != null && !st.Bag.Destroyed && st.Hang != BagHangPosition.None)
            {
                anyActive = true;
                break;
            }
        }
        if (!anyActive) return;

        ActivePawnsScratch.Clear();
        List<Map> maps = Find.Maps;
        if (maps != null)
        {
            for (int m = 0; m < maps.Count; m++)
            {
                var pawns = maps[m]?.mapPawns?.AllPawnsSpawned;
                if (pawns == null) continue;
                for (int i = 0; i < pawns.Count; i++)
                {
                    Pawn p = pawns[i];
                    if (p == null || p.Dead || p.Destroyed) continue;
                    if (!ports.TryGetValue(p.thingIDNumber, out PortState st) || st == null) continue;
                    if (st.Bag == null || st.Bag.Destroyed || st.Hang == BagHangPosition.None) continue;
                    ActivePawnsScratch.Add(p);
                }
            }
        }

        for (int i = 0; i < ActivePawnsScratch.Count; i++)
        {
            Pawn p = ActivePawnsScratch[i];
            if (p == null || p.Dead || p.Destroyed || !p.Spawned) continue;
            // 已有导尿管或纳米内置导管时由 CatheterFlowUtility 管辖，避免重复驱动
            if (CatheterUtility.GetWornCatheterComp(p) != null) continue;
            if (NanoBodysuitUtility.GetWornCompForPart(p, NanoBodysuitQueryPart.Bladder)?.HasBuiltInCatheter == true) continue;
            AnalSterileBagFlowUtility.Tick(p, 250);
        }
        ActivePawnsScratch.Clear();
    }

    void PruneDeadPawnPorts()
    {
        if (ports == null || ports.Count == 0) return;
        AliveIdsScratch.Clear();
        StaleIdsScratch.Clear();

        List<Pawn> alive = Find.WorldPawns?.AllPawnsAlive;
        if (alive != null)
        {
            for (int i = 0; i < alive.Count; i++)
            {
                Pawn p = alive[i];
                if (p != null && !p.Dead && !p.Destroyed)
                    AliveIdsScratch.Add(p.thingIDNumber);
            }
        }
        List<Map> maps = Find.Maps;
        if (maps != null)
        {
            for (int m = 0; m < maps.Count; m++)
            {
                var pawns = maps[m]?.mapPawns?.AllPawns;
                if (pawns == null) continue;
                for (int i = 0; i < pawns.Count; i++)
                {
                    Pawn p = pawns[i];
                    if (p != null && !p.Dead && !p.Destroyed)
                        AliveIdsScratch.Add(p.thingIDNumber);
                }
            }
        }

        foreach (var kv in ports)
        {
            if (!AliveIdsScratch.Contains(kv.Key))
                StaleIdsScratch.Add(kv.Key);
        }
        for (int i = 0; i < StaleIdsScratch.Count; i++)
            ports.Remove(StaleIdsScratch[i]);

        AliveIdsScratch.Clear();
        StaleIdsScratch.Clear();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref ports, "BodyFluid.AnalSterileBagPorts", LookMode.Value, LookMode.Deep);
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
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace TinyWorks.Sim;

public abstract class Entity
{
    public static readonly Vector2I[] Dirs = { Vector2I.Right, Vector2I.Down, Vector2I.Left, Vector2I.Up };
    public const int StallTicks = 40; // 2 s of not working before a bottleneck icon shows

    public string Type;
    public Vector2I Pos; // top-left tile
    public int Rot;      // index into Dirs
    public bool Working; // drives the "busy" animation
    public int Idle;     // ticks since it last worked
    public bool Exit;    // underground pieces: true for the far end of a pair

    public Vector2I Dir => Dirs[Rot];
    public Vector2I Front => Pos + Dir;
    public Vector2I Back => Pos - Dir;
    public int Size => Defs.Buildings[Type].Size;

    public virtual void Tick(World w) { }
    public virtual void Halt() { } // instead of Tick while switched off: whatever is drawn gliding stands still
    public virtual bool CanAccept(World w, string item, Vector2I from) => false;
    public virtual bool OutputsTo(Vector2I t) => false; // pushes items into this tile (belts draw it as a join)
    public virtual void Accept(World w, string item, Vector2I from, float overflow = 0) { }
    public virtual string TakeAny(Func<string, bool> ok) => null; // inserters take output this way
    public virtual void Contents(List<string> into) { }            // items refunded on removal
    public virtual string Status => null;                           // "starved", "blocked", "norecipe" or null
    public virtual void Save(EntityData d) { }
    public virtual void Load(EntityData d) { }
    public virtual string Config { get => null; set { } } // what a copy or undo carries over: recipe, filter, source item

    public static Entity Create(string type) => Defs.BaseOf(type) switch
    {
        "belt" => new Belt(),
        "miner" => new Miner(),
        "furnace" => new Furnace(),
        "assembler" => new Assembler(),
        "chest" => new Chest(),
        "supply_box" => new SupplyBox(),
        "inserter" => new Inserter(),
        "crossing" => new Crossing(),
        "generator" => new Generator(),
        "pole" => new Pole(),
        "signal_wire" => new SignalWire(),
        "wire_crossing" => new WireCrossing(),
        "item_sensor" => new ItemSensor(),
        "not_gate" or "and_gate" or "or_gate" or "xor_gate" or "latch" => new Gate(),
        "repeater" => new Repeater(),
        "comparator" => new Comparator(),
        "observer" => new Observer(),
        "signal_block" => new SignalBlock(),
        "piston" or "sticky_piston" => new Piston(),
        "delay" => new Delay(),
        "level_sensor" => new LevelSensor(),
        "hub_sensor" => new HubSensor(),
        "lever" or "button" => new Switch(),
        "signal_lamp" => new SignalLamp(),
        "splitter" => new Splitter(),
        "tunnel" => new Tunnel(),
        "pipe" or "pipe_tunnel" or "tank" => new Pipe(),
        "accumulator" => new Accumulator(),
        "pump" => new Pump(),
        "refinery" => new Refinery(),
        "hub" => new Hub(),
        "outpost" => new Outpost(),
        "solar" => new Solar(),
        "lightning_rod" => new LightningRod(),
        "lab" => new Lab(),
        "source" => new ItemSource(),
        "void" => new ItemVoid(),
        _ => null,
    };

    protected static void AddInv(Dictionary<string, int> inv, string item, int n)
    {
        inv[item] = inv.GetValueOrDefault(item) + n;
        if (inv[item] <= 0) inv.Remove(item);
    }
}

// One lane. Item Pos runs 0..1 from the input edge through the centre to the front edge.
public sealed class Belt : Entity
{
    public const float Spacing = 0.25f;
    // Side: for an item that came in from the side, the direction it came from. SideLeft is drawing only: how far
    // (in tiles) it is still drawn out towards that side, shrinking every tick, so it glides in instead of jumping.
    public sealed class Item { public string Id; public float Pos, Prev; public long Arrived = -1; public Vector2 Side; public float SideLeft, PrevSide; }
    public readonly List<Item> Items = new(); // front first (Pos descending)

    public float Speed => Defs.BeltSpeed[Type];

    int _shapeVersion = -1;
    Vector2I _input;

    // The tile items enter from: the back, or one side when only that side feeds in (a curve).
    public Vector2I InputFrom(World w)
    {
        if (_shapeVersion == w.Version) return _input;
        _shapeVersion = w.Version;
        _input = Back;
        if (!FeedsMe(w, Back))
        {
            Vector2I l = Pos + Dirs[(Rot + 3) % 4], r = Pos + Dirs[(Rot + 1) % 4];
            bool fl = FeedsMe(w, l), fr = FeedsMe(w, r);
            if (fl ^ fr) _input = fl ? l : r;
        }
        return _input;
    }

    bool FeedsMe(World w, Vector2I t) => w.At(t)?.OutputsTo(Pos) == true;
    public override bool OutputsTo(Vector2I t) => t == Front;

    // Belts, crossings and splitters pushing into this belt from the sides, for drawing the joins.
    public IEnumerable<Vector2I> SideFeeds(World w)
    {
        var input = InputFrom(w);
        foreach (int s in new[] { (Rot + 1) % 4, (Rot + 3) % 4 })
        {
            var t = Pos + Dirs[s];
            if (t != input && FeedsMe(w, t)) yield return t;
        }
    }
    float EntryFor(World w, Vector2I from) => from == InputFrom(w) ? 0f : 0.5f;
    float Tail => Items.Count == 0 ? 1f : Items[^1].Pos;

    public override bool CanAccept(World w, string item, Vector2I from)
    {
        if (from == Front || w.SwitchedOff(this)) return false;
        float e = EntryFor(w, from);
        foreach (var it in Items) if (Mathf.Abs(it.Pos - e) < Spacing - 0.0001f) return false;
        return true;
    }

    public override void Accept(World w, string item, Vector2I from, float overflow = 0)
    {
        float p = EntryFor(w, from), prev = p;
        var it = new Item { Id = item, Arrived = w.CarrierPass };
        // Entering from behind: Prev sits one tick back, over the edge, so the item glides on instead of pausing a tick.
        if (p == 0) { p = Mathf.Min(overflow, Tail - Spacing); prev = p - Speed; } // never closer than Spacing to the last item
        else if ((from - Pos).LengthSquared() == 1) // from the side: starts at the side edge and slides to the middle
        {
            it.Side = from - Pos;
            it.SideLeft = Mathf.Max(0, 0.5f - overflow);
            it.PrevSide = it.SideLeft + Speed;
        }
        it.Pos = p;
        it.Prev = prev;
        int i = 0;
        while (i < Items.Count && Items[i].Pos > p) i++;
        Items.Insert(i, it);
    }

    public override void Tick(World w)
    {
        // An item handed over earlier in this same tick has already moved; it must not move twice.
        foreach (var it in Items)
        {
            if (it.Arrived == w.CarrierPass) continue;
            if (w.BeltPass == 0) { it.Prev = it.Pos; it.PrevSide = it.SideLeft; } // drawing glides over the whole tick
            it.SideLeft = it.SideLeft - Speed > 1e-4f ? it.SideLeft - Speed : 0;
        }
        Working = Items.Count > 0;
        if (Items.Count == 0) return;

        var next = w.At(Front);
        // Straight into another belt: keep spacing across the tile edge, not just at the handoff.
        // Anything else (a crossing, splitter, underground) takes the overflow too and keeps its own spacing.
        float Cap() => next is Belt nb ? (nb.EntryFor(w, Pos) == 0 ? 1f + nb.Tail - Spacing : 1f) : next is Crossing or Splitter or Tunnel ? 1f + Speed : 1f;
        float cap = Cap();
        float speed = Speed;

        for (int i = 0; i < Items.Count; i++)
        {
            var it = Items[i];
            if (it.Arrived == w.CarrierPass) continue;
            float limit = i == 0 ? cap : Items[i - 1].Pos - Spacing;
            it.Pos = Mathf.Max(it.Pos, Mathf.Min(it.Pos + speed, limit));
            if (i != 0 || it.Pos < 1f) continue;
            if (next != null && next.CanAccept(w, it.Id, Pos))
            {
                next.Accept(w, it.Id, Pos, it.Pos - 1f);
                Items.RemoveAt(0);
                i--;
                cap = Cap();
            }
            else it.Pos = 1f;
        }
    }

    public override void Halt() { foreach (var it in Items) { it.Prev = it.Pos; it.PrevSide = it.SideLeft; } }
    public override void Contents(List<string> into) { foreach (var it in Items) into.Add(it.Id); }

    public override void Save(EntityData d)
    {
        d.Items = new List<string>();
        d.Pos = new List<float>();
        foreach (var it in Items) { d.Items.Add(it.Id); d.Pos.Add(it.Pos); }
    }

    public override void Load(EntityData d)
    {
        if (d.Items == null) return;
        for (int i = 0; i < d.Items.Count; i++) Items.Add(new Item { Id = d.Items[i], Pos = d.Pos[i], Prev = d.Pos[i] });
    }
}

public sealed class Miner : Entity
{
    public const int Interval = 40; // one ore every 2 s at base speed
    public float Progress;
    public string Buffer;
    public long Produced; // for the self-test
    int _next; // the exit to try first, so the exits take turns whatever the production rhythm is

    public override void Tick(World w)
    {
        var ore = w.OreAt(Pos);
        if (Buffer == null && ore != null && (Progress += w.SpeedOf(this)) >= Interval) { Progress -= Interval; Buffer = ore; Produced++; w.Made(ore, 1); }
        Working = Buffer == null && ore != null;
        if (Buffer == null) return;
        // Touching miners share their outputs: any building next to any miner of the group may take the ore.
        var exits = w.MinerGroup(this).Exits;
        for (int i = 0; i < exits.Count; i++)
        {
            int k = (_next + i) % exits.Count;
            var (t, from) = exits[k];
            if (t.CanAccept(w, Buffer, from)) { t.Accept(w, Buffer, from); Buffer = null; _next = k + 1; return; }
        }
    }

    public override string Status => Idle > StallTicks && Buffer != null ? "blocked" : null;
    public override void Contents(List<string> into) { if (Buffer != null) into.Add(Buffer); }
    public override void Save(EntityData d) { d.A = Buffer; d.P = Progress; d.N = _next; }
    public override void Load(EntityData d) { Buffer = d.A; Progress = d.P; _next = Math.Max(0, d.N); }
}

public sealed class Furnace : Entity
{
    public const int Cap = 10;
    public string In, Out;
    public int InN, OutN;
    public float Progress;

    // The recipe whose single input is this item, if that recipe is unlocked.
    static Recipe For(World w, string item) =>
        Defs.Recipes.FirstOrDefault(r => r.Machine == "furnace" && r.In[0].Item == item && w.IsUnlocked(r.Unlock));

    public override bool CanAccept(World w, string item, Vector2I from) =>
        (In == null || In == item) && InN < Cap && For(w, item) != null;

    public override void Accept(World w, string item, Vector2I from, float overflow = 0) { In = item; InN++; }

    public override void Tick(World w)
    {
        Working = false;
        if (In == null || For(w, In) is not { } r) return;
        int need = r.In[0].Count;
        if (InN < need || (Out != null && Out != r.Out) || OutN >= Cap) return;
        Working = true;
        if ((Progress += w.SpeedOf(this)) < r.Ticks) return;
        Progress -= r.Ticks;
        InN -= need;
        if (InN == 0) In = null;
        Out = r.Out;
        OutN += r.OutCount;
        w.Made(Out, r.OutCount);
        w.Emit("crafted", Pos, Out);
    }

    public override string Status => Idle <= StallTicks ? null : OutN >= Cap ? "blocked" : "starved";

    public override string TakeAny(Func<string, bool> ok)
    {
        if (OutN == 0 || !ok(Out)) return null;
        var o = Out;
        if (--OutN == 0) Out = null;
        return o;
    }

    public override void Contents(List<string> into)
    {
        for (int i = 0; i < InN; i++) into.Add(In);
        for (int i = 0; i < OutN; i++) into.Add(Out);
    }

    public override void Save(EntityData d) { d.A = In; d.An = InN; d.B = Out; d.Bn = OutN; d.P = Progress; }
    public override void Load(EntityData d) { In = d.A; InN = d.An; Out = d.B; OutN = d.Bn; Progress = d.P; }
}

// Makes one chosen recipe. Holds up to two batches of each ingredient and 10 outputs.
public class Assembler : Entity
{
    protected virtual int OutCap => 10;
    public string RecipeId;
    public readonly Dictionary<string, int> Inv = new();
    public int OutN;
    public float Progress;

    public Recipe Recipe => RecipeId == null ? null : Defs.RecipeById(RecipeId);
    // Full as soon as the next batch no longer fits, whatever the batch size.
    public float OutFill => Recipe is not { } r ? 0 : OutN + r.OutCount > OutCap ? 1 : OutN / (float)OutCap;
    public override string Config { get => RecipeId; set => RecipeId = Defs.RecipeById(value)?.Machine == Defs.BaseOf(Type) ? value : null; }

    public override bool CanAccept(World w, string item, Vector2I from)
    {
        if (Recipe is not { } r) return false;
        foreach (var (i, n) in r.In) if (i == item) return Inv.GetValueOrDefault(item) < n * 2;
        return false;
    }

    public override void Accept(World w, string item, Vector2I from, float overflow = 0) => AddInv(Inv, item, 1);

    public override void Tick(World w)
    {
        Working = false;
        if (Recipe is not { } r || OutN + r.OutCount > OutCap) return;
        foreach (var (i, n) in r.In) if (Inv.GetValueOrDefault(i) < n) return;
        Working = true;
        if ((Progress += w.SpeedOf(this)) < r.Ticks) return;
        Progress -= r.Ticks;
        foreach (var (i, n) in r.In) AddInv(Inv, i, -n);
        OutN += r.OutCount;
        w.Made(r.Out, r.OutCount);
        w.Emit("crafted", Pos, r.Out);
    }

    public override string Status => RecipeId == null ? "norecipe" : Idle <= StallTicks ? null : OutN + Recipe.OutCount > OutCap ? "blocked" : "starved";

    public override string TakeAny(Func<string, bool> ok)
    {
        if (OutN == 0 || !ok(Recipe.Out)) return null;
        OutN--;
        return Recipe.Out;
    }

    public override void Contents(List<string> into)
    {
        foreach (var (i, n) in Inv) for (int k = 0; k < n; k++) into.Add(i);
        for (int k = 0; k < OutN; k++) into.Add(Recipe.Out);
    }

    public override void Save(EntityData d) { d.A = RecipeId; d.Inv = new(Inv); d.Bn = OutN; d.P = Progress; }

    public override void Load(EntityData d)
    {
        RecipeId = Defs.RecipeById(d.A)?.Machine == Defs.BaseOf(Type) ? d.A : null;
        if (d.Inv != null) foreach (var (i, n) in d.Inv) Inv[i] = n;
        OutN = RecipeId == null ? 0 : d.Bn;
        Progress = d.P;
    }
}

public sealed class Chest : Entity
{
    public const int Cap = 200;
    public readonly Dictionary<string, int> Inv = new();
    public int Limit; // 0: none. Otherwise it takes no more of an item once it holds this many.
    public int Count => Inv.Values.Sum();

    public override bool CanAccept(World w, string item, Vector2I from) => Count < Cap && (Limit == 0 || Inv.GetValueOrDefault(item) < Limit);
    public override string Config { get => Limit > 0 ? Limit.ToString() : null; set => Limit = int.TryParse(value, out var n) ? Math.Clamp(n, 0, Cap) : 0; }
    public override void Accept(World w, string item, Vector2I from, float overflow = 0) => AddInv(Inv, item, 1);

    public override string TakeAny(Func<string, bool> ok)
    {
        foreach (var i in Inv.Keys.OrderBy(k => k)) // fixed order keeps the simulation deterministic
            if (ok(i)) { AddInv(Inv, i, -1); return i; }
        return null;
    }

    public override void Contents(List<string> into) { foreach (var (i, n) in Inv) for (int k = 0; k < n; k++) into.Add(i); }
    public override void Save(EntityData d) { d.Inv = new(Inv); d.An = Limit; }
    public override void Load(EntityData d) { if (d.Inv != null) foreach (var (i, n) in d.Inv) Inv[i] = n; Limit = Math.Clamp(d.An, 0, Cap); }
}

// Holds one of its picked item, taken from central storage, for an inserter to pick up.
// Storage keeps its auto-sell reserve: the box only takes what is above it.
public sealed class SupplyBox : Entity
{
    public string Item, Held;
    bool _short; // storage had none to spare last tick

    public override string Config { get => Item; set => Item = Defs.Items.TryGetValue(value ?? "", out var d) && !d.Fluid ? value : null; }

    public override void Tick(World w)
    {
        if (Held != null && Held != Item) { w.AddStorage(Held, 1); Held = null; } // the pick changed: the old item goes back
        _short = Item != null && Held == null && w.Storage.GetValueOrDefault(Item) <= w.Reserved(Item);
        if (Item != null && Held == null && !_short) { w.AddStorage(Item, -1); Held = Item; }
        Working = Held != null;
    }

    public override string TakeAny(Func<string, bool> ok)
    {
        if (Held == null || !ok(Held)) return null;
        var i = Held;
        Held = null;
        return i;
    }

    public override string Status => Item == null ? "norecipe" : _short ? "starved" : null;
    public override void Contents(List<string> into) { if (Held != null) into.Add(Held); }
    public override void Save(EntityData d) { d.A = Item; d.B = Held; }
    public override void Load(EntityData d) { Config = d.A; Held = d.B; }
}

// Takes from the tile behind, drops in front. Only picks up what the target can take (and the filter allows).
public sealed class Inserter : Entity
{
    public const float Swing = 0.1f; // 10 ticks each way at base speed
    public string Held, Filter;
    public float Arm, PrevArm; // 0 = over the back tile, 1 = over the front tile

    public override void Halt() => PrevArm = Arm;

    public override void Tick(World w)
    {
        PrevArm = Arm;
        Working = true;
        float swing = Swing * w.ArmSpeed * w.PowerBoost(this) * Defs.SpeedOf(Type);
        if (Held == null && Arm > 0) { Arm = Mathf.Max(0, Arm - swing); return; }
        if (Held != null && Arm < 1) { Arm = Mathf.Min(1, Arm + swing); return; }
        Working = false;
        var dst = w.At(Front);
        if (dst == null) return;
        if (Held != null)
        {
            if (dst.CanAccept(w, Held, Pos)) { dst.Accept(w, Held, Pos); Held = null; }
            return;
        }
        bool Ok(string i) => (Filter == null || i == Filter) && dst.CanAccept(w, i, Pos);
        var src = w.At(Back);
        if (src is Belt b)
        {
            for (int i = 0; i < b.Items.Count; i++)
                if (Ok(b.Items[i].Id)) { Held = b.Items[i].Id; b.Items.RemoveAt(i); return; }
        }
        else if (src != null) Held = src.TakeAny(Ok);
    }

    public override void Contents(List<string> into) { if (Held != null) into.Add(Held); }
    public override void Save(EntityData d) { d.A = Held; d.P = Arm; d.B = Filter; }
    public override string Config { get => Filter; set => Filter = Defs.Items.ContainsKey(value ?? "") ? value : null; }
    public override void Load(EntityData d) { Held = d.A; Arm = d.P; Filter = d.B; }
}

// Lets two belt lines cross: whatever enters from one side leaves from the opposite side.
// Each travel direction has its own little lane, so crossing lines never mix.
public sealed class Crossing : Entity
{
    public const float Speed = 0.5f, Spacing = 0.25f; // 40 items/s per lane, as fast as the fastest belt
    public sealed class Item { public string Id; public float Pos, Prev; }
    public readonly List<Item>[] Lanes = { new(), new(), new(), new() }; // by travel direction, front first

    static int DirIndex(Vector2I d) => Array.IndexOf(Dirs, d);

    public override bool OutputsTo(Vector2I t) => (t - Pos).LengthSquared() == 1;

    public override bool CanAccept(World w, string item, Vector2I from)
    {
        int d = DirIndex(Pos - from);
        return d >= 0 && (Lanes[d].Count == 0 || Lanes[d][^1].Pos >= Spacing);
    }

    public override void Accept(World w, string item, Vector2I from, float overflow = 0) =>
        Enter(Lanes[DirIndex(Pos - from)], item, overflow);

    void Enter(List<Item> lane, string item, float overflow)
    {
        float p = lane.Count == 0 ? overflow : Mathf.Min(overflow, lane[^1].Pos - Spacing); // never closer than Spacing
        lane.Add(new Item { Id = item, Pos = p, Prev = p - Speed });
    }

    public override void Tick(World w)
    {
        Working = false;
        for (int d = 0; d < 4; d++)
        {
            var lane = Lanes[d];
            for (int i = 0; i < lane.Count; i++)
            {
                var it = lane[i];
                if (w.BeltPass == 0) it.Prev = it.Pos;
                float limit = i == 0 ? 1f + Speed : lane[i - 1].Pos - Spacing; // may run over the edge, see below
                it.Pos = Mathf.Max(it.Pos, Mathf.Min(it.Pos + Speed, limit));
            }
            if (lane.Count == 0) continue;
            Working = true;
            // Hand on everything past the edge, with how far it got, so a fast line keeps its full rate.
            var next = w.At(Pos + Dirs[d]);
            while (lane.Count > 0 && lane[0].Pos >= 1f && next != null && next.CanAccept(w, lane[0].Id, Pos))
            {
                next.Accept(w, lane[0].Id, Pos, lane[0].Pos - 1f);
                lane.RemoveAt(0);
            }
            for (int i = 0; i < lane.Count; i++) lane[i].Pos = Mathf.Min(lane[i].Pos, i == 0 ? 1f : lane[i - 1].Pos - Spacing);
        }
    }

    public override void Contents(List<string> into) { foreach (var lane in Lanes) foreach (var it in lane) into.Add(it.Id); }

    public override void Save(EntityData d)
    {
        d.Items = new List<string>();
        d.Pos = new List<float>();
        for (int i = 0; i < 4; i++) foreach (var it in Lanes[i]) { d.Items.Add($"{i}|{it.Id}"); d.Pos.Add(it.Pos); }
    }

    public override void Load(EntityData d)
    {
        if (d.Items == null) return;
        for (int k = 0; k < d.Items.Count; k++)
        {
            var parts = d.Items[k].Split('|', 2);
            if (parts.Length == 2 && int.TryParse(parts[0], out int i) && i is >= 0 and < 4)
                Lanes[i].Add(new Item { Id = parts[1], Pos = d.Pos[k], Prev = d.Pos[k] });
        }
    }
}

// Burns coal or fuel for its power network. Fed by inserters or straight from a belt.
public sealed class Generator : Entity
{
    public const int FuelCap = 10;
    public int Fuel;      // coal waiting to burn
    public int Cans;      // fuel canisters waiting to burn, used before coal
    public float Energy;  // kJ left from the coal that is burning now

    public World.FluidNet Gas; // a pipe of something in Defs.GasKJ next to it, looked up by the world each tick

    public bool CanSupply => Energy > 0 || Fuel > 0 || Cans > 0 || Gas is { Amount: >= 1 } g && Defs.GasKJ.ContainsKey(g.Fluid);
    public override bool CanAccept(World w, string item, Vector2I from) => item == "coal" ? Fuel < FuelCap : item == "fuel" && Cans < FuelCap;
    public override void Accept(World w, string item, Vector2I from, float overflow = 0) { if (item == "fuel") Cans++; else Fuel++; }

    // Takes kJ from the burning coal, lighting the next piece when needed. Returns what it could give.
    public float Draw(float kj)
    {
        if (Energy < kj && Cans > 0) { Cans--; Energy += Defs.FuelKJ; }
        if (Energy < kj && Fuel > 0) { Fuel--; Energy += Defs.CoalKJ; }
        if (Energy < kj && Gas?.Fluid is { } f && Defs.GasKJ.TryGetValue(f, out var per)) Energy += Gas.Drain(f, Mathf.CeilToInt((kj - Energy) / per)) * per;
        float got = Mathf.Min(Energy, kj);
        Energy -= got;
        Working = got > 0;
        return got;
    }

    public override string Status => Idle > StallTicks && !CanSupply ? "starved" : null;
    public override void Contents(List<string> into) { for (int i = 0; i < Fuel; i++) into.Add("coal"); for (int i = 0; i < Cans; i++) into.Add("fuel"); }
    public override void Save(EntityData d) { d.An = Fuel; d.Bn = Cans; d.P = Energy; }
    public override void Load(EntityData d) { Fuel = d.An; Cans = d.Bn; Energy = d.P; }
}

// Links to poles up to Defs.WireRangeOf(type) away and powers machines within Defs.PoleReachOf(type) tiles.
public sealed class Pole : Entity { }

// Wires that touch pass a signal on, 1 less per wire (World.FillSignals).
public class SignalWire : Entity { }
public sealed class WireCrossing : SignalWire { } // two lines, left-right and up-down, kept apart (World.Line)

// Puts a signal of 0..Defs.MaxSignal into the wire in front. Out is worked out each tick and arrives one tick
// later (World.StepSignals), so loops can't hang and build order doesn't matter.
public abstract class SignalSource : Entity
{
    public int Out;
    public abstract int Read(World w);
    public override void Save(EntityData d) => d.N = Out;
    public override void Load(EntityData d) => Out = Math.Clamp(d.N, 0, Defs.MaxSignal);
}

public sealed class ItemSensor : SignalSource
{
    public override int Read(World w) => w.At(Back) is Belt { Items.Count: > 0 } ? Defs.MaxSignal : 0;
}

// Passes the wire behind on unchanged, Defs.DelayTicks later: one tick like every source, the rest waits in line.
public sealed class Delay : SignalSource
{
    readonly Queue<int> _line = new(); // oldest first

    public override int Read(World w) // called exactly once per tick
    {
        _line.Enqueue(w.SignalAt(Back, Back - Pos));
        return _line.Count < Defs.DelayTicks ? 0 : _line.Dequeue();
    }

    public override void Save(EntityData d) { base.Save(d); d.Ints = _line.ToList(); }

    public override void Load(EntityData d)
    {
        base.Load(d);
        _line.Clear();
        if (d.Ints != null) foreach (var v in d.Ints.Take(Defs.DelayTicks - 1)) _line.Enqueue(Math.Clamp(v, 0, Defs.MaxSignal));
    }
}

// A lever or button, worked by clicking it. Left: ticks a button stays pressed, -1 for a lever that is on.
public sealed class Switch : SignalSource
{
    public int Left;
    public bool On => Left != 0;
    public void Press() => Left = Type == "button" ? Defs.ButtonTicks : On ? 0 : -1;
    public override void Tick(World w) { if (Left > 0) Left--; }
    public override int Read(World w) => On ? Defs.MaxSignal : 0;
    public override string Config { get => Type == "lever" && On ? "on" : null; set { if (value == "on" && Type == "lever") Left = -1; } }
    public override void Save(EntityData d) { base.Save(d); d.An = Left; }
    public override void Load(EntityData d) { base.Load(d); Left = Math.Clamp(d.An, -1, Defs.ButtonTicks); }
}

// Shows whether a wire next to it has a signal.
public sealed class SignalLamp : Entity { }

// How full the building behind is: a chest, a pipe or tank network, a machine's output, a generator's fuel or an
// accumulator. Sends once that reaches Level percent (0: anything at all).
public sealed class LevelSensor : SignalSource
{
    public int Level = 100;

    // 0..1, or null if there is nothing it can measure behind it.
    public float? Measure(World w) => Fill(w, Back, Pos);

    // How full the building at t is, seen from the tile next to it; null if it holds nothing measurable.
    public static float? Fill(World w, Vector2I t, Vector2I from) => w.At(t) switch
    {
        // With a limit it refuses items long before Cap, so the fullest item counts too.
        Chest c => Math.Min(1, Math.Max(c.Count / (float)Chest.Cap, c.Limit > 0 ? c.Inv.Values.DefaultIfEmpty().Max() / (float)c.Limit : 0)),
        // Pumps creep up on the cap in fractions, so half a unit short counts as full.
        Pipe when w.FluidNetAt(t, from) is { Cap: > 0 } n => n.Amount >= n.Cap - 0.5f ? 1 : n.Amount / n.Cap,
        Furnace f => Math.Min(1, f.OutN / (float)Furnace.Cap),
        Assembler a => a.OutFill,
        Generator g => Math.Max(g.Fuel, g.Cans) / (float)Generator.FuelCap,
        Accumulator ac => ac.Stored >= Defs.AccumulatorKJ - 0.5f ? 1 : ac.Stored / Defs.AccumulatorKJ,
        _ => null,
    };

    public override int Read(World w) => Measure(w) is > 0 and var fill && fill * 100 >= Level - 0.001f ? Defs.MaxSignal : 0;
    public override string Config { get => Level.ToString(); set { if (int.TryParse(value, out var n) && Array.IndexOf(Defs.FillLevels, n) >= 0) Level = n; } }
    public override void Save(EntityData d) { base.Save(d); d.An = Level; }
    public override void Load(EntityData d) { base.Load(d); Level = Array.IndexOf(Defs.FillLevels, d.An) >= 0 ? d.An : 100; }
}

// Watches the central storage: sends while it holds at least Amount of Item. It can stand anywhere.
public sealed class HubSensor : SignalSource
{
    public string Item; // null until picked: sends nothing
    public int Amount = 100;

    public override int Read(World w) => Item != null && w.Storage.GetValueOrDefault(Item) >= Amount ? Defs.MaxSignal : 0;

    public override string Config
    {
        get => $"{Item}|{Amount}";
        set
        {
            if (value?.Split('|') is not [var item, var amount]) return;
            Item = Defs.Items.ContainsKey(item) ? item : null;
            if (int.TryParse(amount, out var n) && Array.IndexOf(Defs.HubAmounts, n) >= 0) Amount = n;
        }
    }

    public override void Save(EntityData d) { base.Save(d); d.A = Config; }
    public override void Load(EntityData d) { base.Load(d); Config = d.A; }
}

// NOT reads the wire behind. The others read both sides:
// AND the weaker, OR the stronger, XOR the one signal if the other side has none. A latch is set from behind and reset from either side (reset wins);
// with neither it keeps what it sends, which every source saves.
public sealed class Gate : SignalSource
{
    public override int Read(World w)
    {
        int back = w.SignalAt(Back, Back - Pos);
        if (Type == "not_gate") return back == 0 ? Defs.MaxSignal : 0;
        Vector2I l = Dirs[(Rot + 1) % 4], r = Dirs[(Rot + 3) % 4];
        int a = w.SignalAt(Pos + l, l), b = w.SignalAt(Pos + r, r);
        if (Type == "latch") return a > 0 || b > 0 ? 0 : back > 0 ? Defs.MaxSignal : Out;
        return Type == "and_gate" ? Math.Min(a, b) : Type == "xor_gate" && a > 0 && b > 0 ? 0 : Math.Max(a, b);
    }
}

// Sends 15 for any signal behind, Delay steps of 2 ticks later (click: 1 to 4). A repeater or comparator
// sending into its side locks it: it keeps what it sends until unlocked.
public sealed class Repeater : SignalSource
{
    public int Delay = 1;
    readonly Queue<int> _line = new(); // oldest first
    int Ticks => 2 * Delay;

    public bool Locked(World w) => new[] { Dirs[(Rot + 1) % 4], Dirs[(Rot + 3) % 4] }
        .Any(d => w.At(Pos + d) is Repeater or Comparator && w.At(Pos + d) is SignalSource { Out: > 0 } s && s.Front == Pos);

    public override int Read(World w)
    {
        if (Locked(w)) { _line.Clear(); return Out; }
        _line.Enqueue(w.SignalAt(Back, Back - Pos) > 0 ? Defs.MaxSignal : 0);
        return _line.Count < Ticks ? Out : _line.Dequeue();
    }

    public void Cycle() { Delay = Delay % 4 + 1; _line.Clear(); }
    public override string Config { get => Delay.ToString(); set { if (int.TryParse(value, out var n) && n is >= 1 and <= 4) Delay = n; } }
    public override void Save(EntityData d) { base.Save(d); d.An = Delay; d.Ints = _line.ToList(); }

    public override void Load(EntityData d)
    {
        base.Load(d);
        Delay = Math.Clamp(d.An, 1, 4);
        _line.Clear();
        if (d.Ints != null) foreach (var v in d.Ints.Take(Ticks - 1)) _line.Enqueue(Math.Clamp(v, 0, Defs.MaxSignal));
    }
}

// Reads the wire behind, or how full the building behind is (empty 0, else 1 to 15), against the stronger side.
// Compare: passes the back on unless a side is stronger. Subtract (click): back minus side.
public sealed class Comparator : SignalSource
{
    public bool Subtract;

    public int Rear(World w) => w.At(Back) is SignalWire or SignalSource ? w.SignalAt(Back, Back - Pos)
        : LevelSensor.Fill(w, Back, Pos) is > 0 and var f ? 1 + (int)(f * (Defs.MaxSignal - 1)) : 0;

    public override int Read(World w)
    {
        Vector2I l = Dirs[(Rot + 1) % 4], r = Dirs[(Rot + 3) % 4];
        int rear = Rear(w), side = Math.Max(w.SignalAt(Pos + l, l), w.SignalAt(Pos + r, r));
        return Subtract ? Math.Max(rear - side, 0) : rear >= side ? rear : 0;
    }

    public override string Config { get => Subtract ? "subtract" : null; set => Subtract = value == "subtract"; }
    public override void Save(EntityData d) { base.Save(d); d.An = Subtract ? 1 : 0; }
    public override void Load(EntityData d) { base.Load(d); Subtract = d.An == 1; }
}

// Sends a 2-tick pulse whenever the building behind changes: placed, removed, turned, starts or stops,
// gets or loses items or fluid, or its signal changes.
public sealed class Observer : SignalSource
{
    int _last, _pulse;
    bool _seen; // the first look only learns what is there

    static int State(World w, Vector2I t, Vector2I from) => w.At(t) is not { } e ? 0 : HashCode.Combine(e.Type, e.Rot, e.Working, e.Config,
        LevelSensor.Fill(w, t, from), e is Belt b ? b.Items.Count : 0, e is SignalSource s ? s.Out : w.SignalAt(t, t - from));

    public override int Read(World w) // called exactly once per tick
    {
        int now = State(w, Back, Pos);
        if (_seen && now != _last) _pulse = 2;
        _last = now; _seen = true;
        if (_pulse == 0) return 0;
        _pulse--;
        return Defs.MaxSignal;
    }
}

// Always 15, into every wire around it, and counts as a signal for whatever reads its tile.
public sealed class SignalBlock : SignalSource
{
    public override int Read(World w) => Defs.MaxSignal;
}

// With a signal from behind or a side it pushes the row of buildings in front 1 tile on (World.StepPistons).
// A sticky one pulls the first of them back when the signal ends.
public sealed class Piston : Entity
{
    public bool Extended;
    public override void Save(EntityData d) => d.An = Extended ? 1 : 0;
    public override void Load(EntityData d) => Extended = d.An == 1;
}

// Stores free power (solar, lightning) that its network does not use, and gives it back before generators burn fuel.
public sealed class Accumulator : Entity
{
    public float Stored; // kJ
    public override void Save(EntityData d) => d.P = Stored;
    public override void Load(EntityData d) => Stored = Mathf.Clamp(d.P, 0, Defs.AccumulatorKJ);
}

// Everything delivered here goes into central storage and counts toward the current milestone.
// Gives Defs.SolarKW to the power network of a pole that reaches it, all the time, with no fuel.
public sealed class Solar : Entity
{
    public override void Tick(World w) => Working = w.NetOf(this) != null;
}

// Now and then lightning strikes it (World.LightningAt), and for Defs.LightningTicks it adds Defs.LightningKW
// to the power network of a pole that reaches it. Lightning never breaks anything.
public sealed class LightningRod : Entity
{
    public int Charge; // ticks of bonus left

    public override void Tick(World w)
    {
        if (Charge > 0) Charge--;
        else if (w.LightningAt(Pos)) { Charge = Defs.LightningTicks; w.Emit("lightning", Pos, Type); }
        Working = Charge > 0;
    }

    public override void Save(EntityData d) => d.N = Charge;
    public override void Load(EntityData d) => Charge = Math.Clamp(d.N, 0, Defs.LightningTicks);
}

// Does the work of the current research (World.Researching); every lab adds one tick of progress per tick.
public sealed class Lab : Entity
{
    public override void Tick(World w) => Working = w.Researching != null;
}

// Whatever reaches a Hub or Outpost goes into the one central storage. With the switch on, it also empties
// the pipes that touch it. The switch starts off, so pipes already next to a Hub keep their fluid.
public abstract class Dropoff : Entity
{
    public bool TakesFluids;
    public override bool CanAccept(World w, string item, Vector2I from) => true;
    public override void Accept(World w, string item, Vector2I from, float overflow = 0) => w.Deliver(item, from);
    public override string Config { get => TakesFluids ? "fluids" : null; set => TakesFluids = value == "fluids"; }
    public override void Save(EntityData d) => d.A = Config;
    public override void Load(EntityData d) => Config = d.A;

    public override void Tick(World w)
    {
        if (!TakesFluids) return;
        for (int x = 0; x < Size; x++)
            for (int y = 0; y < Size; y++)
                foreach (var dir in Dirs)
                {
                    var mine = Pos + new Vector2I(x, y); // an underground pipe only opens to the exact tile it touches
                    if (w.FluidNetAt(mine + dir, mine) is { Fluid: { } f } net && net.Drain(f, int.MaxValue) is > 0 and var n) w.AddStorage(f, n);
                }
    }
}

public sealed class Hub : Dropoff { }

// A small second Hub.
public sealed class Outpost : Dropoff { }

// Takes items from behind and deals them out in turn to the front, right and left, skipping any side that can't take one.
public sealed class Splitter : Entity
{
    public const float Spacing = 0.25f;
    public float Speed => Defs.BeltSpeed[Type];
    // Out: the output an item committed to when it reached the centre (-1 before), so it is drawn going the right way.
    public sealed class Item { public string Id; public float Pos, Prev; public int Out = -1; }
    public readonly List<Item> Lane = new(); // front first
    public int Next; // the output that gets the next item: 0 front, 1 right, 2 left
    // Per output (0 front, 1 right, 2 left): Off turns it off, Item sends only that item there. An output without an item
    // takes everything no other output asks for by name. Items that fit nowhere wait in the splitter.
    public readonly string[] Only = new string[3];
    public readonly bool[] Off = new bool[3];
    static readonly int[] Turn = { 0, 1, 3 };

    bool Allowed(int o, string item)
    {
        if (Off[o]) return false;
        if (Only[o] != null) return Only[o] == item;
        for (int k = 0; k < 3; k++) if (k != o && !Off[k] && Only[k] == item) return false;
        return true;
    }

    // Saved as "front|right|left", each part an item id, empty for any, and a leading "-" for off.
    // A plain item id is the old single filter: that item to the sides, the rest straight on.
    public override string Config
    {
        get => Off.All(x => !x) && Only.All(x => x == null) ? null : string.Join("|", Enumerable.Range(0, 3).Select(o => (Off[o] ? "-" : "") + Only[o]));
        set
        {
            var parts = value == null ? new string[3] : value.Contains('|') ? value.Split('|') : new[] { null, value, value };
            for (int o = 0; o < 3; o++)
            {
                var p = o < parts.Length ? parts[o] : null;
                Off[o] = p != null && p.StartsWith('-');
                p = p?.TrimStart('-');
                Only[o] = p != null && Defs.Items.TryGetValue(p, out var d) && !d.Fluid ? p : null;
            }
        }
    }

    public Vector2I OutTile(int k) => Pos + Dirs[(Rot + Turn[k]) % 4];
    public override bool OutputsTo(Vector2I t) => t != Back && (t - Pos).LengthSquared() == 1;
    public override bool CanAccept(World w, string item, Vector2I from) => from == Back && !w.SwitchedOff(this) && (Lane.Count == 0 || Lane[^1].Pos >= Spacing);
    public override void Halt() { foreach (var it in Lane) it.Prev = it.Pos; }
    public override void Accept(World w, string item, Vector2I from, float overflow = 0)
    {
        float p = Lane.Count == 0 ? overflow : Mathf.Min(overflow, Lane[^1].Pos - Spacing); // never closer than Spacing
        Lane.Add(new Item { Id = item, Pos = p, Prev = p - Speed });
    }

    // Round robin over the outputs that can take the item now; if none can, the next one that exists at all.
    int Pick(World w, string item)
    {
        for (int pass = 0; pass < 2; pass++)
            for (int k = 0; k < 3; k++)
            {
                int o = (Next + k) % 3;
                if (!Allowed(o, item) || w.At(OutTile(o)) is not { } t || pass == 0 && !t.CanAccept(w, item, Pos)) continue;
                Next = (o + 1) % 3;
                return o;
            }
        return -1;
    }

    public override void Tick(World w)
    {
        Working = Lane.Count > 0;
        for (int i = 0; i < Lane.Count; i++)
        {
            var it = Lane[i];
            if (w.BeltPass == 0) it.Prev = it.Pos;
            float limit = i == 0 ? 1f + Speed : Lane[i - 1].Pos - Spacing; // may run over the edge, see below
            it.Pos = Mathf.Max(it.Pos, Mathf.Min(it.Pos + Speed, limit));
            if (it.Out < 0 && it.Pos >= 0.5f) it.Out = Pick(w, it.Id);
        }
        // Hand on everything past the edge, with how far it got, so a fast line keeps its full rate.
        while (Lane.Count > 0 && Lane[0].Pos >= 1f)
        {
            var front = Lane[0];
            var target = front.Out >= 0 ? w.At(OutTile(front.Out)) : null;
            bool ok = target != null && target.CanAccept(w, front.Id, Pos);
            if (!ok) // the chosen output filled up since the item picked it: don't hold up the line, use another
            {
                for (int k = 1; k <= 3 && !ok; k++) // switch only to an output that can take it right now
                {
                    int o = (Math.Max(front.Out, 0) + k) % 3;
                    if (Allowed(o, front.Id) && w.At(OutTile(o)) is { } t && t.CanAccept(w, front.Id, Pos)) { front.Out = o; target = t; ok = true; }
                }
            }
            if (!ok) break;
            target.Accept(w, front.Id, Pos, front.Pos - 1f);
            Lane.RemoveAt(0);
        }
        for (int i = 0; i < Lane.Count; i++) Lane[i].Pos = Mathf.Min(Lane[i].Pos, i == 0 ? 1f : Lane[i - 1].Pos - Spacing);
    }

    public override string Status => Idle > StallTicks && Lane.Count > 0 ? "blocked" : null;
    public override void Contents(List<string> into) { foreach (var it in Lane) into.Add(it.Id); }

    public override void Save(EntityData d)
    {
        d.Items = Lane.Select(i => i.Id).ToList();
        d.Pos = Lane.Select(i => i.Pos).ToList();
        d.Ints = Lane.Select(i => i.Out).ToList();
        d.Bn = Next;
        d.A = Config;
    }

    public override void Load(EntityData d)
    {
        Next = d.Bn % 3;
        Config = d.A;
        if (d.Items != null)
            for (int i = 0; i < d.Items.Count; i++)
                Lane.Add(new Item { Id = d.Items[i], Pos = d.Pos[i], Prev = d.Pos[i], Out = d.Ints != null && i < d.Ints.Count && d.Ints[i] is >= -1 and < 3 ? d.Ints[i] : -1 });
    }
}

// Underground belt. The entrance takes items from behind and carries them under the ground to its exit,
// which drops them in front of itself. Only the entrance holds items: Pos runs 0 (entrance back edge)
// to distance + 1 (exit front edge).
public sealed class Tunnel : Entity
{
    public const float Spacing = 0.25f;
    public float Speed => Defs.BeltSpeed[Type];
    public sealed class Item { public string Id; public float Pos, Prev; }
    public readonly List<Item> Lane = new(); // front first

    public override bool OutputsTo(Vector2I t) => Exit && t == Front;
    public override bool CanAccept(World w, string item, Vector2I from) => !Exit && from == Back && !w.SwitchedOff(this) && (Lane.Count == 0 || Lane[^1].Pos >= Spacing);
    public override void Halt() { foreach (var it in Lane) it.Prev = it.Pos; }
    public override void Accept(World w, string item, Vector2I from, float overflow = 0)
    {
        float p = Lane.Count == 0 ? overflow : Mathf.Min(overflow, Lane[^1].Pos - Spacing); // never closer than Spacing
        Lane.Add(new Item { Id = item, Pos = p, Prev = p - Speed });
    }

    public override void Tick(World w)
    {
        Working = Lane.Count > 0;
        if (Exit || Lane.Count == 0) return;
        var exit = w.Partner(this);
        float end = exit == null ? 0.5f : Length(exit) + 1; // without an exit, items wait at the entrance
        for (int i = 0; i < Lane.Count; i++)
        {
            var it = Lane[i];
            if (w.BeltPass == 0) it.Prev = it.Pos;
            float limit = i == 0 ? end + (exit == null ? 0 : Speed) : Lane[i - 1].Pos - Spacing; // may run over the end, see below
            it.Pos = Mathf.Max(it.Pos, Mathf.Min(it.Pos + Speed, limit));
        }
        // Hand on everything past the end, with how far it got, so a fast line keeps its full rate.
        var next = exit == null || w.SwitchedOff(exit) ? null : w.At(exit.Front); // a stopped exit lets nothing out
        while (Lane.Count > 0 && Lane[0].Pos >= end && next != null && next.CanAccept(w, Lane[0].Id, exit.Pos))
        {
            next.Accept(w, Lane[0].Id, exit.Pos, Lane[0].Pos - end);
            Lane.RemoveAt(0);
        }
        for (int i = 0; i < Lane.Count; i++) Lane[i].Pos = Mathf.Min(Lane[i].Pos, i == 0 ? end : Lane[i - 1].Pos - Spacing);
    }

    public int Length(Entity exit) => Mathf.Abs(exit.Pos.X - Pos.X) + Mathf.Abs(exit.Pos.Y - Pos.Y);
    public override void Contents(List<string> into) { foreach (var it in Lane) into.Add(it.Id); }

    public override void Save(EntityData d)
    {
        d.Items = Lane.Select(i => i.Id).ToList();
        d.Pos = Lane.Select(i => i.Pos).ToList();
    }

    public override void Load(EntityData d)
    {
        if (d.Items != null) for (int i = 0; i < d.Items.Count; i++) Lane.Add(new Item { Id = d.Items[i], Pos = d.Pos[i], Prev = d.Pos[i] });
    }
}

// Plain pipes, tanks (a pipe that holds Defs.TankCap) and underground pipes. Connected pipes share one World.FluidNet; Fluid and Amount are this
// tile's share of it, written back by World.SpreadFluids before a save or a network rebuild.
public sealed class Pipe : Entity
{
    public string Fluid;
    public float Amount;

    // Plain pipes join on all four sides; an underground pipe only on its open end (and to its partner).
    public bool Opens(Vector2I t) => Type != "pipe_tunnel" || t == (Exit ? Front : Back);
    public override void Save(EntityData d) { d.A = Fluid; d.P = Amount; }
    public override void Load(EntityData d) { Fluid = Defs.IsFluid(d.A) ? d.A : null; Amount = Fluid == null ? 0 : d.P; }
}

// Pumps water from the ground into the pipe in front of it. Works on any tile.
public sealed class Pump : Entity
{
    public override void Tick(World w) =>
        Working = (w.FluidNetAt(Front, Pos)?.Fill("water", w.PumpRate * w.SpeedOf(this)) ?? 0) > 0;

    public override string Status => Idle > StallTicks ? "blocked" : null;
}

// An assembler for fluids: its fluid ingredient comes from the pipe behind it, item ingredients from inserters.
// A fluid product goes into the pipe in front; an item product waits for an inserter.
public sealed class Refinery : Assembler
{
    protected override int OutCap => Recipe is { } r && Defs.IsFluid(r.Out) ? 100 : 10;

    public override void Tick(World w)
    {
        if (Recipe is { } r)
            foreach (var (i, n) in r.In)
                if (Defs.IsFluid(i) && n * 2 - Inv.GetValueOrDefault(i) is > 0 and var want && w.FluidNetAt(Back, Pos) is { } src)
                    AddInv(Inv, i, src.Drain(i, want));
        base.Tick(w);
        if (Recipe is { } o && Defs.IsFluid(o.Out) && OutN > 0 && w.FluidNetAt(Front, Pos) is { } dst)
            OutN -= (int)dst.Fill(o.Out, Mathf.Min(OutN, Mathf.Floor(dst.Room(o.Out))));
    }

    public override string TakeAny(Func<string, bool> ok) => Recipe is { } r && Defs.IsFluid(r.Out) ? null : base.TakeAny(ok);

    // Fluids are not refunded: there is nowhere to put them.
    public override void Contents(List<string> into)
    {
        base.Contents(into);
        into.RemoveAll(Defs.IsFluid);
    }
}

// Sandbox: makes the chosen item out of nothing, as fast as the tile in front takes it.
public sealed class ItemSource : Entity
{
    public string Item;
    public override string Config { get => Item; set => Item = Defs.Items.TryGetValue(value ?? "", out var d) && !d.Fluid ? value : null; }

    public override void Tick(World w)
    {
        Working = Item != null && w.At(Front) is { } t && t.CanAccept(w, Item, Pos);
        if (Working) w.At(Front).Accept(w, Item, Pos);
    }

    public override string Status => Item == null ? "norecipe" : null;
    public override void Save(EntityData d) => d.A = Item;
    public override void Load(EntityData d) => Config = d.A;
}

// Sandbox: swallows every item handed to it.
public sealed class ItemVoid : Entity
{
    public long Eaten;
    public override bool CanAccept(World w, string item, Vector2I from) => true;
    public override void Accept(World w, string item, Vector2I from, float overflow = 0) => Eaten++;
}

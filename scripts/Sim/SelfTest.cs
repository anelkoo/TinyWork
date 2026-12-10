using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace TinyWorks.Sim;

// Run with: godot --headless --path . -- --selftest   (exit code 0 = all passed)
public static class SelfTest
{
    static int _fails;

    public static int Run()
    {
        _fails = 0;
        Test("belts keep spacing and back up", BeltsBackUp);
        Test("miner -> furnace -> hub conserves items", Chain);
        Test("removal refunds costs and contents", Refunds);
        Test("save/load continues identically", RoundTrip);
        Test("assembler turns plates into gears without loss", AssemblerChain);
        Test("chest passes items through, filter blocks others", ChestAndFilter);
        Test("crossing lets two lines pass without mixing", CrossingLines);
        Test("power doubles speed, burns coal, never slows below normal", PowerBonus);
        Test("too little power gives part of the bonus", PowerShortage);
        Test("poles out of range form separate networks", PowerNetworks);
        Test("milestone unlocks after exact deliveries", Milestones);
        Test("auto-sell keeps the reserve and pays the price", AutoSell);
        Test("speed upgrade makes miners faster", SpeedUpgrade);
        Test("touching miners share their outputs", MinerGroups);
        Test("an outpost delivers into the same storage as the Hub", OutpostDelivers);
        Test("a Hub or Outpost empties pipes into storage only when switched on, and loses nothing", FluidIntake);
        Test("fluids sell and gamble in full hundreds", FluidSelling);
        Test("every tier can be built with earlier unlocks", Producible);
        Test("underground belt carries items past buildings without loss", Tunnels);
        Test("splitter deals items out evenly and skips missing sides", Splitting);
        Test("fluid survives network rebuilds and saves", FluidConserved);
        Test("joining two fluids keeps the larger one", FluidMixing);
        Test("pump -> refinery -> plastic, sparkgas powers a generator", RefineryChain);
        Test("a splitter output can be switched off or locked to one item; full outputs are skipped", SplitterOutputs);
        Test("a full splitter output that drains slowly doesn't stall the other outputs", SplitterNoStall);
        Test("a splitter filter sends one item to the sides; a chest limit caps each item; both survive a save", SorterAndLimit);
        Test("a tank adds room to its pipe network and keeps its fluid through a save", TankRoom);
        Test("an accumulator charges from spare solar, then powers machines on its own", Accumulators);
        Test("a supply box hands its item out of storage down to the reserve, and keeps its pick through a save", SupplyBoxes);
        Test("copper melts and alloys with tin into bronze; steam and fuel power a generator", AlloysAndFuels);
        Test("items glide over belt edges without pausing", GlideAcrossEdges);
        Test("coin rush doubles sales, then wears off", CoinRush);
        Test("potions stack up to the cap and cost more later in the game", PotionPrices);
        Test("strongest potion runs first, weaker ones wait, never multiplied", PotionOrder);
        Test("potions from v0.0.3 saves still load", LegacyPotions);
        Test("better deals and bigger generators upgrades work", NewUpgrades);
        Test("slot machine pays back about 95.2%, rounds down and counts as no earnings", Slots);
        Test("item gamble: chance from sell prices, stake gone, win goes to storage only", ItemGamble);
        Test("recently used keeps the last 5, newest first, once each, and survives a save", RecentlyUsed);
        Test("research needs a lab, costs storage, unlocks a recipe and survives a save", ResearchWorks);
        Test("big poles wire far, but only to each other", BigPoles);
        Test("drawing across a line makes a crossing; splitter commits and never jams", CrossAndSplit);
        Test("side-loaded items glide in from the side edge", SideGlide);
        Test("older saves still load and run", LegacySaves);
        Test("undo and redo give back exactly what they took", UndoRedo);
        Test("a turned copy of an underground pair stays paired", PasteTurned);
        Test("item source feeds an item void without loss; locked outside sandbox", SourceVoid);
        Test("production counters match what miners made and the session lands in the save", StatsAndPause);
        Test("solar powers machines without fuel and is used before coal", SolarPower);
        Test("long wires let poles link further", LongWires);
        Test("every metal makes screws, nails and rods; they survive a save", MetalParts);
        Test("own music folder lists only music files, in name order", MusicFolder);
        Test("animation settings pick the right frames and survive a restart", AnimationLevels);
        Test("every belt, splitter and underground tier at full load keeps spacing and loses nothing", CarriersAtFullLoad);
        Test("Belt Rush x10 moves ten times as much and loses nothing", BeltRush);
        Test("items sort into their list groups", ItemGroups);
        Test("lightning hits only rods, powers their network for a while, then stops", LightningRods);
        Test("new ores never move old ore tiles; each has a starter patch near the Hub", OreLayout);
        Test("Mk2 and Mk3 machines work two and three times as fast", MachineTiers);
        Test("a better tier goes straight onto the old one, refunds it, keeps the recipe; undo swaps back", UpgradeInPlace);
        Test("upgrade everything: best unlocked tier, one price, one undo; too little material changes nothing", UpgradeEverything);
        Test("signal gates follow their truth tables, one tick per step", SignalGates);
        Test("an inserter stops only when wired without a signal; a signal loop stays stable and survives a save", SignalSwitch);
        Test("a lever stays, a button lasts one second; both reach a lamp and survive a save", Switches);
        Test("a signal drops 1 per wire, a repeater restores it, a wire crossing keeps its two lines apart", SignalDecay);
        Test("repeater delay and lock, comparator compare and subtract, observer pulses, signal block", SignalParts);
        Test("a piston pushes a row with its contents, up to 12; a sticky one pulls the first back", Pistons);
        Test("a wire without a signal stops belts, splitters, tunnels, miners, machines and pumps, losing nothing", SwitchOffMachines);
        Test("a delay passes a pulse on one second later, same length, also through a save", Delays);
        Test("a latch is set from behind, reset from a side, and keeps its state through a save", Latches);
        Test("a fill sensor sends from its level on, for chests, tanks, machines, generators and accumulators; the level survives copy and save", FillSensor);
        Test("a Hub sensor sends while storage holds enough of its item; the setting survives copy and save", HubSensorWorks);
        Test("a broken save file falls back to its backup; each save keeps the one before", SaveBackup);
        GD.Print(_fails == 0 ? "SELFTEST PASS" : $"SELFTEST FAIL ({_fails})");
        return _fails;
    }

    static void Test(string name, Action body)
    {
        try { body(); GD.Print($"  ok   {name}"); }
        catch (Exception e) { _fails++; GD.Print($"  FAIL {name}: {e.Message}"); }
    }

    static void Check(bool ok, string msg) { if (!ok) throw new Exception(msg); }

    static void SaveBackup()
    {
        var root = Persist.Root;
        Persist.Root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "tinyworks-selftest-" + Guid.NewGuid().ToString("N"));
        try
        {
            var w = World.New("bak", "normal", true, 1);
            Persist.SaveSlot("s", w.ToSave());
            w.Coins = 42;
            Persist.SaveSlot("s", w.ToSave()); // the first save is now the .bak
            Check(Persist.LoadSlot("s").Coins == 42 && !Persist.LoadedBackup, "the newest save should load");
            var file = System.IO.Path.Combine(Persist.Root, "saves", "s.json");
            System.IO.File.WriteAllBytes(file, new byte[4096]); // what a power cut can leave: all zero bytes
            var back = Persist.LoadSlot("s");
            Check(Persist.LoadedBackup && back.Coins != 42 && back.Name == "bak", "a broken save should load its backup");
            Check(Persist.ListSlots().Exists(x => x.Slot == "s" && x.Data.Name == "bak"), "the save list should show the backup, not 'unreadable'");
        }
        finally
        {
            try { System.IO.Directory.Delete(Persist.Root, true); } catch { }
            Persist.Root = root;
        }
    }

    static World Sandbox()
    {
        var w = new World(1) { Mode = "sandbox" };
        w.ForcedOre[new Vector2I(-99, -99)] = null; // non-empty => ore comes only from ForcedOre
        return w;
    }

    static void Belts(World w, int rot, params (int x, int y)[] tiles) { foreach (var (x, y) in tiles) w.Place("belt", new(x, y), rot); }

    static void CheckSpacing(World w)
    {
        foreach (var b in w.Entities.OfType<Belt>())
        {
            for (int i = 1; i < b.Items.Count; i++)
                Check(b.Items[i - 1].Pos - b.Items[i].Pos >= Belt.Spacing - 1e-4f, $"items too close on belt {b.Pos} at tick {w.Tick}");
            if (b.Items.Count > 0 && w.At(b.Front) is Belt nb && nb.InputFrom(w) == b.Pos && nb.Items.Count > 0)
                Check(1 - b.Items[0].Pos + nb.Items[^1].Pos >= Belt.Spacing - 1e-4f, $"items too close across {b.Pos}->{nb.Pos} at tick {w.Tick}");
        }
    }

    static int OnBelts(World w) => w.Entities.OfType<Belt>().Sum(b => b.Items.Count);

    static void BeltsBackUp()
    {
        var w = Sandbox();
        w.ForcedOre[new(0, 0)] = "iron_ore";
        w.ForcedOre[new(6, 1)] = "iron_ore";
        w.Place("miner", new(0, 0), 0);
        w.Place("miner", new(6, 1), 2); // side-loads onto (5,1)
        // Mixed tiers: express feeds fast feeds basic, so a quick belt runs into a slow one.
        foreach (var (x, y) in new[] { (1, 0), (2, 0) }) w.Place("express_belt", new(x, y), 0);
        foreach (var (x, y) in new[] { (3, 0), (4, 0) }) w.Place("fast_belt", new(x, y), 0);
        Belts(w, 1, (5, 0), (5, 1), (5, 2));
        Belts(w, 2, (5, 3), (4, 3), (3, 3)); // dead end, nothing in front
        for (int i = 0; i < 6000; i++) { w.Step(); CheckSpacing(w); }
        int full = OnBelts(w);
        for (int i = 0; i < 200; i++) { w.Step(); CheckSpacing(w); }
        Check(OnBelts(w) == full, $"belt count changed after backing up: {full} -> {OnBelts(w)}");
        Check(full >= 36, $"expected about 40 items backed up on 10 belts, got {full}");
        long produced = w.Entities.OfType<Miner>().Sum(m => m.Produced);
        long held = w.Entities.OfType<Miner>().Count(m => m.Buffer != null);
        Check(produced == full + held, $"items lost: produced {produced}, on belts {full}, in miners {held}");
    }

    static World ChainWorld()
    {
        var w = Sandbox();
        w.ForcedOre[new(0, 0)] = "iron_ore";
        w.Place("hub", new(10, -1), 0, force: true);
        w.Place("miner", new(0, 0), 0);
        Belts(w, 0, (1, 0), (2, 0), (3, 0));
        w.Place("inserter", new(4, 0), 0);
        w.Place("furnace", new(5, 0), 0);
        w.Place("inserter", new(6, 0), 0);
        Belts(w, 0, (7, 0), (8, 0), (9, 0));
        return w;
    }

    static long InTransit(World w)
    {
        var all = new List<string>();
        foreach (var e in w.Entities) e.Contents(all);
        return all.Count;
    }

    static void Chain()
    {
        var w = ChainWorld();
        for (int i = 0; i < 3000; i++) { w.Step(); CheckSpacing(w); }
        long produced = w.Entities.OfType<Miner>().Sum(m => m.Produced);
        long delivered = w.Storage.GetValueOrDefault("iron_plate");
        Check(delivered > 20, $"only {delivered} plates reached the hub");
        Check(produced == delivered + InTransit(w), $"items lost: produced {produced}, delivered {delivered}, in transit {InTransit(w)}");
    }

    static void Refunds()
    {
        var w = World.New("t", "normal", false, 1);
        w.ForcedOre[new(8, 0)] = "iron_ore";
        w.AddStorage("iron_plate", 100);
        long plates = w.Storage["iron_plate"], stone = w.Storage["stone"];
        Check(w.Place("miner", new(8, 0), 0) != null, "miner not placed");
        Belts(w, 0, (9, 0), (10, 0), (11, 0));
        Check(w.Storage["iron_plate"] == plates - 13, "costs not deducted");
        Check(w.Place("furnace", new(20, 20), 0) != null && w.Storage["stone"] == stone - 8, "furnace cost not deducted");
        for (int i = 0; i < 600; i++) w.Step();
        long produced = w.Entities.OfType<Miner>().Sum(m => m.Produced);
        foreach (var e in w.Entities.ToList()) w.Remove(e.Pos);
        Check(w.Entities.Count == 1, "hub should stay");
        Check(w.Storage["iron_plate"] == plates && w.Storage["stone"] == stone, "costs not refunded");
        Check(w.Storage.GetValueOrDefault("iron_ore") == produced, $"contents lost: produced {produced}, refunded {w.Storage.GetValueOrDefault("iron_ore")}");
        Check(w.Place("miner", new(30, 30), 0) == null, "miner placed off ore");
    }

    static void RoundTrip()
    {
        foreach (var make in new Func<World>[] { ChainWorld, AssemblerWorld, EconomyWorld, FluidWorld, TunnelWorld, LightningWorld })
        {
            var a = make();
            for (int i = 0; i < 1000; i++) a.Step();
            var b = World.FromSave(Persist.Deserialize(Persist.Serialize(a.ToSave())));
            foreach (var kv in a.ForcedOre) b.ForcedOre[kv.Key] = kv.Value;
            for (int i = 0; i < 1000; i++) { a.Step(); b.Step(); }
            var sa = a.ToSave(); var sb = b.ToSave();
            sa.SavedAt = sb.SavedAt = null;
            sa.LastSession = sb.LastSession = null; // session stats restart on load by design
            Check(Persist.Serialize(sa) == Persist.Serialize(sb), $"loaded world diverged from the original ({make.Method.Name})");
        }
    }

    static World AssemblerWorld()
    {
        var w = Sandbox();
        w.Place("hub", new(10, -1), 0, force: true);
        var chest = (Chest)w.Place("chest", new(0, 0), 0);
        chest.Inv["iron_plate"] = 100;
        w.Place("inserter", new(1, 0), 0);
        w.SetRecipe((Assembler)w.Place("assembler", new(2, 0), 0), "gear");
        w.Place("inserter", new(3, 0), 0);
        Belts(w, 0, (4, 0), (5, 0), (6, 0), (7, 0), (8, 0), (9, 0));
        return w;
    }

    // Normal mode with coins, auto-sell, a finished milestone and an upgrade, for the save round trip.
    static World EconomyWorld()
    {
        var w = World.New("t", "normal", false, 1);
        w.ForcedOre[new(8, 0)] = "iron_ore";
        w.AddStorage("iron_plate", 500);
        w.AddStorage("copper_plate", 50);
        w.MilestoneIndex = 1;
        w.Delivered["gear"] = 3;
        w.Coins = 77;
        w.AutoSell.Add("iron_ore");
        w.Reserve["iron_ore"] = 5;
        w.Upgrades["machine_speed"] = 2;
        w.Place("miner", new(8, 0), 0);
        Belts(w, 0, (9, 0), (10, 0));
        var ins = (Inserter)w.Place("inserter", new(11, 0), 0);
        ins.Filter = "iron_ore";
        w.Place("chest", new(12, 0), 0);
        w.SetRecipe((Assembler)w.Place("assembler", new(14, 0), 0), "copper_wire");
        // a crossing mid-line, so its lanes go through the save round trip too
        w.ForcedOre[new(8, 3)] = "iron_ore";
        w.Place("miner", new(8, 3), 0);
        Belts(w, 0, (9, 3));
        w.Place("crossing", new(10, 3), 0);
        Belts(w, 0, (11, 3));
        // and a powered pair, so generator fuel/energy is part of the round trip
        w.Place("pole", new(9, 1), 0);
        ((Generator)w.Place("generator", new(10, 1), 0)).Fuel = 5;
        // a potion that runs out halfway through the round trip
        Check(w.BuyPotion("rock_crusher", 5f, 1), "potion purchase in the economy world");
        w.Upgrades["sell_price"] = 1;
        return w;
    }

    static void AssemblerChain()
    {
        var w = AssemblerWorld();
        for (int i = 0; i < 3000; i++) w.Step();
        var all = new List<string>();
        foreach (var e in w.Entities) e.Contents(all);
        long plates = all.Count(i => i == "iron_plate");
        long gears = all.Count(i => i == "gear") + w.Storage.GetValueOrDefault("gear");
        Check(w.Storage.GetValueOrDefault("gear") >= 40, $"only {w.Storage.GetValueOrDefault("gear")} gears delivered");
        Check(plates + gears * 2 == 100, $"plates lost: {plates} plates + {gears} gears x2 != 100");
    }

    static void MetalParts()
    {
        foreach (var m in new[] { "iron", "copper", "steel" })
            foreach (var p in Defs.Parts)
                Check(Defs.RecipeById($"{m}_{p.Id}") is { Machine: "assembler" } r && r.In[0].Item == m + "_plate" && r.OutCount == p.PerPlate && Defs.Items[r.Out].Price > 0, $"{m}_{p.Id} is missing or wrong");
        Check(Defs.RecipeById("lightning_rod") is { } lr && lr.In.Any(x => x.Item == "copper_rod") && Defs.Items["lightning_rod"].Price > 0, "lightning rod is missing");
        var w = AssemblerWorld();
        w.SetRecipe(w.Entities.OfType<Assembler>().First(), "iron_screw");
        for (int i = 0; i < 3000; i++) w.Step();
        var all = new List<string>();
        foreach (var e in w.Entities) e.Contents(all);
        long plates = all.Count(i => i == "iron_plate"), screws = all.Count(i => i == "iron_screw") + w.Storage.GetValueOrDefault("iron_screw");
        Check(w.Storage.GetValueOrDefault("iron_screw") >= 40, $"only {w.Storage.GetValueOrDefault("iron_screw")} screws delivered");
        Check(plates * 4 + screws == 400, $"plates lost: {plates} plates x4 + {screws} screws != 400");
        var b = World.FromSave(Persist.Deserialize(Persist.Serialize(w.ToSave())));
        Check(b.Storage.GetValueOrDefault("iron_screw") == w.Storage["iron_screw"] && b.Entities.OfType<Assembler>().First().RecipeId == "iron_screw", "screws or the recipe got lost in the save");
    }

    // A 30-tile line backs up full from item sources, then a void opens at its end: the backed-up queue drains
    // at exactly what the line can carry. mid: a splitter (x 28) or an underground pair (x 25 and 28) near the end.
    // Returns items per second at the void.
    static float FullLoad(string belt, string mid, float rush = 1)
    {
        var w = Sandbox();
        if (rush > 1) { w.Coins = 1_000_000_000; Check(w.BuyPotion("belt_rush", rush, 60), "buying Belt Rush"); }
        var src = new List<ItemSource> { (ItemSource)w.Place("source", new(0, 0), 0, config: "gear") };
        foreach (int x in new[] { 1, 2, 3, 4, 5 }) src.Add((ItemSource)w.Place("source", new(x, 1), 3, config: "gear"));
        bool split = mid != null && Defs.BaseOf(mid) is "splitter" or "crossing";
        for (int x = 1; x <= 30; x++)
            if (mid == null || (split ? x != 28 : x is < 25 or > 28)) w.Place(belt, new(x, 0), 0);
        if (split) w.Place(mid, new(28, 0), 0);
        else if (mid != null) { w.Place(mid, new(25, 0), 0); w.Place(mid, new(28, 0), 0); }
        long made = 0;
        void Run(int ticks) { for (int t = 0; t < ticks; t++) { w.Step(); CheckSpacing(w); made += src.Count(s => s.Working); } }
        Run(2000);
        var sink = (ItemVoid)w.Place("void", new(31, 0), 0);
        int window = rush > 1 ? 10 : 40; // a rushed line drains the backed-up queue faster than the sources refill it
        Run(window / 4);
        long before = sink.Eaten;
        Run(window);
        float rate = (sink.Eaten - before) * World.TicksPerSecond / (float)window;
        Run(300);
        var all = new List<string>();
        foreach (var e in w.Entities) e.Contents(all);
        Check(made == sink.Eaten + all.Count, $"{belt}/{mid}: made {made}, eaten {sink.Eaten}, in transit {all.Count}");
        return rate;
    }

    // A pole with ten rods around it: lightning strikes one about every 9 s.
    static World LightningWorld()
    {
        var w = Sandbox();
        w.Place("pole", new(0, 0), 0);
        for (int x = -2; x <= 2; x++) { w.Place("lightning_rod", new(x, -2), 0); w.Place("lightning_rod", new(x, 2), 0); }
        w.Place("chest", new(2, 0), 0); // something that isn't a rod, in reach
        return w;
    }

    static void LightningRods()
    {
        var w = LightningWorld();
        var rods = w.Entities.OfType<LightningRod>().ToList();
        var net = w.NetOf(rods[0]);
        Check(net != null && net.Rods.Count == rods.Count, "every rod should join the pole's network");
        var struck = new Dictionary<LightningRod, long>();
        int strikes = 0, charged = 0;
        for (int t = 0; t < 6000; t++)
        {
            w.Step();
            // Power is worked out at the start of a tick, from the charges the tick before.
            Check(net.Capacity == charged * Defs.LightningKW, $"capacity {net.Capacity} with {charged} charged rods");
            while (w.Events.TryDequeue(out var e))
                if (e.Kind == "lightning")
                {
                    strikes++;
                    if (w.At(e.Tile) is LightningRod r) struck[r] = w.Tick;
                    else Check(false, $"lightning hit {e.Tile}, which is no rod");
                }
            foreach (var (r, at) in struck)
                if (w.Tick == at + Defs.LightningTicks) Check(r.Charge == 0, $"the bonus should end {Defs.LightningTicks} ticks after the strike");
            charged = rods.Count(r => r.Charge > 0);
        }
        Check(strikes >= 15, $"ten rods over 5 minutes should see plenty of lightning (got {strikes})");
    }

    static void OreLayout()
    {
        string[] old = { "iron_ore", "copper_ore", "stone", "coal" };
        foreach (int seed in new[] { 1, 42, 4242, 99991 })
        {
            var w = new World(seed);
            var noise = new FastNoiseLite[old.Length];
            for (int i = 0; i < old.Length; i++) noise[i] = new FastNoiseLite { Seed = seed + i * 101, Frequency = 0.035f, NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth };
            string Before(Vector2I t) // OreAt as it was with four ores
            {
                float d = ((Vector2)t).Length();
                if (d < 6) return null;
                for (int i = 0; i < old.Length; i++)
                {
                    float a = Mathf.Tau * (i + 0.5f) / old.Length + seed % 7;
                    var c = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 13f;
                    if ((t - c).Length() < 4.2f + 1.3f * noise[i].GetNoise2D(t.X * 3, t.Y * 3)) return old[i];
                }
                if (d < 22) return null;
                for (int i = 0; i < old.Length; i++) if (noise[i].GetNoise2D(t.X, t.Y) > 0.5f) return old[i];
                return null;
            }
            var near = new HashSet<string>();
            int moved = 0;
            for (int x = -80; x <= 80; x++)
                for (int y = -80; y <= 80; y++)
                {
                    var t = new Vector2I(x, y);
                    string was = Before(t), now = w.OreAt(t);
                    if (was != null && now != was || was == null && Array.IndexOf(old, now) >= 0) moved++;
                    if (now != null && ((Vector2)t).Length() < 26) near.Add(now);
                }
            Check(moved == 0, $"seed {seed}: {moved} tiles changed their old ore");
            var missing = Defs.Ores.Where(o => !near.Contains(o)).ToList();
            Check(missing.Count == 0, $"seed {seed}: no starter patch for {string.Join(", ", missing)}");
        }
    }

    static void ItemGroups()
    {
        foreach (var (id, group) in new[] { ("coal", "Ores"), ("brick", "Plates"), ("steel_plate", "Plates"), ("copper_nail", "Metal parts"), ("steel_rod", "Metal parts"),
                                            ("lightning_rod", "Products"), ("gear", "Intermediates"), ("solar_panel", "Intermediates"), ("sky_beacon", "Products"), ("water", "Fluids"),
                                            ("bronze_plate", "Plates"), ("zinc_rod", "Metal parts"), ("explosive", "Products"), ("concrete", "Intermediates"), ("steam", "Fluids") })
            Check(Defs.GroupOf(id) == group, $"{id} is in {Defs.GroupOf(id)}, expected {group}");
    }

    static void BeltRush()
    {
        float plain = FullLoad("belt", null);
        foreach (var mid in new string[] { null, "tunnel", "crossing" })
        {
            float rushed = FullLoad("belt", mid, 10);
            GD.Print($"         belt{(mid != null ? " + " + mid : "")} x10: {rushed:0.#} items/s (plain {plain:0.#})");
            Check(rushed >= plain * 9, $"Belt Rush x10 on belt/{mid} carries {rushed:0.#} items/s, plain {plain:0.#}");
        }
    }

    static void CarriersAtFullLoad()
    {
        float last = 0;
        foreach (var belt in Defs.BeltTiers)
        {
            float rate = FullLoad(belt, null), cap = Defs.BeltSpeed[belt] * 80;
            GD.Print($"         {belt}: {rate:0.#} items/s (rated {cap:0})");
            Check(rate > last && rate >= cap * 0.9f, $"{belt} carries {rate:0.#} items/s, rated {cap:0}");
            last = rate;
        }
        float crossing = FullLoad("ultra_belt", "crossing");
        Check(crossing >= 36, $"a crossing in an ultra belt line carries only {crossing} items/s");
        foreach (var family in new[] { Defs.TiersOf("splitter"), Defs.TiersOf("tunnel") })
        {
            last = 0;
            foreach (var mid in family)
            {
                float rate = FullLoad("ultra_belt", mid), cap = Defs.BeltSpeed[mid] * 80;
                GD.Print($"         {mid}: {rate:0.#} items/s (rated {cap:0})");
                Check(rate > last && rate >= cap * 0.9f, $"{mid} carries {rate:0.#} items/s, rated {cap:0}");
                last = rate;
            }
        }
    }

    static void MachineTiers()
    {
        foreach (var family in new[] { Defs.TiersOf("miner"), Defs.TiersOf("furnace") })
        {
            var made = new List<long>();
            foreach (var type in family)
            {
                var w = Sandbox();
                w.ForcedOre[new(0, 0)] = "iron_ore";
                if (type.StartsWith("miner")) w.Place(type, new(0, 0), 0);
                else { var c = (Chest)w.Place("chest", new(0, 0), 0); c.Inv["iron_ore"] = 200; w.Place("inserter_mk3", new(1, 0), 0); w.Place(type, new(2, 0), 0); w.Place("inserter_mk3", new(3, 0), 0); }
                var sink = (ItemVoid)w.Place("void", type.StartsWith("miner") ? new(1, 0) : new(4, 0), 0);
                for (int t = 0; t < 1200; t++) w.Step();
                made.Add(sink.Eaten);
            }
            Check(Math.Abs(made[1] - made[0] * 2) <= 2 && Math.Abs(made[2] - made[0] * (family[0] == "miner" ? 4 : 3)) <= 4, $"{family[0]} tiers made {string.Join(", ", made)}");
        }
        Check(Defs.PowerOf("assembler_mk3") == Defs.PowerUse["assembler"] * 3, "Mk3 should draw three times the power");
    }

    static void UpgradeInPlace()
    {
        var w = World.New("t", "normal", false, 1);
        w.MilestoneIndex = Defs.Milestones.Length;
        foreach (var item in new[] { "iron_plate", "copper_plate", "steel_plate", "gear", "circuit", "steel_screw", "steel_rod", "iron_rod" }) w.AddStorage(item, 500);
        var asm = w.Place("assembler", new(10, 10), 0, config: "gear");
        long steel = w.Storage["steel_plate"], iron = w.Storage["iron_plate"];
        w.BeginAction();
        var mk2 = w.Replace("assembler_mk2", new(10, 10), 0);
        w.EndAction();
        Check(mk2 is Assembler { Type: "assembler_mk2", RecipeId: "gear" } && w.At(new(10, 10)) == mk2, "the assembler should become an Mk2 with its recipe");
        Check(w.Storage["steel_plate"] == steel - 4 && w.Storage["iron_plate"] == iron + 10, "the Mk2 is paid and the old assembler refunded");
        Check(w.Undo() == 0 && w.At(new(10, 10)) is Assembler { Type: "assembler", RecipeId: "gear" } && w.Storage["iron_plate"] == iron, "undo brings the old assembler back");
        Check(!w.CanReplace("miner_mk2", new(10, 10)) && !w.CanReplace("assembler", new(10, 10)), "only another tier of the same building can replace it");
        w.Place("tunnel", new(10, 12), 0);
        w.Place("tunnel", new(13, 12), 0);
        Check(w.Replace("fast_tunnel", new(13, 12), 0) != null, "replacing the exit of an underground pair");
        var a = w.At(new(10, 12)); var b = w.At(new(13, 12));
        Check(a.Type == "fast_tunnel" && b.Type == "fast_tunnel" && !a.Exit && b.Exit && w.Partner(a) == b, "both ends become fast and stay paired");
    }

    static void UpgradeEverything()
    {
        // The bulk run takes everything down first, so a bigger tier could find its tile taken.
        Check(Defs.TierFamilies.All(f => f.Select(t => Defs.Buildings[t].Size).Distinct().Count() == 1), "every tier of a family has the same size");
        var w = World.New("t", "normal", false, 1);
        w.MilestoneIndex = Defs.Milestones.Length;
        var cost = Defs.Buildings.Values.SelectMany(b => b.Cost).Select(c => c.Item).Distinct().ToList();
        foreach (var item in cost) w.AddStorage(item, 1000);
        w.Place("belt", new(10, 10), 1);
        w.Place("fast_belt", new(11, 10), 2);
        w.Place("ultra_belt", new(12, 10), 3);
        w.Place("assembler", new(10, 14), 0, config: "gear");
        // Two pairs in one line, the second entrance within range of the first: both must stay what they are.
        foreach (int x in new[] { 10, 13, 15, 18 }) w.Place("tunnel", new(x, 16), 0);
        string Layout() => string.Join(" ", w.Entities.Where(e => e is not Hub).Select(e => $"{e.Type}@{e.Pos}:{e.Rot}:{e.Config}:{e.Exit}").OrderBy(x => x, StringComparer.Ordinal));
        Dictionary<string, long> Stock() => cost.ToDictionary(i => i, i => w.Storage.GetValueOrDefault(i));
        bool Paid(Dictionary<string, long> was, World.UpgradePlan p) => cost.All(i => w.Storage.GetValueOrDefault(i) == was[i] - p.Net.GetValueOrDefault(i));
        var before = Layout();
        var stock = Stock();

        // Too little: nothing changes and the plan says what the whole run needs.
        var belts = w.PlanUpgrade(true);
        Check(belts.Targets.Count == 2 && belts.Net["motor"] == 2, "two belts are below ultra, one motor each");
        w.Storage["motor"] = 1;
        Check(!w.CanAfford(belts) && !w.Upgrade(belts) && Layout() == before && w.Storage["motor"] == 1, "one motor short: nothing may change");
        w.Storage["motor"] = stock["motor"];

        Check(w.Upgrade(belts), "belts should upgrade");
        Check(w.At(new(10, 10)) is Belt { Type: "ultra_belt", Rot: 1 } && w.At(new(11, 10)) is Belt { Type: "ultra_belt", Rot: 2 }, "belts become ultra and keep their direction");
        Check(w.At(new(10, 14)).Type == "assembler" && w.At(new(10, 16)).Type == "tunnel" && Paid(stock, belts), "belts only: nothing else changes and the plan is what was paid");
        Check(w.PlanUpgrade(true).Targets.Count == 0, "no belt is left to upgrade");
        Check(w.Undo() == 0 && Layout() == before && cost.All(i => w.Storage[i] == stock[i]), "one undo takes the whole run back");

        var all = w.PlanUpgrade(false);
        Check(w.Upgrade(all) && Paid(stock, all), "everything should upgrade for the planned price");
        Check(w.At(new(10, 14)) is Assembler { Type: "assembler_mk3", RecipeId: "gear" }, "the assembler becomes Mk3 with its recipe");
        bool Pair(int a, int b) => w.At(new(a, 16)) is { Type: "hyper_tunnel", Exit: false } x && w.At(new(b, 16)) is { Type: "hyper_tunnel", Exit: true } y && w.Partner(x) == y;
        Check(Pair(10, 13) && Pair(15, 18), "underground pairs stay paired");
        Check(w.Undo() == 0 && Layout() == before, "undo restores every tier, pairs included");

        w.MilestoneIndex = 2;
        Check(w.PlanUpgrade(true).Targets.All(t => t.To == "fast_belt") && w.PlanUpgrade(true).Targets.Count == 1, "only unlocked tiers, never a downgrade");
    }

    static void MusicFolder()
    {
        var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "tinyworks_music_test");
        System.IO.Directory.CreateDirectory(dir);
        foreach (var f in new[] { "b.ogg", "a.MP3", "c.wav", "notes.txt", "cover.png" }) System.IO.File.WriteAllText(System.IO.Path.Combine(dir, f), "");
        var names = TinyWorks.View.Sfx.Tracks(dir).Select(System.IO.Path.GetFileName).ToList();
        System.IO.Directory.Delete(dir, true);
        Check(string.Join(",", names) == "a.MP3,b.ogg,c.wav", $"got {string.Join(",", names)}");
        Check(TinyWorks.View.Sfx.Tracks(null).Count == 0 && TinyWorks.View.Sfx.Tracks(dir).Count == 0, "no folder or a missing one should give no tracks");
    }

    static void AnimationLevels()
    {
        var s = new Settings();
        string Frames() => string.Join("", Enumerable.Range(0, 5).Select(i => s.BeltFrame(i + 0.5)));
        Check(Frames() == "01230" && Settings.Glide(s.BeltAnim, 0.4f) == 0.4f && s.AnimTime(1.3f) == 1.3f, $"full: got {Frames()}");
        s.BeltAnim = s.OtherAnim = Settings.AnimReduced;
        Check(Frames() == "00220" && Settings.Glide(s.BeltAnim, 0.4f) == 1, $"reduced: got {Frames()}");
        Check(s.AnimTime(1.3f) == 7 / 6f && s.JuiceOn("production", false), "reduced steps the clock and keeps the effects");
        s.BeltAnim = s.OtherAnim = Settings.AnimOff;
        Check(Frames() == "00000" && Settings.Glide(s.BeltAnim, 0.4f) == 1 && s.AnimTime(1.3f) == 0, $"off: got {Frames()}");
        Check(!s.JuiceOn("production", false) && !s.JuiceOn("screen", true) && s.JuiceOn("ui", false), "off stops world effects, not the ui ones");

        var root = Persist.Root;
        Persist.Root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "tinyworks-selftest-" + Guid.NewGuid().ToString("N"));
        try
        {
            Check(Persist.LoadSettings() is { BeltAnim: Settings.AnimFull, OtherAnim: Settings.AnimFull }, "the default should be full");
            Persist.SaveSettings(new Settings { BeltAnim = Settings.AnimOff, OtherAnim = Settings.AnimReduced });
            Check(Persist.LoadSettings() is { BeltAnim: Settings.AnimOff, OtherAnim: Settings.AnimReduced }, "the levels should survive a restart");
        }
        finally
        {
            try { System.IO.Directory.Delete(Persist.Root, true); } catch { }
            Persist.Root = root;
        }
    }

    static void FluidIntake()
    {
        foreach (var type in new[] { "hub", "outpost" })
        {
            var w = Sandbox();
            var depot = (Dropoff)w.Place(type, new(0, 0), 0, force: true);
            var pipe = (Pipe)w.Place("pipe", new(depot.Size, 0), 0);
            w.FluidOf(pipe).Fill("oil", 90.5f);
            long before = w.Storage.GetValueOrDefault("oil");
            for (int i = 0; i < 5; i++) w.Step();
            Check(w.Storage.GetValueOrDefault("oil") == before && w.FluidOf(pipe).Amount == 90.5f, $"{type}: switched off it must leave the pipe alone");
            depot.TakesFluids = true;
            for (int i = 0; i < 5; i++) w.Step();
            Check(w.Storage.GetValueOrDefault("oil") == before + 90 && w.FluidOf(pipe).Amount == 0.5f, $"{type}: should take the 90 whole units, stored {w.Storage.GetValueOrDefault("oil") - before}, left {w.FluidOf(pipe).Amount}");
            var b = World.FromSave(Persist.Deserialize(Persist.Serialize(w.ToSave())));
            Check(b.At(new(0, 0)) is Dropoff { TakesFluids: true } && b.Storage.GetValueOrDefault("oil") == before + 90, $"{type}: switch or stored fluid got lost in the save");
        }
        // An underground pipe feeds a depot only through its open end, here its back, which faces the Outpost.
        var u = Sandbox();
        ((Outpost)u.Place("outpost", new(0, 0), 0)).TakesFluids = true;
        var open = (Pipe)u.Place("pipe_tunnel", new(2, 0), 0);
        u.FluidOf(open).Fill("water", 10);
        u.Step();
        Check(u.Storage.GetValueOrDefault("water") == 10, "an underground pipe's open end should feed the outpost");
        u.BeginAction();
        u.Remove(new(0, 0));
        u.EndAction();
        u.Undo();
        Check(u.At(new(0, 0)) is Outpost { TakesFluids: true }, "undo should bring the switch back");
    }

    static void FluidSelling()
    {
        var w = Sandbox();
        w.AddStorage("oil", 250);
        w.AutoSell.Add("oil");
        w.Reserve["oil"] = 0;
        long coins = w.Coins;
        for (int i = 0; i < 40; i++) w.Step();
        Check(w.Storage.GetValueOrDefault("oil") == 50 && w.Coins - coins == 2 * Defs.Items["oil"].Price, $"250 oil should sell 200 and keep 50, left {w.Storage.GetValueOrDefault("oil")}, paid {w.Coins - coins}");
        w.AddStorage("oil", 150);
        Check(!w.CanGamble("oil", 150, "iron_plate", 100) && !w.CanGamble("oil", 50, "iron_plate", 100), "fluid bets go in hundreds");
        Check(w.CanGamble("oil", 100, "iron_plate", 100) && !w.CanGamble("iron_ore", 1, "water", 150), "a bet of 100 oil is fine, a target of 150 water is not");
        Check(World.GambleChance("oil", 100, "water", 4000) == 0.5, "100 oil (20c) against 4000 water (40c) is 50%");
    }

    static void OutpostDelivers()
    {
        var w = Sandbox();
        w.ForcedOre[new(0, 0)] = "iron_ore";
        w.Place("miner", new(0, 0), 0);
        var op = w.Place("outpost", new(1, 0), 0);
        Check(op != null && w.At(new(2, 1)) == op, "outpost should fill 2x2 tiles");
        for (int i = 0; i < 400; i++) w.Step();
        Check(w.Storage.GetValueOrDefault("iron_ore") > 5, "outpost should deliver into the shared storage");
        Check(w.Remove(new(2, 1)) && w.At(op.Pos) == null, "outpost should be removable");
    }

    static void MinerGroups()
    {
        var w = Sandbox();
        for (int x = 0; x < 3; x++) for (int y = 0; y < 3; y++) { w.ForcedOre[new(x, y)] = "iron_ore"; w.Place("miner", new(x, y), 0); }
        var chest = (Chest)w.Place("chest", new(3, 1), 0); // touches only an edge miner
        Check(w.MinerGroup(w.Entities.OfType<Miner>().First()).Members.Count == 9, "9 touching miners should be one group");
        for (int i = 0; i < 400; i++) w.Step();
        long produced = w.Entities.OfType<Miner>().Sum(m => m.Produced);
        Check(produced > 60 && chest.Count >= produced - 9, $"field should empty into the chest: made {produced}, chest {chest.Count}");
        var lined = Sandbox();
        for (int x = 0; x < 3; x++) for (int y = 0; y < 2; y++) { lined.ForcedOre[new(x, y)] = "iron_ore"; lined.Place("miner", new(x, y), 0); }
        for (int x = 0; x < 3; x++) lined.Place("belt", new(x, 2), 0); // runs along one edge, fed from the side
        for (int i = 0; i < 400; i++) lined.Step();
        Check(lined.Entities.OfType<Belt>().Sum(t => t.Items.Count) > 3, "a belt along the field should fill with ore");
        var far = Sandbox();
        far.ForcedOre[new(0, 0)] = "iron_ore"; far.Place("miner", new(0, 0), 0);
        var c2 = (Chest)far.Place("chest", new(0, 1), 0); // below, not in front: still an exit
        for (int i = 0; i < 100; i++) far.Step();
        Check(c2.Count > 0, "a lone miner should output on every side");
        var blocked = Sandbox();
        blocked.ForcedOre[new(0, 0)] = "iron_ore"; var bm = (Miner)blocked.Place("miner", new(0, 0), 0);
        for (int i = 0; i < 200; i++) blocked.Step();
        Check(bm.Buffer != null && bm.Produced == 1, "a group with no exit should stop at one buffered ore");
        var mixed = Sandbox();
        mixed.ForcedOre[new(0, 0)] = "iron_ore"; mixed.ForcedOre[new(1, 0)] = "copper_ore";
        mixed.Place("miner", new(0, 0), 0); mixed.Place("miner", new(1, 0), 0);
        var furnace = (Furnace)mixed.Place("furnace", new(2, 0), 0);
        var rest = (Chest)mixed.Place("chest", new(0, 1), 0);
        for (int i = 0; i < 600; i++) mixed.Step();
        Check((furnace.In ?? furnace.Out) != null && rest.Count > 0 && mixed.Entities.OfType<Miner>().All(m => m.Produced > 3), $"mixed ore: furnace takes one kind, the rest goes elsewhere (furnace {furnace.In} {furnace.Out}, chest {rest.Count})");
    }

    static void ChestAndFilter()
    {
        var w = Sandbox();
        w.ForcedOre[new(0, 0)] = "iron_ore";
        w.ForcedOre[new(0, 2)] = "iron_ore";
        w.Place("hub", new(7, 1), 0, force: true);
        w.Place("miner", new(0, 0), 0);
        Belts(w, 0, (1, 0), (2, 0));
        ((Inserter)w.Place("inserter", new(3, 0), 0)).Filter = "copper_ore";
        var blocked = (Chest)w.Place("chest", new(4, 0), 0);
        w.Place("miner", new(0, 2), 0);
        Belts(w, 0, (1, 2), (2, 2));
        ((Inserter)w.Place("inserter", new(3, 2), 0)).Filter = "iron_ore";
        w.Place("chest", new(4, 2), 0);
        w.Place("inserter", new(5, 2), 0);
        Belts(w, 0, (6, 2)); // into the hub at (7,2)
        for (int i = 0; i < 2000; i++) w.Step();
        Check(blocked.Count == 0, "filter let the wrong item through");
        Check(w.Storage.GetValueOrDefault("iron_ore") > 10, "nothing came through the chest");
        long produced = w.Entities.OfType<Miner>().Sum(m => m.Produced);
        Check(produced == InTransit(w) + w.Storage.GetValueOrDefault("iron_ore"), "items lost on the chest line");
    }

    static void CrossingLines()
    {
        var w = Sandbox();
        w.ForcedOre[new(0, 2)] = "iron_ore";
        w.ForcedOre[new(2, 0)] = "copper_ore";
        w.Place("miner", new(0, 2), 0);          // iron, heading right
        Belts(w, 0, (1, 2), (3, 2));
        var east = (Chest)w.Place("chest", new(4, 2), 0);
        w.Place("miner", new(2, 0), 1);          // copper, heading down
        Belts(w, 1, (2, 1), (2, 3));
        var south = (Chest)w.Place("chest", new(2, 4), 0);
        w.Place("crossing", new(2, 2), 0);
        for (int i = 0; i < 2000; i++) w.Step();
        Check(east.Inv.Keys.All(k => k == "iron_ore") && east.Count > 30, $"east chest: {string.Join(",", east.Inv)}");
        Check(south.Inv.Keys.All(k => k == "copper_ore") && south.Count > 30, $"south chest: {string.Join(",", south.Inv)}");
        long produced = w.Entities.OfType<Miner>().Sum(m => m.Produced);
        Check(produced == InTransit(w), "items lost in the crossing");
    }

    // A miner into a chest, optionally with a pole and a generator holding `coal`.
    static (World w, Miner m, Generator g) PowerRig(bool powered, int coal)
    {
        var w = Sandbox();
        w.ForcedOre[new(0, 0)] = "iron_ore";
        var m = (Miner)w.Place("miner", new(0, 0), 0);
        w.Place("chest", new(1, 0), 0);
        Generator g = null;
        if (powered)
        {
            w.Place("pole", new(0, 2), 0);
            g = (Generator)w.Place("generator", new(1, 2), 0);
            g.Fuel = coal;
        }
        return (w, m, g);
    }

    static void PowerBonus()
    {
        var (plain, mPlain, _) = PowerRig(false, 0);
        var (powered, mPow, gen) = PowerRig(true, 10);
        var (dry, mDry, _) = PowerRig(true, 0);
        for (int i = 0; i < 800; i++) { plain.Step(); powered.Step(); dry.Step(); }
        Check(powered.NetOf(mPow) != null && powered.NetOf(gen) == powered.NetOf(mPow), "miner and generator not on the pole's network");
        Check(mPow.Produced >= mPlain.Produced * 19 / 10, $"powered made {mPow.Produced}, unpowered {mPlain.Produced}: expected about double");
        Check(mDry.Produced == mPlain.Produced, $"generator without coal changed speed ({mDry.Produced} vs {mPlain.Produced})");
        // At most 800 ticks at 90 kW = 3600 kJ (a little less: the miner pauses a tick per ore), so exactly one coal got lit.
        float used = Defs.CoalKJ - gen.Energy;
        Check(gen.Fuel == 9 && used > 3300 && used <= 3600, $"coal use wrong: fuel {gen.Fuel}, used {used} kJ");
    }

    static void SolarPower()
    {
        var w = Sandbox();
        w.ForcedOre[new(0, 0)] = "iron_ore";
        var m = (Miner)w.Place("miner", new(0, 0), 1);
        w.Place("chest", new(0, 1), 0);
        w.Place("pole", new(2, 0), 0);
        var sun = w.Place("solar", new(3, 0), 0);
        var g = (Generator)w.Place("generator", new(2, 1), 0);
        g.Fuel = 10;
        for (int i = 0; i < 400; i++) w.Step();
        var net = w.NetOf(m);
        Check(net != null && net.Solars.Contains(sun) && net.Capacity == Defs.GeneratorKW + Defs.SolarKW, $"solar not on the network (capacity {net?.Capacity})");
        Check(net.Satisfaction == 1 && g.Fuel == 10 && g.Energy == 0, $"a 90 kW miner under 100 kW of solar should burn no coal (fuel {g.Fuel}, energy {g.Energy})");
        Check(w.PowerBoost(m) == 2, "solar power should give the full bonus");
    }

    static void LongWires()
    {
        var w = Sandbox();
        var a = w.Place("pole", new(0, 0), 0);
        var b = w.Place("pole", new(9, 0), 0);
        Check(w.NetOf(a) != w.NetOf(b), "9 tiles apart is out of a normal pole's reach");
        w.Coins = 1000;
        Check(w.BuyUpgrade("pole_range"), "couldn't buy Long Wires");
        Check(w.NetOf(a) == w.NetOf(b), "one level of Long Wires should link poles 9 tiles apart");
    }

    static void PowerShortage()
    {
        // 10 miners (900 kW) on one 600 kW generator: 2/3 satisfaction, so about 1.67x speed.
        var w = Sandbox();
        w.Place("pole", new(2, 2), 0);
        w.Place("pole", new(7, 2), 0);
        var g = (Generator)w.Place("generator", new(2, 4), 0);
        g.Fuel = 10;
        var miners = new System.Collections.Generic.List<Miner>();
        for (int x = 0; x < 10; x++)
        {
            w.ForcedOre[new(x, 0)] = "iron_ore";
            miners.Add((Miner)w.Place("miner", new(x, 0), 1));
            w.Place("chest", new(x, 1), 0);
        }
        for (int i = 0; i < 400; i++) w.Step();
        var net = w.NetOf(g);
        Check(net.Users.Count == 10, $"expected 10 miners on the network, got {net.Users.Count}");
        Check(Mathf.Abs(net.Satisfaction - 600f / 900f) < 0.01f, $"satisfaction {net.Satisfaction}");
        long made = miners.Sum(m => m.Produced);
        Check(made >= 10 * 400 * 1.6 / Miner.Interval && made <= 10 * 400 * 1.75 / Miner.Interval, $"10 miners made {made} in 400 ticks");
    }

    static void PowerNetworks()
    {
        var w = Sandbox();
        w.Place("pole", new(0, 0), 0);
        w.Place("pole", new(6, 0), 0);
        w.Place("pole", new(20, 0), 0);
        Check(w.Nets.Count == 2 && w.Nets.Any(n => n.Poles.Count == 2 && n.Wires.Count == 1), $"expected 2 networks, got {w.Nets.Count}");
        Check(w.NetOf(w.At(new(0, 0))) == w.NetOf(w.At(new(6, 0))) && w.NetOf(w.At(new(0, 0))) != null, "a pole should know its own network");
        w.Place("pole", new(13, 0), 0); // bridges the gap
        Check(w.Nets.Count == 1 && w.Nets[0].Wires.Count == 3, $"bridge pole should join everything ({w.Nets.Count} nets)");
        w.Remove(new(13, 0));
        Check(w.Nets.Count == 2, "removing the bridge should split the network again");
    }

    static void Milestones()
    {
        var w = World.New("t", "normal", false, 1);
        Check(!w.IsUnlocked("assembler"), "assembler unlocked too early");
        for (int i = 0; i < 39; i++) w.Deliver("iron_plate", Vector2I.Zero);
        for (int i = 0; i < 25; i++) w.Deliver("copper_plate", Vector2I.Zero);
        Check(w.MilestoneIndex == 0 && w.Delivered["copper_plate"] == 20, "progress wrong before the last item");
        w.Deliver("iron_plate", Vector2I.Zero);
        Check(w.MilestoneIndex == 1 && w.IsUnlocked("assembler") && w.IsUnlocked("chest") && w.Delivered.Count == 0, "milestone 1 did not complete");
        Check(w.Events.Any(e => e.Kind == "milestone"), "no milestone event");
        Check(w.CanPlace("assembler", new(30, 30), out var why), $"assembler still not placeable: {why}");
        Check(!w.CanPlace("fast_belt", new(31, 30), out _), "fast belt placeable before milestone 2");
    }

    static void AutoSell()
    {
        var w = World.New("t", "normal", false, 1);
        w.Storage["iron_plate"] = 120;
        w.AutoSell.Add("iron_plate");
        for (int i = 0; i < 20; i++) w.Step();
        Check(w.Storage["iron_plate"] == World.DefaultReserve && w.Coins == 70 * 3, $"after sale: {w.Storage["iron_plate"]} plates, {w.Coins} coins");
        w.Reserve["iron_plate"] = 0;
        for (int i = 0; i < 20; i++) w.Step();
        Check(w.Storage["iron_plate"] == 0 && w.Coins == 120 * 3, "reserve 0 should sell everything");
        w.Coins = 100;
        Check(w.BuyUpgrade("machine_speed") && w.Up("machine_speed") == 1 && w.Coins == 0, "upgrade purchase");
        Check(!w.BuyUpgrade("machine_speed"), "upgrade bought without coins");
        w.Coins = World.RawCost("coal");
        Check(w.BuyRaw("coal") && w.Storage["coal"] == World.RawBatch && w.Coins == 0, "raw purchase");
    }

    static void SpeedUpgrade()
    {
        long Run(int level)
        {
            var w = Sandbox();
            w.ForcedOre[new(0, 0)] = "iron_ore";
            w.Upgrades["machine_speed"] = level;
            w.Place("miner", new(0, 0), 0);
            w.Place("chest", new(1, 0), 0);
            for (int i = 0; i < 800; i++) w.Step();
            return w.Entities.OfType<Miner>().Sum(m => m.Produced);
        }
        long slow = Run(0), fast = Run(5);
        Check(fast * 10 >= slow * 14, $"level 5 made {fast} vs {slow} at level 0");
    }

    // Every milestone's items and every unlocked building's cost must be makeable with what came before.
    static void Producible()
    {
        var avail = new HashSet<string>(Defs.Ores);
        for (int t = 0; t <= Defs.Milestones.Length; t++)
        {
            var unlocked = new HashSet<string>(Defs.BaseUnlocks);
            for (int i = 0; i < t; i++) unlocked.UnionWith(Defs.Milestones[i].Unlocks);
            if (unlocked.Contains("pump")) avail.Add("water");
            for (bool grew = true; grew;)
            {
                grew = false;
                foreach (var r in Defs.Recipes)
                    if (unlocked.Contains(r.Machine) && (r.Unlock == null || unlocked.Contains(r.Unlock)) && r.In.All(x => avail.Contains(x.Item)))
                        grew |= avail.Add(r.Out);
            }
            foreach (var b in unlocked.Where(Defs.Buildings.ContainsKey))
                foreach (var (item, _) in Defs.Buildings[b].Cost)
                    Check(avail.Contains(item), $"{b} costs {item}, which can't be made by tier {t}");
            if (t < Defs.Milestones.Length)
                foreach (var (item, _) in Defs.Milestones[t].Need)
                    Check(avail.Contains(item), $"milestone {t + 1} needs {item}, which can't be made yet");
        }
        // Every item can be made in the end and has a price; fluids are also used by a recipe or a generator.
        foreach (var (id, d) in Defs.Items)
        {
            Check(avail.Contains(id), $"{id} can never be made");
            Check(d.Price > 0, $"{id} has no price");
            Check(!d.Fluid || Defs.GasKJ.ContainsKey(id) || Defs.Recipes.Any(r => r.In.Any(x => x.Item == id)), $"{id} is never used");
        }
        // Every building a milestone unlocks needs screws, nails or rods, or an item made from them. Not the assembler: parts are made in it.
        bool Parts(string item) => Defs.GroupOf(item) == "Metal parts" || Defs.RecipeById(item) is { } r && r.In.Any(x => Defs.GroupOf(x.Item) == "Metal parts");
        foreach (var b in Defs.Buildings.Keys.Where(b => Defs.UnlockTier(b) > 0 && b != "assembler"))
            Check(Defs.Buildings[b].Cost.Any(c => Parts(c.Item)), $"{b} needs no screws, nails or rods");
        // Only refineries take fluids, and at most one (from the pipe behind them).
        foreach (var r in Defs.Recipes)
            Check(r.In.Count(x => Defs.IsFluid(x.Item)) <= (r.Machine == "refinery" ? 1 : 0) && (r.Machine == "refinery" || !Defs.IsFluid(r.Out)), $"{r.Id} breaks the fluid rule");
    }

    // Where an item was drawn last tick (Prev) must be where it really was, also right after it changed belts.
    static void GlideAcrossEdges()
    {
        var w = ChainWorld(); // miner, straight belts, furnace, belts, hub: free flowing
        var last = new List<float>();
        for (int t = 0; t < 600; t++)
        {
            w.Step();
            var now = new List<float>();
            foreach (var b in w.Entities.OfType<Belt>().Where(b => b.Rot == 0 && b.InputFrom(w) == b.Back))
                foreach (var it in b.Items)
                {
                    now.Add(b.Pos.X + it.Pos);
                    bool fedByBelt = w.At(b.Back) is Belt;
                    if (t > 0 && fedByBelt)
                        Check(last.Any(x => Mathf.Abs(x - (b.Pos.X + it.Prev)) < 1e-3f), $"item jumped over the edge into {b.Pos} at tick {w.Tick}");
                }
            last = now;
        }
    }

    static World TunnelWorld()
    {
        var w = Sandbox();
        w.ForcedOre[new(0, 0)] = "iron_ore";
        w.Place("hub", new(10, -1), 0, force: true);
        w.Place("miner", new(0, 0), 0);
        Belts(w, 0, (1, 0));
        w.Place("tunnel", new(2, 0), 0);
        w.Place("chest", new(3, 0), 0); // in the way on the surface
        w.Place("furnace", new(4, 0), 0);
        w.Place("tunnel", new(5, 0), 0);
        Belts(w, 0, (6, 0), (7, 0), (8, 0), (9, 0));
        w.Place("splitter", new(7, 2), 0); // an idle splitter too, for the round trip
        return w;
    }

    static void UndoRedo()
    {
        var w = World.New("t", "normal", false, 1);
        w.AddStorage("iron_plate", 100);
        w.AddStorage("copper_plate", 20);
        w.MilestoneIndex = 1; // assemblers unlocked
        long plates = w.Storage["iron_plate"];
        w.BeginAction();
        Belts(w, 0, (5, 0), (6, 0), (7, 0));
        w.SetRot(new(7, 0), 1);
        w.EndAction();
        w.BeginAction();
        var asm = w.Place("assembler", new(5, 2), 0, config: "gear");
        w.EndAction();
        Check(asm is Assembler { RecipeId: "gear" }, "placing with a config should set the recipe");
        w.BeginAction(); w.Remove(new(5, 2)); w.EndAction();
        Check(w.Undo() == 0 && w.At(new(5, 2)) is Assembler { RecipeId: "gear" }, "undoing a removal should bring the assembler back with its recipe");
        Check(w.Undo() == 0 && w.At(new(5, 2)) == null, "undoing the placement should remove it");
        Check(w.Undo() == 0 && w.At(new(5, 0)) == null && w.At(new(7, 0)) == null, "one undo should take back the whole belt drag");
        Check(w.Storage["iron_plate"] == plates, $"undo should refund everything: {w.Storage["iron_plate"]} != {plates}");
        Check(w.Undo() == -1, "nothing left to undo");
        Check(w.Redo() == 0 && w.At(new(7, 0)) is Belt { Rot: 1 } && w.At(new(5, 0)) is Belt, "redo should replay the drag, turn included");
        Check(w.Storage["iron_plate"] == plates - 3, "redo should pay again");
        w.Storage["iron_plate"] = 0;
        w.Storage.Remove("copper_plate");
        Check(w.Redo() == 1, "redo without materials should report the building it couldn't place");
    }

    static void PasteTurned()
    {
        var w = Sandbox();
        w.Place("tunnel", new(0, 0), 0);
        w.Place("tunnel", new(3, 0), 0);
        w.Place("inserter", new(1, 1), 0, config: "gear");
        var clip = w.Copy(new Rect2I(0, 0, 4, 2)).Select(p => p.Turned()).ToList();
        Check(clip.Count == 3, $"expected 3 parts, got {clip.Count}");
        var at = new Vector2I(20, 20);
        Check(w.Paste(clip, at) == 0, "turned paste should fit on empty ground");
        var pieces = w.Entities.OfType<Tunnel>().Where(t => t.Pos.X >= 10).ToList();
        Check(pieces.Count == 2 && pieces.All(t => t.Rot == 1), "pasted tunnels should face down");
        var entrance = pieces.Single(t => !t.Exit);
        Check(w.Partner(entrance) is { Exit: true }, "pasted tunnels should still be a pair");
        Check(w.Entities.OfType<Inserter>().Any(i => i.Pos.X >= 10 && i.Filter == "gear"), "the inserter's filter should come along");
        Check(w.Paste(clip, at) == 3, "pasting onto itself should place nothing");
    }

    static void SourceVoid()
    {
        var w = Sandbox();
        var src = (ItemSource)w.Place("source", new(0, 0), 0, config: "gear");
        Belts(w, 0, (1, 0), (2, 0), (3, 0));
        var sink = (ItemVoid)w.Place("void", new(4, 0), 0);
        long made = 0;
        for (int i = 0; i < 400; i++) { w.Step(); if (src.Working) made++; }
        Check(sink.Eaten > 50, $"only {sink.Eaten} items reached the void");
        Check(made == sink.Eaten + OnBelts(w), $"items lost: made {made}, eaten {sink.Eaten}, on belts {OnBelts(w)}");
        var normal = World.New("t", "normal", false, 1);
        Check(!normal.CanPlace("source", new(9, 9), out var why) && why.Contains("sandbox"), "item source must stay a sandbox tool");
    }

    static void StatsAndPause()
    {
        var w = Sandbox();
        w.ForcedOre[new(0, 0)] = "iron_ore";
        var m = (Miner)w.Place("miner", new(0, 0), 0);
        w.Place("chest", new(1, 0), 0);
        for (int i = 0; i < World.StatBucketTicks * 3; i++) w.Step();
        long counted = w.History.Sum(b => b.GetValueOrDefault("iron_ore"));
        Check(w.History.Count == 3 && counted == m.Produced, $"counted {counted} ore in {w.History.Count} buckets, miner made {m.Produced}");
        Check(Math.Abs(w.PerMinute("iron_ore") - counted * 2) < 0.01f, $"per minute should be {counted * 2}, got {w.PerMinute("iron_ore")}");
        var save = w.ToSave();
        var back = World.FromSave(Persist.Deserialize(Persist.Serialize(save)));
        Check(back.LastSession?.Made == counted && back.Session.Made == 0, "the save should carry last session's stats, and a fresh session should start at 0");
    }

    static void Tunnels()
    {
        var w = TunnelWorld();
        var a = w.At(new(2, 0)); var b = w.At(new(5, 0));
        Check(!a.Exit && b.Exit, "second underground belt should become the exit");
        Check(w.Partner(a) == b && w.Partner(b) == a, "underground pair not linked");
        Check(((Belt)w.At(new(6, 0))).InputFrom(w) == new Vector2I(5, 0), "belt after the exit should take items from it straight on");
        for (int i = 0; i < 3000; i++) w.Step();
        var miner = (Miner)w.At(new(0, 0));
        long delivered = w.Storage.GetValueOrDefault("iron_ore");
        Check(delivered > 30, $"only {delivered} ore came through the tunnel");
        Check(miner.Produced == delivered + InTransit(w), $"items lost: produced {miner.Produced}, delivered {delivered}, in transit {InTransit(w)}");
        // too far apart: a lone entrance holds its items instead of losing them
        var lone = Sandbox();
        lone.Place("tunnel", new(0, 0), 0);
        lone.Place("tunnel", new(0 + Defs.TunnelRangeOf("tunnel") + 1, 0), 0);
        Check(!lone.At(new(Defs.TunnelRangeOf("tunnel") + 1, 0)).Exit, "an underground belt out of range must not pair");
        // higher tiers reach further
        var far = Sandbox();
        far.Place("hyper_tunnel", new(0, 0), 0);
        far.Place("hyper_tunnel", new(Defs.TunnelRangeOf("hyper_tunnel"), 0), 0);
        far.Place("fast_tunnel", new(0, 3), 0);
        far.Place("fast_tunnel", new(Defs.TunnelRangeOf("fast_tunnel") + 1, 3), 0);
        Check(far.At(new(Defs.TunnelRangeOf("hyper_tunnel"), 0)).Exit && !far.At(new(Defs.TunnelRangeOf("fast_tunnel") + 1, 3)).Exit && Defs.TunnelRangeOf("fast_tunnel") > Defs.TunnelRangeOf("tunnel"), "tunnel range should grow with the tier");
    }

    static void Splitting()
    {
        var w = Sandbox();
        var src = (Chest)w.Place("chest", new(0, 0), 0);
        src.Inv["iron_plate"] = 90;
        w.Place("inserter", new(1, 0), 0);
        w.Place("splitter", new(2, 0), 0);
        var outs = new[] { (Chest)w.Place("chest", new(3, 0), 0), (Chest)w.Place("chest", new(2, 1), 0), (Chest)w.Place("chest", new(2, -1), 0) };
        for (int i = 0; i < 3000; i++) w.Step();
        Check(outs.All(c => c.Count == 30), $"uneven split: {string.Join(", ", outs.Select(c => c.Count))}");
        w.Remove(new(3, 0));
        src.Inv["iron_plate"] = 40;
        for (int i = 0; i < 3000; i++) w.Step();
        Check(outs[1].Count == 50 && outs[2].Count == 50, $"with the front gone both sides should get 20 more: {outs[1].Count}, {outs[2].Count}");
    }

    static void FluidConserved()
    {
        var w = Sandbox();
        w.Place("pump", new(0, 0), 0);
        for (int x = 1; x <= 5; x++) w.Place("pipe", new(x, 0), 0);
        w.Place("pipe_tunnel", new(6, 0), 0);
        w.Place("pipe_tunnel", new(12, 0), 0);
        w.Place("pipe", new(13, 0), 0);
        var first = (Pipe)w.At(new(1, 0)); var last = (Pipe)w.At(new(13, 0));
        Check(w.At(new(12, 0)).Exit && w.FluidOf(first) == w.FluidOf(last), "underground pipe did not join the network");
        Check(w.FluidOf(first).Cap == 800, $"network should hold 8 pipes, holds {w.FluidOf(first).Cap}");
        for (int i = 0; i < 200; i++) w.Step();
        w.Remove(new(0, 0));
        float total = w.FluidOf(first).Amount;
        Check(w.FluidOf(first).Fluid == "water" && Mathf.Abs(total - 200) < 0.01f, $"pump should have filled 200 water, got {total}");
        for (int k = 0; k < 5; k++) { w.Place("belt", new(20, 20 + k), 0); w.Step(); w.Remove(new(20, 20 + k)); w.Step(); }
        Check(Mathf.Abs(w.FluidOf(first).Amount - total) < 0.01f, $"rebuilds changed the amount: {total} -> {w.FluidOf(first).Amount}");
        var b = World.FromSave(Persist.Deserialize(Persist.Serialize(w.ToSave())));
        var loaded = b.FluidOf((Pipe)b.At(new(1, 0)));
        Check(loaded != null && Mathf.Abs(loaded.Amount - total) < 0.01f && loaded.Fluid == "water", "fluid lost in save/load");
        // cutting the line in two keeps each half's share
        w.Remove(new(3, 0));
        float left = w.FluidOf(first).Amount, right = w.FluidOf(last).Amount;
        Check(Mathf.Abs(left + right + total / 8 - total) < 0.01f, $"split lost fluid: {left} + {right} of {total}");
    }

    static void FluidMixing()
    {
        var w = Sandbox();
        var a = (Pipe)w.Place("pipe", new(0, 0), 0);
        var b = (Pipe)w.Place("pipe", new(2, 0), 0);
        w.FluidOf(a).Fill("water", 50);
        w.FluidOf(b).Fill("sparkgas", 20);
        w.Events.Clear();
        w.Place("pipe", new(1, 0), 0);
        var net = w.FluidOf(a);
        Check(net == w.FluidOf(b) && net.Fluid == "water" && Mathf.Abs(net.Amount - 50) < 0.01f, $"expected 50 water, got {net.Amount} {net.Fluid}");
        Check(w.Events.Any(e => e.Kind == "spilled" && e.Id == "sparkgas"), "no spill event");
    }

    // Water -> black goo -> sparkgas into a generator, and black goo -> plastic out through an inserter.
    static World FluidWorld()
    {
        var w = Sandbox();
        w.Place("pump", new(0, 0), 0);
        w.Place("pipe", new(1, 0), 0);
        w.SetRecipe((Assembler)w.Place("refinery", new(2, 0), 0), "black_goo");
        ((Chest)w.Place("chest", new(2, 2), 0)).Inv["coal"] = 200;
        w.Place("inserter", new(2, 1), 3);
        w.Place("pipe", new(3, 0), 0);
        w.SetRecipe((Assembler)w.Place("refinery", new(4, 0), 0), "sparkgas");
        w.Place("pipe", new(5, 0), 0);
        w.Place("generator", new(6, 0), 0);
        w.SetRecipe((Assembler)w.Place("refinery", new(3, 1), 1), "plastic");
        ((Chest)w.Place("chest", new(5, 1), 0)).Inv["coal"] = 200;
        w.Place("inserter", new(4, 1), 2);
        w.Place("inserter", new(3, 2), 1);
        w.Place("chest", new(3, 3), 0);
        w.ForcedOre[new(8, 0)] = "iron_ore";
        w.Place("miner", new(8, 0), 0);
        w.Place("chest", new(9, 0), 0);
        w.Place("pole", new(7, 1), 0);
        return w;
    }

    static void RefineryChain()
    {
        var w = FluidWorld();
        var gen = (Generator)w.At(new(6, 0));
        for (int i = 0; i < 3000; i++) w.Step();
        var plastic = ((Chest)w.At(new(3, 3))).Inv.GetValueOrDefault("plastic");
        Check(plastic >= 10, $"only {plastic} plastic made");
        Check(gen.Fuel == 0 && w.PowerBoost(w.At(new(8, 0))) > 1.9f, $"generator should run on sparkgas alone, boost {w.PowerBoost(w.At(new(8, 0)))}");
        var refunds = new List<string>();
        foreach (var e in w.Entities) e.Contents(refunds);
        Check(!refunds.Any(Defs.IsFluid), "fluids must never be refunded as items");
    }

    static void SplitterOutputs()
    {
        var w = Sandbox();
        var src = (Chest)w.Place("chest", new(0, 0), 0);
        src.Inv["iron_plate"] = 10; src.Inv["copper_plate"] = 10;
        w.Place("inserter", new(1, 0), 0);
        var sp = (Splitter)w.Place("splitter", new(2, 0), 0);
        sp.Config = "-|copper_plate|"; // front off, right only copper, left everything else
        var front = (Chest)w.Place("chest", new(3, 0), 0);
        var right = (Chest)w.Place("chest", new(2, 1), 0);
        var left = (Chest)w.Place("chest", new(2, -1), 0);
        for (int i = 0; i < 3000; i++) w.Step();
        Check(front.Count == 0 && right.Count == 10 && right.Inv.GetValueOrDefault("copper_plate") == 10 && left.Count == 10 && left.Inv.GetValueOrDefault("iron_plate") == 10,
            $"front {front.Count}, right {right.Count}, left {left.Count}");
        var b = World.FromSave(Persist.Deserialize(Persist.Serialize(w.ToSave())));
        Check(b.At(new(2, 0)) is Splitter { Config: "-|copper_plate|" }, "outputs got lost in the save");
        sp.Config = null; // no config: all three take turns, and a full one is skipped
        var s2 = Sandbox();
        var c2 = (Chest)s2.Place("chest", new(0, 0), 0); c2.Inv["iron_plate"] = 30;
        s2.Place("inserter", new(1, 0), 0); s2.Place("splitter", new(2, 0), 0);
        var f2 = (Chest)s2.Place("chest", new(3, 0), 0); f2.Config = "5";
        var r2 = (Chest)s2.Place("chest", new(2, 1), 0); var l2 = (Chest)s2.Place("chest", new(2, -1), 0);
        for (int i = 0; i < 3000; i++) s2.Step();
        Check(f2.Count == 5 && r2.Count + l2.Count == 25, $"full front should be skipped: {f2.Count}, {r2.Count}, {l2.Count}");
    }

    static void SplitterNoStall()
    {
        // A full line into a splitter: the front runs free, the left fills up and an inserter drains it slowly.
        var w = Sandbox();
        w.Place("source", new(0, 0), 0, config: "gear");
        for (int x = 1; x <= 5; x++) w.Place("source", new(x, 1), 3, config: "gear");
        for (int x = 1; x <= 9; x++) w.Place("belt", new(x, 0), 0);
        w.Place("splitter", new(10, 0), 0);
        for (int x = 11; x <= 14; x++) w.Place("belt", new(x, 0), 0);
        var sink = (ItemVoid)w.Place("void", new(15, 0), 0);
        w.Place("belt", new(10, -1), 3); w.Place("inserter", new(10, -2), 3); w.Place("chest", new(10, -3), 0);
        for (int i = 0; i < 1000; i++) w.Step();
        int gap = 0, worst = 0;
        for (int i = 0; i < 1000; i++) { long before = sink.Eaten; w.Step(); gap = sink.Eaten > before ? 0 : gap + 1; worst = Math.Max(worst, gap); }
        Check(worst <= 8, $"front output stalled for {worst} ticks"); // 4 ticks per item: a gap of one item that went left is fine
    }

    static void SorterAndLimit()
    {
        var w = Sandbox();
        var src = (Chest)w.Place("chest", new(0, 0), 0);
        src.Inv["iron_plate"] = 20; src.Inv["copper_plate"] = 20;
        w.Place("inserter", new(1, 0), 0);
        ((Splitter)w.Place("splitter", new(2, 0), 0)).Config = "copper_plate";
        var front = (Chest)w.Place("chest", new(3, 0), 0);
        var right = (Chest)w.Place("chest", new(2, 1), 0);
        var left = (Chest)w.Place("chest", new(2, -1), 0);
        left.Config = "5";
        for (int i = 0; i < 4000; i++) w.Step();
        Check(front.Count == 20 && front.Inv.GetValueOrDefault("iron_plate") == 20, $"front should get the 20 iron plates and nothing else, got {front.Count}");
        Check(left.Count == 5 && right.Count == 15 && right.Inv.GetValueOrDefault("copper_plate") == 15, $"copper should split 5 left (limit) and 15 right, got {left.Count} and {right.Count}");
        var b = World.FromSave(Persist.Deserialize(Persist.Serialize(w.ToSave())));
        Check(b.At(new(2, 0)) is Splitter { Config: "|copper_plate|copper_plate" } && b.At(new(2, -1)) is Chest { Limit: 5 }, "filter or limit got lost in the save");
    }

    static void TankRoom()
    {
        var w = Sandbox();
        w.Place("pump", new(0, 0), 0);
        w.Place("pipe", new(1, 0), 0);
        var tank = (Pipe)w.Place("tank", new(2, 0), 0);
        w.Place("pipe", new(3, 0), 0);
        Check(w.FluidOf(tank).Cap == 2 * Defs.PipeCap + Defs.TankCap, $"network holds {w.FluidOf(tank).Cap}");
        for (int i = 0; i < 600; i++) w.Step();
        float amount = w.FluidOf(tank).Amount;
        Check(amount > 500 && w.FluidOf(tank).Fluid == "water", $"pump should have filled 600 water past the pipes' 200, holds {amount}");
        var b = World.FromSave(Persist.Deserialize(Persist.Serialize(w.ToSave())));
        Check(b.FluidOf((Pipe)b.At(new(2, 0))) is { Fluid: "water" } n && Mathf.Abs(n.Amount - amount) < 0.01f, "tank lost water in the save");
    }

    static void Accumulators()
    {
        var w = Sandbox();
        w.Place("pole", new(0, 0), 0);
        w.Place("solar", new(1, 0), 0);
        var acc = (Accumulator)w.Place("accumulator", new(0, 1), 0);
        for (int i = 0; i < 400; i++) w.Step(); // 20 s of 100 kW nobody uses
        Check(Mathf.Abs(acc.Stored - 2000) < 10, $"should store about 2000 kJ, has {acc.Stored}");
        var b = World.FromSave(Persist.Deserialize(Persist.Serialize(w.ToSave())));
        Check(b.At(new(0, 1)) is Accumulator { Stored: var s } && Mathf.Abs(s - acc.Stored) < 0.01f, "charge got lost in the save");

        var (pw, m, g) = PowerRig(true, 0); // a generator without coal, so only the accumulator can help
        var full = (Accumulator)pw.Place("accumulator", new(0, 3), 0);
        full.Stored = Defs.AccumulatorKJ;
        for (int i = 0; i < 100; i++) pw.Step();
        Check(pw.PowerBoost(m) > 1.9f && full.Stored < Defs.AccumulatorKJ - 300, $"accumulator should power the miner, boost {pw.PowerBoost(m)}, left {full.Stored}");
    }

    static void SupplyBoxes()
    {
        var w = Sandbox();
        w.Storage["iron_plate"] = World.DefaultReserve + 10; // 10 to spare
        var box = (SupplyBox)w.Place("supply_box", new(0, 0), 0);
        w.Place("inserter", new(0, 1), 1); // from the box down into the chest
        var chest = (Chest)w.Place("chest", new(0, 2), 0);
        for (int i = 0; i < 100; i++) w.Step();
        Check(chest.Count == 0 && w.Storage["iron_plate"] == World.DefaultReserve + 10, "a box without a pick takes nothing");
        box.Config = "iron_plate";
        for (int i = 0; i < 600; i++) w.Step();
        Check(chest.Inv.GetValueOrDefault("iron_plate") == 10 && w.Storage["iron_plate"] == World.DefaultReserve, $"should hand out the 10 above the reserve, chest {chest.Count}, storage {w.Storage["iron_plate"]}");
        Check(box.Status == "starved", "a box with nothing to spare shows it");
        box.Config = "water";
        Check(box.Item == null, "fluids can't be picked");
        w.Remove(new(0, 1)); // no inserter, so the box keeps what it takes
        box.Config = "gear";
        w.Storage["gear"] = World.DefaultReserve + 1;
        w.Step();
        Check(box.Held == "gear" && w.Storage["gear"] == World.DefaultReserve, "the box holds one gear from storage");
        var b = World.FromSave(Persist.Deserialize(Persist.Serialize(w.ToSave())));
        Check(b.At(new(0, 0)) is SupplyBox { Item: "gear", Held: "gear" }, "the pick and the held gear survive a save");
        w.Remove(new(0, 0));
        Check(w.Storage["gear"] == World.DefaultReserve + 1, "removing the box puts its gear back");
    }

    static void AlloysAndFuels()
    {
        // copper chest -> inserter -> refinery (molten metal) -> pipe -> refinery (bronze) <- inserter <- tin chest; bronze out to a chest
        var w = Sandbox();
        ((Chest)w.Place("chest", new(0, 2), 0)).Inv["copper_plate"] = 40;
        w.Place("inserter", new(0, 1), 3);
        w.SetRecipe((Assembler)w.Place("refinery", new(0, 0), 0), "molten_metal");
        w.Place("pipe", new(1, 0), 0);
        w.SetRecipe((Assembler)w.Place("refinery", new(2, 0), 0), "bronze_plate");
        ((Chest)w.Place("chest", new(2, 2), 0)).Inv["tin_plate"] = 40;
        w.Place("inserter", new(2, 1), 3);
        w.Place("inserter", new(2, -1), 3);
        w.Place("chest", new(2, -2), 0);
        for (int i = 0; i < 3000; i++) w.Step();
        var bronze = ((Chest)w.At(new(2, -2))).Inv.GetValueOrDefault("bronze_plate");
        Check(bronze >= 10, $"only {bronze} bronze made");

        // A generator with one fuel canister, and one next to a pipe of steam, each power a miner.
        foreach (bool steam in new[] { false, true })
        {
            var (pw, m, g) = PowerRig(true, 0);
            if (steam) { pw.Place("pipe", new(2, 2), 0); pw.FluidNetAt(new(2, 2), new(1, 2)).Fill("steam", 100); }
            else Check(g.CanAccept(pw, "fuel", g.Pos) && !g.CanAccept(pw, "plastic", g.Pos), "generators take fuel, not plastic");
            if (!steam) g.Accept(pw, "fuel", g.Pos);
            for (int i = 0; i < 200; i++) pw.Step();
            Check(pw.PowerBoost(m) > 1.9f, $"{(steam ? "steam" : "fuel")} should power the generator, boost {pw.PowerBoost(m)}");
            if (!steam) { var back = new List<string>(); g.Contents(back); Check(g.Cans == 0 && g.Energy > Defs.FuelKJ - 1000 && back.Count == 0, $"fuel canister not burnt: {g.Cans} left, {g.Energy} kJ"); }
        }
    }

    static void BigPoles()
    {
        var w = Sandbox();
        var a = (Pole)w.Place("super_pole", new(0, 0), 0);
        var b = (Pole)w.Place("super_pole", new(18, 0), 0);
        var big = (Pole)w.Place("big_pole", new(18, 12), 0);
        var small = (Pole)w.Place("pole", new(28, 0), 0);
        Check(w.NetOf(a) == w.NetOf(b), "two super poles 18 apart should share a network");
        Check(w.NetOf(big) == w.NetOf(b), "a big pole 12 from a super pole links (big range 12)");
        Check(w.NetOf(small) != w.NetOf(b), "a small pole 10 away from a super one must not link (small range 7 wins)");
        w.Place("pole", new(23, 0), 0);
        Check(w.NetOf(small) == w.NetOf(b), "a small pole 5 away links to a super one");
        // Better poles power a bigger square: super reaches 4 tiles, a small pole only 2.
        w.ForcedOre[new(4, 4)] = "iron_ore";
        w.ForcedOre[new(31, 3)] = "iron_ore";
        var near = w.Place("miner", new(4, 4), 0);
        var far = w.Place("miner", new(31, 3), 0);
        Check(w.NetOf(near) == w.NetOf(a), "a super pole powers a machine 4 tiles away");
        Check(w.NetOf(far) == null, "a small pole doesn't power a machine 3 tiles away");
    }

    static void CrossAndSplit()
    {
        var w = World.New("t", "normal", false, 1);
        w.AddStorage("iron_plate", 100);
        Belts(w, 1, (5, 0), (5, 1), (5, 2));
        long iron = w.Storage["iron_plate"];
        Check(w.MakeCrossing(new(5, 1)) && w.At(new(5, 1)) is Crossing, "belt swapped for a crossing");
        Check(w.Storage["iron_plate"] == iron + 1 - 4, "the belt is refunded and the crossing paid");
        Check(!w.MakeCrossing(new(9, 9)), "nothing to swap on an empty tile");
        // A splitter whose chosen output fills up switches to another one instead of jamming.
        var s = Sandbox();
        var src = (Chest)s.Place("chest", new(0, 0), 0);
        src.Inv["iron_plate"] = 60;
        s.Place("inserter", new(1, 0), 0);
        s.Place("splitter", new(2, 0), 0);
        var front = (Chest)s.Place("chest", new(3, 0), 0);
        front.Inv["stone"] = Chest.Cap - 1; // room for one more only
        var side = (Chest)s.Place("chest", new(2, 1), 0);
        for (int i = 0; i < 4000; i++) s.Step();
        Check(front.Count == Chest.Cap && side.Count == 59, $"overflow goes to the side: front {front.Count}, side {side.Count}");
        foreach (var sp in s.Entities.OfType<Splitter>()) Check(sp.Lane.Count == 0, "splitter jammed");
    }

    static void SideGlide()
    {
        var w = Sandbox();
        Belts(w, 0, (0, 0), (1, 0), (2, 0));
        Belts(w, 3, (1, 2), (1, 1)); // feeds (1,0) from below
        var main = (Belt)w.At(new(1, 0));
        ((Belt)w.At(new(1, 2))).Accept(w, "iron_ore", new(1, 3));
        Belt.Item arrived = null;
        for (int t = 0; t < 40 && arrived == null; t++) { w.Step(); arrived = main.Items.FirstOrDefault(); }
        Check(arrived != null && arrived.Side == new Vector2(0, 1) && arrived.SideLeft > 0.3f, $"a side item starts out at the side edge (side {arrived?.Side}, left {arrived?.SideLeft})");
        for (int t = 0; t < 10; t++) w.Step();
        Check(arrived.SideLeft == 0, "and reaches the middle within a few ticks");
    }

    static void CoinRush()
    {
        var w = World.New("t", "normal", false, 1);
        w.Coins = 1000;
        long cost = w.PotionCost("coin_rush", 2f, 2);
        Check(cost == 40 && w.BuyPotion("coin_rush", 2f, 2) && w.Coins == 1000 - 40, $"2 min x2 coin rush at the start costs 40 (got {cost}, coins {w.Coins})");
        w.Coins = 0;
        w.Storage["iron_plate"] = 60;
        w.AutoSell.Add("iron_plate");
        for (int i = 0; i < 20; i++) w.Step();
        Check(w.Coins == 10 * 3 * 2 && w.CoinsEarned == 60, $"coin rush should pay double: {w.Coins} coins");
        w.Events.Clear();
        for (int i = 0; i < 2 * World.TicksPerMinute; i++) w.Step();
        Check(!w.Has("coin_rush") && w.Events.Any(e => e.Kind == "potion_end" && e.Id == "coin_rush"), "coin rush should be over after 2 minutes");
        w.Storage["iron_plate"] = 60;
        long before = w.Coins;
        for (int i = 0; i < 20; i++) w.Step();
        Check(w.Coins - before == 10 * 3, "normal price again after the potion");
    }

    static void PotionPrices()
    {
        var w = World.New("t", "normal", false, 1);
        w.Coins = 1_000_000;
        Check(w.BuyPotion("overdrive", 1.5f, 100) && w.BuyPotion("overdrive", 1.5f, 100) && w.PotionMinutesLeft("overdrive", 1.5f) == Defs.PotionMaxMinutes, $"stacking should stop at {Defs.PotionMaxMinutes} min, got {w.PotionMinutesLeft("overdrive", 1.5f)}");
        Check(!w.BuyPotion("overdrive", 1.5f, 5), "no buying past the cap");
        Check(!w.BuyPotion("overdrive", 7f, 5), "only the listed strengths can be brewed");
        Check(Mathf.Abs(w.MachineSpeed - 1.5f) < 1e-4f, "x1.5 overdrive makes machines 50% faster");
        long x2 = w.PotionCost("coin_rush", 2f, 10), x3 = w.PotionCost("coin_rush", 3f, 10), x15 = w.PotionCost("coin_rush", 1.5f, 10);
        Check(x3 == 2 * x2 && x15 == x2 / 2, $"price follows the bonus: x1.5 {x15}, x2 {x2}, x3 {x3}");
        w.MilestoneIndex = 2;
        w.CoinsEarned = 10000;
        long late = w.PotionCost("coin_rush", 2f, 10);
        Check(late == (long)Math.Ceiling(x2 * 2.5 * 2), $"price should scale with milestones and coins earned: {x2} -> {late}");
        Check(w.PotionCost("coin_rush", 2f, 20) == 2 * late, "price scales with the duration");
    }

    static void PotionOrder()
    {
        var w = World.New("t", "normal", false, 1);
        w.Coins = 1_000_000;
        w.BuyPotion("coin_rush", 2f, 1);
        w.BuyPotion("coin_rush", 3f, 1);
        Check(w.Strength("coin_rush") == 3f && w.SellMultiplier == 3f, $"x3 and x2 together give x3, not x6 (got {w.SellMultiplier})");
        for (int i = 0; i < World.TicksPerMinute - 1; i++) w.Step();
        Check(w.Strength("coin_rush") == 3f && w.PotionMinutesLeft("coin_rush", 2f) == 1, "the x2 waits untouched while the x3 runs");
        w.Events.Clear();
        w.Step();
        Check(w.Strength("coin_rush") == 2f && w.Events.Any(e => e.Kind == "potion_next" && e.F == 2f), "after the x3 runs out the x2 takes over");
        for (int i = 0; i < World.TicksPerMinute; i++) w.Step();
        Check(!w.Has("coin_rush") && w.SellMultiplier == 1, "both used up after two minutes");
        // a save in the middle keeps every waiting strength
        w.BuyPotion("overdrive", 2f, 1); w.BuyPotion("overdrive", 1.25f, 3);
        var b = World.FromSave(Persist.Deserialize(Persist.Serialize(w.ToSave())));
        Check(b.Strength("overdrive") == 2f && b.PotionMinutesLeft("overdrive", 1.25f) == 3, "waiting potions survive save and load");
    }

    static void LegacyPotions()
    {
        var s = World.New("t", "normal", false, 1).ToSave();
        s.Potions["rock_crusher"] = World.TicksPerMinute; // how v0.0.3 stored a potion
        var w = World.FromSave(Persist.Deserialize(Persist.Serialize(s)));
        Check(w.Strength("rock_crusher") == 5f && w.PotionMinutesLeft("rock_crusher", 5f) == 1, "an old potion loads at its old strength (x5)");
    }

    static void ResearchWorks()
    {
        var w = World.New("t", "normal", false, 1);
        var r = Defs.Researches[0];
        w.MilestoneIndex = 2;
        foreach (var (item, n) in r.Cost) w.Storage[item] = n;
        Check(!w.StartResearch(r.Id), "no lab, no research");
        foreach (var (item, n) in Defs.Buildings["lab"].Cost) w.Storage[item] = n;
        Check(w.Place("lab", new(5, 5), 0) != null, "the lab can be placed after milestone 2");
        foreach (var (item, n) in r.Cost) w.Storage[item] = n;
        Check(!w.IsUnlocked(r.Id) && w.StartResearch(r.Id), "research starts with a lab and the items");
        Check(r.Cost.All(c => w.Storage.GetValueOrDefault(c.Item) == 0), "the cost came out of storage");
        for (int i = 0; i < r.Ticks / 2; i++) w.Step();
        var b = World.FromSave(Persist.Deserialize(Persist.Serialize(w.ToSave())));
        Check(b.Researching == r.Id && b.ResearchProgress == w.ResearchProgress, "research in progress survives a save");
        for (int i = 0; i < r.Ticks; i++) w.Step();
        Check(w.Researching == null && w.IsUnlocked(r.Id), "research finishes and unlocks its recipe");
        Check(World.FromSave(Persist.Deserialize(Persist.Serialize(w.ToSave()))).IsUnlocked(r.Id), "finished research survives a save");
        foreach (var re in Defs.Researches) Check(Defs.Recipes.Any(x => x.Unlock == re.Id), $"{re.Id} unlocks no recipe");
    }

    static void RecentlyUsed()
    {
        var w = World.New("t", "normal", false, 1);
        foreach (var k in new[] { "a", "b", "c", "d", "e", "f", "c" }) w.Used("items", k);
        w.Used("builds", "x");
        Check(string.Join(",", w.Recent["items"]) == "c,f,e,d,b", $"items history is {string.Join(",", w.Recent["items"])}");
        var b = World.FromSave(Persist.Deserialize(Persist.Serialize(w.ToSave())));
        Check(string.Join(",", b.Recent["items"]) == "c,f,e,d,b" && b.Recent["builds"][0] == "x", "history survives a save");
        var old = Persist.Deserialize("{\"Version\":1,\"Name\":\"old\",\"Seed\":1}");
        Check(World.FromSave(old).Recent.Count == 0, "a save without history loads");
    }

    static void Slots()
    {
        Check(World.SlotTable.Sum(x => x.Percent) == 100 && World.SlotTable.Sum(x => x.Tenths * x.Percent) == 952, "the table sums to 100% and returns 95.2%");
        var w = World.New("t", "normal", false, 1);
        w.Luck = new Random(12345);
        double Return(long bet, int spins)
        {
            long back = 0;
            for (int i = 0; i < spins; i++)
            {
                w.Coins = bet;
                var r = w.Spin(bet).Value;
                Check(r.Payout == bet * r.Tenths / 10 && w.Coins == r.Payout, $"bet {bet} at {r.Tenths} tenths paid {r.Payout}, coins {w.Coins}");
                back += r.Payout;
            }
            return back / (double)(bet * spins);
        }
        double big = Return(1000, 200_000), one = Return(1, 100_000);
        Check(Math.Abs(big - 0.952) < 0.01, $"200000 spins should return about 95.2%, got {big:P2}");
        Check(one < 1, $"a bet of 1 must never pay on average, got {one:P2}");
        Check(w.CoinsEarned == 0 && w.Session.Coins == 0 && w.PerMinute(World.CoinKey) == 0, "winnings are not earnings");
        w.Coins = 5;
        Check(w.Spin(0) == null && w.Spin(-1) == null && w.Spin(6) == null && w.Coins == 5, "only 1 up to all your coins can be bet");
        for (int i = 0; i < 2000; i++)
        {
            w.Coins = World.MaxCoins;
            var r = w.Spin(World.MaxCoins).Value;
            Check(r.Payout >= 0 && w.Coins >= 0 && w.Coins <= World.MaxCoins, $"huge bets overflow: {r.Payout}, coins {w.Coins}");
        }
    }

    static void ItemGamble()
    {
        Check(World.GambleChance("iron_ore", 5, "sulfur", 2) == 0.25, "5 iron ore for 2 sulfur is 25%");
        var w = World.New("t", "normal", false, 1);
        Check(w.CanMake("iron_ore") && w.CanMake("iron_plate") && !w.CanMake("gear") && !w.CanMake("sulfur") && !w.CanMake("sky_beacon"), "a new factory can only win what it can make");
        w.Luck = new Random(7);
        var need = w.CurrentMilestone.Need[0].Item; // winning it must not count for the milestone
        w.AddStorage("iron_ore", 1_000_000);
        long had = w.Storage.GetValueOrDefault(need), wins = 0;
        const int tries = 100_000;
        for (int i = 0; i < tries; i++) if (w.Gamble("iron_ore", 3, need, 4) == true) wins++;
        Check(Math.Abs(wins / (double)tries - 0.25) < 0.01, $"3 ore for 4 plates (25%) won {wins} of {tries}");
        Check(w.Storage["iron_ore"] == 1_000_000 - 3 * tries && w.Storage.GetValueOrDefault(need) == had + 4 * wins, "the stake is always gone and each win lands in storage");
        Check(w.MilestoneIndex == 0 && w.Delivered.Count == 0 && w.Session.Delivered == 0 && w.Session.Made == 0 && w.CoinsEarned == 0, "a win is not a delivery, production or earnings");
        long ore = w.Storage["iron_ore"];
        Check(w.Gamble("iron_ore", 96, "iron_plate", 33) == null && w.CanGamble("iron_ore", 95, "brick", 25), "above 95% is locked, 95% is allowed");
        Check(w.Gamble("iron_ore", ore + 1, "iron_plate", World.MaxGambleCount) == null && w.Gamble("iron_ore", 1, "sky_beacon", 1) == null
            && w.Gamble("iron_ore", 0, "iron_plate", 1) == null && w.Gamble("iron_ore", 1, "water", 1) == null && w.Storage["iron_ore"] == ore, "a gamble that isn't allowed takes nothing");
        var s = World.New("t", "sandbox", false, 1);
        s.AddStorage("iron_ore", 5);
        Check(s.CanGamble("iron_ore", 5, "sulfur", 2), "sandbox gambles the same way");
    }

    static void NewUpgrades()
    {
        var w = World.New("t", "normal", false, 1);
        w.Upgrades["sell_price"] = 5;
        w.Storage["iron_plate"] = 150;
        w.AutoSell.Add("iron_plate");
        for (int i = 0; i < 20; i++) w.Step();
        Check(w.Coins == 450, $"+50% deals on 100 plates at 3c should pay 450, got {w.Coins}");
        w.Upgrades["power"] = 5;
        Check(Mathf.Abs(w.GeneratorKW - 2 * Defs.GeneratorKW) < 0.01f, "5 generator upgrades double the output");
        foreach (var u in Defs.Upgrades) Check(Defs.UpgradeCost(u, u.Max - 1) > 0, $"{u.Id} top level cost overflows");
        var deals = Array.Find(Defs.Upgrades, x => x.Id == "sell_price");
        Check(Defs.UpgradeCost(deals, 9) == 150L << 9 && Defs.UpgradeCost(deals, 11) > Defs.UpgradeCost(deals, 10) && Defs.UpgradeCost(deals, 5000) > 0, "Better Deals keeps getting dearer without overflowing");
    }

    static void SignalGates()
    {
        var w = Sandbox();
        // One gate in the middle, facing right. Its inputs are fed by NOT gates: an empty back gives 15, a fed back 0.
        var left = new Vector2I(10, 9); var right = new Vector2I(10, 11); var back = new Vector2I(9, 10); var front = new Vector2I(11, 10);
        w.Place("signal_wire", front, 0);
        var inserter = (Inserter)w.Place("inserter", new(12, 10), 0);
        void Run() { for (int i = 0; i < 4; i++) w.Step(); }
        foreach (var (type, want) in new[] { ("and_gate", new[] { 0, 0, 0, 15 }), ("or_gate", new[] { 0, 15, 15, 15 }), ("xor_gate", new[] { 0, 15, 15, 0 }) })
            for (int bits = 0; bits < 4; bits++)
            {
                foreach (var t in new[] { left, right, new Vector2I(10, 8), new Vector2I(10, 12), new Vector2I(10, 10) }) w.Remove(t);
                w.Place("signal_wire", left, 0); w.Place("signal_wire", right, 0);
                if ((bits & 1) != 0) w.Place("not_gate", new(10, 8), 1); // points down into the left wire
                if ((bits & 2) != 0) w.Place("not_gate", new(10, 12), 3); // points up into the right wire
                w.Place(type, new(10, 10), 0);
                Run();
                Check(w.SignalAt(front) == want[bits], $"{type} with inputs {bits} gave {w.SignalAt(front)}, want {want[bits]}");
                Check(w.SwitchedOff(inserter) == (want[bits] == 0), $"{type} with inputs {bits}: wrong inserter state");
            }
        foreach (var t in new[] { left, right, new Vector2I(10, 8), new Vector2I(10, 12), new Vector2I(10, 10) }) w.Remove(t);
        w.Place("not_gate", new(10, 10), 0);
        Run();
        Check(w.SignalAt(front) == 15, "NOT with nothing behind sends 15");
        w.Place("signal_wire", back, 0);
        w.Place("not_gate", new(8, 10), 0);
        Run();
        Check(w.SignalAt(back) == 15 && w.SignalAt(front) == 0, "NOT with a signal behind sends 0");

        var s = Sandbox();
        var belt = (Belt)s.Place("belt", new(10, 10), 1);
        s.Place("item_sensor", new(11, 10), 0);
        s.Place("signal_wire", new(12, 10), 0);
        s.Step(); s.Step();
        Check(s.SignalAt(new(12, 10)) == 0, "sensor on an empty belt sends nothing");
        belt.Accept(s, "iron_ore", new(10, 9));
        s.Step(); s.Step();
        Check(s.SignalAt(new(12, 10)) == 15, "sensor sees the item on the belt");
    }

    static void SignalSwitch()
    {
        var w = Sandbox();
        var from = (Chest)w.Place("chest", new(10, 10), 0);
        var arm = (Inserter)w.Place("inserter", new(11, 10), 0);
        var to = (Chest)w.Place("chest", new(12, 10), 0);
        from.Inv["gear"] = 50;
        for (int i = 0; i < 60; i++) w.Step();
        Check(to.Count > 0 && !w.SwitchedOff(arm), "an inserter without a wire works as before");
        w.Place("signal_wire", new(11, 11), 0);
        int moved = to.Count; float at = arm.Arm;
        for (int i = 0; i < 60; i++) w.Step();
        Check(to.Count == moved && arm.Arm == at, "a wire without a signal stops the inserter where it is");
        w.Place("not_gate", new(11, 12), 3); // points up into the wire, nothing behind: always 15
        for (int i = 0; i < 60; i++) w.Step();
        Check(to.Count > moved, "the signal starts it again");

        // A NOT gate fed by its own output: the wire goes round from its front to its back.
        w.Place("not_gate", new(20, 20), 0);
        foreach (var t in new Vector2I[] { new(21, 20), new(21, 21), new(20, 21), new(19, 21), new(19, 20) }) w.Place("signal_wire", t, 0);
        int on = 0;
        for (int i = 0; i < 100; i++) { w.Step(); if (w.SignalAt(new(21, 20)) == 15) on++; }
        Check(on is > 20 and < 80, $"a NOT loop blinks instead of hanging, on {on} of 100 ticks");

        var back = World.FromSave(Persist.Deserialize(Persist.Serialize(w.ToSave())));
        for (int i = 0; i < 25; i++)
        {
            w.Step(); back.Step();
            Check(w.SignalAt(new(21, 20)) == back.SignalAt(new(21, 20)), $"loaded loop differs after {i + 1} ticks");
        }
    }

    static void SignalDecay()
    {
        void Run(World x) { for (int i = 0; i < 5; i++) x.Step(); }
        var w = Sandbox();
        var lever = (Switch)w.Place("lever", new(10, 10), 0); // faces right
        for (int x = 11; x <= 26; x++) w.Place("signal_wire", new(x, 10), 0);
        var belt = w.Place("belt", new(26, 11), 0);
        lever.Press();
        Run(w);
        Check(w.SignalAt(new(11, 10)) == 15 && w.SignalAt(new(25, 10)) == 1 && w.SignalAt(new(26, 10)) == 0, "the signal drops by 1 per wire, 0 after 15 wires");
        Check(w.SwitchedOff(belt), "a belt past the end of the signal stops");
        w.Remove(new(18, 10));
        w.Place("repeater", new(18, 10), 0);
        Run(w);
        Check(w.SignalAt(new(19, 10)) == 15 && w.SignalAt(new(26, 10)) == 8 && !w.SwitchedOff(belt), "a repeater brings it back to 15");
        var back = World.FromSave(Persist.Deserialize(Persist.Serialize(w.ToSave())));
        Run(back);
        Check(back.SignalAt(new(26, 10)) == 8, "a repeater survives a save");

        // A lever on the left drives the crossing left-right into a repeater, one above drives it up-down.
        var c = Sandbox();
        var h = (Switch)c.Place("lever", new(10, 10), 0);
        c.Place("signal_wire", new(11, 10), 0);
        c.Place("wire_crossing", new(12, 10), 0);
        c.Place("repeater", new(13, 10), 0); // reads the crossing from its left
        c.Place("signal_wire", new(14, 10), 0);
        var v = (Switch)c.Place("lever", new(12, 7), 1); // faces down
        foreach (var t in new Vector2I[] { new(12, 8), new(12, 9), new(12, 11) }) c.Place("signal_wire", t, 0);
        h.Press();
        Run(c);
        Check(c.SignalAt(new(12, 10), Vector2I.Right) == 14 && c.SignalAt(new(14, 10)) == 15 && c.SignalAt(new(12, 11)) == 0, "left-right goes through the crossing without leaking up-down");
        h.Press(); v.Press();
        Run(c);
        Check(c.SignalAt(new(12, 11)) == 12 && c.SignalAt(new(14, 10)) == 0 && c.SignalAt(new(11, 10)) == 0, "up-down goes through without leaking left-right");
    }

    static void SignalParts()
    {
        // Repeater with delay 4: the wire after it turns on 8 ticks after the wire before it.
        var w = Sandbox();
        var lever = (Switch)w.Place("lever", new(10, 10), 0);
        w.Place("signal_wire", new(11, 10), 0);
        var rep = (Repeater)w.Place("repeater", new(12, 10), 0);
        w.Place("signal_wire", new(13, 10), 0);
        rep.Delay = 4;
        w.Step(); w.Step();
        lever.Press();
        int tIn = -1, tOut = -1;
        for (int i = 0; i < 40 && tOut < 0; i++)
        {
            w.Step();
            if (tIn < 0 && w.SignalAt(new(11, 10)) > 0) tIn = i;
            if (w.SignalAt(new(13, 10)) > 0) tOut = i;
        }
        Check(tOut - tIn == 8, $"a delay-4 repeater takes 8 ticks, took {tOut - tIn}");
        // A lever into a repeater facing up into rep's side locks it on. No wire needed between parts.
        var lockLever = (Switch)w.Place("lever", new(12, 12), 3);
        w.Place("repeater", new(12, 11), 3);
        lockLever.Press();
        for (int i = 0; i < 6; i++) w.Step();
        lever.Press(); // off, but rep is locked
        for (int i = 0; i < 20; i++) w.Step();
        Check(rep.Locked(w) && w.SignalAt(new(13, 10)) == 15, "a locked repeater keeps sending");
        lockLever.Press();
        for (int i = 0; i < 20; i++) w.Step();
        Check(!rep.Locked(w) && w.SignalAt(new(13, 10)) == 0, "unlocked, it follows its input again");

        // Comparator: a chest behind gives 1..15 by fill; a side signal beats it or is taken off it.
        var c = Sandbox();
        var chest = (Chest)c.Place("chest", new(10, 10), 0);
        var cmp = (Comparator)c.Place("comparator", new(11, 10), 0);
        c.Place("signal_wire", new(12, 10), 0);
        void Run(World x) { for (int i = 0; i < 4; i++) x.Step(); }
        Run(c);
        Check(c.SignalAt(new(12, 10)) == 0, "an empty chest gives 0");
        chest.Inv["gear"] = Chest.Cap / 2;
        Run(c);
        Check(c.SignalAt(new(12, 10)) == 8, $"a half-full chest gives 8, got {c.SignalAt(new(12, 10))}");
        c.Place("signal_block", new(11, 7), 0);
        c.Place("signal_wire", new(11, 8), 0);
        c.Place("signal_wire", new(11, 9), 0); // 14 into the comparator's side
        Run(c);
        Check(c.SignalAt(new(12, 10)) == 0, "compare: a stronger side blocks it");
        chest.Inv["gear"] = Chest.Cap;
        Run(c);
        Check(c.SignalAt(new(12, 10)) == 15, "compare: a full chest beats the side");
        cmp.Subtract = true;
        Run(c);
        Check(c.SignalAt(new(12, 10)) == 1, "subtract: 15 minus 14");
        var back = World.FromSave(Persist.Deserialize(Persist.Serialize(c.ToSave())));
        Run(back);
        Check(back.SignalAt(new(12, 10)) == 1, "a subtracting comparator survives a save");

        // Observer: watches a chest, pulses for 2 ticks when it changes, not while it stays the same.
        var o = Sandbox();
        var box = (Chest)o.Place("chest", new(10, 10), 0);
        o.Place("observer", new(11, 10), 0);
        o.Place("signal_wire", new(12, 10), 0);
        int on = 0;
        for (int i = 0; i < 10; i++) { o.Step(); if (o.SignalAt(new(12, 10)) > 0) on++; }
        Check(on == 0, "an unchanged chest: no pulse");
        box.Inv["gear"] = 5;
        for (int i = 0; i < 10; i++) { o.Step(); if (o.SignalAt(new(12, 10)) > 0) on++; }
        Check(on == 2, $"one change: a 2-tick pulse, got {on}");

        // A signal block feeds every wire around it, and a lamp right next to it.
        var b = Sandbox();
        b.Place("signal_block", new(10, 10), 0);
        foreach (var d in Entity.Dirs) b.Place("signal_wire", new Vector2I(10, 10) + d, 0);
        var lamp = b.Place("signal_lamp", new(11, 11), 0);
        var beside = b.Place("signal_lamp", new(8, 10), 0); // next to the left wire only
        b.Step(); b.Step();
        Check(Entity.Dirs.All(d => b.SignalAt(new Vector2I(10, 10) + d) == 15) && b.SignalNear(lamp.Pos) == 15 && b.SignalNear(beside.Pos) == 15, "a signal block sends 15 every way");
    }

    static void Pistons()
    {
        void Run(World x) { for (int i = 0; i < 4; i++) x.Step(); }
        foreach (var type in new[] { "piston", "sticky_piston" })
        {
            var w = Sandbox();
            var lever = (Switch)w.Place("lever", new(9, 10), 0); // points straight into the piston
            var piston = (Piston)w.Place(type, new(10, 10), 0);
            var a = (Chest)w.Place("chest", new(11, 10), 0);
            var b = (Chest)w.Place("chest", new(12, 10), 0);
            a.Inv["gear"] = 7;
            lever.Press();
            Run(w);
            Check(piston.Extended && w.At(new(12, 10)) == a && w.At(new(13, 10)) == b && w.At(new(11, 10)) == null && a.Inv["gear"] == 7,
                $"{type}: pushes both chests 1 tile, keeping what is inside");
            Run(w);
            Check(w.At(new(13, 10)) == b, $"{type}: pushes only once while on");
            var back = World.FromSave(Persist.Deserialize(Persist.Serialize(w.ToSave())));
            Check(((Piston)back.At(new(10, 10))).Extended && back.At(new(12, 10)) is Chest, $"{type}: survives a save");
            lever.Press();
            Run(w);
            bool sticky = type == "sticky_piston";
            Check(!piston.Extended && w.At(new(13, 10)) == b && (sticky ? w.At(new(11, 10)) == a : w.At(new(12, 10)) == a),
                $"{type}: {(sticky ? "pulls the first chest back" : "leaves the chests where they are")}");
        }

        var l = Sandbox();
        var lv = (Switch)l.Place("lever", new(9, 10), 0);
        var pl = (Piston)l.Place("piston", new(10, 10), 0);
        for (int x = 11; x <= 23; x++) l.Place("chest", new(x, 10), 0); // 13 in a row: 1 too many
        lv.Press();
        Run(l);
        Check(!pl.Extended && l.At(new(11, 10)) is Chest && l.At(new(24, 10)) == null, "13 in a row are too many to push");
        l.Remove(new(23, 10));
        Run(l);
        Check(pl.Extended && l.At(new(23, 10)) is Chest && l.At(new(11, 10)) == null, "12 move, as soon as the row is short enough");
    }

    static void Switches()
    {
        var w = Sandbox();
        var lever = (Switch)w.Place("lever", new(10, 10), 0);
        w.Place("signal_wire", new(11, 10), 0);
        var lamp = w.Place("signal_lamp", new(12, 10), 0);
        void Run(World x, int n) { for (int i = 0; i < n; i++) x.Step(); }
        Run(w, 5);
        Check(w.SignalNear(lamp.Pos) == 0, "an untouched lever is off");
        lever.Press();
        Run(w, 60);
        Check(w.SignalNear(lamp.Pos) == 15, "a lever stays on");
        var back = World.FromSave(Persist.Deserialize(Persist.Serialize(w.ToSave())));
        Run(back, 2);
        Check(back.SignalNear(lamp.Pos) == 15 && ((Switch)back.At(new(10, 10))).On, "a lever is still on after loading");
        Check(((Switch)w.Place("lever", new(30, 30), 0, config: lever.Config)).On, "a copied lever keeps its position");
        lever.Press();
        Run(w, 3);
        Check(w.SignalNear(lamp.Pos) == 0, "a second click switches it off");

        w.Remove(new(10, 10));
        var button = (Switch)w.Place("button", new(10, 10), 0);
        button.Press();
        int on = 0;
        for (int i = 0; i < 60; i++) { w.Step(); if (w.SignalNear(lamp.Pos) > 0) on++; }
        Check(on == Defs.ButtonTicks && !button.On, $"a button pulses for {Defs.ButtonTicks} ticks, got {on}");
        button.Press();
        Run(w, 5);
        var half = World.FromSave(Persist.Deserialize(Persist.Serialize(w.ToSave())));
        Check(((Switch)half.At(new(10, 10))).Left == button.Left && button.Left > 0, "a pressed button keeps its time through a save");
    }

    static void SwitchOffMachines()
    {
        // source -> three belts -> chest, one per kind of carrier in the middle; the wire sits beside the middle piece.
        foreach (var kind in new[] { "belt", "splitter", "tunnel in", "tunnel out" })
        {
            var w = Sandbox();
            ((ItemSource)w.Place("source", new(0, 10), 0)).Item = "gear";
            w.Place("belt", new(1, 10), 0);
            Entity mid;
            if (kind.StartsWith("tunnel"))
            {
                var a = w.Place("tunnel", new(2, 10), 0); var b = w.Place("tunnel", new(4, 10), 0);
                mid = kind == "tunnel in" ? a : b;
                w.Place("belt", new(5, 10), 0);
            }
            else
            {
                mid = w.Place(kind, new(2, 10), 0);
                for (int x = 3; x <= 5; x++) w.Place("belt", new(x, 10), 0);
            }
            var chest = (Chest)w.Place("chest", new(6, 10), 0);
            for (int i = 0; i < 100; i++) w.Step();
            Check(chest.Count > 0, $"{kind}: the line runs without a wire");
            var wire = mid.Pos + new Vector2I(0, 1);
            w.Place("signal_wire", wire, 0);
            for (int i = 0; i < 100; i++) w.Step(); // what is already past the stopped piece arrives
            int arrived = chest.Count;
            int Held() { var all = new List<string>(); foreach (var e in w.Entities) if (e is not Chest) e.Contents(all); return all.Count; }
            int held = Held();
            for (int i = 0; i < 100; i++) w.Step();
            Check(chest.Count == arrived && Held() == held, $"{kind}: nothing moves past a stopped piece ({arrived} -> {chest.Count}, held {held} -> {Held()})");
            w.Place("lever", wire + new Vector2I(0, 1), 3);
            ((Switch)w.At(wire + new Vector2I(0, 1))).Press();
            for (int i = 0; i < 100; i++) w.Step();
            Check(chest.Count > arrived, $"{kind}: the signal starts the line again");
        }

        // Locking one splitter output: stop the belt on it, with the wire two tiles from the splitter.
        var l = Sandbox();
        ((ItemSource)l.Place("source", new(8, 10), 0)).Item = "gear";
        l.Place("belt", new(9, 10), 0);
        var split = l.Place("splitter", new(10, 10), 0);
        l.Place("belt", new(11, 10), 0); var ahead = (Chest)l.Place("chest", new(12, 10), 0);
        l.Place("belt", new(10, 11), 1); l.Place("belt", new(10, 12), 1); var right = (Chest)l.Place("chest", new(10, 13), 0);
        l.Place("belt", new(10, 9), 3); var left = (Chest)l.Place("chest", new(10, 8), 0);
        l.Place("signal_wire", new(9, 12), 0); // beside the second right belt only
        for (int i = 0; i < 300; i++) l.Step();
        Check(!l.SwitchedOff(split) && right.Count == 0 && ahead.Count > 20 && left.Count > 20, $"a stopped output belt locks that output only: ahead {ahead.Count}, right {right.Count}, left {left.Count}");

        var s = Sandbox();
        s.ForcedOre[new(10, 10)] = "iron_ore";
        var miner = (Miner)s.Place("miner", new(10, 10), 0);
        var furnace = (Furnace)s.Place("furnace", new(20, 10), 0);
        for (int i = 0; i < 5; i++) furnace.Accept(s, "iron_ore", new(19, 10));
        var asm = (Assembler)s.Place("assembler", new(30, 10), 0, config: "gear");
        asm.Inv["iron_plate"] = 4;
        var pipe = (Pipe)s.Place("pipe", new(41, 10), 0);
        var pump = s.Place("pump", new(40, 10), 0);
        for (int i = 0; i < 5; i++) s.Step();
        foreach (var e in new Entity[] { miner, furnace, asm, pump }) s.Place("signal_wire", e.Pos + new Vector2I(0, 1), 0);
        var net = s.FluidOf(pipe);
        float ore = miner.Progress, smelt = furnace.Progress, craft = asm.Progress, water = net.Amount;
        for (int i = 0; i < 100; i++) s.Step();
        Check(miner.Progress == ore && furnace.Progress == smelt && asm.Progress == craft && s.FluidOf(pipe).Amount == water, "stopped machines keep their progress");
        Check(new Entity[] { miner, furnace, asm, pump }.All(e => s.SwitchedOff(e) && e.Status == null), "stopped machines show no bottleneck");
        Check(furnace.CanAccept(s, "iron_ore", new(19, 10)), "a stopped machine still takes input");
        Check(!s.SwitchedOff(s.Place("chest", new(20, 11 + 1), 0)) && !s.SwitchedOff(s.Place("generator", new(30, 12), 0)), "chests and generators can't be switched off");
    }

    static World Reload(World w) => World.FromSave(Persist.Deserialize(Persist.Serialize(w.ToSave())));

    static void FillSensor()
    {
        var w = Sandbox();
        var chest = (Chest)w.Place("chest", new(10, 10), 0);
        var s = (LevelSensor)w.Place("level_sensor", new(11, 10), 0);
        w.Place("signal_wire", new(12, 10), 0);
        bool On(int items)
        {
            chest.Inv.Clear();
            if (items > 0) chest.Inv["gear"] = items;
            w.Step(); w.Step();
            return w.SignalAt(new(12, 10)) == 15;
        }
        Check(s.Level == 100 && !On(199) && On(200), "a new sensor means full");
        foreach (var (level, first) in new[] { (0, 1), (25, 50), (50, 100), (75, 150), (100, 200) })
        {
            s.Level = level;
            Check(!On(first - 1) && On(first), $"level {level} starts at {first} items");
        }
        // With a limit the chest refuses more long before 200, so one item at the limit is full.
        s.Level = 100;
        chest.Limit = 50;
        Check(!On(49) && On(50), "a chest at its limit counts as full");
        chest.Limit = 0;
        s.Level = 25;
        Check(((LevelSensor)w.Place("level_sensor", new(30, 30), 0, config: s.Config)).Level == 25, "a copy keeps the level");
        var loaded = Reload(w);
        Check(((LevelSensor)loaded.At(new(11, 10))).Level == 25, "the level survives a save");
        s.Level = 0;
        Check(((LevelSensor)Reload(w).At(new(11, 10))).Level == 0, "Not empty survives a save");

        // Everything else it can read, each just below and at full.
        float? Of(Entity target)
        {
            var sensor = (LevelSensor)w.Place("level_sensor", target.Pos + Vector2I.Right, 0);
            return sensor.Measure(w);
        }
        var furnace = (Furnace)w.Place("furnace", new(10, 20), 0);
        furnace.Out = "iron_plate"; furnace.OutN = 5;
        Check(Of(furnace) == 0.5f, "furnace output half full");
        var asm = (Assembler)w.Place("assembler", new(10, 22), 0, config: "gear_bulk"); // two per batch, room for ten
        asm.OutN = 9;
        Check(Of(asm) == 1, "an assembler is full once the next batch no longer fits");
        var gen = (Generator)w.Place("generator", new(10, 24), 0);
        gen.Fuel = Generator.FuelCap;
        Check(Of(gen) == 1, "generator full of coal");
        var acc = (Accumulator)w.Place("accumulator", new(10, 26), 0);
        acc.Stored = Defs.AccumulatorKJ / 4;
        Check(Of(acc) == 0.25f, "accumulator a quarter full");
        var tank = (Pipe)w.Place("tank", new(10, 28), 0);
        var gauge = (LevelSensor)w.Place("level_sensor", new(11, 28), 0);
        Check(gauge.Measure(w) == 0 && gauge.Read(w) == 0, "an empty tank");
        w.Place("pump", new(9, 28), 0);
        for (int i = 0; i < 2100; i++) w.Step();
        Check(gauge.Measure(w) == 1 && gauge.Out == 15, $"a pumped-up tank counts as full, got {gauge.Measure(w)}");
        Check(((LevelSensor)w.Place("level_sensor", new(50, 50), 0)).Measure(w) == null, "nothing behind: nothing to measure");
    }

    static void HubSensorWorks()
    {
        var w = Sandbox();
        var s = (HubSensor)w.Place("hub_sensor", new(10, 10), 0);
        w.Place("signal_wire", new(11, 10), 0);
        bool On() { w.Step(); w.Step(); return w.SignalAt(new(11, 10)) == 15; }
        Check(!On(), "without an item it sends nothing");
        foreach (var item in new[] { "gear", "water" })
            foreach (int amount in Defs.HubAmounts)
            {
                s.Item = item;
                s.Amount = amount;
                w.Storage[item] = amount - 1;
                Check(!On(), $"{amount - 1} {item} is not enough for {amount}");
                w.Storage[item] = amount;
                Check(On(), $"{amount} {item} is enough");
            }
        s.Item = "gear";
        s.Amount = 1000;
        var copy = (HubSensor)w.Place("hub_sensor", new(30, 30), 0, config: s.Config);
        Check(copy.Item == "gear" && copy.Amount == 1000, "a copy keeps item and amount");
        var loaded = (HubSensor)Reload(w).At(new(10, 10));
        Check(loaded.Item == "gear" && loaded.Amount == 1000, "item and amount survive a save");
        s.Item = null;
        var blank = (HubSensor)Reload(w).At(new(10, 10));
        Check(blank.Item == null && blank.Amount == 1000, "no item survives a save too");
    }

    static void Delays()
    {
        var w = Sandbox();
        var button = (Switch)w.Place("button", new(10, 10), 0);
        w.Place("signal_wire", new(11, 10), 0);
        w.Place("delay", new(12, 10), 0);
        w.Place("signal_wire", new(13, 10), 0);
        for (int i = 0; i < 5; i++) w.Step();
        button.Press();
        var back = (World)null;
        int inAt = -1, outAt = -1, outFor = 0;
        var cur = w;
        for (int i = 0; i < 100; i++)
        {
            if (i == 30) cur = back = Reload(w); // reload while the pulse is inside the delay or leaving it
            cur.Step();
            if (inAt < 0 && cur.SignalAt(new(11, 10)) > 0) inAt = i;
            if (cur.SignalAt(new(13, 10)) == 0) continue;
            if (outAt < 0) outAt = i;
            outFor++;
        }
        Check(back != null && outAt - inAt == Defs.DelayTicks, $"the pulse comes out {Defs.DelayTicks} ticks later, got {outAt - inAt}");
        Check(outFor == Defs.ButtonTicks, $"the pulse keeps its length of {Defs.ButtonTicks} ticks, got {outFor}");

        // A reload while the whole pulse is still waiting inside.
        button = (Switch)w.Place("button", new(10, 20), 0);
        w.Place("signal_wire", new(11, 20), 0);
        w.Place("delay", new(12, 20), 0);
        w.Place("delay", new(14, 20), 0);
        w.Place("signal_wire", new(13, 20), 0);
        w.Place("signal_wire", new(15, 20), 0);
        for (int i = 0; i < 5; i++) w.Step();
        button.Press();
        for (int i = 0; i < 10; i++) w.Step();
        var loaded = Reload(w);
        int on = 0, first = -1;
        for (int i = 0; i < 100; i++)
        {
            w.Step(); loaded.Step();
            Check(w.SignalAt(new(15, 20)) == loaded.SignalAt(new(15, 20)), $"two chained delays differ {i + 1} ticks after loading");
            if (loaded.SignalAt(new(15, 20)) > 0) { on++; if (first < 0) first = i; }
        }
        Check(on == Defs.ButtonTicks && first > Defs.DelayTicks, $"two delays in a row add up, pulse {on} ticks, first after {first}");

        // A clock: NOT -> wire -> delay -> wire back round into the NOT's back.
        var c = Sandbox();
        c.Place("not_gate", new(10, 10), 0);
        c.Place("delay", new(10, 12), 2);
        foreach (var t in new Vector2I[] { new(11, 10), new(11, 11), new(11, 12), new(9, 12), new(9, 11), new(9, 10) }) c.Place("signal_wire", t, 0);
        var runs = new List<int>();
        bool lit = false;
        for (int i = 0, since = 0; i < 400; i++, since++)
        {
            c.Step();
            if (c.SignalAt(new(11, 10)) > 0 == lit) continue;
            lit = !lit; runs.Add(since); since = 0;
        }
        Check(runs.Count > 10 && runs.Skip(1).All(n => n == Defs.DelayTicks + 1), $"NOT plus delay blinks evenly, {Defs.DelayTicks + 1} ticks each way: {string.Join(",", runs)}");
    }

    static void Latches()
    {
        var w = Sandbox();
        var set = (Switch)w.Place("lever", new(8, 10), 0);
        w.Place("signal_wire", new(9, 10), 0);
        w.Place("latch", new(10, 10), 0);
        var output = new Vector2I(11, 10);
        w.Place("signal_wire", output, 0);
        var resets = new Switch[2];
        for (int side = 0; side < 2; side++)
        {
            int dy = side == 0 ? 1 : -1;
            w.Place("signal_wire", new(10, 10 + dy), 0);
            resets[side] = (Switch)w.Place("lever", new(10, 10 + 2 * dy), side == 0 ? 3 : 1);
        }
        void Run() { for (int i = 0; i < 4; i++) w.Step(); }
        Run();
        Check(w.SignalAt(output) == 0, "a new latch is off");
        foreach (var reset in resets)
        {
            set.Press(); Run();
            set.Press(); Run();
            Check(w.SignalAt(output) == 15, "it stays on after the set signal is gone");
            var loaded = Reload(w);
            for (int i = 0; i < 4; i++) loaded.Step();
            Check(loaded.SignalAt(output) == 15, "it is still on after loading");
            reset.Press(); Run();
            reset.Press(); Run();
            Check(w.SignalAt(output) == 0, "it stays off after a reset from either side");
        }
        resets[0].Press(); set.Press(); Run();
        Check(w.SignalAt(output) == 0, "reset wins over set");
    }

    // Pass "--legacy <dir>" with copies of real saves to check they still load (never the live save folder).
    static void LegacySaves()
    {
        var args = OS.GetCmdlineUserArgs();
        int i = Array.IndexOf(args, "--legacy");
        if (i < 0 || i + 1 >= args.Length) { GD.Print("       (no --legacy folder given, skipped)"); return; }
        int n = 0;
        foreach (var f in System.IO.Directory.GetFiles(args[i + 1], "*.json"))
        {
            var s = Persist.Deserialize(System.IO.File.ReadAllText(f));
            var w = World.FromSave(s);
            Check(w.Entities.Count == s.Entities.Count, $"{f}: lost buildings on load");
            for (int k = 0; k < 300; k++) w.Step();
            n++;
        }
        Check(n > 0, "no saves found in the --legacy folder");
    }
}

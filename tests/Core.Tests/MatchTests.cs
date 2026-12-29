using System;
using System.Linq;
using RaccoonRush.Core;
using Xunit;

public class MatchTests
{
    static readonly PlayerInput Idle = new PlayerInput();

    /// <summary>Two players, nothing lying around, so each test sets up only what it needs.</summary>
    static Match Empty(Action<Rules> tweak = null, Twist twist = Twist.None)
    {
        var r = new Rules { LootCount = 0 }; tweak?.Invoke(r);
        var m = new Match(1, 2, r, new House(House.Suburban), twist); m.Pickups.Clear(); return m;
    }
    static void Run(Match m, float seconds, PlayerInput a = default, PlayerInput b = default)
    { for (int i = 0; i < seconds * Rules.TickRate; i++) m.Tick(new[] { a, b }); }
    static PlayerInput Go(float x, float y, bool dash = false, bool gadget = false) =>
        new PlayerInput { Move = new Vec2(x, y), Dash = dash, UseGadget = gadget };
    // Open garden along the top edge.
    static void FaceOff(Match m, float gap) { m.Players[0].Pos = new Vec2(10, 2); m.Players[1].Pos = new Vec2(10 + gap, 2); }

    [Fact] public void Every_floor_tile_can_be_reached_from_every_can()
    {
        var h = new House(House.Suburban);
        Assert.Equal(4, h.Cans.Count);
        foreach (var c in h.Cans) foreach (var s in h.IndoorFloor) Assert.True(h.PathLength(s, c) >= 0, $"{s} unreachable");
    }

    static string Text(House h) => string.Join("\n", Enumerable.Range(0, h.Height).Select(y => string.Concat(Enumerable.Range(0, h.Width).Select(x => h.Solid(x, y) ? '#' : '.'))));

    [Fact] public void Random_houses_are_varied_fair_and_fully_reachable()
    {
        var all = new System.Collections.Generic.HashSet<string>(); int fallback = 0; string standard = Text(new House(House.Suburban));
        for (ulong s = 1; s <= 2000; s++)
        {
            var h = HouseGenerator.Generate(s); string t = Text(h); all.Add(t); if (t == standard) fallback++;
            Assert.Equal(4, h.Cans.Count);
            // The bed's centre falls between two tiles, so left and right may differ by one step.
            var trips = h.Cans.Select(c => h.PathLength(c, h.Bed)).ToArray(); Assert.True(trips.Max() - trips.Min() <= 1);
            foreach (var c in h.Cans) foreach (var f in h.IndoorFloor) Assert.True(h.PathLength(f, c) >= 0);
            for (int y = 0; y < h.Height; y++) for (int x = 0; x < h.Width; x++)
                Assert.True(h.Solid(x, y) == h.Solid(h.Width - 1 - x, y) && h.Solid(x, y) == h.Solid(x, h.Height - 1 - y));
        }
        Assert.Equal(0, fallback); Assert.True(all.Count > 1900, $"only {all.Count} different houses in 2000");
    }

    [Fact] public void Same_seed_gives_the_same_house() =>
        Assert.Equal(Text(HouseGenerator.Generate(77)), Text(HouseGenerator.Generate(77)));

    [Fact] public void Heavier_loads_are_slower_and_louder()
    {
        Match Walk(int[] load)
        {
            var m = Empty(r => r.QuietPerSecond = 0); m.Players[0].Pos = new Vec2(8, 2);
            m.Players[0].Carried.AddRange(load); Run(m, 1, Go(1, 0)); return m;
        }
        Match light = Walk(new[] { 0 }), heavy = Walk(new[] { 5, 5 });
        Assert.True(heavy.Players[0].Pos.X < light.Players[0].Pos.X - 1);
        Assert.True(heavy.Noise > light.Noise * 2);
    }

    [Fact] public void Banking_scores_the_load_and_empties_the_paws()
    {
        var m = Empty(); m.Players[0].Carried.AddRange(new[] { 2, 3 }); Run(m, 0.05f);
        Assert.Equal(33, m.Players[0].Banked); Assert.Empty(m.Players[0].Carried);
    }

    [Fact] public void Tackle_drops_some_loot_and_then_protects_the_victim()
    {
        var m = Empty(); FaceOff(m, 1.2f); var v = m.Players[1]; v.Carried.AddRange(new[] { 0, 0, 0, 0 });
        m.Tick(new[] { Go(1, 0, dash: true), Idle }); Run(m, 0.2f);
        Assert.Equal(2, v.Carried.Count); Assert.True(v.Stun > 0); Assert.True(v.Protected > v.Stun);
        Assert.Equal(1, m.Players[0].Tackles);
    }

    [Fact] public void Pillow_hits_drop_one_item_and_push()
    {
        var m = Empty(); FaceOff(m, 4); m.Players[0].Held = Gadget.Pillow; var v = m.Players[1]; v.Carried.AddRange(new[] { 1, 1 });
        m.Tick(new[] { Go(1, 0, gadget: true), Idle }); Run(m, 0.6f);
        Assert.Single(v.Carried); Assert.True(v.Pos.X > 14.5f); Assert.Equal(Gadget.None, m.Players[0].Held);
    }

    [Fact] public void Without_a_gadget_you_throw_your_own_loot_and_it_stays_in_play()
    {
        var m = Empty(); FaceOff(m, 4); m.Players[0].Carried.Add(4);
        m.Tick(new[] { Go(1, 0, gadget: true), Idle }); Assert.Empty(m.Players[0].Carried);
        Run(m, 0.45f); Assert.Contains(m.Loot, l => l.Kind == 4);
    }

    [Fact] public void Aim_assist_never_shoots_backwards()
    {
        var m = Empty(); FaceOff(m, 4); m.Players[0].Held = Gadget.Pillow;
        m.Tick(new[] { Go(-1, 0, gadget: true), Idle }); Assert.True(m.Projectiles[0].Dir.X < -0.99f);
    }

    [Fact] public void Your_own_banana_gets_you_too()
    {
        var m = Empty(); var p = m.Players[0]; p.Pos = new Vec2(10, 2); p.Held = Gadget.BananaPeel;
        m.Tick(new[] { Go(0, 0, gadget: true), Idle }); Assert.Single(m.Traps); Run(m, 1);
        Assert.Equal(1, p.OwnTrapHits); Assert.Empty(m.Traps);
    }

    [Fact] public void Traps_are_refused_near_cans_and_limited_to_two()
    {
        var m = Empty(); var p = m.Players[0]; p.Held = Gadget.BananaPeel;
        m.Tick(new[] { Go(0, 0, gadget: true), Idle }); Assert.Empty(m.Traps); Assert.Equal(Gadget.BananaPeel, p.Held);
        for (int i = 0; i < 3; i++) { p.Pos = new Vec2(8 + 3 * i, 2); p.Held = Gadget.BananaPeel; m.Tick(new[] { Go(0, 0, gadget: true), Idle }); }
        Assert.Equal(2, m.Traps.Count); Assert.DoesNotContain(m.Traps, t => t.Pos.X < 9);
    }

    [Fact] public void Noise_wakes_the_human_who_takes_unbanked_loot_only()
    {
        var m = Empty(r => { r.QuietPerSecond = 0; r.PotsNoise = 100; }); var p = m.Players[0];
        p.Banked = 40; p.Pos = new Vec2(10, 2); p.Carried.Add(4);
        m.Traps.Add(new Trap { Owner = 1, Kind = Gadget.PotsOnString, Pos = p.Pos }); Run(m, 0.1f); Assert.True(m.Human.Awake);
        p.Protected = 0; m.Human.Pos = p.Pos; Run(m, 0.05f);
        Assert.Equal(1, p.TimesCaught); Assert.Empty(p.Carried); Assert.Equal(40, p.Banked);
        Run(m, 15); Assert.False(m.Human.Awake);
    }

    [Fact] public void A_banana_trips_the_human()
    {
        var m = Empty(r => { r.QuietPerSecond = 0; r.WakeAt = 0; }); Run(m, 0.05f);
        m.Traps.Add(new Trap { Owner = 0, Kind = Gadget.BananaPeel, Pos = m.Human.Pos }); Run(m, 0.05f);
        Assert.True(m.Human.Trip > 0);
    }

    [Fact] public void Golden_item_appears_once_and_match_ends_on_time()
    {
        var m = Empty(); int golden = 0, ticks = 0;
        while (!m.Over) { m.Tick(new[] { Idle, Idle }); ticks++; golden += m.Events.Count(e => e.Kind == EventKind.GoldenAppeared); }
        Assert.Equal(1, golden); Assert.Equal((int)(new Rules().MatchLength * Rules.TickRate), ticks);
    }

    [Fact] public void Hostile_input_cannot_break_speed_or_position()
    {
        var m = Empty(); m.Players[0].Pos = new Vec2(8, 2); Run(m, 1, Go(1e9f, 0)); Assert.InRange(m.Players[0].Pos.X, 12, 13.5f);
        Run(m, 0.1f, Go(float.NaN, float.PositiveInfinity)); Assert.False(float.IsNaN(m.Players[0].Pos.X));
    }

    static Match Throw(Gadget g, Action<Match> setup = null)
    {
        var m = Empty(); FaceOff(m, 4); m.Players[0].Held = g; setup?.Invoke(m);
        m.Tick(new[] { Go(1, 0, gadget: true), Idle }); Run(m, 0.6f); return m;
    }

    [Fact] public void Tomato_blinds_for_two_seconds_without_stopping_or_robbing()
    {
        var m = Throw(Gadget.Tomato, x => x.Players[1].Carried.Add(1)); var v = m.Players[1];
        Assert.True(v.Splat > 0); Assert.Equal(0, v.Stun); Assert.Single(v.Carried); Run(m, 2); Assert.Equal(0, v.Splat);
    }

    [Fact] public void Sock_cloud_slows_everyone_inside_then_clears()
    {
        var m = Throw(Gadget.StinkySock); Assert.Single(m.Clouds);
        var v = m.Players[1]; v.Pos = m.Clouds[0].Pos; float x = v.Pos.X; Run(m, 0.3f, b: Go(1, 0));
        Assert.InRange(v.Pos.X - x, 0.6f, 0.9f); Run(m, 5); Assert.Empty(m.Clouds);
    }

    [Fact] public void Glue_holds_longer_with_more_loot_and_never_robs()
    {
        float Held(params int[] load)
        {
            var m = Empty(); var p = m.Players[0]; p.Pos = new Vec2(10, 2); p.Carried.AddRange(load);
            m.Traps.Add(new Trap { Owner = 1, Kind = Gadget.GluePuddle, Pos = p.Pos }); Run(m, 0.05f);
            Assert.Equal(load.Length, p.Carried.Count); float s = p.Stuck; Vec2 at = p.Pos; Run(m, 0.3f, Go(1, 0)); Assert.Equal(at, p.Pos); return s;
        }
        Assert.True(Held(4, 4) > Held(0) + 0.5f);
    }

    [Fact] public void You_can_throw_while_glued()
    {
        var m = Empty(); FaceOff(m, 4); m.Players[0].Stuck = 1; m.Players[0].Held = Gadget.Pillow;
        m.Tick(new[] { Go(1, 0, gadget: true), Idle }); Assert.Single(m.Projectiles);
    }

    [Fact] public void Fake_loot_pops_on_grab_but_does_not_fool_the_human()
    {
        var m = Empty(r => r.QuietPerSecond = 0); var p = m.Players[0]; p.Pos = new Vec2(10, 2); p.Carried.AddRange(new[] { 1, 1 });
        m.Traps.Add(new Trap { Owner = 1, Kind = Gadget.FakeLoot, Look = 4, Pos = new Vec2(10.7f, 2) }); Run(m, 0.05f);
        Assert.True(p.Stun > 0); Assert.Single(p.Carried); Assert.Empty(m.Traps); Assert.True(m.Noise > 5);
        var h = Empty(r => { r.QuietPerSecond = 0; r.WakeAt = 0; }); Run(h, 0.05f);
        h.Traps.Add(new Trap { Owner = 0, Kind = Gadget.FakeLoot, Pos = h.Human.Pos }); Run(h, 0.05f); Assert.Single(h.Traps);
    }

    [Fact] public void Slippery_floors_keep_you_sliding_indoors_only()
    {
        float Slide(Twist t, Vec2 from)
        {
            var m = Empty(null, t); var p = m.Players[0]; p.Pos = from; Run(m, 0.6f, Go(1, 0)); float x = p.Pos.X; Run(m, 0.5f); return p.Pos.X - x;
        }
        var indoors = new Vec2(6, 10.5f); var garden = new Vec2(8, 2);
        Assert.True(Slide(Twist.SlipperyFloors, indoors) > 0.4f);
        Assert.Equal(0, Slide(Twist.None, indoors), 3); Assert.Equal(0, Slide(Twist.SlipperyFloors, garden), 3);
    }

    [Fact] public void Dog_bites_loaded_raccoons_in_the_garden_but_not_beside_their_can()
    {
        Raccoon Meet(Vec2 at, params int[] load)
        {
            var m = Empty(null, Twist.GuardDog); var p = m.Players[0]; p.Pos = at; p.Carried.AddRange(load); m.Dog.Pos = at + new Vec2(1.5f, 0); Run(m, 1); return p;
        }
        Assert.Single(Meet(new Vec2(12, 2), 1, 1, 1).Carried);
        Assert.Equal(0, Meet(new Vec2(12, 2)).Stun); Assert.Equal(0, Meet(new Vec2(4.2f, 2.5f), 1).Stun);
        Assert.Null(Empty().Dog);
    }

    [Fact] public void Dog_patrols_the_whole_garden_and_never_enters_the_house()
    {
        for (ulong s = 1; s <= 30; s++)
        {
            var m = new Match(s, twist: Twist.GuardDog); var bots = Enumerable.Range(0, 4).Select(i => new Bot(i, s)).ToArray(); var seen = new System.Collections.Generic.HashSet<int>();
            while (!m.Over)
            {
                m.Tick(bots.Select(b => b.Decide(m)).ToArray()); seen.Add(m.Dog.Waypoint);
                Assert.True(m.House.Garden(m.Dog.Pos), $"seed {s}: dog indoors at {m.Dog.Pos}");
            }
            Assert.Equal(4, seen.Count);
        }
    }

    [Fact] public void Daily_house_is_shared_for_a_utc_day_and_then_changes()
    {
        DateTime At(int day, int hour) => new DateTime(2027, 1, day, hour, 0, 0, DateTimeKind.Utc);
        Assert.Equal(1, DailyHouse.Number(At(1, 0))); Assert.Equal(1, DailyHouse.Number(At(1, 23))); Assert.Equal(2, DailyHouse.Number(At(2, 0)));
        Assert.Equal(0, DailyHouse.Number(new DateTime(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc)));
        Assert.Equal(400, Enumerable.Range(-20, 400).Select(DailyHouse.Seed).Distinct().Count());
        Match a = new Match(DailyHouse.Seed(5)), b = new Match(DailyHouse.Seed(5));
        Assert.Equal(Text(a.House), Text(b.House)); Assert.Equal(a.Twist, b.Twist);
        Assert.Equal(a.Loot.Select(l => (l.Kind, l.Pos.X, l.Pos.Y)), b.Loot.Select(l => (l.Kind, l.Pos.X, l.Pos.Y)));
        Assert.Equal(4, Enumerable.Range(1, 60).Select(n => new Match(DailyHouse.Seed(n)).Twist).Distinct().Count());
    }

    static Match BotMatch(ulong seed, Action<Match> eachTick = null)
    {
        var m = new Match(seed); var bots = Enumerable.Range(0, 4).Select(i => new Bot(i, seed)).ToArray();
        while (!m.Over) { m.Tick(bots.Select(b => b.Decide(m)).ToArray()); eachTick?.Invoke(m); }
        return m;
    }

    [Fact] public void Same_seed_gives_the_same_match()
    {
        for (ulong s = 1; s <= 5; s++)
            Assert.Equal(BotMatch(s).Players.Select(p => (p.Banked, p.Pos.X, p.Pos.Y)), BotMatch(s).Players.Select(p => (p.Banked, p.Pos.X, p.Pos.Y)));
    }

    [Fact] public void Full_bot_matches_keep_everyone_out_of_walls_and_lose_no_loot()
    {
        for (ulong s = 1; s <= 40; s++)
        {
            int golden = 0;
            var m = BotMatch(s, x =>
            {
                foreach (var p in x.Players) Assert.False(x.House.Solid(p.Pos));
                Assert.False(x.House.Solid(x.Human.Pos));
                foreach (var l in x.Loot) Assert.False(x.House.Solid(l.Pos));
                golden = Math.Max(golden, x.Loot.Count(l => l.Kind == LootKind.Golden));
            });
            Assert.True(golden <= 1); Assert.All(m.Players, p => Assert.True(p.Banked > 0, $"seed {s}: player {p.Id} never scored"));
        }
    }
}

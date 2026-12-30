using System;
using System.Collections.Generic;
using System.Linq;
using RaccoonRush.Core;
using Xunit;
using Xunit.Abstractions;

/// <summary>A pretend mobile network: every message takes a while, some get lost, some overtake others.</summary>
class FakeNet
{
    public double Now; public float Delay, Jitter, Loss; public long Bytes; public int Biggest; readonly Random _r = new Random(5); public readonly List<End> Ends = new List<End>();
    public class End : ILink
    {
        public FakeNet Net; public End Host; public int Id; public bool Shut; public readonly List<End> Guests = new List<End>(); readonly List<(double At, int Peer, LinkEvent What, byte[] Data)> _in = new List<(double, int, LinkEvent, byte[])>(); double _lastReliable;
        public void Put(int peer, LinkEvent what, byte[] data, bool reliable)
        {
            if (!reliable && Net._r.NextDouble() < Net.Loss) return; double at = Net.Now + Net.Delay + Net._r.NextDouble() * Net.Jitter; if (reliable) { if (Net._r.NextDouble() < Net.Loss) at += Net.Delay * 3; at = _lastReliable = Math.Max(at, _lastReliable + 1e-6); } _in.Add((at, peer, what, data));
        }
        public void Send(int peer, byte[] data, int length, bool reliable)
        {
            if (Shut) return; var b = data.Take(length).ToArray(); Net.Bytes += length; Net.Biggest = Math.Max(Net.Biggest, length);
            if (Host != null) { if (!Host.Shut) Host.Put(Id, LinkEvent.Message, b, reliable); } else Guests.Find(g => g.Id == peer)?.Put(0, LinkEvent.Message, b, reliable);
        }
        public bool Receive(out int peer, out LinkEvent what, out byte[] data)
        {
            var due = _in.Where(m => m.At <= Net.Now).OrderBy(m => m.At).ToList(); peer = 0; what = default; data = null; if (Shut || due.Count == 0) return false; var x = due[0]; _in.Remove(x); peer = x.Peer; what = x.What; data = x.Data; return true;
        }
        public void Drop(int peer) => Guests.Find(g => g.Id == peer)?.Put(0, LinkEvent.Left, null, true);
        public void Close() { if (Shut) return; Shut = true; if (Host != null) Host.Put(Id, LinkEvent.Left, null, true); else foreach (var g in Guests) g.Put(0, LinkEvent.Left, null, true); }
    }
    public End Open() { var e = new End { Net = this }; Ends.Add(e); return e; }
    public End Join(End host) { var e = new End { Net = this, Host = host, Id = host.Guests.Count + 1 }; host.Guests.Add(e); host.Put(e.Id, LinkEvent.Joined, null, true); e.Put(0, LinkEvent.Joined, null, true); return e; }
}

public class OnlineTests
{
    readonly ITestOutputHelper _out; public OnlineTests(ITestOutputHelper o) { _out = o; }
    static Profile Who(int raccoon, string name = "") => new Profile { Raccoon = raccoon, Name = name, Outfit = new[] { Catalog.All[raccoon] } };
    static void Wait(FakeNet net, double seconds, params Party[] all) { for (double end = net.Now + seconds; net.Now < end; net.Now += 1 / 60.0) foreach (var p in all) p.Poll(); }
    static Match Build(Setup s) => new Match(s.Seed);

    static (FakeNet, HostParty, GuestParty[]) Party(int guests, float delay, float jitter, float loss)
    {
        var net = new FakeNet { Delay = delay, Jitter = jitter, Loss = loss }; var end = net.Open(); var host = new HostParty(end, Who(0, "Host")); var g = Enumerable.Range(0, guests).Select(i => new GuestParty(net.Join(end), Who(i + 1, "Guest" + i))).ToArray();
        Wait(net, 1.5, g.Cast<Party>().Prepend(host).ToArray()); return (net, host, g);
    }

    [Fact] public void A_match_survives_the_trip()
    {
        var a = new Match(77, 4, null, null, Twist.GuardDog); var bots = Enumerable.Range(0, 4).Select(i => new Bot(i, 77)).ToArray(); var b = new Match(77, 4, null, null, Twist.GuardDog); var w = new Wire(); int biggest = 0;
        while (!a.Over)
        {
            a.Tick(bots.Select(x => x.Decide(a)).ToArray()); w.Clear(); a.Write(w); biggest = Math.Max(biggest, w.Length); var r = new Wire(w.ToArray()); b.Read(r, a.Ticks); Assert.Equal(0, r.Left);
            Assert.Equal(a.Loot.Select(l => (l.Id, l.Kind)), b.Loot.Select(l => (l.Id, l.Kind))); Assert.Equal(a.Traps.Select(l => (l.Id, l.Kind, l.Owner)), b.Traps.Select(l => (l.Id, l.Kind, l.Owner))); Assert.Equal(a.Human.Awake, b.Human.Awake); Assert.Equal(a.Dog.Target, b.Dog.Target);
            for (int i = 0; i < 4; i++) { Assert.True(Vec2.Distance(a.Players[i].Pos, b.Players[i].Pos) < 0.004f); Assert.Equal(a.Players[i].Banked, b.Players[i].Banked); Assert.Equal(a.Players[i].Carried, b.Players[i].Carried); Assert.Equal(a.Players[i].Held, b.Players[i].Held); }
        }
        Assert.True(b.Over); Assert.Equal(a.Ranking(), b.Ranking()); _out.WriteLine("biggest state " + biggest); Assert.InRange(biggest, 200, 1000);
    }

    [Theory, InlineData("home wifi", 0.015f, 0.01f, 0f), InlineData("mobile", 0.045f, 0.03f, 0.02f), InlineData("bad mobile", 0.10f, 0.08f, 0.08f)]
    public void Four_phones_play_the_same_match(string name, float delay, float jitter, float loss)
    {
        var (net, host, guests) = Party(3, delay, jitter, loss); Assert.All(guests, g => Assert.Equal(4, g.People)); Assert.Equal(new[] { 1, 2, 3 }, guests.Select(g => g.Seat).OrderBy(x => x));
        net.Bytes = 0; host.StartMatch(2026); Wait(net, 0.6, guests.Cast<Party>().Prepend(host).ToArray()); Assert.All(guests, g => Assert.NotNull(g.Begin)); host.Play(Build(host.Begin)); foreach (var g in guests) { Assert.Equal(host.Begin.Players.Select(p => (p.Name, p.Raccoon)), g.Begin.Players.Select(p => (p.Name, p.Raccoon))); g.Play(Build(g.Begin)); }

        // The guests' players are bots too: they see only their own late copy, as a person would. Every phone draws at its own rhythm.
        var brains = guests.Select(g => new Bot(g.Seat, 4242)).ToArray(); var all = guests.Cast<Party>().Prepend(host).ToArray(); var clocks = new double[4]; var rnd = new Random(3); var told = guests.Select(_ => new List<GameEvent>()).ToArray(); var real = new List<GameEvent>();
        var jumps = new int[3]; var last = guests.Select(g => g.Match.Players[g.Seat].Pos).ToArray(); double lag = 0, frozen = 0; int steps = 0; var start = net.Now; for (int i = 0; i < 4; i++) clocks[i] = net.Now + rnd.NextDouble() * 0.03;
        while (net.Now - start < 126)
        {
            foreach (var p in all) p.Poll();
            for (int i = 0; i < 4; i++)
                while (clocks[i] <= net.Now)
                {
                    clocks[i] += Rules.Dt; if (i == 0) { if (!host.Match.Over) { host.Tick(host.BotInput()); real.AddRange(host.Match.Events); } continue; }
                    var g = guests[i - 1]; if (g.Match.Over) continue; g.Tick(brains[i - 1].Decide(g.Match)); told[i - 1].AddRange(g.Match.Events); steps++; lag += g.Unanswered; if (g.Silence > 6) frozen++;
                    var now = g.Match.Players[g.Seat].Pos; if (Vec2.Distance(now, last[i - 1]) > 0.75f && !g.Match.Events.Any(e => e.Kind == EventKind.Caught && e.Player == g.Seat)) jumps[i - 1]++; last[i - 1] = now;
                }
            net.Now += 1 / 60.0;
        }
        double kbit = net.Bytes * 8 / 1000.0 / 120; _out.WriteLine($"{name}: {jumps.Sum()} jumps, own raccoon {lag / steps * 33:0} ms ahead, others {guests.Average(g => g.Delay) * 33:0} ms behind, {kbit:0} kbit/s for all, biggest {net.Biggest}, silent {frozen / steps:P1}");
        Assert.True(host.Match.Over); Assert.InRange(net.Biggest, 100, 1150);
        for (int i = 0; i < 3; i++)
        {
            var g = guests[i]; Assert.True(g.Match.Over); Assert.Equal(host.Match.Players.Select(p => p.Banked), g.Match.Players.Select(p => p.Banked)); Assert.Equal(host.Match.Ranking(), g.Match.Ranking()); Assert.Equal(Phase.Results, g.Phase);
            // Everything that happened is told once and in order. Own dashes are shown early instead, so they are counted apart.
            var want = real.Where(e => !(e.Kind == EventKind.Dashed && e.Player == g.Seat)).Select(e => (e.Kind, e.Player, e.Other)).ToList(); var got = told[i].Where(e => !(e.Kind == EventKind.Dashed && e.Player == g.Seat)).Select(e => (e.Kind, e.Player, e.Other)).ToList(); Assert.Equal(want, got);
            Assert.True(host.Match.Players[g.Seat].Banked > 0, "the guest played");
            Tally ours = new Tally(), theirs = new Tally(); real.ForEach(ours.Hear); told[i].ForEach(theirs.Hear); Assert.Equal(ours.Got, theirs.Got); Assert.Equal(ours.Awards(new[] { "a", "b", "c", "d" }, -1).Select(x => x.Text), theirs.Awards(new[] { "a", "b", "c", "d" }, -1).Select(x => x.Text));
        }
        Assert.True(jumps.Sum() <= (loss > 0.05f ? 40 : 12), jumps.Sum() + " jumps");
    }

    [Fact] public void Nobody_shares_a_raccoon_and_a_fifth_is_turned_away()
    {
        var net = new FakeNet { Delay = 0.02f }; var end = net.Open(); var host = new HostParty(end, Who(2)); var g = Enumerable.Range(0, 4).Select(_ => new GuestParty(net.Join(end), Who(2))).ToArray(); var all = g.Cast<Party>().Prepend(host).ToArray(); Wait(net, 1, all);
        Assert.Equal(4, host.Taken.Select(p => p.Raccoon).Distinct().Count()); Assert.Single(g, x => x.Closed != null); Assert.Contains("full", g.First(x => x.Closed != null).Closed);
        var one = g.First(x => x.Closed == null); one.Leave(); Wait(net, 0.5, all); Assert.Equal(3, host.People); Assert.Equal(3, g.First(x => x.Closed == null).People);
    }

    [Fact] public void When_a_guest_vanishes_a_bot_plays_on_and_when_the_host_vanishes_all_are_told()
    {
        var (net, host, g) = Party(2, 0.03f, 0.01f, 0); host.StartMatch(9); Wait(net, 0.5, host, g[0], g[1]); host.Play(Build(host.Begin)); foreach (var x in g) x.Play(Build(x.Begin)); int seat = g[0].Seat; g[0].Leave();
        for (int t = 0; t < 900; t++) { net.Now += Rules.Dt; host.Poll(); g[1].Poll(); host.Tick(default); g[1].Tick(default); }
        Assert.Null(host.Taken[seat]); Assert.True(host.Match.Players[seat].Banked + host.Match.Players[seat].CarriedValue + host.Match.Players[seat].TimesCaught > 0); Assert.Null(g[1].Closed); host.Leave(); Wait(net, 0.5, g[1]); Assert.Contains("host left", g[1].Closed);
    }

    [Fact] public void Joining_while_a_match_runs_waits_for_the_next_one()
    {
        var (net, host, g) = Party(1, 0.02f, 0, 0); host.StartMatch(5); Wait(net, 0.3, host, g[0]); host.Play(Build(host.Begin)); g[0].Play(Build(g[0].Begin)); var late = new GuestParty(net.Join(net.Ends[0]), Who(4)); Wait(net, 0.3, host, g[0], late);
        Assert.Equal(Phase.Playing, late.Phase); Assert.Null(late.Begin); Assert.Equal(3, late.People); host.StartMatch(6); Wait(net, 0.3, host, g[0], late); Assert.NotNull(late.Begin); Assert.True(late.Begin.Person[late.Seat]);
    }

    [Fact] public void Everyone_sees_an_emote_once()
    {
        var (net, host, g) = Party(2, 0.03f, 0.01f, 0); var all = new Party[] { host, g[0], g[1] }; g[0].Cheer(3); host.Cheer(1); host.Cheer(3, 5); Wait(net, 0.5, all);
        foreach (var p in all) Assert.Equal(new[] { (0, 1), (g[0].Seat, 3), (3, 5) }.OrderBy(x => x), p.Cheers.OrderBy(x => x));
    }

    [Fact] public void Rubbish_messages_do_no_harm()
    {
        var (net, host, g) = Party(1, 0.01f, 0, 0); host.StartMatch(5); Wait(net, 0.3, host, g[0]); host.Play(Build(host.Begin)); g[0].Play(Build(g[0].Begin)); var r = new Random(1); var end = net.Ends[0];
        for (int t = 0; t < 1500; t++)
        {
            byte[] b = new byte[r.Next(0, 60)]; r.NextBytes(b); if (b.Length > 1) { b[0] = (byte)r.Next(0, 10); if (r.Next(2) == 0) b[1] = 1; } end.Put(1, LinkEvent.Message, b, true); if (b.Length > 0 && b[0] != 5 && b[0] != 4 && b[0] != 3) end.Guests[0].Put(0, LinkEvent.Message, b, true);
            net.Now += Rules.Dt; host.Poll(); g[0].Poll(); host.Tick(default); if (g[0].Begin != null) g[0].Tick(default);
        }
        Assert.Null(g[0].Closed); Assert.True(host.Match.Ticks > 1000);
    }

    [Fact] public void Names_are_short_and_plain() { Assert.Equal("Bob the grea", Profile.Clean("  Bob\n the great <b>")); Assert.Equal("", Profile.Clean("🦝🦝")); Assert.Equal("", Profile.Clean(null)); }
}

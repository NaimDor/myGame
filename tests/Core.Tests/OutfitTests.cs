using System;
using System.Collections.Generic;
using System.Linq;
using RaccoonRush.Core;
using Xunit;

public class OutfitTests
{
    static readonly Pose Still = Pose.Facing(new Vec3(0, 0, 0), 0);
    static IEnumerable<SoftItem> Parts() => Catalog.All.SelectMany(i => i.CreatePhysics());
    static void Settle(SoftItem s, Pose p, float seconds = 4) { for (int i = 0; i < seconds * 60; i++) s.Step(p, 1 / 60f); }
    static float Speed(SoftItem s, Pose p) { var was = s.Points.ToArray(); s.Step(p, 1 / 60f); return was.Zip(s.Points, (a, b) => (a - b).Length).Max() * 60; }
    static float Total(Vec3[] p) => Enumerable.Range(1, p.Length - 1).Sum(i => (p[i] - p[i - 1]).Length);

    [Fact] public void Everything_comes_to_rest_when_the_raccoon_stands_still()
    {
        foreach (var i in Catalog.All) foreach (var s in i.CreatePhysics()) { Settle(s, Still, 12); Assert.True(Speed(s, Still) < 0.05f, $"{i.Id} still moving at {Speed(s, Still)}"); }
    }

    [Fact] public void A_wild_run_never_overstretches_or_breaks_anything()
    {
        foreach (var item in Catalog.All) foreach (var s in item.CreatePhysics())
        {
            var rng = new Rng(9); s.Step(Still, 1 / 60f); float length = Total(s.Points); Vec3 pos = new Vec3(0, 0, 0); float yaw = 0;
            for (int f = 0; f < 900; f++)
            {
                if (f % 40 == 0) yaw += rng.Range(-3f, 3f);
                pos += new Vec3((float)Math.Sin(yaw), 0, (float)Math.Cos(yaw)) * (rng.Value() < 0.1f ? 0.2f : 0.09f);
                if (f % 90 == 0) s.Kick(new Vec3(rng.Range(-6f, 6f), 4, rng.Range(-6f, 6f)));
                var pose = Pose.Facing(pos, yaw); s.Step(pose, 1 / 60f);
                Assert.All(s.Points, p => Assert.True(p.Finite && p.Y >= -0.001f));
                Assert.True((s.Points.Last() - pos).Length < 4.5f, $"{item.Id} flew away");
                if (s.Columns == 0) Assert.InRange(Total(s.Points), length * 0.7f, length * 1.35f);
            }
        }
    }

    [Fact] public void A_scarf_trails_behind_a_runner_and_swings_forward_when_they_stop()
    {
        var s = Catalog.Find("scarf").CreatePhysics()[0]; Settle(s, Still); float hanging = s.Points.Last().Z; float z = 0;
        for (int i = 0; i < 90; i++) { z += 5.2f / 60; s.Step(Pose.Facing(new Vec3(0, 0, z), 0), 1 / 60f); }
        float trailing = s.Points.Last().Z - z; Assert.True(trailing < hanging - 0.15f, $"hanging {hanging}, running {trailing}");
    }

    [Fact] public void Balloons_float_and_scarves_hang()
    {
        var b = Catalog.Find("balloon").CreatePhysics()[0]; Settle(b, Still); Assert.True(b.Points.Last().Y > b.Points[0].Y + 1.4f);
        var s = Catalog.Find("scarf").CreatePhysics()[0]; Settle(s, Still); Assert.True(s.Points.Last().Y < s.Points[0].Y - 0.5f);
    }

    [Fact] public void Slow_and_fast_phones_show_the_same_motion()
    {
        Vec3 Run(int fps)
        {
            var s = Catalog.Find("scarf").CreatePhysics()[0]; s.Step(Still, 1f / fps);
            for (int i = 1; i <= fps * 2; i++) s.Step(Pose.Facing(new Vec3(0, 0, 4f * i / fps), 0), 1f / fps);
            return s.Points.Last();
        }
        Assert.True((Run(30) - Run(120)).Length < 0.12f, $"{(Run(30) - Run(120)).Length}");
    }

    [Fact] public void Being_carried_home_does_not_whip_the_cape()
    {
        var c = Catalog.Find("cape").CreatePhysics()[0]; Settle(c, Still); var far = Pose.Facing(new Vec3(20, 0, 9), 0); c.Step(far, 1 / 60f);
        Assert.All(c.Points, p => Assert.True((p - far.Pos).Length < 2)); Assert.True(Speed(c, far) < 0.5f);
    }

    [Fact] public void Clothes_follow_the_size_of_the_wearer()
    {
        var s = Catalog.Find("scarf").CreatePhysics()[0]; Settle(s, Pose.Facing(new Vec3(0, 0, 0), 0, 0.5f));
        var full = Catalog.Find("scarf").CreatePhysics()[0]; Settle(full, Still); Assert.InRange(Total(s.Points) / Total(full.Points), 0.45f, 0.55f);
    }

    static Match Finished(ulong seed)
    {
        var m = new Match(seed); var bots = Enumerable.Range(0, 4).Select(i => new Bot(i, seed)).ToArray();
        while (!m.Over) m.Tick(bots.Select(b => b.Decide(m)).ToArray()); return m;
    }

    [Fact] public void Every_match_pays_and_the_daily_bonus_pays_once()
    {
        var m = Finished(3); var w = new Wardrobe(); int last = m.Ranking()[3];
        Assert.True(w.Record(m, last, 5).Shinies > Wardrobe.DailyBonus); Assert.False(w.Record(m, last, 5).DailyBonus); Assert.True(w.Record(m, last, 6).DailyBonus);
        Assert.Equal(0, new Wardrobe().Record(new Match(1), 0).Shinies);
        Assert.True(new Wardrobe().Record(m, m.Ranking()[0]).Shinies > new Wardrobe().Record(m, last).Shinies);
    }

    [Fact] public void You_cannot_overspend_buy_twice_or_buy_earned_items()
    {
        var w = Wardrobe.Load("1|250|0||||"); var scarf = Catalog.Find("scarf");
        Assert.True(w.Buy(scarf)); Assert.Equal(150, w.Shinies); Assert.Same(scarf, w.Worn(Slot.Neck));
        Assert.False(w.Buy(scarf)); Assert.False(w.Buy(Catalog.Find("cape"))); Assert.False(w.Buy(Catalog.Find("medal"))); Assert.False(w.Toggle(Catalog.Find("medal"))); Assert.Equal(150, w.Shinies);
        Assert.True(w.Toggle(scarf)); Assert.Null(w.Worn(Slot.Neck));
    }

    [Fact] public void Goals_unlock_their_item_exactly_once()
    {
        var w = Wardrobe.Load("1|0|0|||" + (int)Goal.Matches + ":0," + (int)Goal.Wins + ":9"); var m = Finished(3); int winner = m.Ranking()[0];
        Assert.Contains(w.Record(m, winner).Unlocked, i => i.Id == "medal"); Assert.DoesNotContain(w.Record(m, winner).Unlocked, i => i.Id == "medal");
    }

    [Fact] public void Saves_survive_a_round_trip_and_damage()
    {
        var w = Wardrobe.Load("1|1000|0||||"); w.Buy(Catalog.Find("cape")); w.Buy(Catalog.Find("scarf")); w.Record(Finished(3), 0, -3); string s = w.Save();
        Assert.Equal(s, Wardrobe.Load(s).Save()); Assert.Equal(2, Wardrobe.Load(s).Outfit.Count());
        foreach (string bad in new[] { null, "", "x", "1|", "1|abc|zz|nosuchitem,cape|crown|99:1,x,3:-5", s.Substring(0, s.Length / 2) }) Wardrobe.Load(bad).Save();
        Assert.Null(Wardrobe.Load("1|5|0|cape|crown|").Worn(Slot.Head));
    }

    [Fact] public void Catalogue_is_consistent()
    {
        Assert.Equal(Catalog.All.Length, Catalog.All.Select(i => i.Id).Distinct().Count());
        Assert.All(Catalog.All, i => Assert.True(i.Goal == Goal.None ? i.Price > 0 : i.Price == 0 && i.GoalCount > 0));
        Assert.True(Enum.GetValues(typeof(Slot)).Cast<Slot>().All(s => Catalog.All.Count(i => i.Slot == s) >= 3)); Assert.NotEmpty(Parts());
    }
}

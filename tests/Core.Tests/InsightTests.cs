using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using RaccoonRush.Core;
using Xunit;

public class InsightTests
{
    static readonly Guid Me = Guid.NewGuid();
    static Dictionary<string, object> D(string k, object v) => new Dictionary<string, object> { [k] = v };

    [Fact] public void Json_survives_strange_text_and_numbers()
    {
        string odd = "a\"b\\c\nd\té\u0000 \U0001F99D"; var back = JsonDocument.Parse(Outbox.Json(new Dictionary<string, object> { ["text"] = odd, ["nan"] = float.NaN, ["n"] = 0.12345f, ["list"] = new[] { 1, 2 }, ["yes"] = true, ["kind"] = Twist.GuardDog, ["none"] = null })).RootElement;
        Assert.Equal("a\"b\\c\nd\té? ??", back.GetProperty("text").GetString()); Assert.Equal(JsonValueKind.Null, back.GetProperty("nan").ValueKind); Assert.Equal(0.123, back.GetProperty("n").GetDouble(), 3); Assert.Equal(2, back.GetProperty("list").GetArrayLength()); Assert.Equal("GuardDog", back.GetProperty("kind").GetString());
        Assert.DoesNotContain('\n', Outbox.Json(odd));
    }

    [Fact] public void Nothing_is_lost_until_it_has_arrived()
    {
        var o = new Outbox(Guid.NewGuid(), "1"); Assert.Null(o.Take(Me, 1, true)); for (int i = 0; i < 130; i++) o.Add("tap", i, D("i", i));
        int Count(string body) => JsonDocument.Parse(body).RootElement.GetProperty("p_events").GetArrayLength();
        Assert.Equal(100, Count(o.Take(Me, 200, true))); Assert.Null(o.Take(Me, 200, true)); o.Add("late", 201, D("i", 1)); o.Done(false); Assert.Equal(131, o.Waiting);
        Assert.Equal(100, Count(o.Take(Me, 200, true))); o.Done(true); Assert.Equal(31, o.Waiting);
        var again = new Outbox(Guid.NewGuid(), "2", o.Save()); again.Add("start", 300, D("a", 1)); Assert.Equal(32, again.Waiting); var all = JsonDocument.Parse(again.Take(Me, 301, false)).RootElement.GetProperty("p_events").EnumerateArray().ToList();
        Assert.Equal(32, all.Select(e => e.GetProperty("s").GetString() + e.GetProperty("n")).Distinct().Count()); Assert.Equal("1", all[0].GetProperty("v").GetString()); Assert.Equal("2", all[31].GetProperty("v").GetString());
        Assert.Equal(0, new Outbox(Guid.NewGuid(), "3", "rubbish\n\n{half").Waiting);
    }

    [Fact] public void A_phone_offline_for_long_forgets_the_oldest()
    {
        var o = new Outbox(Guid.NewGuid(), "1"); for (int i = 0; i < 50; i++) o.Add("tap", i, D("i", i)); o.Take(Me, 1, true); for (int i = 50; i < Outbox.Most + 300; i++) o.Add("tap", i, D("i", i));
        Assert.Equal(Outbox.Most, o.Waiting); o.Done(true); Assert.Equal(Outbox.Most - 50, o.Waiting); o.Clear(); Assert.Equal("", o.Save());
    }

    [Fact] public void A_diary_agrees_with_the_match()
    {
        for (ulong seed = 1; seed <= 6; seed++)
        {
            var m = new Match(seed); var bots = Enumerable.Range(0, 4).Select(i => new Bot(i, seed, 0.55f)).ToArray(); var d = new Diary(m, 1, new HousePlan(m.House)); int banked = 0, grabbed = 0;
            while (!m.Over) { m.Tick(bots.Select(b => b.Decide(m)).ToArray()); d.Step(); foreach (var e in m.Events) { d.Hear(e); if (e.Player == 1 && e.Kind == EventKind.Banked) banked++; if (e.Player == 1 && e.Kind == EventKind.Grabbed) grabbed++; } }
            string json = Outbox.Json(d.Page(true)); Assert.InRange(json.Length, 500, 3000); var p = JsonDocument.Parse(json).RootElement; int I(string k) => p.GetProperty(k).GetInt32();
            Assert.Equal(m.Players[1].Banked, I("score")); Assert.Equal(banked, I("banks")); Assert.Equal(grabbed, p.GetProperty("grabbed").EnumerateObject().Sum(x => x.Value.GetInt32())); Assert.Equal(m.Players[1].Tackles, I("tackles")); Assert.Equal(m.Players[1].TimesCaught, I("caught")); Assert.Equal(m.Players[1].OwnTrapHits, I("own_traps"));
            Assert.InRange(p.GetProperty("rooms").EnumerateObject().Sum(x => x.Value.GetDouble()), 119, 121); Assert.InRange(p.GetProperty("path").GetString().Length, 118, 122); Assert.InRange(p.GetProperty("curve").GetArrayLength(), 7, 8); Assert.InRange(p.GetProperty("walked").GetDouble(), 50, 800);
        }
    }
}

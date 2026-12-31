using System;
using System.Collections.Generic;
using System.Linq;
using RaccoonRush.Core;
using Xunit;

[Collection("Words")]
public class TallyTests
{
    static readonly string[] Names = { "You", "Luna", "Pip", "Slick" };
    static GameEvent E(EventKind k, int a, int b = -1, int v = 0) => new GameEvent(k, Vec2.Zero, a, b, v);

    [Fact] public void Counts_who_got_whom()
    {
        var t = new Tally(); foreach (var e in new[] { E(EventKind.Tackled, 1, 0), E(EventKind.Hit, 1, 0), E(EventKind.Splatted, 1, 0), E(EventKind.TrapSprung, 0, 1), E(EventKind.TrapSprung, 2, 2), E(EventKind.HumanWoke, 3), E(EventKind.Dropped, -1) }) t.Hear(e);
        Assert.Equal(4, t.Got[1, 0]); Assert.Equal(4, t.Suffered(0)); Assert.Equal(4, t.Dealt(1)); Assert.Equal(1, t.Nemesis(0)); Assert.Equal(-1, t.Nemesis(1)); Assert.Equal(-1, t.Nemesis(2)); Assert.Equal(1, t.Got[2, 2]); Assert.Equal(1, t.Trapped[1]);
        var text = t.Awards(Names, 0).Select(a => a.Text).ToList(); Assert.Contains("Luna got you 4 times", text); Assert.Contains("Pip walked into their own trap", text); Assert.Contains("Slick woke the human", text);
        text = t.Awards(new[] { "Dana", "You", "Pip", "Slick" }, 1).Select(a => a.Text).ToList(); Assert.Contains("You got Dana 4 times", text);
    }

    [Fact] public void Every_match_has_something_to_laugh_about()
    {
        var titles = new HashSet<string>();
        for (ulong seed = 1; seed <= 12; seed++)
        {
            var m = new Match(seed); var bots = Enumerable.Range(0, 4).Select(i => new Bot(i, seed, 0.55f)).ToArray(); var t = new Tally();
            while (!m.Over) { m.Tick(bots.Select(b => b.Decide(m)).ToArray()); foreach (var e in m.Events) { t.Hear(e); if (e.Kind == EventKind.HumanWoke) Assert.InRange(e.Player, 0, 3); } }
            var a = t.Awards(Names, 0); Assert.InRange(a.Count, 3, 5); Assert.True(a.GroupBy(x => x.Player).All(g => g.Count() <= 2)); foreach (var x in a) { titles.Add(x.Title); Assert.InRange(x.Text.Length, 5, 46); }
            for (int i = 0; i < 4; i++) { Assert.Equal(m.Players[i].TimesCaught, t.Caught[i]); Assert.Equal(m.Players[i].OwnTrapHits, t.Got[i, i]); Assert.Equal(m.Players[i].TrapHits, t.Trapped[i]); }
        }
        Assert.True(titles.Count >= 6, string.Join(", ", titles));
    }
}

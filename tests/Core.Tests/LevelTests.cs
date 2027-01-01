using System.Linq;
using System.Threading.Tasks;
using RaccoonRush.Core;
using Xunit;

public class LevelTests
{
    /// <summary>Plays matches of one raccoon against three bots. Returns how often it wins and what it and each bot bank on average.</summary>
    static (double Wins, double You, double Bots) Play(Level you, Level them, int matches = 60)
    {
        var r = new (double, double, double)[matches];
        Parallel.For(0, matches, i =>
        {
            ulong seed = (ulong)i + 1; var m = new Match(seed); var bots = Enumerable.Range(0, 4).Select(k => Bot.For(k == 0 ? you : them, k, k == 0 ? seed + 9 : seed)).ToArray(); var input = new PlayerInput[4];
            while (!m.Over) { for (int k = 0; k < 4; k++) input[k] = bots[k].Decide(m); m.Tick(input); }
            r[i] = (m.Ranking()[0] == 0 ? 1 : 0, m.Players[0].Banked, m.Players.Skip(1).Average(p => p.Banked));
        });
        return (r.Average(x => x.Item1), r.Average(x => x.Item2), r.Average(x => x.Item3));
    }

    [Fact] public void Each_level_is_clearly_harder_than_the_one_before()
    {
        var easy = Play(Level.Medium, Level.Easy); var medium = Play(Level.Medium, Level.Medium); var hard = Play(Level.Medium, Level.Hard);
        Assert.True(easy.Wins > 0.9, $"{easy}"); Assert.InRange(medium.Wins, 0.1, 0.45); Assert.True(hard.Wins < 0.18 && hard.Wins < medium.Wins, $"{hard}");
        Assert.True(easy.Bots < 0.6 * medium.Bots, $"{easy} {medium}"); Assert.True(hard.Bots > 1.15 * medium.Bots, $"{hard} {medium}"); Assert.True(easy.Bots > 60, $"even easy bots have to steal something: {easy}");
    }

    /// <summary>The daily house and matches with friends are medium, so it may not change.</summary>
    [Fact] public void Medium_plays_exactly_as_before()
    {
        for (ulong seed = 1; seed <= 5; seed++)
        {
            Match a = new Match(seed), b = new Match(seed); var old = Enumerable.Range(0, 4).Select(i => new Bot(i, seed, 0.55f)).ToArray(); var now = Enumerable.Range(0, 4).Select(i => Bot.For(Level.Medium, i, seed)).ToArray(); PlayerInput[] x = new PlayerInput[4], y = new PlayerInput[4];
            while (!a.Over) { for (int i = 0; i < 4; i++) { x[i] = old[i].Decide(a); y[i] = now[i].Decide(b); } a.Tick(x); b.Tick(y); }
            Assert.Equal(a.Players.Select(p => (p.Banked, p.Pos.X, p.Pos.Y)), b.Players.Select(p => (p.Banked, p.Pos.X, p.Pos.Y)));
        }
    }
}

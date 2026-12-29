// Plays many bot matches and prints how they went, to check balance changes.
// Usage: dotnet run -c Release --project tools/BalanceSim [matches]
using System;
using System.Linq;
using System.Threading.Tasks;
using RaccoonRush.Core;

if (args.Length > 1 && args[0] == "maps")   // maps 6: print the first 6 houses
{
    for (int s = 1; s <= int.Parse(args[1]); s++)
    {
        var h = HouseGenerator.Generate((ulong)s);
        for (int y = 0; y < h.Height; y++) Console.WriteLine(string.Concat(Enumerable.Range(0, h.Width).Select(x => h.Solid(x, y) ? '#' : '.')));
        Console.WriteLine();
    }
    return;
}
int n = args.Length > 0 ? int.Parse(args[0]) : 1000;
var r = new Result[n];
Parallel.For(0, n, i => r[i] = Result.Play((ulong)i + 1));
double Avg(Func<Result, double> f) => r.Average(f);
Console.WriteLine($"{n} matches");
Console.WriteLine($"Winning score            {Avg(x => x.Scores.Max()):0}   last place {Avg(x => x.Scores.Min()):0}");
Console.WriteLine($"Gap between 1st and 2nd  {Avg(x => x.Gap):0}   under 15% of the winner's score in {Avg(x => x.Gap < 0.15 * x.Scores.Max() ? 100 : 0):0}% of matches");
Console.WriteLine($"Leader loses at the end   {Avg(x => x.Comeback ? 100 : 0):0}%");
Console.WriteLine($"Lead changes             {Avg(x => x.LeadChanges):0.0}");
Console.WriteLine($"Human wakes              {Avg(x => x.Wakes):0.0}   first at {r.Where(x => x.FirstWake > 0).Select(x => x.FirstWake).DefaultIfEmpty().Average():0}s");
Console.WriteLine($"Raccoons caught          {Avg(x => x.Caught):0.0}");
Console.WriteLine($"Tackles {Avg(x => x.Tackles):0.0}   throws that hit {Avg(x => x.Hits):0.0}   traps sprung {Avg(x => x.Traps):0.0}   human tripped {Avg(x => x.Trips):0.0}");
Console.WriteLine($"Golden item banked       {Avg(x => x.Golden ? 100 : 0):0}%");
var w = r.Select(x => x.Wakes).OrderBy(x => x).ToArray(); var sc = r.Select(x => x.Scores.Max()).OrderBy(x => x).ToArray();
Console.WriteLine($"Spread between houses    winning score {sc[n / 20]}-{sc[n * 19 / 20]}, human wakes {w[n / 20]}-{w[n * 19 / 20]} (middle 90%)");
Console.WriteLine($"Splats {Avg(x => x.Splats):0.0}   dog bites {Avg(x => x.Bites):0.0} (guard dog matches only: {r.Where(x => x.Twist == Twist.GuardDog).Average(x => x.Bites):0.0})");
foreach (var g in r.GroupBy(x => x.Twist).OrderBy(g => g.Key))
    Console.WriteLine($"  {g.Key,-15} {g.Count(),5} matches   winner {g.Average(x => x.Scores.Max()):0}   wakes {g.Average(x => x.Wakes):0.0}   caught {g.Average(x => x.Caught):0.0}   comebacks {g.Average(x => x.Comeback ? 100 : 0):0}%");
Console.WriteLine("Sprung per match:  " + string.Join("  ", new[] { Gadget.BananaPeel, Gadget.PotsOnString, Gadget.GluePuddle, Gadget.FakeLoot }.Select(k => $"{k} {Avg(x => x.ByTrap[(int)k]):0.0}")));
Console.WriteLine("Wins by corner           " + string.Join("  ", Enumerable.Range(0, 4).Select(c => $"{Avg(x => x.Corner == c ? 100 : 0):0}%")));
Console.WriteLine("Wins by player           " + string.Join("  ", Enumerable.Range(0, 4).Select(c => $"{Avg(x => x.Winner == c ? 100 : 0):0}%")));

class Result
{
    public int[] Scores; public int Winner, Gap, LeadChanges, Wakes, Caught, Tackles, Hits, Traps, Trips, Corner, Splats, Bites; public int[] ByTrap = new int[9]; public Twist Twist; public float FirstWake; public bool Comeback, Golden;
    public static Result Play(ulong seed)
    {
        var m = new Match(seed); var bots = Enumerable.Range(0, 4).Select(i => new Bot(i, seed)).ToArray(); var o = new Result();
        int leader = -1, late = -1; bool goldenHeld = false; var input = new PlayerInput[4];
        while (!m.Over)
        {
            var had = m.Players.Select(p => p.Carried.Contains(LootKind.Golden)).ToArray();
            for (int i = 0; i < 4; i++) input[i] = bots[i].Decide(m);
            m.Tick(input);
            foreach (var e in m.Events) switch (e.Kind)
            {
                case EventKind.HumanWoke: if (o.Wakes++ == 0) o.FirstWake = m.Time; break;
                case EventKind.Caught: o.Caught++; break;
                case EventKind.Tackled: o.Tackles++; break;
                case EventKind.Hit: o.Hits++; break;
                case EventKind.TrapSprung: o.Traps++; o.ByTrap[e.Value]++; break;
                case EventKind.Splatted: o.Splats++; break;
                case EventKind.DogBit: o.Bites++; break;
                case EventKind.HumanTripped: o.Trips++; break;
                case EventKind.Banked: goldenHeld |= had[e.Player]; break;
            }
            int now = m.Ranking()[0];
            if (m.Players[now].Banked > 0 && now != leader) { if (leader >= 0) o.LeadChanges++; leader = now; }
            if (late < 0 && m.Time >= m.Rules.GoldenAt) late = now;
        }
        o.Twist = m.Twist; var rank = m.Ranking(); o.Scores = m.Players.Select(p => p.Banked).ToArray(); o.Winner = rank[0]; o.Corner = m.House.Cans.IndexOf(m.Players[rank[0]].Can); o.Golden = goldenHeld;
        o.Gap = o.Scores[rank[0]] - o.Scores[rank[1]]; o.Comeback = late != rank[0]; return o;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace RaccoonRush.Core
{
    /// <summary>One line of the funny statistics. Player is who it is about.</summary>
    public readonly struct Award
    {
        public readonly string Title, Text; public readonly int Player; public readonly float Weight;
        public Award(string title, int player, string text, float weight) { Title = title; Player = player; Text = text; Weight = weight; }
    }

    /// <summary>
    /// Counts who did what to whom. It only listens to a match's events, which every phone in a room gets once and in order, so all of them come to the same numbers.
    /// </summary>
    public sealed class Tally
    {
        const int N = 4;
        /// <summary>[who, whom]: tackles, throws that hit, and traps walked into. Own traps stand on the diagonal.</summary>
        public readonly int[,] Got = new int[N, N];
        public readonly int[] Caught = new int[N], Bitten = new int[N], Lost = new int[N], Haul = new int[N], Woke = new int[N], Trapped = new int[N], Cheers = new int[N];

        public void Hear(GameEvent e)
        {
            int a = e.Player, b = e.Other; if (a < 0 || a >= N || b >= N) return;
            switch (e.Kind)
            {
                case EventKind.Tackled: case EventKind.Hit: case EventKind.Splatted: if (b >= 0) Got[a, b]++; break;
                case EventKind.TrapSprung: if (b < 0) break; Got[b, a]++; if (a != b) Trapped[b]++; break;
                case EventKind.Caught: Caught[a]++; break;
                case EventKind.DogBit: Bitten[a]++; break;
                case EventKind.Dropped: Lost[a]++; break;
                case EventKind.HumanWoke: Woke[a]++; break;
                case EventKind.Banked: Haul[a] = Math.Max(Haul[a], e.Value); break;
            }
        }

        /// <summary>How often the others got this one.</summary>
        public int Suffered(int who) => Enumerable.Range(0, N).Where(i => i != who).Sum(i => Got[i, who]);
        /// <summary>How often this one got the others.</summary>
        public int Dealt(int who) => Enumerable.Range(0, N).Where(i => i != who).Sum(i => Got[who, i]);
        /// <summary>Who got this one the most, or -1.</summary>
        public int Nemesis(int who) { int worst = -1; for (int i = 0; i < N; i++) if (i != who && Got[i, who] > (worst < 0 ? 0 : Got[worst, who])) worst = i; return worst; }

        static string Times(int n) => n == 1 ? "once" : n == 2 ? "twice" : n + " times";
        static int Most(int[] of) { int best = 0; for (int i = 1; i < N; i++) if (of[i] > of[best]) best = i; return best; }

        /// <summary>The funniest things that happened, best first, at most two about the same raccoon. me is called "you".</summary>
        public List<Award> Awards(string[] names, int me, int most = 5)
        {
            var all = new List<Award>(); string By(int i) => i == me ? "You" : names[i]; string To(int i) => i == me ? "you" : names[i];
            void Add(string title, int who, string text, float weight) => all.Add(new Award(title, who, By(who) + " " + text, weight));

            int bully = 0, victim = 1; for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) if (i != j && Got[i, j] > Got[bully, victim]) { bully = i; victim = j; }
            if (Got[bully, victim] >= 2) Add("BIGGEST GRUDGE", bully, $"got {To(victim)} {Times(Got[bully, victim])}", 10 + Got[bully, victim]);
            int self = Most(Enumerable.Range(0, N).Select(i => Got[i, i]).ToArray()), own = Got[self, self]; if (own > 0) Add("OWN WORST ENEMY", self, $"walked into {(self == me ? "your" : "their")} own trap{(own == 1 ? "" : " " + Times(own))}", 11 + 2 * own);
            int bag = Most(Enumerable.Range(0, N).Select(Suffered).ToArray()); if (Suffered(bag) >= 3) Add("PUNCHING BAG", bag, $"got hit {Times(Suffered(bag))}", 7 + 0.5f * Suffered(bag));
            int loud = Most(Woke); if (Woke[loud] > 0) Add("ALARM CLOCK", loud, "woke the human" + (Woke[loud] == 1 ? "" : " " + Times(Woke[loud])), 9 + Woke[loud]);
            int home = Most(Caught); if (Caught[home] > 0) Add("FREE RIDE HOME", home, $"got caught by the human {Times(Caught[home])}", 7 + Caught[home]);
            int chew = Most(Bitten); if (Bitten[chew] > 0) Add("CHEW TOY", chew, $"fed the dog {Times(Bitten[chew])}", 9 + Bitten[chew]);
            int butter = Most(Lost); if (Lost[butter] >= 4) Add("BUTTERFINGERS", butter, $"dropped {Lost[butter]} things", 4 + 0.4f * Lost[butter]);
            int sly = Most(Trapped); if (Trapped[sly] >= 2) Add("SNEAKIEST PAWS", sly, $"trapped {Trapped[sly]} raccoons", 6 + Trapped[sly]);
            int angel = Array.FindIndex(Enumerable.Range(0, N).ToArray(), i => Dealt(i) == 0); if (angel >= 0 && Enumerable.Range(0, N).Sum(Dealt) >= 4) Add("LITTLE ANGEL", angel, "didn't hurt anyone", 8);
            int drama = Most(Cheers); if (Cheers[drama] >= 5) Add("DRAMA QUEEN", drama, $"had {Cheers[drama]} things to say", 5 + 0.3f * Cheers[drama]);
            int greedy = Most(Haul); if (Haul[greedy] > 0) Add("BIGGEST HAUL", greedy, $"banked {Haul[greedy]} in one go", 5);

            var best = new List<Award>(); foreach (var a in all.OrderByDescending(a => a.Weight)) if (best.Count < most && best.Count(b => b.Player == a.Player) < 2) best.Add(a);
            return best;
        }
    }
}

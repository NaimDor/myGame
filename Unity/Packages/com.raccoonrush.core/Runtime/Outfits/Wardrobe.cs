using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace RaccoonRush.Core
{
    /// <summary>
    /// What a player owns, wears and has achieved. Kept on the phone for now; it moves to the server together with
    /// accounts, because a file on a phone can be edited.
    /// </summary>
    public sealed class Wardrobe
    {
        public sealed class Reward { public int Shinies; public bool DailyBonus; public readonly List<Item> Unlocked = new List<Item>(); }

        public const int DailyBonus = 50;
        static readonly int[] PlaceBonus = { 30, 20, 12, 8 };

        public int Shinies { get; private set; }
        readonly HashSet<string> _owned = new HashSet<string>();
        readonly Dictionary<Slot, string> _worn = new Dictionary<Slot, string>();
        readonly Dictionary<Goal, int> _progress = new Dictionary<Goal, int>();
        int _lastDaily = int.MinValue;

        public bool Owns(Item i) => _owned.Contains(i.Id);
        public Item Worn(Slot s) => _worn.TryGetValue(s, out var id) ? Catalog.Find(id) : null;
        public IEnumerable<Item> Outfit => Catalog.All.Where(i => _worn.TryGetValue(i.Slot, out var id) && id == i.Id);
        public int Progress(Goal g) => _progress.TryGetValue(g, out int n) ? n : 0;

        /// <summary>Enough for a first outfit, so that nobody meets their friends undressed.</summary>
        public const int WelcomeGift = 400;
        public void Gift(int shinies) => Shinies += Math.Max(0, shinies);

        public bool Buy(Item i)
        {
            if (Owns(i) || i.Goal != Goal.None || Shinies < i.Price) return false;
            Shinies -= i.Price; _owned.Add(i.Id); _worn[i.Slot] = i.Id; return true;
        }

        /// <summary>Puts an owned item on, or takes it off if it is already worn.</summary>
        public bool Toggle(Item i)
        {
            if (!Owns(i)) return false;
            if (_worn.TryGetValue(i.Slot, out var now) && now == i.Id) _worn.Remove(i.Slot); else _worn[i.Slot] = i.Id;
            return true;
        }

        /// <summary>Pays out a finished match. Everyone earns something, so a bad match is never a waste.</summary>
        public Reward Record(Match m, int player, int? dailyNumber = null)
        {
            var r = new Reward(); if (!m.Over) return r;
            var p = m.Players[player]; int place = Array.IndexOf(m.Ranking(), player);
            r.Shinies = p.Banked / 20 + PlaceBonus[Math.Min(place, PlaceBonus.Length - 1)];
            if (dailyNumber.HasValue && dailyNumber.Value != _lastDaily)
            {
                _lastDaily = dailyNumber.Value; r.DailyBonus = true; r.Shinies += DailyBonus; Add(Goal.DailyHouses, 1);
            }
            Shinies += r.Shinies;
            Add(Goal.Matches, 1); Add(Goal.Wins, place == 0 ? 1 : 0); Add(Goal.HumanTrips, p.HumanTrips); Add(Goal.GoldenCans, p.GoldenBanked);
            Add(Goal.OwnTraps, p.OwnTrapHits); Add(Goal.Tackles, p.Tackles);
            foreach (var i in Catalog.All)
                if (i.Goal != Goal.None && Progress(i.Goal) >= i.GoalCount && _owned.Add(i.Id)) r.Unlocked.Add(i);
            return r;
        }

        void Add(Goal g, int n) => _progress[g] = Progress(g) + n;

        public string Save() => string.Join("|", "1", Shinies.ToString(CultureInfo.InvariantCulture), _lastDaily.ToString(CultureInfo.InvariantCulture),
            string.Join(",", _owned), string.Join(",", _worn.Values), string.Join(",", _progress.Select(k => (int)k.Key + ":" + k.Value)));

        /// <summary>Reads a save. Damaged parts and items that no longer exist are skipped rather than losing everything.</summary>
        public static Wardrobe Load(string save)
        {
            var w = new Wardrobe(); string[] part = (save ?? "").Split('|');
            if (part.Length < 6 || part[0] != "1") return w;
            if (int.TryParse(part[1], out int s)) w.Shinies = Math.Max(0, s);
            if (int.TryParse(part[2], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int d)) w._lastDaily = d;
            foreach (string id in part[3].Split(',')) if (Catalog.Find(id) != null) w._owned.Add(id);
            foreach (string id in part[4].Split(',')) { var i = Catalog.Find(id); if (i != null && w.Owns(i)) w._worn[i.Slot] = id; }
            foreach (string kv in part[5].Split(','))
            {
                string[] x = kv.Split(':');
                if (x.Length == 2 && int.TryParse(x[0], out int g) && int.TryParse(x[1], out int n) && Enum.IsDefined(typeof(Goal), g)) w._progress[(Goal)g] = Math.Max(0, n);
            }
            return w;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace RaccoonRush.Core
{
    /// <summary>
    /// Writes down how one player's match went: what they did, where they were, what went wrong and how the scores moved. It only looks at the match and never changes it.
    /// </summary>
    public sealed class Diary
    {
        static readonly int Kinds = LootKind.All.Length, Gadgets = Enum.GetValues(typeof(Gadget)).Length, Rooms = Enum.GetValues(typeof(Room)).Length;
        const string Digits = "0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ"; const float PathEvery = 2, CurveEvery = 15;

        readonly Match _m; readonly int _me; readonly HousePlan _plan; readonly StringBuilder _path = new StringBuilder(); readonly List<int[]> _curve = new List<int[]>();
        readonly int[] _grabbed = new int[Kinds], _lost = new int[Kinds], _taken = new int[Gadgets], _thrown = new int[Gadgets], _laid = new int[Gadgets], _hit = new int[Gadgets], _hitBy = new int[Gadgets];
        readonly float[] _in = new float[Rooms]; int _banks, _haul, _dashes, _tackles, _tackled, _caught, _bitten, _woke, _wakes, _ownTraps; float _first = -1, _firstBank = -1, _still, _loaded, _load, _stunned, _awake, _walked, _last, _nextPath, _nextCurve = CurveEvery; Vec2 _was;

        public Diary(Match m, int me, HousePlan plan) { _m = m; _me = me; _plan = plan; _was = m.Players[me].Pos; }

        /// <summary>Call after the match has moved on, then Hear for each of its events.</summary>
        public void Step()
        {
            float now = _m.Time, dt = now - _last; if (dt <= 0) return; _last = now; var p = _m.Players[_me]; int x = (int)p.Pos.X, y = (int)p.Pos.Y;
            _in[(int)_plan.At(Math.Max(0, Math.Min(_plan.House.Width - 1, x)), Math.Max(0, Math.Min(_plan.House.Height - 1, y)))] += dt;
            float step = Vec2.Distance(p.Pos, _was); _was = p.Pos; if (step < 3) _walked += step;   // more than that is being carried home
            if (step < 0.01f && p.CanAct) _still += dt; if (p.Carried.Count > 0) { _loaded += dt; _load += dt * p.CarriedValue; } if (!p.CanAct) _stunned += dt; if (_m.Human.Awake) _awake += dt;
            if (now >= _nextPath) { _nextPath += PathEvery; _path.Append(Digit(x)).Append(Digit(y)); }
            if (now >= _nextCurve) { _nextCurve += CurveEvery; _curve.Add(_m.Players.Select(q => q.Banked).ToArray()); }
        }

        static char Digit(int n) => Digits[Math.Max(0, Math.Min(Digits.Length - 1, n))];

        public void Hear(GameEvent e)
        {
            bool mine = e.Player == _me; int v = e.Value;
            switch (e.Kind)
            {
                case EventKind.Grabbed when mine: _grabbed[v]++; if (_first < 0) _first = _m.Time; break;
                case EventKind.Dropped when mine: _lost[v]++; break;
                case EventKind.Banked when mine: _banks++; _haul = Math.Max(_haul, v); if (_firstBank < 0) _firstBank = _m.Time; break;
                case EventKind.Dashed when mine: _dashes++; break;
                case EventKind.GadgetTaken when mine: _taken[v]++; break;
                case EventKind.Thrown when mine: _thrown[v]++; break;
                case EventKind.TrapPlaced when mine: _laid[v]++; break;
                case EventKind.Tackled: if (mine) _tackles++; else if (e.Other == _me) _tackled++; break;
                case EventKind.Hit: if (mine) _hit[v]++; else if (e.Other == _me) _hitBy[v]++; break;
                case EventKind.Splatted: if (mine) _hit[(int)Gadget.Tomato]++; else if (e.Other == _me) _hitBy[(int)Gadget.Tomato]++; break;
                case EventKind.TrapSprung: if (mine && e.Other == _me) _ownTraps++; else if (mine) _hitBy[v]++; else if (e.Other == _me) _hit[v]++; break;
                case EventKind.Caught when mine: _caught++; break;
                case EventKind.DogBit when mine: _bitten++; break;
                case EventKind.HumanWoke: _wakes++; if (mine) _woke++; break;
            }
        }

        static Dictionary<string, object> Named(int[] n, Func<int, string> name) { var d = new Dictionary<string, object>(); for (int i = 0; i < n.Length; i++) if (n[i] > 0) d[name(i)] = n[i]; return d; }
        static string Tool(int i) => i == 0 ? "Loot" : ((Gadget)i).ToString();

        /// <summary>The whole match in one page. finished is false when it was cut short.</summary>
        public Dictionary<string, object> Page(bool finished)
        {
            var p = _m.Players[_me]; int[] rank = _m.Ranking(); int place = Array.IndexOf(rank, _me); float t = Math.Max(_last, 0.001f);
            return new Dictionary<string, object>
            {
                ["finished"] = finished, ["time"] = _last, ["twist"] = _m.Twist, ["score"] = p.Banked, ["place"] = place + 1, ["seat"] = _me, ["scores"] = _m.Players.Select(q => q.Banked).ToArray(),
                ["gap"] = place == 0 ? p.Banked - _m.Players[rank[1]].Banked : p.Banked - _m.Players[rank[0]].Banked,   // ahead of the second, or behind the first
                ["first_grab"] = _first, ["first_bank"] = _firstBank, ["banks"] = _banks, ["haul"] = _haul, ["left_carrying"] = p.CarriedValue, ["golden"] = p.GoldenBanked,
                ["grabbed"] = Named(_grabbed, i => LootKind.All[i].Name), ["lost"] = Named(_lost, i => LootKind.All[i].Name),
                ["took"] = Named(_taken, Tool), ["threw"] = Named(_thrown, Tool), ["laid"] = Named(_laid, Tool), ["hit"] = Named(_hit, Tool), ["hit_by"] = Named(_hitBy, Tool),
                ["dashes"] = _dashes, ["tackles"] = _tackles, ["tackled"] = _tackled, ["caught"] = _caught, ["bitten"] = _bitten, ["own_traps"] = _ownTraps, ["trips"] = p.HumanTrips, ["woke"] = _woke, ["wakes"] = _wakes,
                ["walked"] = _walked, ["still"] = _still / t, ["loaded"] = _loaded / t, ["load"] = _loaded > 0 ? _load / _loaded : 0, ["stunned"] = _stunned, ["awake"] = _awake,
                ["rooms"] = Enumerable.Range(0, Rooms).Where(i => _in[i] > 0).ToDictionary(i => ((Room)i).ToString(), i => (object)_in[i]), ["curve"] = _curve.ToArray(), ["path"] = _path.ToString(),
            };
        }
    }
}

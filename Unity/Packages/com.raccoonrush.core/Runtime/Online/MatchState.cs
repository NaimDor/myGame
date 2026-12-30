using System;
using System.Collections.Generic;

namespace RaccoonRush.Core
{
    /// <summary>Turning a match into a message and back. The host writes; the others keep a copy of the match that only ever changes by reading.</summary>
    public sealed partial class Match
    {
        /// <summary>Whose places come first in a message: the players, the human, the dog.</summary>
        public const int Movers = 6;
        const int Players4 = 4;
        public int Ticks => _ticks;

        public void Write(Wire w)
        {
            if (Players.Length != Players4) throw new InvalidOperationException("Online matches have four raccoons");
            foreach (var p in Players) w.Place(p.Pos);
            w.Place(Human.Pos).Place(Dog != null ? Dog.Pos : Vec2.Zero);

            foreach (var p in Players)
            {
                w.Arrow(p.Facing).Arrow(p.Vel).Arrow(p.Knock).Ticks(p.Stun).Ticks(p.Protected).Ticks(p.DashLeft).Ticks(p.DashCooldown).Ticks(p.Stuck).Ticks(p.Splat);
                w.U8((int)p.Held).U16(p.Banked).U8(p.Tackles).U8(p.TrapHits).U8(p.OwnTrapHits).U8(p.TimesCaught).U8(p.HumanTrips).U8(p.GoldenBanked).U8(p.Carried.Count); foreach (int k in p.Carried) w.U8(k);
            }
            w.U8((Over ? 1 : 0) | (Human.Awake ? 2 : 0)).U16((int)(Noise * 100)).Ticks(Human.Trip).U8(Human.Target).U8(Dog != null ? Dog.Target : -1).Ticks(Dog != null ? Dog.Trip : 0);
            foreach (var g in Pickups) w.U8((int)g.Kind).Place(g.Pos).Ticks(g.Respawn);
            w.U8(Loot.Count); foreach (var l in Loot) w.U16(l.Id).U8(l.Kind).Place(l.Pos);
            w.U8(Traps.Count); foreach (var t in Traps) w.U16(t.Id).U8((int)t.Kind).U8(t.Owner).U8(t.Look).Place(t.Pos);
            w.U8(Projectiles.Count); foreach (var s in Projectiles) w.U16(s.Id).U8((int)s.Kind).U8(s.LootKind).Place(s.Pos).Arrow(s.Dir);
            w.U8(Clouds.Count); foreach (var c in Clouds) w.U16(c.Id).Place(c.Pos).Ticks(c.Left);
        }

        /// <summary>Things keep their identity from one message to the next, because the view remembers what it has drawn for each.</summary>
        public void Read(Wire r, int tick)
        {
            Events.Clear(); _ticks = tick; Time = tick * Dt;
            foreach (var p in Players) p.Pos = r.Place();
            Human.Pos = r.Place(); Vec2 dog = r.Place(); if (Dog != null) Dog.Pos = dog;

            foreach (var p in Players)
            {
                p.Facing = r.Arrow(); p.Vel = r.Arrow(); p.Knock = r.Arrow(); p.Stun = r.Ticks(); p.Protected = r.Ticks(); p.DashLeft = r.Ticks(); p.DashCooldown = r.Ticks(); p.Stuck = r.Ticks(); p.Splat = r.Ticks();
                p.Held = (Gadget)r.Below(9); p.Banked = r.U16(); p.Tackles = r.U8(); p.TrapHits = r.U8(); p.OwnTrapHits = r.U8(); p.TimesCaught = r.U8(); p.HumanTrips = r.U8(); p.GoldenBanked = r.U8();
                int n = r.U8(); p.Carried.Clear(); for (int i = 0; i < n; i++) p.Carried.Add(r.Below(LootKind.All.Length));
            }
            int flags = r.U8(); Over = (flags & 1) != 0; Human.Awake = (flags & 2) != 0; Noise = r.U16() / 100f; Human.Trip = r.Ticks(); Human.Target = Seat(r.S8()); int prey = Seat(r.S8()); float trip = r.Ticks(); if (Dog != null) { Dog.Target = prey; Dog.Trip = trip; }
            foreach (var g in Pickups) { g.Kind = (Gadget)r.Below(9); g.Pos = r.Place(); g.Respawn = r.Ticks(); }
            Sync(Loot, r, l => l.Id, id => new Loot { Id = id }, l => { l.Kind = r.Below(LootKind.All.Length); l.Pos = r.Place(); });
            Sync(Traps, r, t => t.Id, id => new Trap { Id = id }, t => { t.Kind = (Gadget)r.Below(9); t.Owner = r.Below(Players4); t.Look = r.Below(LootKind.All.Length); t.Pos = r.Place(); });
            Sync(Projectiles, r, s => s.Id, id => new Projectile { Id = id }, s => { s.Kind = (Gadget)r.Below(9); s.LootKind = Math.Min(r.S8(), LootKind.All.Length - 1); s.Pos = r.Place(); s.Dir = r.Arrow(); });
            Sync(Clouds, r, c => c.Id, id => new Cloud { Id = id }, c => { c.Pos = r.Place(); c.Left = r.Ticks(); });
        }

        static int Seat(int i) => i >= 0 && i < Players4 ? i : -1;

        static void Sync<T>(List<T> list, Wire r, Func<T, int> id, Func<int, T> make, Action<T> fill) where T : class
        {
            int n = r.U8(); var next = new List<T>(n);
            for (int i = 0; i < n; i++) { int key = r.U16(); T x = list.Find(o => id(o) == key) ?? make(key); fill(x); next.Add(x); }
            list.Clear(); list.AddRange(next);
        }
    }

    public sealed partial class Raccoon
    {
        /// <summary>Everything that decides how this raccoon moves next.</summary>
        public void CopyMotion(Raccoon o)
        {
            Pos = o.Pos; Facing = o.Facing; Vel = o.Vel; Knock = o.Knock; Stun = o.Stun; Protected = o.Protected; DashLeft = o.DashLeft; DashCooldown = o.DashCooldown; Stuck = o.Stuck; Splat = o.Splat;
        }
    }
}

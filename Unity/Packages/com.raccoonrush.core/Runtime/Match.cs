using System;
using System.Collections.Generic;

namespace RaccoonRush.Core
{
    /// <summary>A full match. Call Tick at Rules.TickRate; read the state and Events to draw it.</summary>
    public sealed class Match
    {
        public readonly Rules Rules; public readonly House House;
        public readonly Raccoon[] Players;
        public readonly List<Loot> Loot = new List<Loot>();
        public readonly List<Pickup> Pickups = new List<Pickup>();
        public readonly List<Trap> Traps = new List<Trap>();
        public readonly List<Projectile> Projectiles = new List<Projectile>();
        public readonly Human Human = new Human();
        /// <summary>What happened in the latest tick.</summary>
        public readonly List<GameEvent> Events = new List<GameEvent>();
        public float Time { get; private set; }
        public float Noise { get; private set; }
        public bool Over { get; private set; }

        readonly Rng _rng; readonly List<float> _lootTimers = new List<float>();
        int _nextId; int _ticks; bool _goldenOut;
        const float Dt = Rules.Dt;

        public Match(ulong seed, int players = 4, Rules rules = null, House house = null)
        {
            Rules = rules ?? new Rules(); House = house ?? HouseGenerator.Generate(seed); _rng = new Rng(seed);
            if (players < 1 || players > House.Cans.Count) throw new ArgumentOutOfRangeException(nameof(players));
            Players = new Raccoon[players];
            for (int i = 0; i < players; i++)
                Players[i] = new Raccoon { Id = i, Pos = House.Cans[i], Can = House.Cans[i] };
            Human.Pos = House.Bed;
            for (int i = 0; i < Rules.LootCount; i++) SpawnLoot();
            for (int i = 0; i < 6; i++) Pickups.Add(new Pickup { Kind = RandomGadget(), Pos = FreeSpot() });
        }

        public void Tick(PlayerInput[] inputs)
        {
            if (inputs.Length != Players.Length) throw new ArgumentException("One input per player is required");
            Events.Clear();
            if (Over) return;
            Time = ++_ticks * Dt;
            // Rotate who goes first, or player 0 would win every tie for the same item.
            foreach (var p in Order()) StepPlayer(p, inputs[p.Id]);
            StepTackles(); StepProjectiles(); StepTraps(); StepItems(); StepHuman();
            if (!_goldenOut && Time >= Rules.GoldenAt) SpawnGolden();
            if (Time >= Rules.MatchLength) { Over = true; Emit(EventKind.MatchEnded, Human.Pos); }
        }

        /// <summary>Player ids, best first. Loot still in your paws doesn't count.</summary>
        public int[] Ranking()
        {
            var ids = new int[Players.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = i;
            Array.Sort(ids, (a, b) => Players[a].Banked != Players[b].Banked
                ? Players[b].Banked.CompareTo(Players[a].Banked) : a.CompareTo(b));
            return ids;
        }

        IEnumerable<Raccoon> Order()
        {
            for (int i = 0; i < Players.Length; i++) yield return Players[(i + _ticks) % Players.Length];
        }

        void StepPlayer(Raccoon p, PlayerInput input)
        {
            p.Stun = Down(p.Stun); p.Protected = Down(p.Protected); p.DashCooldown = Down(p.DashCooldown);
            if (p.Knock.Length > 0.3f) { p.Pos = House.Move(p.Pos, p.Knock * Dt, Rules.Radius); p.Knock *= 0.85f; }
            if (!p.CanAct) { p.DashLeft = 0; return; }

            Vec2 move = input.Move.Clamped;
            if (float.IsNaN(move.X) || float.IsNaN(move.Y)) move = Vec2.Zero;   // never trust a client
            if (move.Length > 0.1f && p.DashLeft <= 0) p.Facing = move.Normalized;
            if (input.Dash && p.DashCooldown <= 0)
            {
                p.DashLeft = Rules.DashTime; p.DashCooldown = Rules.DashCooldown;
                AddNoise(Rules.DashNoise); Emit(EventKind.Dashed, p.Pos, p.Id);
            }
            Vec2 before = p.Pos;
            if (p.DashLeft > 0) { p.Pos = House.Move(p.Pos, p.Facing * (Rules.DashSpeed * Dt), Rules.Radius); p.DashLeft = Down(p.DashLeft); }
            else p.Pos = House.Move(p.Pos, move * (SpeedOf(p) * Dt), Rules.Radius);
            AddNoise(Vec2.Distance(before, p.Pos) * p.Weight * Rules.NoisePerWeightMetre);

            if (input.UseGadget) UseGadget(p);
            if (p.Carried.Count > 0 && Vec2.Distance(p.Pos, p.Can) < Rules.BankRange)
            {
                int v = p.CarriedValue; p.Banked += v;
                foreach (int k in p.Carried) if (k != LootKind.Golden) _lootTimers.Add(Rules.LootRespawn);
                p.Carried.Clear(); Emit(EventKind.Banked, p.Pos, p.Id, value: v);
            }
        }

        public float SpeedOf(Raccoon p) => Rules.Speed * Math.Max(Rules.MinSpeedFactor, 1f - p.Weight * Rules.SlowPerWeight);

        void UseGadget(Raccoon p)
        {
            switch (p.Held)
            {
                case Gadget.BananaPeel:
                case Gadget.PotsOnString:
                    foreach (var o in Players) if (Vec2.Distance(p.Pos, o.Can) < Rules.NoTrapNearCan) return;
                    if (Traps.FindAll(t => t.Owner == p.Id).Count >= Rules.MaxTraps) Traps.Remove(Traps.Find(t => t.Owner == p.Id));
                    Traps.Add(new Trap { Id = _nextId++, Owner = p.Id, Kind = p.Held, Pos = p.Pos, Arm = Rules.TrapArmTime });
                    Emit(EventKind.TrapPlaced, p.Pos, p.Id, value: (int)p.Held);
                    p.Held = Gadget.None; return;
                case Gadget.None when p.Carried.Count == 0: return;
            }
            var shot = new Projectile { Id = _nextId++, Owner = p.Id, Kind = p.Held, Pos = p.Pos, Dir = Aim(p), Left = Rules.ThrowRange };
            if (p.Held == Gadget.None)
            {
                shot.LootKind = p.Carried[p.Carried.Count - 1];
                p.Carried.RemoveAt(p.Carried.Count - 1);
            }
            p.Held = Gadget.None; Projectiles.Add(shot); Emit(EventKind.Thrown, p.Pos, p.Id, value: (int)shot.Kind);
        }

        /// <summary>Facing direction, bent towards the nearest visible rival inside the assist cone.</summary>
        Vec2 Aim(Raccoon p)
        {
            Vec2 best = p.Facing; float bestDist = Rules.ThrowRange, cone = (float)Math.Cos(Rules.AimAssistDegrees * Math.PI / 180);
            foreach (var o in Players)
            {
                float d = Vec2.Distance(p.Pos, o.Pos);
                if (o == p || d >= bestDist || d < 0.01f) continue;
                Vec2 dir = (o.Pos - p.Pos).Normalized;
                if (Vec2.Dot(dir, p.Facing) < cone || !House.Sees(p.Pos, o.Pos)) continue;
                best = dir; bestDist = d;
            }
            return best;
        }

        void StepTackles()
        {
            foreach (var a in Order())
            {
                if (a.DashLeft <= 0) continue;
                foreach (var b in Players)
                {
                    if (a == b || b.Protected > 0 || b.Stun > 0 || Vec2.Distance(a.Pos, b.Pos) > Rules.Radius * 2.2f) continue;
                    a.Tackles++; AddNoise(Rules.TackleNoise); Emit(EventKind.Tackled, b.Pos, a.Id, b.Id);
                    Hurt(b, a.Facing * 7f, Math.Max(1, b.Carried.Count / 2)); a.DashLeft = 0; break;
                }
            }
        }

        void StepProjectiles()
        {
            for (int i = Projectiles.Count - 1; i >= 0; i--)
            {
                var s = Projectiles[i]; float step = Rules.ThrowSpeed * Dt; Vec2 next = s.Pos + s.Dir * step;
                bool done = House.Solid(next) || (s.Left -= step) <= 0;
                if (!House.Solid(next)) s.Pos = next;
                foreach (var p in Players)
                {
                    if (done || p.Id == s.Owner || p.Protected > 0 || Vec2.Distance(p.Pos, s.Pos) > Rules.HitRange) continue;
                    done = true;
                    if (s.Kind != Gadget.SqueakyToy)
                    {
                        Emit(EventKind.Hit, p.Pos, s.Owner, p.Id); Hurt(p, s.Dir * (s.Kind == Gadget.Pillow ? 10f : 4f), 1);
                    }
                }
                if (!done && Human.Awake && Human.Trip <= 0 && s.Kind == Gadget.Pillow && Vec2.Distance(Human.Pos, s.Pos) < Rules.HitRange)
                { done = true; TripHuman(s.Owner); }
                if (!done) continue;
                Projectiles.RemoveAt(i);
                if (s.LootKind >= 0) Drop(s.LootKind, s.Pos);
                if (s.Kind == Gadget.SqueakyToy)
                {
                    AddNoise(Rules.SqueakNoise); Lure(s.Pos); Emit(EventKind.Squeaked, s.Pos, s.Owner);
                }
            }
        }

        void StepTraps()
        {
            for (int i = Traps.Count - 1; i >= 0; i--)
            {
                var t = Traps[i];
                if ((t.Arm = Down(t.Arm)) > 0) continue;
                bool sprung = false;
                foreach (var p in Players)
                {
                    if (p.Protected > 0 || p.Stun > 0 || Vec2.Distance(p.Pos, t.Pos) > Rules.TrapRange) continue;
                    sprung = true;
                    if (p.Id == t.Owner) p.OwnTrapHits++; else Players[t.Owner].TrapHits++;
                    Emit(EventKind.TrapSprung, t.Pos, p.Id, t.Owner, (int)t.Kind);
                    if (t.Kind == Gadget.BananaPeel) Hurt(p, p.Facing * 11f, 2); else Hurt(p, Vec2.Zero, 0);
                    break;
                }
                if (!sprung && Human.Awake && Human.Trip <= 0 && Vec2.Distance(Human.Pos, t.Pos) < Rules.TrapRange)
                { sprung = true; TripHuman(t.Owner); }
                if (!sprung) continue;
                Traps.RemoveAt(i);
                if (t.Kind == Gadget.PotsOnString) { AddNoise(Rules.PotsNoise); Lure(t.Pos); }
            }
        }

        void StepItems()
        {
            foreach (var l in Loot) l.GrabDelay = Down(l.GrabDelay);
            foreach (var p in Order())
            {
                if (!p.CanAct) continue;
                for (int i = Loot.Count - 1; i >= 0 && p.Carried.Count < Rules.MaxCarried; i--)
                {
                    if (Loot[i].GrabDelay > 0 || Vec2.Distance(p.Pos, Loot[i].Pos) > Rules.GrabRange) continue;
                    p.Carried.Add(Loot[i].Kind); Emit(EventKind.Grabbed, Loot[i].Pos, p.Id, value: Loot[i].Kind); Loot.RemoveAt(i);
                }
                foreach (var g in Pickups)
                {
                    if (g.Respawn > 0 || p.Held != Gadget.None || Vec2.Distance(p.Pos, g.Pos) > Rules.GrabRange) continue;
                    p.Held = g.Kind; g.Respawn = Rules.GadgetRespawn; Emit(EventKind.GadgetTaken, g.Pos, p.Id, value: (int)g.Kind);
                }
            }
            foreach (var g in Pickups)
                if (g.Respawn > 0 && (g.Respawn = Down(g.Respawn)) <= 0) { g.Kind = RandomGadget(); g.Pos = FreeSpot(); }
            for (int i = _lootTimers.Count - 1; i >= 0; i--)
                if ((_lootTimers[i] -= Dt) <= 0) { _lootTimers.RemoveAt(i); SpawnLoot(); }
        }

        void StepHuman()
        {
            var h = Human;
            if (!h.Awake)
            {
                if (Noise >= Rules.WakeAt) { h.Awake = true; h.HuntLeft = Rules.HuntTime; h.Pos = House.Bed; Emit(EventKind.HumanWoke, h.Pos); }
                else Noise = Math.Max(0, Noise - Rules.QuietPerSecond * Dt);
                return;
            }
            h.HuntLeft -= Dt; h.LureLeft = Down(h.LureLeft); h.Trip = Down(h.Trip);
            Noise = Rules.WakeAt;
            if (h.HuntLeft <= 0)
            {
                h.Awake = false; h.Target = -1; h.Trip = h.LureLeft = 0; h.Pos = House.Bed;
                Noise = Rules.NoiseAfterHunt; Emit(EventKind.HumanSlept, h.Pos); return;
            }
            if (h.Trip > 0) return;

            // Goes for a recent noise first, then whoever is closest, preferring visible and loaded raccoons.
            h.Target = -1; float best = float.MaxValue;
            foreach (var p in Players)
            {
                if (p.Protected > 0) continue;
                float d = House.PathLength(h.Pos, p.Pos) - p.Weight * 0.5f;
                if (Vec2.Distance(h.Pos, p.Pos) > Rules.HumanSight || !House.Sees(h.Pos, p.Pos)) d += 12f;
                if (d < best) { best = d; h.Target = p.Id; }
            }
            Vec2 goal = h.LureLeft > 0 ? h.LurePos : h.Target >= 0 ? Players[h.Target].Pos : House.Bed;
            if (Vec2.Distance(h.Pos, goal) > 0.1f) h.Pos = House.Move(h.Pos, House.Steer(h.Pos, goal) * (Rules.HumanSpeed * Dt), Rules.Radius);
            foreach (var p in Players)
            {
                if (p.Protected > 0 || Vec2.Distance(p.Pos, h.Pos) > Rules.CatchRange) continue;
                p.TimesCaught++; Emit(EventKind.Caught, p.Pos, p.Id, value: p.CarriedValue);
                foreach (int k in p.Carried)
                    if (k == LootKind.Golden) Drop(k, h.Pos); else _lootTimers.Add(Rules.LootRespawn);
                p.Carried.Clear(); p.Pos = p.Can; p.Knock = Vec2.Zero; p.DashLeft = 0;
                p.Stun = Rules.CaughtStun; p.Protected = Rules.CaughtStun + Rules.ProtectTime;
            }
        }

        void Hurt(Raccoon p, Vec2 knock, int drops)
        {
            p.Stun = Rules.StunTime; p.Protected = Rules.StunTime + Rules.ProtectTime; p.Knock = knock; p.DashLeft = 0;
            for (int i = 0; i < drops && p.Carried.Count > 0; i++)
            {
                int k = p.Carried[p.Carried.Count - 1]; p.Carried.RemoveAt(p.Carried.Count - 1); Drop(k, p.Pos);
            }
        }

        void Drop(int kind, Vec2 from)
        {
            double a = _rng.Range(0f, 6.2831f);
            Vec2 at = House.Move(from, new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * _rng.Range(0.8f, 1.6f), 0.2f);
            Loot.Add(new Loot { Id = _nextId++, Kind = kind, Pos = at, GrabDelay = 0.4f }); Emit(EventKind.Dropped, at, value: kind);
        }

        void TripHuman(int by) { Human.Trip = Rules.HumanTripTime; Emit(EventKind.HumanTripped, Human.Pos, by); }
        void Lure(Vec2 at) { if (Human.Awake) { Human.LurePos = at; Human.LureLeft = Rules.LureTime; } }
        void AddNoise(float n) { if (!Human.Awake) Noise = Math.Min(Rules.WakeAt, Noise + n); }

        void SpawnLoot()
        {
            int total = 0; foreach (int f in LootKind.Frequency) total += f;
            int r = _rng.Range(total), kind = 0;
            while ((r -= LootKind.Frequency[kind]) >= 0) kind++;
            Loot.Add(new Loot { Id = _nextId++, Kind = kind, Pos = FreeSpot() });
        }

        void SpawnGolden()
        {
            // At the foot of the bed: the middle of the house, and the riskiest place in it.
            _goldenOut = true; Vec2 best = House.Bed;
            Loot.Add(new Loot { Id = _nextId++, Kind = LootKind.Golden, Pos = best }); Emit(EventKind.GoldenAppeared, best);
        }

        Vec2 FreeSpot()
        {
            for (int tries = 0; ; tries++)
            {
                Vec2 s = House.IndoorFloor[_rng.Range(House.IndoorFloor.Count)]; bool clear = true;
                foreach (var l in Loot) clear &= Vec2.Distance(l.Pos, s) > 0.9f;
                foreach (var p in Players) clear &= Vec2.Distance(p.Pos, s) > 2f;
                if (clear || tries > 40) return s;
            }
        }

        Gadget RandomGadget() => (Gadget)(1 + _rng.Range(4));
        static float Down(float t) => Math.Max(0, t - Dt);
        void Emit(EventKind k, Vec2 pos, int player = -1, int other = -1, int value = 0) => Events.Add(new GameEvent(k, pos, player, other, value));
    }
}

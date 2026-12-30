using System;
using System.Collections.Generic;

namespace RaccoonRush.Core
{
    /// <summary>A full match. Call Tick at Rules.TickRate; read the state and Events to draw it.</summary>
    public sealed partial class Match
    {
        public readonly Rules Rules; public readonly House House;
        public readonly Raccoon[] Players;
        public readonly List<Loot> Loot = new List<Loot>();
        public readonly List<Pickup> Pickups = new List<Pickup>();
        public readonly List<Trap> Traps = new List<Trap>();
        public readonly List<Projectile> Projectiles = new List<Projectile>();
        public readonly List<Cloud> Clouds = new List<Cloud>();
        public readonly Human Human = new Human();
        /// <summary>Only with the GuardDog twist, otherwise null.</summary>
        public readonly Dog Dog;
        public readonly Twist Twist;
        /// <summary>What happened in the latest tick.</summary>
        public readonly List<GameEvent> Events = new List<GameEvent>();
        public float Time { get; private set; }
        public float Noise { get; private set; }
        public bool Over { get; private set; }

        readonly Vec2 _pillowSide; readonly Rng _rng; readonly List<float> _lootTimers = new List<float>();
        int _nextId; int _ticks; bool _goldenOut; readonly float[] _loud;
        const float Dt = Rules.Dt;

        public Match(ulong seed, int players = 4, Rules rules = null, House house = null, Twist? twist = null)
        {
            Rules = rules ?? new Rules(); House = house ?? HouseGenerator.Generate(seed); _rng = new Rng(seed);
            if (players < 1 || players > House.Cans.Count) throw new ArgumentOutOfRangeException(nameof(players));
            Players = new Raccoon[players]; _loud = new float[players];
            // Corners are very close to equal but not perfectly, so deal them out. A hand-picked house keeps its order.
            int first = house == null ? _rng.Range(House.Cans.Count) : 0;
            for (int i = 0; i < players; i++)
            {
                Vec2 can = House.Cans[(i + first) % House.Cans.Count]; Players[i] = new Raccoon { Id = i, Pos = can, Can = can };
            }
            // The bed spans the two middle tiles. Pick a side at random, or one half of the map is always closer.
            _pillowSide = House.Bed + new Vec2(_rng.Range(2) - 0.5f, 0); Human.Pos = _pillowSide;
            Twist = twist ?? (Twist)_rng.Range(4);
            if (Twist == Twist.GuardDog)
            {
                int side = _rng.Range(4); Dog = new Dog { Waypoint = side };
                Dog.Pos = (Corner(side) + Corner((side + 3) % 4)) * 0.5f;
            }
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
            StepTackles(); StepProjectiles(); StepTraps(); StepClouds(); StepItems(); StepHuman(); StepDog();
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
            if (!Walk(p, input, out Vec2 from, out bool dashed)) return;
            if (p.Stuck > 0) { if (input.UseGadget) UseGadget(p); return; }
            if (dashed) { AddNoise(Rules.DashNoise, p.Id); Emit(EventKind.Dashed, from, p.Id); }
            AddNoise(Vec2.Distance(from, p.Pos) * p.Weight * Rules.NoisePerWeightMetre, p.Id);

            if (input.UseGadget) UseGadget(p);
            if (p.Carried.Count > 0 && Vec2.Distance(p.Pos, p.Can) < Rules.BankRange)
            {
                int v = p.CarriedValue; p.Banked += v;
                foreach (int k in p.Carried) if (k == LootKind.Golden) p.GoldenBanked++; else _lootTimers.Add(Rules.LootRespawn);
                p.Carried.Clear(); Emit(EventKind.Banked, p.Pos, p.Id, value: v);
            }
        }

        /// <summary>
        /// Moves one raccoon for one tick and nothing else, so that a phone in an online match can run its own raccoon ahead of the host's answer.
        /// Returns false while it can't act. from is where the step began.
        /// </summary>
        public bool Walk(Raccoon p, PlayerInput input, out Vec2 from, out bool dashed)
        {
            dashed = false;
            p.Stun = Down(p.Stun); p.Protected = Down(p.Protected); p.DashCooldown = Down(p.DashCooldown);
            p.Splat = Down(p.Splat); p.Stuck = Down(p.Stuck);
            if (p.Knock.Length > 0.3f) { p.Pos = House.Move(p.Pos, p.Knock * Dt, Rules.Radius); p.Knock *= 0.85f; }
            from = p.Pos;
            if (!p.CanAct) { p.DashLeft = 0; p.Vel = Vec2.Zero; return false; }

            Vec2 move = input.Move.Clamped;
            if (float.IsNaN(move.X) || float.IsNaN(move.Y)) move = Vec2.Zero;   // never trust a client
            if (move.Length > 0.1f && p.DashLeft <= 0) p.Facing = move.Normalized;
            if (p.Stuck > 0) { p.Vel = Vec2.Zero; return true; }
            if (input.Dash && p.DashCooldown <= 0) { p.DashLeft = Rules.DashTime; p.DashCooldown = Rules.DashCooldown; dashed = true; }
            bool ice = Twist == Twist.SlipperyFloors && !House.Garden(p.Pos);
            if (p.DashLeft > 0) { p.Vel = p.Facing * SpeedOf(p); p.Pos = House.Move(p.Pos, p.Facing * (Rules.DashSpeed * Dt), Rules.Radius); p.DashLeft = Down(p.DashLeft); }
            else
            {
                Vec2 want = move * (SpeedOf(p) * CloudFactor(p.Pos));
                p.Vel = ice ? p.Vel + (want - p.Vel) * Rules.IceGrip : want;
                p.Pos = House.Move(p.Pos, p.Vel * Dt, Rules.Radius);
                if (ice) p.Vel = (p.Pos - from) * (1f / Dt);   // walls stop a slide
            }
            return true;
        }

        public float SpeedOf(Raccoon p) => Rules.Speed * Math.Max(Rules.MinSpeedFactor, 1f - p.Weight * Rules.SlowPerWeight);

        void UseGadget(Raccoon p)
        {
            switch (p.Held)
            {
                case Gadget.BananaPeel:
                case Gadget.PotsOnString:
                case Gadget.GluePuddle:
                case Gadget.FakeLoot:
                    foreach (var o in Players) if (Vec2.Distance(p.Pos, o.Can) < Rules.NoTrapNearCan) return;
                    if (Traps.FindAll(t => t.Owner == p.Id).Count >= Rules.MaxTraps) Traps.Remove(Traps.Find(t => t.Owner == p.Id));
                    Traps.Add(new Trap { Id = _nextId++, Owner = p.Id, Kind = p.Held, Pos = p.Pos, Arm = Rules.TrapArmTime, Look = 2 + _rng.Range(3) });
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
                    a.Tackles++; AddNoise(Rules.TackleNoise, a.Id); Emit(EventKind.Tackled, b.Pos, a.Id, b.Id);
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
                    if (s.Kind == Gadget.Tomato) { p.Splat = Rules.SplatTime; Emit(EventKind.Splatted, p.Pos, s.Owner, p.Id); }
                    else if (s.Kind != Gadget.SqueakyToy && s.Kind != Gadget.StinkySock)
                    {
                        Emit(EventKind.Hit, p.Pos, s.Owner, p.Id, (int)s.Kind); Hurt(p, s.Dir * (s.Kind == Gadget.Pillow ? 10f : 4f), 1);
                    }
                }
                if (!done && Human.Awake && Human.Trip <= 0 && s.Kind == Gadget.Pillow && Vec2.Distance(Human.Pos, s.Pos) < Rules.HitRange)
                { done = true; TripHuman(s.Owner); }
                if (!done) continue;
                Projectiles.RemoveAt(i);
                if (s.LootKind >= 0) Drop(s.LootKind, s.Pos);
                if (s.Kind == Gadget.StinkySock)
                {
                    Clouds.Add(new Cloud { Id = _nextId++, Pos = s.Pos, Left = Rules.CloudTime }); Emit(EventKind.SockBurst, s.Pos, s.Owner);
                }
                if (s.Kind == Gadget.SqueakyToy)
                {
                    AddNoise(Rules.SqueakNoise, s.Owner); Lure(s.Pos); Emit(EventKind.Squeaked, s.Pos, s.Owner);
                }
            }
        }

        void StepTraps()
        {
            for (int i = Traps.Count - 1; i >= 0; i--)
            {
                var t = Traps[i];
                if ((t.Arm = Down(t.Arm)) > 0) continue;
                bool sprung = false; int by = t.Owner;
                foreach (var p in Players)
                {
                    if (p.Protected > 0 || p.Stun > 0 || p.Stuck > 0) continue;
                    if (Vec2.Distance(p.Pos, t.Pos) > (t.Kind == Gadget.FakeLoot ? Rules.GrabRange : Rules.TrapRange)) continue;
                    sprung = true; by = p.Id;
                    if (p.Id == t.Owner) p.OwnTrapHits++; else Players[t.Owner].TrapHits++;
                    Emit(EventKind.TrapSprung, t.Pos, p.Id, t.Owner, (int)t.Kind);
                    switch (t.Kind)
                    {
                        case Gadget.BananaPeel: Hurt(p, p.Facing * 11f, 2); break;
                        case Gadget.GluePuddle: p.Stuck = Math.Min(Rules.GlueMax, Rules.GlueTime + p.Weight * Rules.GluePerWeight); p.DashLeft = 0; break;
                        case Gadget.FakeLoot: AddNoise(Rules.FakeNoise, p.Id); Hurt(p, p.Facing * -6f, 1); break;
                        default: Hurt(p, Vec2.Zero, 0); break;
                    }
                    break;
                }
                bool trips = t.Kind != Gadget.FakeLoot;   // only raccoons are greedy enough to grab it
                if (!sprung && trips && Dog != null && Dog.Trip <= 0 && Vec2.Distance(Dog.Pos, t.Pos) < Rules.TrapRange)
                { sprung = true; Dog.Trip = Rules.HumanTripTime; Dog.Target = -1; Emit(EventKind.DogTripped, Dog.Pos, t.Owner); }
                if (!sprung && trips && Human.Awake && Human.Trip <= 0 && Vec2.Distance(Human.Pos, t.Pos) < Rules.TrapRange)
                { sprung = true; TripHuman(t.Owner); }
                if (!sprung) continue;
                Traps.RemoveAt(i);
                if (t.Kind == Gadget.PotsOnString) { AddNoise(Rules.PotsNoise, by); Lure(t.Pos); }
            }
        }

        void StepClouds()
        {
            for (int i = Clouds.Count - 1; i >= 0; i--) if ((Clouds[i].Left -= Dt) <= 0) Clouds.RemoveAt(i);
        }

        float CloudFactor(Vec2 p)
        {
            foreach (var c in Clouds) if (Vec2.Distance(c.Pos, p) < Rules.CloudRadius) return Rules.CloudSpeedFactor;
            return 1f;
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
                if (Noise >= Rules.WakeAt) { h.Awake = true; h.HuntLeft = Rules.HuntTime; h.Pos = _pillowSide; Emit(EventKind.HumanWoke, h.Pos, Loudest()); }
                else { Noise = Math.Max(0, Noise - Rules.QuietPerSecond * Dt); for (int i = 0; i < _loud.Length; i++) _loud[i] *= 0.997f; }
                return;
            }
            h.HuntLeft -= Dt; h.LureLeft = Down(h.LureLeft); h.Trip = Down(h.Trip);
            Noise = Rules.WakeAt;
            if (h.HuntLeft <= 0)
            {
                h.Awake = false; h.Target = -1; h.Trip = h.LureLeft = 0; h.Pos = _pillowSide;
                Noise = Rules.NoiseAfterHunt; Emit(EventKind.HumanSlept, h.Pos); return;
            }
            if (h.Trip > 0) return;

            // Goes for a recent noise first, then whoever is closest, preferring visible and loaded raccoons.
            h.Target = -1; float best = float.MaxValue, sight = Twist == Twist.PowerCut ? Rules.DarkHumanSight : Rules.HumanSight;
            foreach (var p in Players)
            {
                if (p.Protected > 0) continue;
                float d = House.PathLength(h.Pos, p.Pos) - p.Weight * 0.5f;
                if (Vec2.Distance(h.Pos, p.Pos) > sight || !House.Sees(h.Pos, p.Pos)) d += 12f;
                if (d < best) { best = d; h.Target = p.Id; }
            }
            Vec2 goal = h.LureLeft > 0 ? h.LurePos : h.Target >= 0 ? Players[h.Target].Pos : _pillowSide;
            if (Vec2.Distance(h.Pos, goal) > 0.1f) h.Pos = House.Move(h.Pos, House.Steer(h.Pos, goal) * (Rules.HumanSpeed * CloudFactor(h.Pos) * Dt), Rules.Radius);
            foreach (var p in Players)
            {
                if (p.Protected > 0 || Vec2.Distance(p.Pos, h.Pos) > Rules.CatchRange) continue;
                p.TimesCaught++; Emit(EventKind.Caught, p.Pos, p.Id, value: p.CarriedValue);
                foreach (int k in p.Carried)
                    if (k == LootKind.Golden) Drop(k, h.Pos, p.Id); else _lootTimers.Add(Rules.LootRespawn);
                p.Carried.Clear(); p.Pos = p.Can; p.Knock = p.Vel = Vec2.Zero; p.Stuck = p.Splat = 0; p.DashLeft = 0;
                p.Stun = Rules.CaughtStun; p.Protected = Rules.CaughtStun + Rules.ProtectTime;
            }
        }

        void StepDog()
        {
            if (Dog == null) return;
            var d = Dog;
            if ((d.Trip = Down(d.Trip)) > 0) return;
            d.Rest = Down(d.Rest); d.LureLeft = Down(d.LureLeft);
            if (d.Target >= 0 && ((d.ChaseLeft -= Dt) <= 0 || !Tempting(Players[d.Target]))) { d.Target = -1; d.Rest = Rules.DogRest; }
            if (d.Target < 0 && d.Rest <= 0 && d.LureLeft <= 0)
            {
                float best = Rules.DogSight;
                foreach (var p in Order())
                {
                    float dist = Vec2.Distance(p.Pos, d.Pos);
                    if (dist >= best || !Tempting(p) || !House.Sees(d.Pos, p.Pos)) continue;
                    best = dist; d.Target = p.Id;
                }
                if (d.Target >= 0) { d.ChaseLeft = Rules.DogChase; AddNoise(Rules.BarkNoise, d.Target); Emit(EventKind.DogBarked, d.Pos, d.Target); }
            }
            Vec2 goal = d.LureLeft > 0 ? d.LurePos : d.Target >= 0 ? Players[d.Target].Pos : Corner(d.Waypoint);
            float speed = Rules.DogSpeed * (d.Target >= 0 || d.LureLeft > 0 ? 1f : 0.55f) * CloudFactor(d.Pos);
            if (Vec2.Distance(d.Pos, goal) > 0.4f)
            {
                Vec2 next = House.Move(d.Pos, House.Steer(d.Pos, goal, true) * (speed * Dt), Rules.Radius);
                if (House.Garden(next)) d.Pos = next;
            }
            else if (d.Target < 0 && d.LureLeft <= 0) d.Waypoint = (d.Waypoint + 1) % 4;
            if (d.Target < 0) return;
            var prey = Players[d.Target];
            if (Vec2.Distance(prey.Pos, d.Pos) > Rules.CatchRange) return;
            Emit(EventKind.DogBit, prey.Pos, prey.Id); Hurt(prey, (prey.Pos - d.Pos).Normalized * 6f, 2);
            d.Target = -1; d.Rest = Rules.DogRest;
        }

        /// <summary>The dog only cares about loot in its garden, and leaves you alone beside your own can.</summary>
        bool Tempting(Raccoon p) => p.Carried.Count > 0 && p.Protected <= 0 && House.Garden(p.Pos)
            && Vec2.Distance(p.Pos, p.Can) > Rules.DogSafeNearCan;

        Vec2 Corner(int i) => new Vec2(i == 0 || i == 3 ? 3.5f : House.Width - 3.5f, i < 2 ? 3.5f : House.Height - 3.5f);

        void Hurt(Raccoon p, Vec2 knock, int drops)
        {
            p.Stun = Rules.StunTime; p.Protected = Rules.StunTime + Rules.ProtectTime; p.Knock = knock; p.DashLeft = 0; p.Stuck = 0;
            for (int i = 0; i < drops && p.Carried.Count > 0; i++)
            {
                int k = p.Carried[p.Carried.Count - 1]; p.Carried.RemoveAt(p.Carried.Count - 1); Drop(k, p.Pos, p.Id);
            }
        }

        void Drop(int kind, Vec2 from, int by = -1)
        {
            double a = _rng.Range(0f, 6.2831f);
            Vec2 at = House.Move(from, new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * _rng.Range(0.8f, 1.6f), 0.2f);
            Loot.Add(new Loot { Id = _nextId++, Kind = kind, Pos = at, GrabDelay = 0.4f }); Emit(EventKind.Dropped, at, by, value: kind);
        }

        void TripHuman(int by) { Players[by].HumanTrips++; Human.Trip = Rules.HumanTripTime; Emit(EventKind.HumanTripped, Human.Pos, by); }
        void Lure(Vec2 at)
        {
            if (Human.Awake) { Human.LurePos = at; Human.LureLeft = Rules.LureTime; }
            if (Dog != null && House.Garden(at)) { Dog.LurePos = at; Dog.LureLeft = Rules.LureTime; Dog.Target = -1; }
        }
        void AddNoise(float n, int by) { if (Human.Awake) return; Noise = Math.Min(Rules.WakeAt, Noise + n); _loud[by] += n; }

        /// <summary>Who gets the blame for waking the human: whoever made the most noise lately.</summary>
        int Loudest() { int worst = 0; for (int i = 1; i < _loud.Length; i++) if (_loud[i] > _loud[worst]) worst = i; Array.Clear(_loud, 0, _loud.Length); return worst; }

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
            _goldenOut = true; Vec2 best = _pillowSide;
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

        Gadget RandomGadget() => (Gadget)(1 + _rng.Range(8));
        static float Down(float t) => Math.Max(0, t - Dt);
        void Emit(EventKind k, Vec2 pos, int player = -1, int other = -1, int value = 0) => Events.Add(new GameEvent(k, pos, player, other, value));
    }
}

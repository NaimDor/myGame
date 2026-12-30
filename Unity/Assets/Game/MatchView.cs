using System.Collections.Generic;
using RaccoonRush.Core;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>Draws a Match. It only reads the state, so the same view works for bots, replays and online play.</summary>
    public sealed class MatchView
    {
        sealed class Actor { public GameObject Go; public Vector3 From, To; public RaccoonView Raccoon; public Transform Ring; public GameObject Stack; public int StackCount = -1; public float Tower, Height = 1.6f, Mood; public Move Move; }

        readonly Match _m; readonly Transform _root; readonly Camera _cam; readonly int _me;
        readonly List<Actor> _players = new List<Actor>(); readonly Actor _human, _dog;
        readonly Dictionary<object, GameObject> _things = new Dictionary<object, GameObject>();
        readonly Dictionary<Pickup, Gadget> _pickupKind = new Dictionary<Pickup, Gadget>();
        readonly HashSet<object> _seen = new HashSet<object>(); readonly List<object> _gone = new List<object>();
        readonly Effects _fx; readonly HumanView _man; readonly DogView _hound; readonly float[] _dust = new float[4];
        readonly Light _light, _torch; readonly bool _dark; readonly HouseView _house; readonly MatchSound _sound; float _shake; Vector3 _camPos, _lead;

        public const float Pitch = 54;   // how far the camera looks down
        /// <summary>For test pictures: look here instead of at the player, this many times further away.</summary>
        public Vector3? Watch; public float Away = 1;
        public HousePlan Plan { get; }

        public static Vector3 World(Vec2 p) => new Vector3(p.X, 0, -p.Y);

        public MatchView(Match m, Camera cam, Light light, int me, IEnumerable<Item>[] outfits, int[] cast)
        {
            _m = m; _cam = cam; _light = light; _me = me; _root = new GameObject("Match").transform;
            _house = new HouseView(_root, Plan = new HousePlan(m.House), Art.PlayerColors); QualitySettings.shadowDistance = 24;
            foreach (var p in m.Players)
            {
                var a = new Actor { Raccoon = new RaccoonView(_root, cast[p.Id], outfits[p.Id], (uint)p.Id + 1) }; a.From = a.To = World(p.Pos); a.Go = a.Raccoon.Root.gameObject; _players.Add(a);
                a.Ring = RaccoonView.Ring(_root, Art.PlayerColors[p.Id], p.Id == me ? 0.66f : 0.52f).transform;
                RaccoonView.Ring(_root, Art.PlayerColors[p.Id], 1.3f).transform.localPosition = World(p.Can) + Vector3.up * 0.02f;
            }
            _fx = new Effects(_root); _human = new Actor(); _man = new HumanView(_root, World(m.House.Bed)); _human.From = _human.To = World(m.Human.Pos);
            if (m.Dog != null) { _dog = new Actor(); _hound = new DogView(_root); _dog.From = _dog.To = World(m.Dog.Pos); }
            _dark = m.Twist == Twist.PowerCut; _light.intensity = _dark ? 0.08f : 0.62f; HouseView.Lamps(_dark ? 0.06f : 1);
            RenderSettings.ambientLight = _dark ? new Color(0.09f, 0.10f, 0.20f) : new Color(0.27f, 0.31f, 0.50f);
            if (_dark)
            {
                _torch = new GameObject("Torch").AddComponent<Light>(); _torch.transform.SetParent(_root, false);
                _torch.type = LightType.Point; _torch.range = m.Rules.DarkSight; _torch.intensity = 2.6f; _torch.color = new Color(1f, 0.86f, 0.62f);
            }
            _sound = new MatchSound(m, Plan, me, cast); _camPos = CameraGoal();
        }

        /// <summary>Above a raccoon and what it carries, for its name and bubble.</summary>
        public Vector3 Head(int i) => _players[i].Raccoon.Root.position + Vector3.up * _players[i].Height;

        /// <summary>The body goes along with an emote as far as the match allows.</summary>
        public void Emote(int i, int what)
        {
            var e = Game.Emote.All[what]; var a = _players[i]; a.Move = e.Move; a.Mood = e.Move == Move.Hop ? 0 : 1.7f; if (e.Move == Move.Hop) a.Raccoon.Rig.Hop(); Vector3 at = Head(i);
            if (e.Move == Move.Sulk) _fx.Burst("drop", Tear, at, 9, 0.17f, 1.8f); else _fx.Burst(e.Move == Move.Dance ? "star" : "note", null, at, 5, 0.22f, 1.8f);
        }
        static readonly Color32 Tear = new Color32(96, 176, 255, 255);

        /// <summary>Call after each rules tick.</summary>
        public void OnTick()
        {
            foreach (var p in _m.Players) Advance(_players[p.Id], World(p.Pos));
            Advance(_human, World(_m.Human.Pos));
            if (_dog != null) Advance(_dog, World(_m.Dog.Pos));
            foreach (var e in _m.Events)
            {
                _sound.Hear(e);
                // A knock sends hats and capes flying for a moment.
                int hurt = e.Kind == EventKind.Tackled || e.Kind == EventKind.Hit ? e.Other : e.Kind == EventKind.TrapSprung || e.Kind == EventKind.DogBit ? e.Player : -1;
                if (hurt >= 0) _players[hurt].Raccoon.Kick(new Vector3(Random.Range(-2f, 2f), 4, Random.Range(-2f, 2f)));
                Vector3 at = World(e.Pos) + Vector3.up * 0.5f; bool mine = e.Player == _me || e.Other == _me;
                switch (e.Kind)
                {
                    case EventKind.Thrown: _players[e.Player].Raccoon.Rig.Throw(); break;
                    case EventKind.Grabbed: _players[e.Player].Raccoon.Rig.Grab(); _fx.Burst("spark", null, at, 4, 0.13f, 1.8f); break;
                    case EventKind.GadgetTaken: _players[e.Player].Raccoon.Rig.Grab(); _fx.Burst("spark", null, at, 7, 0.16f, 2.4f); break;
                    case EventKind.Banked: _players[e.Player].Raccoon.Rig.Hop(); _fx.Burst("coin", null, at, 10, 0.24f, 2.6f); _fx.Burst("spark", null, at, 6, 0.16f); break;
                    case EventKind.Dashed: _fx.Dust(Dusty, World(e.Pos) + Vector3.up * 0.15f, 6, 0.34f, 2.2f); break;
                    case EventKind.Tackled: case EventKind.Hit: _fx.Burst("star", null, at, 8, 0.30f); _fx.Dust(Dusty, at, 6, 0.55f, 2.6f); if (mine) Bump(0.35f); break;
                    case EventKind.TrapSprung: _fx.Burst("star", null, at, 9, 0.28f); _fx.Dust(Dusty, at, 4, 0.4f); if (mine) Bump(0.35f); break;
                    case EventKind.TrapPlaced: _fx.Dust(Dusty, World(e.Pos) + Vector3.up * 0.1f, 4, 0.26f); break;
                    case EventKind.Splatted: _fx.Burst("drop", Tomato, at, 16, 0.24f); _fx.Dust(Tomato, at, 4, 0.5f); if (mine) Bump(0.3f); break;
                    case EventKind.SockBurst: _fx.Dust(Smell, at, 12, 0.7f, 3.4f); break;
                    case EventKind.DogBit: _fx.Burst("star", null, at, 10, 0.32f); if (mine) Bump(0.5f); break;
                    case EventKind.DogBarked: _fx.Rise("shout", at + Vector3.up * 0.9f, 0.7f, 0.8f, 0); break;
                    case EventKind.HumanTripped: case EventKind.DogTripped: _fx.Burst("star", null, at, 10, 0.34f); _fx.Dust(Dusty, at, 8, 0.7f, 2.8f); break;
                    case EventKind.Caught: _fx.Burst("star", null, at, 12, 0.36f); _fx.Dust(Dusty, at, 8, 0.7f, 2.4f); if (mine) Bump(0.6f); break;
                    case EventKind.HumanWoke: Bump(0.6f); break;
                    case EventKind.GoldenAppeared: _fx.Burst("star", null, at, 18, 0.34f, 4.6f); _fx.Burst("coin", null, at, 8, 0.24f); break;
                    case EventKind.Squeaked: _fx.Burst("note", null, at, 8, 0.34f, 2.4f); break;
                }
            }
        }
        static readonly Color32 Dusty = new Color32(226, 221, 236, 255), Tomato = new Color32(232, 50, 42, 255), Smell = new Color32(160, 200, 70, 255);

        // Being carried home by the human is a jump, not a slide.
        static void Advance(Actor a, Vector3 to) { a.From = Vector3.Distance(a.To, to) > 2f ? to : a.To; a.To = to; }

        void Bump(float s) => _shake = Mathf.Max(_shake, s);

        /// <summary>Call every frame; blend is how far we are between two ticks, 0 to 1.</summary>
        public void Draw(float blend, float dt, bool running = true)
        {
            foreach (var p in _m.Players) DrawRaccoon(p, _players[p.Id], blend, dt);
            Vector3 Move(Actor a) => (a.To - a.From) * Rules.TickRate; var h = _m.Human;
            _man.Draw(h.Awake, h.Trip > 0, h.Target >= 0, On(Vector3.Lerp(_human.From, _human.To, blend)), Move(_human), dt, _fx); if (_dog != null) _hound.Draw(_m.Dog.Target >= 0, _m.Dog.Trip > 0, On(Vector3.Lerp(_dog.From, _dog.To, blend)), Move(_dog), dt);
            if (_torch != null) _torch.transform.localPosition = Vector3.Lerp(_players[_me].From, _players[_me].To, blend) + Vector3.up * 3f;

            _seen.Clear();
            foreach (var l in _m.Loot)
            {
                var g = Thing(l); if (g == null) g = _things[l] = Big(Art.Loot(_root, l.Kind));
                g.transform.localPosition = On(World(l.Pos)) + Vector3.up * (0.06f + 0.06f * Mathf.Sin(Time.time * 3 + l.Id));
                g.transform.localRotation = Quaternion.Euler(0, Time.time * (l.Kind == LootKind.Golden ? 120 : 35), 0);
            }
            foreach (var u in _m.Pickups)
            {
                if (u.Respawn > 0) continue;
                if (_pickupKind.TryGetValue(u, out var was) && was != u.Kind && _things.TryGetValue(u, out var old)) { Object.Destroy(old); _things.Remove(u); }
                _pickupKind[u] = u.Kind;
                var g = Thing(u); if (g == null) g = _things[u] = Big(Art.Gadget(_root, u.Kind));
                g.transform.localPosition = On(World(u.Pos)) + Vector3.up * (0.65f + 0.12f * Mathf.Sin(Time.time * 4)); g.transform.localRotation = Quaternion.Euler(0, Time.time * 90, 0);
            }
            foreach (var t in _m.Traps)
            {
                bool fake = t.Kind == Gadget.FakeLoot;
                var g = Thing(t); if (g == null) g = _things[t] = Big(fake ? Art.Loot(_root, t.Look) : Art.Gadget(_root, t.Kind));
                g.transform.localPosition = On(World(t.Pos)) + Vector3.up * 0.015f;
                // Real loot turns slowly; fake loot rocks. Sharp eyes can tell. Your own is easy to recognise.
                if (fake) g.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 7) * (t.Owner == _me ? 25 : 6));
            }
            foreach (var c in _m.Clouds)
            {
                var g = Thing(c); if (g == null) g = _things[c] = Art.Cloud(_root, _m.Rules.CloudRadius);
                g.transform.localPosition = World(c.Pos); g.transform.localScale = Vector3.one * (Mathf.Min(1, c.Left * 2) * (1 + 0.05f * Mathf.Sin(Time.time * 5)));
                g.transform.localRotation = Quaternion.Euler(0, Time.time * 40, 0);
            }
            foreach (var s in _m.Projectiles)
            {
                var g = Thing(s); if (g == null) g = _things[s] = Big(s.LootKind >= 0 ? Art.Loot(_root, s.LootKind) : Art.Gadget(_root, s.Kind));
                g.transform.localPosition = World(s.Pos + s.Dir * (_m.Rules.ThrowSpeed * Rules.Dt * (blend - 1))) + Vector3.up * 0.7f;
                g.transform.Rotate(0, 720 * dt, 0);
            }
            _gone.Clear();
            foreach (var kv in _things) if (!_seen.Contains(kv.Key)) _gone.Add(kv.Key);
            foreach (var k in _gone) { Object.Destroy(_things[k]); _things.Remove(k); }

            _fx.Step(dt); (Vector3, float) Moving(Actor a) => (Vector3.Lerp(a.From, a.To, blend), Vector3.Distance(a.From, a.To) * Rules.TickRate);
            _sound.Step(i => Moving(_players[i]), Moving(_human), _dog != null ? Moving(_dog) : (Vector3.zero, -1), running, dt);

            Vector3 step = _players[_me].To - _players[_me].From; _lead = Vector3.Lerp(_lead, step.magnitude > 0.05f ? step.normalized * 1.3f : Vector3.zero, 1 - Mathf.Exp(-2.5f * dt));
            _camPos = Watch != null ? Watch.Value + new Vector3(0, 7.7f, -5.5f) * Away : Vector3.Lerp(_camPos, CameraGoal(), 1 - Mathf.Exp(-7 * dt)); _shake = Mathf.Max(0, _shake - dt);
            _cam.transform.position = _camPos + Random.insideUnitSphere * (_shake * 0.35f); _cam.transform.rotation = Quaternion.Euler(Pitch, 0, 0);
            Color mood = _m.Human.Awake ? new Color(1f, 0.62f, 0.52f) : new Color(0.72f, 0.82f, 1f);
            _light.color = Color.Lerp(_light.color, mood, 4 * dt);
        }

        Vector3 On(Vector3 p) { p.y += _house.Ground(p); return p; }
        GameObject Thing(object key) { _seen.Add(key); return _things.TryGetValue(key, out var g) ? g : null; }
        static GameObject Big(GameObject g) { g.transform.localScale *= 1.3f; return g; }
        // Close enough to see your raccoon's face, looking a little ahead of where it runs.
        Vector3 CameraGoal() => _players[_me].To + _lead + new Vector3(0, 7.7f, -5.5f);

        void DrawRaccoon(Raccoon p, Actor a, float blend, float dt)
        {
            Vector3 at = On(Vector3.Lerp(a.From, a.To, blend)); var h = _m.Human;
            if (Vector3.Distance(a.From, a.To) * Rules.TickRate > 4.2f && (_dust[p.Id] -= dt) <= 0) { _dust[p.Id] = 0.16f; _fx.Dust(Dusty, at + Vector3.up * 0.08f, 1, 0.20f, 0.5f); }
            var s = new RaccoonState
            {
                Speed = Vector3.Distance(a.From, a.To) * Rules.TickRate, Load = p.Carried.Count, StunLeft = p.Stun, Dashing = p.DashLeft > 0, Stuck = p.Stuck > 0, Splatted = p.Splat > 0,
                Scared = h.Awake && h.Trip <= 0 && (h.Target == p.Id || Vec2.Distance(h.Pos, p.Pos) < 4)
            };
            // Dance or sulk only while standing with empty paws, and give up as soon as something happens.
            if ((a.Mood -= dt) > 0) { if (s.Speed > 0.6f || s.Load > 0 || p.Stun > 0 || p.Stuck > 0) a.Mood = 0; else if (a.Move == Move.Dance) s.Winner = true; else s.Loser = true; }
            a.Raccoon.Pose(s, at, World(p.Facing), dt); a.Height = Mathf.Lerp(a.Height, Mathf.Max(a.Raccoon.Top.y - at.y, a.Tower), 1 - Mathf.Exp(-9 * dt)); a.Ring.localPosition = at + Vector3.up * 0.035f;
            a.Raccoon.Show(!(p.Protected > 0 && p.Stun <= 0 && Mathf.Repeat(Time.time, 0.2f) < 0.08f));
            if (a.StackCount == p.Carried.Count) return;
            // The loot tower shows everyone who is worth robbing.
            if (a.Stack != null) Object.Destroy(a.Stack);
            a.StackCount = p.Carried.Count; a.Stack = new GameObject("Stack"); a.Stack.transform.SetParent(a.Raccoon.Paws, false); float top = -0.05f;
            for (int i = 0; i < p.Carried.Count; i++)
            {
                var g = Art.Loot(a.Stack.transform, p.Carried[i]); g.transform.localScale = Vector3.one * 0.75f;
                g.transform.localPosition = new Vector3(0.03f * (i % 2 * 2 - 1), top, 0); top += Art.LootHeight[p.Carried[i]] * 0.66f; g.transform.localRotation = Quaternion.Euler(0, i * 37, 0);
            }
            a.Tower = p.Carried.Count == 0 ? 0 : 0.95f + top * RaccoonView.Size;
        }

        /// <summary>Where the human is on the screen, 0 to 1 each way from the bottom left. Below or behind the camera counts as off screen.</summary>
        public Vector2 HumanOnScreen()
        {
            Vector3 v = _cam.WorldToViewportPoint(_human.To + Vector3.up); return v.z < 0 ? new Vector2(1 - v.x, -1) : new Vector2(v.x, v.y);
        }

        public void Dispose() { foreach (var a in _players) a.Raccoon.Dispose(); _house.Dispose(); Object.Destroy(_root.gameObject); }
    }
}

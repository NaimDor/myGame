using System.Collections.Generic;
using RaccoonRush.Core;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>Draws a Match. It only reads the state, so the same view works for bots, replays and online play.</summary>
    public sealed class MatchView
    {
        sealed class Actor { public GameObject Go; public Vector3 From, To; public RaccoonView Raccoon; public Transform Ring; public GameObject Stack; public int StackCount = -1; }
        sealed class Puff { public GameObject Go; public Vector3 Vel; public float Life; }

        readonly Match _m; readonly Transform _root; readonly Camera _cam; readonly int _me;
        readonly List<Actor> _players = new List<Actor>(); readonly Actor _human, _dog;
        readonly Dictionary<object, GameObject> _things = new Dictionary<object, GameObject>();
        readonly Dictionary<Pickup, Gadget> _pickupKind = new Dictionary<Pickup, Gadget>();
        readonly HashSet<object> _seen = new HashSet<object>(); readonly List<object> _gone = new List<object>();
        readonly List<Puff> _puffs = new List<Puff>();
        readonly Light _light, _torch; readonly bool _dark; float _shake; Vector3 _camPos;

        public static Vector3 World(Vec2 p) => new Vector3(p.X, 0, -p.Y);

        public MatchView(Match m, Camera cam, Light light, int me, IEnumerable<Item>[] outfits, int[] cast)
        {
            _m = m; _cam = cam; _light = light; _me = me; _root = new GameObject("Match").transform;
            BuildHouse(m.House);
            foreach (var p in m.Players)
            {
                var a = new Actor { Raccoon = new RaccoonView(_root, cast[p.Id], outfits[p.Id], (uint)p.Id + 1) }; a.From = a.To = World(p.Pos); a.Go = a.Raccoon.Root.gameObject; _players.Add(a);
                a.Ring = RaccoonView.Ring(_root, Art.PlayerColors[p.Id], p.Id == me ? 0.66f : 0.52f).transform;
                Art.Part(PrimitiveType.Cylinder, _root, World(p.Can) + Vector3.up * 0.45f, new Vector3(0.9f, 0.45f, 0.9f), Art.PlayerColors[p.Id]);
                Art.Part(PrimitiveType.Cylinder, _root, World(p.Can) + Vector3.up * 0.015f, new Vector3(2.6f, 0.01f, 2.6f), Color.Lerp(Art.PlayerColors[p.Id], Color.black, 0.45f));
            }
            _human = new Actor { Go = Art.Human(_root) }; _human.From = _human.To = World(m.Human.Pos);
            if (m.Dog != null) { _dog = new Actor { Go = Art.Dog(_root) }; _dog.From = _dog.To = World(m.Dog.Pos); }
            _dark = m.Twist == Twist.PowerCut; _light.intensity = _dark ? 0.08f : 1.05f;
            RenderSettings.ambientLight = _dark ? new Color(0.09f, 0.10f, 0.20f) : new Color(0.42f, 0.44f, 0.58f);
            if (_dark)
            {
                _torch = new GameObject("Torch").AddComponent<Light>(); _torch.transform.SetParent(_root, false);
                _torch.type = LightType.Point; _torch.range = m.Rules.DarkSight; _torch.intensity = 2.6f; _torch.color = new Color(1f, 0.86f, 0.62f);
            }
            _camPos = CameraGoal();
        }

        void BuildHouse(House h)
        {
            var floor = Art.Part(PrimitiveType.Cube, _root, new Vector3(h.Width / 2f, -0.1f, -h.Height / 2f), new Vector3(h.Width, 0.2f, h.Height), new Color(0.24f, 0.42f, 0.30f));
            floor.name = "Garden";
            Art.Part(PrimitiveType.Cube, _root, new Vector3(h.Width / 2f, -0.09f, -h.Height / 2f), new Vector3(h.Width - 8, 0.2f, h.Height - 8), new Color(0.62f, 0.45f, 0.34f));
            Art.Part(PrimitiveType.Cube, _root, World(h.Bed) + Vector3.up * 0.12f, new Vector3(1.8f, 0.24f, 0.9f), new Color(0.75f, 0.80f, 0.95f));
            // Join neighbouring wall tiles into one block to keep the object count low.
            for (int y = 0; y < h.Height; y++)
                for (int x = 0; x < h.Width; x++)
                {
                    if (!h.Solid(x, y)) continue;
                    int end = x; while (end < h.Width && h.Solid(end, y)) end++;
                    bool fence = y == 0 || y == h.Height - 1 || x == 0 || end == h.Width;
                    float tall = fence ? 0.6f : 1.05f;
                    Art.Part(PrimitiveType.Cube, _root, new Vector3((x + end) / 2f, tall / 2, -y - 0.5f), new Vector3(end - x, tall, 1),
                        fence ? new Color(0.45f, 0.32f, 0.24f) : new Color(0.86f, 0.78f, 0.68f));
                    x = end;
                }
        }

        /// <summary>Call after each rules tick.</summary>
        public void OnTick()
        {
            foreach (var p in _m.Players) Advance(_players[p.Id], World(p.Pos));
            Advance(_human, World(_m.Human.Pos));
            if (_dog != null) Advance(_dog, World(_m.Dog.Pos));
            foreach (var e in _m.Events)
            {
                // A knock sends hats and capes flying for a moment.
                int hurt = e.Kind == EventKind.Tackled || e.Kind == EventKind.Hit ? e.Other : e.Kind == EventKind.TrapSprung || e.Kind == EventKind.DogBit ? e.Player : -1;
                if (hurt >= 0) _players[hurt].Raccoon.Kick(new Vector3(Random.Range(-2f, 2f), 4, Random.Range(-2f, 2f)));
                Vector3 at = World(e.Pos) + Vector3.up * 0.5f; bool mine = e.Player == _me || e.Other == _me;
                switch (e.Kind)
                {
                    case EventKind.Thrown: _players[e.Player].Raccoon.Rig.Throw(); break;
                    case EventKind.Grabbed: case EventKind.GadgetTaken: _players[e.Player].Raccoon.Rig.Grab(); break;
                    case EventKind.Banked: _players[e.Player].Raccoon.Rig.Hop(); Burst(at, new Color(1f, 0.85f, 0.2f), 12); break;
                    case EventKind.Tackled: case EventKind.Hit: Burst(at, Color.white, 10); if (mine) Bump(0.35f); break;
                    case EventKind.TrapSprung: Burst(at, new Color(1f, 0.6f, 0.2f), 12); if (mine) Bump(0.35f); break;
                    case EventKind.Splatted: Burst(at, new Color(0.95f, 0.2f, 0.15f), 14); if (mine) Bump(0.3f); break;
                    case EventKind.SockBurst: Burst(at, new Color(0.66f, 0.82f, 0.3f), 14); break;
                    case EventKind.DogBit: Burst(at, Color.white, 14); if (mine) Bump(0.5f); break;
                    case EventKind.Caught: Burst(at, Color.red, 16); if (mine) Bump(0.6f); break;
                    case EventKind.HumanWoke: Bump(0.6f); break;
                    case EventKind.GoldenAppeared: Burst(at, new Color(1f, 0.8f, 0.1f), 24); break;
                    case EventKind.Squeaked: Burst(at, new Color(1f, 0.35f, 0.75f), 10); break;
                }
            }
        }

        // Being carried home by the human is a jump, not a slide.
        static void Advance(Actor a, Vector3 to) { a.From = Vector3.Distance(a.To, to) > 2f ? to : a.To; a.To = to; }

        void Bump(float s)
        {
            _shake = Mathf.Max(_shake, s);
#if UNITY_IOS || UNITY_ANDROID
            Handheld.Vibrate();
#endif
        }

        /// <summary>Call every frame; blend is how far we are between two ticks, 0 to 1.</summary>
        public void Draw(float blend, float dt)
        {
            foreach (var p in _m.Players) DrawRaccoon(p, _players[p.Id], blend, dt);
            DrawHuman(blend, dt); if (_dog != null) DrawDog(blend, dt);
            if (_torch != null) _torch.transform.localPosition = Vector3.Lerp(_players[_me].From, _players[_me].To, blend) + Vector3.up * 3f;

            _seen.Clear();
            foreach (var l in _m.Loot)
            {
                var g = Thing(l); if (g == null) g = _things[l] = Art.Loot(_root, l.Kind);
                g.transform.localPosition = World(l.Pos) + Vector3.up * (0.06f + 0.06f * Mathf.Sin(Time.time * 3 + l.Id));
                g.transform.localRotation = Quaternion.Euler(0, Time.time * (l.Kind == LootKind.Golden ? 120 : 35), 0);
            }
            foreach (var u in _m.Pickups)
            {
                if (u.Respawn > 0) continue;
                if (_pickupKind.TryGetValue(u, out var was) && was != u.Kind && _things.TryGetValue(u, out var old)) { Object.Destroy(old); _things.Remove(u); }
                _pickupKind[u] = u.Kind;
                var g = Thing(u); if (g == null) g = _things[u] = Art.Gadget(_root, u.Kind);
                g.transform.localPosition = World(u.Pos) + Vector3.up * (0.65f + 0.12f * Mathf.Sin(Time.time * 4)); g.transform.localRotation = Quaternion.Euler(0, Time.time * 90, 0);
            }
            foreach (var t in _m.Traps)
            {
                bool fake = t.Kind == Gadget.FakeLoot;
                var g = Thing(t); if (g == null) g = _things[t] = fake ? Art.Loot(_root, t.Look) : Art.Gadget(_root, t.Kind);
                g.transform.localPosition = World(t.Pos) + Vector3.up * 0.08f;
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
                var g = Thing(s); if (g == null) g = _things[s] = s.LootKind >= 0 ? Art.Loot(_root, s.LootKind) : Art.Gadget(_root, s.Kind);
                g.transform.localPosition = World(s.Pos + s.Dir * (_m.Rules.ThrowSpeed * Rules.Dt * (blend - 1))) + Vector3.up * 0.7f;
                g.transform.Rotate(0, 720 * dt, 0);
            }
            _gone.Clear();
            foreach (var kv in _things) if (!_seen.Contains(kv.Key)) _gone.Add(kv.Key);
            foreach (var k in _gone) { Object.Destroy(_things[k]); _things.Remove(k); }

            for (int i = _puffs.Count - 1; i >= 0; i--)
            {
                var f = _puffs[i]; f.Life -= dt; f.Vel += Vector3.down * (9 * dt);
                if (f.Life <= 0) { Object.Destroy(f.Go); _puffs.RemoveAt(i); continue; }
                f.Go.transform.localPosition += f.Vel * dt; f.Go.transform.localScale = Vector3.one * (0.22f * f.Life / 0.6f);
            }

            _camPos = Vector3.Lerp(_camPos, CameraGoal(), 1 - Mathf.Exp(-7 * dt)); _shake = Mathf.Max(0, _shake - dt);
            _cam.transform.position = _camPos + Random.insideUnitSphere * (_shake * 0.35f); _cam.transform.rotation = Quaternion.Euler(_m.Over ? 38 : 58, 0, 0);
            Color mood = _m.Human.Awake ? new Color(1f, 0.62f, 0.52f) : new Color(0.80f, 0.86f, 1f);
            _light.color = Color.Lerp(_light.color, mood, 4 * dt);
        }

        GameObject Thing(object key) { _seen.Add(key); return _things.TryGetValue(key, out var g) ? g : null; }
        // The winner gets the last shot.
        Vector3 CameraGoal() => _m.Over ? _players[_m.Ranking()[0]].To + new Vector3(1.35f, 4.2f, -4.3f) : _players[_me].To + new Vector3(0, 11.2f, -6.8f);

        void DrawRaccoon(Raccoon p, Actor a, float blend, float dt)
        {
            Vector3 at = Vector3.Lerp(a.From, a.To, blend); var h = _m.Human; int[] rank = _m.Over ? _m.Ranking() : null;
            var s = new RaccoonState
            {
                Speed = _m.Over ? 0 : Vector3.Distance(a.From, a.To) * Rules.TickRate, Load = _m.Over ? 0 : p.Carried.Count, StunLeft = _m.Over ? 0 : p.Stun, Dashing = p.DashLeft > 0, Stuck = p.Stuck > 0, Splatted = p.Splat > 0,
                Scared = h.Awake && h.Trip <= 0 && (h.Target == p.Id || Vec2.Distance(h.Pos, p.Pos) < 4), Winner = rank != null && rank[0] == p.Id, Loser = rank != null && rank[0] != p.Id
            };
            a.Raccoon.Pose(s, at, _m.Over ? Vector3.back : World(p.Facing), dt); a.Ring.localPosition = at + Vector3.up * 0.02f;
            a.Raccoon.Show(!(p.Protected > 0 && p.Stun <= 0 && Mathf.Repeat(Time.time, 0.2f) < 0.08f));
            if (a.StackCount == p.Carried.Count) return;
            // The loot tower shows everyone who is worth robbing.
            if (a.Stack != null) Object.Destroy(a.Stack);
            a.StackCount = p.Carried.Count; a.Stack = new GameObject("Stack"); a.Stack.transform.SetParent(a.Raccoon.Paws, false);
            for (int i = 0; i < p.Carried.Count; i++)
            {
                var g = Art.Loot(a.Stack.transform, p.Carried[i]); g.transform.localScale = Vector3.one * 0.72f;
                g.transform.localPosition = new Vector3(0.03f * (i % 2 * 2 - 1), i * 0.27f - 0.05f, 0); g.transform.localRotation = Quaternion.Euler(0, i * 37, 0);
            }
        }

        void DrawHuman(float blend, float dt)
        {
            var h = _m.Human; Transform t = _human.Go.transform; Vector3 dir = _human.To - _human.From;
            t.localPosition = Vector3.Lerp(_human.From, _human.To, blend);
            if (!h.Awake || h.Trip > 0)
            {
                t.localRotation = Quaternion.Euler(-90, h.Awake ? Time.time * 200 : 90, 0); t.localPosition += Vector3.up * 0.45f; return;
            }
            if (dir.sqrMagnitude > 1e-5f) t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.LookRotation(dir), 1 - Mathf.Exp(-10 * dt));
            t.localPosition += Vector3.up * (Mathf.Abs(Mathf.Sin(Time.time * 9)) * 0.14f);
        }

        void DrawDog(float blend, float dt)
        {
            Transform t = _dog.Go.transform; Vector3 dir = _dog.To - _dog.From; bool down = _m.Dog.Trip > 0;
            t.localPosition = Vector3.Lerp(_dog.From, _dog.To, blend) + Vector3.up * (down ? 0.2f : Mathf.Abs(Mathf.Sin(Time.time * (_m.Dog.Target >= 0 ? 16 : 7))) * 0.12f);
            if (down) t.localRotation = Quaternion.Euler(0, Time.time * 200, 90);
            else if (dir.sqrMagnitude > 1e-5f) t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.LookRotation(dir), 1 - Mathf.Exp(-10 * dt));
        }

        void Burst(Vector3 at, Color c, int n)
        {
            for (int i = 0; i < n && _puffs.Count < 80; i++)
            {
                Vector3 v = Random.insideUnitSphere * 4; v.y = Mathf.Abs(v.y) + 2;
                _puffs.Add(new Puff { Go = Art.Part(PrimitiveType.Cube, _root, at, Vector3.one * 0.2f, c), Vel = v, Life = Random.Range(0.35f, 0.6f) });
            }
        }

        public void Dispose() { foreach (var a in _players) a.Raccoon.Dispose(); Object.Destroy(_root.gameObject); }
    }
}

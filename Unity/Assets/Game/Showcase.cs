using System.Collections.Generic;
using System.Linq;
using RaccoonRush.Core;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>
    /// The lamp-lit room behind the menus. Your raccoon alone, wearing what you picked; everyone in the room side by side; or all four on the podium.
    /// They stand on the left; the buttons go on the right.
    /// </summary>
    public sealed class Showcase
    {
        sealed class Actor { public int Seat; public RaccoonView View; public Vector3 At; public float Yaw, Next, Party, Sad; public bool Winner, Loser; }

        const float Wall = 3.2f, Wide = 24, Deep = 12;   // the wall's distance from the raccoon, and the size of the lit floor
        static readonly Vector3 Stage = new Vector3(0, 0, -300), Lamp = new Vector3(0.62f, 1.45f, Wall - 1.05f);
        static readonly float[] Steps = { 0.52f, 0.34f, 0.18f, 0 }, Spots = { -0.48f, -1.50f, 0.54f, 1.50f }; static readonly string[] Medals = { "ffc93c", "c9d2e6", "d98a4e" };
        readonly Transform _root; readonly Texture2D _lit; readonly List<Actor> _all = new List<Actor>(); readonly List<GameObject> _drums = new List<GameObject>(); Confetti _confetti; float _far = 4.1f, _wantFar = 4.1f; Camera _cam;

        public Showcase()
        {
            _root = new GameObject("Showcase").transform; _root.localPosition = Stage; Art.Make(_root, "stage").transform.localPosition = new Vector3(0, 0, Wall);
            var up = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }; float x = Wide / 2, z = Deep / 2;
            Art.Make(_root, new Mesh { name = "Floor", vertices = new[] { new Vector3(-x, 0, -z), new Vector3(-x, 0, z), new Vector3(x, 0, z), new Vector3(x, 0, -z) }, normals = up, triangles = new[] { 0, 1, 2, 0, 2, 3 } }, HouseView.FloorOf(Core.Room.Living), false);
            var glow = Art.Make(_root, new Mesh { name = "Halo", vertices = new[] { new Vector3(-1, -1), new Vector3(-1, 1), new Vector3(1, 1), new Vector3(1, -1) }, uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }, colors = new[] { Warm, Warm, Warm, Warm }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }, new Material(Resources.Load<Shader>("Glow")), false).transform;
            glow.localPosition = Lamp + new Vector3(0, 0, -0.5f); glow.localScale = Vector3.one * 1.9f;
            // The lamp's light on the room, in the same form as a match's.
            const int w = 48, h = 24; _lit = new Texture2D(w, h, TextureFormat.RGBAHalf, false, true) { wrapMode = TextureWrapMode.Clamp }; Color lamp = Warm.linear;
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++)
            {
                float dx = (i + 0.5f) / w * Wide - x - Lamp.x, dz = z - (j + 0.5f) / h * Deep - Lamp.z, power = 1.15f / (1 + (dx * dx + dz * dz) / 2.6f); _lit.SetPixel(i, j, new Color(lamp.r * power, lamp.g * power, lamp.b * power, 1));
            }
            _lit.Apply();
        }
        static readonly Color Warm = Art.Hex("ffb45e");

        void Clear() { foreach (var a in _all) a.View.Dispose(); _all.Clear(); foreach (var d in _drums) Object.Destroy(d); _drums.Clear(); _confetti?.Dispose(); _confetti = null; }

        Actor Add(int seat, int who, IEnumerable<Item> outfit, Vector3 at, float yaw)
        {
            var a = new Actor { Seat = seat, At = at + Vector3.up * 0.03f, Yaw = yaw, Next = 4, View = new RaccoonView(_root, who, outfit, (uint)(who + 7), 1) }; _all.Add(a); return a;
        }

        /// <summary>Your raccoon alone.</summary>
        public void Dress(int who, IEnumerable<Item> outfit) { Clear(); _wantFar = 4.1f; Add(0, who, outfit, Vector3.zero, 172).View.Rig.Hop(); }

        /// <summary>Everyone who is in the room, in the order of their seats.</summary>
        public void Line(IList<(int Seat, int Who, IEnumerable<Item> Outfit)> crowd)
        {
            var before = new HashSet<int>(_all.Select(a => a.Seat)); Clear(); int n = crowd.Count; _wantFar = n < 2 ? 4.1f : 3.4f + 0.68f * n;
            for (int i = 0; i < n; i++) { float x = (i - (n - 1) / 2f) * 1.06f; var a = Add(crowd[i].Seat, crowd[i].Who, crowd[i].Outfit, new Vector3(x, 0, n > 2 && i % 2 == 1 ? 0.35f : 0), 172 + x * 7); a.Next = 1 + i * 1.7f; if (!before.Contains(a.Seat)) a.View.Rig.Hop(); }
        }

        /// <summary>All four after a match, best first: the winner dances, the last one sulks on the floor.</summary>
        public void Podium(IList<(int Seat, int Who, IEnumerable<Item> Outfit)> best)
        {
            Clear(); _wantFar = 6.9f;
            for (int i = 0; i < best.Count; i++)
            {
                var at = new Vector3(Spots[i], Steps[i], i == 0 ? 0.1f : i == 3 ? -0.35f : 0); var a = Add(best[i].Seat, best[i].Who, best[i].Outfit, at, 172 + Spots[i] * 8); a.Winner = i == 0; a.Loser = i == best.Count - 1; a.Next = 2 + i * 1.3f;
                if (Steps[i] > 0) { var d = Art.Make(_root, Drum(0.50f, Steps[i], Art.Hex(Medals[i]))); d.transform.localPosition = new Vector3(at.x, 0, at.z); _drums.Add(d); }
            }
            _confetti = new Confetti(_root, new Vector3(Spots[0], 0, -0.4f));
        }

        /// <summary>A round step with soft edges: a coloured top and a band around a dark side.</summary>
        static Mesh Drum(float radius, float height, Color top)
        {
            const int n = 48; const float r = 0.045f; Color side = Color.Lerp(top, Art.Hex("1c2148"), 0.62f); var p = new List<(float R, float Y, float Nr, float Ny, Color C)>();
            p.Add((radius, 0, 1, 0, side)); p.Add((radius, height - 0.10f, 1, 0, side)); p.Add((radius + 0.012f, height - 0.10f, 1, 0, top));
            for (int k = 0; k <= 4; k++) { float a = k * Mathf.PI / 8; p.Add((radius + 0.012f - r + r * Mathf.Cos(a), height - r + r * Mathf.Sin(a), Mathf.Cos(a), Mathf.Sin(a), top)); }
            p.Add((0, height, 0, 1, top)); int m = p.Count; var v = new Vector3[n * m]; var nm = new Vector3[n * m]; var c = new Color32[n * m]; var uv = new Vector2[n * m]; var t = new List<int>();
            for (int i = 0; i < n; i++) for (int j = 0; j < m; j++)
            {
                float a = i * Mathf.PI * 2 / n; var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); int q = i * m + j, w = (i + 1) % n * m + j; Color32 paint = p[j].C; paint.a = 175; v[q] = o * p[j].R + Vector3.up * p[j].Y; nm[q] = (o * p[j].Nr + Vector3.up * p[j].Ny).normalized; c[q] = paint; uv[q] = Vector2.one;
                if (j + 1 < m) t.AddRange(new[] { q, q + 1, w, w, q + 1, w + 1 });
            }
            return new Mesh { name = "Drum", vertices = v, normals = nm, colors32 = c, uv = uv, triangles = t.ToArray() };
        }

        public void Show(bool on) { if (_root.gameObject.activeSelf != on) _root.gameObject.SetActive(on); }

        /// <summary>Plays what goes with an emote.</summary>
        public void Emote(int seat, Emote e) { var a = _all.Find(x => x.Seat == seat); if (a == null) return; if (e.Move == Move.Dance) a.Party = 1.83f; else if (e.Move == Move.Sulk) a.Sad = 1.7f; else a.View.Rig.Hop(); }

        /// <summary>Where a raccoon's bubble goes, and where its name goes, in pixels from the top left. False if it isn't here.</summary>
        public bool Find(int seat, out Vector2 head, out Vector2 feet)
        {
            var a = _all.Find(x => x.Seat == seat); head = feet = default; if (a == null || _cam == null) return false;
            head = OnScreen(_cam, a.View.Top + Vector3.up * 0.16f); feet = OnScreen(_cam, Stage + new Vector3(a.At.x, 0, a.At.z - 0.62f)); return true;
        }
        public static Vector2 OnScreen(Camera cam, Vector3 at) { Vector3 p = cam.WorldToScreenPoint(at); return p.z <= 0 ? new Vector2(-9999, -9999) : new Vector2(p.x, Screen.height - p.y); }
        public int Count => _all.Count;

        public void Draw(Camera cam, Light light, float dt)
        {
            _cam = cam; light.intensity = 0.95f; light.color = new Color(1f, 0.95f, 0.88f); RenderSettings.ambientLight = new Color(0.32f, 0.36f, 0.56f);
            HouseView.Light(_lit, new Vector4(-Wide / 2, -Stage.z - Deep / 2, 1 / Wide, 1 / Deep)); HouseView.Lamps(1);
            foreach (var a in _all)
            {
                // Now and then they show off.
                if ((a.Next -= dt) <= 0) { if (!a.Loser && Random.value < 0.5f) { a.Party = 1.83f; a.Next = 9; } else { if (!a.Loser) a.View.Rig.Hop(); a.Next = 6; } }
                a.Party -= dt; a.Sad -= dt; bool sad = a.Sad > 0 || a.Loser && a.Party <= 0;
                a.View.Pose(new RaccoonState { Winner = !sad && (a.Winner || a.Party > 0), Loser = sad, Upright = true }, a.At, Quaternion.Euler(0, a.Yaw, 0) * Vector3.forward, dt);
            }
            _confetti?.Step(dt); _far = Mathf.Lerp(_far, _wantFar, 1 - Mathf.Exp(-6 * dt));
            // Squarer screens see less to the sides, so step back there.
            float wide = cam.aspect, back = _far > 4.2f ? _far * Mathf.Max(1, 1.75f / wide) : _far; cam.transform.position = Stage + new Vector3(0.195f * back * wide, 1.35f, -back); cam.transform.rotation = Quaternion.Euler(6, 0, 0);
        }
    }

    /// <summary>Paper falling on the winner. One mesh, moved every frame.</summary>
    public sealed class Confetti
    {
        const int N = 110; readonly Mesh _mesh; readonly GameObject _go; readonly Vector3 _at; readonly Vector3[] _p = new Vector3[N], _vel = new Vector3[N], _v = new Vector3[N * 8], _n = new Vector3[N * 8]; readonly float[] _turn = new float[N]; float _age;

        public Confetti(Transform parent, Vector3 at)
        {
            _at = at; var c = new Color32[N * 8]; var uv = new Vector2[N * 8]; var t = new int[N * 12]; string[] paints = { "ffd25a", "ff5d73", "3b8df2", "35ad6c", "8757ee", "ff8f2e" };
            for (int i = 0; i < N; i++)
            {
                _p[i] = at + new Vector3(Random.Range(-0.3f, 0.3f), 1.2f, Random.Range(-0.2f, 0.2f)); float a = Random.Range(0, 6.283f), s = Random.Range(0.4f, 2.6f); _vel[i] = new Vector3(Mathf.Cos(a) * s, Random.Range(2.5f, 5.4f), Mathf.Sin(a) * s * 0.5f); _turn[i] = Random.Range(0, 100f);
                Color32 paint = Art.Hex(paints[i % paints.Length]); paint.a = 120; for (int k = 0; k < 8; k++) { c[i * 8 + k] = paint; uv[i * 8 + k] = Vector2.one; }
                int o = i * 12, b = i * 8; foreach (int k in new[] { 0, 1, 2, 0, 2, 3, 4, 6, 5, 4, 7, 6 }) t[o++] = b + k;   // both sides
            }
            _mesh = new Mesh { name = "Confetti", vertices = _v, normals = _n, colors32 = c, uv = uv, triangles = t, bounds = new Bounds(at + Vector3.up * 2, Vector3.one * 12) }; _mesh.MarkDynamic(); _go = Art.Make(parent, _mesh, null, false);
        }

        public void Step(float dt)
        {
            _age += dt;
            for (int i = 0; i < N; i++)
            {
                // Paper is stopped by the air: up fast, down slowly and swaying. It keeps coming for as long as the winner stands there.
                _vel[i] = new Vector3(_vel[i].x * Mathf.Exp(-1.6f * dt), Mathf.Max(_vel[i].y - 7f * dt, -0.75f - 0.35f * (i % 3)), _vel[i].z * Mathf.Exp(-1.6f * dt)); bool down = _p[i].y <= 0.02f; if (!down) { _turn[i] += dt * (4 + i % 5); _p[i] += (_vel[i] + new Vector3(Mathf.Sin(_turn[i] * 0.8f) * 0.35f, 0, 0)) * dt; }
                else if (_age > 3 && i % 2 == 0 && Random.value < dt * 0.35f) { _p[i] = _at + new Vector3(Random.Range(-1.9f, 2.3f), Random.Range(3.2f, 4.2f), Random.Range(-0.5f, 0.7f)); _vel[i] = Vector3.zero; }
                var q = down ? Quaternion.Euler(90, _turn[i] * 50, 0) : Quaternion.Euler(_turn[i] * 57, _turn[i] * 31, i * 40); Vector3 x = q * Vector3.right * 0.042f, y = q * Vector3.up * 0.028f, n = q * Vector3.back; int b = i * 8;
                _v[b] = _v[b + 4] = _p[i] - x - y; _v[b + 1] = _v[b + 5] = _p[i] - x + y; _v[b + 2] = _v[b + 6] = _p[i] + x + y; _v[b + 3] = _v[b + 7] = _p[i] + x - y; for (int k = 0; k < 4; k++) { _n[b + k] = n; _n[b + 4 + k] = -n; }
            }
            _mesh.vertices = _v; _mesh.normals = _n;
        }

        public void Dispose() { Object.Destroy(_go); Object.Destroy(_mesh); }
    }
}

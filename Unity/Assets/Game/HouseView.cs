using System.Collections.Generic;
using RaccoonRush.Core;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>Builds the house a HousePlan describes: floors, walls, furniture and garden, joined into a few large meshes, plus its lamp light.</summary>
    public sealed class HouseView
    {
        const int Block = 8;   // metres per mesh, so what is off screen is skipped
        static HouseKit _kit; static Material _paint, _glow; static readonly Dictionary<Core.Room, Material> Floors = new Dictionary<Core.Room, Material>();
        static readonly int LightId = Shader.PropertyToID("_HouseLight"), RectId = Shader.PropertyToID("_HouseRect"), LampsId = Shader.PropertyToID("_HouseLamps");

        sealed class Bin { public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); public readonly List<Color32> C = new List<Color32>(); public readonly List<Vector2> S = new List<Vector2>(); public readonly List<int> T = new List<int>(); }
        readonly Dictionary<int, Bin> _bins = new Dictionary<int, Bin>(); readonly List<Object> _made = new List<Object>(); readonly Transform _root; readonly Vec2 _bed;

        // Wallpaper and the panel below it.
        static Color32[] Colors(Core.Room r)
        {
            switch (r)
            {
                case Core.Room.Bedroom: return Two("8478c4", "6258a4");
                case Core.Room.Living: return Two("5f76b8", "465a98");
                case Core.Room.Kitchen: return Two("f0c27c", "e9eadf");
                case Core.Room.Bath: return Two("7cc4d2", "eaf3f4");
                case Core.Room.Study: return Two("5a8f7e", "7e5138");
                case Core.Room.Play: return Two("f09c96", "f8e3c2");
                default: return Two("a9b6d8", "8493bf");
            }
        }
        static Color32[] Two(string a, string b) => new Color32[] { Art.Hex(a), Art.Hex(b) };
        static readonly Color32 Top = Art.Hex("2c3152");

        public HouseView(Transform root, HousePlan plan, Color[] players)
        {
            _root = root; var h = plan.House; _bed = h.Bed; if (_kit == null) Load();
            foreach (var p in plan.Pieces) Put(p, plan, p.Player >= 0 ? (Color32)players[p.Player] : new Color32(255, 255, 255, 255));
            for (int y = 1; y < h.Height - 1; y++) for (int x = 1; x < h.Width - 1; x++) if (plan.Wall(x, y)) for (int k = 0; k < 4; k++) Corner(plan, x, y, k % 2 * 2 - 1, k / 2 * 2 - 1);
            Floor(plan); foreach (var b in _bins.Values) Make("House", b, _paint, true); Halos(plan); Shine(plan);
        }

        /// <summary>The floor of a room, for the menu stage.</summary>
        public static Material FloorOf(Core.Room r) { if (_kit == null) Load(); return Floors[r]; }

        static void Load()
        {
            _kit = new HouseKit(Resources.Load<TextAsset>("House/House").bytes); _paint = new Material(Resources.Load<Shader>("House")); _glow = new Material(Resources.Load<Shader>("Glow"));
            foreach (Core.Room r in System.Enum.GetValues(typeof(Core.Room)))
            {
                var t = Resources.Load<Texture2D>("House/floor-" + r.ToString().ToLowerInvariant()); t.wrapMode = TextureWrapMode.Repeat; t.anisoLevel = 4;
                Floors[r] = new Material(Resources.Load<Shader>("Floor")) { mainTexture = t };
            }
        }

        Bin At(float x, float y) { int k = Mathf.FloorToInt(y / Block) * 1000 + Mathf.FloorToInt(x / Block); if (!_bins.TryGetValue(k, out var b)) _bins[k] = b = new Bin(); return b; }

        void Put(Placed p, HousePlan plan, Color32 tint)
        {
            var k = _kit[p.Name]; var b = At(p.X, p.Y); float a = p.Turn * Mathf.PI / 2, c = Mathf.Cos(a), s = Mathf.Sin(a); int start = b.V.Count;
            for (int i = 0; i < k.Vertices.Length; i++)
            {
                Vec3 v = k.Vertices[i] * p.Size, n = k.Normals[i]; b.V.Add(new Vector3(p.X + v.X * c - v.Z * s, v.Y, -p.Y + v.X * s + v.Z * c)); b.N.Add(new Vector3(n.X * c - n.Z * s, n.Y, n.X * s + n.Z * c)); b.S.Add(new Vector2(k.Shade[i], 0));
                byte r = k.Colors[i * 4], g = k.Colors[i * 4 + 1], l = k.Colors[i * 4 + 2]; bool tinted = p.Player >= 0 && r == 255 && g == 255 && l == 255; b.C.Add(new Color32(tinted ? tint.r : r, tinted ? tint.g : g, tinted ? tint.b : l, k.Colors[i * 4 + 3]));
            }
            foreach (ushort t in k.Triangles) b.T.Add(start + t);
        }

        /// <summary>A quarter of a wall tile. Its shape depends on the three neighbours it touches, its colours on the rooms it faces.</summary>
        void Corner(HousePlan plan, int x, int y, int qx, int qy)
        {
            bool a = plan.Wall(x + qx, y), d = plan.Wall(x, y + qy); int up = -qy; string name; int turn;
            if (!a && !d) { name = "wall_outer"; turn = CornerTurn(-qx, -up); } else if (!d) { name = "wall_edge"; turn = up < 0 ? 0 : 2; } else if (!a) { name = "wall_edge"; turn = qx > 0 ? 1 : 3; }
            else if (!plan.Wall(x + qx, y + qy)) { name = "wall_inner"; turn = CornerTurn(-qx, -up); } else { name = "wall_full"; turn = 0; }
            var k = _kit[name]; float c = turn == 0 ? 1 : turn == 2 ? -1 : 0, s = turn == 1 ? 1 : turn == 3 ? -1 : 0; var b = At(x, y); int start = b.V.Count;
            float ox = x + 0.5f + qx * 0.25f, oz = -(y + 0.5f) + up * 0.25f;
            Color32[] side = Colors(a ? plan.At(x + qx, y + qy) : plan.At(x + qx, y)), front = Colors(d ? plan.At(x + qx, y + qy) : plan.At(x, y + qy));
            for (int i = 0; i < k.Vertices.Length; i++)
            {
                Vec3 v = k.Vertices[i], n = k.Normals[i]; float px = v.X - 0.25f, pz = v.Z - 0.25f;
                float nx = n.X * c - n.Z * s, nz = n.X * s + n.Z * c; b.V.Add(new Vector3(ox + px * c - pz * s, v.Y, oz + px * s + pz * c)); b.N.Add(new Vector3(nx, n.Y, nz)); b.S.Add(new Vector2(k.Shade[i], 0));
                byte r = k.Colors[i * 4], g = k.Colors[i * 4 + 1], l = k.Colors[i * 4 + 2]; var set = Mathf.Abs(nx) > Mathf.Abs(nz) ? side : front; var col = new Color32(r, g, l, 255);
                if (r == 255 && g == 0 && l == 255) col = set[0]; else if (r == 0 && g == 255 && l == 255) col = set[1]; else if (r == 0 && g == 0 && l == 255) col = Top;
                col.a = k.Colors[i * 4 + 3]; b.C.Add(col);
            }
            foreach (ushort t in k.Triangles) b.T.Add(start + t);
        }
        // How far to turn a corner so that its inside points to (x, up).
        static int CornerTurn(int x, int up) => x > 0 ? up > 0 ? 0 : 3 : up > 0 ? 1 : 2;

        void Floor(HousePlan plan)
        {
            var h = plan.House; var sets = new Dictionary<Core.Room, Bin>();
            void Quad(Core.Room r, float x0, float y0, float x1, float y1, float up)
            {
                if (!sets.TryGetValue(r, out var b)) sets[r] = b = new Bin(); int s = b.V.Count;
                b.V.Add(new Vector3(x0, up, -y0)); b.V.Add(new Vector3(x1, up, -y0)); b.V.Add(new Vector3(x1, up, -y1)); b.V.Add(new Vector3(x0, up, -y1)); for (int i = 0; i < 4; i++) { b.N.Add(Vector3.up); b.C.Add(Color.white); b.S.Add(Vector2.one); }
                b.T.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 });
            }
            Quad(Core.Room.Garden, -24, -24, h.Width + 24, h.Height + 24, -0.012f);
            for (int y = 1; y < h.Height - 1; y++) for (int x = 1; x < h.Width - 1; x++) { var r = plan.At(x, y); if (r == Core.Room.Garden) continue; int from = x; while (x + 1 < h.Width - 1 && plan.At(x + 1, y) == r) x++; Quad(r, from, y, x + 1, y + 1, 0); }
            // Under the walls too, so rounded corners don't show grass, and a strip of wood where one floor meets another.
            for (int y = 1; y < h.Height - 1; y++) for (int x = 1; x < h.Width - 1; x++)
            {
                if (plan.Wall(x, y))
                    for (int k = 0; k < 4; k++)
                    {
                        int qx = k % 2 * 2 - 1, qy = k / 2 * 2 - 1; var r = !plan.Wall(x + qx, y) ? plan.At(x + qx, y) : !plan.Wall(x, y + qy) ? plan.At(x, y + qy) : plan.At(x + qx, y + qy);
                        if (r != Core.Room.Garden) Quad(r, x + k % 2 * 0.5f, y + k / 2 * 0.5f, x + k % 2 * 0.5f + 0.5f, y + k / 2 * 0.5f + 0.5f, 0);
                    }
                else foreach (bool right in new[] { true, false })
                {
                    int nx = right ? x + 1 : x, ny = right ? y : y + 1; Core.Room a = plan.At(x, y), b = plan.At(nx, ny);
                    if (a != b && !plan.Wall(nx, ny)) Strip(right ? nx - 0.07f : x, right ? y : ny - 0.07f, right ? nx + 0.07f : x + 1, right ? y + 1 : ny + 0.07f);
                }
            }
            foreach (var s in sets) Make("Floor " + s.Key, s.Value, Floors[s.Key], false);
        }

        void Strip(float x0, float y0, float x1, float y1)
        {
            var b = At(x0, y0); int s = b.V.Count; const float up = 0.006f; var wood = new Color32(0x6e, 0x43, 0x2c, 190);
            b.V.Add(new Vector3(x0, up, -y0)); b.V.Add(new Vector3(x1, up, -y0)); b.V.Add(new Vector3(x1, up, -y1)); b.V.Add(new Vector3(x0, up, -y1)); for (int i = 0; i < 4; i++) { b.N.Add(Vector3.up); b.C.Add(wood); b.S.Add(Vector2.one); }
            b.T.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 });
        }

        void Make(string name, Bin b, Material m, bool shadows)
        {
            var mesh = new Mesh { name = name, indexFormat = b.V.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(b.V); mesh.SetNormals(b.N); mesh.SetColors(b.C); mesh.SetUVs(0, b.S); mesh.SetTriangles(b.T, 0); mesh.UploadMeshData(true); _made.Add(mesh);
            var g = new GameObject(name); g.transform.SetParent(_root, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>A soft glow in front of every lamp, facing the match camera, which never turns.</summary>
        void Halos(HousePlan plan)
        {
            var b = new Bin(); Quaternion face = Quaternion.Euler(MatchView.Pitch, 0, 0);
            foreach (var p in plan.Pieces) foreach (var l in _kit[p.Name].Lights)
            {
                float a = p.Turn * Mathf.PI / 2, c = Mathf.Cos(a), s = Mathf.Sin(a), x = l.At.X * p.Size, z = l.At.Z * p.Size, r = 0.55f + 0.45f * l.Power; if (p.Name == "sconce") z += 0.2f;
                Vector3 at = new Vector3(p.X + x * c - z * s, l.At.Y, -p.Y + x * s + z * c) - face * Vector3.forward * 0.45f; int i = b.V.Count; var col = new Color(l.Color.X, l.Color.Y, l.Color.Z).gamma;
                foreach (var k in new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }) { b.V.Add(at + face * new Vector3(k.x * 2 - 1, k.y * 2 - 1, 0) * r); b.N.Add(Vector3.up); b.S.Add(k); b.C.Add(col); }
                b.T.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            Make("Halos", b, _glow, false);
        }

        void Shine(HousePlan plan)
        {
            var l = new HouseLight(plan, _kit); var t = new Texture2D(l.Width, l.Height, TextureFormat.RGBAHalf, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new ushort[l.Cells.Length]; for (int i = 0; i < px.Length; i++) px[i] = Mathf.FloatToHalf(l.Cells[i]);
            t.SetPixelData(px, 0); t.Apply(false, true); _made.Add(t); const float m = HouseLight.Margin; float per = HouseLight.PerMeter;
            Light(t, new Vector4(-m, -m, per / l.Width, per / l.Height));
        }

        /// <summary>Which baked light everything uses from now on: colour in rgb, how open the floor is in alpha. rect is the map corner, then one over the size.</summary>
        public static void Light(Texture t, Vector4 rect) { Shader.SetGlobalTexture(LightId, t); Shader.SetGlobalVector(RectId, rect); }

        /// <summary>0 is dark, 1 is normal.</summary>
        public static void Lamps(float power) => Shader.SetGlobalFloat(LampsId, power);

        /// <summary>How high the ground is: everyone who runs across the bed goes over it.</summary>
        public float Ground(Vector3 at)
        {
            float x = Mathf.Abs(at.x - _bed.X) - 1.0f, z = Mathf.Abs(-at.z - _bed.Y) - 0.55f, d = Mathf.Max(x, z); return 0.32f * Mathf.SmoothStep(1, 0, (d + 0.05f) / 0.45f);
        }

        public void Dispose() { Lamps(0); foreach (var o in _made) Object.Destroy(o); }
    }
}

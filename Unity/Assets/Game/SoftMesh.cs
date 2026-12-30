using RaccoonRush.Core;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>A smooth, round-ended tube along the points of a SoftItem rope: scarves, hat tips, strings, ribbons.</summary>
    public sealed class SoftMesh
    {
        const int Sides = 10, Between = 3, Cap = 3;
        public readonly Mesh Mesh; readonly Vector3[] _v, _n; readonly Vector3[] _at; readonly float[] _r; readonly int _rings, _mid;

        public SoftMesh(SoftItem s, string id)
        {
            _mid = (s.Points.Length - 1) * Between + 1; _rings = _mid + Cap * 2; _at = new Vector3[_mid]; _r = new float[_mid]; int n = _rings * (Sides + 1); _v = new Vector3[n]; _n = new Vector3[n];
            var c = new Color32[n]; var uv = new Vector2[n]; var t = new int[(_rings - 1) * Sides * 6]; Color paint = Art.Hex(s.Color);
            for (int i = 0; i < _rings; i++) { var k = Look(id, Mathf.Clamp01((i - Cap) / (_mid - 1f)), paint); for (int j = 0; j <= Sides; j++) { c[i * (Sides + 1) + j] = k; uv[i * (Sides + 1) + j] = Vector2.one; } }
            for (int i = 0, o = 0; i < _rings - 1; i++) for (int j = 0; j < Sides; j++, o += 6) { int a = i * (Sides + 1) + j, b = a + Sides + 1; t[o] = a; t[o + 1] = a + 1; t[o + 2] = b; t[o + 3] = a + 1; t[o + 4] = b + 1; t[o + 5] = b; }
            Mesh = new Mesh { name = id, vertices = _v, normals = _n, colors32 = c, uv = uv, triangles = t }; Mesh.MarkDynamic();
        }

        // Alpha is shine: 255 is cloth, 150 is polished.
        static Color32 Look(string id, float along, Color c)
        {
            Color32 k = c; k.a = 240; var white = new Color32(246, 240, 232, 240);
            switch (id)
            {
                case "scarf": return along > 0.72f && along < 0.80f || along > 0.88f && along < 0.95f ? white : k;
                case "nightcap": return (int)(along * 7) % 2 == 1 ? new Color32(0x4d, 0x86, 0xc4, 240) : k;
                case "medal": return along > 0.02f && Mathf.Repeat(along * 4, 1) > 0.5f ? white : k;
                case "banana": k.a = 190; return along > 0.90f ? new Color32(0x7a, 0x55, 0x22, 220) : k;
                case "monocle": case "bell": case "chain": k.a = 140; return k;
                case "ribbon": k.a = 185; return k;
                default: return k;
            }
        }

        public void Draw(SoftItem s, float size)
        {
            var p = s.Points; int last = p.Length - 1; Vector3 P(int i) => i < 0 ? V(p[0]) * 2 - V(p[1]) : i > last ? V(p[last]) * 2 - V(p[last - 1]) : V(p[i]);
            for (int i = 0; i < _mid; i++)
            {
                int k = Mathf.Min(i / Between, last - 1); float t = i / (float)Between - k; Vector3 a = P(k - 1), b = P(k), c = P(k + 1), d = P(k + 2);
                _at[i] = 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t) + (3 * b - a - 3 * c + d) * (t * t * t)); _r[i] = Mathf.Lerp(s.Radius[k], s.Radius[k + 1], t) * size;
            }
            Vector3 along = (_at[1] - _at[0]).normalized, side = Vector3.Cross(along, Mathf.Abs(along.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            for (int i = 0; i < _rings; i++)
            {
                int m = Mathf.Clamp(i - Cap, 0, _mid - 1); Vector3 d = _at[Mathf.Min(m + 1, _mid - 1)] - _at[Mathf.Max(m - 1, 0)]; if (d.sqrMagnitude > 1e-10f) along = d.normalized; side = (side - along * Vector3.Dot(side, along)).normalized; Vector3 up = Vector3.Cross(along, side);
                // The first and last rings close the tube with a half ball.
                float bend = i < Cap ? -(Cap - i) / (float)Cap : i >= Cap + _mid ? (i - Cap - _mid + 1) / (float)Cap : 0, r = _r[m] * Mathf.Cos(bend * Mathf.PI / 2), off = _r[m] * Mathf.Sin(bend * Mathf.PI / 2); float slope = bend != 0 ? 0 : (_r[Mathf.Min(m + 1, _mid - 1)] - _r[Mathf.Max(m - 1, 0)]) / Mathf.Max(1e-5f, d.magnitude);
                for (int j = 0; j <= Sides; j++)
                {
                    float a = j * Mathf.PI * 2 / Sides; Vector3 o = side * Mathf.Cos(a) + up * Mathf.Sin(a); int k = i * (Sides + 1) + j; _v[k] = _at[m] + o * r + along * off;
                    _n[k] = bend != 0 ? o * Mathf.Cos(bend * Mathf.PI / 2) + along * Mathf.Sin(bend * Mathf.PI / 2) : (o - along * slope).normalized;
                }
            }
            Mesh.vertices = _v; Mesh.normals = _n; Mesh.RecalculateBounds();
        }

        static Vector3 V(Vec3 v) => new Vector3(v.X, v.Y, v.Z);
    }
}

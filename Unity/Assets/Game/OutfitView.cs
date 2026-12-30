using System.Collections.Generic;
using RaccoonRush.Core;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>Dresses a raccoon: solid parts ride along, soft parts are moved by SoftItem.</summary>
    public sealed class OutfitView
    {
        sealed class Worn { public Item Item; public Transform At; public Vector3 From; public float Scale; public bool Tip; }
        sealed class Soft { public Worn On; public SoftItem Item; public SoftMesh Rope; public Transform End; public Mesh Cloth; public Vector3[] Verts; }
        readonly List<Worn> _worn = new List<Worn>(); readonly List<Soft> _soft = new List<Soft>(); readonly RaccoonView _wearer; readonly Transform _root;

        public OutfitView(RaccoonView wearer, Transform world, IEnumerable<Item> items)
        {
            _wearer = wearer; _root = new GameObject("Outfit").transform; _root.SetParent(world, false); _root.position = Vector3.zero;   // soft parts are in world positions
            foreach (var i in items)
            {
                Catalog.Fit(i, out var from, out float scale, out bool tip); var w = new Worn { Item = i, From = From(from), Scale = scale, Tip = tip, At = new GameObject(i.Id).transform };
                w.At.SetParent(wearer.Body, false); _worn.Add(w); Art.Solid(w.At, i.Id);
                foreach (var s in i.CreatePhysics()) _soft.Add(Build(s, w));
            }
        }

        Soft Build(SoftItem s, Worn on)
        {
            var v = new Soft { Item = s, On = on }; Color c = Art.Hex(s.Color);
            if (s.Columns > 0)
            {
                int rows = s.Points.Length / s.Columns, n = s.Points.Length; v.Verts = new Vector3[n * 2]; var tri = new List<int>();
                for (int y = 1; y < rows; y++) for (int x = 1; x < s.Columns; x++)
                {
                    int d = y * s.Columns + x, a = d - s.Columns - 1, b = a + 1, e = d - 1;
                    tri.AddRange(new[] { a, b, d, a, d, e, n + a, n + d, n + b, n + a, n + e, n + d });   // both sides, each with its own lighting
                }
                var paint = new Color32[n * 2]; var uv = new Vector2[n * 2]; bool gold = on.Item.Id == "goldcape"; Color32 cloth = c, hem = Color.Lerp(c, gold ? new Color(1, 0.96f, 0.75f) : new Color(1, 0.80f, 0.35f), 0.85f); cloth.a = (byte)(gold ? 150 : 225); hem.a = 160;
                for (int k = 0; k < n * 2; k++) { paint[k] = k % n / s.Columns == rows - 1 ? hem : cloth; uv[k] = Vector2.one; }
                v.Cloth = new Mesh { vertices = v.Verts, colors32 = paint, uv = uv, triangles = tri.ToArray() }; v.Cloth.MarkDynamic(); Art.Make(_root, v.Cloth); return v;
            }
            v.Rope = new SoftMesh(s, on.Item.Id); Art.Make(_root, v.Rope.Mesh);
            if (s.EndRadius > 0) { string end = "air_end_" + on.Item.Id; v.End = (Art.Has(end) ? Art.Make(_root, end) : Art.Make(_root, "air_end", (Color32)Art.Hex(s.EndColor))).transform; }
            return v;
        }

        static Vec3 To(Vector3 v) => new Vec3(v.x, v.y, v.z);
        static Vector3 From(Vec3 v) => new Vector3(v.X, v.Y, v.Z);

        /// <summary>Call every frame, after the raccoon has been placed.</summary>
        public void Draw(float dt)
        {
            foreach (var w in _worn)
            {
                _wearer.Rig.Anchor(w.Item.Slot, w.Tip, out var pos, out var rot, out float fit); Quaternion q = RaccoonView.From(rot); float size = w.Scale * fit;
                w.At.localRotation = q; w.At.localScale = Vector3.one * size; w.At.localPosition = From(pos) - q * (w.From * size);
            }
            bool shown = _wearer.Body.gameObject.activeInHierarchy;
            if (_root.gameObject.activeSelf != shown) _root.gameObject.SetActive(shown);
            foreach (var s in _soft)
            {
                Transform a0 = s.On.At; s.Item.Colliders = _wearer.Rig.Body;
                s.Item.Step(new Core.Pose(To(a0.position), To(a0.TransformVector(Vector3.right)), To(a0.TransformVector(Vector3.up)), To(a0.TransformVector(Vector3.forward))), dt); var p = s.Item.Points; float k = a0.lossyScale.y;
                if (s.Cloth != null)
                {
                    for (int i = 0; i < p.Length; i++) s.Verts[i] = s.Verts[i + p.Length] = From(p[i]);
                    s.Cloth.vertices = s.Verts; s.Cloth.RecalculateNormals(); s.Cloth.RecalculateBounds(); continue;
                }
                s.Rope.Draw(s.Item, k);
                if (s.End == null) continue;
                Vector3 last = From(p[p.Length - 1]), up = (From(p[p.Length - 2]) - last).normalized, ahead = Vector3.ProjectOnPlane(a0.forward, up);
                s.End.position = last; s.End.localScale = Vector3.one * (s.Item.EndRadius * k); if (ahead.sqrMagnitude > 1e-6f) s.End.rotation = Quaternion.LookRotation(ahead, up);
            }
        }

        public void Kick(Vector3 velocity) { foreach (var s in _soft) s.Item.Kick(To(velocity)); }
        public void Dispose()
        {
            foreach (var s in _soft) Object.Destroy(s.Cloth != null ? s.Cloth : s.Rope.Mesh);
            Object.Destroy(_root.gameObject);
        }
    }
}

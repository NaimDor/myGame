using System.Collections.Generic;
using RaccoonRush.Core;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>Dresses a raccoon: solid parts ride along, soft parts are moved by SoftItem.</summary>
    public sealed class OutfitView
    {
        sealed class Worn { public Item Item; public Transform At; public Vector3 From; public float Scale; public bool Tip; }
        sealed class Soft { public Worn On; public SoftItem Item; public Transform[] Beads; public Transform End; public Mesh Cloth; public GameObject ClothGo; public Vector3[] Verts; }
        readonly List<Worn> _worn = new List<Worn>(); readonly List<Soft> _soft = new List<Soft>(); readonly RaccoonView _wearer; readonly Transform _root;

        public OutfitView(RaccoonView wearer, Transform world, IEnumerable<Item> items)
        {
            _wearer = wearer; _root = new GameObject("Outfit").transform; _root.SetParent(world, false);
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
                v.Cloth = new Mesh { vertices = v.Verts, triangles = tri.ToArray() }; v.Cloth.MarkDynamic();
                v.ClothGo = new GameObject("Cloth"); v.ClothGo.transform.SetParent(_root, false);
                v.ClothGo.AddComponent<MeshFilter>().sharedMesh = v.Cloth; v.ClothGo.AddComponent<MeshRenderer>().sharedMaterial = Art.Paint(c);
                return v;
            }
            v.Beads = new Transform[s.Points.Length - 1];
            for (int i = 0; i < v.Beads.Length; i++) v.Beads[i] = Art.Part(PrimitiveType.Capsule, _root, Vector3.zero, Vector3.one, c).transform;
            if (s.EndRadius > 0) v.End = Art.Part(PrimitiveType.Sphere, _root, Vector3.zero, Vector3.one, Art.Hex(s.EndColor)).transform;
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
                for (int i = 0; i < s.Beads.Length; i++)
                {
                    Vector3 a = From(p[i]), b = From(p[i + 1]), d = b - a; float r = (s.Item.Radius[i] + s.Item.Radius[i + 1]) * k;   // average radius as a width
                    s.Beads[i].position = (a + b) / 2; s.Beads[i].localScale = new Vector3(r, d.magnitude / 2 + r * 0.25f, r);
                    if (d.sqrMagnitude > 1e-8f) s.Beads[i].rotation = Quaternion.FromToRotation(Vector3.up, d);
                }
                if (s.End != null) { s.End.position = From(p[p.Length - 1]); s.End.localScale = Vector3.one * (s.Item.EndRadius * 2 * k); }
            }
        }

        public void Kick(Vector3 velocity) { foreach (var s in _soft) s.Item.Kick(To(velocity)); }
        public void Dispose()
        {
            foreach (var s in _soft) if (s.Cloth != null) Object.Destroy(s.Cloth);
            Object.Destroy(_root.gameObject);
        }
    }
}

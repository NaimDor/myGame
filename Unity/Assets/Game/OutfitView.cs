using System.Collections.Generic;
using RaccoonRush.Core;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>Dresses a raccoon: solid parts ride along, soft parts are moved by SoftItem.</summary>
    public sealed class OutfitView
    {
        // The placeholder raccoon is smaller than the final model that items are measured on.
        const float PlaceholderScale = 0.60f;

        sealed class Soft { public SoftItem Item; public Transform[] Beads; public Transform End; public Mesh Cloth; public GameObject ClothGo; public Vector3[] Verts; }
        readonly List<Soft> _soft = new List<Soft>(); readonly Transform _wearer, _root;

        public OutfitView(Transform wearer, Transform world, IEnumerable<Item> items)
        {
            _wearer = wearer; _root = new GameObject("Outfit").transform; _root.SetParent(world, false);
            var rigid = new GameObject("Worn").transform; rigid.SetParent(wearer, false); rigid.localScale = Vector3.one * PlaceholderScale;
            foreach (var i in items)
            {
                Art.Solid(rigid, i.Id);
                foreach (var s in i.CreatePhysics()) _soft.Add(Build(s));
            }
        }

        Soft Build(SoftItem s)
        {
            var v = new Soft { Item = s }; Color c = Art.Hex(s.Color);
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
            Transform w = _wearer; const float k = PlaceholderScale;
            var pose = new Core.Pose(To(w.position), To(w.right * k), To(w.up * k), To(w.forward * k)); bool shown = w.gameObject.activeInHierarchy;
            if (_root.gameObject.activeSelf != shown) _root.gameObject.SetActive(shown);
            foreach (var s in _soft)
            {
                s.Item.Step(pose, dt); var p = s.Item.Points;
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

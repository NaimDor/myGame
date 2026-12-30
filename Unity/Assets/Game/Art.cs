using System.Collections.Generic;
using RaccoonRush.Core;
using UnityEngine;

namespace RaccoonRush.Game
{
    public sealed class Spin : MonoBehaviour { void Update() => transform.Rotate(0, 900 * Time.deltaTime, 0); }

    /// <summary>Loot, gadgets, outfit parts and effects: the models of tools/ArtStudies/props.py, sharing one material.</summary>
    public static class Art
    {
        /// <summary>Each player's colour is their raccoon's scarf. Set when a match starts.</summary>
        public static readonly Color[] PlayerColors = new Color[4];
        public static readonly string[] GadgetModels = { "", "air_gadget1", "air_gadget2", "gadget3", "gadget4", "air_gadget5", "air_gadget6", "gadget7", "gadget8" };
        /// <summary>How tall each kind of loot is, for the tower a raccoon carries.</summary>
        public static readonly float[] LootHeight = { 0.17f, 0.25f, 0.13f, 0.38f, 0.60f, 0.60f, 0.70f };

        static HouseKit _kit; static Material _paint, _mist, _dust; static readonly Dictionary<(string, int), Mesh> Meshes = new Dictionary<(string, int), Mesh>();
        static HouseKit Kit => _kit ?? (_kit = new HouseKit(Resources.Load<TextAsset>("Props").bytes));
        /// <summary>Colour, shine, glow and baked shade all come from the mesh, so everything can share this.</summary>
        public static Material Paint { get { if (_paint == null) _paint = new Material(Resources.Load<Shader>("House")); return _paint; } }

        public static Color Hex(string s) => new Color32((byte)System.Convert.ToInt32(s.Substring(0, 2), 16), (byte)System.Convert.ToInt32(s.Substring(2, 2), 16), (byte)System.Convert.ToInt32(s.Substring(4, 2), 16), 255);
        public static bool Has(string name) => Kit.Has(name);

        /// <summary>A model as a mesh. With a tint, its pure white parts take that colour.</summary>
        public static Mesh Model(string name, Color32? tint = null)
        {
            var key = (name, tint == null ? -1 : tint.Value.r << 16 | tint.Value.g << 8 | tint.Value.b); if (Meshes.TryGetValue(key, out var m) && m != null) return m;
            var k = Kit[name]; int n = k.Vertices.Length; var v = new Vector3[n]; var nm = new Vector3[n]; var c = new Color32[n]; var s = new Vector2[n]; var t = new int[k.Triangles.Length];
            for (int i = 0; i < n; i++)
            {
                v[i] = RaccoonView.From(k.Vertices[i]); nm[i] = RaccoonView.From(k.Normals[i]); s[i] = new Vector2(k.Shade[i], 0); c[i] = new Color32(k.Colors[i * 4], k.Colors[i * 4 + 1], k.Colors[i * 4 + 2], k.Colors[i * 4 + 3]);
                if (tint != null && c[i].r == 255 && c[i].g == 255 && c[i].b == 255) c[i] = new Color32(tint.Value.r, tint.Value.g, tint.Value.b, c[i].a);
            }
            for (int i = 0; i < t.Length; i++) t[i] = k.Triangles[i];
            m = new Mesh { name = name, vertices = v, normals = nm, colors32 = c, uv = s, triangles = t }; m.UploadMeshData(true); return Meshes[key] = m;
        }

        public static GameObject Make(Transform parent, Mesh mesh, Material paint = null, bool shadow = true)
        {
            var g = new GameObject(mesh.name); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = paint ?? Paint;
            if (!shadow) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g;
        }
        public static GameObject Make(Transform parent, string name, Color32? tint = null, bool shadow = true) => Make(parent, Model(name, tint), null, shadow);

        /// <summary>For dust: thick in the middle, soft at the edge.</summary>
        public static Material Dust { get { if (_dust == null) { _dust = new Material(Resources.Load<Shader>("Mist")); _dust.SetFloat("_Strength", 0.85f); } return _dust; } }

        public static GameObject Loot(Transform parent, int kind) => Make(parent, "loot" + kind);
        public static GameObject Gadget(Transform parent, Gadget kind) => Make(parent, GadgetModels[(int)kind]);

        /// <summary>The parts of an item that don't move, measured on the reference raccoon and fitted by Catalog.Fit.</summary>
        public static void Solid(Transform t, string id)
        {
            if (Has("air_" + id)) Make(t, "air_" + id);
            if (id == "propeller") { var b = Make(t, "air_propeller_blade"); b.transform.localPosition = new Vector3(0, 1.985f, 0.02f); b.AddComponent<Spin>(); }
        }

        /// <summary>The stinky sock's cloud: soft puffs you can still see the floor through.</summary>
        public static GameObject Cloud(Transform parent, float radius)
        {
            if (_mist == null) _mist = new Material(Resources.Load<Shader>("Mist")); var smell = new Color32(158, 205, 66, 255); var t = new GameObject("Cloud").transform; t.SetParent(parent, false);
            for (int i = 0; i < 13; i++)
            {
                float a = i * 2.39996f, r = radius * 0.80f * Mathf.Sqrt(i / 12f), size = radius * (0.95f - 0.03f * i); var g = Make(t, Model("air_puff", smell), _mist, false);
                g.transform.localPosition = new Vector3(Mathf.Cos(a) * r, 0.30f + 0.22f * (i % 3), Mathf.Sin(a) * r); g.transform.localScale = new Vector3(size, size * 0.62f, size);
            }
            return t.gameObject;
        }
    }
}

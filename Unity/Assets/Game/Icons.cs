using System;
using System.Collections.Generic;
using RaccoonRush.Core;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>
    /// Small pictures for the interface, taken of the game's own models the first time they are needed, so a button always shows exactly what you get.
    /// Asking for one returns null until it is ready, a frame or two later.
    /// </summary>
    public static class Icons
    {
        const int Size = 256;
        sealed class Shot { public string Key; public Func<Transform, (Vector3 middle, float half)> Build; }
        static readonly Vector3 Studio = new Vector3(0, 100, -600);
        static readonly Dictionary<string, Texture2D> Done = new Dictionary<string, Texture2D>(); static readonly HashSet<string> Asked = new HashSet<string>(); static readonly Queue<Shot> Waiting = new Queue<Shot>(); static Camera _cam;
        /// <summary>The scene's light, borrowed for each picture.</summary>
        public static Light Sun;

        static Texture2D Get(string key, Func<Transform, (Vector3, float)> build)
        {
            if (Done.TryGetValue(key, out var t)) return t; if (Asked.Add(key)) Waiting.Enqueue(new Shot { Key = key, Build = build }); return null;
        }

        public static Texture2D Model(string name, float yaw = 25, float pitch = 18) => Get(name, root =>
        {
            var g = Art.Make(root, name).transform; var b = g.GetComponent<MeshFilter>().sharedMesh.bounds; g.localRotation = Quaternion.Euler(-pitch, 0, 0) * Quaternion.Euler(0, yaw, 0); return (g.localRotation * b.center, Mathf.Max(b.extents.x, b.extents.y, b.extents.z * 0.8f) * 1.22f);
        });
        public static Texture2D Loot(int kind) => Model("loot" + kind);
        public static Texture2D Gadget(Gadget g) => Model(Art.GadgetModels[(int)g], g == Core.Gadget.SqueakyToy ? 30 : 15, g == Core.Gadget.GluePuddle || g == Core.Gadget.Pillow ? 50 : 24);

        public static Texture2D Face(int who) => Get("face" + who, root => { Pose(root, who, new Item[0], new Vector3(-0.30f, 0, -1)); return (new Vector3(0, 1.36f, 0), 0.50f); });
        public static Texture2D Outfit(int who, Item i) => Get("item" + who + i.Id, root =>
        {
            bool behind = i.Slot == Slot.Back || i.Slot == Slot.Tail; Pose(root, who, new[] { i }, behind ? i.Slot == Slot.Tail ? new Vector3(1, 0, 0.35f) : new Vector3(0.75f, 0, 0.8f) : new Vector3(-0.40f, 0, -1));
            switch (i.Slot)
            {
                case Slot.Head: return i.Id == "wizard" ? (new Vector3(0, 1.72f, 0), 0.74f) : (new Vector3(0, 1.55f, 0), 0.60f);
                case Slot.Face: return (new Vector3(0, 1.36f, 0), 0.52f);
                case Slot.Neck: return (new Vector3(0, 0.98f, 0), 0.44f);
                case Slot.Back: return i.Id == "balloon" ? (new Vector3(0.05f, 1.45f, 0), 1.10f) : (new Vector3(-0.08f, 0.86f, 0), 0.80f);
                default: return (new Vector3(-0.30f, 0.75f, 0), 0.78f);
            }
        });
        public static Texture2D Human(bool awake) => Get(awake ? "human" : "sleeper", root =>
        {
            var h = new HumanView(root, new Vector3(0, 0, 50)); for (int i = 0; i < 40; i++) h.Draw(true, false, awake, Vector3.zero, new Vector3(-0.3f, 0, -1) * (i < 20 ? 0.4f : 0), 0.05f, null);
            h.Body.Show("open", awake); h.Body.Show("shut", !awake); h.Body.Show("shout", awake); h.Body.Turn("head", 0); h.Body.Turn("browL", 0, 0, awake ? 0 : -24); h.Body.Turn("browR", 0, 0, awake ? 0 : 24); return (new Vector3(0.04f, 1.78f, 0), 0.66f);
        });

        static void Pose(Transform root, int who, Item[] wearing, Vector3 facing)
        {
            var r = new RaccoonView(root, who, wearing, 5, 1); for (int i = 0; i < 40; i++) r.Pose(new RaccoonState { Upright = true }, Vector3.zero, facing, 0.04f);
        }

        /// <summary>Call once a frame, before drawing.</summary>
        public static void Step() { for (int n = 0; n < 2 && Waiting.Count > 0; n++) Take(Waiting.Dequeue()); }

        /// <summary>Rounds off the bottom of a portrait so it sits in its round badge with the ears sticking out.</summary>
        static void Circle(Texture2D t)
        {
            var px = t.GetPixels32(); const float c = Size / 2f - 0.5f;
            for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++) { float dy = Mathf.Min(0, y - c), dx = x - c, d = Mathf.Sqrt(dx * dx + dy * dy); if (d > c - 2) { int i = y * Size + x; px[i].a = (byte)(px[i].a * Mathf.Clamp01(c - d)); } }
            t.SetPixels32(px);
        }

        static void Take(Shot s)
        {
            if (_cam == null) { _cam = new GameObject("Icon camera").AddComponent<Camera>(); UnityEngine.Object.DontDestroyOnLoad(_cam.gameObject); _cam.enabled = false; _cam.orthographic = true; _cam.clearFlags = CameraClearFlags.SolidColor; _cam.backgroundColor = Color.clear; _cam.nearClipPlane = 0.1f; _cam.farClipPlane = 20; }
            // Studio light, put back afterwards.
            Color ambient = RenderSettings.ambientLight, color = Sun.color; float power = Sun.intensity; Quaternion turn = Sun.transform.rotation; var map = Shader.GetGlobalTexture("_HouseLight"); float lamps = Shader.GetGlobalFloat("_HouseLamps");
            RenderSettings.ambientLight = new Color(0.52f, 0.55f, 0.72f); Sun.color = new Color(1, 0.96f, 0.90f); Sun.intensity = 1.15f; Sun.transform.rotation = Quaternion.Euler(42, 28, 0); Shader.SetGlobalTexture("_HouseLight", Texture2D.blackTexture); HouseView.Lamps(1);
            var root = new GameObject("Icon").transform; root.position = Studio; var target = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4); var was = RenderTexture.active;
            try
            {
                var (middle, half) = s.Build(root); _cam.orthographicSize = half; _cam.transform.position = Studio + middle + Vector3.back * 8; _cam.transform.rotation = Quaternion.identity; _cam.targetTexture = target; _cam.Render();
                RenderTexture.active = target; var t = new Texture2D(Size, Size, TextureFormat.RGBA32, true); t.ReadPixels(new Rect(0, 0, Size, Size), 0, 0); t.wrapMode = TextureWrapMode.Clamp; if (s.Key.StartsWith("face")) Circle(t); t.Apply(true, true); Done[s.Key] = t;
            }
            finally
            {
                RenderTexture.active = was; _cam.targetTexture = null; RenderTexture.ReleaseTemporary(target); root.gameObject.SetActive(false); UnityEngine.Object.Destroy(root.gameObject);
                RenderSettings.ambientLight = ambient; Sun.color = color; Sun.intensity = power; Sun.transform.rotation = turn; Shader.SetGlobalTexture("_HouseLight", map); HouseView.Lamps(lamps);
            }
        }
    }
}

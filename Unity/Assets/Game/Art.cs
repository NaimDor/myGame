using UnityEngine;

namespace RaccoonRush.Game
{
    public sealed class Spin : MonoBehaviour { void Update() => transform.Rotate(0, 900 * Time.deltaTime, 0); }

    /// <summary>Placeholder art built from primitives. Real models replace the methods here, nothing else.</summary>
    public static class Art
    {
        public static readonly Color[] PlayerColors =
        { new Color(0.20f, 0.65f, 1f), new Color(1f, 0.42f, 0.42f), new Color(0.45f, 0.85f, 0.40f), new Color(1f, 0.78f, 0.25f) };
        static readonly Color Fur = new Color(0.50f, 0.50f, 0.56f), Dark = new Color(0.16f, 0.16f, 0.20f);
        static Material _base;

        public static Material Paint(Color c)
        {
            if (_base == null) _base = Resources.Load<Material>("Placeholder");
            var m = _base != null ? new Material(_base) : new Material(Shader.Find("Standard"));
            m.color = c; return m;
        }

        public static GameObject Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 size, Color c)
        {
            var g = GameObject.CreatePrimitive(type);
            Object.Destroy(g.GetComponent<Collider>());   // the rules engine does collisions
            g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = Paint(c);
            return g;
        }

        public static GameObject Raccoon(Transform parent, Color scarf)
        {
            var root = new GameObject("Raccoon"); root.transform.SetParent(parent, false);
            var t = new GameObject("Body").transform; t.SetParent(root.transform, false);
            Part(PrimitiveType.Sphere, t, new Vector3(0, 0.38f, 0), new Vector3(0.62f, 0.62f, 0.72f), Fur);
            Part(PrimitiveType.Sphere, t, new Vector3(0, 0.80f, 0.16f), new Vector3(0.60f, 0.50f, 0.52f), Fur);
            Part(PrimitiveType.Sphere, t, new Vector3(0, 0.82f, 0.31f), new Vector3(0.50f, 0.18f, 0.28f), Dark);
            Part(PrimitiveType.Sphere, t, new Vector3(0, 0.72f, 0.42f), new Vector3(0.20f, 0.16f, 0.22f), Color.white);
            Part(PrimitiveType.Sphere, t, new Vector3(0, 0.75f, 0.53f), Vector3.one * 0.08f, Dark);
            Part(PrimitiveType.Cylinder, t, new Vector3(0, 0.58f, 0.06f), new Vector3(0.50f, 0.06f, 0.50f), scarf);
            foreach (int s in new[] { -1, 1 })
            {
                Part(PrimitiveType.Sphere, t, new Vector3(0.20f * s, 1.02f, 0.10f), new Vector3(0.18f, 0.20f, 0.10f), Dark);
                Part(PrimitiveType.Sphere, t, new Vector3(0.12f * s, 0.84f, 0.43f), Vector3.one * 0.09f, Color.white);
                Part(PrimitiveType.Sphere, t, new Vector3(0.20f * s, 0.08f, 0.10f), new Vector3(0.18f, 0.14f, 0.26f), Dark);
            }
            for (int i = 0; i < 4; i++)
                Part(PrimitiveType.Sphere, t, new Vector3(0, 0.38f + i * 0.09f, -0.38f - i * 0.13f), Vector3.one * (0.26f - i * 0.02f), i % 2 == 0 ? Fur : Dark);
            return root;
        }

        public static Color Hex(string s) => new Color32((byte)System.Convert.ToInt32(s.Substring(0, 2), 16), (byte)System.Convert.ToInt32(s.Substring(2, 2), 16), (byte)System.Convert.ToInt32(s.Substring(4, 2), 16), 255);

        /// <summary>The parts of an item that don't move, measured on the final raccoon (head centre at height 1.3).</summary>
        public static void Solid(Transform t, string id)
        {
            const PrimitiveType Ball = PrimitiveType.Sphere, Tin = PrimitiveType.Cylinder, Box = PrimitiveType.Cube; Color gold = Hex("f7c331");
            switch (id)
            {
                case "propeller":
                    Part(Ball, t, new Vector3(0, 1.68f, 0.02f), new Vector3(0.72f, 0.36f, 0.68f), Hex("ffd34d")); Part(Tin, t, new Vector3(0, 1.90f, 0.02f), new Vector3(0.04f, 0.07f, 0.04f), Dark);
                    Part(Box, t, new Vector3(0, 1.97f, 0.02f), new Vector3(0.55f, 0.03f, 0.10f), Hex("e63946")).AddComponent<Spin>(); break;
                case "chef": Part(Tin, t, new Vector3(0, 1.69f, 0.02f), new Vector3(0.60f, 0.09f, 0.58f), Color.white); break;
                case "wizard": Part(Tin, t, new Vector3(0, 1.66f, 0.02f), new Vector3(1.05f, 0.025f, 1.0f), Hex("5b3fc4")); Part(Tin, t, new Vector3(0, 1.72f, 0.02f), new Vector3(0.62f, 0.045f, 0.62f), gold); break;
                case "crown":
                    Part(Tin, t, new Vector3(0, 1.74f, 0.02f), new Vector3(0.52f, 0.08f, 0.52f), gold);
                    for (int i = 0; i < 6; i++) { float a = i * 1.047f; Part(Ball, t, new Vector3(Mathf.Cos(a) * 0.23f, 1.88f, 0.02f + Mathf.Sin(a) * 0.23f), new Vector3(0.10f, 0.20f, 0.10f), i % 2 == 0 ? gold : Hex("d62839")); }
                    break;
                case "nightcap": Part(Tin, t, new Vector3(0, 1.66f, 0), new Vector3(0.70f, 0.06f, 0.68f), Color.white); break;
                case "shades": foreach (int s in new[] { -1, 1 }) Part(Ball, t, new Vector3(0.20f * s, 1.31f, 0.50f), new Vector3(0.32f, 0.26f, 0.08f), Dark); Part(Box, t, new Vector3(0, 1.34f, 0.52f), new Vector3(0.14f, 0.04f, 0.04f), Dark); break;
                case "monocle": Part(Ball, t, new Vector3(0.20f, 1.31f, 0.50f), new Vector3(0.30f, 0.30f, 0.05f), gold); break;
                case "bandana": Part(Tin, t, new Vector3(0, 1.50f, 0.05f), new Vector3(1.02f, 0.05f, 0.86f), Hex("d62839")); break;
                case "scarf": Part(Tin, t, new Vector3(0, 0.98f, 0.02f), new Vector3(0.78f, 0.08f, 0.74f), Hex("e63946")); break;
                case "bell": Part(Tin, t, new Vector3(0, 0.96f, 0.02f), new Vector3(0.76f, 0.03f, 0.72f), Hex("d62839")); break;
                case "chain": Part(Tin, t, new Vector3(0, 0.95f, 0.02f), new Vector3(0.77f, 0.03f, 0.74f), gold); break;
                case "medal": Part(Tin, t, new Vector3(0, 0.95f, 0.02f), new Vector3(0.77f, 0.03f, 0.74f), Hex("2f8fe8")); break;
                case "ribbon": foreach (int s in new[] { -1, 1 }) Part(Ball, t, new Vector3(0.16f + 0.12f * s, 0.74f, -0.98f), new Vector3(0.22f, 0.16f, 0.10f), Hex("ff7eb6")); break;
            }
        }

        public static GameObject Human(Transform parent)
        {
            var t = new GameObject("Human").transform; t.SetParent(parent, false);
            Part(PrimitiveType.Capsule, t, new Vector3(0, 0.95f, 0), new Vector3(0.75f, 0.85f, 0.65f), new Color(0.45f, 0.55f, 0.90f));
            Part(PrimitiveType.Sphere, t, new Vector3(0, 1.95f, 0), Vector3.one * 0.55f, new Color(0.95f, 0.76f, 0.62f));
            var cap = Part(PrimitiveType.Capsule, t, new Vector3(0.10f, 2.25f, -0.10f), new Vector3(0.34f, 0.30f, 0.34f), new Color(0.90f, 0.30f, 0.35f));
            cap.transform.localRotation = Quaternion.Euler(30, 0, -30);
            return t.gameObject;
        }

        public static GameObject Dog(Transform parent)
        {
            Color coat = new Color(0.72f, 0.48f, 0.28f); var t = new GameObject("Dog").transform; t.SetParent(parent, false);
            Part(PrimitiveType.Sphere, t, new Vector3(0, 0.50f, 0), new Vector3(0.62f, 0.60f, 1.10f), coat);
            Part(PrimitiveType.Sphere, t, new Vector3(0, 0.90f, 0.55f), new Vector3(0.52f, 0.50f, 0.50f), coat);
            Part(PrimitiveType.Sphere, t, new Vector3(0, 0.80f, 0.85f), new Vector3(0.26f, 0.22f, 0.34f), new Color(0.95f, 0.88f, 0.78f));
            Part(PrimitiveType.Sphere, t, new Vector3(0, 0.86f, 1.02f), Vector3.one * 0.11f, Dark);
            foreach (int s in new[] { -1, 1 }) Part(PrimitiveType.Sphere, t, new Vector3(0.26f * s, 0.92f, 0.48f), new Vector3(0.14f, 0.40f, 0.24f), Dark);
            return t.gameObject;
        }

        public static GameObject Cloud(Transform parent, float radius)
        {
            var t = new GameObject("Cloud").transform; t.SetParent(parent, false); Color c = new Color(0.66f, 0.82f, 0.30f);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.698f, r = i == 0 ? 0 : radius * 0.72f;
                Part(PrimitiveType.Sphere, t, new Vector3(Mathf.Cos(a) * r, 0.12f, Mathf.Sin(a) * r), new Vector3(1, 0.35f, 1) * (radius * 0.62f), c);
            }
            return t.gameObject;
        }

        public static GameObject Loot(Transform parent, int kind)
        {
            var t = new GameObject("Loot").transform; t.SetParent(parent, false);
            switch (kind)
            {
                case 0: Part(PrimitiveType.Cylinder, t, new Vector3(0, 0.15f, 0), new Vector3(0.38f, 0.05f, 0.38f), new Color(0.80f, 0.55f, 0.28f)); break;
                case 1: Part(PrimitiveType.Cube, t, new Vector3(0, 0.18f, 0), new Vector3(0.40f, 0.24f, 0.30f), new Color(1f, 0.83f, 0.25f)); break;
                case 2: Part(PrimitiveType.Sphere, t, new Vector3(0, 0.2f, 0), Vector3.one * 0.28f, new Color(0.35f, 0.95f, 0.95f)); break;
                case 3:
                    Part(PrimitiveType.Cylinder, t, new Vector3(0, 0.18f, 0), new Vector3(0.6f, 0.16f, 0.6f), new Color(1f, 0.62f, 0.78f));
                    Part(PrimitiveType.Sphere, t, new Vector3(0, 0.40f, 0), Vector3.one * 0.16f, Color.red); break;
                case 4: Part(PrimitiveType.Capsule, t, new Vector3(0, 0.40f, 0), new Vector3(0.40f, 0.42f, 0.40f), new Color(0.35f, 0.45f, 0.95f)); break;
                case 5:
                    Part(PrimitiveType.Cube, t, new Vector3(0, 0.40f, 0), new Vector3(0.85f, 0.58f, 0.18f), Dark);
                    Part(PrimitiveType.Cube, t, new Vector3(0, 0.40f, -0.08f), new Vector3(0.75f, 0.46f, 0.06f), new Color(0.55f, 0.85f, 1f)); break;
                default: Part(PrimitiveType.Cylinder, t, new Vector3(0, 0.45f, 0), new Vector3(0.65f, 0.42f, 0.65f), new Color(1f, 0.80f, 0.15f)); break;
            }
            return t.gameObject;
        }

        public static GameObject Gadget(Transform parent, Core.Gadget kind)
        {
            switch (kind)
            {
                case Core.Gadget.Pillow: return Part(PrimitiveType.Cube, parent, Vector3.zero, new Vector3(0.6f, 0.2f, 0.42f), Color.white);
                case Core.Gadget.SqueakyToy: return Part(PrimitiveType.Sphere, parent, Vector3.zero, Vector3.one * 0.38f, new Color(1f, 0.35f, 0.75f));
                case Core.Gadget.BananaPeel: return Part(PrimitiveType.Sphere, parent, Vector3.zero, new Vector3(0.5f, 0.12f, 0.3f), new Color(1f, 0.92f, 0.20f));
                case Core.Gadget.Tomato: return Part(PrimitiveType.Sphere, parent, Vector3.zero, new Vector3(0.42f, 0.36f, 0.42f), new Color(0.95f, 0.20f, 0.15f));
                case Core.Gadget.StinkySock: return Part(PrimitiveType.Capsule, parent, Vector3.zero, new Vector3(0.22f, 0.30f, 0.22f), new Color(0.65f, 0.80f, 0.35f));
                case Core.Gadget.GluePuddle: return Part(PrimitiveType.Cylinder, parent, Vector3.zero, new Vector3(0.95f, 0.03f, 0.80f), new Color(0.85f, 0.95f, 1f));
                case Core.Gadget.FakeLoot: return Part(PrimitiveType.Cube, parent, Vector3.zero, Vector3.one * 0.36f, new Color(0.80f, 0.35f, 1f));
                default: return Part(PrimitiveType.Cylinder, parent, Vector3.zero, new Vector3(0.34f, 0.14f, 0.34f), new Color(0.75f, 0.78f, 0.82f));
            }
        }
    }
}

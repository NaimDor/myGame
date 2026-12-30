using System.Collections.Generic;
using RaccoonRush.Core;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>Your raccoon up close behind the menus, at home in a lamp-lit room, wearing what you picked. It stands on the left; the buttons go on the right.</summary>
    public sealed class Showcase
    {
        const float Wall = 3.2f, Wide = 24, Deep = 12;   // the wall's distance from the raccoon, and the size of the lit floor
        static readonly Vector3 Stage = new Vector3(0, 0, -300), Lamp = new Vector3(0.62f, 1.45f, Wall - 1.05f);
        readonly Transform _root; readonly Texture2D _lit; RaccoonView _raccoon; float _next = 4, _party;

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

        public void Dress(int who, IEnumerable<Item> outfit) { _raccoon?.Dispose(); _raccoon = new RaccoonView(_root, who, outfit, (uint)who + 7, 1); _raccoon.Rig.Hop(); }
        public void Show(bool on) { if (_root.gameObject.activeSelf != on) _root.gameObject.SetActive(on); }

        public void Draw(Camera cam, Light light, float dt, bool party)
        {
            light.intensity = 0.95f; light.color = new Color(1f, 0.95f, 0.88f); RenderSettings.ambientLight = new Color(0.32f, 0.36f, 0.56f);
            HouseView.Light(_lit, new Vector4(-Wide / 2, -Stage.z - Deep / 2, 1 / Wide, 1 / Deep)); HouseView.Lamps(1);
            // Now and then it shows off.
            if (party) { _party = 1; _next = 4; }
            if ((_next -= dt) <= 0) { if (Random.value < 0.5f) { _party = 1.83f; _next = 9; } else { _raccoon.Rig.Hop(); _next = 6; } }
            _party -= dt; _raccoon.Pose(new RaccoonState { Winner = _party > 0, Upright = true }, new Vector3(0, 0.03f, 0), Quaternion.Euler(0, 172, 0) * Vector3.forward, dt);
            float wide = cam.aspect; cam.transform.position = Stage + new Vector3(0.80f * wide, 1.35f, -4.1f); cam.transform.rotation = Quaternion.Euler(6, 0, 0);
        }
    }
}

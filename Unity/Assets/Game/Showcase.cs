using System.Collections.Generic;
using RaccoonRush.Core;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>Your raccoon up close behind the menus, wearing what you picked. It stands on the left; the buttons go on the right.</summary>
    public sealed class Showcase
    {
        static readonly Vector3 Stage = new Vector3(0, 0, -300);
        readonly Transform _root; RaccoonView _raccoon; float _next = 4, _party;

        public Showcase()
        {
            _root = new GameObject("Showcase").transform; _root.localPosition = Stage;
            Art.Part(PrimitiveType.Cube, _root, new Vector3(0, -0.05f, 2), new Vector3(30, 0.1f, 14), new Color(0.50f, 0.33f, 0.24f));
            Art.Part(PrimitiveType.Cube, _root, new Vector3(0, 4, 4.2f), new Vector3(30, 9, 0.2f), new Color(0.25f, 0.31f, 0.56f));
            Art.Part(PrimitiveType.Cube, _root, new Vector3(0, 0.16f, 4.05f), new Vector3(30, 0.32f, 0.14f), new Color(0.85f, 0.79f, 0.70f));
            Art.Part(PrimitiveType.Cylinder, _root, new Vector3(0, 0.01f, 0), new Vector3(2.5f, 0.02f, 2.5f), new Color(0.80f, 0.60f, 0.25f)); Art.Part(PrimitiveType.Cylinder, _root, new Vector3(0, 0.02f, 0), new Vector3(2.1f, 0.02f, 2.1f), new Color(0.62f, 0.24f, 0.28f));
        }

        public void Dress(int who, IEnumerable<Item> outfit) { _raccoon?.Dispose(); _raccoon = new RaccoonView(_root, who, outfit, (uint)who + 7, 1); _raccoon.Rig.Hop(); }
        public void Show(bool on) { if (_root.gameObject.activeSelf != on) _root.gameObject.SetActive(on); }

        public void Draw(Camera cam, Light light, float dt, bool party)
        {
            light.intensity = 1.0f; light.color = new Color(1f, 0.95f, 0.88f); RenderSettings.ambientLight = new Color(0.36f, 0.40f, 0.58f);
            // Now and then it shows off.
            if (party) { _party = 1; _next = 4; }
            if ((_next -= dt) <= 0) { if (Random.value < 0.5f) { _party = 1.83f; _next = 9; } else { _raccoon.Rig.Hop(); _next = 6; } }
            _party -= dt; _raccoon.Pose(new RaccoonState { Winner = _party > 0, Upright = true }, new Vector3(0, 0.04f, 0), Quaternion.Euler(0, 172, 0) * Vector3.forward, dt);
            float wide = cam.aspect; cam.transform.position = Stage + new Vector3(0.80f * wide, 1.35f, -4.1f); cam.transform.rotation = Quaternion.Euler(6, 0, 0);
        }
    }
}

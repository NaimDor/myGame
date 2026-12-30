using System.Collections.Generic;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>Little things that fly out when something happens: stars, dust, tomato drops, coins, music notes. Used again and again, so nothing is created mid-match for long.</summary>
    public sealed class Effects
    {
        sealed class Bit { public Transform At; public string Key; public Vector3 Vel; public float Age, Life, Size, Fall, Roll, Turn; }
        const int Most = 140;
        readonly Transform _root; readonly List<Bit> _bits = new List<Bit>(); readonly Dictionary<string, Stack<Transform>> _spare = new Dictionary<string, Stack<Transform>>();
        static readonly Quaternion Face = Quaternion.Euler(MatchView.Pitch, 0, 0);

        public Effects(Transform root) { _root = root; }

        Bit Add(string model, Color32? tint, Vector3 at, float size, Vector3 vel, float life, float fall)
        {
            if (_bits.Count >= Most) return null; string key = tint == null ? model : model + tint.Value.r + "," + tint.Value.g + "," + tint.Value.b;
            if (!_spare.TryGetValue(key, out var spare)) _spare[key] = spare = new Stack<Transform>();
            var t = spare.Count > 0 ? spare.Pop() : Art.Make(_root, Art.Model("air_" + model, tint), model == "puff" ? Art.Dust : null, false).transform; t.gameObject.SetActive(true); t.localPosition = at; t.localScale = Vector3.zero;
            var b = new Bit { At = t, Key = key, Vel = vel, Life = life, Size = size, Fall = fall, Roll = Random.Range(0, 360f), Turn = Random.Range(-400f, 400f) }; _bits.Add(b); return b;
        }

        /// <summary>Thrown out in all directions, falling back down.</summary>
        public void Burst(string model, Color32? tint, Vector3 at, int count, float size, float speed = 3.6f)
        {
            for (int i = 0; i < count; i++) { float a = Random.Range(0, 6.283f), s = speed * Random.Range(0.55f, 1.1f); Add(model, tint, at, size * Random.Range(0.7f, 1.2f), new Vector3(Mathf.Cos(a) * s, Random.Range(2.2f, 5.2f), Mathf.Sin(a) * s), Random.Range(0.45f, 0.8f), 11); }
        }

        /// <summary>Soft puffs that spread, slow down and fade.</summary>
        public void Dust(Color32 tint, Vector3 at, int count, float size, float speed = 1.4f)
        {
            for (int i = 0; i < count; i++) { float a = Random.Range(0, 6.283f), s = speed * Random.Range(0.4f, 1); Add("puff", tint, at, size * Random.Range(0.6f, 1.1f), new Vector3(Mathf.Cos(a) * s, 0.7f, Mathf.Sin(a) * s), Random.Range(0.3f, 0.55f), 0); }
        }

        /// <summary>One upright sign drifting up, such as a Z or a coin.</summary>
        public void Rise(string model, Vector3 at, float size, float life = 1.6f, float side = 0.35f)
        {
            var b = Add(model, null, at, size, new Vector3(side, 0.75f, 0.1f), life, 0); if (b != null) { b.Roll = Random.Range(-14f, 14f); b.Turn = 0; }
        }

        public void Step(float dt)
        {
            for (int i = _bits.Count - 1; i >= 0; i--)
            {
                var b = _bits[i]; b.Age += dt;
                if (b.Age >= b.Life) { b.At.gameObject.SetActive(false); _spare[b.Key].Push(b.At); _bits.RemoveAt(i); continue; }
                b.Vel.y -= b.Fall * dt; if (b.Fall == 0 && b.Turn != 0) b.Vel *= Mathf.Exp(-3.5f * dt); Vector3 p = b.At.localPosition + b.Vel * dt; if (p.y < 0.06f && b.Fall > 0) { p.y = 0.06f; b.Vel = new Vector3(b.Vel.x * 0.6f, -b.Vel.y * 0.4f, b.Vel.z * 0.6f); }
                float k = b.Age / b.Life; b.At.localPosition = p; b.At.localScale = Vector3.one * (b.Size * Mathf.Min(1, b.Age * 14) * (1 - k * k * k)); b.Roll += b.Turn * dt; b.At.localRotation = Face * Quaternion.Euler(0, 0, b.Roll);
            }
        }
    }
}

using RaccoonRush.Core;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>The human: asleep under the blanket, up and after you with both arms out, or flat on the floor.</summary>
    public sealed class HumanView
    {
        const float Size = 1.12f;
        public readonly Figure Body; readonly Transform _blanket, _mark; readonly Vector3 _bed; float _asleep = 1, _down, _run, _reach, _step, _yaw = 180, _awakeFor = 9, _nextZ; bool _wasAwake;

        public HumanView(Transform parent, Vector3 bed)
        {
            _bed = bed; Body = new Figure(parent, "human", Size); _blanket = Art.Make(parent, "air_blanket").transform; _mark = Art.Make(parent, "air_shout", null, false).transform;
        }

        static float To(float a, float b, float perSecond, float dt) => Mathf.MoveTowards(a, b, perSecond * dt);

        /// <summary>at is on the floor, move is metres per second.</summary>
        public void Draw(bool awake, bool tripped, bool hunting, Vector3 at, Vector3 move, float dt, Effects effects)
        {
            var f = Body; float speed = move.magnitude, t = Time.time; if (awake && !_wasAwake) _awakeFor = 0; _wasAwake = awake; _awakeFor += dt;
            _asleep = To(_asleep, awake ? 0 : 1, 3.5f, dt); _down = To(_down, awake && tripped ? 1 : 0, tripped ? 5 : 3, dt); _run = To(_run, Mathf.Clamp01(speed / 3.5f) * (1 - _down), 6, dt); _reach = To(_reach, awake && hunting && !tripped ? 1 : 0, 4, dt);
            if (speed > 0.3f) _yaw = Mathf.LerpAngle(_yaw, Mathf.Atan2(move.x, move.z) * Mathf.Rad2Deg, 1 - Mathf.Exp(-11 * dt)); _step += dt * (2 + speed * 2.5f) * Mathf.Min(1, speed);
            float s = Mathf.Sin(_step), c = Mathf.Cos(_step), breath = Mathf.Sin(t * 1.9f), fall = Mathf.SmoothStep(0, 1, _down), sleep = Mathf.SmoothStep(0, 1, _asleep), up = 1 - Mathf.Max(fall, sleep);

            // Where the whole body is: standing, on their back on the floor, or in bed with the head on the pillow.
            Quaternion stand = Quaternion.Euler(0, _yaw, 0); Vector3 ahead = stand * Vector3.forward;
            Vector3 p = at + Vector3.up * (Mathf.Abs(s) * 0.09f * _run) + ahead * (0.8f * fall) + Vector3.up * (0.33f * fall + 0.5f * Mathf.Sin(fall * Mathf.PI) * (tripped ? 1 : 0)); Quaternion q = Quaternion.Slerp(stand, stand * Quaternion.Euler(-88, 0, 0), fall);
            f.Root.localPosition = Vector3.Lerp(p, _bed + new Vector3(0.90f, 0.50f, 0), sleep); f.Root.localRotation = Quaternion.Slerp(q, Quaternion.Euler(-90, 90, 0), sleep);

            float swing = 42 * _run, kick = fall * (tripped ? 1 : 0), flail = Mathf.Sin(t * 17) * 24 * kick;
            f.Turn("legL", -s * swing - 58 * fall + flail); f.Turn("legR", s * swing - 40 * fall - flail); f.Turn("shinL", Mathf.Max(0, c) * 72 * _run + 45 * fall); f.Turn("shinR", Mathf.Max(0, -c) * 72 * _run + 30 * fall); f.Turn("footL", 6 * _run + 62 * sleep); f.Turn("footR", 6 * _run + 62 * sleep);
            f.Turn("hips", 0, -s * 7 * _run, s * 3 * _run); f.Turn("chest", (11 * _run + 7 * _reach) * up, s * 14 * _run, 0); f["chest"].localScale = Vector3.one * (1 + 0.018f * breath * (1 - _run));
            // Arms: swing while walking, grab the air while hunting, wave when falling, close to the body in bed.
            float a = _reach * up, wave = Mathf.Sin(t * 9) * 9; f.Turn("armL", Mathf.Lerp(s * 34 * _run, -88 + wave, a), 0, 62 * fall - 27 * sleep - 6 * a + flail); f.Turn("armR", Mathf.Lerp(-s * 34 * _run, -88 - wave, a), 0, -62 * fall + 27 * sleep + 6 * a + flail);
            f.Turn("foreL", Mathf.Lerp(-28 * _run, -12 - wave, a)); f.Turn("foreR", Mathf.Lerp(-28 * _run, -12 + wave, a));
            f.Turn("head", (-9 * _run + 4 * Mathf.Abs(c) * _run) * up + 10 * fall, Mathf.Sin(t * 1.3f) * 26 * (1 - _run) * up, Mathf.Sin(t * 1.9f) * 2 * sleep + s * 4 * _run); f.Turn("cap1", -16 * _run + s * 5 * _run + 3 * breath * sleep, 0, s * 8 * _run); f.Turn("cap2", -20 * _run + c * 12 * _run, 0, Mathf.Sin(t * 2.4f) * 5 - 14 * kick);

            bool eyes = awake && !tripped && Mathf.Repeat(t, 3.1f) > 0.12f; f.Show("open", eyes, _awakeFor < 0.8f ? 1.18f : 1); f.Show("shut", !eyes); f.Show("shout", tripped || awake && (_awakeFor < 0.8f || hunting && Mathf.Repeat(t, 1.6f) < 0.9f));
            float relaxed = awake ? tripped ? 26 : 0 : 24; f.Turn("browL", 0, 0, -relaxed); f.Turn("browR", 0, 0, relaxed);

            _blanket.localPosition = _bed + new Vector3(0.27f, 0.27f, 0); _blanket.localScale = new Vector3(1.03f, Mathf.Lerp(0.30f, 1.72f + 0.05f * breath, sleep), 1.04f);
            Vector3 head = f["head"].TransformPoint(new Vector3(0, 0.62f, 0)); f.Dizzy(awake && tripped && _down > 0.8f, f["head"].TransformPoint(new Vector3(0, 0.25f, 0.42f)));
            bool mark = awake && _awakeFor < 1.4f; if (_mark.gameObject.activeSelf != mark) _mark.gameObject.SetActive(mark);
            if (mark) { _mark.position = head + new Vector3(0, 0.55f, 0); _mark.localRotation = Quaternion.Euler(MatchView.Pitch * 0.7f, 0, Mathf.Sin(t * 30) * 7); _mark.localScale = Vector3.one * (1.3f * Mathf.Min(1, _awakeFor * 9) * Mathf.Clamp01((1.4f - _awakeFor) * 6)); }
            if (!awake && _asleep >= 1 && effects != null && (_nextZ -= dt) <= 0) { _nextZ = 0.95f; effects.Rise("z", _bed + new Vector3(-0.72f, 1.15f, 0.1f), 0.34f, 1.9f, -0.28f); }
        }
    }

    /// <summary>The guard dog: trots its round, gallops after thieves, sits down to rest, and slips on banana peels like everyone else.</summary>
    public sealed class DogView
    {
        const float Size = 1.12f;
        public readonly Figure Body; float _step, _yaw, _down, _sit, _go, _chase;
        public DogView(Transform parent) { Body = new Figure(parent, "dog", Size); }

        public void Draw(bool chasing, bool tripped, Vector3 at, Vector3 move, float dt)
        {
            var f = Body; float speed = move.magnitude, t = Time.time; float To(float a, float b, float rate) => Mathf.MoveTowards(a, b, rate * dt);
            _down = To(_down, tripped ? 1 : 0, tripped ? 6 : 3); _go = To(_go, tripped ? 0 : Mathf.Clamp01(speed / 2), 6); _chase = To(_chase, chasing && !tripped ? 1 : 0, 4); _sit = To(_sit, !tripped && !chasing && speed < 0.2f ? 1 : 0, 3.5f);
            if (speed > 0.3f) _yaw = Mathf.LerpAngle(_yaw, Mathf.Atan2(move.x, move.z) * Mathf.Rad2Deg, 1 - Mathf.Exp(-11 * dt)); _step += dt * (3 + speed * 3.1f) * Mathf.Min(1, speed);
            float s = Mathf.Sin(_step), c = Mathf.Cos(_step), sit = Mathf.SmoothStep(0, 1, _sit), fall = Mathf.SmoothStep(0, 1, _down), flail = Mathf.Sin(t * 19) * 26 * _down;
            f.Root.localPosition = at + Vector3.up * (Mathf.Abs(s) * (0.05f + 0.08f * _chase) * _go - 0.10f * sit * Size + 0.24f * fall + 0.45f * Mathf.Sin(fall * Mathf.PI) * (tripped ? 1 : 0)); f.Root.localRotation = Quaternion.Euler(0, _yaw + 360 * fall * (tripped ? 1 : 0), 0) * Quaternion.Euler(0, 0, 100 * fall);

            // Trotting moves opposite legs together; galloping moves the front pair and the back pair.
            void Leg(string id, float trot, bool back)
            {
                float a = Mathf.Lerp(trot, back ? 0 : Mathf.PI * 0.85f, _chase) + _step, amp = (34 + 14 * _chase) * _go; float hip = -Mathf.Sin(a) * amp + flail * (trot > 0 ? 1 : -1), knee = Mathf.Max(0, Mathf.Cos(a)) * 62 * _go + 25 * fall;
                f.Turn("leg" + id, hip + (back ? -52 : 26) * sit); f.Turn("paw" + id, knee + (back ? 78 : 0) * sit);
            }
            Leg("FL", 0, false); Leg("FR", Mathf.PI, false); Leg("BL", Mathf.PI, true); Leg("BR", 0, true);
            f.Turn("hips", -26 * sit + s * 7 * _chase * _go, 0, 0); f.Turn("chest", -c * 9 * _chase * _go, Mathf.Sin(t * 1.1f) * 5 * sit);
            f.Turn("head", 20 * sit - s * 5 * _go + 6 * _chase, Mathf.Sin(t * 0.9f) * 24 * sit, Mathf.Sin(t * 0.55f) * 8 * sit); float flop = (Mathf.Abs(c) * 26 + 12 * _chase) * _go; f.Turn("earL", 14 * _chase, 0, flop + 5 * fall); f.Turn("earR", 14 * _chase, 0, -flop);
            float wag = Mathf.Sin(t * (chasing ? 20 : 9)) * (chasing ? 14 : 24) * (1 - fall); f.Turn("tail1", 22 * _chase, wag * 0.4f, wag); f.Turn("tail2", 10 * _chase, 0, wag * 0.8f); f.Turn("jaw", (3 + 4 * Mathf.Sin(t * 14)) * Mathf.Max(sit, _chase) + 13 * _chase + 10 * fall);
            f.Show("angry", chasing); f.Show("calm", !chasing); f.Dizzy(tripped && _down > 0.8f, f["head"].position + new Vector3(0, 0.55f, 0));
        }
    }
}

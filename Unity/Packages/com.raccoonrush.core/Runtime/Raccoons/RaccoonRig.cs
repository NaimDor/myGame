using System;

namespace RaccoonRush.Core
{
    /// <summary>What a raccoon is doing, as the animation needs to know it. Speeds are in model metres per second.</summary>
    public struct RaccoonState
    {
        public float Speed, Turning; public int Load;
        public float StunLeft; public bool Dashing, Stuck, Splatted, Scared, Winner, Loser, Upright;
    }

    /// <summary>
    /// Moves one raccoon: from what it is doing to where every bone is. For looks only, and free of Unity, so it can be tested and previewed.
    /// Runs on four legs with empty paws, and on two when carrying loot.
    /// </summary>
    public sealed class RaccoonRig
    {
        public const int BoneCount = 35;
        const int Pelvis = 0, Chest = 1, Neck = 2, Head = 3, Legs = 4, Tail = 16, Ears = 21, Lids = 23, Mouth = 25, Scarf = 26, Ends = 27;

        /// <summary>A bone's place in the raccoon's own space. Its Z axis runs along the bone.</summary>
        public struct Bone { public Vec3 Pos, Scale; public Quat Rot; }

        public readonly Bone[] Bind = new Bone[BoneCount], Bones = new Bone[BoneCount];
        /// <summary>Squash and stretch, and the spin of the dance, for the whole body.</summary>
        public Vec3 Stretch { get; private set; } = new Vec3(1, 1, 1);
        public float Spin { get; private set; }
        public Vec3 LootPos { get; private set; } public Quat LootRot { get; private set; } = Quat.Identity;
        public bool Dizzy { get; private set; }
        public Vec3 HeadTop => Bones[Head].Pos + _headTurn * new Vec3(0, (_d.HeadHeight + 0.17f) * _d.HeadScale, 0);

        readonly RaccoonModel _d; readonly Joints _bind, _two = new Joints(), _run = new Joints(), _creep = new Joints(), _four = new Joints(), _now = new Joints(), _shown = new Joints(), _from = new Joints();
        readonly Vec3[] _aim0 = new Vec3[BoneCount]; readonly float[] _len0 = new float[BoneCount]; readonly Quat[] _turn = new Quat[BoneCount]; readonly Quat[] _frame0 = new Quat[BoneCount];
        readonly SoftItem[] _ends = new SoftItem[2]; readonly (Vec3, float)[] _body = new (Vec3, float)[5]; Quat _headTurn = Quat.Identity;
        float _phase, _time, _upright, _stunned, _throw = 9, _hop = 9, _grab = 9, _still, _blinkIn = 2, _blink = 9, _look, _lookGoal, _lookIn = 1, _lean, _speed, _dash, _fade = 9; int _doing; bool _wasStunned, _cut, _started; uint _rng;

        public RaccoonRig(RaccoonModel model, uint seed = 1)
        {
            _d = model; _rng = seed * 2654435761u + 1; _bind = Joints.FromBind(model.Bind, model.BindLean); _phase = Rand() * 6; _time = Rand() * 9; _blinkIn = 1 + 3 * Rand();
            for (int i = 0; i < BoneCount; i++) _turn[i] = Quat.Identity;
            Solve(_bind, true);
            for (int i = 0; i < BoneCount; i++) 
            {
                // The bone's Z axis must follow its aim. Going from art to game space mirrors things, so build it from the mirrored aim.
                _frame0[i] = Quat.Between(new Vec3(0, 0, 1), RaccoonModel.ToGame(_aim0[i])); Bones[i] = Bind[i] = new Bone { Pos = RaccoonModel.ToGame(_at[i]), Rot = _frame0[i], Scale = new Vec3(1, 1, 1) };
            }
            for (int e = 0; e < 2; e++)
            {
                float len = (model.Bind[Joints.BindCount - 10 + e * 5] - model.Bind[Joints.BindCount - 9 + e * 5]).Length * 4;
                _ends[e] = SoftItem.Rope(new Vec3(0, 0, 0), new Vec3(0, -len, 0.01f), 5, 0.012f, 0.012f, "ffffff", 7f, 0, damping: 0.975f);
            }
        }

        float Rand() { _rng ^= _rng << 13; _rng ^= _rng >> 17; _rng ^= _rng << 5; return (_rng & 0xffffff) / 16777216f; }
        static float Sin(float a) => (float)Math.Sin(a);
        static float Cos(float a) => (float)Math.Cos(a);
        static float Clamp(float x) => x < 0 ? 0 : x > 1 ? 1 : x;
        static float Ease(float t) { t = Clamp(t); return t * t * (3 - 2 * t); }
        static float Mix(float a, float b, float t) => a + (b - a) * t;
        static float Toward(float a, float b, float step) => a < b ? Math.Min(b, a + step) : Math.Max(b, a - step);
        static float Bump(float t, float at, float width) => Math.Max(0, 1 - Math.Abs(t - at) / width);
        static Vec3 V(float x, float y, float z) => new Vec3(x, y, z);
        /// <summary>Smooth value through keys.</summary>
        static Vec3 Keys(float t, params (float at, Vec3 v)[] k)
        {
            if (t <= k[0].at) return k[0].v;
            for (int i = 1; i < k.Length; i++) if (t <= k[i].at) return Vec3.Lerp(k[i - 1].v, k[i].v, Ease((t - k[i - 1].at) / (k[i].at - k[i - 1].at)));
            return k[k.Length - 1].v;
        }
        static float Keys(float t, params (float at, float v)[] k)
        {
            if (t <= k[0].at) return k[0].v;
            for (int i = 1; i < k.Length; i++) if (t <= k[i].at) return Mix(k[i - 1].v, k[i].v, Ease((t - k[i - 1].at) / (k[i].at - k[i - 1].at)));
            return k[k.Length - 1].v;
        }

        public void Throw() { _throw = 0; _cut = true; }
        public void Hop() { _hop = 0; _cut = true; }
        public void Grab() { _grab = 0; _cut = true; }

        /// <summary>Moves on by dt seconds. World is where the raccoon's body stands, for the scarf's own physics.</summary>
        public void Update(in RaccoonState s, float dt, Pose world)
        {
            dt = Math.Min(Math.Max(dt, 0), 0.1f); _time += dt; _throw += dt; _hop += dt; _grab += dt; _blink += dt; bool stunned = s.StunLeft > 0;
            if (stunned && !_wasStunned) _stunned = 0; _wasStunned = stunned; if (stunned) _stunned += dt;
            _speed = Mix(_speed, s.Speed, 1 - (float)Math.Exp(-14 * dt)); _lean = Mix(_lean, Math.Max(-1, Math.Min(1, s.Turning * 0.12f)), 1 - (float)Math.Exp(-9 * dt)); _dash = Toward(_dash, s.Dashing ? 1 : 0, dt * 9);
            int doing = stunned ? 1 : s.Winner ? 2 : s.Loser ? 3 : s.Stuck ? 4 : 0; if (doing != _doing || _cut) { _from.Mix(_shown, _shown, 0); _fade = _started ? 0 : 9; } _doing = doing; _cut = false; _fade += dt;
            _still = _speed < 0.25f ? _still + dt : 0; bool party = s.Winner || s.Loser;
            bool two = s.Load > 0 || stunned || party || s.Stuck || s.Upright || _throw < 0.42f || _hop < 0.5f || _still > 1.2f;
            _upright = Toward(_upright, two ? 1 : 0, dt / (stunned ? 0.08f : _throw < 0.42f ? 0.10f : 0.22f)); float up = Ease(_upright);

            // Steps follow the ground, up to a pace the eye can still read.
            float stride = s.Load > 0 || _upright > 0.5f ? 0.75f : _speed < 2.4f ? 0.62f : 1.45f; _phase += Math.Min(_speed / stride, s.Load > 0 ? 3.0f : 3.3f) * 2 * (float)Math.PI * dt; if (_phase > 6283) _phase -= 6283.185f;

            if ((_blinkIn -= dt) <= 0) { _blinkIn = 1.5f + 3 * Rand(); _blink = 0; }
            if ((_lookIn -= dt) <= 0) { _lookIn = 0.8f + 1.6f * Rand(); _lookGoal = _still > 0.4f ? (Rand() - 0.5f) * 1.3f : 0; }
            if (_speed > 0.4f) _lookGoal = 0; _look = Mix(_look, _lookGoal, 1 - (float)Math.Exp(-7 * dt));

            float ears = 0, lid = _d.Lid, squash = 0; bool open = _d.OpenMouth; Spin = 0; Dizzy = false;
            if (up > 0) Upright(s, stunned, ref ears, ref lid, ref squash, ref open);
            if (up < 1)
            {
                float run = Ease((_speed - 1.6f) / 1.6f), low = Ease(_speed / 0.8f) * 0.8f;
                if (run < 1) _creep.Creep(_d, _phase, Ease(_speed / 0.6f), low, _look, _time);
                if (run > 0) _run.Gallop(_d, _phase, 1 + 0.25f * Clamp((_speed - 4) / 4), _lean * 0.35f);
                Joints four = run <= 0 ? _creep : run >= 1 ? _run : _four; if (four == _four) _four.Mix(_creep, _run, run);
                ears += (1 - up) * (0.12f + 0.16f * run + 0.14f * run * Sin(_phase + 2.2f)); squash -= (1 - up) * _dash * 0.10f;
                if (up <= 0) Copy(four); else _now.Mix(four, _two, up);
                if (up > 0 && up < 1) squash += 0.10f * Sin(up * (float)Math.PI) * (two ? -1 : 1);
            }
            else Copy(_two);
            Bank(_lean * (0.10f + 0.16f * Clamp(_speed / 5)));

            if (s.Splatted) { lid = 1.2f; _now.HeadTurn = _now.HeadTurn * Quat.Euler(0, 0, 0.30f * Sin(_time * 26)); }
            if (s.Scared && !stunned) { ears += 0.30f; lid = Math.Min(lid, 0) - 0.05f; open = true; }
            lid += 1.25f * Bump(_blink, 0.07f, 0.07f);

            // A move that interrupts another starts from wherever the body was.
            if (_fade < 0.12f) { _four.Mix(_from, _now, Ease(_fade / 0.12f)); Copy(_four); }
            _shown.Mix(_now, _now, 0); _started = true;
            Solve(_now, false); Face(ears, lid, open); Stretch = V(1 + squash * 0.55f, 1 - squash, 1 + squash * 0.55f + _dash * 0.22f);
            for (int i = 0; i < Ends; i++) Place(i);
            _headTurn = RaccoonModel.ToGame(_now.HeadTurn); LootSpot(); ScarfEnds(world, dt);
        }

        void Copy(Joints from) => _now.Mix(from, from, 0);

        // ---------- everything done on two legs
        void Upright(in RaccoonState s, bool stunned, ref float ears, ref float lid, ref float squash, ref bool open)
        {
            var p = new Joints.Two { HeadFollow = 0.35f }; float move = Ease(_speed / 0.8f), a = _phase, quick = Clamp((_speed - 2) / 4); float lg = 0.47f * _d.Leg;
            if (stunned) { Tumble(s.StunLeft, lg, ref ears, ref lid, ref squash, ref open); return; }
            if (s.Winner) { Dance(ref ears, ref lid, ref squash, ref open); return; }

            // Standing about, or walking with an armful. Weight shifts from foot to foot.
            Joints.Step(a / 6.2831853f, 0.155f + 0.07f * quick, 0.075f + 0.03f * quick, 0.5f, out float ly, out float lz); Joints.Step(a / 6.2831853f + 0.5f, 0.155f + 0.07f * quick, 0.075f + 0.03f * quick, 0.5f, out float ry, out float rz);
            float idle = 1 - move, breath = Sin(_time * 3.1f), weight = Clamp(s.Load / 8f);
            p.X = move * 0.032f * Cos(a + 0.3f) + idle * 0.014f * Sin(_time); p.Z = move * (0.026f * Math.Abs(Sin(a + 0.2f)) - 0.012f) + idle * 0.004f * breath; p.Crouch = 0.015f + move * 0.03f + weight * 0.035f;
            p.Lean = move * (0.03f * Sin(a * 2) + 0.10f * quick) - (s.Load > 0 ? 0.13f + 0.07f * weight : 0); p.Side = -0.15f * move * Cos(a + 0.3f) + idle * 0.05f * Sin(_time); p.Twist = 0.10f * move * Sin(a) + idle * 0.10f * _look;
            p.FootL = V(0, ly * move, lz * move); p.FootR = V(0, ry * move, rz * move); p.PitchL = -3.5f * lz * move; p.PitchR = -3.5f * rz * move;
            p.HeadTurn = V(0.05f + 0.04f * move * Sin(a * 2 + 1) + idle * 0.02f * breath, 0.13f * move * Cos(a - 0.4f) - idle * 0.10f * _look, 0.06f * move * Sin(a) + _look * idle); p.Sway = -0.30f * move * Cos(a - 0.5f) + idle * 0.22f * Sin(_time * 1.9f); p.Lift = 0.05f * move * Sin(a * 2) + idle * 0.04f * Sin(_time * 1.3f);
            ears += 0.08f * move * Sin(a * 2) + idle * 0.10f * Bump(_time % 3.7f, 1, 0.12f);
            if (s.Load > 0)
            {
                p.HandL = V(-0.150f, -0.245f, -0.085f); p.HandR = V(0.150f, -0.245f, -0.085f);
                float g = 1 - Ease(_grab / 0.30f); if (g > 0) { p.Crouch += 0.10f * g; p.Lean += 0.30f * g; squash += 0.07f * g; }
            }
            else if (move > 0.01f) { p.HandL = V(-0.22f, -0.10f - 0.10f * Sin(a), -0.20f); p.HandR = V(0.22f, -0.10f + 0.10f * Sin(a), -0.20f); }
            if (s.Loser) { p.Lean += 0.22f; p.Crouch += 0.05f; p.HeadTurn += V(0.42f, 0, 0.25f * Sin(_time * 1.6f)); p.Lift = -0.5f; p.HandL = V(-0.17f, -0.08f, -0.30f); p.HandR = V(0.17f, -0.08f, -0.30f); ears += 0.55f; lid = Math.Max(lid, 0.62f); }

            if (s.Stuck)     // paws are glued down: strain, wobble, flap
            {
                float w = _time * 15; p.Lean = 0.22f * Sin(w * 0.5f); p.Side = 0.20f * Sin(w * 0.5f + 1); p.Crouch = 0.05f + 0.03f * Sin(w); p.FootL = p.FootR = V(0, 0, 0); p.PitchL = p.PitchR = 0; open = true;
                if (s.Load == 0) { p.HandL = V(-0.36f, -0.08f, 0.10f + 0.16f * Sin(w)); p.HandR = V(0.36f, -0.08f, 0.10f - 0.16f * Sin(w)); }
            }
            if (_throw < 0.60f)
            {
                float t = 0.36f + _throw * 0.75f; p.Twist = Keys(t, (0.36f, 0.62f), (0.42f, 0.66f), (0.52f, -0.50f), (0.66f, -0.55f), (0.81f, 0)); p.Lean += Keys(t, (0.36f, -0.18f), (0.42f, -0.20f), (0.54f, 0.36f), (0.70f, 0.26f), (0.81f, 0));
                p.HandR = Keys(t, (0.36f, V(0.27f, 0.20f, 0.20f)), (0.42f, V(0.27f, 0.22f, 0.22f)), (0.50f, V(0.12f, -0.36f, 0.17f)), (0.62f, V(-0.06f, -0.28f, -0.20f)), (0.81f, V(0.20f, -0.18f, -0.14f)));
                p.HandL = Keys(t, (0.36f, V(-0.24f, -0.30f, 0.06f)), (0.42f, V(-0.24f, -0.30f, 0.07f)), (0.54f, V(-0.25f, 0.10f, -0.16f)), (0.81f, V(-0.20f, -0.18f, -0.14f)));
                p.HeadTurn += V(-0.2f * p.Lean, 0, -p.Twist * 0.75f); p.Sway -= 0.5f * p.Twist; open = t > 0.42f && t < 0.72f || open;
                float leg = Keys(t, (0.36f, 0.4f), (0.48f, 1), (0.70f, 1), (0.81f, 0)) * (1 - move); p.FootL += V(0, -0.20f * leg, 0); p.Crouch += 0.04f * leg;
            }
            if (_hop < 0.55f)     // loot banked
            {
                float h = Sin(Clamp(_hop / 0.40f) * (float)Math.PI); p.Z += 0.24f * h; p.FootL += V(0, 0, 0.24f * h); p.FootR += V(0, 0, 0.24f * h); p.PitchL = p.PitchR = -0.5f * h; p.HandL = V(-0.34f, -0.12f, -0.1f + 0.44f * h); p.HandR = V(0.34f, -0.12f, -0.1f + 0.44f * h);
                squash += -0.12f * h + 0.16f * Bump(_hop, 0.44f, 0.08f); open = true; lid += 0.9f * h; p.Lift += 0.4f * h;
            }
            _two.Stand(_d, p);
        }

        /// <summary>Feet fly up, a proper thump, sitting dazed, then back up.</summary>
        void Tumble(float left, float lg, ref float ears, ref float lid, ref float squash, ref bool open)
        {
            const float fall = 0.30f; float u = Clamp(_stunned / fall), v = Math.Max(0, _stunned - fall) * 24, bo = v > 0 ? (float)Math.Exp(-v * 0.16f) * Math.Abs(Sin(v * 0.52f)) : 0, w = Math.Min(1, v / 6), a = v * 0.42f;
            var p = new Joints.Two { HeadFollow = 0.45f, Y = 0.16f * Ease(u) };
            p.Z = Keys(u, (0, 0), (0.35f, 0.10f), (0.60f, 0.05f), (1, -(lg + 0.05f - 0.165f))) + 0.20f * bo; p.Lean = Keys(u, (0, 0), (0.5f, -0.95f), (0.75f, -0.95f), (1, -0.42f)) - 0.22f * bo; p.Side = 0.05f * Sin(a) * w;
            p.FootL = Keys(u, (0, V(0, -0.1f, 0)), (0.4f, V(-0.06f, -0.62f, 0.52f)), (0.7f, V(-0.06f, -0.62f, 0.46f)), (1, V(-0.07f, -0.40f, 0.02f))) + V(-0.02f, 0.02f, 0.30f) * bo; p.PitchL = -0.95f * Ease(u / 0.4f) - 0.1f * bo;
            p.FootR = Keys(u, (0, V(0, -0.16f, 0.02f)), (0.45f, V(0.08f, -0.58f, 0.72f)), (0.7f, V(0.08f, -0.60f, 0.56f)), (1, V(0.09f, -0.38f, 0.02f))) + V(0.03f, 0.02f, 0.36f) * bo; p.PitchR = -0.95f * Ease(u / 0.45f) - 0.1f * bo;
            p.HandL = Keys(u, (0, V(-0.24f, -0.1f, -0.2f)), (0.35f, V(-0.36f, -0.05f, 0.24f)), (0.7f, V(-0.36f, 0.05f, 0.22f)), (1, V(-0.27f, 0.16f, -0.24f))); p.HandR = Keys(u, (0, V(0.24f, -0.1f, -0.2f)), (0.4f, V(0.36f, -0.08f, 0.26f)), (0.7f, V(0.36f, 0.05f, 0.24f)), (1, V(0.27f, 0.16f, -0.24f)));
            p.HeadTurn = v > 0 ? V(0.10f + 0.20f * w * Cos(a), 0.20f * w * Sin(a), 0) : V(-0.15f * u, 0, 0); p.Lift = 0.6f * Sin(u * (float)Math.PI);
            open = true; lid = v > 0 ? 0.40f + 0.10f * Sin(a) : -0.05f; ears += v > 0 ? 0.35f : -0.1f; squash += 0.34f * Math.Max(Bump(v, 0.5f, 2.2f), 0.45f * Bump(v, 6.05f, 1.8f)) * (_stunned > fall * 0.8f ? 1 : 0); Dizzy = v > 4;
            _two.Stand(_d, p);
            if (left < 0.22f) { var q = new Joints.Two { HeadFollow = 0.35f, Crouch = 0.05f }; _four.Stand(_d, q); _now.Mix(_two, _four, Ease(1 - left / 0.22f)); _two.Mix(_now, _now, 0); Dizzy = false; }
        }

        void Dance(ref float ears, ref float lid, ref float squash, ref bool open)
        {
            float t = _time / 1.83f; t -= (float)Math.Floor(t); float a = t * 6.2831853f, b = Math.Abs(Sin(a * 2)), s = Sin(a * 2), jump = t > 0.75f ? Math.Max(0, Sin((t - 0.75f) * 4 * (float)Math.PI)) : 0, q = t < 0.75f ? 1 : 1 - Sin((t - 0.75f) * 4 * (float)Math.PI);
            var p = new Joints.Two { HeadFollow = 0.35f, X = 0.095f * s * q, Z = 0.045f * b + 0.32f * jump, Crouch = 0.085f * q * (1 - b) + 0.01f, Side = 0.27f * s * q, Twist = 0.40f * Sin(a * 2 + 0.6f) * q, Sway = -0.75f * s * q, Lift = 0.15f * b + 0.5f * jump };
            p.FootL = V(0, 0, 0.055f * Math.Max(0, s) * q + 0.32f * jump); p.FootR = V(0, 0, 0.055f * Math.Max(0, -s) * q + 0.32f * jump); p.PitchL = -0.5f * Math.Max(0, s) * q - 0.5f * jump; p.PitchR = -0.5f * Math.Max(0, -s) * q - 0.5f * jump;
            p.HandL = Vec3.Lerp(V(-0.36f, -0.10f, 0.28f), V(-0.34f, -0.17f, 0.02f + 0.30f * (0.5f + 0.5f * s)), q); p.HandR = Vec3.Lerp(V(0.36f, -0.10f, 0.28f), V(0.34f, -0.17f, 0.02f + 0.30f * (0.5f - 0.5f * s)), q);
            p.HeadTurn = V(-0.03f - 0.10f * jump, -0.30f * s * q, 0.12f * s * q); ears -= 0.12f * b; squash += 0.09f * q * (1 - b) - 0.12f * jump + 0.16f * Bump(t, 0.985f, 0.03f) + 0.10f * Bump(t, 0.735f, 0.03f);
            if (t > 0.28f && t < 0.47f || jump > 0.35f) lid = 1.2f; open = true; Spin = 6.2831853f * Ease((t - 0.77f) / 0.21f); _two.Stand(_d, p);
        }

        /// <summary>Leans the body into a turn, feet staying on the ground.</summary>
        void Bank(float lean)
        {
            if (Math.Abs(lean) < 0.001f) return; Vec3 L(Vec3 p) => new Vec3(p.X + lean * p.Z, p.Y, p.Z);
            _now.Pelvis = L(_now.Pelvis); _now.Mid = L(_now.Mid); _now.Chest = L(_now.Chest); _now.Neck = L(_now.Neck); _now.Head = L(_now.Head); _now.HeadTurn = Quat.Euler(0, lean * 0.6f, 0) * _now.HeadTurn;
            for (int i = 0; i < 16; i++) _now.Limbs[i] = L(_now.Limbs[i]); for (int i = 0; i < 6; i++) _now.Tail[i] = L(_now.Tail[i]);
        }

        // ---------- from joints to bones
        readonly Vec3[] _at = new Vec3[BoneCount]; readonly Vec3[] _size = new Vec3[BoneCount];

        /// <summary>Points a bone from a to b, turning it as little as possible from how its parent carries it.</summary>
        void Along(int i, Vec3 a, Vec3 b, Quat parent, bool bind)
        {
            Vec3 d = b - a; float len = Math.Max(d.Length, 1e-4f); _at[i] = a;
            if (bind) { _aim0[i] = d * (1 / len); _len0[i] = len; _size[i] = V(1, 1, 1); return; }
            _turn[i] = Quat.Between(parent * _aim0[i], d) * parent; _size[i] = V(1, 1, len / _len0[i]);
        }

        void Fixed(int i, Vec3 at, Quat turn, bool bind) { _at[i] = at; _turn[i] = turn; _size[i] = V(1, 1, 1); if (bind) { _aim0[i] = V(0, 0, 1); _len0[i] = 1; } }

        void Solve(Joints j, bool bind)
        {
            Quat torso = bind ? Quat.Identity : Quat.Euler(j.Turn) * Quat.Euler(_bind.Turn).Inverse;
            Along(Pelvis, j.Pelvis, j.Mid, torso, bind); Along(Chest, j.Mid, j.Chest, torso, bind); Along(Neck, j.Chest, j.Neck, _turn[Chest], bind); Fixed(Head, j.Head, j.HeadTurn, bind);
            for (int l = 0; l < 4; l++) for (int k = 0; k < 3; k++) Along(Legs + l * 3 + k, j.Limbs[l * 4 + k], j.Limbs[l * 4 + k + 1], k > 0 ? _turn[Legs + l * 3 + k - 1] : _turn[l < 2 ? Pelvis : Chest], bind);
            for (int k = 0; k < 5; k++) Along(Tail + k, j.Tail[k], j.Tail[k + 1], k > 0 ? _turn[Tail + k - 1] : _turn[Pelvis], bind);
            float w = j.Four; Fixed(Scarf, j.Neck * (1 - 0.42f * w) + j.Chest * (0.42f * w) + V(0, 0, bind ? 0 : 0.012f * w), bind ? Quat.Identity : Quat.Euler(0.10f + 0.75f * w + 0.6f * j.Turn.X * (1 - w), j.Turn.Y * (1 - w), 0), bind);
            if (!bind) { float g = (1 + 0.25f * w) / 1.05f; _size[Scarf] = V(g, g, g); return; }
            for (int s = 0; s < 2; s++) { Fixed(Ears + s, _d.Bind[27 + s], Quat.Identity, true); Fixed(Lids + s, _d.Bind[29 + s], Quat.Identity, true); }
            Fixed(Mouth, _d.Bind[31], Quat.Identity, true);
            for (int e = 0; e < 2; e++) for (int k = 0; k < 4; k++) Along(Ends + e * 4 + k, _d.Bind[Joints.BindCount - 10 + e * 5 + k], _d.Bind[Joints.BindCount - 9 + e * 5 + k], Quat.Identity, true);
        }

        void Face(float ears, float lid, bool open)
        {
            Quat h = _now.HeadTurn; Vec3 On(Vec3 p) => _now.Head + h * (p - _bind.Head);
            float edge = (float)(Math.PI / 2 - Math.Acos(Math.Max(-1, Math.Min(1, 0.80 - 1.05 * lid))));
            for (int s = 0; s < 2; s++)
            {
                int g = s * 2 - 1; Fixed(Ears + s, On(_d.Bind[27 + s]), h * Quat.Euler(-ears * 0.5f, ears * g, 0), false);
                Fixed(Lids + s, On(_d.Bind[29 + s]), h * Quat.Euler(0, _d.LidTilt * g, 0) * Quat.Euler(-edge, 0, 0), false);
            }
            Fixed(Mouth, On(_d.Bind[31]), h, false); if (!open) _size[Mouth] = V(0.02f, 0.02f, 0.02f);
        }

        void Place(int i) => Bones[i] = new Bone { Pos = RaccoonModel.ToGame(_at[i]), Rot = RaccoonModel.ToGame(_turn[i]) * _frame0[i], Scale = _size[i] };

        void LootSpot()
        {
            Quat m = Quat.Euler(_now.Turn); Vec3 paws = (_now.Limbs[10] + _now.Limbs[14]) * 0.5f, front = _now.Chest + m * V(0, -0.33f, -0.10f);
            LootPos = RaccoonModel.ToGame(Vec3.Lerp(front, paws + m * V(0, -0.075f, 0.03f), 0.5f)); LootRot = RaccoonModel.ToGame(Quat.Slerp(Quat.Identity, m, 0.6f));
        }

        void ScarfEnds(Pose world, float dt)
        {
            float w = _now.Four, r = _d.ScarfRadius * _size[Scarf].X * 1.12f, scale = world.Scale;
            _body[0] = (_now.Pelvis, 0.165f * _d.Slim); _body[1] = (_now.Mid, 0.150f * _d.Slim); _body[2] = (_now.Chest, 0.140f * _d.Slim); _body[3] = (_now.Neck, 0.100f); _body[4] = (_now.Head, 0.27f * _d.HeadScale);
            for (int i = 0; i < 5; i++) _body[i] = (world.World(RaccoonModel.ToGame(_body[i].Item1)), _body[i].Item2 * scale);
            for (int e = 0; e < 2; e++)
            {
                // The knot slides from the chest round to the back of the neck as the raccoon goes down on four legs.
                float a = (float)Math.PI * (w - 0.5f) + (e == 0 ? 0.35f : 0.72f) * (1 - 2 * w); Vec3 at = RaccoonModel.ToGame(_at[Scarf] + _turn[Scarf] * V(r * Cos(a), r * Sin(a), -0.01f));
                var s = _ends[e]; s.Colliders = _body; s.Step(world.Child(at, Quat.Identity, 1), dt);
                for (int k = 0; k < 4; k++)
                {
                    int i = Ends + e * 4 + k; Vec3 p = world.Local(s.Points[k]), d = world.Local(s.Points[k + 1]) - p;
                    Bones[i] = new Bone { Pos = p, Rot = Quat.Between(RaccoonModel.ToGame(_aim0[i]), d) * _frame0[i], Scale = V(1, 1, Math.Max(0.2f, d.Length / _len0[i])) };
                }
            }
        }

        public void Kick(Vec3 velocity) { foreach (var e in _ends) e.Kick(velocity); }

        /// <summary>The body as spheres in world space, for clothes to rest on. Fresh after each Update.</summary>
        public (Vec3, float)[] Body => _body;

        /// <summary>Where something worn in this slot sits, in the raccoon's own space. Scale fits it to this character.</summary>
        public void Anchor(Slot slot, bool tip, out Vec3 pos, out Quat rot, out float scale)
        {
            scale = slot == Slot.Head ? _d.HeadScale : slot == Slot.Face ? Math.Abs(_d.Bind[29].X) / 0.20f : 1;
            Quat Turn(int b) => RaccoonModel.ToGame(_turn[b]);
            switch (slot)
            {
                case Slot.Head: rot = _headTurn; pos = Bones[Head].Pos + rot * V(0, (_d.HeadHeight * 0.92f + 0.03f) * _d.HeadScale, -0.02f); break;
                case Slot.Face: rot = _headTurn; Vec3 eyes = RaccoonModel.ToGame((_d.Bind[29] + _d.Bind[30]) * 0.5f - _bind.Head); pos = Bones[Head].Pos + rot * (eyes + V(0, 0, _d.Eye * _d.HeadScale)); break;
                case Slot.Neck: rot = Turn(Scarf); pos = Bones[Scarf].Pos; break;
                case Slot.Back: rot = RaccoonModel.ToGame(Quat.Euler(_now.Turn)); pos = Bones[Neck].Pos + rot * V(0, 0.03f, -0.13f * _d.Slim); break;
                default: int b = Tail + (tip ? 4 : 1); rot = Quat.Identity; pos = Bones[b].Pos + (Bones[b + (tip ? 0 : 1)].Pos - Bones[b].Pos) * 0.5f; break;
            }
        }
    }
}

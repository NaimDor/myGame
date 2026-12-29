using System;

namespace RaccoonRush.Core
{
    /// <summary>
    /// A raccoon's posture as joint positions, in art space (metres, Z up, facing -Y).
    /// The moves are the ones studied in tools/ArtStudies/clips.py, so the game and the preview renders agree.
    /// </summary>
    sealed class Joints
    {
        public Vec3 Pelvis, Mid, Chest, Neck, Head, Turn;       // Turn: the torso's lean, side and twist
        public Quat HeadTurn = Quat.Identity;
        public readonly Vec3[] Limbs = new Vec3[16];            // left leg, right leg, left arm, right arm; four points each
        public readonly Vec3[] Tail = new Vec3[6];
        public float Four;                                      // 0 on two legs, 1 on four

        public const int BindCount = 43;                        // joints in a model file

        static Vec3 V(float x, float y, float z) => new Vec3(x, y, z);
        static float Sin(float a) => (float)Math.Sin(a);
        static float Cos(float a) => (float)Math.Cos(a);

        public static Joints FromBind(Vec3[] b, float lean)
        {
            var j = new Joints { Pelvis = b[0], Mid = b[1], Chest = b[2], Neck = b[3], Head = b[4], Turn = V(lean, 0, 0), Four = 0.5f };
            Array.Copy(b, 5, j.Limbs, 0, 16); Array.Copy(b, 21, j.Tail, 0, 6); return j;
        }

        /// <summary>Two-bone reach from s towards t, bending towards a side. Returns the middle joint; t is pulled in when out of reach.</summary>
        static Vec3 Reach(Vec3 s, ref Vec3 t, float l1, float l2, Vec3 bend)
        {
            Vec3 v = t - s; float far = v.Length, len = Math.Min(far, (l1 + l2) * 0.995f); Vec3 u = v * (1 / Math.Max(far, 1e-6f)); t = s + u * len;
            float x = (l1 * l1 - l2 * l2 + len * len) / (2 * len), h = (float)Math.Sqrt(Math.Max(0, l1 * l1 - x * x));
            return s + u * x + (bend - u * Vec3.Dot(bend, u)).Normalized * h;
        }

        /// <summary>What a two-legged pose is made of. Feet: offset x, y, z and pitch. Hands: position in the chest's space, or null to hang.</summary>
        public struct Two
        {
            public float X, Y, Z, Lean, Side, Twist, Crouch, HeadFollow, Sway, Lift;
            public Vec3 FootL, FootR, HeadTurn; public float PitchL, PitchR; public Vec3? HandL, HandR;
        }

        public void Stand(RaccoonModel d, in Two p)
        {
            Four = 0; float s = d.Slim, lg = 0.47f * d.Leg, ar = d.Arm; Turn = V(p.Lean, p.Side, p.Twist); Quat m = Quat.Euler(Turn);
            Pelvis = V(p.X, 0.03f + p.Y, lg + 0.05f + p.Z - p.Crouch); Chest = Pelvis + m * V(0, -0.035f, 0.30f); Mid = (Pelvis + Chest) * 0.5f;
            for (int i = 0; i < 2; i++)
            {
                int g = i * 2 - 1; Vec3 f = i == 0 ? p.FootL : p.FootR; float pitch = i == 0 ? p.PitchL : p.PitchR; Vec3? h = i == 0 ? p.HandL : p.HandR;
                Vec3 hip = Pelvis + m * V(0.084f * s * g, -0.01f, -0.03f), ankle = V(0.115f * g + f.X, 0.035f + f.Y, 0.075f + f.Z), knee = Reach(hip, ref ankle, lg * 0.52f, lg * 0.52f, V(0.10f * g, -1, 0.25f));
                Limb(i, hip, knee, ankle, ankle + Quat.Euler(pitch, 0, 0) * V(0.035f * g, -0.135f, -0.040f));
                Vec3 sh = Chest + m * V(0.125f * s * g, -0.005f, 0.075f), wrist = h == null ? sh + m * (V(0.115f * g, -0.095f, -0.275f) * ar) : Chest + m * h.Value;
                Vec3 elbow = Reach(sh, ref wrist, 0.190f * ar, 0.170f * ar, m * V(0.45f * g, 0.8f, -0.45f));
                Limb(i + 2, sh, elbow, wrist, wrist + ((wrist - elbow).Normalized + m * V(-0.10f * g, -0.25f, 0)).Normalized * 0.09f);
            }
            Neck = Chest + m * V(0, -0.005f, 0.13f); Quat follow = Quat.Euler(Turn * p.HeadFollow);
            Head = Neck + m * V(0, -0.010f, 0.04f) + follow * V(0, -0.025f, 0.04f + 0.255f * d.HeadScale); HeadTurn = follow * Quat.Euler(p.HeadTurn);
            Tail[0] = Pelvis + m * V(0, 0.12f, -0.02f);
            for (int k = 1; k < 6; k++)
            {
                Vec3 q = Quat.Euler(-p.Lift * 0.20f * k, 0, p.Sway * (0.4f + 0.18f * k)) * (Curl[k] * d.Tail); q = Tail[0] + Quat.Euler(p.Lean * 0.4f, 0, 0) * q; Tail[k] = V(q.X, q.Y, Math.Max(q.Z, 0.10f));
            }
        }
        static readonly Vec3[] Curl = { V(0, 0, 0), V(0.07f, 0.17f, -0.05f), V(0.25f, 0.30f, 0.03f), V(0.43f, 0.33f, 0.27f), V(0.47f, 0.27f, 0.56f), V(0.36f, 0.20f, 0.78f) };

        void Limb(int i, Vec3 a, Vec3 b, Vec3 c, Vec3 e) { Limbs[i * 4] = a; Limbs[i * 4 + 1] = b; Limbs[i * 4 + 2] = c; Limbs[i * 4 + 3] = e; }

        Vec3 Spine(float y, float up, float x, float z, float arch, float pitch) =>
            V(x, y * Cos(pitch) - up * Sin(pitch), z + arch * (1 - (y / 0.24f) * (y / 0.24f)) + y * Sin(pitch) + up * Cos(pitch));

        /// <summary>The gallop. Phase runs from 0 to 2 pi each stride; reach stretches the steps at speed.</summary>
        public void Gallop(RaccoonModel d, float ph, float reach, float look)
        {
            Four = 1; Turn = V(1.35f, 0, 0); float s = d.Slim, lg = 0.36f * d.Leg, up = Math.Max(0, -Cos(ph)) * 0.085f, z = lg + 0.10f + 0.020f * Sin(ph * 2) + up, len = 0.235f * (1 + 0.10f * Sin(ph + 0.3f)), pt = 0.13f * Sin(ph + 1.3f), bn = 0.050f * Sin(ph + 3.4f);
            Pelvis = Spine(len, 0, 0, z, bn, pt); Chest = Spine(-len, 0, 0, z, bn, pt); Mid = Spine(0, 0.02f, 0, z, bn, pt); float a = 0.30f * d.Leg * reach;
            for (int i = 0; i < 2; i++)
            {
                int g = i * 2 - 1; float q = ph - (i == 1 ? 0.50f : 0), p = q + 0.15f, f = Math.Max(0, Sin(p));
                Vec3 sh = Spine(-len - 0.06f, -0.03f, 0.085f * s * g, z, bn, pt), t = V(0.085f * g, sh.Y - 0.05f + a * Cos(p), 0.050f + up * 0.9f + f * 0.17f), el = Reach(sh, ref t, lg * 0.60f, lg * 0.62f, V(0, 1, -0.1f));
                Limb(i + 2, sh, el, t, t + V(0.02f * g, -1 + (Cos(p) > 0 ? 0.75f * f : 0), -0.18f - 0.8f * f).Normalized * 0.09f);
                p = q + (float)Math.PI * 1.02f; f = Math.Max(0, Sin(p)); float k = Math.Max(0, Cos(p));
                Vec3 hp = Spine(len + 0.01f, -0.02f, 0.088f * s * g, z, bn, pt); t = V(0.095f * g, hp.Y + 0.03f + a * 1.05f * Cos(p), 0.085f + up * 0.9f + f * 0.16f); Vec3 kn = Reach(hp, ref t, lg * 0.62f, lg * 0.62f, V(0.15f * g, -1, 0.1f));
                Limb(i, hp, kn, t, t + V(0.02f * g, -1 + 0.75f * k * f, -0.35f - 0.7f * k).Normalized * 0.125f);
            }
            Neck = Spine(-len - 0.15f, 0.10f, 0, z, bn, pt); Head = Neck + V(0, -0.150f * d.HeadScale - 0.02f, 0.170f * d.HeadScale + 0.012f * Sin(ph + 0.8f)); HeadTurn = Quat.Euler(-0.05f - pt * 0.35f, 0, look);
            Tail[0] = Spine(len + 0.15f, 0.03f, 0, z, bn, pt);
            for (int k = 1; k < 6; k++) Tail[k] = Tail[0] + V(0, 0.172f * k * d.Tail, 0.030f * k + 0.050f * (float)Math.Pow(k * 0.8f, 0.8f) * Sin(ph + 0.9f - 0.5f * k));
        }

        /// <summary>The low, careful walk on four legs. With move at 0 the raccoon stands still.</summary>
        public void Creep(RaccoonModel d, float a, float move, float low, float look, float time)
        {
            Four = 1; Turn = V(1.35f, 0, 0); float s = d.Slim, lg = 0.36f * d.Leg, pt = -0.05f * low + 0.025f * move * Sin(a * 2 + 1), bn = 0.02f * move * Sin(a * 2) + 0.004f * Sin(time * 3), z = lg + 0.09f - 0.095f * low + 0.010f * move * Sin(a * 2); const float len = 0.235f;
            Pelvis = Spine(len, 0, 0, z, bn, pt); Chest = Spine(-len, 0, 0, z, bn, pt); Mid = Spine(0, 0.02f, 0, z, bn, pt); float t0 = a / (2 * (float)Math.PI);
            for (int i = 0; i < 2; i++)
            {
                int g = i * 2 - 1; Step(t0 + (i == 0 ? 0.25f : 0.75f), 0.20f, 0.085f, 0.72f, out float dy, out float dz); dy *= move; dz *= move;
                Vec3 sh = Spine(-len - 0.06f, -0.03f, 0.085f * s * g, z, bn, pt), t = V(0.085f * g, -len - 0.11f + dy, 0.050f + dz), el = Reach(sh, ref t, lg * 0.60f, lg * 0.62f, V(0, 1, -0.1f));
                Limb(i + 2, sh, el, t, t + V(0.02f * g, -1, -0.15f - dz * 6).Normalized * 0.09f);
                Step(t0 + (i == 0 ? 0 : 0.5f), 0.20f, 0.085f, 0.72f, out dy, out dz); dy *= move; dz *= move;
                Vec3 hp = Spine(len + 0.01f, -0.02f, 0.088f * s * g, z, bn, pt); t = V(0.095f * g, len + 0.06f + dy, 0.085f + dz); Vec3 kn = Reach(hp, ref t, lg * 0.62f, lg * 0.62f, V(0.15f * g, -1, 0.1f));
                Limb(i, hp, kn, t, t + V(0.02f * g, -1, -0.35f - dz * 6).Normalized * 0.125f);
            }
            Neck = Spine(-len - 0.15f, 0.10f, 0, z, bn, pt); Head = Neck + V(0, -0.150f * d.HeadScale - 0.02f, 0.170f * d.HeadScale - 0.085f * low + 0.012f * move * Sin(a * 2)); HeadTurn = Quat.Euler(-0.10f * low, 0.06f * Sin(a) * move, look);
            Tail[0] = Spine(len + 0.15f, 0.03f, 0, z, bn, pt);
            for (int k = 1; k < 6; k++)
                Tail[k] = Tail[0] + V((0.035f * move + 0.030f) * k * Sin(a * move + time * 1.7f * (1 - move) - 0.5f * k), 0.180f * k * d.Tail, 0.045f * k - 0.075f * low * k + 0.05f * (float)Math.Pow(Math.Max(0, k - 2), 1.2f));
        }

        /// <summary>One foot of a walk: slides back on the ground, then swings forward.</summary>
        public static void Step(float q, float reach, float lift, float grounded, out float y, out float z)
        {
            q -= (float)Math.Floor(q); if (q < grounded) { y = -reach + 2 * reach * q / grounded; z = 0; return; }
            float r = (q - grounded) / (1 - grounded); y = reach - 2 * reach * (r * r * (3 - 2 * r)); z = lift * Sin((float)Math.PI * r);
        }

        /// <summary>This pose becomes a mix of a and b.</summary>
        public void Mix(Joints a, Joints b, float t)
        {
            Pelvis = Vec3.Lerp(a.Pelvis, b.Pelvis, t); Mid = Vec3.Lerp(a.Mid, b.Mid, t); Chest = Vec3.Lerp(a.Chest, b.Chest, t); Neck = Vec3.Lerp(a.Neck, b.Neck, t); Head = Vec3.Lerp(a.Head, b.Head, t);
            Turn = Vec3.Lerp(a.Turn, b.Turn, t); HeadTurn = Quat.Slerp(a.HeadTurn, b.HeadTurn, t); Four = a.Four + (b.Four - a.Four) * t;
            for (int i = 0; i < 16; i++) Limbs[i] = Vec3.Lerp(a.Limbs[i], b.Limbs[i], t);
            for (int i = 0; i < 6; i++) Tail[i] = Vec3.Lerp(a.Tail[i], b.Tail[i], t);
        }
    }
}

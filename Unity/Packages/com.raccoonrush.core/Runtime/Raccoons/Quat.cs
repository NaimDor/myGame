using System;

namespace RaccoonRush.Core
{
    /// <summary>A rotation. Same component order and meaning as Unity's Quaternion.</summary>
    public readonly struct Quat
    {
        public readonly float X, Y, Z, W;
        public Quat(float x, float y, float z, float w) { X = x; Y = y; Z = z; W = w; }
        public static readonly Quat Identity = new Quat(0, 0, 0, 1);
        public Quat Inverse => new Quat(-X, -Y, -Z, W);

        public static Quat operator *(Quat a, Quat b) => new Quat(
            a.W * b.X + a.X * b.W + a.Y * b.Z - a.Z * b.Y, a.W * b.Y - a.X * b.Z + a.Y * b.W + a.Z * b.X,
            a.W * b.Z + a.X * b.Y - a.Y * b.X + a.Z * b.W, a.W * b.W - a.X * b.X - a.Y * b.Y - a.Z * b.Z);
        public static Vec3 operator *(Quat q, Vec3 v)
        {
            var u = new Vec3(q.X, q.Y, q.Z); Vec3 t = Vec3.Cross(u, v) * 2; return v + t * q.W + Vec3.Cross(u, t);
        }

        Quat Unit() { float n = (float)Math.Sqrt(X * X + Y * Y + Z * Z + W * W); return n < 1e-9f ? Identity : new Quat(X / n, Y / n, Z / n, W / n); }

        /// <summary>Turns about X first, then Y, then Z.</summary>
        public static Quat Euler(float x, float y, float z)
        {
            Quat One(float a, float ax, float ay, float az) { float s = (float)Math.Sin(a / 2); return new Quat(ax * s, ay * s, az * s, (float)Math.Cos(a / 2)); }
            return One(z, 0, 0, 1) * One(y, 0, 1, 0) * One(x, 1, 0, 0);
        }
        public static Quat Euler(Vec3 v) => Euler(v.X, v.Y, v.Z);

        /// <summary>The smallest turn that takes direction a to direction b.</summary>
        public static Quat Between(Vec3 a, Vec3 b)
        {
            a = a.Normalized; b = b.Normalized; float d = Vec3.Dot(a, b);
            if (d < -0.9999f) { Vec3 n = Vec3.Cross(a, Math.Abs(a.X) < 0.9f ? new Vec3(1, 0, 0) : new Vec3(0, 1, 0)).Normalized; return new Quat(n.X, n.Y, n.Z, 0); }
            Vec3 c = Vec3.Cross(a, b); return new Quat(c.X, c.Y, c.Z, 1 + d).Unit();
        }

        public static Quat Slerp(Quat a, Quat b, float t)   // close enough to a true slerp for poses, and never flips
        {
            float s = a.X * b.X + a.Y * b.Y + a.Z * b.Z + a.W * b.W < 0 ? -t : t, r = 1 - t;
            return new Quat(a.X * r + b.X * s, a.Y * r + b.Y * s, a.Z * r + b.Z * s, a.W * r + b.W * s).Unit();
        }
    }
}

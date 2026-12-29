using System;

namespace RaccoonRush.Core
{
    /// <summary>Position on the floor plane, in metres.</summary>
    public readonly struct Vec2
    {
        public readonly float X, Y;
        public Vec2(float x, float y) { X = x; Y = y; }
        public static readonly Vec2 Zero = new Vec2(0, 0);
        public float Length => (float)Math.Sqrt(X * X + Y * Y);
        public Vec2 Normalized { get { float l = Length; return l < 1e-5f ? Zero : new Vec2(X / l, Y / l); } }
        /// <summary>Same direction, length capped at 1: analogue stick input.</summary>
        public Vec2 Clamped { get { float l = Length; return l > 1f ? new Vec2(X / l, Y / l) : this; } }
        public static float Distance(Vec2 a, Vec2 b) => (a - b).Length;
        public static float Dot(Vec2 a, Vec2 b) => a.X * b.X + a.Y * b.Y;
        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator *(Vec2 a, float s) => new Vec2(a.X * s, a.Y * s);
        public override string ToString() => $"({X:0.00}, {Y:0.00})";
    }
}

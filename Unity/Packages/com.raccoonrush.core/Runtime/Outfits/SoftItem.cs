using System;
using System.Collections.Generic;

namespace RaccoonRush.Core
{
    public readonly struct Vec3
    {
        public readonly float X, Y, Z;
        public Vec3(float x, float y, float z) { X = x; Y = y; Z = z; }
        public float Length => (float)Math.Sqrt(X * X + Y * Y + Z * Z);
        public bool Finite => !(float.IsNaN(X + Y + Z) || float.IsInfinity(X + Y + Z));
        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec3 operator *(Vec3 a, float s) => new Vec3(a.X * s, a.Y * s, a.Z * s);
        public static Vec3 Lerp(Vec3 a, Vec3 b, float t) => a + (b - a) * t;
        public static float Dot(Vec3 a, Vec3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        public static Vec3 Cross(Vec3 a, Vec3 b) => new Vec3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        public Vec3 Normalized { get { float n = Length; return n < 1e-9f ? new Vec3(0, 0, 0) : this * (1 / n); } }
    }

    /// <summary>Where the wearer is. The axes carry the wearer's scale, so 1 local unit is one axis length. Y is up, Z is forward.</summary>
    public readonly struct Pose
    {
        public readonly Vec3 Pos, Right, Up, Forward;
        public Pose(Vec3 pos, Vec3 right, Vec3 up, Vec3 forward) { Pos = pos; Right = right; Up = up; Forward = forward; }
        public float Scale => Up.Length;
        public Vec3 World(Vec3 p) => Pos + Right * p.X + Up * p.Y + Forward * p.Z;
        public Vec3 Local(Vec3 p) { Vec3 d = p - Pos; return new Vec3(Vec3.Dot(d, Right) / Vec3.Dot(Right, Right), Vec3.Dot(d, Up) / Vec3.Dot(Up, Up), Vec3.Dot(d, Forward) / Vec3.Dot(Forward, Forward)); }
        /// <summary>Something that rides along at this place, turn and size.</summary>
        public Pose Child(Vec3 pos, Quat rot, float scale)
        {
            Pose me = this; Vec3 Axis(float x, float y, float z) { Vec3 a = rot * new Vec3(x, y, z) * scale; return me.Right * a.X + me.Up * a.Y + me.Forward * a.Z; }
            return new Pose(World(pos), Axis(1, 0, 0), Axis(0, 1, 0), Axis(0, 0, 1));
        }
        public static Pose Lerp(Pose a, Pose b, float t) => new Pose(Vec3.Lerp(a.Pos, b.Pos, t), Vec3.Lerp(a.Right, b.Right, t), Vec3.Lerp(a.Up, b.Up, t), Vec3.Lerp(a.Forward, b.Forward, t));
        public static Pose Facing(Vec3 pos, float yaw, float scale = 1)
        {
            float s = (float)Math.Sin(yaw) * scale, c = (float)Math.Cos(yaw) * scale;
            return new Pose(pos, new Vec3(c, 0, -s), new Vec3(0, scale, 0), new Vec3(s, 0, c));
        }
    }

    /// <summary>
    /// Cloth, ropes and wobbly hats: points joined by links of fixed length (Verlet integration), pinned to the wearer,
    /// pulled by gravity and kept out of the body. For looks only. It never feeds back into Match, so outfits can't help
    /// or hurt a player, and phones don't need to agree on it.
    /// </summary>
    public sealed class SoftItem
    {
        struct Link { public int A, B; public float Length; }

        // The raccoon's body as spheres, in the wearer's local space.
        static readonly (Vec3 at, float r)[] Body =
        {
            (new Vec3(0, 0.55f, 0), 0.42f), (new Vec3(0, 0.80f, 0), 0.36f), (new Vec3(0, 1.30f, 0.06f), 0.45f),
            (new Vec3(-0.18f, 1.27f, 0.06f), 0.38f), (new Vec3(0.18f, 1.27f, 0.06f), 0.38f),
        };

        public readonly Vec3[] Points;          // world positions, ready to draw
        public readonly float[] Radius;         // local thickness at each point
        /// <summary>For cloth, points are laid out row by row with this many per row. 0 for a rope.</summary>
        public readonly int Columns;
        public readonly string Color, EndColor; // hex
        public readonly float EndRadius;        // ball, bell or balloon on the last point

        /// <summary>The wearer's body as spheres in world space, when it moves in ways one Pose can't tell.</summary>
        public (Vec3 at, float r)[] Colliders;

        readonly Vec3[] _rest, _prev; readonly bool[] _pinned; readonly List<Link> _links = new List<Link>();
        readonly float _gravity, _damping, _stiffness; bool _started; Pose _last; float _lastStep = 1 / 120f;

        SoftItem(Vec3[] rest, bool[] pinned, float[] radius, int columns, float gravity, float damping, float stiffness, string color, string endColor, float endRadius)
        {
            _rest = rest; _pinned = pinned; Radius = radius; Columns = columns; _gravity = gravity; _damping = damping; _stiffness = stiffness;
            Color = color; EndColor = endColor; EndRadius = endRadius; Points = new Vec3[rest.Length]; _prev = new Vec3[rest.Length];
        }

        /// <summary>A rope from one point towards another. Gravity below 0 floats upwards. Stiffness above 0 springs back to shape.</summary>
        public static SoftItem Rope(Vec3 from, Vec3 to, int points, float thick, float thin, string color, float gravity = 9.8f,
            float stiffness = 0, string endColor = null, float endRadius = 0, float damping = 0.992f)
        {
            var rest = new Vec3[points]; var pin = new bool[points]; var rad = new float[points];
            for (int i = 0; i < points; i++)
            {
                float t = i / (points - 1f); rest[i] = Vec3.Lerp(from, to, t); rad[i] = thick + (thin - thick) * t;
            }
            pin[0] = true;
            var s = new SoftItem(rest, pin, rad, 0, gravity, damping, stiffness, color, endColor ?? color, endRadius);
            for (int i = 1; i < points; i++) s.Join(i - 1, i);
            return s;
        }

        /// <summary>A sheet hanging behind the neck, wider at the bottom, pinned along its top edge.</summary>
        public static SoftItem Cape(float topWidth, float bottomWidth, float height, string color, int columns = 7, int rows = 8)
        {
            int n = columns * rows; var rest = new Vec3[n]; var pin = new bool[n]; var rad = new float[n];
            for (int y = 0; y < rows; y++) for (int x = 0; x < columns; x++)
            {
                float v = y / (rows - 1f), u = x / (columns - 1f) * 2 - 1, w = (topWidth + (bottomWidth - topWidth) * v) * 0.5f;
                rest[y * columns + x] = new Vec3(u * w, 0.98f - height * v, -0.40f + 0.16f * u * u * (1 - v) - 0.14f * v);
                pin[y * columns + x] = y == 0; rad[y * columns + x] = 0.02f;
            }
            var s = new SoftItem(rest, pin, rad, columns, 9.8f, 0.985f, 0.0015f, color, color, 0);
            for (int y = 0; y < rows; y++) for (int x = 0; x < columns; x++)
            {
                int i = y * columns + x;
                if (x > 0) s.Join(i, i - 1); if (y > 0) s.Join(i, i - columns);
                if (x > 0 && y > 0) { s.Join(i, i - columns - 1); s.Join(i - 1, i - columns); }
            }
            return s;
        }

        void Join(int a, int b) => _links.Add(new Link { A = a, B = b, Length = (_rest[a] - _rest[b]).Length });

        /// <summary>Moves on by dt seconds, with the wearer arriving at pose. Safe at any frame rate.</summary>
        public void Step(Pose pose, float dt)
        {
            if (!_started || !(dt > 0)) { if (!_started) Reset(pose); return; }
            Vec3 jump = pose.Pos - _last.Pos;
            if (jump.Length > 1.5f * pose.Scale)   // carried home by the human: take the clothes along instead of whipping them
            {
                for (int i = 0; i < Points.Length; i++) { Points[i] += jump; _prev[i] += jump; }
                _last = new Pose(pose.Pos, _last.Right, _last.Up, _last.Forward);
            }
            dt = Math.Min(dt, 0.1f); int steps = Math.Max(1, (int)Math.Ceiling(dt * 120 - 0.01f)); float h = dt / steps;
            for (int s = 1; s <= steps; s++) Substep(Pose.Lerp(_last, pose, s / (float)steps), h);
            _last = pose;
        }

        /// <summary>A knock: every loose point flies off at this speed and gets pulled back.</summary>
        public void Kick(Vec3 velocity)
        {
            for (int i = 0; i < Points.Length; i++) if (!_pinned[i]) _prev[i] -= velocity * _lastStep;
        }

        public void Reset(Pose pose)
        {
            for (int i = 0; i < Points.Length; i++) Points[i] = _prev[i] = pose.World(_rest[i]);
            _last = pose; _started = true;
        }

        void Substep(Pose pose, float h)
        {
            float ticks = h * 120, keep = (float)Math.Pow(_damping, ticks) * (h / _lastStep), pull = 1 - (float)Math.Pow(1 - _stiffness, ticks);
            var fall = new Vec3(0, -_gravity * h * h, 0); float scale = pose.Scale;
            for (int i = 0; i < Points.Length; i++)
            {
                Vec3 target = pose.World(_rest[i]), was = Points[i];
                if (_pinned[i]) { _prev[i] = was; Points[i] = target; continue; }
                Points[i] = was + (was - _prev[i]) * keep + fall; Points[i] += (target - Points[i]) * pull; _prev[i] = was;
            }
            for (int pass = 0; pass < 10; pass++)
            {
                foreach (var l in _links)
                {
                    Vec3 d = Points[l.B] - Points[l.A]; float len = d.Length; if (len < 1e-6f) continue;
                    float a = _pinned[l.A] ? 0 : 1, b = _pinned[l.B] ? 0 : 1; if (a + b == 0) continue;
                    Vec3 fix = d * ((len - l.Length * scale) / len / (a + b)); Points[l.A] += fix * a; Points[l.B] -= fix * b;
                }
                for (int i = 0; i < Points.Length; i++) if (!_pinned[i]) Points[i] = PushOut(Points[i], Radius[i] * scale, pose, scale);
            }
            // Hard yanks can outrun the passes above. Ropes get a final length limit, from the pinned end outwards.
            if (Columns == 0)
                for (int i = 1; i < Points.Length; i++)
                {
                    Vec3 d = Points[i] - Points[i - 1]; float len = d.Length, max = _links[i - 1].Length * scale * 1.05f;
                    if (len > max) Points[i] = Points[i - 1] + d * (max / len);
                }
            _lastStep = h;
            for (int i = 0; i < Points.Length; i++) if (!Points[i].Finite) { Reset(pose); return; }
        }

        Vec3 PushOut(Vec3 p, float r, Pose pose, float scale)
        {
            if (_stiffness < 0.02f)   // springy items such as hats are attached to the head, so they skip this
                foreach (var (at, size) in Colliders ?? Body)
                {
                    Vec3 c = Colliders != null ? at : pose.World(at), d = p - c; float len = d.Length, min = (Colliders != null ? size : size * scale) + r;
                    if (len < min && len > 1e-6f) p = c + d * (min / len);
                }
            return p.Y < r ? new Vec3(p.X, r, p.Z) : p;   // the floor
        }
    }
}

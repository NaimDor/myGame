using System;

namespace RaccoonRush.Core
{
    /// <summary>
    /// The house's lamps, moonlight through windows and soft shadows, worked out once per match on a fine grid seen from above.
    /// Shaders look it up by position, so a house can have dozens of lamps at no cost per frame, and raccoons are lit as they pass.
    /// </summary>
    public sealed class HouseLight
    {
        public const int PerMeter = 8, Margin = 6;
        public readonly int Width, Height;
        /// <summary>Red, green, blue (linear light) and openness to the sky (1 is unshadowed) per cell, rows from Y = -Margin.</summary>
        public readonly float[] Cells;

        public HouseLight(HousePlan plan, HouseKit kit)
        {
            var h = plan.House; Width = (h.Width + Margin * 2) * PerMeter; Height = (h.Height + Margin * 2) * PerMeter; Cells = new float[Width * Height * 4];
            for (int i = 3; i < Cells.Length; i += 4) Cells[i] = 1;
            for (int y = 0; y < h.Height; y++) for (int x = 0; x < h.Width; x++) if (plan.Wall(x, y) || plan.Border(x, y))
                {
                    // Up to the wall's face on the open sides, right to the edge where the wall goes on.
                    float t = plan.Border(x, y) ? 0 : HousePlan.Inset, l = plan.Wall(x - 1, y) ? 0 : t, r = plan.Wall(x + 1, y) ? 0 : t, u = plan.Wall(x, y - 1) ? 0 : t, d = plan.Wall(x, y + 1) ? 0 : t;
                    Shadow(x + 0.5f + (l - r) / 2, y + 0.5f + (u - d) / 2, 0.5f - (l + r) / 2, 0.5f - (u + d) / 2, 0.02f, 0.22f, 0.62f);
                }
            // A little warm light everywhere indoors, so the house glows against the blue garden.
            for (int y = 0; y < Height; y++) for (int x = 0; x < Width; x++)
            {
                float px = X(x), py = X(y), d = Math.Min(Math.Min(px, h.Width - px), Math.Min(py, h.Height - py)) - 4; float f = Smooth(0, 0.9f, d); if (f <= 0) continue;
                int i = (y * Width + x) * 4; Cells[i] += 0.26f * f; Cells[i + 1] += 0.165f * f; Cells[i + 2] += 0.105f * f;
            }
            foreach (var p in plan.Pieces)
            {
                var k = kit[p.Name]; double a = p.Turn * Math.PI / 2; float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                if (k.W > 0 || p.Name == "bed" || p.Name == "can" || p.Name == "tree") { bool side = Math.Abs(s) > 0.7f; float r = p.Name == "tree" ? 0.75f : 0; Shadow(p.X, p.Y, r + p.Size * (side ? k.FootZ : k.FootX) - 0.12f, r + p.Size * (side ? k.FootX : k.FootZ) - 0.12f, 0.12f, 0.17f, 0.70f); }
                foreach (var l in k.Lights) { float lx = l.At.X * p.Size, lz = l.At.Z * p.Size; Lamp(h, plan, p.X + lx * c - lz * s, p.Y - lx * s - lz * c, l); }
            }
            foreach (var m in plan.Moon) Moonlight(plan, m);
        }

        static float Smooth(float a, float b, float x) { x = Math.Max(0, Math.Min(1, (x - a) / (b - a))); return x * x * (3 - 2 * x); }
        float X(int i) => (i + 0.5f) / PerMeter - Margin;
        void Range(float at, float r, int n, out int a, out int b) { a = Math.Max(0, (int)((at - r + Margin) * PerMeter)); b = Math.Min(n - 1, (int)((at + r + Margin) * PerMeter)); }

        void Shadow(float cx, float cy, float hx, float hy, float round, float soft, float dark)
        {
            Range(cx, hx + round + soft * 4, Width, out int x0, out int x1); Range(cy, hy + round + soft * 4, Height, out int y0, out int y1);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                float dx = Math.Max(0, Math.Abs(X(x) - cx) - hx), dy = Math.Max(0, Math.Abs(X(y) - cy) - hy), d = Math.Max(0, (float)Math.Sqrt(dx * dx + dy * dy) - round); int i = (y * Width + x) * 4 + 3;
                Cells[i] = Math.Min(Cells[i], 1 - dark * (float)Math.Exp(-d / soft));
            }
        }

        void Lamp(House h, HousePlan plan, float lx, float ly, KitLight l)
        {
            const float Reach = 5.5f; Range(lx, Reach, Width, out int x0, out int x1); Range(ly, Reach, Height, out int y0, out int y1); float up = 0.55f + l.At.Y * 0.5f;
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                float px = X(x), py = X(y), dx = px - lx, dy = py - ly, d2 = dx * dx + dy * dy; if (d2 > Reach * Reach) continue;
                float f = l.Power * 1.05f * (1 - Smooth(Reach * 0.45f, Reach, (float)Math.Sqrt(d2))) / (1 + d2 / (up * up)); if (f < 0.004f) continue;
                f *= Open(plan, lx, ly, px, py); int i = (y * Width + x) * 4; Cells[i] += f * l.Color.X; Cells[i + 1] += f * l.Color.Y; Cells[i + 2] += f * l.Color.Z;
            }
        }

        /// <summary>How much of a lamp gets past the walls. Points on a wall still count, so its near face is lit.</summary>
        static float Open(HousePlan plan, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay, len = (float)Math.Sqrt(dx * dx + dy * dy); int n = (int)(len / 0.2f) + 1; float inWall = 0;
            for (int i = 1; i < n; i++) { float t = i / (float)n; if (plan.Wall((int)Math.Floor(ax + dx * t), (int)Math.Floor(ay + dy * t))) inWall += len / n; }
            return 1 - Smooth(0.15f, 0.9f, inWall);
        }

        /// <summary>A window's shape on the floor, two by two panes, leaning to the right.</summary>
        void Moonlight(HousePlan plan, Vec2 at)
        {
            Range(at.X + 0.7f, 1.6f, Width, out int x0, out int x1); Range(at.Y + 1.1f, 1.3f, Height, out int y0, out int y1);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                float py = X(y) - at.Y, v = (py - 0.45f) / 1.25f, u = (X(x) - at.X - 0.25f - v * 0.75f) / 0.62f; if (plan.Wall((int)Math.Floor(X(x)), (int)Math.Floor(X(y)))) continue;
                float e = 0.07f + 0.10f * v, inU = Smooth(1 + e, 1 - e, Math.Abs(u)) * Smooth(0.02f, 0.02f + e, Math.Abs(u)), w = Math.Abs(v * 2 - 1), inV = Smooth(1 + e, 1 - e, w) * Smooth(0.02f, 0.02f + e, w), f = inU * inV * (0.62f - 0.22f * v); if (f <= 0) continue;
                int i = (y * Width + x) * 4; Cells[i] += f * 0.42f; Cells[i + 1] += f * 0.62f; Cells[i + 2] += f * 1.15f;
            }
        }
    }
}

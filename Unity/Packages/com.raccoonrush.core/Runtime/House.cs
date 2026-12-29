using System;
using System.Collections.Generic;

namespace RaccoonRush.Core
{
    /// <summary>House layout on a 1 m grid: '#' wall, 'F' furniture, '.' floor, 'D' doorway, 'C' trash can, 'B' bed.</summary>
    public sealed class House
    {
        // Mirrored both ways on purpose: every corner must be equally good.
        public static readonly string[] Suburban =
        {
            "##############################",
            "#............................#",
            "#.C........................C.#",
            "#............................#",
            "#...####..##########..####...#",
            "#...#.......#....#.......#...#",
            "#...#..FF...#....#...FF..#...#",
            "#...#..FF............FF..#...#",
            "#...#.......#....#.......#...#",
            "#.......#####....#####.......#",
            "#...#....................#...#",
            "#...#......F..BB..F......#...#",
            "#...#....................#...#",
            "#.......#####....#####.......#",
            "#...#.......#....#.......#...#",
            "#...#..FF............FF..#...#",
            "#...#..FF...#....#...FF..#...#",
            "#...#.......#....#.......#...#",
            "#...####..##########..####...#",
            "#............................#",
            "#.C........................C.#",
            "#............................#",
            "##############################",
        };

        public readonly int Width, Height;
        public readonly List<Vec2> Cans = new List<Vec2>();
        public readonly List<Vec2> IndoorFloor = new List<Vec2>();
        public readonly Vec2 Bed = Vec2.Zero;
        readonly bool[] _solid; readonly char[] _map;
        readonly Dictionary<int, int[]> _fields = new Dictionary<int, int[]>();

        public House(string[] map)
        {
            Height = map.Length; Width = map[0].Length;
            _solid = new bool[Width * Height]; _map = new char[Width * Height];
            int beds = 0;
            for (int y = 0; y < Height; y++)
            {
                if (map[y].Length != Width) throw new ArgumentException($"Row {y} is {map[y].Length} wide, expected {Width}");
                for (int x = 0; x < Width; x++)
                {
                    char c = map[y][x];
                    _map[y * Width + x] = c; _solid[y * Width + x] = c == '#' || c == 'F';
                    var centre = new Vec2(x + 0.5f, y + 0.5f);
                    if (c == 'C') Cans.Add(centre);
                    if (c == 'B') { Bed += centre; beds++; }
                    // The outer 4 tiles are the garden.
                    if ((c == '.' || c == 'D') && x > 4 && x < Width - 5 && y > 4 && y < Height - 5) IndoorFloor.Add(centre);
                }
            }
            Bed *= 1f / Math.Max(1, beds);
        }

        public bool Solid(int x, int y) => x < 0 || y < 0 || x >= Width || y >= Height || _solid[y * Width + x];
        public bool Solid(Vec2 p) => Solid((int)Math.Floor(p.X), (int)Math.Floor(p.Y));

        /// <summary>What the map says about a tile; '#' outside it.</summary>
        public char Tile(int x, int y) => x < 0 || y < 0 || x >= Width || y >= Height ? '#' : _map[y * Width + x];

        /// <summary>Outside the house walls.</summary>
        public bool Garden(Vec2 p) => p.X < 4 || p.Y < 4 || p.X >= Width - 4 || p.Y >= Height - 4;

        /// <summary>Moves a circle, sliding along walls. Steps are short enough not to skip through one.</summary>
        public Vec2 Move(Vec2 from, Vec2 delta, float radius)
        {
            int steps = Math.Max(1, (int)Math.Ceiling(delta.Length / (radius * 0.5f)));
            Vec2 p = from, step = delta * (1f / steps);
            for (int i = 0; i < steps; i++) p = PushOut(p + step, radius);
            return p;
        }

        Vec2 PushOut(Vec2 p, float r)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                bool hit = false;
                int cx = (int)Math.Floor(p.X), cy = (int)Math.Floor(p.Y);
                for (int y = cy - 1; y <= cy + 1; y++)
                for (int x = cx - 1; x <= cx + 1; x++)
                {
                    if (!Solid(x, y)) continue;
                    var near = new Vec2(Math.Max(x, Math.Min(p.X, x + 1)), Math.Max(y, Math.Min(p.Y, y + 1)));
                    Vec2 away = p - near; float d = away.Length;
                    if (d >= r - 1e-4f || d < 1e-6f) continue;
                    p = near + away * (r / d); hit = true;
                }
                if (!hit) break;
            }
            return p;
        }

        public bool Sees(Vec2 a, Vec2 b)
        {
            Vec2 d = b - a; int n = (int)(d.Length / 0.2f) + 1;
            for (int i = 1; i < n; i++) if (Solid(a + d * (i / (float)n))) return false;
            return true;
        }

        /// <summary>Walking distance in tiles from every tile to the target; -1 when unreachable.</summary>
        public int[] Field(Vec2 target, bool gardenOnly = false)
        {
            int start = Index(target), key = gardenOnly ? -1 - start : start;
            if (_fields.TryGetValue(key, out var f)) return f;
            f = new int[_solid.Length];
            for (int i = 0; i < f.Length; i++) f[i] = -1;
            var q = new Queue<int>(); f[start] = 0; q.Enqueue(start);
            while (q.Count > 0)
            {
                int c = q.Dequeue(), x = c % Width, y = c / Width;
                for (int k = 0; k < 4; k++)
                {
                    int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (Solid(nx, ny) || f[ny * Width + nx] >= 0) continue;
                    if (gardenOnly && !Garden(new Vec2(nx + 0.5f, ny + 0.5f))) continue;
                    f[ny * Width + nx] = f[c] + 1; q.Enqueue(ny * Width + nx);
                }
            }
            return _fields[key] = f;
        }

        public int PathLength(Vec2 from, Vec2 to) => Field(to)[Index(from)];

        /// <summary>Direction to walk next to reach the target around walls.</summary>
        public Vec2 Steer(Vec2 from, Vec2 to, bool gardenOnly = false)
        {
            int[] f = Field(to, gardenOnly); int i = Index(from), here = f[i];
            if (here <= 0) return (to - from).Normalized;
            int x = i % Width, y = i / Width, best = i;
            for (int k = 0; k < 4; k++)
            {
                int n = (y + (k == 2 ? 1 : k == 3 ? -1 : 0)) * Width + x + (k == 0 ? 1 : k == 1 ? -1 : 0);
                if (f[n] >= 0 && f[n] < f[best]) best = n;
            }
            return (new Vec2(best % Width + 0.5f, best / Width + 0.5f) - from).Normalized;
        }

        int Index(Vec2 p) => (int)Math.Floor(p.Y) * Width + (int)Math.Floor(p.X);
    }
}

using System;
using System.Text;

namespace RaccoonRush.Core
{
    /// <summary>
    /// Builds a new house from a seed. One quarter is random and mirrored both ways, so every match differs
    /// but every corner is equally good. The same seed gives the same house on every phone and on the server.
    /// </summary>
    public static class HouseGenerator
    {
        const int Wall = 4;   // the garden is 3 tiles deep inside the fence

        public static House Generate(ulong seed)
        {
            var rng = new Rng(seed ^ 0x5241434F4F4EUL);
            for (int tries = 0; tries < 500; tries++)
            {
                string[] map = Mirror(Quarter(rng));
                if (Playable(map)) return new House(map);
            }
            return new House(House.Suburban);
        }

        static char[][] Quarter(Rng rng)
        {
            // Half the width, and half the height including the middle row.
            int w = 13 + rng.Range(5), h = 11 + rng.Range(3);
            var q = new char[h][];
            for (int y = 0; y < h; y++)
            {
                q[y] = new char[w];
                for (int x = 0; x < w; x++)
                    q[y][x] = x == 0 || y == 0 || (x == Wall && y >= Wall) || (y == Wall && x >= Wall) ? '#' : '.';
            }
            q[2][2] = 'C';

            // Ways in: one or two along the top, one at the side.
            Door(q, rng, Wall + 2 + rng.Range(w - Wall - 3), Wall, true);
            if (rng.Value() < 0.4f) Door(q, rng, Wall + 2 + rng.Range(w - Wall - 3), Wall, true);
            Door(q, rng, Wall, Wall + 2 + rng.Range(h - Wall - 3), false);

            // Inner walls split the quarter into rooms.
            int style = rng.Range(4), vx = Wall + 4 + rng.Range(w - Wall - 6), hy = Wall + 3 + rng.Range(h - Wall - 5);
            if (style != 0)
            {
                for (int y = Wall + 1; y < h; y++) q[y][vx] = '#';
                Door(q, rng, vx, Wall + 1 + rng.Range(h - Wall - 1), false);
                Door(q, rng, vx, Wall + 1 + rng.Range(h - Wall - 1), false);
            }
            if (style != 1)
            {
                int from = style == 3 ? vx : Wall + 1, to = style == 2 ? vx : w;
                for (int x = from; x < to; x++) q[hy][x] = '#';
                Door(q, rng, from + 1 + rng.Range(Math.Max(1, to - from - 1)), hy, true);
                Door(q, rng, from + 1 + rng.Range(Math.Max(1, to - from - 1)), hy, true);
            }

            // The bed is always in the middle, with room to run around it.
            for (int y = h - 2; y < h; y++) for (int x = w - 2; x < w; x++) q[y][x] = '.';
            q[h - 1][w - 1] = 'B';
            Furnish(q, rng);
            return q;
        }

        /// <summary>Furniture against walls and standing free, about one piece for every 11 tiles. Doorways stay open and nothing makes a dead end.</summary>
        static void Furnish(char[][] q, Rng rng)
        {
            int h = q.Length, w = q[0].Length, goal = (w - Wall - 1) * (h - Wall - 1) / 11, placed = 0;
            char At(int x, int y) => q[y < h ? y : 2 * h - 2 - y][x < w ? x : 2 * w - 1 - x];
            for (int i = 0; i < 300 && placed < goal; i++)
            {
                bool wall = i % 3 != 2; int fw = 1 + rng.Range(3), fh = 1; if (fw < 3 && rng.Value() < 0.4f) (fw, fh) = (1, 2); if (!wall && fw == 2) fh = 2;
                int fx = Wall + 1 + rng.Range(w - Wall - 1), fy = Wall + 1 + rng.Range(h - Wall - 1); if (fx + fw > w - 3 && fy + fh > h - 3) continue;
                bool clear = true; int walls = 0;
                for (int y = fy - 1; y <= fy + fh; y++) for (int x = fx - 1; x <= fx + fw; x++)
                {
                    char c = At(x, y); bool inside = x >= fx && x < fx + fw && y >= fy && y < fy + fh;
                    clear &= inside ? c == '.' && x < w && y < h : c == '.' || c == '#';
                }
                // Each side is all wall or all floor. Against a wall means its long side, or a corner.
                bool Side(int x, int y, int dx, int dy, int n, bool counts) { char c = At(x, y); for (int k = 1; k < n; k++) if (At(x + dx * k, y + dy * k) != c) return false; if (c == '#' && counts) walls++; return true; }
                clear = clear && Side(fx, fy - 1, 1, 0, fw, fw >= fh) && Side(fx, fy + fh, 1, 0, fw, fw >= fh) && Side(fx - 1, fy, 0, 1, fh, fh >= fw) && Side(fx + fw, fy, 0, 1, fh, fh >= fw);
                if (!clear || (walls > 0) != wall) continue;
                void Fill(char c) { for (int y = fy; y < fy + fh; y++) for (int x = fx; x < fx + fw; x++) q[y][x] = c; }
                Fill('F');
                for (int y = fy - 1; y <= fy + fh; y++) for (int x = fx - 1; x <= fx + fw; x++)
                {
                    if (Shut(x, y)) continue; int shut = (Shut(x + 1, y) ? 1 : 0) + (Shut(x - 1, y) ? 1 : 0) + (Shut(x, y + 1) ? 1 : 0) + (Shut(x, y - 1) ? 1 : 0); clear &= shut < 3;
                }
                if (clear) placed++; else Fill('.');
            }
            bool Shut(int x, int y) { char c = At(x, y); return c == '#' || c == 'F'; }
        }

        static void Door(char[][] q, Rng rng, int x, int y, bool horizontal)
        {
            int size = rng.Value() < 0.35f ? 1 : 2;
            for (int i = 0; i < size; i++)
            {
                int dx = horizontal ? x + i : x, dy = horizontal ? y : y + i;
                if (dy > Wall - 1 && dx > Wall - 1 && dy < q.Length && dx < q[0].Length && !(dx == Wall && dy == Wall) && q[dy][dx] == '#') q[dy][dx] = 'D';
            }
        }

        static string[] Mirror(char[][] q)
        {
            int h = q.Length, w = q[0].Length; var map = new string[h * 2 - 1];
            for (int y = 0; y < h; y++)
            {
                var row = new StringBuilder(new string(q[y]));
                for (int x = w - 1; x >= 0; x--) row.Append(q[y][x]);
                map[y] = map[map.Length - 1 - y] = row.ToString();
            }
            return map;
        }

        static bool Playable(string[] map)
        {
            var house = new House(map);
            if (house.IndoorFloor.Count < 110) return false;
            int trip = house.PathLength(house.Cans[0], house.Bed);
            if (trip < 14 || trip > 30) return false;
            for (int y = 1; y < house.Height - 1; y++)
                for (int x = 1; x < house.Width - 1; x++)
                {
                    if (house.Solid(x, y)) continue;
                    // Everything reachable, and no dead ends where the human would trap you unfairly.
                    if (house.PathLength(new Vec2(x + 0.5f, y + 0.5f), house.Bed) < 0) return false;
                    int blocked = 0;
                    if (house.Solid(x + 1, y)) blocked++; if (house.Solid(x - 1, y)) blocked++;
                    if (house.Solid(x, y + 1)) blocked++; if (house.Solid(x, y - 1)) blocked++;
                    if (blocked >= 3) return false;
                }
            return true;
        }
    }
}

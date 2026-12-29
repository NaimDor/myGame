using System;
using System.Collections.Generic;

namespace RaccoonRush.Core
{
    public enum Room { Garden, Bedroom, Living, Kitchen, Bath, Study, Play }

    /// <summary>A kit piece in the house. X and Y are map metres (Y towards the camera). Turn 0 faces the camera and each step turns it 90 degrees counterclockwise seen from above.</summary>
    public struct Placed { public string Name; public float X, Y, Turn, Size; public int Player; }

    /// <summary>
    /// Decides what a house looks like: which room is what, and which furniture, windows and plants go where. It never changes what is solid,
    /// and it is a pure function of the house, so everyone in a match sees the same one.
    /// </summary>
    public sealed class HousePlan
    {
        public readonly House House; public readonly List<Placed> Pieces = new List<Placed>(); public readonly List<Room> Rooms = new List<Room> { Room.Garden };
        /// <summary>Which room each tile belongs to (index into Rooms). Walls are -1.</summary>
        public readonly int[] RoomOf;
        /// <summary>Moonlight on the floor: windows in the wall behind (map metres, on the wall's face).</summary>
        public readonly List<Vec2> Moon = new List<Vec2>();
        /// <summary>How far a wall's face stands back from the tile it blocks.</summary>
        public const float Inset = 0.15f;
        readonly Rng _rng; readonly bool[] _used; readonly Dictionary<string, List<string>> _bags = new Dictionary<string, List<string>>();

        static readonly Dictionary<Room, string[]> Sets = new Dictionary<Room, string[]>
        {
            // one tile, two by one, three by one, two by two
            [Room.Living] = new[] { "armchair plant lamp tank", "sofa2 tv shelf2 piano", "sofa3 sideboard shelf3", "coffee" },
            [Room.Kitchen] = new[] { "fridge plant fridge lamp", "stove sink", "counter3", "dining" },
            [Room.Bath] = new[] { "toilet basin washer", "tub", "vanity", "spa" },
            [Room.Study] = new[] { "globe lamp plant", "desk shelf2", "shelf3 sideboard", "study" },
            [Room.Play] = new[] { "toybox lamp toybox plant", "dresser tv", "train", "tent" },
            [Room.Bedroom] = new[] { "lamp plant armchair", "dresser shelf2 sofa2", "sideboard sofa3 shelf3", "coffee" },
        };

        public HousePlan(House h)
        {
            House = h; int n = h.Width * h.Height; RoomOf = new int[n]; _used = new bool[n];
            ulong seed = 1469598103934665603UL; for (int y = 0; y < h.Height; y++) for (int x = 0; x < h.Width; x++) seed = (seed ^ h.Tile(x, y)) * 1099511628211UL;
            _rng = new Rng(seed); FindRooms(); Furnish(); Hang(); Garden();
        }

        public bool Border(int x, int y) => x <= 0 || y <= 0 || x >= House.Width - 1 || y >= House.Height - 1;
        /// <summary>A house wall: solid, but not furniture or the hedge around the garden.</summary>
        public bool Wall(int x, int y) => !Border(x, y) && House.Tile(x, y) == '#';
        public Room At(int x, int y) { int r = Border(x, y) ? 0 : RoomOf[y * House.Width + x]; return r < 0 ? Room.Garden : Rooms[r]; }
        bool Inside(int x, int y) => !House.Garden(new Vec2(x + 0.5f, y + 0.5f));

        void FindRooms()
        {
            int w = House.Width; var sizes = new List<int> { 0 }; var q = new Queue<int>(); int bed = -1;
            for (int i = 0; i < RoomOf.Length; i++) { int x = i % w, y = i / w; char c = House.Tile(x, y); RoomOf[i] = !Inside(x, y) ? 0 : c == '#' ? -1 : c == 'D' ? -2 : -3; }
            for (int i = 0; i < RoomOf.Length; i++)
            {
                if (RoomOf[i] != -3) continue; int id = Rooms.Count, size = 0; Rooms.Add(Room.Living); RoomOf[i] = id; q.Enqueue(i);
                while (q.Count > 0)
                {
                    int c = q.Dequeue(); size++; if (House.Tile(c % w, c / w) == 'B') bed = id;
                    foreach (int k in new[] { c + 1, c - 1, c + w, c - w }) if (RoomOf[k] == -3) { RoomOf[k] = id; q.Enqueue(k); }
                }
                sizes.Add(size);
            }
            // The bed's room is the bedroom. The others are all different until the kinds run out, the largest first.
            var order = new List<int>(); for (int i = 1; i < Rooms.Count; i++) if (i != bed) order.Add(i); order.Sort((a, b) => sizes[a] != sizes[b] ? sizes[b] - sizes[a] : a - b);
            var kinds = new List<Room> { Room.Living, Room.Kitchen, Room.Play, Room.Bath, Room.Study }; var bag = new List<Room>(); Room last = Room.Garden;
            foreach (int i in order)
            {
                if (bag.Count == 0) { bag.AddRange(kinds); Shuffle(bag); if (bag[0] == last) bag.Reverse(); }
                last = Rooms[i] = bag[0]; bag.RemoveAt(0);
            }
            if (bed > 0) Rooms[bed] = Room.Bedroom;
            // A doorway takes the floor of the room it leads into.
            for (bool more = true; more;)
            {
                more = false;
                for (int i = 0; i < RoomOf.Length; i++)
                    if (RoomOf[i] == -2) foreach (int k in new[] { i + w, i - w, i + 1, i - 1 }) if (RoomOf[k] > 0) { RoomOf[i] = RoomOf[k]; more = true; break; }
            }
            for (int i = 0; i < RoomOf.Length; i++) if (RoomOf[i] == -2) RoomOf[i] = Math.Max(1, bed);
        }

        void Shuffle<T>(List<T> l) { for (int i = l.Count - 1; i > 0; i--) { int k = _rng.Range(i + 1); (l[i], l[k]) = (l[k], l[i]); } }

        string Pick(Room room, int size)
        {
            string key = room + "/" + size;
            if (!_bags.TryGetValue(key, out var bag)) _bags[key] = bag = new List<string>();
            if (bag.Count == 0) { bag.AddRange(Sets[room][size].Split(' ')); Shuffle(bag); }
            string s = bag[0]; bag.RemoveAt(0); return s;
        }

        void Furnish()
        {
            int w = House.Width; Add("bed", House.Bed.X, House.Bed.Y, 0);
            Rug(House.Bed.X, House.Bed.Y, "rug_bed", 2, 1, At((int)House.Bed.X, (int)House.Bed.Y));
            // Joined-up furniture in a big open room gets one theme per group, so an open house still has a reading corner and a play corner.
            var open = new bool[Rooms.Count]; var count = new int[Rooms.Count]; foreach (int r in RoomOf) if (r > 0) count[r]++; for (int i = 0; i < open.Length; i++) open[i] = count[i] > 130;
            var themes = new List<Room> { Room.Living, Room.Bedroom, Room.Study, Room.Play }; Shuffle(themes); int next = 0; var group = new Dictionary<int, Room>();
            for (int y = 0; y < House.Height; y++) for (int x = 0; x < w; x++)
            {
                if (!Free(x, y)) continue; int start = y * w + x; Room room = Rooms[RoomOf[start]];
                if (open[RoomOf[start]])
                {
                    int g = start; while (House.Tile(g % w - 1, g / w) == 'F') g--; while (House.Tile(g % w, g / w - 1) == 'F') g -= w;
                    if (!group.TryGetValue(g, out room)) group[g] = room = themes[next++ % themes.Count];
                }
                int fw = 1, fh = 1;
                if (Fits(x, y, 2, 2)) fw = fh = 2; else if (Fits(x, y, 3, 1)) fw = 3; else if (Fits(x, y, 1, 3)) fh = 3; else if (Fits(x, y, 2, 1)) fw = 2; else if (Fits(x, y, 1, 2)) fh = 2;
                for (int b = 0; b < fh; b++) for (int a = 0; a < fw; a++) _used[(y + b) * w + x + a] = true;
                int size = fw * fh == 4 ? 3 : Math.Max(fw, fh) - 1; float cx = x + fw / 2f, cy = y + fh / 2f; string name = Pick(room, size);
                int turn = Facing(x, y, fw, fh); Add(name, cx, cy, turn);
                if (size == 3) Rug(cx, cy, room == Room.Living || room == Room.Bedroom ? "rug_round" : room == Room.Play ? "rug_star" : "", 1, 1, room);
                else if (name.StartsWith("sofa") && turn % 2 == 0) Rug(cx, cy + (turn == 0 ? 1.2f : -1.2f), "rug_rect", 1.5f, 1.3f, room);
                else if (name == "tub") Rug(cx, cy + 0.95f, "mat", 0.6f, 0.4f, room);
            }
        }

        /// <summary>Furniture has its back to the wall it stands against. Otherwise it faces the camera, or the bed.</summary>
        int Facing(int x, int y, int w, int h)
        {
            bool W(int a, int b) => House.Tile(a, b) == '#';
            if (w >= h && W(x, y - 1)) return 0; if (w <= h && W(x - 1, y)) return 1; if (w <= h && W(x + w, y)) return 3; if (w >= h && W(x, y + h)) return 2;
            return h > w ? x + w / 2f < House.Bed.X ? 1 : 3 : 0;
        }

        bool Free(int x, int y) => House.Tile(x, y) == 'F' && !_used[y * House.Width + x];
        bool Fits(int x, int y, int w, int h) { for (int b = 0; b < h; b++) for (int a = 0; a < w; a++) if (!Free(x + a, y + b)) return false; return true; }

        Placed Add(string name, float x, float y, float turn, float size = 1, int player = -1) { var p = new Placed { Name = name, X = x, Y = y, Turn = turn, Size = size, Player = player }; Pieces.Add(p); return p; }

        /// <summary>Lays a rug if its half sizes stay clear of walls.</summary>
        void Rug(float x, float y, string name, float hx, float hy, Room room)
        {
            if (name == "") return; if (name == "rug_round" || name == "rug_star") hx = hy = 1.75f; if (name == "rug_bed") { hx = 2.0f; hy = 1.55f; }
            for (int b = (int)Math.Floor(y - hy); b <= (int)Math.Floor(y + hy); b++) for (int a = (int)Math.Floor(x - hx); a <= (int)Math.Floor(x + hx); a++) if (House.Tile(a, b) == '#' || !Inside(a, b)) return;
            Add(name, x, y, 0);
        }

        /// <summary>Windows, pictures, clocks and wall lamps, on wall faces the camera can see.</summary>
        void Hang()
        {
            int w = House.Width, h = House.Height; var deco = new List<string>();
            string Deco(Room r) { if (r == Room.Bath && _rng.Value() < 0.6f) return "mirror"; if (deco.Count == 0) { deco.AddRange(new[] { "picture1", "picture2", "clock", "picture1", "picture2" }); Shuffle(deco); } string s = deco[0]; deco.RemoveAt(0); return s; }
            for (int y = 1; y < h - 1; y++)
            {
                int x = 1;
                while (x < w - 1)
                {
                    int from = x; while (x < w - 1 && Wall(x, y) && !House.Solid(x, y + 1)) x++;
                    int run = x - from; if (run == 0) { x++; continue; }
                    bool outer = y == 4, street = y == h - 5; Room room = At(from, y + 1);
                    if (run == 1) { if (_rng.Value() < 0.5f) Face("sconce", from + 0.5f, y, room); continue; }
                    // Two metres a slot: lamps and windows take turns along a wall.
                    int slots = run / 2; float step = run / (float)slots; int shift = _rng.Range(2);
                    for (int i = 0; i < slots; i++)
                    {
                        float at = from + step * (i + 0.5f); bool lamp = (i + shift) % 2 == 0;
                        if (street) Face(lamp ? "window_lit" : "sconce", at, y, room);
                        else if (lamp) Face("sconce", at, y, room);
                        else if (outer) { Face("window", at, y, room); Moon.Add(new Vec2(at, y + 1)); }
                        else Face(Deco(room), at, y, room);
                    }
                }
            }
            // Windows in the side walls, seen at an angle.
            for (int side = 0; side < 2; side++)
                for (int y = 6; y < h - 6; y++)
                {
                    int x = side == 0 ? 4 : w - 5, inX = side == 0 ? 5 : w - 6; if (!Wall(x, y) || !Wall(x, y + 1) || !Wall(x, y - 1) || House.Solid(inX, y) || House.Solid(inX, y + 1) || House.Solid(inX, y - 1)) continue;
                    Pieces.Add(new Placed { Name = "window", X = side == 0 ? x + 1 - Inset : x + Inset, Y = y + 0.5f, Turn = side == 0 ? 1 : 3, Size = 1, Player = -1 }); y += 3;
                }
        }
        void Face(string name, float x, int y, Room room) => Add(name, x, y + 1 - Inset, 0);

        void Garden()
        {
            int w = House.Width, h = House.Height;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (Border(x, y)) Add("hedge" + (1 + _rng.Range(3)), x + 0.5f, y + 0.5f, 0, _rng.Range(0.94f, 1.04f));
            // Trees behind the hedge, never in front, where they would hide the game.
            for (float x = -4; x < w + 4; x += _rng.Range(1.7f, 2.6f)) Add("tree", x, -_rng.Range(1.2f, 3.6f), _rng.Range(0, 4f), _rng.Range(0.9f, 1.3f));
            foreach (int side in new[] { -1, 1 }) for (float y = 1; y < h; y += _rng.Range(2f, 3.2f)) Add("tree", side < 0 ? -_rng.Range(1.6f, 4f) : w + _rng.Range(1.6f, 4f), y, _rng.Range(0, 4f), _rng.Range(0.8f, 1.15f));
            for (int i = 0; i < House.Cans.Count; i++) { var c = House.Cans[i]; bool left = c.X < w / 2f, top = c.Y < h / 2f; Add("can", c.X, c.Y, left ? 0 : -1, 1, Nearest(c)); Add("post", left ? 1.35f : w - 1.35f, top ? 1.35f : h - 1.35f, 0); }
            // Doors to the garden get a mat and stepping stones.
            for (int y = 4; y <= h - 5; y++) for (int x = 4; x <= w - 5; x++)
            {
                if (House.Tile(x, y) != 'D') continue; int dx = x == 4 ? -1 : x == w - 5 ? 1 : 0, dy = y == 4 ? -1 : y == h - 5 ? 1 : 0; if ((dx == 0) == (dy == 0)) continue;
                if (dx == 0 ? House.Tile(x + 1, y) == 'D' && House.Tile(x - 1, y) != 'D' || House.Tile(x + 1, y) != 'D' && House.Tile(x - 1, y) != 'D' : House.Tile(x, y + 1) == 'D' && House.Tile(x, y - 1) != 'D' || House.Tile(x, y + 1) != 'D' && House.Tile(x, y - 1) != 'D')
                {
                    float half = dx == 0 && House.Tile(x + 1, y) == 'D' || dx != 0 && House.Tile(x, y + 1) == 'D' ? 1 : 0.5f, cx = dx == 0 ? x + half : x + 0.5f, cy = dy == 0 ? y + half : y + 0.5f;
                    Add("mat", cx + dx * 0.95f, cy + dy * 0.95f, dx == 0 ? 0 : 1);
                    for (int i = 0; i < 2; i++) Add("stone", cx + dx * (1.75f + i * 0.75f) + _rng.Range(-0.12f, 0.12f), cy + dy * (1.75f + i * 0.75f) + _rng.Range(-0.12f, 0.12f), _rng.Range(0, 4f), _rng.Range(0.85f, 1.1f));
                }
            }
            string[] small = { "tuft", "tuft", "tuft", "flower1", "flower2", "flower3", "tuft", "mushroom" };
            for (int i = 0; i < w * h / 4; i++)
            {
                float x = _rng.Range(1.1f, w - 1.1f), y = _rng.Range(1.1f, h - 1.1f); int kind = _rng.Range(small.Length); float turn = _rng.Range(0, 4f), size = _rng.Range(0.8f, 1.3f);
                if (!House.Garden(new Vec2(x, y)) || !House.Garden(new Vec2(x + 0.2f, y + 0.2f)) || !House.Garden(new Vec2(x - 0.2f, y - 0.2f))) continue; bool clear = true;
                foreach (var c in House.Cans) clear &= Vec2.Distance(c, new Vec2(x, y)) > 1.4f;
                foreach (var p in Pieces) if (p.Name == "mat" || p.Name == "stone") clear &= Math.Abs(p.X - x) > 0.65f || Math.Abs(p.Y - y) > 0.65f;
                if (clear) Add(small[kind], x, y, turn, size);
            }
        }
        int Nearest(Vec2 c) => House.Cans.IndexOf(c);
    }
}

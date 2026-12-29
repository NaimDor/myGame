using System;
using System.IO;
using System.Linq;
using RaccoonRush.Core;
using Xunit;

public class HouseTests
{
    static readonly string Root = Find();
    static string Find() { var d = new DirectoryInfo(AppContext.BaseDirectory); while (!Directory.Exists(Path.Combine(d.FullName, "Unity"))) d = d.Parent; return d.FullName; }
    static readonly HouseKit Kit = new HouseKit(File.ReadAllBytes(Path.Combine(Root, "Unity/Assets/Resources/House/House.bytes")));

    [Fact] public void Every_house_can_be_furnished()
    {
        foreach (ulong seed in Enumerable.Range(0, 400).Select(i => (ulong)i))
        {
            House h = seed == 0 ? new House(House.Suburban) : HouseGenerator.Generate(seed); var plan = new HousePlan(h); var filled = new int[h.Width, h.Height];
            foreach (var p in plan.Pieces)
            {
                Assert.True(Kit.Has(p.Name), p.Name); var k = Kit[p.Name]; if (k.W == 0) continue;
                bool side = p.Turn == 1 || p.Turn == 3; int w = side ? k.D : k.W, d = side ? k.W : k.D;
                for (int y = 0; y < d; y++) for (int x = 0; x < w; x++) filled[(int)Math.Round(p.X - w / 2f) + x, (int)Math.Round(p.Y - d / 2f) + y]++;
            }
            // Furniture stands exactly where the rules say something is in the way.
            for (int y = 0; y < h.Height; y++) for (int x = 0; x < h.Width; x++) Assert.True(filled[x, y] == (h.Tile(x, y) == 'F' ? 1 : 0), $"seed {seed}: {filled[x, y]} pieces at {x},{y}");
            Assert.Single(plan.Rooms, r => r == Room.Bedroom); Assert.Single(plan.Pieces, p => p.Name == "bed"); Assert.Equal(4, plan.Pieces.Count(p => p.Name == "can"));
            foreach (var f in h.IndoorFloor) Assert.NotEqual(Room.Garden, plan.At((int)f.X, (int)f.Y));
        }
    }

    [Fact] public void The_same_house_always_looks_the_same()
    {
        string Look(ulong s) => string.Join(",", new HousePlan(HouseGenerator.Generate(s)).Pieces.Select(p => $"{p.Name} {p.X} {p.Y} {p.Turn} {p.Size}"));
        Assert.Equal(Look(5), Look(5)); Assert.NotEqual(Look(5), Look(6));
    }

    [Fact] public void Lamps_light_their_room_but_not_through_walls()
    {
        for (ulong s = 1; s <= 12; s++)
        {
            var h = HouseGenerator.Generate(s); var light = new HouseLight(new HousePlan(h), Kit); float lit = 0; int n = 0;
            foreach (float c in light.Cells) Assert.True(c >= 0 && c < 6, $"seed {s}: {c}");
            foreach (var f in h.IndoorFloor) { int i = ((int)((f.Y + HouseLight.Margin) * HouseLight.PerMeter) * light.Width + (int)((f.X + HouseLight.Margin) * HouseLight.PerMeter)) * 4; lit += light.Cells[i]; n++; }
            Assert.InRange(lit / n, 0.08f, 1.2f); for (int i = 0; i < 4; i++) Assert.Equal(0, light.Cells[i * 4]);
        }
    }
}

using System;
using System.Collections.Generic;

namespace RaccoonRush.Core
{
    public enum Slot { Head, Face, Neck, Back, Tail }
    public enum Goal { None, Matches, Wins, HumanTrips, GoldenCans, OwnTraps, Tackles, DailyHouses }

    /// <summary>Something to wear. It has a price in shinies, or a goal that unlocks it, never both.</summary>
    public sealed class Item
    {
        public readonly string Id, Name; public readonly Slot Slot; public readonly int Price, GoalCount; public readonly Goal Goal;
        readonly Func<SoftItem[]> _physics;
        public Item(string id, string name, Slot slot, int price, Func<SoftItem[]> physics) { Id = id; Name = name; Slot = slot; Price = price; _physics = physics; }
        public Item(string id, string name, Slot slot, Goal goal, int count, Func<SoftItem[]> physics) : this(id, name, slot, 0, physics) { Goal = goal; GoalCount = count; }
        /// <summary>New moving parts for one wearer. Empty for solid items such as sunglasses.</summary>
        public SoftItem[] CreatePhysics() => _physics?.Invoke() ?? Array.Empty<SoftItem>();
    }

    public static class Catalog
    {
        static Vec3 V(float x, float y, float z) => new Vec3(x, y, z);
        static Func<SoftItem[]> P(Func<SoftItem> one) => () => new[] { one() };

        public static readonly Item[] All =
        {
            // Bought with shinies
            new Item("propeller", "Propeller cap", Slot.Head, 150, null),
            new Item("chef", "Chef hat", Slot.Head, 250, P(() => SoftItem.Rope(V(0, 1.70f, 0.02f), V(0, 2.05f, 0.02f), 4, 0.20f, 0.30f, "fdf6ec", 2f, 0.05f))),
            new Item("wizard", "Wizard hat", Slot.Head, 600, P(() => SoftItem.Rope(V(0, 1.70f, 0.02f), V(0, 2.55f, -0.10f), 7, 0.30f, 0.05f, "5b3fc4", 5f, 0.035f, "ffd34d", 0.08f))),
            new Item("crown", "Crown", Slot.Head, 1500, null),
            new Item("shades", "Sunglasses", Slot.Face, 250, null),
            new Item("monocle", "Monocle", Slot.Face, 400, P(() => SoftItem.Rope(V(0.30f, 1.22f, 0.44f), V(0.36f, 0.86f, 0.40f), 8, 0.012f, 0.012f, "f7c331"))),
            new Item("scarf", "Long scarf", Slot.Neck, 100, () => new[]
            {
                SoftItem.Rope(V(-0.12f, 0.98f, -0.34f), V(-0.20f, 0.12f, -0.62f), 9, 0.085f, 0.075f, "e63946"),
                SoftItem.Rope(V(0.10f, 0.98f, -0.34f), V(0.16f, 0.36f, -0.60f), 7, 0.085f, 0.075f, "e63946"),
            }),
            new Item("bell", "Cat bell", Slot.Neck, 150, P(() => SoftItem.Rope(V(0, 0.93f, 0.40f), V(0, 0.80f, 0.46f), 3, 0.02f, 0.02f, "f7c331", endRadius: 0.10f))),
            new Item("chain", "Gold chain", Slot.Neck, 800, P(() => SoftItem.Rope(V(0, 0.90f, 0.40f), V(0, 0.52f, 0.52f), 6, 0.035f, 0.035f, "f7c331", endRadius: 0.13f))),
            new Item("balloon", "Balloon", Slot.Back, 350, P(() => SoftItem.Rope(V(0.12f, 0.80f, -0.38f), V(0.30f, 2.45f, -0.70f), 12, 0.010f, 0.010f, "f3f0ea", -6f, 0, "ff5d73", 0.32f, 0.975f))),
            new Item("cape", "Hero cape", Slot.Back, 500, P(() => SoftItem.Cape(0.56f, 1.05f, 0.88f, "d62839"))),
            new Item("ribbon", "Tail ribbon", Slot.Tail, 120, () => new[]
            {
                SoftItem.Rope(V(0.16f, 0.72f, -0.98f), V(0.30f, 0.30f, -1.05f), 6, 0.035f, 0.03f, "ff7eb6"),
                SoftItem.Rope(V(0.16f, 0.72f, -0.98f), V(0.06f, 0.34f, -1.10f), 6, 0.035f, 0.03f, "ff7eb6"),
            }),
            new Item("cans", "Just Married cans", Slot.Tail, 300, () => new[]
            {
                SoftItem.Rope(V(0.10f, 0.45f, -0.70f), V(-0.10f, 0.10f, -1.40f), 9, 0.012f, 0.012f, "f3f0ea", endColor: "b9c2cf", endRadius: 0.11f),
                SoftItem.Rope(V(0.10f, 0.45f, -0.70f), V(0.35f, 0.10f, -1.25f), 8, 0.012f, 0.012f, "f3f0ea", endColor: "b9c2cf", endRadius: 0.11f),
            }),
            // Earned by playing, never sold: these are the ones to show off
            new Item("nightcap", "The human's nightcap", Slot.Head, Goal.HumanTrips, 10, P(() => SoftItem.Rope(V(0, 1.66f, 0), V(0.30f, 2.15f, -0.45f), 9, 0.30f, 0.05f, "3a6ea5", 9.8f, 0.006f, "ffffff", 0.11f))),
            new Item("banana", "Banana hat", Slot.Head, Goal.OwnTraps, 5, () => new[]
            {
                SoftItem.Rope(V(0, 1.76f, 0), V(0.50f, 1.52f, 0.10f), 6, 0.075f, 0.03f, "ffd93b", 6f, 0.04f), SoftItem.Rope(V(0, 1.76f, 0), V(-0.50f, 1.52f, 0.10f), 6, 0.075f, 0.03f, "ffd93b", 6f, 0.04f),
                SoftItem.Rope(V(0, 1.76f, 0), V(0, 1.56f, -0.46f), 6, 0.075f, 0.03f, "ffd93b", 6f, 0.04f),
            }),
            new Item("medal", "Champion medal", Slot.Neck, Goal.Wins, 10, P(() => SoftItem.Rope(V(0, 0.92f, 0.40f), V(0, 0.60f, 0.52f), 5, 0.04f, 0.04f, "2f8fe8", endColor: "ffd34d", endRadius: 0.13f))),
            new Item("goldcape", "Golden cape", Slot.Back, Goal.GoldenCans, 25, P(() => SoftItem.Cape(0.56f, 1.15f, 0.92f, "f2b632"))),
            new Item("bandana", "Brawler's bandana", Slot.Face, Goal.Tackles, 100, () => new[]
            {
                SoftItem.Rope(V(0.05f, 1.38f, -0.42f), V(0.16f, 1.05f, -0.72f), 6, 0.05f, 0.035f, "d62839"), SoftItem.Rope(V(-0.05f, 1.38f, -0.42f), V(-0.10f, 1.10f, -0.76f), 6, 0.05f, 0.035f, "d62839"),
            }),
            new Item("lantern", "Moon lantern", Slot.Tail, Goal.DailyHouses, 7, P(() => SoftItem.Rope(V(0.12f, 1.22f, -0.96f), V(0.12f, 0.95f, -1.15f), 5, 0.012f, 0.012f, "f3f0ea", endColor: "ffe9a8", endRadius: 0.13f))),
        };

        /// <summary>
        /// Items are measured on one reference raccoon. This says which point of the item goes to the wearer's anchor for its slot, and how big it is.
        /// </summary>
        public static void Fit(Item i, out Vec3 from, out float scale, out bool tip)
        {
            tip = i.Id == "lantern";
            switch (i.Slot)
            {
                case Slot.Head: from = V(0, 1.66f, 0.02f); scale = 0.80f; return;
                case Slot.Face: from = i.Id == "bandana" ? V(0, 1.36f, 0.47f) : V(0, 1.31f, 0.50f); scale = i.Id == "bandana" ? 0.95f : 1; return;
                case Slot.Neck: from = V(0, 0.97f, 0.02f); scale = 0.42f; return;
                case Slot.Back: from = i.Id == "balloon" ? V(0.12f, 0.80f, -0.38f) : V(0, 0.98f, -0.38f); scale = i.Id == "balloon" ? 0.80f : 0.55f; return;
                default: from = i.Id == "ribbon" ? V(0.16f, 0.72f, -0.98f) : i.Id == "lantern" ? V(0.12f, 1.22f, -0.96f) : V(0.10f, 0.45f, -0.70f); scale = 0.65f; return;
            }
        }

        public static Item Find(string id) => Array.Find(All, i => i.Id == id);
    }
}

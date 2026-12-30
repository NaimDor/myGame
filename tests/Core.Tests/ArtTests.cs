using System;
using System.IO;
using System.Linq;
using RaccoonRush.Core;
using Xunit;

/// <summary>The model files hold everything the game asks for, and nothing in them is broken.</summary>
public class ArtTests
{
    static readonly string Root = Find();
    static string Find() { var d = new DirectoryInfo(AppContext.BaseDirectory); while (!Directory.Exists(Path.Combine(d.FullName, "Unity"))) d = d.Parent; return d.FullName; }
    static byte[] File_(string name) => File.ReadAllBytes(Path.Combine(Root, "Unity/Assets/Resources", name));

    [Fact] public void Every_prop_is_there()
    {
        var kit = new HouseKit(File_("Props.bytes")); var need = Enumerable.Range(0, LootKind.All.Length).Select(i => "loot" + i).Concat(new[] { "air_gadget1", "air_gadget2", "gadget3", "gadget4", "air_gadget5", "air_gadget6", "gadget7", "gadget8", "air_star", "air_spark", "air_puff", "air_drop", "air_coin", "air_note", "air_z", "air_shout", "air_dash", "air_blanket", "air_end", "stage" });
        foreach (string n in need) Assert.True(kit.Has(n), n);
        // Every outfit is made of something: a solid part, soft parts, or both.
        foreach (var i in Catalog.All) Assert.True(kit.Has("air_" + i.Id) || i.CreatePhysics().Length > 0, i.Id);
        foreach (var p in kit.All) { Assert.All(p.Vertices, v => Assert.True(v.Finite)); Assert.All(p.Triangles, t => Assert.InRange((int)t, 0, p.Vertices.Length - 1)); }
        for (int i = 0; i < LootKind.All.Length; i++) { float low = kit["loot" + i].Vertices.Min(v => v.Y); Assert.InRange(low, -0.05f, 0.05f); }   // stands on the floor
    }

    [Theory] [InlineData("human", 1.9f, 2.4f)] [InlineData("dog", 0.9f, 1.3f)] public void Actors_are_whole(string name, float low, float high)
    {
        var a = ActorModel.Load(File_("Actors.bytes"))[name]; int n = a.Vertices.Length; Assert.InRange(a.Vertices.Max(v => v.Y), low, high); Assert.InRange(a.Vertices.Min(v => v.Y), -0.03f, 0.03f);
        Assert.All(a.Triangles, t => Assert.InRange((int)t, 0, n - 1)); Assert.All(a.BoneA.Concat(a.BoneB), b => Assert.InRange(b, 0, a.Bones.Length - 1)); Assert.All(a.ShareB, s => Assert.InRange(s, 0, 1));
        for (int i = 0; i < a.Bones.Length; i++) Assert.True(a.Parents[i] < i, a.Bones[i]);   // parents come first
        Assert.True(a.Vertices[Array.IndexOf(a.Vertices, a.Vertices.OrderByDescending(v => v.Z).First())].Z > 0.2f);   // looks along +Z
        string view = File.ReadAllText(Path.Combine(Root, "Unity/Assets/Game/HumanView.cs")); string part = name == "human" ? view.Substring(0, view.IndexOf("class DogView")) : view.Substring(view.IndexOf("class DogView"));
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(part, "(?:Turn|Show)\\(\"(\\w+)\"[,)]")) if (m.Groups[1].Value != "leg" && m.Groups[1].Value != "paw") Assert.Contains(m.Groups[1].Value, a.Bones);
    }
}

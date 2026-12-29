using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using RaccoonRush.Core;
using Xunit;

public class RaccoonTests
{
    static string Folder([CallerFilePath] string me = "") => Path.Combine(Path.GetDirectoryName(me), "../../Unity/Assets/Resources/Raccoons");
    static RaccoonModel Load(string who) => new RaccoonModel(File.ReadAllBytes(Path.Combine(Folder(), who + ".bytes")));
    static readonly Dictionary<string, RaccoonState> States = new Dictionary<string, RaccoonState>
    {
        ["idle"] = new RaccoonState(), ["creep"] = new RaccoonState { Speed = 1.5f }, ["run"] = new RaccoonState { Speed = 7 }, ["carry"] = new RaccoonState { Speed = 4, Load = 4 }, ["stand"] = new RaccoonState { Load = 8 },
        ["dash"] = new RaccoonState { Speed = 16, Dashing = true }, ["stuck"] = new RaccoonState { Stuck = true, Load = 1 }, ["win"] = new RaccoonState { Winner = true }, ["lose"] = new RaccoonState { Loser = true },
        ["stun"] = new RaccoonState { StunLeft = 0.6f }, ["panic"] = new RaccoonState { Speed = 6, Splatted = true, Scared = true, Turning = 9 },
    };

    /// <summary>The skin as the phone will draw it: every vertex moved by its bones.</summary>
    static Vec3[] Skin(RaccoonModel m, RaccoonRig rig)
    {
        var o = new Vec3[m.Vertices.Length];
        for (int i = 0; i < o.Length; i++)
        {
            Vec3 v = m.Vertices[i], sum = new Vec3(0, 0, 0);
            for (int k = i * 4; k < i * 4 + 4; k++)
            {
                if (m.BoneWeight[k] <= 0) continue; var a = rig.Bind[m.BoneIndex[k]]; var b = rig.Bones[m.BoneIndex[k]]; Vec3 l = a.Rot.Inverse * (v - a.Pos);
                sum += (b.Pos + b.Rot * new Vec3(l.X * b.Scale.X, l.Y * b.Scale.Y, l.Z * b.Scale.Z)) * m.BoneWeight[k];
            }
            o[i] = sum;
        }
        return o;
    }

    [Fact] public void Every_character_has_a_light_and_complete_model()
    {
        Assert.Equal(RaccoonModel.All.Length, RaccoonModel.Names.Length); Assert.Equal(RaccoonModel.All.Length, RaccoonModel.Colors.Distinct().Count());
        foreach (string who in RaccoonModel.All)
        {
            var m = Load(who); Assert.True(File.Exists(Path.Combine(Folder(), who + ".png"))); Assert.InRange(m.Triangles.Length / 3, 5000, 15000);
            Assert.All(m.Triangles, t => Assert.InRange((int)t, 0, m.Vertices.Length - 1)); Assert.All(m.BoneIndex, b => Assert.InRange((int)b, 0, RaccoonRig.BoneCount - 1));
            for (int i = 0; i < m.BoneWeight.Length; i += 4) Assert.Equal(1, m.BoneWeight[i] + m.BoneWeight[i + 1] + m.BoneWeight[i + 2] + m.BoneWeight[i + 3], 2);
        }
    }

    [Fact] public void No_move_breaks_the_body_or_sinks_into_the_floor()
    {
        System.Threading.Tasks.Parallel.ForEach(RaccoonModel.All, who =>
        {
            var m = Load(who);
            foreach (var s in States)
            {
                var rig = new RaccoonRig(m, 5);
                for (int f = 0; f < 90; f++)
                {
                    rig.Update(s.Value, 1 / 30f, Pose.Facing(new Vec3(0, 0, 0), 0, 0.75f)); if (f % 7 != 0) continue;
                    var skin = Skin(m, rig); float low = skin.Min(v => v.Y), high = skin.Max(v => v.Y);
                    Assert.All(skin, v => Assert.True(v.Finite)); Assert.True(low > -0.12f, $"{who} {s.Key} sinks to {low}"); Assert.True(high < 2.6f && skin.All(v => Math.Abs(v.X) < 1.6f && Math.Abs(v.Z) < 2), $"{who} {s.Key} is torn apart");
                }
            }
        });
    }

    [Fact] public void Runs_on_four_legs_empty_and_two_when_carrying()
    {
        float Head(RaccoonState s) { var rig = new RaccoonRig(Load("pip")); for (int i = 0; i < 60; i++) rig.Update(s, 1 / 60f, Pose.Facing(new Vec3(0, 0, 0), 0)); return rig.HeadTop.Y; }
        Assert.True(Head(States["run"]) < Head(States["carry"]) - 0.35f);
    }

    [Fact] public void Movement_is_smooth_even_when_everything_changes_at_once()
    {
        var rig = new RaccoonRig(Load("mochi"), 2); var rng = new Rng(4); var all = States.Values.ToArray(); RaccoonState s = all[0]; Vec3[] was = null;
        for (int f = 0; f < 3000; f++)
        {
            if (f % 25 == 0) { s = all[rng.Range(all.Length)]; if (rng.Value() < 0.3f) rig.Throw(); if (rng.Value() < 0.3f) rig.Hop(); if (rng.Value() < 0.3f) rig.Grab(); }
            rig.Update(s, 1 / 60f, Pose.Facing(new Vec3(0, 0, 0), 0)); var now = rig.Bones.Take(4).Select(b => b.Pos).ToArray();
            if (was != null) for (int i = 0; i < now.Length; i++) Assert.True((now[i] - was[i]).Length < 0.30f, $"bone {i} jumped {(now[i] - was[i]).Length} at frame {f}");
            was = now; Assert.All(rig.Bones, b => Assert.True(b.Pos.Finite));
        }
    }
}

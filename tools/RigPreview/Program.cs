// Plays the game's own raccoon animation and writes where every bone is, for tools/ArtStudies/rigview.py to draw.
//   dotnet run --project tools/RigPreview -- MODEL.bytes MOVE OUT.txt [frames per second]
using System; using System.Collections.Generic; using System.IO; using System.Linq; using RaccoonRush.Core;

var rig = new RaccoonRig(new RaccoonModel(File.ReadAllBytes(args[0])), 3); string move = args[1]; int fps = args.Length > 3 ? int.Parse(args[3]) : 24;
const float size = 0.75f;   // as in RaccoonView
// Each move: how long, and what the raccoon is doing at time t (real speed in metres per second).
var moves = new Dictionary<string, (float, Func<float, RaccoonState>, Action<float, float>)>
{
    ["idle"] = (4, t => new RaccoonState(), null), ["creep"] = (3, t => new RaccoonState { Speed = 1.1f }, null), ["run"] = (2, t => new RaccoonState { Speed = 5.2f }, null),
    ["turn"] = (2, t => new RaccoonState { Speed = 5.2f, Turning = 7 }, null), ["carry"] = (2, t => new RaccoonState { Speed = 3.6f, Load = 3 }, null), ["stand"] = (2, t => new RaccoonState { Load = 3 }, null),
    ["grab"] = (2, t => new RaccoonState { Speed = t < 0.7f ? 5.2f : 4, Load = t < 0.7f ? 0 : 2 }, (a, b) => { if (a < 0.7f && b >= 0.7f) rig.Grab(); }),
    ["throw"] = (1.5f, t => new RaccoonState { Speed = 0 }, (a, b) => { if (a < 0.4f && b >= 0.4f) rig.Throw(); }), ["bank"] = (1.5f, t => new RaccoonState { Load = t < 0.4f ? 3 : 0, Speed = t < 0.4f ? 3 : 0 }, (a, b) => { if (a < 0.4f && b >= 0.4f) rig.Hop(); }),
    ["slip"] = (2, t => new RaccoonState { Speed = t < 0.5f || t > 1.5f ? 5.2f : 0, StunLeft = t < 0.5f ? 0 : Math.Max(0, 1.5f - t) }, null), ["dash"] = (1, t => new RaccoonState { Speed = t > 0.4f && t < 0.58f ? 12 : 5.2f, Dashing = t > 0.4f && t < 0.58f }, null),
    ["glue"] = (1, t => new RaccoonState { Stuck = true, Load = 1 }, null), ["win"] = (3.66f, t => new RaccoonState { Winner = true }, null), ["lose"] = (2, t => new RaccoonState { Loser = true }, null), ["splat"] = (1, t => new RaccoonState { Speed = 5, Splatted = true, Scared = true }, null),
};
var (length, state, happen) = moves[move]; var lines = new List<string>(); float z = 0, yaw = 0, dt = 1f / fps;
for (float t = -1; t < length - dt / 2; t += dt)   // one second to settle in
{
    var s = state(Math.Max(t, 0)); z += s.Speed * dt; yaw += s.Turning * dt; s.Speed /= size; happen?.Invoke(t - dt, t);
    rig.Update(s, dt, Pose.Facing(new Vec3((float)Math.Sin(yaw) * z, 0, (float)Math.Cos(yaw) * z), yaw, size)); if (t < -dt / 2) continue;
    IEnumerable<float> All() { yield return rig.Stretch.X; yield return rig.Stretch.Y; yield return rig.Stretch.Z; yield return rig.Spin; yield return s.Speed; yield return rig.LootPos.X; yield return rig.LootPos.Y; yield return rig.LootPos.Z; foreach (var b in rig.Bones) foreach (float f in new[] { b.Pos.X, b.Pos.Y, b.Pos.Z, b.Rot.X, b.Rot.Y, b.Rot.Z, b.Rot.W, b.Scale.X, b.Scale.Y, b.Scale.Z }) yield return f; }
    lines.Add(string.Join(" ", All().Select(f => f.ToString("0.#####"))));
}
File.WriteAllLines(args[2], new[] { string.Join(" ", rig.Bind.SelectMany(b => new[] { b.Pos.X, b.Pos.Y, b.Pos.Z, b.Rot.X, b.Rot.Y, b.Rot.Z, b.Rot.W }).Select(f => f.ToString("0.#####"))) }.Concat(lines));

// Runs three dressed raccoons through sprint, stop and turn with the game's own cloth physics,
// and writes every frame as JSON for tools/ArtStudies to render.
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using RaccoonRush.Core;

const int fps = 24, frames = 72, warmup = 3; const float loop = frames / (float)fps;
string[][] outfits = { new[] { "nightcap", "cape" }, new[] { "propeller", "chain", "balloon" }, new[] { "wizard", "scarf", "cans" } };
Vec3[] centre = { new(0.05f, 0.03f, 1.05f), new(-1.75f, 0, -0.95f), new(1.75f, 0, -0.95f) };   // Y up, Z towards the camera
var actors = outfits.Select((ids, a) =>
{
    var soft = ids.SelectMany(id => Catalog.Find(id).CreatePhysics()).ToArray(); float reach = a == 0 ? 1.15f : 0.62f;
    (Pose pose, float speed) At(float t)
    {
        // There and back with a hard stop at each end: smooth start, sharp finish.
        float u = ((t / loop + a * 0.21f) % 1 + 1) % 1; bool back = u >= 0.5f; float h = back ? u * 2 - 1 : u * 2;
        float Ease(float x) => x < 0.72f ? (float)Math.Pow(x / 0.72f, 1.45) : 1; float x = Ease(h) * 2 - 1, v = Ease(Math.Min(1, h + 0.01f)) - Ease(h);
        float turn = Math.Clamp((h - 0.80f) / 0.20f, 0, 1); turn = turn * turn * (3 - 2 * turn);
        // Faces the way it runs, angled to the camera, and turns through the camera.
        float side = 1.02f, yaw = back ? -side + 2 * side * turn : side - 2 * side * turn; if (back) x = -x;
        float step = t * 2 * MathF.PI * 4 / loop * 2, hop = v > 0 ? MathF.Abs(MathF.Sin(step)) * 0.085f : 0;
        return (Pose.Facing(centre[a] + new Vec3(x * reach, hop, 0), yaw), v * 100);
    }
    for (int i = -fps * warmup * 5; i < 0; i++) foreach (var s in soft) s.Step(At(i / (fps * 5f)).pose, 1 / (fps * 5f));
    var all = Enumerable.Range(0, frames).Select(f =>
    {
        for (int k = 1; k <= 5; k++) foreach (var s in soft) s.Step(At((f - 1 + k / 5f) / fps).pose, 1 / (fps * 5f));
        var (p, speed) = At(f / (float)fps);
        return new { pos = A(p.Pos), yaw = Math.Atan2(p.Forward.X, p.Forward.Z), speed, points = soft.Select(s => s.Points.Select(A).ToArray()).ToArray() };
    }).ToArray();
    return new { ids, parts = soft.Select(s => new { columns = s.Columns, radius = s.Radius, color = s.Color, end = s.EndColor, endRadius = s.EndRadius }), frames = all };
}).ToArray();
static float[] A(Vec3 v) => new[] { v.X, v.Y, v.Z };
File.WriteAllText(args[0], JsonSerializer.Serialize(new { fps, actors })); Console.WriteLine($"{actors.Length} raccoons, {frames} frames");

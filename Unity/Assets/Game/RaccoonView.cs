using System.Collections.Generic;
using RaccoonRush.Core;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>One raccoon on screen: the skinned model, moved by RaccoonRig, and whatever it wears.</summary>
    public sealed class RaccoonView
    {
        public const float Size = 0.92f;   // model metres to game metres
        static readonly RaccoonModel[] Models = new RaccoonModel[RaccoonModel.All.Length]; static readonly Mesh[] Meshes = new Mesh[RaccoonModel.All.Length]; static readonly Material[] Paints = new Material[RaccoonModel.All.Length];
        static readonly Dictionary<int, Mesh> Rings = new Dictionary<int, Mesh>();

        public readonly RaccoonRig Rig; public readonly Transform Root, Body, Paws; readonly Transform[] _bones = new Transform[RaccoonRig.BoneCount]; readonly SkinnedMeshRenderer _skin;
        readonly OutfitView _outfit; readonly Transform _stars; readonly float _size; float _yaw; bool _first = true;

        public RaccoonView(Transform parent, int who, IEnumerable<Item> outfit, uint seed, float size = Size)
        {
            Prepare(who); _size = size; Rig = new RaccoonRig(Models[who], seed);
            Root = new GameObject(RaccoonModel.Names[who]).transform; Root.SetParent(parent, false); Body = new GameObject("Body").transform; Body.SetParent(Root, false); Body.localScale = Vector3.one * size;
            for (int i = 0; i < _bones.Length; i++) { _bones[i] = new GameObject("Bone" + i).transform; _bones[i].SetParent(Body, false); }
            _skin = new GameObject("Skin").AddComponent<SkinnedMeshRenderer>(); _skin.transform.SetParent(Body, false); _skin.sharedMesh = Meshes[who]; _skin.bones = _bones; _skin.sharedMaterial = Paints[who];
            _skin.quality = SkinQuality.Bone4; _skin.localBounds = new Bounds(new Vector3(0, 0.9f, -0.3f), new Vector3(3, 3, 3.5f));
            Paws = new GameObject("Paws").transform; Paws.SetParent(Body, false);
            _stars = new GameObject("Stars").transform; _stars.SetParent(Body, false);
            for (int i = 0; i < 4; i++) Art.Make(_stars, "air_star", null, false).transform.localScale = Vector3.one * 0.24f;
            _outfit = new OutfitView(this, parent, outfit); Pose(new RaccoonState(), Vector3.zero, Vector3.forward, 0.02f);
        }

        static void Prepare(int who)
        {
            if (Meshes[who] != null) return; string id = RaccoonModel.All[who];
            var m = Models[who] = new RaccoonModel(Resources.Load<TextAsset>("Raccoons/" + id).bytes); int n = m.Vertices.Length;
            var v = new Vector3[n]; var nm = new Vector3[n]; var uv = new Vector2[n]; var w = new BoneWeight[n]; var t = new int[m.Triangles.Length];
            for (int i = 0; i < n; i++)
            {
                v[i] = From(m.Vertices[i]); nm[i] = From(m.Normals[i]); uv[i] = new Vector2(m.UV[i * 2], m.UV[i * 2 + 1]); int k = i * 4;
                w[i] = new BoneWeight { boneIndex0 = m.BoneIndex[k], boneIndex1 = m.BoneIndex[k + 1], boneIndex2 = m.BoneIndex[k + 2], boneIndex3 = m.BoneIndex[k + 3], weight0 = m.BoneWeight[k], weight1 = m.BoneWeight[k + 1], weight2 = m.BoneWeight[k + 2], weight3 = m.BoneWeight[k + 3] };
            }
            for (int i = 0; i < t.Length; i++) t[i] = m.Triangles[i];
            var bind = new Matrix4x4[RaccoonRig.BoneCount]; var rest = new RaccoonRig(m).Bind;
            for (int i = 0; i < bind.Length; i++) bind[i] = Matrix4x4.TRS(From(rest[i].Pos), From(rest[i].Rot), Vector3.one).inverse;
            Meshes[who] = new Mesh { name = id, vertices = v, normals = nm, uv = uv, triangles = t, boneWeights = w, bindposes = bind }; Meshes[who].UploadMeshData(true);
            Paints[who] = new Material(Resources.Load<Shader>("Toy")) { mainTexture = Resources.Load<Texture2D>("Raccoons/" + id) };
        }

        public static Vector3 From(Vec3 v) => new Vector3(v.X, v.Y, v.Z);
        public static Quaternion From(Quat q) => new Quaternion(q.X, q.Y, q.Z, q.W);
        public static Vec3 To(Vector3 v) => new Vec3(v.x, v.y, v.z);

        /// <summary>Call every frame. Speed in the state is in real metres per second.</summary>
        public void Pose(RaccoonState s, Vector3 at, Vector3 facing, float dt)
        {
            Root.localPosition = at; float want = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg, was = _yaw; _yaw = _first ? want : Mathf.LerpAngle(_yaw, want, 1 - Mathf.Exp(-14 * dt)); _first = false;
            Root.localRotation = Quaternion.Euler(0, _yaw, 0); s.Speed /= _size; s.Turning = dt > 0 && s.Speed > 1 ? Mathf.DeltaAngle(was, _yaw) * Mathf.Deg2Rad / dt : 0;
            Rig.Update(s, dt, new Core.Pose(To(Root.position), To(Root.right * _size), To(Root.up * _size), To(Root.forward * _size)));
            Body.localScale = From(Rig.Stretch) * _size; Body.localRotation = Quaternion.Euler(0, Rig.Spin * Mathf.Rad2Deg, 0);
            for (int i = 0; i < _bones.Length; i++) { var b = Rig.Bones[i]; _bones[i].localPosition = From(b.Pos); _bones[i].localRotation = From(b.Rot); _bones[i].localScale = From(b.Scale); }
            Paws.localPosition = From(Rig.LootPos); Paws.localRotation = From(Rig.LootRot);
            if (_stars.gameObject.activeSelf != Rig.Dizzy) _stars.gameObject.SetActive(Rig.Dizzy);
            if (Rig.Dizzy)
            {
                _stars.localPosition = From(Rig.HeadTop) + Vector3.up * 0.10f;
                for (int i = 0; i < 4; i++) { float a = Time.time * 5 + i * Mathf.PI / 2; var t = _stars.GetChild(i); t.localPosition = new Vector3(Mathf.Cos(a) * 0.34f, Mathf.Sin(a * 2) * 0.05f, Mathf.Sin(a) * 0.34f); t.localRotation = Quaternion.Inverse(Body.rotation) * Quaternion.Euler(MatchView.Pitch, 0, Time.time * 200); }
            }
            _outfit.Draw(dt);
        }

        /// <summary>Just above the ears, in the world.</summary>
        public Vector3 Top => Root.position + Vector3.up * (Rig.HeadTop.Y * _size + 0.28f);

        public void Show(bool on) { if (Body.gameObject.activeSelf != on) Body.gameObject.SetActive(on); }
        public void Kick(Vector3 velocity) { _outfit.Kick(velocity); Rig.Kick(To(velocity)); }
        public void Dispose() { _outfit.Dispose(); Object.Destroy(Root.gameObject); }

        /// <summary>A coloured ring on the floor with soft rounded edges, so each player is easy to follow.</summary>
        public static GameObject Ring(Transform parent, Color c, float radius)
        {
            Color32 paint = c; int key = Mathf.RoundToInt(radius * 100) * 397 ^ (paint.r << 16 | paint.g << 8 | paint.b); paint.a = 92; const float half = 0.042f;   // glows a little
            if (!Rings.TryGetValue(key, out var mesh) || mesh == null)
            {
                const int n = 48, rows = 5; var v = new Vector3[n * rows]; var up = new Vector3[n * rows]; var k = new Color32[n * rows]; var uv = new Vector2[n * rows]; var t = new List<int>();
                for (int i = 0; i < n; i++) for (int r = 0; r < rows; r++)
                {
                    float a = i * Mathf.PI * 2 / n, b = r * Mathf.PI / (rows - 1); Vector3 o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); int q = i * rows + r, w = (i + 1) % n * rows + r;
                    v[q] = o * (radius - half + half * Mathf.Cos(b)) + Vector3.up * (0.030f * Mathf.Sin(b)); up[q] = (o * Mathf.Cos(b) + Vector3.up * (0.4f + Mathf.Sin(b))).normalized; k[q] = paint; uv[q] = Vector2.one;
                    if (r + 1 < rows) t.AddRange(new[] { q, q + 1, w, w, q + 1, w + 1 });
                }
                mesh = Rings[key] = new Mesh { name = "Ring", vertices = v, normals = up, colors32 = k, uv = uv, triangles = t.ToArray() };
            }
            return Art.Make(parent, mesh, null, false);
        }
    }
}

using System.Collections.Generic;
using RaccoonRush.Core;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>One raccoon on screen: the skinned model, moved by RaccoonRig, and whatever it wears.</summary>
    public sealed class RaccoonView
    {
        public const float Size = 0.75f;   // model metres to game metres
        static readonly RaccoonModel[] Models = new RaccoonModel[RaccoonModel.All.Length]; static readonly Mesh[] Meshes = new Mesh[RaccoonModel.All.Length]; static readonly Material[] Paints = new Material[RaccoonModel.All.Length];
        static Mesh _star, _ring;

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
            _stars = new GameObject("Stars").transform; _stars.SetParent(Body, false); Material gold = Art.Paint(new Color(1f, 0.82f, 0.25f));
            for (int i = 0; i < 4; i++) Shape(_stars, Star(), gold).transform.localScale = Vector3.one * 0.10f;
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
                for (int i = 0; i < 4; i++) { float a = Time.time * 5 + i * Mathf.PI / 2; var t = _stars.GetChild(i); t.localPosition = new Vector3(Mathf.Cos(a) * 0.34f, Mathf.Sin(a * 2) * 0.05f, Mathf.Sin(a) * 0.34f); t.localRotation = Quaternion.Euler(50, Time.time * 200, 0); }
            }
            _outfit.Draw(dt);
        }

        public void Show(bool on) { if (Body.gameObject.activeSelf != on) Body.gameObject.SetActive(on); }
        public void Kick(Vector3 velocity) { _outfit.Kick(velocity); Rig.Kick(To(velocity)); }
        public void Dispose() { _outfit.Dispose(); Object.Destroy(Root.gameObject); }

        /// <summary>A flat coloured ring on the floor, so each player is easy to follow.</summary>
        public static GameObject Ring(Transform parent, Color c, float radius)
        {
            if (_ring == null)
            {
                const int n = 40; var v = new Vector3[n * 2]; var t = new int[n * 6]; var up = new Vector3[n * 2];
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2 / n; v[i * 2] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); v[i * 2 + 1] = v[i * 2] * 0.86f; up[i * 2] = up[i * 2 + 1] = Vector3.up; int p = i * 2, q = (i + 1) % n * 2;
                    new[] { p, p + 1, q, q, p + 1, q + 1 }.CopyTo(t, i * 6);
                }
                _ring = new Mesh { vertices = v, normals = up, triangles = t };
            }
            var g = Shape(parent, _ring, Art.Paint(c)); g.transform.localScale = Vector3.one * radius; g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g;
        }

        static GameObject Shape(Transform parent, Mesh mesh, Material paint)
        {
            var g = new GameObject(mesh.name); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = paint; return g;
        }

        static Mesh Star()
        {
            if (_star != null) return _star; var v = new List<Vector3>(); var t = new List<int>();
            for (int side = -1; side <= 1; side += 2) for (int i = 0; i < 10; i++)
            {
                Vector3 P(int k) { float a = k * Mathf.PI / 5, r = k % 2 == 0 ? 1 : 0.48f; return new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r); }
                int n = v.Count; v.Add(new Vector3(0, 0.35f * side, 0)); v.Add(P(i)); v.Add(P(i + 1)); t.AddRange(side > 0 ? new[] { n, n + 1, n + 2 } : new[] { n, n + 2, n + 1 });
            }
            _star = new Mesh { name = "Star", vertices = v.ToArray(), triangles = t.ToArray() }; _star.RecalculateNormals(); return _star;
        }
    }
}

using System.Collections.Generic;
using RaccoonRush.Core;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>A jointed character on screen. HumanView and DogView turn its bones.</summary>
    public sealed class Figure
    {
        static Dictionary<string, ActorModel> _models; static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
        public readonly Transform Root; readonly Dictionary<string, Transform> _bones = new Dictionary<string, Transform>(); readonly Transform _stars;

        public Figure(Transform parent, string name, float size)
        {
            if (_models == null) _models = ActorModel.Load(Resources.Load<TextAsset>("Actors").bytes); var m = _models[name]; int nb = m.Bones.Length;
            Root = new GameObject(name).transform; Root.SetParent(parent, false); Root.localScale = Vector3.one * size; var bones = new Transform[nb];
            for (int i = 0; i < nb; i++)
            {
                var b = bones[i] = new GameObject(m.Bones[i]).transform; bool top = m.Parents[i] < 0; b.SetParent(top ? Root : bones[m.Parents[i]], false);
                b.localPosition = RaccoonView.From(top ? m.Pivots[i] : m.Pivots[i] - m.Pivots[m.Parents[i]]); _bones[m.Bones[i]] = b;
            }
            if (!Meshes.TryGetValue(name, out var mesh) || mesh == null)
            {
                int n = m.Vertices.Length; var v = new Vector3[n]; var nm = new Vector3[n]; var c = new Color32[n]; var s = new Vector2[n]; var w = new BoneWeight[n]; var t = new int[m.Triangles.Length]; var bind = new Matrix4x4[nb];
                for (int i = 0; i < n; i++)
                {
                    v[i] = RaccoonView.From(m.Vertices[i]); nm[i] = RaccoonView.From(m.Normals[i]); c[i] = new Color32(m.Colors[i * 4], m.Colors[i * 4 + 1], m.Colors[i * 4 + 2], m.Colors[i * 4 + 3]); s[i] = new Vector2(m.Shade[i], 0);
                    float b = m.ShareB[i]; w[i] = b > 0.5f ? new BoneWeight { boneIndex0 = m.BoneB[i], boneIndex1 = m.BoneA[i], weight0 = b, weight1 = 1 - b } : new BoneWeight { boneIndex0 = m.BoneA[i], boneIndex1 = m.BoneB[i], weight0 = 1 - b, weight1 = b };
                }
                for (int i = 0; i < t.Length; i++) t[i] = m.Triangles[i];
                for (int i = 0; i < nb; i++) bind[i] = Matrix4x4.Translate(-RaccoonView.From(m.Pivots[i]));
                mesh = Meshes[name] = new Mesh { name = name, vertices = v, normals = nm, colors32 = c, uv = s, triangles = t, boneWeights = w, bindposes = bind }; mesh.UploadMeshData(true);
            }
            var skin = new GameObject("Skin").AddComponent<SkinnedMeshRenderer>(); skin.transform.SetParent(Root, false); skin.sharedMesh = mesh; skin.bones = bones; skin.sharedMaterial = Art.Paint; skin.quality = SkinQuality.Bone2;
            skin.localBounds = new Bounds(new Vector3(0, 1, 0), new Vector3(4, 4, 4));
            _stars = new GameObject("Stars").transform; _stars.SetParent(parent, false); for (int i = 0; i < 4; i++) Art.Make(_stars, "air_star", null, false).transform.localScale = Vector3.one * 0.26f; _stars.gameObject.SetActive(false);
        }

        public Transform this[string bone] => _bones[bone];
        /// <summary>Degrees. Positive X nods forward: it takes what hangs down backwards and what stands up forwards.</summary>
        public void Turn(string bone, float x, float y = 0, float z = 0) => _bones[bone].localRotation = Quaternion.Euler(x, y, z);
        public void Show(string bone, bool on, float size = 1) => _bones[bone].localScale = on ? Vector3.one * size : Vector3.zero;

        /// <summary>Dizzy stars going round this point.</summary>
        public void Dizzy(bool on, Vector3 above)
        {
            if (_stars.gameObject.activeSelf != on) _stars.gameObject.SetActive(on); if (!on) return; _stars.position = above;
            for (int i = 0; i < 4; i++) { float a = Time.time * 5 + i * Mathf.PI / 2; var t = _stars.GetChild(i); t.localPosition = new Vector3(Mathf.Cos(a) * 0.48f, Mathf.Sin(a * 2) * 0.05f, Mathf.Sin(a) * 0.48f); t.localRotation = Quaternion.Euler(MatchView.Pitch, 0, Time.time * 160); }
        }
    }
}

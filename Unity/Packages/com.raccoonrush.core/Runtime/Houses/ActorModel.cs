using System.Collections.Generic;
using System.IO;

namespace RaccoonRush.Core
{
    /// <summary>
    /// The human or the dog: a jointed figure as written by tools/ArtStudies/actors.py, in game space (Y up, facing +Z).
    /// Every bone starts unturned at its pivot; each vertex follows bone A, or B by the given share.
    /// </summary>
    public sealed class ActorModel
    {
        public string Name; public string[] Bones; public int[] Parents; public Vec3[] Pivots;
        public Vec3[] Vertices, Normals; public float[] Shade, ShareB; public byte[] Colors; public int[] BoneA, BoneB; public ushort[] Triangles;

        public static Dictionary<string, ActorModel> Load(byte[] file)
        {
            using var r = new BinaryReader(new MemoryStream(file)); var all = new Dictionary<string, ActorModel>();
            if (new string(r.ReadChars(4)) != "ACT1") throw new InvalidDataException("Not an actor file");
            Vec3 V() => RaccoonModel.ToGame(new Vec3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
            for (int left = r.ReadInt32(); left > 0; left--)
            {
                var a = new ActorModel { Name = r.ReadString() }; int nb = r.ReadInt32(), nv = r.ReadInt32(), nt = r.ReadInt32();
                a.Bones = new string[nb]; a.Parents = new int[nb]; a.Pivots = new Vec3[nb]; for (int i = 0; i < nb; i++) { a.Bones[i] = r.ReadString(); a.Parents[i] = r.ReadInt32(); a.Pivots[i] = V(); }
                a.Vertices = new Vec3[nv]; for (int i = 0; i < nv; i++) a.Vertices[i] = V();
                a.Normals = new Vec3[nv]; a.Shade = new float[nv]; for (int i = 0; i < nv; i++) { a.Normals[i] = RaccoonModel.ToGame(new Vec3(r.ReadSByte() / 127f, r.ReadSByte() / 127f, r.ReadSByte() / 127f)); a.Shade[i] = r.ReadSByte() / 254f + 0.5f; }
                a.Colors = r.ReadBytes(nv * 4); a.BoneA = new int[nv]; a.BoneB = new int[nv]; a.ShareB = new float[nv]; for (int i = 0; i < nv; i++) { a.BoneA[i] = r.ReadByte(); a.BoneB[i] = r.ReadByte(); a.ShareB[i] = r.ReadByte() / 255f; r.ReadByte(); }
                a.Triangles = new ushort[nt * 3]; for (int i = 0; i < a.Triangles.Length; i += 3) { a.Triangles[i] = r.ReadUInt16(); a.Triangles[i + 2] = r.ReadUInt16(); a.Triangles[i + 1] = r.ReadUInt16(); }
                all[a.Name] = a;
            }
            return all;
        }
    }
}

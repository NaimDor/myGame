using System;
using System.IO;

namespace RaccoonRush.Core
{
    /// <summary>
    /// One playable raccoon, as written by tools/ArtStudies/model.py. The file is in art space (metres, Z up, facing -Y, right-handed);
    /// everything public here is in game space (Y up, facing +Z, left-handed, clockwise front faces) as Unity wants it.
    /// </summary>
    public sealed class RaccoonModel
    {
        public static readonly string[] All = { "pip", "button", "slick", "scrap", "mochi", "luna" };
        public static readonly string[] Names = { "Pip", "Button", "Slick", "Scrap", "Mochi", "Luna" };
        /// <summary>Scarf colours. They are also each player's colour in a match, so all six differ.</summary>
        public static readonly string[] Colors = { "2f8fe8", "ff7aa8", "8a5cf0", "f2662f", "38b98a", "f2c14e" };

        public readonly Vec3[] Vertices, Normals; public readonly float[] UV; public readonly byte[] BoneIndex; public readonly float[] BoneWeight; public readonly ushort[] Triangles;
        internal readonly Vec3[] Bind;   // art-space joints, in the order Joints reads them
        internal readonly float Slim, Leg, Arm, Tail, HeadScale, EarX, EarTilt, Lid, LidTilt, HeadHeight, Eye, BindLean, ScarfRadius; internal readonly bool OpenMouth;

        public RaccoonModel(byte[] file)
        {
            using var r = new BinaryReader(new MemoryStream(file));
            if (new string(r.ReadChars(4)) != "RCN1") throw new InvalidDataException("Not a raccoon model");
            int nv = r.ReadInt32(), nt = r.ReadInt32(), bones = r.ReadInt32(), joints = r.ReadInt32(), numbers = r.ReadInt32();
            if (bones != RaccoonRig.BoneCount || numbers != 14) throw new InvalidDataException("The raccoon model is from another version. Run tools/ArtStudies/model.py again.");
            var n = new float[numbers]; for (int i = 0; i < numbers; i++) n[i] = r.ReadSingle();
            Slim = n[0]; Leg = n[1]; Arm = n[2]; Tail = n[3]; HeadScale = n[4]; EarX = n[5]; EarTilt = n[6]; Lid = n[7]; LidTilt = n[8]; OpenMouth = n[9] > 0; HeadHeight = n[10]; Eye = n[11]; BindLean = n[12]; ScarfRadius = n[13];
            Vec3 V() => new Vec3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            Bind = new Vec3[joints]; for (int i = 0; i < joints; i++) Bind[i] = V();
            Vertices = new Vec3[nv]; for (int i = 0; i < nv; i++) Vertices[i] = ToGame(V());
            Normals = new Vec3[nv]; for (int i = 0; i < nv; i++) Normals[i] = ToGame(V());
            UV = new float[nv * 2]; for (int i = 0; i < UV.Length; i++) UV[i] = r.ReadSingle();
            BoneIndex = r.ReadBytes(nv * 4);
            BoneWeight = new float[nv * 4]; for (int i = 0; i < BoneWeight.Length; i++) BoneWeight[i] = r.ReadSingle();
            Triangles = new ushort[nt * 3]; for (int i = 0; i < Triangles.Length; i += 3) { Triangles[i] = r.ReadUInt16(); Triangles[i + 2] = r.ReadUInt16(); Triangles[i + 1] = r.ReadUInt16(); }
        }

        internal static Vec3 ToGame(Vec3 p) => new Vec3(-p.X, p.Z, -p.Y);
        internal static Quat ToGame(Quat q) => new Quat(q.X, -q.Z, q.Y, q.W);
    }
}

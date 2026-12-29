using System.Collections.Generic;
using System.IO;

namespace RaccoonRush.Core
{
    public sealed class KitLight { public Vec3 At, Color; public float Power; }

    /// <summary>One model of the house kit. X is right, Y is up and Z points away from the piece's front. Triangles are clockwise, as Unity wants.</summary>
    public sealed class KitPiece
    {
        public string Name; public int W, D; public KitLight[] Lights; public Vec3[] Vertices, Normals; public float[] Shade; public byte[] Colors; public ushort[] Triangles;
        /// <summary>Half the size of what touches the floor, for the soft shadow under it.</summary>
        public float FootX, FootZ;
    }

    /// <summary>All furniture, wall and garden models, as written by tools/ArtStudies/kit.py.</summary>
    public sealed class HouseKit
    {
        readonly Dictionary<string, KitPiece> _all = new Dictionary<string, KitPiece>();
        public IEnumerable<KitPiece> All => _all.Values;
        public KitPiece this[string name] => _all[name];
        public bool Has(string name) => _all.ContainsKey(name);

        public HouseKit(byte[] file)
        {
            using var r = new BinaryReader(new MemoryStream(file));
            if (new string(r.ReadChars(4)) != "HKT1") throw new InvalidDataException("Not a house kit");
            // The file has Y away and Z up, right-handed, so swapping them gives game axes.
            Vec3 V() { float x = r.ReadSingle(), z = r.ReadSingle(), y = r.ReadSingle(); return new Vec3(x, y, z); }
            for (int left = r.ReadInt32(); left > 0; left--)
            {
                var p = new KitPiece { Name = r.ReadString(), W = r.ReadInt32(), D = r.ReadInt32() }; int nl = r.ReadInt32(), nv = r.ReadInt32(), nt = r.ReadInt32();
                p.Lights = new KitLight[nl]; for (int i = 0; i < nl; i++) p.Lights[i] = new KitLight { At = V(), Color = new Vec3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()), Power = r.ReadSingle() };
                p.Vertices = new Vec3[nv]; for (int i = 0; i < nv; i++) { var v = p.Vertices[i] = V(); if (v.Y < 0.3f) { p.FootX = System.Math.Max(p.FootX, System.Math.Abs(v.X)); p.FootZ = System.Math.Max(p.FootZ, System.Math.Abs(v.Z)); } }
                p.Normals = new Vec3[nv]; p.Shade = new float[nv];
                for (int i = 0; i < nv; i++) { float x = r.ReadSByte() / 127f, z = r.ReadSByte() / 127f, y = r.ReadSByte() / 127f; p.Normals[i] = new Vec3(x, y, z); p.Shade[i] = r.ReadSByte() / 254f + 0.5f; }
                p.Colors = r.ReadBytes(nv * 4);
                p.Triangles = new ushort[nt * 3]; for (int i = 0; i < p.Triangles.Length; i += 3) { p.Triangles[i] = r.ReadUInt16(); p.Triangles[i + 2] = r.ReadUInt16(); p.Triangles[i + 1] = r.ReadUInt16(); }
                _all[p.Name] = p;
            }
        }
    }
}

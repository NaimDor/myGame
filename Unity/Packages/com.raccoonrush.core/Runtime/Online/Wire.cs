using System;
using System.Text;

namespace RaccoonRush.Core
{
    /// <summary>Packs numbers tightly into a message and reads them back. Reading past the end throws, and whoever reads a message drops it then.</summary>
    public sealed class Wire
    {
        public byte[] Data; public int Length; int _at;
        public Wire() { Data = new byte[256]; }
        public Wire(byte[] data) { Data = data; Length = data.Length; }

        public Wire Clear() { Length = 0; _at = 0; return this; }
        public byte[] ToArray() { var b = new byte[Length]; Array.Copy(Data, b, Length); return b; }
        public int Left => Length - _at;

        public Wire U8(int v) { if (Length == Data.Length) Array.Resize(ref Data, Length * 2); Data[Length++] = (byte)v; return this; }
        public Wire U16(int v) => U8(v).U8(v >> 8);
        public Wire I32(int v) => U16(v).U16(v >> 16);
        public Wire U64(ulong v) => I32((int)v).I32((int)(v >> 32));
        public Wire Text(string s, int most) { byte[] b = Encoding.UTF8.GetBytes(s ?? ""); int n = Math.Min(b.Length, most); U8(n); for (int i = 0; i < n; i++) U8(b[i]); return this; }
        /// <summary>A place on the floor, to 2 mm.</summary>
        public Wire Place(Vec2 p) => U16(Clamp(p.X * 512f, 0, 65535)).U16(Clamp(p.Y * 512f, 0, 65535));
        /// <summary>A speed or direction, to a thousandth.</summary>
        public Wire Arrow(Vec2 p) => U16(Clamp(p.X * 1000f, -32767, 32767)).U16(Clamp(p.Y * 1000f, -32767, 32767));
        /// <summary>Time left, in whole ticks. Rounded up, so that it ends in the same tick everywhere.</summary>
        public Wire Ticks(float seconds) => U8(Clamp((float)Math.Ceiling(seconds * Rules.TickRate - 0.01f), 0, 255));

        public int U8() { if (_at >= Length) throw new FormatException("Message too short"); return Data[_at++]; }
        public int U16() { int a = U8(); return a | U8() << 8; }
        public int S16() => (short)U16();
        public int S8() => (sbyte)U8();
        public int I32() { int a = U16(); return a | U16() << 16; }
        public ulong U64() { uint a = (uint)I32(); return a | (ulong)(uint)I32() << 32; }
        public string Text() { int n = U8(); if (n > Left) throw new FormatException("Message too short"); string s = Encoding.UTF8.GetString(Data, _at, n); _at += n; return s; }
        public Vec2 Place() { float x = U16() / 512f; return new Vec2(x, U16() / 512f); }
        public Vec2 Arrow() { float x = S16() / 1000f; return new Vec2(x, S16() / 1000f); }
        public float Ticks() => U8() * Rules.Dt;
        /// <summary>A number that must be below end, such as a loot kind that is looked up in a table.</summary>
        public int Below(int end) { int v = U8(); if (v >= end) throw new FormatException("Number out of range"); return v; }

        static int Clamp(float v, int min, int max) => float.IsNaN(v) ? 0 : (int)Math.Round(Math.Max(min, Math.Min(max, v)));
    }
}

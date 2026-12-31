using System;
using System.Collections.Generic;
using System.Linq;

namespace RaccoonRush.Core
{
    public enum LinkEvent { Joined, Left, Message }

    /// <summary>A connection to other phones. The host has one number per guest; a guest talks to number 0, the host.</summary>
    public interface ILink
    {
        /// <summary>Unreliable messages may get lost or overtake each other but never wait.</summary>
        void Send(int peer, byte[] data, int length, bool reliable);
        bool Receive(out int peer, out LinkEvent what, out byte[] data);
        void Drop(int peer);
        void Close();
    }

    /// <summary>How a player looks to the others.</summary>
    public sealed class Profile
    {
        public const int LongestName = 12;
        public string Name = ""; public int Raccoon; public Item[] Outfit = Array.Empty<Item>();

        public void Write(Wire w) { w.Text(Clean(Name), 40).U8(Raccoon).U8(Outfit.Length); foreach (var i in Outfit) w.Text(i.Id, 24); }
        public static Profile Read(Wire r)
        {
            var p = new Profile { Name = Clean(r.Text()), Raccoon = r.Below(RaccoonModel.All.Length) }; var worn = new List<Item>(); int n = r.U8();
            for (int i = 0; i < n; i++) { var item = Catalog.Find(r.Text()); if (item != null && worn.All(x => x.Slot != item.Slot)) worn.Add(item); }
            p.Outfit = worn.ToArray(); return p;
        }
        /// <summary>Letters of the game's five languages, digits and a few signs: all that its font can draw, on one line.</summary>
        static bool Drawable(char c) => c < 0x250 ? char.IsLetterOrDigit(c) || " -_.!?'".IndexOf(c) >= 0 : c >= 0x410 && c <= 0x44F || "ЁёЄєІіЇїҐґ".IndexOf(c) >= 0 || c >= 0x5D0 && c <= 0x5EA || c >= 0x621 && c <= 0x63A || c >= 0x641 && c <= 0x64A;
        public static string Clean(string s) { s = new string((s ?? "").Where(Drawable).ToArray()).Trim(); return s.Length > LongestName ? s.Substring(0, LongestName).Trim() : s; }
    }

    /// <summary>Everything a phone needs to build the same match.</summary>
    public sealed class Setup { public int Number; public ulong Seed; public readonly Profile[] Players = new Profile[4]; public readonly bool[] Person = new bool[4]; }

    public enum Phase { Lobby, Playing, Results }

    /// <summary>
    /// Four seats, a few friends and the matches they play. One phone hosts: it runs the real match and sends everyone what happened.
    /// Guests send only their stick and buttons. Seats without a person are played by bots.
    /// </summary>
    public abstract class Party
    {
        /// <summary>Raise this whenever messages, rules or house building change, so that different versions don't meet.</summary>
        public const int Version = 2;
        public const int Seats = 4;
        protected enum Note { Hello = 1, Profile, Room, Start, Refuse, Input, Frame, Cheer }

        protected readonly ILink Link; protected readonly Wire Out = new Wire();
        public readonly Profile[] Taken = new Profile[Seats];   // null: free
        public int Seat { get; protected set; } = -1;
        public Phase Phase { get; protected set; }
        /// <summary>Not null once the room is over for this phone, with a sentence for the player.</summary>
        public string Closed { get; protected set; }
        /// <summary>Set when a match should begin. The game takes it and clears it.</summary>
        public Setup Begin;
        public Match Match { get; protected set; }
        /// <summary>How many emotes there are. The game decides what they look like.</summary>
        public const int Emotes = 6;
        /// <summary>Emotes to show, one's own included. They work on every screen and have nothing to do with the match, so they can't change it.</summary>
        public readonly Queue<(int Seat, int Emote)> Cheers = new Queue<(int, int)>();
        /// <summary>Shows an emote to everyone in the room.</summary>
        public abstract void Cheer(int emote);
        protected void Cheered(int seat, int emote) { if (Cheers.Count < 20) Cheers.Enqueue((seat, emote)); }
        public int People => Taken.Count(p => p != null);
        protected Setup Now;

        protected Party(ILink link) { Link = link; }
        public abstract bool Hosting { get; }
        public abstract void Change(Profile me);

        /// <summary>Handles what has arrived. Call every frame, on every screen.</summary>
        public void Poll()
        {
            while (Closed == null && Link.Receive(out int peer, out var what, out byte[] data))
            {
                if (what == LinkEvent.Joined) Joined(peer); else if (what == LinkEvent.Left) Left(peer);
                else try { var r = new Wire(data); Got(peer, (Note)r.U8(), r); } catch (FormatException) { /* damaged or from a strange sender: drop it */ }
            }
            Idle();
        }
        protected abstract void Joined(int peer); protected abstract void Left(int peer); protected abstract void Got(int peer, Note n, Wire r); protected virtual void Idle() { }

        /// <summary>One tick of a running match. Returns how many ticks the match moved on, usually 1; Match.Events holds what happened.</summary>
        public abstract int Tick(PlayerInput mine);
        /// <summary>The game has built this match and is ready to run it.</summary>
        public virtual void Play(Match m) { Match = m; }

        public void Leave() { if (Closed == null) Closed = ""; Link.Close(); }

        protected void Send(int peer, bool reliable) => Link.Send(peer, Out.Data, Out.Length, reliable);
        protected Wire Start(Note n) => Out.Clear().U8((int)n);

        /// <summary>What travels of the controls. A guest moves its own raccoon with exactly this, so both sides agree.</summary>
        public static PlayerInput Rounded(PlayerInput i) { Vec2 m = i.Move.Clamped; if (float.IsNaN(m.X) || float.IsNaN(m.Y)) m = Vec2.Zero; return new PlayerInput { Move = new Vec2((float)Math.Round(m.X * 120) / 120f, (float)Math.Round(m.Y * 120) / 120f), Dash = i.Dash, UseGadget = i.UseGadget }; }
    }
}

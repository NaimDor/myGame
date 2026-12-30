using System;
using System.Collections.Generic;
using System.Linq;

namespace RaccoonRush.Core
{
    public sealed class HostParty : Party
    {
        const int GiveUp = 75;   // ticks without a word from a guest before a bot steps in
        sealed class Guest
        {
            public int Peer, Seat = -1; public bool Playing; public int EventsSeen;
            public readonly SortedDictionary<int, PlayerInput> Waiting = new SortedDictionary<int, PlayerInput>(); public int Used; public PlayerInput Last; public int Silent, Shallow = int.MaxValue, Watch;
        }

        readonly List<Guest> _guests = new List<Guest>(); readonly List<(int No, int Tick, GameEvent E)> _events = new List<(int, int, GameEvent)>(); readonly PlayerInput[] _inputs = new PlayerInput[Seats];
        Bot[] _bots; int _number, _eventNo, _after; readonly Wire _state = new Wire();

        public HostParty(ILink link, Profile me) : base(link) { Seat = 0; Taken[0] = me; }
        public override bool Hosting => true;

        protected override void Joined(int peer) => _guests.Add(new Guest { Peer = peer });
        protected override void Left(int peer) { var g = Find(peer); if (g == null) return; _guests.Remove(g); if (g.Seat < 0) return; Taken[g.Seat] = null; Tell(); }
        Guest Find(int peer) => _guests.Find(g => g.Peer == peer);

        protected override void Got(int peer, Note n, Wire r)
        {
            var g = Find(peer); if (g == null) return;
            switch (n)
            {
                case Note.Hello:
                    if (g.Seat >= 0) return;
                    if (r.U16() != Version) { Refuse(g, "You have different versions of the game. Update it in TestFlight."); return; }
                    int seat = Array.IndexOf(Taken, null); if (seat < 0) { Refuse(g, "That room is full."); return; }
                    var p = Profile.Read(r); g.Seat = seat; Seated(seat, p); Tell(); return;
                case Note.Profile: if (g.Seat >= 0) { Seated(g.Seat, Profile.Read(r)); Tell(); } return;
                case Note.Cheer: if (g.Seat >= 0) Spread(g.Seat, r.Below(Emotes), g); return;
                case Note.Input:
                    if (!g.Playing || r.U8() != (_number & 255)) return;
                    int seen = r.I32(); if (seen > g.EventsSeen && seen <= _eventNo) g.EventsSeen = seen;
                    int first = r.I32(), count = r.U8();
                    for (int i = 0; i < count; i++)
                    {
                        float x = Math.Max(-1f, r.S8() / 120f), y = Math.Max(-1f, r.S8() / 120f); int b = r.U8();
                        if (first + i > g.Used && first + i < g.Used + 600) g.Waiting[first + i] = new PlayerInput { Move = new Vec2(x, y), Dash = (b & 1) != 0, UseGadget = (b & 2) != 0 };
                    }
                    return;
            }
        }

        public override void Cheer(int emote) => Cheer(Seat, emote);
        /// <summary>Also for the bots, which only the host runs.</summary>
        public void Cheer(int seat, int emote) => Spread(seat, emote, null);
        void Spread(int seat, int emote, Guest from) { Cheered(seat, emote); foreach (var g in _guests) if (g.Seat >= 0 && g != from) { Start(Note.Cheer).U8(seat).U8(emote); Send(g.Peer, true); } }

        void Refuse(Guest g, string why) { Start(Note.Refuse).Text(why, 120); Send(g.Peer, true); }

        /// <summary>Colours tell players apart, so nobody shares a raccoon: whoever comes second gets the next free one.</summary>
        void Seated(int seat, Profile p)
        {
            while (Enumerable.Range(0, Seats).Any(i => i != seat && Taken[i] != null && Taken[i].Raccoon == p.Raccoon)) p.Raccoon = (p.Raccoon + 1) % RaccoonModel.All.Length;
            if (p.Name == "") p.Name = RaccoonModel.Names[p.Raccoon]; Taken[seat] = p;
        }
        public override void Change(Profile me) { Seated(0, me); Tell(); }

        void Tell()
        {
            foreach (var g in _guests)
            {
                if (g.Seat < 0) continue; Start(Note.Room).U8(g.Seat).U8((int)Phase);
                foreach (var p in Taken) { Out.U8(p != null ? 1 : 0); p?.Write(Out); }
                Send(g.Peer, true);
            }
        }

        /// <summary>Starts a match with whoever is here.</summary>
        public void StartMatch(ulong seed)
        {
            Phase = Phase.Playing; Tell(); Now = new Setup { Number = ++_number, Seed = seed }; var rng = new Rng(seed + 7); var rest = Enumerable.Range(0, RaccoonModel.All.Length).Where(i => Taken.All(t => t == null || t.Raccoon != i)).ToList();
            for (int i = 0; i < Seats; i++)
            {
                if (Taken[i] != null) { Now.Players[i] = Taken[i]; Now.Person[i] = true; continue; }
                int k = rng.Range(rest.Count), who = rest[k]; rest.RemoveAt(k);
                Now.Players[i] = new Profile { Raccoon = who, Name = RaccoonModel.Names[who], Outfit = new[] { Catalog.All[rng.Range(Catalog.All.Length)], Catalog.All[rng.Range(Catalog.All.Length)] }.GroupBy(x => x.Slot).Select(x => x.First()).ToArray() };
            }
            _events.Clear(); _eventNo = 0; _after = 0; Match = null; _bots = Enumerable.Range(0, Seats).Select(i => new Bot(i, seed, 0.55f)).ToArray();
            foreach (var g in _guests)
            {
                g.Playing = g.Seat >= 0; g.Waiting.Clear(); g.Used = 0; g.EventsSeen = 0; g.Silent = 0; g.Last = default; g.Shallow = int.MaxValue; g.Watch = 0; if (!g.Playing) continue;
                Start(Note.Start).U8(g.Seat).U8(_number).U64(seed); for (int i = 0; i < Seats; i++) { Out.U8(Now.Person[i] ? 1 : 0); Now.Players[i].Write(Out); }
                Send(g.Peer, true);
            }
            Begin = Now;
        }

        public void BackToLobby() { Phase = Phase.Lobby; Tell(); }

        public override int Tick(PlayerInput mine)
        {
            if (Match.Over) return 0;
            for (int i = 0; i < Seats; i++) if (i != Seat) { var g = _guests.Find(x => x.Playing && x.Seat == i); _inputs[i] = g != null && Next(g, out var input) ? input : _bots[i].Decide(Match); }
            _inputs[Seat] = Rounded(mine); Match.Tick(_inputs);
            foreach (var e in Match.Events) _events.Add((++_eventNo, Match.Ticks, e));
            Broadcast(); if (Match.Over) { Phase = Phase.Results; Tell(); }
            return 1;
        }

        /// <summary>For test runs where nobody holds the host's phone.</summary>
        public PlayerInput BotInput() => _bots[Seat].Decide(Match);

        /// <summary>The next controls of a guest, exactly one per tick. When none have come, the last direction goes on for a moment.</summary>
        static bool Next(Guest g, out PlayerInput input)
        {
            input = new PlayerInput { Move = g.Last.Move };
            if (g.Waiting.Count == 0) { g.Silent++; if (g.Silent > 12) input.Move = Vec2.Zero; g.Shallow = 0; return g.Silent <= GiveUp; }
            // If some are always waiting, the connection has got better or caught up: use two at once and answer sooner.
            g.Shallow = Math.Min(g.Shallow, g.Waiting.Count); int take = g.Waiting.Count > 8 ? g.Waiting.Count - 3 : 1; if (++g.Watch >= 45) { if (g.Shallow > 2) take++; g.Watch = 0; g.Shallow = int.MaxValue; }
            for (int i = 0; i < take; i++)
            {
                var first = g.Waiting.First(); g.Waiting.Remove(first.Key); g.Used = first.Key; g.Last = first.Value;
                input = new PlayerInput { Move = first.Value.Move, Dash = input.Dash | first.Value.Dash, UseGadget = input.UseGadget | first.Value.UseGadget };
            }
            g.Silent = 0; return true;
        }

        void Broadcast()
        {
            int all = _guests.Where(g => g.Playing).Select(g => g.EventsSeen).DefaultIfEmpty(_eventNo).Min(); _events.RemoveAll(e => e.No <= all || e.Tick < Match.Ticks - 300);
            _state.Clear(); Match.Write(_state);
            foreach (var g in _guests)
            {
                if (!g.Playing) continue;
                Start(Note.Frame).U8(_number).U16(Match.Ticks).I32(g.Used); int from = _events.FindIndex(e => e.No > g.EventsSeen), n = from < 0 ? 0 : Math.Min(24, _events.Count - from); Out.U8(n);
                for (int i = 0; i < n; i++) { var (no, tick, e) = _events[from + i]; Out.I32(no).U16(tick).U8((int)e.Kind).U8(e.Player).U8(e.Other).U16(e.Value).Place(e.Pos); }
                for (int i = 0; i < _state.Length; i++) Out.U8(_state.Data[i]);
                Send(g.Peer, false);
            }
        }

        // The last message of a match may get lost like any other, so keep telling how it ended for a while.
        protected override void Idle() { if (Match != null && Match.Over && Phase != Phase.Playing && _after < 600 && _after++ % 6 == 0) Broadcast(); }
    }
}

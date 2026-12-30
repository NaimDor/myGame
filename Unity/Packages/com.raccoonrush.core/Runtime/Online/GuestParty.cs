using System;
using System.Collections.Generic;

namespace RaccoonRush.Core
{
    /// <summary>
    /// A guest's side. It shows the match a few ticks late, so that late messages don't make anyone stutter,
    /// but runs its own raccoon at once and corrects it gently when the host sees it differently.
    /// </summary>
    public sealed class GuestParty : Party
    {
        sealed class Frame { public int Tick, Used; public byte[] State; }
        const int LeastDelay = 2, MostDelay = 8, Kept = 90;

        Profile _me; readonly SortedDictionary<int, Frame> _frames = new SortedDictionary<int, Frame>(); readonly SortedDictionary<int, (int Tick, GameEvent E)> _events = new SortedDictionary<int, (int, GameEvent)>();
        readonly List<(int No, PlayerInput Input)> _mine = new List<(int, PlayerInput)>(); int _no, _shown, _heard, _newest, _calm, _delay = 3, _waited; Raccoon _ahead; Vec2 _slip, _was; bool _started;

        public GuestParty(ILink link, Profile me) : base(link) { _me = me; }
        public override bool Hosting => false;
        /// <summary>Ticks since the host was last heard during a match. Above 30 the player should know.</summary>
        public int Silence { get; private set; }
        /// <summary>How late the others are shown, in ticks.</summary>
        public int Delay => _delay;
        /// <summary>How many steps the own raccoon is ahead of the host: the way there and back.</summary>
        public int Unanswered => _mine.Count;

        protected override void Joined(int peer) { Start(Note.Hello).U16(Version); _me.Write(Out); Send(0, true); }
        protected override void Left(int peer) { if (Closed == null) Closed = Seat < 0 ? "Couldn't reach the room." : "The host left the room."; }
        public override void Change(Profile me) { _me = me; if (Seat < 0) return; Start(Note.Profile); me.Write(Out); Send(0, true); }

        public override void Cheer(int emote) { if (Seat < 0) return; Cheered(Seat, emote); Start(Note.Cheer).U8(emote); Send(0, true); }

        protected override void Got(int peer, Note n, Wire r)
        {
            switch (n)
            {
                case Note.Cheer: int who = r.Below(Seats); Cheered(who, r.Below(Emotes)); return;
                case Note.Refuse: Closed = r.Text(); return;
                case Note.Room:
                    int seat = r.Below(Seats); var phase = (Phase)r.Below(3); var taken = new Profile[Seats]; for (int i = 0; i < Seats; i++) if (r.U8() == 1) taken[i] = Profile.Read(r);
                    Seat = seat; Phase = phase; taken.CopyTo(Taken, 0); return;
                case Note.Start:
                    seat = r.Below(Seats); var s = new Setup { Number = r.U8(), Seed = r.U64() }; for (int i = 0; i < Seats; i++) { s.Person[i] = r.U8() == 1; s.Players[i] = Profile.Read(r); }
                    Seat = seat; Now = s; Begin = s; Phase = Phase.Playing; Match = null; _frames.Clear(); _events.Clear(); _mine.Clear(); _no = _shown = _heard = _newest = _calm = _waited = 0; _slip = Vec2.Zero; _started = false; Silence = 0; return;
                case Note.Frame:
                    if (Now == null || r.U8() != (Now.Number & 255)) return;
                    var f = new Frame { Tick = r.U16(), Used = r.I32() }; int count = r.U8();
                    for (int i = 0; i < count; i++)
                    {
                        int no = r.I32(), tick = r.U16(), kind = r.U8(), a = r.S8(), b = r.S8(), value = r.U16(); var at = r.Place(); if (kind > (int)EventKind.DogTripped || a >= Seats || b >= Seats) throw new FormatException("Unknown event");
                        if (no == _heard + 1) { _heard = no; _events[no] = (tick, new GameEvent((EventKind)kind, at, a, b, value)); }
                    }
                    Silence = 0; if (f.Tick <= _shown && _started) return; f.State = new byte[r.Left]; for (int i = 0; i < f.State.Length; i++) f.State[i] = (byte)r.U8();
                    _frames[f.Tick] = f; _newest = Math.Max(_newest, f.Tick); return;
            }
        }

        public override void Play(Match m) { base.Play(m); _ahead = new Raccoon { Id = Seat }; _ahead.CopyMotion(m.Players[Seat]); _was = _ahead.Pos; }

        public override int Tick(PlayerInput mine)
        {
            Match.Events.Clear(); if (Match.Over) return 0; Silence++;
            mine = Rounded(mine); _mine.Add((++_no, mine)); if (_mine.Count > Kept) _mine.RemoveAt(0); SendInput();
            if (_newest == 0) return 0;
            if (!_started) { _started = true; _shown = Math.Max(0, _newest - _delay - 1); }

            // Where we should be. Run dry: wait longer from now on. Calm for a while: get closer again.
            int step = 1, behind = _newest - (_shown + 1);
            if (behind < 0) { step = 0; _calm = 0; if (++_waited == 1 && _delay < MostDelay) _delay++; } else { _waited = 0; if (++_calm > 240 && _delay > LeastDelay) { _delay--; _calm = 0; } }
            if (behind > _delay + 30) step = behind - _delay; else if (behind > _delay + 1) step = 2;
            _shown += step;
            var latest = _frames.Count > 0 ? _frames[_newest] : null; if (step > 0) Show(_shown);
            Lead(latest, mine);
            foreach (var kv in new List<int>(_events.Keys)) { var (tick, e) = _events[kv]; if (tick > _shown) break; _events.Remove(kv); if (e.Kind != EventKind.Dashed || e.Player != Seat) Match.Events.Add(e); }
            return Math.Max(1, step);
        }

        /// <summary>Puts the match at a tick. If that message was lost, everyone who moves is placed between the ones before and after it.</summary>
        void Show(int tick)
        {
            Frame before = null, after = null; var old = new List<int>();
            foreach (var f in _frames.Values) { if (f.Tick <= tick) { if (before != null) old.Add(before.Tick); before = f; } else { after = f; break; } }
            if (before == null) before = after; if (before == null) return;
            try { Match.Read(new Wire(before.State), tick); } catch (FormatException) { return; } finally { foreach (int t in old) if (t != _newest) _frames.Remove(t); }
            if (before.Tick >= tick || after == null) return;
            var next = new Wire(after.State); float part = (tick - before.Tick) / (float)(after.Tick - before.Tick);
            Vec2 Between(Vec2 a) { Vec2 b = next.Place(); return Vec2.Distance(a, b) > 3 ? a : a + (b - a) * part; }
            foreach (var p in Match.Players) p.Pos = Between(p.Pos); Match.Human.Pos = Between(Match.Human.Pos); Vec2 dog = next.Place(); if (Match.Dog != null && Vec2.Distance(dog, Match.Dog.Pos) < 3) Match.Dog.Pos += (dog - Match.Dog.Pos) * part;
        }

        Match _scratch;
        /// <summary>Own raccoon: the host's newest word on it, plus every step made since that the host hasn't seen.</summary>
        void Lead(Frame latest, PlayerInput mine)
        {
            var me = Match.Players[Seat]; if (latest == null) return;
            if (_scratch == null || _scratch.House != Match.House) _scratch = new Match(Now.Seed, Seats, Match.Rules, Match.House, Match.Twist);
            try { _scratch.Read(new Wire(latest.State), latest.Tick); } catch (FormatException) { return; }
            _mine.RemoveAll(i => i.No <= latest.Used); var p = _scratch.Players[Seat]; bool dashed = false; Vec2 from = p.Pos;
            for (int i = 0; i < _mine.Count; i++) { if (i == _mine.Count - 1) from = p.Pos; _scratch.Walk(p, _mine[i].Input, out _, out bool d); if (i == _mine.Count - 1) dashed = d; }
            // What the host changed about the past must not look like a jump, unless it is one.
            Vec2 off = _was - from; _slip = off.Length > 1.8f ? Vec2.Zero : (_slip + off) * 0.80f; _was = p.Pos;
            me.CopyMotion(p); me.Pos = p.Pos + _slip; me.Held = p.Held; me.Banked = p.Banked; me.Carried.Clear(); me.Carried.AddRange(p.Carried);
            if (dashed) Match.Events.Add(new GameEvent(EventKind.Dashed, me.Pos, Seat));
        }

        void SendInput()
        {
            int n = Math.Min(12, _mine.Count), at = _mine.Count - n; Start(Note.Input).U8(Now.Number).I32(_heard).I32(_mine[at].No).U8(n);
            for (int i = at; i < _mine.Count; i++) { var p = _mine[i].Input; Out.U8((int)Math.Round(p.Move.X * 120)).U8((int)Math.Round(p.Move.Y * 120)).U8((p.Dash ? 1 : 0) | (p.UseGadget ? 2 : 0)); }
            Send(0, false);
        }
    }
}

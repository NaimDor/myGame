using System.Collections.Generic;
using System.Linq;
using RaccoonRush.Core;
using UnityEngine;
using static RaccoonRush.Core.Words;

namespace RaccoonRush.Game
{
    public enum Move { Hop, Sulk, Dance }

    /// <summary>Something to say with one tap. Everyone in the room sees and hears it.</summary>
    public readonly struct Emote
    {
        public readonly string Text, Voice, Color; public readonly Move Move; public readonly int Repeat;
        Emote(string text, string color, Move move, string voice, int repeat = 1) { Text = text; Color = color; Move = move; Voice = voice; Repeat = repeat; }
        /// <summary>Phones send the number, so change Party.Version when changing the order. There must be Party.Emotes of them.</summary>
        public static readonly Emote[] All =
        {
            new Emote("HA HA!", "ff8f2e", Move.Hop, "happy", 3), new Emote("NOOO!", "3b8df2", Move.Sulk, "hurt", 2), new Emote("MINE!", "e83e3a", Move.Dance, "go"),
            new Emote("OOPS!", "8757ee", Move.Sulk, "scared"), new Emote("HI!", "35ad6c", Move.Hop, "happy"), new Emote("GG!", "c98a10", Move.Dance, "happy", 2),
        };
    }

    /// <summary>What makes it a party: emotes, names over heads, the news of who got whom, the statistics afterwards, and the welcome gift.</summary>
    public sealed partial class GameApp
    {
        const float SaidFor = 2.1f, NewsFor = 4.2f;
        Tally _tally = new Tally(); List<Award> _awards = new List<Award>(); bool _stats, _gift; float _said; int _heardEmotes;
        readonly (int What, float At)[] _saying = new (int, float)[4]; readonly float[] _botSaid = new float[4], _row = new float[4]; readonly bool[] _person = new bool[4];
        readonly List<(int Who, string Text, float At)> _news = new List<(int, string, float)>(); readonly List<(int Seat, int What, float At)> _soon = new List<(int, int, float)>();

        int MySeat => _party != null && _party.Seat >= 0 ? _party.Seat : _me;

        // ---- Emotes ----

        /// <summary>You say something.</summary>
        void Say(int emote) { if (Time.time - _said < 0.7f) return; _said = Time.time; _emotes++; Insight.Add("emote", ("what", Emote.All[emote].Text), ("on", _screen.ToString())); if (_party != null) _party.Cheer(emote); else Cheered(MySeat, emote); }

        /// <summary>A bot says something, a moment later. Only the phone that runs the bots does this.</summary>
        void BotSays(int seat, int emote, float chance, float after = 0.45f)
        {
            if (_person[seat] || _party is GuestParty || Time.time - _botSaid[seat] < 5 || Random.value > chance) return; _botSaid[seat] = Time.time; _soon.Add((seat, emote, Time.time + after));
        }

        void StepCrowd()
        {
            if (_party != null) while (_party.Cheers.Count > 0) { var (seat, what) = _party.Cheers.Dequeue(); Cheered(seat, what); }
            for (int i = _soon.Count - 1; i >= 0; i--) if (Time.time >= _soon[i].At) { var (seat, what, _) = _soon[i]; _soon.RemoveAt(i); if (_party is HostParty h) h.Cheer(seat, what); else if (_party == null) Cheered(seat, what); }
            if (_news.Count > 0 && Time.time - _news[0].At > NewsFor) _news.RemoveAt(0);
        }

        void Cheered(int seat, int what)
        {
            var e = Emote.All[what]; _saying[seat] = (what, Time.time); if (seat != MySeat) _heardEmotes++; else Haptics.Play(Buzz.Light); int who = _party != null && !InMatch && _screen != Screens.Results ? _party.Taken[seat]?.Raccoon ?? 0 : _cast[seat];
            for (int i = 0; i < e.Repeat; i++) { float tone = MatchSound.Tone[who] * (1 + 0.07f * (e.Move == Move.Sulk ? -i : i)), after = i * 0.17f; if (InMatch) Sound.At("voice_" + e.Voice, MatchView.World(_match.Players[seat].Pos), 1, tone, 9, -1, after); else Sound.Play("voice_" + e.Voice, 0.9f, tone, 0, -1, after); }
            if (_screen == Screens.Playing) _tally.Cheers[seat]++; if (InMatch) _view.Emote(seat, what); else _stage.Emote(seat, e);
        }

        /// <summary>The six choices as buttons, under the raccoons on the left.</summary>
        void EmoteRow(float x, float y) { for (int i = 0; i < Emote.All.Length; i++) if (Press(x + (i - 2.5f) * 12.8f * U, y, Emote.All[i].Text, 11.7f, 8.6f, Art.Hex(Emote.All[i].Color), null, 3.1f)) Say(i); }

        /// <summary>The button during a match, and the choices while it is open. Controls reads the fingers, because the other thumb is busy.</summary>
        void EmoteButton()
        {
            float k = Controls.Unit / U; Vector2 at = Flip(Controls.EmoteCentre); float r = Controls.EmoteRadius; Circle(at + new Vector2(0, 0.9f * U), r, Fade(Ink, 0.55f)); Circle(at, r * 0.97f, _controls.EmoteOpen ? Gold : Purple); Ring(at, r, Fade(Color.white, 0.85f), 0.5f * U);
            for (int i = -1; i < 2; i++) Circle(at + new Vector2(i * r * 0.44f, 0), r * 0.15f, Color.white); if (!_controls.EmoteOpen) return;
            for (int i = 0; i < Emote.All.Length; i++) { Vector2 p = Flip(Controls.EmoteSpot(i)); var box = Units(p.x, p.y / U, Controls.EmoteSize.x * k, Controls.EmoteSize.y * k); Raise(box, Art.Hex(Emote.All[i].Color), 3.4f * k); Label(p.x, p.y / U, 4.4f * k, T(Emote.All[i].Text), Color.white, fit: (Controls.EmoteSize.x - 2) * k); }
        }

        /// <summary>A white speech bubble. tip is the point it comes from, in pixels from the top left.</summary>
        void Bubble(Vector2 tip, int what, float age, float size)
        {
            float pop = age < 0.12f ? age / 0.12f * 1.15f : 1 + 0.15f * Mathf.Exp(-(age - 0.12f) * 12), leave = Mathf.Clamp01((SaidFor - age) * 6); size *= Mathf.Max(0.2f, pop * leave); var e = Emote.All[what];
            string s = T(e.Text); float w = (Wide(s) + 1.6f) * size, h = size * 1.75f, tail = size * 0.55f; tip.x = Mathf.Clamp(tip.x, (w / 2 + 2) * U, Screen.width - (w / 2 + 2) * U); tip.y = Mathf.Max(tip.y, (h + tail + 1) * U); float y = tip.y / U - tail - h / 2;
            Round(new Rect(tip.x - w / 2 * U, (y - h / 2 + 0.7f) * U, w * U, h * U), Fade(Ink, 0.45f), h / 2); Matrix4x4 was = GUI.matrix; GUIUtility.RotateAroundPivot(90, new Vector2(tip.x, tip.y - tail * U)); Draw(new Rect(tip.x - 0.3f * U, tip.y - tail * 1.55f * U, tail * U, tail * 1.1f * U), _arrow, Color.white); GUI.matrix = was;
            Round(Units(tip.x, y, w, h), Color.white, h / 2); Label(tip.x, y, size, s, Art.Hex(e.Color), TextAnchor.MiddleCenter, false);
        }

        /// <summary>Names and bubbles of the raccoons on the stage.</summary>
        void StageCrowd(System.Func<int, string> name)
        {
            for (int i = 0; i < 4; i++)
            {
                if (!_stage.Find(i, out var head, out var feet)) continue; string s = name(i);
                if (s != "") { float w = 4 + Wide(s) * 3.2f, y = feet.y / U; Panel(Units(feet.x, y, w, 5), Fade(i == MySeat ? Color.white : Ink, i == MySeat ? 0.95f : 0.82f), 2.5f); Label(feet.x, y, 3.2f, s, i == MySeat ? Ink : Color.white, TextAnchor.MiddleCenter, i != MySeat); }
                float age = Time.time - _saying[i].At; if (_saying[i].At > 0 && age < SaidFor) Bubble(head, _saying[i].What, age, 5);
            }
        }

        /// <summary>Names over the others' heads and everyone's bubbles, during a match.</summary>
        void MatchCrowd()
        {
            bool dark = _match.Twist == Twist.PowerCut; Vec2 me = _match.Players[Me].Pos;
            for (int i = 0; i < 4; i++)
            {
                Vector2 at = Showcase.OnScreen(_cam, _view.Head(i)); bool seen = at.x > 2 * U && at.x < Screen.width - 2 * U && at.y > 4 * U && at.y < Screen.height + 4 * U; float age = Time.time - _saying[i].At; bool says = _saying[i].At > 0 && age < SaidFor;
                if (i != Me && seen && !(dark && Vec2.Distance(me, _match.Players[i].Pos) > _match.Rules.DarkSight * 0.75f))   // in a power cut a name must not give anyone away
                {
                    float size = _person[i] ? 3.3f : 2.7f, w = 2.8f + Wide(Names[i]) * size, y = at.y / U - 1.5f; if (_person[i]) Round(Units(at.x, y, w + 0.9f, size * 1.6f + 0.9f), Fade(Color.white, 0.95f), 3); Round(Units(at.x, y, w, size * 1.6f), Fade(Color.Lerp(Art.PlayerColors[i], Ink, 0.30f), _person[i] ? 1 : 0.72f), 3); Label(at.x, y, size, Names[i], Color.white); at.y -= (size * 1.6f + 1.2f) * U;
                }
                if (!says) continue; if (seen) Bubble(at, _saying[i].What, age, 5);
                else { var e = Emote.All[_saying[i].What]; float x = Screen.safeArea.xMin + 51 * U; Panel(Units(x, _row[i], 17.5f, 6.6f), Fade(Color.white, 0.96f), 3.3f); Label(x, _row[i], 4, T(e.Text), Art.Hex(e.Color), TextAnchor.MiddleCenter, false, 15); }   // out of sight: beside their score
            }
        }

        // ---- News ----

        /// <summary>A sentence about you, against you, or about two others.</summary>
        string Tale(int a, int b, string you, string toYou, string others, int much = 0) => About(Me, a, b, Names, much, you, toYou, others);
        /// <summary>a walked into b's trap.</summary>
        string Trap(int a, int b, string yourOwn, string youTheirs, string theyYours, string theirOwn, string others) => T(a == Me ? b == Me ? yourOwn : youTheirs : b == Me ? theyYours : a == b ? theirOwn : others, Names[a], Names[b]);

        void Tell(int who, string text) { _news.Add((who, text, Time.time)); if (_news.Count > 4) _news.RemoveAt(0); }

        /// <summary>Counts what happened, spreads the news and lets the bots answer.</summary>
        void Gossip(GameEvent e)
        {
            _tally.Hear(e); int a = e.Player, b = e.Other;
            switch (e.Kind)
            {
                case EventKind.Tackled: Tell(a, Tale(a, b, "You tackled {1}", "{0} tackled you", "{0} tackled {1}")); BotSays(a, 0, 0.35f); BotSays(b, 1, 0.15f, 1.1f); break;
                case EventKind.Hit:
                    Tell(a, e.Value == (int)Gadget.Pillow ? Tale(a, b, "You floored {1} with a pillow", "{0} floored you with a pillow", "{0} floored {1} with a pillow") : Tale(a, b, "You threw loot at {1}", "{0} threw loot at you", "{0} threw loot at {1}")); BotSays(a, 0, 0.5f); break;
                case EventKind.Splatted: Tell(a, Tale(a, b, "You splatted {1}", "{0} splatted you", "{0} splatted {1}")); BotSays(a, 0, 0.5f); break;
                case EventKind.TrapSprung:
                    switch ((Gadget)e.Value)
                    {
                        case Gadget.BananaPeel: Tell(a, Trap(a, b, "You slipped on your own banana", "You slipped on {1}'s banana", "{0} slipped on your banana", "{0} slipped on their own banana", "{0} slipped on {1}'s banana")); break;
                        case Gadget.PotsOnString: Tell(a, Trap(a, b, "You ran into your own pots", "You ran into {1}'s pots", "{0} ran into your pots", "{0} ran into their own pots", "{0} ran into {1}'s pots")); break;
                        case Gadget.GluePuddle: Tell(a, Trap(a, b, "You got stuck in your own glue", "You got stuck in {1}'s glue", "{0} got stuck in your glue", "{0} got stuck in their own glue", "{0} got stuck in {1}'s glue")); break;
                        default: Tell(a, Trap(a, b, "You fell for your own fake loot", "You fell for {1}'s fake loot", "{0} fell for your fake loot", "{0} fell for their own fake loot", "{0} fell for {1}'s fake loot")); break;
                    }
                    if (a == b) BotSays(a, 3, 0.9f, 1.1f); else BotSays(b, 0, 0.6f); break;
                case EventKind.Caught: Tell(a, Tale(a, -1, "The human caught you", "", "The human caught {0}")); BotSays(a, 1, 0.6f, 1); break;
                case EventKind.DogBit: Tell(a, Tale(a, -1, "The dog bit you", "", "The dog bit {0}")); BotSays(a, 1, 0.4f, 1); break;
                case EventKind.HumanWoke: Tell(a, Tale(a, -1, "You woke the human!", "", "{0} woke the human!")); BotSays(a, 3, 0.8f, 0.8f); break;
                case EventKind.HumanTripped: Tell(a, Tale(a, -1, "You tripped the human!", "", "{0} tripped the human!")); BotSays(a, 0, 0.7f); break;
                case EventKind.Banked when e.Value >= 50: Tell(a, Tale(a, -1, "You banked {2}!", "", "{0} banked {2}!", e.Value)); BotSays(a, 2, 0.6f); break;
            }
        }

        /// <summary>The latest news, top right.</summary>
        void News()
        {
            float right = Screen.safeArea.xMax - 4 * U, y = _fps.ShowCounter ? 13 : 7;
            foreach (var (who, text, at) in _news)
            {
                float age = Time.time - at, a = Mathf.Clamp01(age * 8) * Mathf.Clamp01((NewsFor - age) * 3); float w = Wide(text) * 3 + 9.8f, x = right + (1 - Mathf.Clamp01(age * 8)) * 10 * U;
                Panel(new Rect(x - w * U, (y - 2.9f) * U, w * U, 5.8f * U), Fade(Ink, 0.76f * a), 2.9f); if (a > 0.5f) Badge(x - (Rtl ? 3.4f : w - 3.4f) * U, y, 2.9f, _cast[who]); Label(x - (Rtl ? 7.2f : 2.4f) * U, y, 3, text, Fade(Color.white, a), TextAnchor.MiddleRight); y += 6.9f;
            }
        }

        // ---- Afterwards ----

        /// <summary>One award after the other, in the place of a single line.</summary>
        string Award() { if (_awards.Count == 0) return ""; var a = _awards[(int)((Time.time - _resultsAt) / 2.6f) % _awards.Count]; return T(a.Title) + ": " + a.Text; }

        void StatsScreen(float cx)
        {
            Panel(Units(cx, 50, 166, 95), Fade(Ink, 0.93f), 7); int[] rank = _match.Ranking(); float left = cx - 42 * U, right = cx + 40 * U; const float cell = 14.2f;
            Title(left, 11, 7, T("WHO GOT WHO"), Gold, 1, 74); Label(left, 19, 3.3f, T("Tackles, throws and traps. Read it from left to right."), Cream, fit: 76); int most = 1; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) most = Mathf.Max(most, _tally.Got[i, j]);
            float X(int j) => left + Side * ((j - 1.5f) * cell + 13) * U; float Y(int i) => 41.5f + i * 12.2f; Label(left - Side * 36 * U, 29.5f, 3, T("got"), Fade(Cream, 0.7f));
            for (int j = 0; j < 4; j++) { Badge(X(j), 29.5f, 4.3f, _cast[rank[j]]); }
            for (int i = 0; i < 4; i++)
            {
                int a = rank[i]; Badge(left - Side * 36 * U, Y(i), 4.3f, _cast[a]); Label(left - Side * 30 * U, Y(i), 3.4f, Names[a], a == Me ? Gold : Color.white, Lead, true, 14.4f);
                for (int j = 0; j < 4; j++) { int n = _tally.Got[a, rank[j]]; bool own = i == j; Color c = own ? Fade(Color.white, 0.05f) : Color.Lerp(Fade(Color.white, 0.10f), Fade(Red, 0.95f), n == 0 ? 0 : 0.25f + 0.75f * n / most); Round(Units(X(j), Y(i), cell - 1.4f, 10.8f), c, 2.6f); if (n > 0 || !own) Label(X(j), Y(i), n > 0 ? 5.6f : 4, n > 0 ? n.ToString() : "-", n > 0 ? Color.white : Fade(Color.white, 0.35f)); }
            }
            int nemesis = _tally.Nemesis(Me); Label(left, 90.5f, 3.7f, nemesis < 0 ? T("Nobody laid a paw on you.") : T("Your nemesis: {0}", Names[nemesis]), Gold, fit: 76); Title(right, 11, 7, T("AWARDS"), Gold);
            for (int i = 0; i < _awards.Count; i++)
            {
                var a = _awards[i]; float y = 23.5f + i * 12.6f, age = Time.time - _statsAt - 0.12f * i; if (age < 0) continue; float slide = Mathf.Exp(-age * 12) * 14 * U; bool mine = a.Player == Me; Panel(new Rect(right - 38 * U + slide, (y - 5.6f) * U, 76 * U, 11.2f * U), mine ? Fade(Color.white, 0.96f) : Fade(Color.Lerp(Art.PlayerColors[a.Player], Ink, 0.45f), 0.95f), 4);
                Badge(right - Side * 31.5f * U + slide, y, 4.6f, _cast[a.Player]); Label(right - Side * 24.5f * U + slide, y - 2.5f, 3.5f, T(a.Title), mine ? Art.Hex("d9822b") : Gold, Lead, !mine, 59); Label(right - Side * 24.5f * U + slide, y + 2.3f, 3.4f, a.Text, mine ? Ink : Color.white, Lead, !mine, 59);
            }
            if (Press(right, 89.5f, "BACK", 40, 10.5f, Blue, null, 5)) _stats = false;
        }
        float _statsAt;

        // ---- Welcome gift ----

        /// <summary>Once for everyone, also for those who played before there was one.</summary>
        void Welcome() { if (PlayerPrefs.GetInt("gift", 0) == 1) return; _wardrobe.Gift(Wardrobe.WelcomeGift); PlayerPrefs.SetInt("gift", 1); SaveWardrobe(); _gift = true; }

        void GiftScreen(float x)
        {
            Panel(Units(x, 49, 82, 84), Fade(Ink, 0.90f), 7); Title(x, 18, 9, T("WELCOME GIFT!"), Gold, 1, 74); float s = (24 + Mathf.Sin(Time.time * 3)) * U; Icon(new Rect(x - s / 2, 37 * U - s / 2, s, s), Icons.Model("air_coin", 20, 5)); Label(x, 54, 6.5f, N("+{0} shinies", Wardrobe.WelcomeGift), Color.white); Label(x, 61, 3.6f, T("Dress up before your friends see you."), Cream, fit: 76);
            if (Press(x, 71.5f, "PICK AN OUTFIT", 62, 11.5f, Orange, null, 5.8f)) { _gift = false; _screen = Screens.Wardrobe; _page = 0; } if (Press(x, 84, "LATER", 34, 8.5f, Slate, null, 4)) _gift = false;
        }
    }
}

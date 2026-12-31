using System.Linq;
using RaccoonRush.Core;
using UnityEngine;
using static RaccoonRush.Core.Words;

namespace RaccoonRush.Game
{
    /// <summary>Playing with friends: opening a room, joining one with its code, and the lobby.</summary>
    public sealed partial class GameApp
    {
        /// <summary>The letters a room code can have. They leave out all that look alike.</summary>
        public const string CodeLetters = "6789BCDFGHJKLMNPQRTW"; const int CodeLength = 6;

        Party _party; RelayLink _link; Bot _stand; string _typed = "", _notice = ""; float _copied = -9, _asked; TouchScreenKeyboard _keys;
        static string MyName { get => PlayerPrefs.GetString("name", ""); set { PlayerPrefs.SetString("name", Profile.Clean(value)); PlayerPrefs.Save(); } }
        Profile Mine(int raccoon) => new Profile { Name = MyName, Raccoon = raccoon, Outfit = _wardrobe.Outfit.ToArray() };
        bool Guest => _party != null && !_party.Hosting;

        void OpenRoom(string code) { LeaveRoom(); _daily = NoDaily; _notice = ""; _asked = Time.time; _joinAt = Time.realtimeSinceStartup; Insight.Add("room_try", ("host", code == null)); _link = code == null ? RelayLink.Host() : RelayLink.Join(code); }

        void LeaveRoom() { _inRoom = false; _party?.Leave(); _party = null; _link?.Close(); _link = null; }

        /// <summary>Every frame, on every screen: a room keeps talking while you look at the results.</summary>
        void StepParty()
        {
            if (_keys != null) { if (_keys.status == TouchScreenKeyboard.Status.Done) MyName = _keys.text; if (_keys.status != TouchScreenKeyboard.Status.Visible) _keys = null; }
            if (_link != null)
            {
                _link.Step(); if (_link.Error != null) { Thrown(_link.Error); return; }
                if (_party == null && _link.Ready) _party = _link.Hosting ? new HostParty(_link, Named(Mine(_who))) : (Party)new GuestParty(_link, Mine(_who));
            }
            if (_party == null) return;
            _party.Poll(); if (_party.Closed != null) { Thrown(_party.Closed); return; }
            if (_party.Begin != null) { var s = _party.Begin; _party.Begin = null; StartOnline(s); return; }
            if (_party.Seat >= 0 && (_screen == Screens.Friends || _screen == Screens.Join || _screen == Screens.Results && Guest && _party.Phase == Phase.Lobby)) { _screen = Screens.Lobby; _lined = 0; Sound.Play("ui_pick"); Haptics.Play(Buzz.Success); }
            if (_screen != Screens.Lobby) return;
            // Everyone in the room stands on the stage. Build them again when someone comes, goes or changes.
            int looks = 17; for (int i = 0; i < Party.Seats; i++) { var p = _party.Taken[i]; looks = looks * 31 + (p == null ? 0 : p.Raccoon + 1); if (p != null) foreach (var x in p.Outfit) looks = looks * 31 + System.Array.IndexOf(Catalog.All, x) + 7; }
            if (looks != _lined) { _lined = looks; _stage.Line(Enumerable.Range(0, Party.Seats).Where(i => _party.Taken[i] != null).Select(i => (i, _party.Taken[i].Raccoon, (System.Collections.Generic.IEnumerable<Item>)_party.Taken[i].Outfit)).ToList()); }
        }
        int _lined;
        static Profile Named(Profile p) { if (p.Name == "") p.Name = RaccoonModel.Names[p.Raccoon]; return p; }

        /// <summary>A raccoon without a name of its own is called by its kind, in your language.</summary>
        static string Called(Profile p) => p == null ? "" : p.Name == "" || p.Name == RaccoonModel.Names[p.Raccoon] ? T(RaccoonModel.Names[p.Raccoon]) : p.Name;
        static string Dots => new string('.', 1 + (int)(Time.time * 2.5f) % 3);

        void Thrown(string why) { if (InMatch) CloseDiary(false); Insight.Add("room_out", ("why", why.Length > 90 ? why.Substring(0, 90) : why), ("on", _screen.ToString()), ("was_in", _inRoom), ("after", Time.realtimeSinceStartup - _joinAt)); LeaveRoom(); _notice = why; if (_screen != Screens.Join) _screen = Screens.Friends; Dress(); Sound.Play("ui_no"); Haptics.Play(Buzz.Medium); }

        void StartOnline(Setup s)
        {
            _view?.Dispose(); _me = _party.Seat; _match = new Match(s.Seed); _bots = new Bot[4]; _stand = new Bot(_me, s.Seed + 5, 0.55f);
            for (int i = 0; i < 4; i++) { _cast[i] = s.Players[i].Raccoon; Names[i] = i == _me ? T("You") : Called(s.Players[i]); _person[i] = s.Person[i]; }
            _party.Play(_match); Show(s.Players.Select(p => (System.Collections.Generic.IEnumerable<Item>)p.Outfit).ToArray()); OpenDiary(s.Seed); _screen = Screens.Countdown; _count = 3; Count();
        }

        // ---- Screens ----

        void FriendsScreen(float cx)
        {
            bool busy = _link != null; Title(cx, 12, 9, T("PLAY WITH FRIENDS"), Gold, 1, 86); Label(cx, 21.5f, 3.6f, T("Up to 4 players. Bots fill the empty seats."), Cream, fit: 84);
            string name = MyName == "" ? T(RaccoonModel.Names[_who]) : MyName; if (Press(cx, 32.5f, T("Name: {0}", name), 76, 10.5f, Slate, Icons.Face(_who), 4.6f, id: "NAME") && !busy) _keys = TouchScreenKeyboard.Open(MyName, TouchScreenKeyboardType.Default, false, false, false, false, T("Your name"), Profile.LongestName);
            if (busy) { Label(cx, 55, 5.2f, T("Connecting") + Dots, Color.white); if (Time.time - _asked > 20) Thrown("That took too long. Check your internet connection."); }
            else
            {
                if (Press(cx, 49, "HOST A GAME", 76, 15, Orange, Icons.Loot(LootKind.Golden), 7)) OpenRoom(null);
                if (Press(cx, 66.5f, "JOIN WITH A CODE", 76, 13.5f, Blue, null, 6)) { _typed = ""; _notice = ""; _screen = Screens.Join; }
            }
            if (_notice != "") Label(cx, 77.5f, 3.6f, T(_notice), Gold, fit: 86);
            if (Press(cx, 89, busy ? "CANCEL" : "BACK", 40, 12, Slate, null, 5.2f)) { if (busy) LeaveRoom(); else { _notice = ""; _screen = Screens.Menu; } }
        }

        void JoinScreen(float cx)
        {
            Panel(Units(cx, 50, 152, 94), Fade(Ink, 0.90f), 7); Title(cx, 11, 7.5f, _link != null ? T("CONNECTING") + Dots : T("ENTER THE CODE"), Gold);
            for (int i = 0; i < CodeLength; i++)
            {
                float x = cx + (i - (CodeLength - 1) / 2f) * 17 * U; bool next = i == _typed.Length && _link == null; Round(Units(x, 26, 15, 15.5f), next ? Gold : Fade(Color.white, 0.25f), 3.4f); Round(Units(x, 26, 13.8f, 14.3f), Ink, 3); if (i < _typed.Length) Label(x, 26, 9.5f, _typed[i].ToString(), Color.white);
            }
            if (_notice != "" && _link == null) Label(cx, 37.3f, 3.6f, T(_notice), Gold, fit: 140);
            for (int k = 0; k < CodeLetters.Length; k++)
                if (Press(cx + (k % 7 - 3) * 19.5f * U, 46.5f + k / 7 * 14, CodeLetters[k].ToString(), 17.5f, 11.8f, Blue, null, 6.5f, id: CodeLetters[k].ToString()) && _link == null && _typed.Length < CodeLength) { _notice = ""; _typed += CodeLetters[k]; if (_typed.Length == CodeLength) OpenRoom(_typed); }
            if (Press(cx + 3 * 19.5f * U, 74.5f, "<", 17.5f, 11.8f, Slate, null, 6.5f, id: "<") && _link == null && _typed.Length > 0) _typed = _typed.Substring(0, _typed.Length - 1);
            if (Press(cx - 24 * U, 89, _link != null ? "CANCEL" : "BACK", 40, 10.5f, Slate, null, 5)) { if (_link != null) LeaveRoom(); else { _notice = ""; _screen = Screens.Friends; } }
            if (_link == null && Press(cx + 24 * U, 89, "PASTE", 40, 10.5f, Purple, null, 5))
            {
                // Friends paste the whole message, so look for the code in it.
                string found = FindCode(GUIUtility.systemCopyBuffer); if (found == "") _notice = "There is no room code to paste."; else { _notice = ""; OpenRoom(_typed = found); }
            }
            if (_link != null && _party == null && Time.time - _asked > 20) Thrown("That took too long. Check your internet connection.");
        }

        /// <summary>The last word that could be a room code.</summary>
        static string FindCode(string s) => (s ?? "").ToUpperInvariant().Split(' ', '\n', '\r', '\t', ':', '.', ',').LastOrDefault(w => w.Length == CodeLength && w.All(c => CodeLetters.IndexOf(c) >= 0)) ?? "";

        void LobbyScreen(float cx)
        {
            bool host = _party.Hosting; string code = _link != null ? _link.Code : ""; Panel(Units(cx, 15, 80, 21), Fade(Ink, 0.86f), 5); Label(cx - Side * 34 * U, 9, 3.4f, T("ROOM CODE"), Cream, Lead); Label(cx - Side * 34 * U, 18, 10.5f, code, Gold, Lead);
            if (Press(cx + Side * 25 * U, 15, Time.time - _copied < 2 ? "SENT!" : "SHARE", 25, 13, Purple, null, 4.8f)) { _copied = Time.time; Share(code); }
            for (int i = 0; i < Party.Seats; i++)
            {
                var p = _party.Taken[i]; float x = cx + (i - 1.5f) * 20.3f * U; bool me = i == _party.Seat; if (me) Panel(Units(x, 45.5f, 20.4f, 33.4f), Color.white, 4.6f);
                if (p == null) { Round(Units(x, 45, 18.4f, 31), Fade(Ink, 0.62f), 4); Label(x, 43, 9, "?", Fade(Color.white, 0.35f)); Label(x, 57, 3, T("Bot or friend"), Fade(Color.white, 0.6f), fit: 17); continue; }
                if (Card(x, 45, 18.4f, 31, Art.Hex(RaccoonModel.Colors[p.Raccoon]), Icons.Face(p.Raccoon), Called(p), T(me ? "You" : i == 0 ? "Host" : "Ready"), 4.2f) && me) NextRaccoon();
            }
            Label(cx, 65.5f, 3.4f, T("Tap your card to change raccoon"), Cream, fit: 84);
            if (host) { if (Press(cx, 76.5f, "START", 76, 14, Orange, null, 8)) ((HostParty)_party).StartMatch((ulong)System.DateTime.UtcNow.Ticks); }
            else Label(cx, 76.5f, 5, _party.Phase == Phase.Playing ? T("A match is running. You're in the next one!") : T("Waiting for {0} to start", Called(_party.Taken[0])) + Dots, Color.white, fit: 84);
            if (Press(cx + 20 * U, 91, "OUTFITS", 36, 10.5f, Purple, null, 4.8f)) { _screen = Screens.Wardrobe; _page = 0; Dress(); }
            if (Press(cx - 20 * U, 91, "LEAVE", 36, 10.5f, Slate, null, 4.8f)) { LeaveRoom(); _screen = Screens.Friends; Dress(); }
        }

        void NextRaccoon()
        {
            int n = RaccoonModel.All.Length, who = _party.Taken[_party.Seat].Raccoon; do who = (who + 1) % n; while (Enumerable.Range(0, Party.Seats).Any(i => i != _party.Seat && _party.Taken[i] != null && _party.Taken[i].Raccoon == who));
            _party.Change(_party.Hosting ? Named(Mine(who)) : Mine(who)); Insight.Add("raccoon", ("name", RaccoonModel.Names[who])); Sound.Play("ui_pick"); Sound.Play("voice_happy", 0.9f, MatchSound.Tone[who], 0, -1, 0.12f); Haptics.Play(Buzz.Light);
        }

        /// <summary>The buttons under the results of an online match.</summary>
        void ResultsOnline(float cx)
        {
            if (_party.Hosting)
            {
                if (Press(cx + 20 * U, 90, "ONE MORE", 48, 14, Orange, null, 6.5f)) ((HostParty)_party).StartMatch((ulong)System.DateTime.UtcNow.Ticks);
                if (Press(cx - 26 * U, 90, "LOBBY", 36, 14, Blue, null, 5.5f)) { ((HostParty)_party).BackToLobby(); _screen = Screens.Lobby; _lined = 0; }
                return;
            }
            Label(cx + 20 * U, 90, 4.2f, T("Waiting for {0}", Called(_party.Taken[0])) + Dots, Color.white, fit: 44); if (Press(cx - 26 * U, 90, "LEAVE", 36, 14, Slate, null, 5.5f)) { LeaveRoom(); _screen = Screens.Menu; Dress(); }
        }

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void RaccoonShare(string text);
#endif
        static void Share(string code)
        {
            string text = T("Rob a house with me in Raccoon Rush! Tap FRIENDS, then JOIN WITH A CODE. Room code:") + " " + code; GUIUtility.systemCopyBuffer = code;
#if UNITY_IOS && !UNITY_EDITOR
            RaccoonShare(text);
#else
            Debug.Log(text);
#endif
        }
    }
}

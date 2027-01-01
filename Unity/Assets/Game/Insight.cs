using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using RaccoonRush.Core;
using UnityEngine;
using UnityEngine.Networking;

using static RaccoonRush.Core.Words;

namespace RaccoonRush.Game
{
    /// <summary>
    /// Play data: how the game is played, sent to our own database, and only if the player said yes. It carries a random number made on this phone,
    /// never a name, a room code or an advertising ID. Turning it off erases what was sent. The database's side is in tools/Insight/schema.sql.
    /// </summary>
    public static class Insight
    {
        // Meant to be public: this key can only add events and erase one's own. It can't read anything.
        const string Url = "https://soromjhgchxdxxhqrong.supabase.co/rest/v1/rpc/", Key = "sb_publishable_u0xfW8Pnv03yk3GOF9qmeQ_qEaHoB3G";

        static Outbox _box; static Guid _player; static UnityWebRequest _request; static bool _erasing; static float _next, _wait; static int _errors; static readonly HashSet<string> _told = new HashSet<string>();
        public static bool On { get; private set; }
        /// <summary>The player has not been asked yet.</summary>
        public static bool Ask { get; private set; }
        public static int Sent { get; private set; }
        public static string Trouble { get; private set; } = "";
        /// <summary>Everything has arrived.</summary>
        public static bool Idle => _request == null && (_box == null || _box.Waiting == 0) && PlayerPrefs.GetString("insight.erase", "") == "";
        static string Saved => Path.Combine(Application.persistentDataPath, "insight.txt");
        static bool Test => Application.platform != RuntimePlatform.IPhonePlayer && Application.platform != RuntimePlatform.Android;
        static double Now => (DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;

        public static void Start()
        {
            int answer = PlayerPrefs.GetInt("insight", -1); Ask = answer < 0; On = answer == 1;
            Application.logMessageReceived += (text, stack, kind) =>
            {
                if (!On || kind == LogType.Log || kind == LogType.Warning && !text.StartsWith("Relay:") && !text.StartsWith("Online:") || _errors >= 10 || !_told.Add(text)) return;
                _errors++; Add("error", ("kind", kind.ToString()), ("text", Cut(text, 300)), ("where", Cut(stack, 500)));
            };
            if (On) Open();
        }

        static string Cut(string s, int most) => (s ?? "").Length > most ? s.Substring(0, most) : s ?? "";

        /// <summary>A new session: at the start, and after a long time away.</summary>
        public static void Open()
        {
            if (!On) return; if (!Guid.TryParse(PlayerPrefs.GetString("insight.id", ""), out _player)) { _player = Guid.NewGuid(); PlayerPrefs.SetString("insight.id", _player.ToString()); PlayerPrefs.SetString("insight.since", DateTime.UtcNow.ToString("yyyy-MM-dd")); PlayerPrefs.SetInt("insight.sessions", 0); }
            string old = ""; try { old = _box != null ? _box.Save() : File.Exists(Saved) ? File.ReadAllText(Saved) : ""; } catch (IOException) { }
            _box = new Outbox(Guid.NewGuid(), Application.version, old); _errors = 0; _told.Clear();
        }

        public static void Answer(bool yes)
        {
            Ask = false; if (yes == On && PlayerPrefs.HasKey("insight")) return; On = yes; PlayerPrefs.SetInt("insight", yes ? 1 : 0);
            if (yes) Open(); else if (_box != null) { PlayerPrefs.SetString("insight.erase", _player.ToString()); PlayerPrefs.DeleteKey("insight.id"); _box.Clear(); Save(); _next = 0; }
            PlayerPrefs.Save();
        }

        public static void Add(string name, params (string Key, object Value)[] data) => Add(name, data.ToDictionary(d => d.Key, d => d.Value));
        public static void Add(string name, Dictionary<string, object> data) { if (On && _box != null) _box.Add(name, Now, data); }

        public static void Save() { if (_box == null) return; try { File.WriteAllText(Saved, _box.Save()); } catch (IOException) { } catch (UnauthorizedAccessException) { } }

        /// <summary>Every frame. calm is false during a match, so that sending never costs a frame there.</summary>
        public static void Step(bool calm)
        {
            float now = Time.realtimeSinceStartup;
            if (_request != null)
            {
                if (!_request.isDone) return; long code = _request.responseCode; string said = _request.downloadHandler.text.Trim(); bool ok = code >= 200 && code < 300 && !said.StartsWith("-");
                if (!ok) Trouble = code + " " + (_request.error ?? "") + " " + Cut(said, 200); _wait = ok ? 0 : Mathf.Clamp(_wait * 2, 20, 600); _next = now + (ok ? 8 : _wait);
                if (_erasing) { if (ok) { PlayerPrefs.DeleteKey("insight.erase"); PlayerPrefs.Save(); } }
                else { int before = _box.Waiting; _box.Done(ok || code == 400); if (ok) Sent += before - _box.Waiting; if (ok) Save(); }   // 400: the server can't read it and never will
                _request.Dispose(); _request = null; return;
            }
            if (!calm || now < _next || Application.internetReachability == NetworkReachability.NotReachable) return;
            string erase = PlayerPrefs.GetString("insight.erase", ""); _erasing = erase != "";
            if (_erasing) Post("raccoon_forget", "{\"p_player\":\"" + erase + "\"}");
            else if (On && _box != null) { string body = _box.Take(_player, Now, Test); if (body != null) Post("raccoon_track", body); else _next = now + 2; }
        }

        static void Post(string what, string body)
        {
            _request = new UnityWebRequest(Url + what, "POST") { uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)), downloadHandler = new DownloadHandlerBuffer(), timeout = 20 };
            _request.SetRequestHeader("Content-Type", "application/json"); _request.SetRequestHeader("apikey", Key); _request.SendWebRequest();
        }
    }

    /// <summary>What the game tells Insight.</summary>
    public sealed partial class GameApp
    {
        Diary _diary; string _seedName = ""; Screens _seen = Screens.Menu; float _seenAt, _openAt, _awayAt, _joinAt; bool _away, _inRoom; int _played, _people, _emotes, _frames60, _hitches; float _framesFor, _worst;

        void StartInsight()
        {
            Insight.Start(); _openAt = _seenAt = Time.realtimeSinceStartup; Application.lowMemory += () => Insight.Add("low_memory", ("screen", _screen.ToString()));
            if (Insight.On) OpenSession();
        }

        void OpenSession()
        {
            string was = PlayerPrefs.GetString("insight.open", ""); int n = PlayerPrefs.GetInt("insight.sessions", 0) + 1; PlayerPrefs.SetInt("insight.sessions", n); _played = 0;
            int days = DateTime.TryParse(PlayerPrefs.GetString("insight.since", ""), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var since) ? (int)(DateTime.UtcNow.Date - since.Date).TotalDays : 0;
            var r = Screen.currentResolution;
            Insight.Add("start", ("session", n), ("day", days), ("model", SystemInfo.deviceModel), ("os", SystemInfo.operatingSystem), ("language", Application.systemLanguage.ToString()), ("speaks", Codes[(int)Now]), ("utc", Math.Round(TimeZoneInfo.Local.GetUtcOffset(DateTime.Now).TotalHours, 2)),
                ("screen", Screen.width + "x" + Screen.height), ("hz", (int)Math.Round(Rate.Of(r))), ("memory", SystemInfo.systemMemorySize), ("battery", SystemInfo.batteryLevel), ("online", Application.internetReachability.ToString()),
                ("fps", _fps.Chosen), ("music", Sound.MusicOn), ("sounds", Sound.EffectsOn), ("vibration", Haptics.On),
                ("matches", _wardrobe.Progress(Goal.Matches)), ("wins", _wardrobe.Progress(Goal.Wins)), ("best", _best), ("shinies", _wardrobe.Shinies), ("owned", Catalog.All.Count(_wardrobe.Owns)), ("raccoon", RaccoonModel.Names[_who]), ("outfit", _wardrobe.Outfit.Select(i => i.Id).ToArray()), ("named", MyName != ""));
            if (was != "") Insight.Add("crash", ("screen", was));   // it was open and never closed
            Mark(true);
        }

        /// <summary>Remembers on the phone that the game is open, so that the next start knows whether it ended badly.</summary>
        void Mark(bool open) { PlayerPrefs.SetString("insight.open", open && Insight.On ? _screen.ToString() : ""); PlayerPrefs.Save(); }

        void StepInsight()
        {
            if (_screen != _seen)
            {
                float now = Time.realtimeSinceStartup; Insight.Add("screen", ("name", _screen.ToString()), ("from", _seen.ToString()), ("after", now - _seenAt)); bool match = _screen == Screens.Playing || _seen == Screens.Playing; _seen = _screen; _seenAt = now; if (match) Mark(true);
            }
            if (_screen == Screens.Playing && Time.unscaledDeltaTime < 2) { float dt = Time.unscaledDeltaTime; _frames60++; _framesFor += dt; _worst = Mathf.Max(_worst, dt); if (dt > 0.1f) _hitches++; }
            if (_party != null && _party.Seat >= 0)
            {
                if (!_inRoom) { _inRoom = true; _people = _party.People; Insight.Add("room_in", ("host", _party.Hosting), ("after", Time.realtimeSinceStartup - _joinAt), ("people", _people)); }
                else if (_party.People != _people) { _people = _party.People; Insight.Add("room_people", ("host", _party.Hosting), ("people", _people), ("screen", _screen.ToString())); }
            }
            Insight.Step(!InMatch);
        }

        /// <summary>A button was tapped. Names and room codes stay on the phone.</summary>
        void Tapped(string label) { if (_screen != Screens.Join || label.Length > 1) Insight.Add("tap", ("on", _screen.ToString()), ("what", label)); }

        string Mode => _party != null ? _party.Hosting ? "host" : "guest" : _daily != NoDaily ? "daily" : "solo";

        void OpenDiary(ulong seed)
        {
            _diary = new Diary(_match, Me, _view.Plan); _seedName = seed.ToString(); _emotes = _frames60 = _hitches = 0; _framesFor = _worst = 0; _played++;
            Insight.Add("match_start", ("mode", Mode), ("bots", Against.ToString()), ("seed", _seedName), ("number", _played), ("people", _person.Count(p => p)), ("twist", _match.Twist.ToString()), ("raccoon", RaccoonModel.Names[_cast[Me]]), ("outfit", _outfits[Me].Select(i => i.Id).ToArray()));
        }

        void CloseDiary(bool finished)
        {
            if (_diary == null) return; var d = _diary.Page(finished); _diary = null; var g = _party as GuestParty;
            d["mode"] = Mode; d["bots"] = Against.ToString(); d["seed"] = _seedName; d["number"] = _played; d["matches"] = _wardrobe.Progress(Goal.Matches); d["person"] = _person.ToArray(); d["people"] = _person.Count(p => p); d["raccoon"] = RaccoonModel.Names[_cast[Me]]; d["cast"] = _cast.Select(c => RaccoonModel.Names[c]).ToArray(); d["outfit"] = _outfits[Me].Select(i => i.Id).ToArray();
            d["fps"] = _framesFor > 0 ? _frames60 / _framesFor : 0; d["fps_want"] = _fps.Chosen; d["worst_ms"] = _worst * 1000; d["hitches"] = _hitches; d["emotes"] = _emotes; if (g != null) d["delay"] = g.Delay;
            if (finished) { d["best"] = _newBest; d["earned"] = _reward.Shinies; d["unlocked"] = _reward.Unlocked.Select(i => i.Id).ToArray(); d["shinies"] = _wardrobe.Shinies; }
            Insight.Add("match", d); Insight.Save();
        }

        void OnApplicationPause(bool away)
        {
            float now = Time.realtimeSinceStartup;
            if (away && !_away) { _away = true; _awayAt = (float)DateTime.UtcNow.TimeOfDay.TotalSeconds; Leaving("pause"); }
            else if (!away && _away)
            {
                _away = false; float gone = (float)DateTime.UtcNow.TimeOfDay.TotalSeconds - _awayAt; if (gone < 0) gone += 86400;
                if (gone > 600 && !InMatch) { Insight.Open(); if (Insight.On) { PlayerPrefs.SetString("insight.open", ""); OpenSession(); } } else Insight.Add("back", ("after", gone));
                _openAt = _seenAt = now; Mark(true);
            }
        }

        void OnApplicationQuit() { if (!_away) { _away = true; Leaving("quit"); } }

        void Leaving(string how)
        {
            Insight.Add(how, ("screen", _screen.ToString()), ("in_match", InMatch ? _match.Time : -1f), ("open", Time.realtimeSinceStartup - _openAt), ("played", _played), ("battery", SystemInfo.batteryLevel)); Insight.Save(); Mark(false);
        }

        void AskScreen(float x)
        {
            Panel(Units(x, 49, 86, 84), Fade(Ink, 0.90f), 7); Title(x, 17.5f, 7.4f, T("HELP MAKE IT BETTER?"), Gold, 1, 78); Badge(x, 32, 8, _who); Label(x, 46, 4.8f, T("May we see how you play?"), Color.white, fit: 78);
            Label(x, 53.5f, 3.5f, T("Matches, taps, speed and crashes,"), Cream, fit: 78); Label(x, 58.3f, 3.5f, T("stored under a random number."), Cream, fit: 78); Label(x, 64.2f, 3.5f, T("Never your name. Never for ads."), Cream, fit: 78);
            if (Press(x - 20 * U, 75, "YES", 36, 11.5f, Green, null, 5.8f)) { Insight.Answer(true); OpenSession(); } if (Press(x + 20 * U, 75, "NO", 36, 11.5f, Blue, null, 5.8f)) Insight.Answer(false);
            Label(x, 86, 3.1f, T("You can change this in Settings."), Cream, fit: 78);
        }
    }

    static class Rate
    {
#if UNITY_2022_2_OR_NEWER
        public static double Of(Resolution r) => r.refreshRateRatio.value;
#else
        public static double Of(Resolution r) => r.refreshRate;
#endif
    }
}

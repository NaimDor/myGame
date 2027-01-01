using System.Collections;
using System.IO;
using System.Linq;
using RaccoonRush.Core;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>
    /// Desktop test builds only: with "-tour FOLDER" the game walks through its screens, plays a match by itself and saves pictures.
    /// The Screenshots job on GitHub uses it. It is compiled out of the phone build.
    /// </summary>
    public sealed partial class GameApp
    {
        bool _autoplay = false, _photo = false, _asking = false;
        partial void TourStep();
#if UNITY_STANDALONE
        string _tour; bool _tourChecked;
        partial void TourStep()
        {
            if (_tourChecked) return; _tourChecked = true;
            string[] a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-tour"); if (i < 0 || i + 1 >= a.Length) return;
            _tour = a[i + 1]; Directory.CreateDirectory(_tour); Application.runInBackground = true;
            int k = System.Array.IndexOf(a, "-online"); if (k >= 0) StartCoroutine(Online(a[k + 1] == "host", a[k + 2] == "relay")); else StartCoroutine(Tour());
        }

        /// <summary>
        /// Two copies of the game play each other: "-online host|guest direct|relay". They meet through a file with the room code.
        /// The job compares the results they print.
        /// </summary>
        IEnumerator Online(bool host, bool relay)
        {
            string me = host ? "host" : "guest", file = Path.Combine(_tour, "code.txt"); _autoplay = true; RelayLink.Player = me; if (!Insight.On) { Insight.Answer(true); OpenSession(); } yield return new WaitForSeconds(1); _screen = Screens.Friends;
            void Log(string s) => Debug.Log("ONLINE " + me + " " + s); void Stop(string s) { Log("FAILED " + s); Application.Quit(1); }
            if (host) { if (relay) OpenRoom(null); else _link = RelayLink.Direct(true, 7979); } else { while (!File.Exists(file)) yield return new WaitForSeconds(0.2f); yield return new WaitForSeconds(0.5f); if (relay) OpenRoom(File.ReadAllText(file)); else _link = RelayLink.Direct(false, 7979); }
            yield return Until(() => _screen == Screens.Lobby || _notice != "", 40); if (_screen != Screens.Lobby) { Stop("no room: " + _notice); yield break; }
            if (host) { Log("room " + _link.Code); File.WriteAllText(file + ".new", _link.Code); File.Move(file + ".new", file); }
            yield return Until(() => _party == null || _party.People > 1, 60); if (_party == null || _party.People < 2) { Stop("nobody came: " + _notice); yield break; }
            yield return new WaitForSeconds(1.5f); Say(4); yield return Until(() => _heardEmotes > 0, 15); if (_heardEmotes == 0) { Stop("no emote arrived"); yield break; } yield return Shot(me + "-1-lobby"); yield return new WaitForSeconds(host ? 2 : 0); if (host) ((HostParty)_party).StartMatch(20261230);
            yield return Until(() => _screen == Screens.Playing, 30); if (_screen != Screens.Playing) { Stop("no match"); yield break; }
            var g = _party as GuestParty; int late = 0, ahead = 0, quiet = 0, n = 0; float start = Time.realtimeSinceStartup, next = 20;
            while (_screen == Screens.Playing) { if (g != null) { late += g.Delay; ahead += g.Unanswered; quiet = Mathf.Max(quiet, g.Silence); } n++; if (_match.Time > next) { Say(host ? 0 : 1); yield return new WaitForSeconds(0.6f); yield return Shot(me + "-2-match-" + (int)next); next += 40; } yield return null; if (Time.realtimeSinceStartup - start > 420) { Stop("match never ended"); yield break; } }
            if (_screen != Screens.Results) { Stop("thrown out: " + _notice); yield break; }
            Log($"RESULT {string.Join(",", _match.Players.Select(p => p.Banked))} rank {string.Join("", _match.Ranking())} got {string.Join("", _tally.Got.Cast<int>())} woke {string.Join("", _tally.Woke)}"); Log($"heard {_heardEmotes} emotes"); Log($"{n / (Time.realtimeSinceStartup - start):0} fps, took {Time.realtimeSinceStartup - start:0} s" + (g != null ? $", others {late * 33 / n} ms behind, own {ahead * 33 / n} ms ahead, longest silence {quiet * 33} ms" : ""));
            yield return new WaitForSeconds(2); Say(5); yield return new WaitForSeconds(0.6f); yield return Shot(me + "-3-results"); _stats = true; _statsAt = Time.time; yield return new WaitForSeconds(1.5f); yield return Shot(me + "-3-stats"); _stats = false;
            // Once more, and then the host walks out: the guest must be told.
            if (host) { ((HostParty)_party).StartMatch(5); yield return new WaitForSeconds(8); Log("LEAVING"); LeaveRoom(); _screen = Screens.Menu; yield return new WaitForSeconds(1); }
            else { yield return Until(() => _party == null, 60); if (_party != null) { Stop("not told that the host left"); yield break; } Log("TOLD " + _notice); yield return new WaitForSeconds(0.5f); yield return Shot(me + "-4-left"); }
            OnApplicationQuit(); yield return Until(() => Insight.Idle, 40); Log($"insight sent {Insight.Sent} {Insight.Trouble}"); Log("DONE"); Application.Quit();
        }

        static IEnumerator Until(System.Func<bool> done, float seconds) { for (float end = Time.realtimeSinceStartup + seconds; !done() && Time.realtimeSinceStartup < end;) yield return null; }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame(); var t = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); File.WriteAllBytes(Path.Combine(_tour, name + ".png"), t.EncodeToPNG()); Destroy(t);
        }

        bool _filming; int _frames; BinaryWriter _track; float _loudest;

        /// <summary>Saves every picture and all the sound of the parts where _filming is on. The job makes a video of them.</summary>
        IEnumerator Film()
        {
            string folder = _tour + "-film"; Directory.CreateDirectory(folder); int channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2; if (!AudioRenderer.Start()) { Debug.LogError("Can't record sound"); yield break; }
            File.WriteAllText(Path.Combine(folder, "sound.txt"), AudioSettings.outputSampleRate + " " + channels + "\n"); _track = new BinaryWriter(File.Create(Path.Combine(folder, "sound.raw"))); var t = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            while (true)
            {
                yield return new WaitForEndOfFrame(); int n = AudioRenderer.GetSampleCountForCaptureFrame() * channels; if (n <= 0) continue;
                using (var x = new Unity.Collections.NativeArray<float>(n, Unity.Collections.Allocator.Temp)) { AudioRenderer.Render(x); if (!_filming) continue; foreach (float v in x) { _track.Write(v); _loudest = Mathf.Max(_loudest, Mathf.Abs(v)); } }
                t.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); File.WriteAllBytes(Path.Combine(folder, _frames++.ToString("00000") + ".jpg"), t.EncodeToJPG(88));
            }
        }

        /// <summary>The screens with the most text, in every language but English.</summary>
        IEnumerator Tongues(bool after)
        {
            var was = _screen; _party = null; _who = 0; if (!after) Dress();
            for (int i = 1; i < Words.Codes.Length; i++)
            {
                string code = "10-" + Words.Codes[i]; Speak((Tongue)i); IEnumerator On(Screens s, string name) { _screen = s; yield return null; yield return null; yield return Shot(code + "-" + name); }
                if (after) { _awards = _tally.Awards(Names, Me); _stats = false; yield return On(Screens.Results, "results"); _stats = true; _statsAt = Time.time - 5; yield return On(Screens.Results, "stats"); _stats = false; continue; }
                Choose((Level)(i % 3)); yield return On(Screens.Menu, "menu"); Choose(Level.Medium); _gift = true; yield return On(Screens.Menu, "gift"); _gift = false; _asking = true; yield return On(Screens.Menu, "ask"); _asking = false; yield return On(Screens.Settings, "settings"); yield return On(Screens.Language, "language");
                _who = i; Dress(); yield return On(Screens.Raccoons, "raccoons"); _who = 0; Dress(); _page = i % 4; yield return On(Screens.Wardrobe, "outfits"); _notice = "There is no room with that code. Ask for a new one."; yield return On(Screens.Friends, "friends"); yield return On(Screens.Join, "join"); _notice = "";
                _daily = i; while (true) { Begin(); if (_match.Twist != Twist.None) break; _daily++; } _count = 1.4f; yield return On(Screens.Countdown, "countdown"); _count = 0; _screen = Screens.Playing;
                for (int k = 0; k < 300 && _news.Count < 3; k++) { for (int m = 0; m < 6 && !_match.Over; m++) { for (int j = 0; j < 4; j++) _inputs[j] = _bots[j].Decide(_match); _match.Tick(_inputs); Ticked(); } if (_match.Over) break; }
                Say(i); yield return On(Screens.Playing, "match"); _controls.Open(true); yield return On(Screens.Playing, "emotes"); _controls.Open(false); CloseDiary(false); _daily = NoDaily; _screen = Screens.Menu; yield return null;
            }
            Speak(Tongue.English); _screen = was; Debug.Log("WORDS missing: " + Words.Missing.Count + " " + string.Join(" / ", Words.Missing));
        }

        IEnumerator Tour()
        {
            Time.captureFramerate = 30;   // game time follows the frames, however slowly they are drawn
            StartCoroutine(Film()); yield return new WaitForSeconds(1); yield return Shot("01-ask"); if (!Insight.On) { Insight.Answer(true); OpenSession(); } yield return new WaitForSeconds(0.2f); yield return Shot("01-gift"); _gift = false; _filming = true; yield return new WaitForSeconds(3); _filming = false; yield return Shot("01-menu"); _screen = Screens.Settings; yield return new WaitForSeconds(0.2f); yield return Shot("01-settings"); _screen = Screens.Friends; yield return new WaitForSeconds(0.2f); yield return Shot("01-friends"); _screen = Screens.Join; _typed = "B7K"; yield return new WaitForSeconds(0.2f); yield return Shot("01-join"); _typed = ""; _screen = Screens.Raccoons;
            for (int i = 0; i < RaccoonModel.All.Length; i++) { _who = i; Dress(); yield return new WaitForSeconds(1.4f); yield return Shot("02-" + RaccoonModel.All[i]); }
            yield return Tongues(false); _screen = Screens.Wardrobe;
            for (_page = 0; _page < 4; _page++) { yield return new WaitForSeconds(0.5f); yield return Shot("02-outfits" + _page); } _page = 0;
            for (int i = 0; i < Catalog.All.Length; i++) { _stage.Dress(i % RaccoonModel.All.Length, new[] { Catalog.All[i] }); yield return new WaitForSeconds(1.2f); yield return Shot("03-" + Catalog.All[i].Id); }
            // Two random houses: the whole of each from above, then every room as the player sees it.
            _who = 0; Dress(); _autoplay = _photo = true;
            for (int day = 1, done = 0; done < 2; day++)
            {
                _daily = day; Begin(); if (_match.Twist == Twist.PowerCut) continue; done++; _count = 99; var plan = _view.Plan; var h = plan.House; _view.Watch = new Vector3(h.Width / 2f, 0, -h.Height / 2f); _view.Away = 3.1f; yield return new WaitForSeconds(0.3f); yield return Shot($"07-house{day}-all"); _view.Away = 1;
                for (int r = 1; r < plan.Rooms.Count && r <= 7; r++)
                {
                    float x = 0, y = 0; int n = 0; for (int i = 0; i < plan.RoomOf.Length; i++) if (plan.RoomOf[i] == r) { x += i % h.Width + 0.5f; y += i / h.Width + 0.5f; n++; }
                    if (n < 12) continue; _view.Watch = MatchView.World(new Vec2(x / n, y / n)); yield return new WaitForSeconds(0.2f); yield return Shot($"07-house{day}-{r}-{plan.Rooms[r]}");
                }
                _view.Watch = MatchView.World(h.Cans[0]) + new Vector3(2, 0, -1.5f); yield return new WaitForSeconds(0.2f); yield return Shot($"07-house{day}-garden");
            }
            // Everything close up: loot, gadgets, then the human and the dog in all they do.
            for (int day = 1; ; day++) { _daily = day; Begin(); if (_match.Twist == Twist.GuardDog) break; }
            _count = 99; var root = new GameObject("Close").transform; Vector3 mid = MatchView.World(_match.House.Bed); _view.Away = 0.42f; _view.Watch = mid + new Vector3(-0.2f, 0.4f, 0); yield return new WaitForSeconds(1.5f); yield return Shot("08-asleep");
            var spot = new Vector3(-13, 0, -10); root.position = spot; _view.Watch = spot; _view.Away = 0.62f;
            for (int k = 0; k < 7; k++) { var g = Art.Loot(root, k).transform; g.localPosition = new Vector3(k * 1.05f - 3.2f, 0, 0.9f); g.localScale = Vector3.one * 1.3f; }
            for (int k = 1; k < 9; k++) { var g = Art.Gadget(root, (Gadget)k).transform; g.localPosition = new Vector3(k * 0.92f - 4.1f, 0.3f, -0.9f); g.localScale = Vector3.one * 1.3f; }
            yield return new WaitForSeconds(0.1f); yield return Shot("08-things"); foreach (Transform c in root) Destroy(c.gameObject);
            var fx = new Effects(root); var man = new HumanView(root, new Vector3(0, 0, 60)); var dog = new DogView(root); Art.Cloud(root, 1.8f).transform.localPosition = new Vector3(3, 0, 1.2f);
            for (int k = 0; k < 6; k++)
            {
                bool trip = k == 4, hunt = k == 2 || k == 3; float go = k == 0 ? 0 : hunt ? 4.5f : 2; var way = Quaternion.Euler(0, 150 + k * 45, 0) * Vector3.forward * (trip || k == 5 ? 0.01f : go);
                for (int i = 0; i < 26 + k * 4; i++) { man.Draw(true, trip, hunt, new Vector3(-1.4f, 0, 0), way, 0.033f, fx); dog.Draw(hunt, trip, new Vector3(1.2f, 0, -0.3f), way, 0.033f); if (i == 24) { fx.Burst(k % 2 == 0 ? "star" : "coin", null, new Vector3(3, 0.6f, -0.5f), 10, 0.3f); fx.Dust(new Color32(226, 221, 236, 255), new Vector3(0, 0.2f, -1.4f), 6, 0.4f); } fx.Step(0.033f); }
                yield return Shot("08-close-" + k);
            }
            Destroy(root.gameObject); _daily = NoDaily; _photo = false;
            _filming = true; Begin(); yield return new WaitForSeconds(2.5f); yield return Shot("04-countdown"); yield return new WaitForSeconds(1);
            for (int i = 0; i < 24 && _screen == Screens.Playing; i++) { if (i == 5) _controls.Open(true); if (i == 6 || i == 14 || i == 20) Say(i % 6); yield return new WaitForSeconds(i < 12 ? 0.7f : 4); yield return Shot("05-match-" + i.ToString("00")); }
            _filming = false; while (_screen == Screens.Playing && _match.Time < _match.Rules.MatchLength - 12) { for (int k = 0; k < 60 && !_match.Over; k++) { for (int i = 0; i < 4; i++) _inputs[i] = _bots[i].Decide(_match); _match.Tick(_inputs); Ticked(); } yield return null; }
            _filming = true; while (_screen == Screens.Playing) yield return null;
            yield return new WaitForSeconds(1.5f); yield return Shot("06-results"); Say(0); yield return new WaitForSeconds(3); yield return Shot("06-results-b"); _stats = true; _statsAt = Time.time; yield return new WaitForSeconds(3); yield return Shot("06-stats"); _filming = false; yield return Tongues(true); _track.Dispose(); Debug.Log($"Filmed {_frames} frames, loudest sample {_loudest:0.00}, before limiting {Limiter.Peak:0.00}, limited {Limiter.Caught} of {Limiter.All}"); AudioRenderer.Stop(); OnApplicationQuit(); yield return Until(() => Insight.Idle, 40); Debug.Log($"INSIGHT sent {Insight.Sent}, all arrived: {Insight.Idle} {Insight.Trouble}"); Application.Quit();
        }
#endif
    }
}

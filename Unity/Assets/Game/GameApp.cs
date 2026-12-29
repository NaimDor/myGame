using System.Linq;
using RaccoonRush.Core;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>Starts itself in any scene: menu, 3-minute match against bots, results, again.</summary>
    public sealed class GameApp : MonoBehaviour
    {
        enum Screens { Menu, Countdown, Playing, Results }
        const int Me = 0;
        static readonly string[] Names = { "You", "Bandit", "Mochi", "Trashley" };
        static readonly string[] GadgetNames = { "Throw loot", "Pillow", "Squeaky toy", "Banana", "Pots", "Tomato", "Stinky sock", "Glue", "Fake loot" };
        static readonly string[] TwistNames = { "", "POWER CUT", "SLIPPERY FLOORS", "GUARD DOG" };
        static readonly string[] TwistHints = { "", "You can only see what's near you", "Someone waxed the house", "Loot in the garden makes him chase you" };

        Screens _screen = Screens.Menu; Match _match; MatchView _view; Bot[] _bots; readonly PlayerInput[] _inputs = new PlayerInput[4];
        readonly Controls _controls = new Controls(); float _clock, _count, _bannerLeft, _resultsAt; string _banner = ""; Camera _cam; Light _light; int _best; int _daily = NoDaily; bool _newBest;
        const int NoDaily = int.MinValue;   // otherwise the number of the daily house being played
        GUIStyle _text; Texture2D _disc;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch() { var g = new GameObject("RaccoonRush"); DontDestroyOnLoad(g); g.AddComponent<GameApp>(); }

        void Awake()
        {
            Application.targetFrameRate = 60; Screen.sleepTimeout = SleepTimeout.NeverSleep; _best = PlayerPrefs.GetInt("best", 0);
            _cam = Camera.main; if (_cam == null) _cam = new GameObject("Camera").AddComponent<Camera>();
            _cam.clearFlags = CameraClearFlags.SolidColor; _cam.backgroundColor = new Color(0.07f, 0.09f, 0.18f); _cam.fieldOfView = 42;
            _light = new GameObject("Moon").AddComponent<Light>(); _light.type = LightType.Directional; _light.intensity = 1.15f;
            _light.shadows = LightShadows.Soft; _light.transform.rotation = Quaternion.Euler(52, -35, 0); _light.color = Color.white;
            RenderSettings.ambientLight = new Color(0.42f, 0.44f, 0.58f);
            _disc = MakeDisc(); NewMatch();
        }

        void NewMatch()
        {
            _view?.Dispose(); ulong seed = _daily != NoDaily ? DailyHouse.Seed(_daily) : (ulong)System.DateTime.UtcNow.Ticks;
            _match = new Match(seed); _bots = Enumerable.Range(0, 4).Select(i => new Bot(i, seed, 0.55f)).ToArray();
            _view = new MatchView(_match, _cam, _light, Me); _clock = 0; _bannerLeft = 0; _controls.Reset();
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f); _bannerLeft -= dt;
            if (_screen == Screens.Countdown && (_count -= dt) <= 0) { _screen = Screens.Playing; _controls.Reset(); Say("GRAB THE LOOT!", 1.5f); }
            if (_screen == Screens.Playing)
            {
                _controls.Poll(); _clock += dt;
                while (_clock >= Rules.Dt && !_match.Over)
                {
                    _clock -= Rules.Dt; _inputs[Me] = _controls.Take();
                    for (int i = 1; i < 4; i++) _inputs[i] = _bots[i].Decide(_match);
                    _match.Tick(_inputs); _view.OnTick(); foreach (var e in _match.Events) Announce(e);
                }
                if (_match.Over) Finish();
            }
            _view.Draw(_screen == Screens.Playing ? Mathf.Clamp01(_clock / Rules.Dt) : 1, dt);
        }

        void Finish()
        {
            _screen = Screens.Results; _resultsAt = Time.time; int mine = _match.Players[Me].Banked;
            string key = _daily != NoDaily ? DailyKey(_daily) : "best"; int before = PlayerPrefs.GetInt(key, 0);
            _newBest = mine > before; if (_newBest) { PlayerPrefs.SetInt(key, mine); PlayerPrefs.Save(); }
            _best = PlayerPrefs.GetInt("best", 0);
        }

        static string DailyKey(int number) => "daily" + number;
        static int Today => DailyHouse.Number(System.DateTime.UtcNow);

        void Say(string s, float seconds) { _banner = s; _bannerLeft = seconds; }

        void Announce(GameEvent e)
        {
            switch (e.Kind)
            {
                case EventKind.HumanWoke: Say("THE HUMAN IS AWAKE!", 2); break;
                case EventKind.HumanSlept: Say("Back to sleep... shhh", 1.5f); break;
                case EventKind.GoldenAppeared: Say("GOLDEN TRASH CAN BY THE BED!", 2.5f); break;
                case EventKind.Banked when e.Player == Me: Say("+" + e.Value, 1); break;
                case EventKind.Caught when e.Player == Me: Say("CAUGHT!  -" + e.Value, 1.5f); break;
                case EventKind.Tackled when e.Other == Me: case EventKind.Hit when e.Other == Me: Say(Names[e.Player] + " got you!", 1.2f); break;
                case EventKind.Splatted when e.Other == Me: Say(Names[e.Player] + " splatted you!", 1.2f); break;
                case EventKind.DogBarked when e.Player == Me: Say("WOOF! Run!", 1.2f); break;
                case EventKind.DogBit when e.Player == Me: Say("The dog got you!", 1.2f); break;
                case EventKind.TrapSprung when e.Player == Me: Say(e.Other == Me ? "Your own trap!" : Names[e.Other] + "'s trap!", 1.2f); break;
                case EventKind.TrapSprung when e.Other == Me: Say(Names[e.Player] + " hit your trap!", 1.2f); break;
            }
        }

        // ---- Placeholder interface. Replaced together with the real art. ----

        float U => Screen.height / 100f;

        void OnGUI()
        {
            if (_text == null) _text = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false };
            float cx = Screen.width / 2f;
            switch (_screen)
            {
                case Screens.Menu:
                    Box(new Rect(0, 0, Screen.width, Screen.height), new Color(0.05f, 0.06f, 0.15f, 0.6f));
                    Label(cx, 24, 13, "RACCOON RUSH", new Color(1f, 0.82f, 0.25f));
                    Label(cx, 40, 4.5f, "Grab loot. Bank it at your can. Don't wake the human.", Color.white);
                    if (_best > 0) Label(cx, 50, 4.5f, "Best: " + _best, Color.white);
                    if (Press(cx, 63, "PLAY")) { _daily = NoDaily; Begin(); }
                    if (Press(cx, 81, "DAILY HOUSE")) { _daily = Today; Begin(); }
                    int todays = PlayerPrefs.GetInt(DailyKey(Today), 0); var wait = DailyHouse.UntilNext(System.DateTime.UtcNow);
                    Label(cx, 93, 3.6f, (todays > 0 ? $"Today's best: {todays}.  " : "Same house for everyone today.  ") + $"New one in {(int)wait.TotalHours}h {wait.Minutes}m", Color.white);
                    break;
                case Screens.Countdown:
                    Hud(); Label(cx, 45, 24, Mathf.CeilToInt(_count).ToString(), Color.white);
                    Label(cx, 68, 9, TwistNames[(int)_match.Twist], new Color(1f, 0.82f, 0.25f)); Label(cx, 78, 4.5f, TwistHints[(int)_match.Twist], Color.white);
                    break;
                case Screens.Playing: Hud(); Touch(); break;
                case Screens.Results: Results(cx); break;
            }
        }

        void Begin() { NewMatch(); _screen = Screens.Countdown; _count = 3; }

        void Hud()
        {
            if (_match.Players[Me].Splat > 0) Splat();
            Rect safe = Screen.safeArea; float cx = Screen.width / 2f; int left = Mathf.CeilToInt(_match.Rules.MatchLength - _match.Time);
            Label(cx, 6, 7, $"{left / 60}:{left % 60:00}", left <= 30 ? new Color(1f, 0.45f, 0.35f) : Color.white);
            float w = 60 * U, n = _match.Noise / _match.Rules.WakeAt;
            Box(new Rect(cx - w / 2, 11 * U, w, 3 * U), new Color(0, 0, 0, 0.5f));
            Box(new Rect(cx - w / 2, 11 * U, w * n, 3 * U), Color.Lerp(new Color(0.4f, 0.9f, 0.5f), new Color(1f, 0.25f, 0.2f), n));
            Label(cx, 17, 3.2f, _match.Human.Awake ? "RUN!" : "NOISE", Color.white);
            int row = 0;
            foreach (int id in _match.Ranking())
            {
                Label(safe.xMin + 20 * U, 6 + 5 * row++, 4, $"{Names[id]}   {_match.Players[id].Banked}", Art.PlayerColors[id]);
            }
            var me = _match.Players[Me];
            if (me.CarriedValue > 0) Label(cx, 92, 5, $"Carrying {me.CarriedValue}", new Color(1f, 0.85f, 0.3f));
            if (_bannerLeft > 0) Label(cx, 30, 8, _banner, Color.white);
        }

        /// <summary>Tomato over the middle of the screen, sliding down. The buttons stay visible.</summary>
        void Splat()
        {
            float left = _match.Players[Me].Splat, fade = Mathf.Clamp01(left * 2), slide = (_match.Rules.SplatTime - left) * 6 * U;
            var red = new Color(0.88f, 0.14f, 0.10f, 0.94f * fade); Vector2 c = new Vector2(Screen.width / 2f, 52 * U - slide);
            Disc(c, 27 * U, red, "");
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.698f, far = (25 + 9 * Mathf.Repeat(i * 0.618f, 1)) * U;
                Disc(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far, (6 + 7 * Mathf.Repeat(i * 0.382f, 1)) * U, red, "");
            }
        }

        void Touch()
        {
            var me = _match.Players[Me];
            Disc(Controls.DashCentre, Controls.ButtonRadius, me.DashCooldown > 0 ? new Color(0.4f, 0.4f, 0.4f, 0.6f) : new Color(0.2f, 0.65f, 1f, 0.85f), "DASH");
            bool usable = me.Held != Gadget.None || me.Carried.Count > 0;
            Disc(Controls.GadgetCentre, Controls.ButtonRadius, usable ? new Color(1f, 0.55f, 0.2f, 0.85f) : new Color(0.4f, 0.4f, 0.4f, 0.6f), GadgetNames[(int)me.Held]);
            if (!_controls.StickActive) return;
            Disc(_controls.StickOrigin, Controls.StickRadius, new Color(1, 1, 1, 0.2f), "");
            Disc(_controls.StickOrigin + Vector2.ClampMagnitude(_controls.StickNow - _controls.StickOrigin, Controls.StickRadius), Controls.StickRadius * 0.45f, new Color(1, 1, 1, 0.6f), "");
        }

        void Results(float cx)
        {
            Box(new Rect(0, 0, Screen.width, Screen.height), new Color(0.05f, 0.06f, 0.15f, 0.75f));
            int[] rank = _match.Ranking(); int mine = System.Array.IndexOf(rank, Me), score = _match.Players[Me].Banked;
            Label(cx, 12, 10, mine == 0 ? "YOU WIN!" : "You came " + new[] { "1st", "2nd", "3rd", "4th" }[mine], new Color(1f, 0.82f, 0.25f));
            // Always name the nearest rival: that gap is the reason to play again.
            string near = mine == 0 ? $"{score - _match.Players[rank[1]].Banked} ahead of {Names[rank[1]]}" : $"Only {_match.Players[rank[mine - 1]].Banked - score} behind {Names[rank[mine - 1]]}";
            Label(cx, 22, 4.5f, near + (_newBest ? "   New best!" : ""), Color.white);
            for (int i = 0; i < 4; i++) Label(cx, 33 + 7 * i, 5.5f, $"{i + 1}.  {Names[rank[i]]}   {_match.Players[rank[i]].Banked}", Art.PlayerColors[rank[i]]);
            Label(cx, 63, 4, Award(), Color.white);
            if (_daily != NoDaily) Label(cx, 69, 4, $"Daily house {_daily}: your best is {PlayerPrefs.GetInt(DailyKey(_daily), 0)}", new Color(1f, 0.82f, 0.25f));
            if (Time.time - _resultsAt < 0.8f) return;   // stops an accidental tap
            if (Press(cx + 27 * U, 83, "ONE MORE")) Begin();
            if (Press(cx - 27 * U, 83, "MENU")) { _daily = NoDaily; _screen = Screens.Menu; }
        }

        string Award()
        {
            var p = _match.Players; Raccoon slip = p.OrderByDescending(x => x.OwnTrapHits).First(), brute = p.OrderByDescending(x => x.Tackles).First();
            return slip.OwnTrapHits > 0 ? $"Tricked by own trap: {Names[slip.Id]} ({slip.OwnTrapHits})" : $"Biggest bully: {Names[brute.Id]} ({brute.Tackles} tackles)";
        }

        void Label(float x, float yUnits, float size, string s, Color c)
        {
            _text.fontSize = Mathf.Max(8, Mathf.RoundToInt(size * U)); var r = new Rect(x - 100 * U, (yUnits - size) * U, 200 * U, size * 2 * U);
            _text.normal.textColor = new Color(0, 0, 0, 0.6f); GUI.Label(new Rect(r.x + 0.3f * U, r.y + 0.4f * U, r.width, r.height), s, _text);
            _text.normal.textColor = c; GUI.Label(r, s, _text);
        }

        bool Press(float x, float yUnits, string s)
        {
            var r = new Rect(x - 24 * U, (yUnits - 7) * U, 48 * U, 14 * U); Box(r, new Color(0.2f, 0.65f, 1f)); Label(x, yUnits, 6.5f, s, Color.white);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        static void Box(Rect r, Color c) { var was = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = was; }

        void Disc(Vector2 centre, float radius, Color c, string s)
        {
            float y = Screen.height - centre.y; var was = GUI.color; GUI.color = c;
            GUI.DrawTexture(new Rect(centre.x - radius, y - radius, radius * 2, radius * 2), _disc); GUI.color = was;
            if (s != "") Label(centre.x, y / U, 3.4f, s, Color.white);
        }

        static Texture2D MakeDisc()
        {
            const int n = 128; var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(n / 2f - 1 - Vector2.Distance(new Vector2(x, y), new Vector2(n / 2f - 0.5f, n / 2f - 0.5f)))));
            t.Apply(); return t;
        }
    }
}

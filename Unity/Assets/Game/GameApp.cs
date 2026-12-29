using System.Linq;
using RaccoonRush.Core;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>Starts itself in any scene: menu, 2-minute match against bots, results, again.</summary>
    public sealed partial class GameApp : MonoBehaviour
    {
        enum Screens { Menu, Settings, Wardrobe, Raccoons, Countdown, Playing, Results }
        const int Me = 0;
        static readonly string[] Names = { "You", "", "", "" };   // the others are called what they are
        static readonly string[] About = { "The planner. Always has a bag ready.", "Small, fast, looks innocent.", "Has never once been caught. So Slick says.", "Lost half an ear to a toaster. Won.", "Came for the cake. Stayed for the cake.", "Steals only what sparkles." };
        static readonly string[] GadgetNames = { "Throw loot", "Pillow", "Squeaky toy", "Banana", "Pots", "Tomato", "Stinky sock", "Glue", "Fake loot" };
        static readonly string[] TwistNames = { "", "POWER CUT", "SLIPPERY FLOORS", "GUARD DOG" };
        static readonly string[] TwistHints = { "", "You can only see what's near you", "Someone waxed the house", "Loot in the garden makes him chase you" };

        Screens _screen = Screens.Menu; Match _match; MatchView _view; Showcase _stage; int _who; readonly int[] _cast = new int[4]; System.Collections.Generic.IEnumerable<Item>[] _outfits; Bot[] _bots; readonly PlayerInput[] _inputs = new PlayerInput[4];
        readonly Controls _controls = new Controls(); float _clock, _count, _bannerLeft, _resultsAt; string _banner = ""; Camera _cam; Light _light; int _best; int _daily = NoDaily; bool _newBest;
        const int NoDaily = int.MinValue;   // otherwise the number of the daily house being played
        FrameRate _fps; Wardrobe _wardrobe; Wardrobe.Reward _reward; int _page;
        GUIStyle _text; Texture2D _disc;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch() { var g = new GameObject("RaccoonRush"); DontDestroyOnLoad(g); g.AddComponent<GameApp>(); }

        void Awake()
        {
            _fps = new FrameRate(); Screen.sleepTimeout = SleepTimeout.NeverSleep; _best = PlayerPrefs.GetInt("best", 0);
            _cam = Camera.main; if (_cam == null) _cam = new GameObject("Camera").AddComponent<Camera>();
            _cam.clearFlags = CameraClearFlags.SolidColor; _cam.backgroundColor = new Color(0.07f, 0.09f, 0.18f); _cam.fieldOfView = 42;
            _light = new GameObject("Moon").AddComponent<Light>(); _light.type = LightType.Directional; _light.intensity = 1.15f;
            _light.shadows = LightShadows.Soft; _light.transform.rotation = Quaternion.Euler(52, -35, 0); _light.color = Color.white;
            RenderSettings.ambientLight = new Color(0.42f, 0.44f, 0.58f);
            _disc = MakeDisc(); _wardrobe = Wardrobe.Load(PlayerPrefs.GetString("wardrobe", ""));
            _who = Mathf.Clamp(PlayerPrefs.GetInt("raccoon", 0), 0, RaccoonModel.All.Length - 1); _stage = new Showcase(); _stage.Dress(_who, _wardrobe.Outfit.ToArray());
        }

        void NewMatch()
        {
            _view?.Dispose(); ulong seed = _daily != NoDaily ? DailyHouse.Seed(_daily) : (ulong)System.DateTime.UtcNow.Ticks;
            _match = new Match(seed); _bots = Enumerable.Range(0, 4).Select(i => new Bot(i, seed, 0.55f)).ToArray();
            // Four different raccoons in every match: yours and three others.
            var pick = new Rng(seed + 7); var rest = Enumerable.Range(0, RaccoonModel.All.Length).Where(i => i != _who).ToList(); _cast[Me] = _who;
            for (int i = 1; i < 4; i++) { int k = pick.Range(rest.Count); _cast[i] = rest[k]; rest.RemoveAt(k); Names[i] = RaccoonModel.Names[_cast[i]]; }
            for (int i = 0; i < 4; i++) Art.PlayerColors[i] = Art.Hex(RaccoonModel.Colors[_cast[i]]);
            _outfits = Outfits(seed); _view = new MatchView(_match, _cam, _light, Me, _outfits, _cast); _clock = 0; _bannerLeft = 0; _controls.Reset();
        }

        /// <summary>Yours, and a random one for each bot so the shop advertises itself.</summary>
        System.Collections.Generic.IEnumerable<Item>[] Outfits(ulong seed)
        {
            var rng = new Rng(seed + 99); var all = new System.Collections.Generic.IEnumerable<Item>[4]; all[Me] = _wardrobe.Outfit.ToArray();
            for (int i = 1; i < 4; i++) all[i] = new[] { Catalog.All[rng.Range(Catalog.All.Length)], Catalog.All[rng.Range(Catalog.All.Length)] }.GroupBy(x => x.Slot).Select(g => g.First()).ToArray();
            return all;
        }

        void SaveWardrobe() { PlayerPrefs.SetString("wardrobe", _wardrobe.Save()); PlayerPrefs.Save(); }
        bool InMatch => _screen == Screens.Countdown || _screen == Screens.Playing;

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f); TourStep(); _bannerLeft -= dt; _fps.Count();
            if (_screen == Screens.Countdown && (_count -= dt) <= 0) { _screen = Screens.Playing; _controls.Reset(); Say("GRAB THE LOOT!", 1.5f); }
            if (_screen == Screens.Playing)
            {
                _controls.Poll(); _clock += dt;
                while (_clock >= Rules.Dt && !_match.Over)
                {
                    _clock -= Rules.Dt; _inputs[Me] = _controls.Take();
                    for (int i = _autoplay ? 0 : 1; i < 4; i++) _inputs[i] = _bots[i].Decide(_match);
                    _match.Tick(_inputs); _view.OnTick(); foreach (var e in _match.Events) Announce(e);
                }
                if (_match.Over) Finish();
            }
            _stage.Show(!InMatch); if (InMatch) _view.Draw(_screen == Screens.Playing ? Mathf.Clamp01(_clock / Rules.Dt) : 1, dt); else _stage.Draw(_cam, _light, dt, _screen == Screens.Results);
        }

        void Finish()
        {
            int won = _match.Ranking()[0]; _stage.Dress(_cast[won], _outfits[won]);   // the winner gets the stage
            _screen = Screens.Results; _resultsAt = Time.time; int mine = _match.Players[Me].Banked;
            string key = _daily != NoDaily ? DailyKey(_daily) : "best"; int before = PlayerPrefs.GetInt(key, 0);
            _newBest = mine > before; if (_newBest) { PlayerPrefs.SetInt(key, mine); PlayerPrefs.Save(); }
            _best = PlayerPrefs.GetInt("best", 0);
            _reward = _wardrobe.Record(_match, Me, _daily != NoDaily ? _daily : (int?)null); SaveWardrobe();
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

        // The layout is 100 units tall and up to 178 wide, so squarer screens such as iPads scale by width.
        float U => Mathf.Min(Screen.height / 100f, Screen.width / 178f);

        void OnGUI()
        {
            if (_text == null) _text = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false };
            float cx = Screen.width / 2f;
            switch (_screen)
            {
                case Screens.Menu:
                    float bx = cx + 38 * U;   // buttons on the right, your raccoon on the left
                    Label(bx, 14, 10, "RACCOON RUSH", new Color(1f, 0.82f, 0.25f)); Label(bx, 25, 3.6f, "Grab loot, bank it, don't wake the human.", Color.white);
                    if (Press(bx, 39, "PLAY", 64, 16)) { _daily = NoDaily; Begin(); }
                    if (Press(bx, 57, "DAILY HOUSE", 64)) { _daily = Today; Begin(); }
                    int todays = PlayerPrefs.GetInt(DailyKey(Today), 0); var wait = DailyHouse.UntilNext(System.DateTime.UtcNow);
                    Label(bx, 67, 3.4f, (todays > 0 ? $"Today's best: {todays}.  " : "Same house for everyone today.  ") + $"New one in {(int)wait.TotalHours}h {wait.Minutes}m", Color.white);
                    if (Press(bx - 32 * U, 79, "RACCOON", 30, 12, new Color(0.55f, 0.36f, 0.94f))) _screen = Screens.Raccoons;
                    if (Press(bx, 79, "OUTFITS", 30, 12, new Color(0.55f, 0.36f, 0.94f))) { _screen = Screens.Wardrobe; _page = 0; }
                    if (Press(bx + 32 * U, 79, "SETTINGS", 30, 12, new Color(0.35f, 0.38f, 0.52f))) _screen = Screens.Settings;
                    Label(bx, 91, 4, $"{_wardrobe.Shinies} shinies" + (_best > 0 ? $"     Best: {_best}" : ""), new Color(1f, 0.82f, 0.25f));
                    break;
                case Screens.Raccoons: RaccoonScreen(cx + 38 * U); break;
                case Screens.Settings: SettingsScreen(cx); break;
                case Screens.Wardrobe: WardrobeScreen(cx); break;
                case Screens.Countdown:
                    if (_photo) break; Hud(); Label(cx, 45, 24, Mathf.CeilToInt(_count).ToString(), Color.white);
                    Label(cx, 68, 9, TwistNames[(int)_match.Twist], new Color(1f, 0.82f, 0.25f)); Label(cx, 78, 4.5f, TwistHints[(int)_match.Twist], Color.white);
                    break;
                case Screens.Playing: if (_photo) break; Hud(); Touch(); break;
                case Screens.Results: Results(cx); break;
            }
            if (_fps.ShowCounter) Label(Screen.safeArea.xMax - 12 * U, 5, 3.6f, _fps.Measured + " fps", new Color(0.6f, 1f, 0.6f));
        }

        void Begin() { NewMatch(); _screen = Screens.Countdown; _count = 3; }

        void Hud()
        {
            if (_match.Human.Awake) Danger(); if (_match.Players[Me].Splat > 0) Splat();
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

        /// <summary>When the human is up but out of view, a red mark at the edge of the screen shows which way they are.</summary>
        void Danger()
        {
            Vector2 p = _view.HumanOnScreen(); if (p.x > 0.02f && p.x < 0.98f && p.y > 0 && p.y < 1) return;
            Vector2 way = new Vector2((p.x - 0.5f) * Screen.width, (0.5f - p.y) * Screen.height); Rect safe = Screen.safeArea; float hx = safe.width / 2 - 9 * U, hy = Screen.height / 2f - 20 * U;
            way *= Mathf.Min(hx / Mathf.Max(1, Mathf.Abs(way.x)), hy / Mathf.Max(1, Mathf.Abs(way.y))); float near = 1 - Mathf.Clamp01((Vec2.Distance(_match.Human.Pos, _match.Players[Me].Pos) - 5) / 15);
            float size = (4.5f + 2.5f * near) * U * (1 + 0.10f * Mathf.Sin(Time.time * (8 + 8 * near))); Vector2 at = safe.center + way; at.y = Screen.height / 2f + way.y;
            Disc(at, size * 1.25f, new Color(1, 1, 1, 0.9f), ""); Disc(at, size, new Color(0.92f, 0.16f, 0.14f, 1), "!");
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

        void SettingsScreen(float cx)
        {
            Box(new Rect(0, 0, Screen.width, Screen.height), new Color(0.05f, 0.06f, 0.15f, 0.85f));
            Label(cx, 10, 7, "SETTINGS", new Color(1f, 0.82f, 0.25f)); Label(cx, 24, 5, "Frame rate", Color.white);
            int[] options = _fps.Options.ToArray();
            for (int n = 0; n < options.Length; n++)
            {
                float x = cx + (n - (options.Length - 1) / 2f) * 44 * U; bool on = _fps.Chosen == options[n];
                if (Press(x, 37, options[n] + " fps", 40, 14, on ? new Color(0.20f, 0.60f, 0.35f) : new Color(0.25f, 0.27f, 0.38f))) _fps.Choose(options[n]);
            }
            Label(cx, 49, 4, FrameRate.Hint(_fps.Chosen), Color.white);
            if (Press(cx, 65, _fps.ShowCounter ? "FPS counter: on" : "FPS counter: off", 60, 12, _fps.ShowCounter ? new Color(0.20f, 0.60f, 0.35f) : new Color(0.25f, 0.27f, 0.38f))) _fps.ToggleCounter();
            if (Press(cx, 86, "BACK", 40, 12)) _screen = Screens.Menu;
        }

        void RaccoonScreen(float bx)
        {
            Label(bx, 10, 7, "CHOOSE YOUR RACCOON", new Color(1f, 0.82f, 0.25f));
            for (int i = 0; i < RaccoonModel.All.Length; i++)
            {
                Color c = Art.Hex(RaccoonModel.Colors[i]); float x = bx + (i % 2 == 0 ? -24 : 24) * U, y = 27 + i / 2 * 17;
                if (i == _who) Box(new Rect(x - 23 * U, (y - 7.6f) * U, 46 * U, 15.2f * U), Color.white);
                if (Press(x, y, RaccoonModel.Names[i], 44, 13, Color.Lerp(c, Color.black, i == _who ? 0.05f : 0.35f)) && i != _who) { _who = i; PlayerPrefs.SetInt("raccoon", i); PlayerPrefs.Save(); Dress(); }
            }
            Label(bx, 75, 3.7f, About[_who], Color.white); if (Press(bx, 89, "BACK", 40, 12)) _screen = Screens.Menu;
        }

        void Dress() => _stage.Dress(_who, _wardrobe.Outfit.ToArray());

        void WardrobeScreen(float cx)
        {
            const int perPage = 6; int pages = (Catalog.All.Length + perPage - 1) / perPage;
            cx += 33 * U; Label(cx, 8, 7, "OUTFITS", new Color(1f, 0.82f, 0.25f)); Label(cx, 16, 4, $"{_wardrobe.Shinies} shinies", Color.white);
            for (int n = 0; n < perPage && _page * perPage + n < Catalog.All.Length; n++)
            {
                Item i = Catalog.All[_page * perPage + n]; float x = cx + (n % 2 == 0 ? -27 : 27) * U, y = 30 + n / 2 * 18; bool worn = _wardrobe.Worn(i.Slot) == i, owned = _wardrobe.Owns(i);
                string state = worn ? "Wearing (tap to take off)" : owned ? "Tap to wear" : i.Goal != Goal.None ? $"{GoalText(i.Goal)}: {Mathf.Min(_wardrobe.Progress(i.Goal), i.GoalCount)} / {i.GoalCount}" : $"{i.Price} shinies";
                var r = new Rect(x - 26 * U, (y - 7.5f) * U, 52 * U, 15 * U);
                Box(r, worn ? new Color(0.20f, 0.60f, 0.35f) : owned ? new Color(0.20f, 0.45f, 0.75f) : _wardrobe.Shinies >= i.Price && i.Goal == Goal.None ? new Color(0.75f, 0.50f, 0.15f) : new Color(0.25f, 0.27f, 0.38f));
                Label(x, y - 3, 4.2f, i.Name, Color.white); Label(x, y + 3.5f, 2.9f, state, new Color(1, 1, 1, 0.85f));
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && (owned ? _wardrobe.Toggle(i) : _wardrobe.Buy(i))) { SaveWardrobe(); Dress(); }
            }
            if (Press(cx - 27 * U, 91, "BACK", 30, 11)) _screen = Screens.Menu;
            if (Press(cx + 27 * U, 91, $"MORE  {_page + 1}/{pages}", 30, 11)) _page = (_page + 1) % pages;
        }

        static string GoalText(Goal g)
        {
            switch (g)
            {
                case Goal.Wins: return "Win matches";
                case Goal.HumanTrips: return "Trip the human";
                case Goal.GoldenCans: return "Bank golden trash cans";
                case Goal.OwnTraps: return "Fall for your own trap";
                case Goal.Tackles: return "Tackle rivals";
                case Goal.DailyHouses: return "Finish daily houses";
                default: return "Play matches";
            }
        }

        void Results(float cx)
        {
            cx += 34 * U;   // the winner dances on the left
            int[] rank = _match.Ranking(); int mine = System.Array.IndexOf(rank, Me), score = _match.Players[Me].Banked;
            Label(cx, 12, 10, mine == 0 ? "YOU WIN!" : "You came " + new[] { "1st", "2nd", "3rd", "4th" }[mine], new Color(1f, 0.82f, 0.25f));
            // Always name the nearest rival: that gap is the reason to play again.
            string near = mine == 0 ? $"{score - _match.Players[rank[1]].Banked} ahead of {Names[rank[1]]}" : $"Only {_match.Players[rank[mine - 1]].Banked - score} behind {Names[rank[mine - 1]]}";
            Label(cx, 22, 4.5f, near + (_newBest ? "   New best!" : ""), Color.white);
            for (int i = 0; i < 4; i++) Label(cx, 33 + 7 * i, 5.5f, $"{i + 1}.  {Names[rank[i]]}   {_match.Players[rank[i]].Banked}", Art.PlayerColors[rank[i]]);
            Label(cx, 63, 4, Award(), Color.white);
            if (_daily != NoDaily) Label(cx, 69, 4, $"Daily house {_daily}: your best is {PlayerPrefs.GetInt(DailyKey(_daily), 0)}", new Color(1f, 0.82f, 0.25f));
            string earned = $"+{_reward.Shinies} shinies" + (_reward.DailyBonus ? " (daily bonus!)" : "") + string.Concat(_reward.Unlocked.Select(i => $"   UNLOCKED: {i.Name}!"));
            Label(cx, 74, 4.2f, earned, new Color(1f, 0.82f, 0.25f));
            if (Time.time - _resultsAt < 0.8f) return;   // stops an accidental tap
            if (Press(cx + 27 * U, 87, "ONE MORE")) Begin();
            if (Press(cx - 27 * U, 87, "MENU")) { _daily = NoDaily; _screen = Screens.Menu; Dress(); }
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
            c = Color.Lerp(c, Color.white, 0.12f); _text.normal.textColor = QualitySettings.activeColorSpace == ColorSpace.Linear ? c.gamma : c; GUI.Label(r, s, _text);   // text colours skip Unity's usual conversion
        }

        bool Press(float x, float yUnits, string s, float width = 48, float height = 14, Color? color = null)
        {
            var r = new Rect(x - width / 2 * U, (yUnits - height / 2) * U, width * U, height * U); Box(r, color ?? new Color(0.2f, 0.65f, 1f)); Label(x, yUnits, Mathf.Min(6.5f, width / s.Length * 1.3f), s, Color.white);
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

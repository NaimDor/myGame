using System.Linq;
using RaccoonRush.Core;
using UnityEngine;
using static RaccoonRush.Core.Words;

namespace RaccoonRush.Game
{
    /// <summary>Starts itself in any scene: menu, 2-minute match against bots or friends, results, again.</summary>
    public sealed partial class GameApp : MonoBehaviour
    {
        enum Screens { Menu, Settings, Wardrobe, Raccoons, Countdown, Playing, Results, Friends, Join, Lobby, Language }
        int _me; int Me => _me;   // your seat; always 0 unless you joined a friend's room
        static readonly string[] Names = { "You", "", "", "" };   // the others are called what they are
        static readonly string[] Lines = { "The planner. Always has a bag ready.", "Small, fast, looks innocent.", "Has never once been caught. So Slick says.", "Lost half an ear to a toaster. Won.", "Came for the cake. Stayed for the cake.", "Steals only what sparkles." };
        static readonly string[] GadgetNames = { "Throw loot", "Pillow", "Squeaky toy", "Banana", "Pots", "Tomato", "Stinky sock", "Glue", "Fake loot" };
        static readonly string[] Places = { "YOU WIN!", "You came 2nd", "You came 3rd", "You came 4th" };
        static readonly string[] LevelNames = { "EASY", "MEDIUM", "HARD" };
        static readonly string[] TwistNames = { "", "POWER CUT", "SLIPPERY FLOORS", "GUARD DOG" };
        static readonly string[] TwistHints = { "", "You can only see what's near you", "Someone waxed the house", "Loot in the garden makes him chase you" };

        Screens _screen = Screens.Menu; Match _match; MatchView _view; Showcase _stage; int _who; readonly int[] _cast = new int[4]; System.Collections.Generic.IEnumerable<Item>[] _outfits; Bot[] _bots; readonly PlayerInput[] _inputs = new PlayerInput[4];
        readonly Controls _controls = new Controls(); float _clock, _count, _bannerLeft, _bannerAge, _resultsAt, _jingleAt; string _banner = ""; Camera _cam; Light _light; int _best; int _daily = NoDaily; bool _newBest; Level _level = Level.Medium;
        const int NoDaily = int.MinValue;   // otherwise the number of the daily house being played
        FrameRate _fps; Wardrobe _wardrobe; Wardrobe.Reward _reward; int _page;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch() { var g = new GameObject("RaccoonRush"); DontDestroyOnLoad(g); g.AddComponent<GameApp>(); }

        void Awake()
        {
            _fps = new FrameRate(); StartWords(); Screen.sleepTimeout = SleepTimeout.NeverSleep; Choose((Level)Mathf.Clamp(PlayerPrefs.GetInt("bots", (int)Level.Medium), 0, 2));
            _cam = Camera.main; if (_cam == null) _cam = new GameObject("Camera").AddComponent<Camera>();
            _cam.clearFlags = CameraClearFlags.SolidColor; _cam.backgroundColor = new Color(0.07f, 0.09f, 0.18f); _cam.fieldOfView = 42;
            _light = new GameObject("Moon").AddComponent<Light>(); _light.type = LightType.Directional; _light.intensity = 1.15f;
            _light.shadows = LightShadows.Soft; _light.transform.rotation = Quaternion.Euler(52, -35, 0); _light.color = Color.white;
            RenderSettings.ambientLight = new Color(0.42f, 0.44f, 0.58f);
            Sound.Start(gameObject); Sound.Music(Tune.Menu); Icons.Sun = _light; _wardrobe = Wardrobe.Load(PlayerPrefs.GetString("wardrobe", ""));
            Welcome(); _who = Mathf.Clamp(PlayerPrefs.GetInt("raccoon", 0), 0, RaccoonModel.All.Length - 1); _stage = new Showcase(); _stage.Dress(_who, _wardrobe.Outfit.ToArray()); StartInsight();
        }

        /// <summary>How good the bots are. Each level has a best score of its own. The daily house is the same for everyone, so it is always medium, and so are matches with friends.</summary>
        void Choose(Level level) { _level = level; _best = PlayerPrefs.GetInt(BestKey, 0); }
        string BestKey => _level == Level.Medium ? "best" : "best-" + _level.ToString().ToLowerInvariant();
        Level Against => _party != null || _daily != NoDaily ? Level.Medium : _level;

        void NewMatch()
        {
            _view?.Dispose(); _me = 0; Names[0] = T("You"); for (int i = 0; i < 4; i++) _person[i] = i == 0; ulong seed = _daily != NoDaily ? DailyHouse.Seed(_daily) : (ulong)System.DateTime.UtcNow.Ticks;
            _match = new Match(seed); _bots = Enumerable.Range(0, 4).Select(i => Bot.For(Against, i, seed)).ToArray();
            // Four different raccoons in every match: yours and three others.
            var pick = new Rng(seed + 7); var rest = Enumerable.Range(0, RaccoonModel.All.Length).Where(i => i != _who).ToList(); _cast[Me] = _who;
            for (int i = 1; i < 4; i++) { int k = pick.Range(rest.Count); _cast[i] = rest[k]; rest.RemoveAt(k); Names[i] = T(RaccoonModel.Names[_cast[i]]); }
            Show(Outfits(seed)); OpenDiary(seed);
        }

        /// <summary>Builds the house and everyone in it.</summary>
        void Show(System.Collections.Generic.IEnumerable<Item>[] outfits)
        {
            for (int i = 0; i < 4; i++) Art.PlayerColors[i] = Art.Hex(RaccoonModel.Colors[_cast[i]]);
            _outfits = outfits; _view = new MatchView(_match, _cam, _light, Me, _outfits, _cast); _clock = 0; _bannerLeft = 0; _controls.Reset();
            _tally = new Tally(); _news.Clear(); _soon.Clear(); System.Array.Clear(_saying, 0, 4); System.Array.Clear(_botSaid, 0, 4);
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
            float dt = Mathf.Min(Time.deltaTime, 0.1f); TourStep(); StepParty(); StepCrowd(); StepInsight(); Sound.Step(dt); Music(); Icons.Step(); _bannerLeft -= dt; _bannerAge += dt; _fps.Count();
            if (_screen == Screens.Countdown) { int was = Mathf.CeilToInt(_count); _count -= dt; int now = Mathf.CeilToInt(_count); if (now > 0 && now < was) Count(); }
            if (_screen == Screens.Countdown && _count <= 0) { _screen = Screens.Playing; _controls.Reset(); Sound.Play("go", 1, 1, 0, -1, 0, false); Haptics.Play(Buzz.Heavy); Say(T("GRAB THE LOOT!"), 1.5f); }
            if (_screen == Screens.Playing)
            {
                _controls.Poll(); int say = _controls.TakeEmote(); if (say >= 0) Say(say); _clock += dt;
                while (_clock >= Rules.Dt && !_match.Over)
                {
                    _clock -= Rules.Dt;
                    if (_party != null)
                    {
                        var mine = _controls.Take(); if (_autoplay) mine = _stand.Decide(_match);
                        if (_party.Tick(mine) > 0) Ticked();
                        continue;
                    }
                    _inputs[Me] = _controls.Take();
                    for (int i = _autoplay ? 0 : 1; i < 4; i++) _inputs[i] = _bots[i].Decide(_match);
                    _match.Tick(_inputs); Ticked();
                }
                if (_match.Over) Finish();
            }
            _stage.Show(!InMatch); if (InMatch) _view.Draw(_screen == Screens.Playing ? Mathf.Clamp01(_clock / Rules.Dt) : 1, dt, _screen == Screens.Playing); else _stage.Draw(_cam, _light, dt);
            _link?.Flush();
        }

        /// <summary>The match has moved on: show and tell what happened.</summary>
        void Ticked() { _view.OnTick(); _diary?.Step(); foreach (var e in _match.Events) { Announce(e); Gossip(e); _diary?.Hear(e); } }

        void Finish()
        {
            int[] rank = _match.Ranking(); _stage.Podium(rank.Select(i => (i, _cast[i], _outfits[i])).ToList()); _awards = _tally.Awards(Names, Me); _stats = false; _news.Clear(); _soon.Clear(); System.Array.Clear(_saying, 0, 4); System.Array.Clear(_botSaid, 0, 4);
            BotSays(rank[0], 5, 0.8f, 2.2f); BotSays(rank[3], 1, 0.7f, 3.4f);
            _screen = Screens.Results; _resultsAt = Time.time; int mine = _match.Players[Me].Banked;
            string key = _daily != NoDaily ? DailyKey(_daily) : BestKey; int before = PlayerPrefs.GetInt(key, 0);
            _newBest = mine > before; if (_newBest) { PlayerPrefs.SetInt(key, mine); PlayerPrefs.Save(); }
            _best = PlayerPrefs.GetInt(BestKey, 0);
            _jingleAt = Time.time + 0.9f; _reward = _wardrobe.Record(_match, Me, _daily != NoDaily ? _daily : (int?)null); SaveWardrobe(); CloseDiary(true);
        }

        static void Count() { Sound.Play("count", 1, 1, 0, -1, 0, false); Haptics.Play(Buzz.Medium); }

        /// <summary>Silence while counting down, the match looks after its own music, and a jingle before the menu tune comes back.</summary>
        void Music()
        {
            if (_screen == Screens.Countdown) { Sound.Music(Tune.None); return; } if (_screen == Screens.Playing) return; Sound.Surroundings(0, 0); Sound.Muffled(false);
            if (_screen != Screens.Results) { Sound.Music(Tune.Menu); return; }
            if (_jingleAt > 0 && Time.time >= _jingleAt) { _jingleAt = 0; bool won = _match.Ranking()[0] == Me; Sound.Sting(won ? "jingle_win" : "jingle_lose"); if (won) Haptics.Play(Buzz.Success); }
            Sound.Music(Time.time > _resultsAt + 6.2f ? Tune.Menu : Tune.None);
        }

        static string DailyKey(int number) => "daily" + number;
        static int Today => DailyHouse.Number(System.DateTime.UtcNow);

        void Say(string s, float seconds) { _banner = s; _bannerLeft = seconds; _bannerAge = 0; }

        void Announce(GameEvent e)
        {
            switch (e.Kind)
            {
                case EventKind.HumanWoke: Say(e.Player == Me ? T("YOU WOKE THE HUMAN!") : T("{0} WOKE THE HUMAN!", Names[e.Player].ToUpperInvariant()), 2); break;
                case EventKind.HumanSlept: Say(T("Back to sleep... shhh"), 1.5f); break;
                case EventKind.GoldenAppeared: Say(T("GOLDEN TRASH CAN BY THE BED!"), 2.5f); break;
                case EventKind.Banked when e.Player == Me: Say("+" + e.Value, 1); break;
                case EventKind.Caught when e.Player == Me: Say(T("CAUGHT!  -{0}", e.Value), 1.5f); break;
                case EventKind.Tackled when e.Other == Me: case EventKind.Hit when e.Other == Me: Say(T("{0} got you!", Names[e.Player]), 1.2f); break;
                case EventKind.Splatted when e.Other == Me: Say(T("{0} splatted you!", Names[e.Player]), 1.2f); break;
                case EventKind.DogBarked when e.Player == Me: Say(T("WOOF! Run!"), 1.2f); break;
                case EventKind.DogBit when e.Player == Me: Say(T("The dog got you!"), 1.2f); break;
                case EventKind.TrapSprung when e.Player == Me: Say(e.Other == Me ? T("Your own trap!") : T("{0}'s trap!", Names[e.Other]), 1.2f); break;
                case EventKind.TrapSprung when e.Other == Me: Say(T("{0} hit your trap!", Names[e.Player]), 1.2f); break;
            }
        }
    }
}
